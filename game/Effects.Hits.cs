using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a shot hits. It decides what flies off.</summary>
public enum Struck : byte { Ground, WetSand, Water, Steel, Stone, Men, Air }

// Where shots land: by what is hit, by what hits it, and by how strong it is. Small hits stay small, so that a battle can be read.
public partial class Effects
{
    private static readonly Color Clod = new(0.10f, 0.075f, 0.05f), Iron = new(0.16f, 0.17f, 0.18f), Plaster = new(0.46f, 0.43f, 0.38f), Mud = new(0.16f, 0.13f, 0.10f, 0.7f), WhiteHot = new(2.2f, 1.7f, 0.9f);

    /// <summary>The map tells what the ground is made of.</summary>
    public Map? Ground { get; set; }

    private bool Wet(Vector3 place) => _land.HeightAt(place.X, place.Z) < _level - 0.3f;

    /// <summary>The dust of the ground at a place: pale on sand, dark on fields, white on snow.</summary>
    private Color DustOf(Vector3 place)
    {
        if (Ground is not { } map) return Dust;
        return GroundKind.All[map.Kind[map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000))]].Id switch
        {
            "snow" or "packed" or "ice" => new Color(0.80f, 0.86f, 0.92f, 0.6f), "mud" or "mangrove" => Mud, "grass" or "meadow" or "field" or "farm" or "forest" or "jungle" => new Color(0.23f, 0.18f, 0.11f, 0.6f),
            "rock" or "gravel" or "road" or "reef" => new Color(0.42f, 0.40f, 0.37f, 0.55f), _ => new Color(0.46f, 0.36f, 0.23f, 0.58f),
        };
    }

    /// <summary>A shot lands.</summary>
    /// <param name="way">Where it came from: the way it flew.</param>
    public void Land(Weapon gun, in Dress dress, Struck on, Vector3 place, Vector3 way)
    {
        if (gun.Blast >= 1500) Felt?.Invoke(place, gun.Blast / 5000f); // also out of view: who falls there may lie in view later
        if (gun.Flight is Flight.Beam or Flight.Lightning or Flight.Flame) return; // it has shown already where it burns
        if (!InView(place) || LandOfItsOwn(gun, dress, on, place, way)) return;
        float might = Might(gun), blast = gun.Blast / 1000f;
        if (gun.Flight == Flight.Instant) { Pock(on, place, way, dress, gun.Damage >= 100); return; }
        if (Thrown(gun)) { Charge(on, place, gun.Id == "mole-charge"); return; }
        if (IsFlak(gun)) { AirBurst(place, gun.Id == "isle-flak" ? 1.6f : 0.9f + might * 0.4f, dress); return; }
        if (gun.Flight == Flight.Torpedo) { Torpedoed(place, might); return; }
        if (gun.DamageType == DamageType.Energy) { Seared(dress, on, place, way, might); return; }
        if (Rattles(gun) && blast < 1) { Pop(on, place, way, dress, might); return; }
        if (blast > 3) { Boom(dress, on, place, way, Math.Clamp(blast / 6, 0.6f, 2.4f), gun.DamageType == DamageType.Fire); return; }
        if (gun.Id == "clay-crossbow") { Clay(on, place, way); return; }
        Strike(dress, on, place, way, might, gun.DamageType == DamageType.Ap && gun.Flight is Flight.Shell or Flight.Bolt);
    }

    /// <summary>An aircraft is hit for the last time.</summary>
    public void Downed(Vector3 place) => Boom(Dress.Soviet, Struck.Air, place, Vector3.Zero, 0.9f, false);

    /// <summary>A small shell: a spark of fire and a puff, and nothing that stays.</summary>
    private void Pop(Struck on, Vector3 place, Vector3 way, in Dress dress, float might)
    {
        if (on == Struck.Water) { Jet(place, 0.8f, 3); return; }
        bool hard = on is Struck.Steel or Struck.Air;
        for (int n = 0; n < 2; n++)
        {
            Vector3 at = place + (n == 0 ? Vector3.Zero : Around(0.9f));
            Glares(hard ? Glare.Splinters : Glare.Petals, at, (hard ? 1.9f : 1.7f) * (0.5f + might), Warm * 1.5f, n * 0.07f, 0.08f);
            if (n == 0) Blow(at, (hard || on == Struck.Stone ? 2.0f : 1.7f) * (0.5f + might), 0.6f, 0.5f);
            if (on is Struck.Ground or Struck.WetSand) Add(Kind.Spray, at with { Y = Bottom(at) }, Vector3.Up * Any(7, 12) + way * 2 + Around(1), 0.7f * (0.5f + might), 1.1f, Any(0.5f, 0.75f), Soil(n, DustOf(at)), n * 0.07f);
            Add(Kind.Smoke, at, -way * 2 + Vector3.Up * (hard ? 1 : 3), 0.95f, 2.7f, Any(0.7f, 1.1f), hard ? Soot with { A = 0.6f } : on == Struck.Stone ? Plaster with { A = 0.6f } : DustOf(at), n * 0.07f, brake: 2.6f);
        }
        if (hard) for (int n = 0; n < Some(4); n++) Add(Kind.Spark, place, -way * Any(2, 7) + Around(5) + Vector3.Up * 3, 0.07f, 0, Any(0.2f, 0.4f), Ember);
        Add(Kind.Light, place, Vector3.Zero, 2.4f * (0.5f + might), 0, 0.12f, Warm * 0.5f);
    }

    /// <summary>The shell of a tank or a rocket with a solid head: it strikes one thing, and hard.</summary>
    /// <param name="solid">A shell that goes through: less fire, and a fan of white sparks on the far side. What bursts on the plate makes more fire and smoke.</param>
    private void Strike(in Dress dress, Struck on, Vector3 place, Vector3 way, float might, bool solid = false)
    {
        if (on == Struck.Water) { Column(place, 1.15f * might); return; }
        Add(Kind.Light, place, Vector3.Zero, 6 * might, 0, 0.14f, Warm * 0.45f);
        if (on == Struck.Steel && place.Y < _level + 9 && Wet(place)) Column(place - (way with { Y = 0 }) * 3.2f, 0.75f * might); // a hull at sea: the water beside it goes up too
        switch (on)
        {
            case Struck.Steel or Struck.Air:
                // White hot for a moment. Sparks fly back to where it came from, and the plate glows.
                Glares(Glare.Splinters, place, 4.3f * might, WhiteHot, life: 0.10f);
                Blow(place, (4.0f * Mathf.Pow(might, 1.35f) + 0.7f) * (solid ? 0.84f : 1.08f), solid ? 0.9f : 1.15f, solid ? 0.5f : 0.75f, 0, (-way * 3 + Vector3.Up * 3.5f) * might);
                if (solid)
                {
                	Add(Kind.Flash, place + way * 0.8f, (way + Vector3.Up * 0.35f) * 2.8f * might, 0.8f * might, 0, 0.08f, Warm * 1.8f, 0.02f);
                	for (int n = 0, all = Some((int)(9 * might)); n < all; n++) Add(Kind.Spark, place + way, (way * Any(14, 34) + Around(6) + Vector3.Up * Any(1, 7)) * Mathf.Sqrt(might), 0.15f, 0, Any(0.25f, 0.5f), n % 2 == 0 ? WhiteHot : Ember, 0.02f);
                }
                // The ground jumps under it: pale dust all around its tracks.
                if (on == Struck.Steel && might > 0.6f && place.Y - Bottom(place) < 4)
                    for (int n = 0, all = Some((int)(3 + 2 * might)); n < all; n++)
                    {
                        float angle = (n + _random.NextSingle()) * Mathf.Tau / all;
                        var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        Add(Kind.Smoke, place with { Y = Bottom(place) + 0.4f } + side * 2.0f, side * Any(7, 11) * might, 0.9f * might, 1.9f * might, Any(0.8f, 1.4f), DustOf(place).Lerp(Colors.White, 0.30f) with { A = 0.8f }, brake: 3, fly: 0.2f);
                    }
                if (might > 0.8f) Lights(place, 5.5f * might, 0.25f, Warm * 0.6f);
                for (int n = 0, all = Some((int)(11 * might)); n < all; n++) Add(Kind.Spark, place, -way * Any(5, 20) * might + Around(7 * might) + Vector3.Up * Any(3, 10), 0.13f + 0.03f * might, 0, Any(0.25f, 0.65f), n % 3 == 0 ? WhiteHot : Ember);
                for (int n = 0; n < Some(2); n++) Add(Kind.Chip, place, -way * Any(2, 6) + Around(4) + Vector3.Up * Any(6, 10), 0.26f * might, 0, 1.7f, Iron, 0, Bottom(place) + 0.1f, 0.4f, more: 1.6f);
                Glares(Glare.Burn, place - way * 0.6f, 0.95f * might, WhiteHot, 0.1f, 1.8f); // where it went in
                for (int n = 0; n < Some(2); n++) Add(Kind.Smoke, place + Around(0.5f), Around(1.8f) + Vector3.Up * 3, 0.75f * might, 2.1f * might, Any(1, 1.9f), Soot with { A = 0.68f }, 0.1f, brake: 2.4f);
                break;
            case Struck.Stone:
                Glares(Glare.Petals, place, 2.8f * might, Warm * 1.4f);
                Blow(place, 2.8f * might, 0.7f, 0.3f, 0, -way * 3);
                for (int n = 0, all = Some((int)(5 * might)); n < all; n++) Add(Kind.Smoke, place + Around(0.6f), -way * Any(3, 9) * might + Around(2.6f), 0.6f * might, 2.0f * might, Any(0.9f, 1.8f), Plaster with { A = 0.66f }, brake: 2.8f);
                for (int n = 0, all = Some((int)(5 * might)); n < all; n++) Add(Kind.Chip, place, -way * Any(3, 9) + Around(4) + Vector3.Up * Any(2, 7), Any(0.12f, 0.26f) * might, 0, 1.8f, Plaster * Any(0.5f, 1), 0, Bottom(place) + 0.1f, 0.3f, more: 1.2f);
                break;
            default:
                Fountain(on, place, way, might);
                break;
        }
    }

    /// <summary>What is thrown out of the ground: two in three are nearly black, or nobody would see it on a brown field, and the third is the pale dust of the place.</summary>
    private static Color Soil(int n, Color dust) => n % 3 == 2 ? dust.Lerp(Colors.White, 0.22f) with { A = 1 } : new Color(0.024f, 0.017f, 0.011f);

    /// <summary>Earth goes up in a spout, clods fall out of it, and dust runs away over the ground.</summary>
    private void Fountain(Struck on, Vector3 place, Vector3 way, float might)
    {
        bool wet = on == Struck.WetSand;
        Color dust = wet ? Mud : DustOf(place), earth = wet ? Mud * 0.6f : (dust.Lerp(Clod, 0.6f)) with { A = 1 };
        float low = Bottom(place);
        // Dark soil that is thrown up in a fan, and pale dust around its foot: one of the two is seen on every ground.
        Glares(Glare.Petals, place + Vector3.Up * 0.3f, 2.8f * might, Warm * 1.5f);
        Blow(place + Vector3.Up * 0.6f, 2.2f * might, 0.5f, 0.6f);
        Lights(place, 5 * might, 0.2f, Warm * 0.5f);
        for (int n = 0, all = Math.Max(3, Some(6)); n < all; n++) Add(Kind.Spray, place, (Vector3.Up * (8 + 3.2f * n) + Around(1.4f + 0.6f * n) + way * 2.5f) * Mathf.Sqrt(might), (1.3f - 0.08f * n) * might, 1.1f * might, Any(0.9f, 1.25f), Soil(n, dust), brake: 1.3f);
        for (int n = 0, all = Some((int)(4 + 2 * might)); n < all; n++) Add(Kind.Smoke, place, (Around(7) with { Y = Any(0.4f, 3) } + way * 2) * Mathf.Sqrt(might), (0.55f + 0.05f * n) * might, 1.8f * might, Any(0.8f, 1.5f), dust.Lerp(Colors.White, 0.28f) with { A = 0.7f }, 0.03f, low, 3.2f, 0.2f);
        for (int n = 0, all = Some((int)(4 * might)); n < all; n++) Add(Kind.Chip, place + Vector3.Up * 0.4f, (Around(3.6f) + Vector3.Up * Any(5, 10) + way * 2) * Mathf.Sqrt(might), Any(0.11f, 0.24f) * might, 0, 1.6f, earth, 0, low + 0.08f, 0.2f, more: 1.2f);
        if (wet) for (int n = 0; n < Some(4); n++) Add(Kind.Spray, place, Around(3) + Vector3.Up * Any(5, 9), 0.5f * might, 1.2f, Any(0.5f, 0.8f), Foam with { A = 0.6f });
        if (might > 0.95f) Add(Kind.Ring, place + Vector3.Up * 0.3f, Vector3.Zero, 0.8f, 8.5f * might, 0.55f, dust with { A = 0.5f }, more: 0.5f, brake: 3);
    }

    /// <summary>Water stands up in a white column and falls back in a ring.</summary>
    private void Column(Vector3 place, float size)
    {
        Vector3 sea = place with { Y = _level + 0.1f };
        for (int n = 0, all = Math.Max(3, Some(5)); n < all; n++) Add(Kind.Spray, sea + Vector3.Up * n * 0.4f * size, Vector3.Up * (6 + 3.4f * n) * Mathf.Sqrt(size) + Around(0.7f), (0.95f - 0.09f * n) * size, 0.75f * size, Any(0.8f, 1.15f), Foam, brake: 1.1f);
        for (int n = 0, all = Some((int)(6 + 2 * size)); n < all; n++)
        {
            float angle = n * Mathf.Tau / all + Any(-0.3f, 0.3f);
            Add(Kind.Spray, sea, new Vector3(Mathf.Cos(angle) * 4.2f, Any(4, 7), Mathf.Sin(angle) * 4.2f) * Mathf.Sqrt(size), 0.55f * size, 0.9f * size, Any(0.6f, 1), Foam);
        }
        // A veil of drops that the wind takes, and a ring that runs out.
        if (size < 0.7f) return;
        for (int n = 0, all = Some(3); n < all; n++) Add(Kind.Smoke, sea + Vector3.Up * (2.5f + 2 * n) * size, Vector3.Up * 1.5f + Around(0.8f), 1.3f * size, 2.8f * size, Any(1.3f, 2.1f), Foam with { A = 0.22f }, 0.25f + 0.08f * n, brake: 1.5f);
        Add(Kind.Ring, sea + Vector3.Up * 0.1f, Vector3.Zero, 1, 9 * size, 1.1f, Foam with { A = 0.34f }, 0.1f, more: 0.5f, brake: 2.0f);
    }

    /// <summary>A small spout.</summary>
    private void Jet(Vector3 place, float size, int count)
    {
        for (int n = 0; n < count; n++) Add(Kind.Spray, place with { Y = _level } + Around(0.5f) with { Y = 0 }, Vector3.Up * Any(4, 8) * size, 0.4f * size, 0.6f * size, Any(0.45f, 0.7f), Foam, n * 0.06f);
    }

    /// <summary>A shell that bursts: a ball of fire, a front that runs over the ground, and what it tears out.</summary>
    /// <param name="size">1 is a blast of 6 m.</param>
    private void Boom(in Dress dress, Struck on, Vector3 place, Vector3 way, float size, bool burns)
    {
        bool great = size >= 1.25f;
        float low = Bottom(place);
        if (on == Struck.Water)
        {
            Column(place, 1.7f * size);
            Add(Kind.Light, place + Vector3.Up, Vector3.Zero, 7 * size, 0, 0.22f, Warm * 0.6f);
            Add(Kind.Ring, place with { Y = _level + 0.2f }, Vector3.Zero, 1, 13 * size, 0.8f, (Foam with { A = 0.6f }) * 0.8f, more: 0.4f, brake: 2.2f);
            return;
        }
        Color dust = on == Struck.WetSand ? Mud : on == Struck.Stone ? Plaster with { A = 0.6f } : DustOf(place);
        Glares(burns ? Glare.Petals : Glare.Ball, place + Vector3.Up * size, 4.2f * size, WhiteHot, life: 0.08f);
        Add(Kind.Light, place + Vector3.Up * 1.5f, Vector3.Zero, 10 * size, 0, 0.2f, Warm * 0.6f);
        // The front of the pressure: thin, bright and gone at once. Then the dust that it drags along.
        Add(Kind.Ring, place + Vector3.Up * 0.4f, Vector3.Zero, 1.2f * size, 34 * size, 0.22f, new Color(0.6f, 0.36f, 0.18f, 0.08f), more: 0.7f, brake: 2);
        if (on != Struck.Air)
        {
            Add(Kind.Ring, place + Vector3.Up * 0.35f, Vector3.Zero, 1.2f * size, 15 * size, 0.8f, dust with { A = 0.62f }, more: 0.55f, brake: 3);
            for (int n = 0, all = Some((int)(8 * size)); n < all; n++)
            {
                float angle = (n + _random.NextSingle()) * Mathf.Tau / all;
                Add(Kind.Smoke, place + Vector3.Up * 0.5f, new Vector3(Mathf.Cos(angle), 0.06f, Mathf.Sin(angle)) * Any(14, 22) * size, 0.7f * size, 2.6f * size, Any(0.9f, 1.7f), dust with { A = 0.5f }, 0.02f, low, 3.4f, 0.25f);
            }
        }
        // What burns runs wide and low over the ground; what only bursts throws a short fire up, and the earth after it.
        Blow(place + Vector3.Up * 0.5f * size, (burns ? 7.4f : 6.2f) * size, (burns ? 2.2f : 1.5f) * (great ? 1.25f : 1), burns ? 0.9f : 0.75f, 0.02f);
        if (great) Blow(place + Around(1.8f * size) + Vector3.Up * 2.2f * size, 4.8f * size, 1.8f, 0.8f, 0.12f, Vector3.Up * 4 * size);
        Lights(place, 11 * size, 0.4f, Warm * 0.65f);
        for (int n = 0, all = burns ? 9 : 0; n < all; n++)
        {
            Vector3 blown = burns ? Around(12 * size) with { Y = Any(0.5f, 3) } : Around(5 * size) + Vector3.Up * Any(4, 11) * size;
            Add(Kind.Fire, place + Around(0.7f * size) + Vector3.Up * 0.6f * size, blown, Any(0.7f, 1.2f) * size, (burns ? 2.9f : 2.5f) * size, burns ? Any(0.6f, 1.2f) : Any(0.25f, 0.5f), Colors.White, Any(0, 0.05f), low, 3);
        }
        if (!burns && on is not (Struck.Air or Struck.Steel))
            for (int n = 0, all = Some((int)(7 * size)); n < all; n++) Add(Kind.Smoke, place, (Vector3.Up * Any(9, 21) + Around(3.5f)) * Mathf.Sqrt(size), (0.6f + 0.06f * n) * size, 1.6f * size, Any(0.9f, 1.7f), dust.Lerp(Clod, 0.5f) with { A = 0.85f }, 0.02f, low, 2.8f, 0.1f);
        for (int n = 0, all = Some((int)(8 * size)); n < all; n++) Add(Kind.Spark, place + Vector3.Up, Around(15 * size) + Vector3.Up * Any(5, 14) * size, 0.12f * Mathf.Sqrt(size), 0, Any(0.4f, 0.95f), n % 4 == 0 ? WhiteHot : Ember);
        for (int n = 0, all = Some((int)(6 * size)); n < all; n++) Add(Kind.Chip, place + Vector3.Up * 0.5f, Around(6 * size) + Vector3.Up * Any(7, 14) * Mathf.Sqrt(size), Any(0.14f, 0.32f) * size, 0, 2, on is Struck.Steel or Struck.Air ? Iron : (dust.Lerp(Clod, 0.6f)) with { A = 1 }, 0, low + 0.1f, 0.15f, more: 1.3f);
        // Black smoke climbs out of the fire.
        for (int n = 0, all = Some((int)(6 * size)); n < all; n++) Add(Kind.Smoke, place + Around(0.8f * size) + Vector3.Up * size, Around(2.4f * size) + Vector3.Up * Any(4, 9) * size, Any(0.8f, 1.3f) * size, 2.2f * size, Any(1.3f, 2.4f) * (great ? 1.3f : 1), Soot.Lerp(dust, burns ? 0 : 0.15f) with { A = 0.8f }, Any(0.05f, 0.2f), low, 2.2f);
        if (great)
        {
            // Streaks of earth and fire that draw their own smoke.
            for (int n = 0, all = Some(7); n < all; n++)
            {
                float angle = (n + _random.NextSingle()) * Mathf.Tau / all;
                Vector3 up = new Vector3(Mathf.Cos(angle), Any(0.7f, 1.5f), Mathf.Sin(angle)) * Any(5, 8) * size;
                Add(Kind.Ribbon, place + up * 0.15f, up, 0.35f * size, 0.9f, Any(0.8f, 1.4f), Soot.Lerp(dust, 0.5f) with { A = 0.6f }, 0.05f, brake: _random.NextSingle());
            }
            Comets(place + Vector3.Up, 5, 15 * Mathf.Sqrt(size), size);
        }
        if (burns && on != Struck.Air) for (int n = 0; n < Some(3); n++) Flame(place + Around(2.8f * size) with { Y = 0.1f }, (n == 0 ? Any(2.0f, 2.8f) : Any(0.9f, 1.7f)) * Mathf.Sqrt(size), Any(1.4f, 2.8f), Any(0.3f, 0.9f));
    }

    /// <summary>A shell for aircraft bursts in the air: a spark, and a black flower that hangs there.</summary>
    private void AirBurst(Vector3 place, float size, in Dress dress)
    {
        Vector3 at = place + Around(4.5f);
        Glares(Glare.Splinters, at, 2.6f * size, dress.Hot);
        Add(Kind.Light, at, Vector3.Zero, 3.6f * size, 0, 0.14f, dress.Hot * 0.5f);
        for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, at + Around(0.6f), Around(14), 1.2f * size, 2.1f * size, Any(1.9f, 2.9f), Soot with { A = 0.9f }, 0.02f, brake: 4, fly: 0.15f); // black on both sides, or nobody sees it over the ground
        for (int n = 0; n < Some(4); n++) Add(Kind.Spark, at, Around(9), 0.06f, 0, Any(0.15f, 0.3f), Ember);
    }

    /// <summary>A torpedo: the sea lifts the ship, breaks open and stands up as high as its mast.</summary>
    private void Torpedoed(Vector3 place, float might)
    {
        Vector3 sea = place with { Y = _level + 0.2f };
        Add(Kind.Light, sea, Vector3.Zero, 9 * might, 0, 0.3f, new Color(0.7f, 0.95f, 1.1f) * 0.7f);
        Add(Kind.Ring, sea, Vector3.Zero, 1.5f, 22 * might, 0.9f, (Foam with { A = 0.7f }) * 0.85f, more: 0.35f, brake: 2.4f);
        Column(place, 2.3f * might);
        for (int n = 0, all = Some(12); n < all; n++) Add(Kind.Spray, sea + Around(1.4f) with { Y = 0 }, Vector3.Up * Any(14, 32) * Mathf.Sqrt(might) + Around(2.6f), Any(1.4f, 2.3f), 2.0f, Any(1.1f, 1.8f), Foam, 0.05f, brake: 1);
        for (int n = 0; n < 3; n++) Add(Kind.Fire, sea + Vector3.Up + Around(0.8f), Vector3.Up * Any(3, 6) + Around(2), 0.9f, 2.2f, Any(0.3f, 0.5f), Colors.White, 0.04f);
        for (int n = 0, all = Some(6); n < all; n++)
        {
            float angle = n * Mathf.Tau / all;
            Add(Kind.Smoke, sea, new Vector3(Mathf.Cos(angle), 0.05f, Mathf.Sin(angle)) * Any(9, 13), 1, 2.4f, Any(1.1f, 1.8f), Foam with { A = 0.42f }, 0.1f, _level, 2.4f, 0.2f);
        }
    }

    /// <summary>A charge of light bursts: it burns through, throws arcs and leaves a glowing spot. No smoke to speak of.</summary>
    private void Seared(in Dress dress, Struck on, Vector3 place, Vector3 way, float might)
    {
        if (on == Struck.Water)
        {
            Jet(place, 1.1f * might, 4);
            for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, place with { Y = _level }, Around(1.5f) + Vector3.Up * Any(1, 4), 0.7f * might, 1.8f, Any(0.8f, 1.5f), Steam with { A = 0.5f });
            Add(Kind.Light, place, Vector3.Zero, 5 * might, 0, 0.22f, dress.Shot * 0.5f);
            return;
        }
        Glares(Glare.Cross, place, 4.0f * might, dress.Shot * 1.1f);
        Add(Kind.Light, place, Vector3.Zero, 4.6f * might, 0, 0.16f, dress.Shot * 0.35f);
        Lights(place, 7 * might, 0.3f, dress.Shot * 0.3f);
        Add(Kind.Ring, place - Vector3.Up, Vector3.Zero, 0.8f, 15 * might, 0.24f, (dress.Shot * 0.6f) with { A = 0.08f }, more: 0.6f, brake: 2.6f);
        for (int n = 0, all = Some((int)(8 * might)); n < all; n++) Add(Kind.Spark, place, -way * Any(2, 10) + Around(8 * might) + Vector3.Up * 4, 0.09f, 0, Any(0.2f, 0.5f), n % 2 == 0 ? Pale(dress.Shot, 0.5f) : dress.Shot);
        for (int n = 0; n < Some(3); n++)
        {
            Vector3 to = Around(1).Normalized() * Any(1.6f, 3) * might;
            Add(Kind.Bolt, place, to, 0.5f * might, 0, 0.13f, dress.Shot * 0.7f, n * 0.05f);
        }
        if (on is Struck.Steel or Struck.Air or Struck.Stone) Glares(Glare.Burn, place - way * 0.6f, 1.15f * might, WhiteHot, 0.1f, 1.4f);
        else Add(Kind.Light, place, Vector3.Zero, 2.4f * might, 0, 1.0f, dress.Shot * 0.6f, 0.1f); // soil does not glow orange
        if (on is Struck.Steel or Struck.Air) 
        {
            // Paint and rubber burn where it struck, and the smoke tells for two seconds who was hit.
            Add(Kind.Smoke, place, Vector3.Up * 2.4f, 0.7f * might, 1.9f * might, 1.5f, Haze with { A = 0.55f }, 0.1f);
            Add(Kind.Smoke, place - way * 0.4f, Vector3.Up * 3.2f, 0.55f * might, 2.2f * might, 2.0f, Soot with { A = 0.5f }, 0.28f, brake: 1.2f);
        }
        else for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, place, Vector3.Up * Any(3, 7) + Around(1.6f), 0.5f * might, 1.5f * might, Any(0.6f, 1.1f), on == Struck.Stone ? Plaster with { A = 0.5f } : DustOf(place) with { A = 0.5f }, brake: 3);
    }
}
