using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Weapons that look like no other: lightning, flame, cold, pulses, great mortars, salvos of ships, nets, blades and fireworks.
public partial class Effects
{
    private static readonly Color Turquoise = new(0.20f, 1.55f, 1.45f);
    private static readonly Color Violet = new(0.26f, 0.30f, 1.5f), Ice = new(0.62f, 0.84f, 1f, 0.55f), Azure = new(0.35f, 0.75f, 1.5f), Shard = new(0.75f, 1.0f, 1.15f), Frosty = new(0.55f, 1.25f, 1.7f);
    private static readonly Color[] Festive = [new(1.9f, 0.35f, 0.25f), new(1.9f, 1.3f, 0.3f), new(0.3f, 1.7f, 0.6f), new(0.5f, 0.8f, 2f), new(1.6f, 0.5f, 1.7f)];

    /// <summary>Returns whether it has drawn the shot.</summary>
    private bool ShotOfItsOwn(Weapon gun, in Dress dress, Vector3 from, Vector3 way, float length, ReadOnlySpan<Round> rounds)
    {
        Vector3 side = new Vector3(way.Z, 0, -way.X).Normalized();
        bool low = from.Y - Bottom(from) < 5.5f;
        switch (gun.Flight)
        {
            case Flight.Lightning: Lightning(from, from + way * length, Math.Clamp(gun.Damage / 115f, 0.8f, 1.1f)); return true;
            case Flight.Flame when gun.DamageType == DamageType.Fire: Flames(from, way, length, dress); return true;
            case Flight.Flame: Cold(from, way, length); return true;
            case Flight.Beam: Ray(gun, dress, from, from + way * length); return true;
            case Flight.Lob when gun.Volley == 1:
                // The whole pit goes up in smoke.
                Vector3 steep = (way + Vector3.Up * 2.4f).Normalized();
                Muzzle(dress, from, steep, side, 2.3f, 0, true);
                Add(Kind.Light, from + Vector3.Up * 3, Vector3.Zero, 14, 0, 0.32f, Warm);
                for (int n = 0; n < Some(9); n++) Add(Kind.Smoke, from + steep * n * 0.8f, steep * (7 + 3.2f * n) + Around(3), 1.4f, 3.2f, Any(1.8f, 3.2f), Haze, brake: 2.2f);
                Vector3 pit = @from with { Y = Bottom(from) + 0.5f };
                Add(Kind.Ring, pit, Vector3.Zero, 3, 42, 0.8f, DustOf(pit) with { A = 0.6f }, more: 0.4f, brake: 2.4f);
                for (int n = 0, all = Some(14); n < all; n++) Add(Kind.Smoke, pit, new Vector3(Mathf.Sin(n * Mathf.Tau / all), 0.08f, Mathf.Cos(n * Mathf.Tau / all)) * Any(19, 28), 1.4f, 3.2f, Any(1, 1.8f), DustOf(pit) with { A = 0.6f }, 0.03f, pit.Y, 2.6f, 0.3f);
                return true;
        }
        if (gun.Puts?.Look == ConditionLook.Sparks)
        {
            // A pulse has no shell: rings of light run along the way to where it lands.
            float flies = rounds.Length > 0 ? rounds[0].Flies : 0.3f;
            for (int n = 0; n < 3; n++) Add(Kind.Tracer, from + Vector3.Up * n * 0.5f, way * length, 1.3f - n * 0.3f, 0, flies + 0.05f, Azure * (0.7f + 0.3f * n), n * 0.03f, fly: flies, more: 5);
            Glares(Glare.Cross, from, 5, Azure);
            Add(Kind.Light, from, Vector3.Zero, 9, 0, 0.22f, Azure * 0.5f);
            Add(Kind.Ring, @from with { Y = Bottom(from) + 0.6f }, Vector3.Zero, 1, 24, 0.5f, (Azure * 0.7f) with { A = 0.05f }, more: 0.18f, brake: 2.2f);
            return true;
        }
        if (gun.Puts?.Look is ConditionLook.Frost or ConditionLook.Ice && gun.Flight == Flight.Bolt || gun.Id == "ice-lance") { IceShot(from, way, length, rounds, gun.Id == "ice-lance" ? 1.5f : 1.1f); return true; }
        switch (gun.Id)
        {
            case "light-blade":
                // Three sweeps of light around her.
                for (int n = 0; n < 2; n++) Add(Kind.Slash, from + Vector3.Up * (0.4f - 0.7f * n), n == 0 ? way : way.Rotated(Vector3.Up, 0.9f), 4.4f, 1.4f, 0.24f, dress.Shot, n * 0.13f);
                Glares(Glare.Splinters, from + way * length, 2.4f, dress.Hot, 0.05f);
                Sparks(from + way * (length - 1.2f) + Vector3.Up * 1.5f, 16, 13, new Color(2.1f, 1.5f, 0.7f));
                // The cut glows in the steel for a while.
                Vector3 cut = side * 1.5f + Vector3.Up * 0.3f;
                Add(Kind.Beam, from + way * (length - 1.6f) + Vector3.Up * 0.7f - cut, cut * 2, 0.30f, 0, 1.0f, new Color(1.7f, 0.42f, 0.05f), 0.06f);
                return true;
            case "clay-crossbow":
                // A bolt of burnt clay: no fire at all, a string that snaps, and a thick shaft with a red tip.
                float fast = rounds.Length > 0 ? rounds[0].Flies : 0.2f;
                foreach (int to in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Tracer, from + side * to * 0.7f, way * length - side * to * 0.7f, 0.16f, 0, fast + 0.04f, dress.Shot, fly: fast, more: 4);
                Add(Kind.Ribbon, from, way * length, 0.12f, 0.4f, 0.5f, new Color(0.72f, 0.45f, 0.30f, 0.4f), fast * 0.5f, brake: _random.NextSingle());
                for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, from, way * Any(1, 4) + Around(1.4f), 0.35f, 1, 0.6f, new Color(0.62f, 0.36f, 0.22f, 0.5f), brake: 3);
                return true;
            case "bristle-guns":
                // Many barrels at once, from all over the dome, and they meet at the target.
                for (int n = 0; n < 12; n++)
                {
                    Vector3 start = from + side * Any(-2.6f, 2.6f) + Vector3.Up * Any(-1.4f, 0.8f), end = from + way * length + Around(2.6f);
                    float wait = Any(0, 0.7f), flies = Math.Max(0.05f, length / 300);
                    Add(Kind.Tracer, start, end - start, 0.08f, 0, flies + 0.12f, dress.Shot, wait, fly: flies + 0.08f, more: 7);
                    Add(Kind.Flash, start, (end - start).Normalized() * 2, 0.4f, 0, 0.06f, dress.Hot, wait);
                }
                Add(Kind.Light, from, Vector3.Zero, 5.5f, 0, 0.75f, dress.Hot * 0.3f);
                return true;
            case "swell-guns" or "keep-guns" or "chain-guns" or "link-gun":
                Broadside(gun, dress, from, way, side, rounds);
                return true;
            case "harpoons":
                // Compressed air: a white breath to both sides, no fire.
                for (int n = 0; n < Some(8); n++) Add(Kind.Smoke, from, side * (n % 2 * 2 - 1) * Any(3, 7) + way * Any(1, 6), 0.45f, 1.7f, Any(0.5f, 1.0f), new Color(0.86f, 0.90f, 0.93f, 0.5f), brake: 3.5f);
                Add(Kind.Flash, from, way * 2.2f, 0.5f, 0, 0.07f, dress.Hot * 0.6f);
                return true;
            case "snare-hold":
                // It closes: ropes with green light tighten around the hull, and the water boils between the floats.
                Vector3 hull = from + way * Math.Min(length, 6), sea = @from with { Y = Bottom(from) + 0.3f };
                Color green = new(0.35f, 1.6f, 0.6f);
                for (int n = 0; n < 8; n++)
                {
                    Vector3 float_ = sea + new Vector3(Mathf.Sin(n * Mathf.Tau / 8), 0, Mathf.Cos(n * Mathf.Tau / 8)) * 3.4f;
                    Add(Kind.Beam, float_ + Vector3.Up * 0.8f, hull - float_ + Vector3.Up * 0.6f, 0.13f, 0, 0.7f, green * 0.8f, n * 0.03f);
                    Add(Kind.Spray, float_, (hull - float_) * 0.5f + Vector3.Up * Any(3, 6), 0.7f, 1.4f, Any(0.5f, 0.9f), Foam, n * 0.03f);
                }
                Add(Kind.Ring, sea, Vector3.Zero, 1, 8, 0.6f, Foam with { A = 0.7f }, more: 0.4f);
                Add(Kind.Light, sea + Vector3.Up, Vector3.Zero, 4, 0, 0.6f, green * 0.22f);
                Glares(Glare.Cross, from + Vector3.Up, 2.2f, green, life: 0.3f);
                return true;
            case "talon-charge":
                // The young of the great bird spits three thin feathers of light, one after the other. Fly draws them on their way.
                if (rounds.Length > 0 && rounds[0].From is { } beak) from = beak;
                for (int n = 0; n < 3; n++) Add(Kind.Flash, from, way * (1.9f + 0.4f * n), 0.30f, 0, 0.07f, Turquoise, n * 0.05f);
                Glares(Glare.Cross, from + way * 0.2f, 1.1f, Turquoise);
                Add(Kind.Light, from, Vector3.Zero, 2.4f, 0, 0.16f, Turquoise * 0.35f);
                for (int n = 0; n < Some(5); n++) Add(Kind.Spark, from, way * Any(5, 11) + Around(2.5f), 0.05f, 0, Any(0.15f, 0.3f), Turquoise);
                return true;
            case "depth-charges":
                Add(Kind.Flash, from, Vector3.Up * 3 + way * 2, 0.9f, 0, 0.1f, dress.Hot);
                for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, from, way * Any(2, 6) + Vector3.Up * Any(2, 6), 0.6f, 1.6f, Any(0.6f, 1.1f), dress.Smoke, brake: 3);
                return true;
        }
        return false;
    }

    /// <summary>The heavy guns of a ship, one after another. The smoke rolls over the bow, and the pressure whips the sea.</summary>
    private void Broadside(Weapon gun, in Dress dress, Vector3 from, Vector3 way, Vector3 side, ReadOnlySpan<Round> rounds)
    {
        float might = gun.Id switch { "swell-guns" => 2.0f, "keep-guns" => 1.5f, _ => 0.9f };
        for (int n = 0; n < rounds.Length; n++)
        {
            // The guns of the long ship stand far behind each other.
            Vector3 end = from + side * (gun.Id == "swell-guns" ? (n - (rounds.Length - 1) / 2f) * 1.2f : (n % 2 - 0.5f) * 1.1f) - (gun.Id == "chain-guns" ? way * (n / 2 - 1) * 8.5f : Vector3.Zero);
            bool lob = gun.Flight == Flight.Lob;
            Muzzle(dress, end, lob ? (way + Vector3.Up * 0.5f).Normalized() : way, side, might, rounds[n].Wait, true);
            if (lob) continue; // its shells are drawn on their way
            Add(Kind.Tracer, end, rounds[n].To - end, 0.12f + 0.09f * might, 0, rounds[n].Flies + 0.04f, Pale(dress.Shot, 0.25f), rounds[n].Wait, fly: rounds[n].Flies, more: 10);
            if (might > 1.2f) Add(Kind.Ribbon, end, rounds[n].To - end, 0.2f, 0.8f, 0.7f, new Color(0.86f, 0.88f, 0.9f, 0.34f), rounds[n].Wait + rounds[n].Flies * 0.6f, brake: _random.NextSingle());
        }
    }

    /// <summary>A light ray. It is there at once, stays a moment, and burns where it ends.</summary>
    private void Ray(Weapon gun, in Dress dress, Vector3 from, Vector3 to)
    {
        if (gun.Damage < 60)
        {
            // Four in a second: each stays until the next one is there, so one sees a single thick ray that trembles, and what it heats.
            float breath = 0.9f + 0.2f * _random.NextSingle();
            Add(Kind.Beam, from, to - from, 0.62f * breath, 0, 0.30f, dress.Shot * 0.55f);
            Add(Kind.Beam, from, to - from, 0.24f * breath, 0, 0.27f, Pale(dress.Shot, 0.7f));
            Glares(Glare.Cross, from, 1.7f * breath, dress.Shot, life: 0.26f);
            Glares(Glare.Splinters, to, 2.6f * breath, dress.Shot, life: 0.22f);
            Add(Kind.Light, from, Vector3.Zero, 4f, 0, 0.30f, dress.Shot * 0.32f);
            Add(Kind.Light, to, Vector3.Zero, 3.4f, 0, 0.30f, dress.Shot * 0.6f);
            Sparks(to, Some(3), 8, Pale(dress.Shot, 0.6f));
            return;
        }
        Beam(from, to, dress.Shot, 1.6f, 0.45f);
        // What it has burnt glows for a while, and small flames stand on it.
        Vector3 burnt = to + Vector3.Up * 1.3f, seam = new Vector3(from.Z - to.Z, 0, to.X - from.X).Normalized() * 1.7f;
        Add(Kind.Beam, burnt - seam, seam * 2, 0.34f, 0, 1.7f, new Color(2.0f, 0.62f, 0.10f), 0.2f);
        for (int n = 0; n < Some(4); n++) Flame(burnt + seam * Any(-0.8f, 0.8f), Any(1.0f, 1.5f), Any(1.0f, 1.7f), 0.25f + n * 0.14f);
    }

    /// <summary>A laser: a straight line that is there at once, white hot inside, with light that runs along it, and a glow where it burns.</summary>
    /// <param name="strength">How wide it is: a beam that gets hotter grows.</param>
    public void Beam(Vector3 from, Vector3 to, Color colour, float strength = 1, float life = 0.22f)
    {
        var glow = new Color(colour.R * 0.6f, colour.G * 0.9f, colour.B * 1.6f);
        Add(Kind.Beam, from, to - from, 0.46f * strength, 0, life, glow * 0.8f);
        Glares(Glare.Cross, from, 1.9f * strength, glow);
        Glares(Glare.Splinters, to, 2.8f * strength, glow);
        Add(Kind.Light, to, Vector3.Zero, 2.6f * strength, 0, life, glow * 0.55f);
        Add(Kind.Light, to, Vector3.Zero, 1.3f * strength, 0, life + 0.6f, new Color(1.6f, 0.55f, 0.12f), life * 0.5f); // what it has burnt glows on
        for (int n = 0, all = Some((int)(5 * strength)); n < all; n++) Add(Kind.Spark, to, Around(6) + Vector3.Up * Any(2, 7), 0.08f, 0, Any(0.25f, 0.5f), new Color(1.8f, 1.3f, 0.7f), Any(0, life * 0.6f));
        for (int n = 0, all = Some((int)(2 * strength)); n < all; n++) Add(Kind.Smoke, to, Vector3.Up * Any(2, 4) + Around(0.8f), 0.35f * strength, 1.2f, Any(0.7f, 1.2f), Haze with { A = 0.4f }, life * 0.4f);
    }

    /// <summary>A crooked line that is there at once, twice, each time another one.</summary>
    /// <param name="strength">1 for a strike, less for a small one.</param>
    public void Lightning(Vector3 from, Vector3 to, float strength, int times = 2)
    {
        Vector3 way = to - from;
        float length = way.Length();
        if (length < 0.2f || !InView(from) && !InView(to)) return;
        int parts = Math.Clamp((int)(length / 1.9f), 5, 24);
        for (int time = 0; time < times; time++)
        {
            Vector3 last = from;
            for (int n = 1; n <= parts; n++)
            {
                float part = n / (float)parts, loose = Math.Min(2.4f, length * 0.07f) * 3 * part * (1 - part) * Any(0.3f, 1.3f) + 0.2f;
                Vector3 next = n == parts ? to : from + way * part + new Vector3(Any(-1, 1), Any(-1, 1), Any(-1, 1)) * loose;
                Add(Kind.Bolt, last, (next - last) * 1.04f, (1.25f - 0.6f * part) * strength, 0, 0.15f, Violet, time * 0.11f);
                // Side branches that end in the air.
                if (strength > 0.75f && n < parts && _random.NextSingle() < 0.18f * Calm) Add(Kind.Bolt, next, way / length * Any(1, 3) + Around(2.8f), 0.45f, 0, 0.11f, Violet, time * 0.10f);
                last = next;
            }
        }
        for (int time = 0; time < times; time++) Glares(Glare.Crooked, from, 3 * strength, Violet * 1.2f, time * 0.11f);
        for (int time = 0; time < times; time++) Glares(Glare.Crooked, to, 4.4f * strength, Violet * 1.4f, time * 0.11f);
        Add(Kind.Light, to, Vector3.Zero, 5 * strength, 0, 0.26f, Violet * 0.5f);
        // It runs away over the ground.
        for (int n = 0, all = strength > 0.75f ? Some(4) : 1; n < all; n++)
        {
            float angle = (n + _random.NextSingle()) * Mathf.Tau / all;
            Add(Kind.Bolt, to + Vector3.Down * 0.8f, new Vector3(Mathf.Cos(angle), Any(-0.1f, 0.15f), Mathf.Sin(angle)) * Any(1.8f, 3.6f) * strength, 0.42f * strength, 0, 0.12f, Violet, 0.05f + n * 0.04f);
        }
        for (int n = 0, all = Some((int)(7 * strength)); n < all; n++) Add(Kind.Spark, to, Around(8) + Vector3.Up * Any(2, 7), 0.08f, 0, Any(0.25f, 0.6f), new Color(0.9f, 1, 1.9f));
        if (strength > 0.75f) for (int n = 0; n < Some(2); n++) Add(Kind.Smoke, to, Vector3.Up * Any(1, 3), 0.5f, 1.4f, Any(0.7f, 1.2f), Haze with { A = 0.4f }, 0.1f);
    }

    /// <summary>Burning fuel out of a nozzle, for half a second: it leaves thin and bright, rolls over the ground and ends in black smoke.</summary>
    private void Flames(Vector3 from, Vector3 way, float length, in Dress dress)
    {
        const float life = 0.8f;
        float speed = length * 1.6f / (1 - Mathf.Exp(-1.6f * life)), low = Bottom(from);
        Add(Kind.Flash, from, way * length * 0.38f, 0.6f, 0, 0.5f, dress.Hot);
        for (int n = -9; n < 17; n++) // the first ones stand in the air already, so it is closed from the first moment
        {
            Vector3 aim = (way + new Vector3(Any(-0.07f, 0.07f), Any(-0.05f, 0.05f), Any(-0.07f, 0.07f))) * speed * Any(0.78f, 1.02f);
            Add(Kind.Fire, from + way * (n < 0 ? length * -n * 0.09f : Any(0, 1.5f)), n < 0 ? aim * (1 + n * 0.1f) : aim, n < 0 ? 0.7f - n * 0.2f : 0.95f, 5.4f, life * Any(0.8f, 1.12f), Colors.White, Math.Max(0, n) * 0.0295f, low);
        }
        for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, from + way * length * Any(0.55f, 1), way * 4 + Vector3.Up * Any(3, 6), 1.1f, 2.4f, Any(1.1f, 2), Soot with { A = 0.6f }, 0.35f + n * 0.1f);
        for (int n = 0; n < Some(4); n++) Add(Kind.Spark, from, way * speed * Any(0.5f, 0.9f) + Around(4), 0.08f, 0, Any(0.4f, 0.8f), Ember, n * 0.1f);
        Add(Kind.Light, from + way * length * 0.45f, Vector3.Zero, 7, 0, 0.6f, Warm * 0.5f);
        Add(Kind.Light, from + way * length * 0.9f, Vector3.Zero, 6, 0, 0.6f, Warm * 0.5f, 0.2f);
    }

    /// <summary>A stream of cold: white breath, needles of ice, and mist that creeps over the ground.</summary>
    private void Cold(Vector3 from, Vector3 way, float length)
    {
        const float life = 0.75f;
        float speed = length * 1.6f / (1 - Mathf.Exp(-1.6f * life));
        Vector3 end = from + way * length;
        float low = Bottom(end);
        Add(Kind.Ribbon, from, way * length, 0.55f, 1.6f, 0.75f, Ice with { A = 0.42f }, brake: _random.NextSingle());
        for (int n = -4; n < 15; n++)
        {
            Vector3 aim = (way + new Vector3(Any(-0.13f, 0.13f), Any(-0.03f, 0.05f), Any(-0.13f, 0.13f))) * speed * Any(0.75f, 1.02f);
            Add(Kind.Smoke, from + way * (n < 0 ? length * (5 + n) * 0.09f : Any(0, 1.5f)), aim, 0.75f, 7.0f, life * Any(0.8f, 1.1f), Ice, Math.Max(0, n) * 0.033f, low, fly: 0);
        }
        for (int n = 0; n < Some(12); n++) Add(Kind.Spark, from, way * speed * Any(0.6f, 0.95f) + Around(4), 0.13f, 0, Any(0.35f, 0.7f), new Color(1.2f, 1.7f, 2.1f), n * 0.07f);
        for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, end, new Vector3(Any(-5, 5), 0, Any(-5, 5)), 0.9f, 2, Any(0.9f, 1.6f), Ice with { A = 0.4f }, 0.3f + n * 0.08f, low, 2, 0.05f);
        Glares(Glare.Crystal, from, 1.8f, Frosty * 0.8f);
        Add(Kind.Light, end, Vector3.Zero, 4.5f, 0, 0.55f, Frosty * 0.3f, 0.2f);
    }

    /// <summary>A lance of ice: pale blue, with snow that falls out of its way.</summary>
    private void IceShot(Vector3 from, Vector3 way, float length, ReadOnlySpan<Round> rounds, float might)
    {
        float flies = rounds.Length > 0 ? rounds[0].Flies : 0.2f;
        Add(Kind.Tracer, from, way * length, 0.40f * might, 0, flies + 0.05f, Frosty, fly: flies, more: 7);
        Add(Kind.Tracer, from, way * length, 0.16f * might, 0, flies + 0.05f, new Color(1.9f, 2.1f, 2.2f), fly: flies, more: 5);
        Glares(Glare.Crystal, from, 3 * might, Frosty);
        Add(Kind.Light, from, Vector3.Zero, 5 * might, 0, 0.2f, Frosty * 0.4f);
        Add(Kind.Ribbon, from, way * length, 0.2f * might, 0.9f, 1.1f, Ice with { A = 0.5f }, flies * 0.5f, brake: _random.NextSingle());
        for (int n = 0; n < Some(7); n++) Add(Kind.Spray, from + way * length * (n + 0.5f) / 7, Around(1.2f), 0.5f, 0.8f, Any(0.5f, 1), new Color(0.85f, 0.97f, 1), flies * n / 7);
        for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, from, way * Any(3, 9) + Around(1), 0.5f, 1.5f, Any(0.6f, 1), Ice, brake: 3, fly: 0);
    }

    // ---- Where they land ----

    private bool LandOfItsOwn(Weapon gun, in Dress dress, Struck on, Vector3 place, Vector3 way)
    {
        bool wet = on == Struck.Water;
        if (gun.Puts?.Look == ConditionLook.Sparks)
        {
            // A front of light that runs out as far as the pulse works.
            float wide = gun.Blast / 1000f;
            Vector3 on_ = place with { Y = Bottom(place) + 0.7f };
            for (int n = 0; n < 2; n++) Add(Kind.Ring, on_, Vector3.Zero, 0.8f, wide * 2.3f, 0.62f, (Azure * (3.6f - 1.4f * n)) with { A = 0.45f }, n * 0.12f, more: 0.3f, brake: 2.1f);
            Glares(Glare.Crooked, place, wide * 0.7f, Azure);
            Add(Kind.Light, place, Vector3.Zero, wide * 0.5f, 0, 0.2f, Azure * 0.4f);
            for (int n = 0; n < 4; n++) Lightning(place, place + new Vector3(Any(-1, 1), Any(-0.05f, 0.25f), Any(-1, 1)) * wide, 0.5f, 1);
            return true;
        }
        if (gun.Id == "ice-lance" || gun.Flight == Flight.Bolt && gun.Puts?.Look is ConditionLook.Frost or ConditionLook.Ice) { Shatter(place, way, 1.1f, wet); return true; }
        switch (gun.Id)
        {
            case "frost-bombs":
                Shatter(place, Vector3.Zero, 2.2f, wet);
                Add(Kind.Ring, place with { Y = Bottom(place) + 0.5f }, Vector3.Zero, 1.5f, 26, 0.9f, new Color(0.8f, 0.92f, 1, 0.6f), more: 0.6f, brake: 2.4f);
                return true;
            case "wreck-fire":
                for (int n = 0; n < Some(9); n++)
                {
                    Vector3 at = place + Around(gun.Blast / 1000f * 0.6f) with { Y = 0.4f };
                    Flame(at, Any(1.2f, 2.4f), Any(0.8f, 1.5f), Any(0, 0.4f));
                    if (n % 2 == 0) Add(Kind.Smoke, at + Vector3.Up * 2, Vector3.Up * Any(4, 8) + Around(1), Any(1.2f, 2.2f), 2, Any(1.8f, 3.2f), Soot, Any(0, 0.4f));
                }
                Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 16, 0, 0.6f, Warm * 0.6f);
                return true;
            case "airship-wreck":
                if (wet) Splash(place, 7); else Explode(place, 3);
                for (int n = 0; n < 4; n++) Explode(place + Around(8) with { Y = 1 }, 1.4f);
                return true;
            case "ground-fire" or "furnace-hammer" or "snare-hold" or "light-blade": return true; // they have their own place elsewhere
            case "land-mine" or "sea-mine": return true;
            case "depth-charges" when wet:
                // It goes off under water: the sea rises in one white column.
                Torpedoed(place, 1.1f);
                return true;
            case "firework-rockets":
                int tone = _random.Next(Festive.Length);
                Color colour = Festive[tone], second = Festive[(tone + 2) % Festive.Length];
                Vector3 high = place + Vector3.Up * Any(4, 11) + Around(4) with { Y = 0 };
                Glares(Glare.Petals, high, 4, colour);
                Add(Kind.Light, high, Vector3.Zero, 4.5f, 0, 0.2f, colour * 0.35f);
                for (int n = 0, all = Some(26); n < all; n++) Add(Kind.Spark, high, Globe() * Any(19, 23) + Vector3.Up * 3, 0.20f, 0, Any(0.7f, 1.2f), n % 3 == 0 ? second : colour);
                for (int n = 0, all = Some(10); n < all; n++) Add(Kind.Light, high, Globe() * 15 + Vector3.Up * 2, 1.0f, 0.2f, Any(0.7f, 1.1f), n % 2 == 0 ? second : colour);
                if (wet) Jet(place, 0.9f, 3); else Add(Kind.Smoke, place, Vector3.Up * 2, 0.8f, 1.5f, Any(0.7f, 1.3f), Haze with { A = 0.5f });
                return true;
        }
        if (gun is { Flight: Flight.Bomb, Blast: >= 10_000 } && !wet)
        {
            // The heavy bombs of an airship: smoke that is seen from far.
            float heavy = gun.Blast / 6000f;
            Boom(dress, on, place, way, heavy, false);
            for (int n = 0; n < Some(6); n++) Add(Kind.Smoke, place + Around(heavy) + Vector3.Up * 3, Around(1.5f) + Vector3.Up * Any(8, 15), Any(2.2f, 3.4f), 2.6f, Any(2.5f, 4.5f), Soot, Any(0.1f, 0.5f), brake: 1.2f);
            return true;
        }
        return false;
    }

    /// <summary>A way to any side, of length 1.</summary>
    private Vector3 Globe()
    {
        float up = Any(-1, 1), turn = Any(0, Mathf.Tau), flat = Mathf.Sqrt(1 - up * up);
        return new Vector3(flat * Mathf.Cos(turn), up, flat * Mathf.Sin(turn));
    }

    /// <summary>Dust and small pieces that a magnet pulls along.</summary>
    /// <param name="to">Where the magnet is.</param>
    public void Drags(Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        for (int n = 0; n < Some(12); n++) Add(Kind.Chip, from + Around(2.4f) - Vector3.Up, way * Any(0.35f, 0.7f) + Vector3.Up * Any(4, 7), Any(0.25f, 0.45f), 0, Any(0.9f, 1.4f), Iron, n * 0.06f, Bottom(from) + 0.1f, 0.2f, more: 1.5f);
        for (int n = 0; n < Some(8); n++) Add(Kind.Smoke, from + Around(2) with { Y = -1.2f }, way * Any(0.3f, 0.6f), 1.1f, 2.6f, Any(0.9f, 1.5f), DustOf(from).Lerp(Colors.White, 0.25f) with { A = 0.75f }, n * 0.08f, Bottom(from), 0.8f, 0.1f);
    }

    /// <summary>Ice breaks: needles fly, cold mist lies on the ground.</summary>
    private void Shatter(Vector3 place, Vector3 way, float might, bool wet)
    {
        float low = Bottom(place);
        Glares(Glare.Crystal, place, 3.8f * might, Frosty);
        Add(Kind.Light, place, Vector3.Zero, 5.5f * might, 0, 0.35f, Frosty * 0.4f);
        for (int n = 0, all = Some((int)(8 * might)); n < all; n++) Add(Kind.Chip, place, Around(8) - way * 3 + Vector3.Up * Any(4, 10), Any(0.18f, 0.34f) * might, 0, 1.7f, Shard, 0, low + 0.08f, 0.3f, more: 2.4f);
        for (int n = 0, all = Some((int)(6 * might)); n < all; n++) Add(Kind.Spark, place, Around(15) + Vector3.Up * 4, 0.15f, 0, Any(0.3f, 0.6f), new Color(1.1f, 1.7f, 2.1f));
        for (int n = 0, all = Some((int)(6 * might)); n < all; n++) Add(Kind.Smoke, place, new Vector3(Any(-9, 9), Any(0, 4), Any(-9, 9)), 0.8f * might, 2.2f * might, Any(1, 1.9f), Ice, 0, low, 2.6f, 0.08f);
        if (wet) Jet(place, might, 3);
    }
}
