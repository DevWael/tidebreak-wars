using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a man holds in his hands. It is small: a flash no longer than his arm, a line as thin as a thread for some of the shots only, a case
// that flies, and dust where it hits. The heavier the weapon, the larger all of it. From the usual height every line keeps the width of
// one or two points of the screen (shots.gdshader), so one still sees who shoots at whom. docs/soldiers.md
public partial class Effects
{
    /// <summary>The barrels of the men who shoot now, the first one first, and how long after him each fires, in s. Null when no man shoots.</summary>
    public IReadOnlyList<(Vector3 Place, float Wait)>? Barrels { get; set; }

    /// <summary>0 from near, 1 from the usual height.</summary>
    private float Height => Mathf.SmoothStep(80, 200, _far);

    /// <summary>The fire at the end of a barrel that a man holds.</summary>
    /// <param name="size">1 is a rifle.</param>
    private void Spit(Vector3 end, Vector3 way, Color hot, float size, float wait)
    {
        size *= 1 + 1.1f * Height;
        Add(Kind.Flash, end - way * 0.05f, way * Any(0.8f, 1.35f) * size, Any(0.26f, 0.38f) * size, 0, 0.067f, hot, wait, more: 1);
        if (_far < 130) Glares(Glare.Petals, end + way * 0.06f, Any(0.24f, 0.36f) * size, hot, wait, 0.065f);
    }

    /// <summary>The colour of burning powder: nearly white, with a little of the manner of the union.</summary>
    private static Color Powder(in Dress dress) => dress.Hot.Lerp(new Color(1.9f, 1.35f, 0.7f), dress.Brass ? 0.3f : 0.55f);

    /// <summary>A squad with rifles, or a machine gun that is no larger than one.</summary>
    private void Rifles(Weapon gun, in Dress dress, Vector3 from, Vector3 way, float length)
    {
        Color hot = Powder(dress);
        Vector3 side = new Vector3(way.Z, 0, -way.X).Normalized(), to = from + way * length;
        if (gun.Damage >= 100)
        {
            // One man, one shot, a very long way: a hair of light that stays, and the air trembles along it.
            // From above it is a broad stroke that is gone at once, so nobody takes it for a line of sight.
            Add(Kind.Beam, from, way * length, 0.05f + 0.24f * Height, 0, 0.17f, dress.Shot);
            Add(Kind.Ribbon, from, way * length, 0.05f + 0.06f * Height, 0.34f, 0.5f, new Color(0.9f, 0.93f, 0.97f, 0.34f), 0.05f, brake: _random.NextSingle());
            Spit(from, way, hot, 2.1f + 0.9f * Height, 0);
            foreach (int out_ in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Flash, from, side * out_ * 0.8f, 0.14f, 0, 0.05f, hot, more: 1); // out of the brake
            Add(Kind.Light, from + way * 0.4f, Vector3.Zero, 2.0f, 0, 0.12f, hot * 0.25f);
            for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, from + way * n * 0.25f, way * (2 + 3 * n), 0.12f, 0.6f, Any(0.5f, 0.9f), dress.Smoke, brake: 4);
            Blown(from, way, 0.8f);
            Shell(from - way * 0.9f, side, 0.07f, 0.4f);
            return;
        }
        if (gun.Puts?.Look == ConditionLook.Mark) Add(Kind.Beam, from, way * length, 0.02f, 0, 0.22f, dress.Shot * 0.8f); // a thin line of light tells what is marked
        ReadOnlySpan<(Vector3 Place, float Wait)> one = [(from, 0)];
        int men = Barrels is { Count: > 0 } ? Barrels.Count : 1, burst = Barrels != null && dress.Brass ? 1 : 3; // the long rifle of the East fires once, and larger
        float size = burst == 1 ? 1.9f : Barrels == null ? 2.1f : 1.45f;
        for (int m = 0; m < men; m++)
        {
            (Vector3 end, float wait) = Barrels is { Count: > 0 } ? Barrels[m] : one[0];
            Vector3 there = to + (m == 0 ? Vector3.Zero : Around(1.2f)) - end, ahead = there.Normalized();
            float flies = Math.Clamp(there.Length() / 420, 0.04f, 0.14f);
            for (int r = 0; r < burst; r++)
            {
                float when = wait + r * 0.1f; // as he is pushed back by it: moves.py
                if (r == 0 || Height < 0.5f || Barrels == null) Spit(end, ahead, hot, size, when);
                // Not every shot leaves a line, or it would look like a hose.
                // The gun on a machine is no rifle: each of its rounds is seen.
                if (m == 0 && r == 0 || (r + m) % 3 == 2 || burst == 1 || Barrels == null) Add(Kind.Tracer, end, there + (m + r == 0 ? Vector3.Zero : Around(0.8f)), (0.030f + 0.095f * Height) * ((r + m) % 3 == 0 ? 1.4f : 1) * (Barrels == null ? 1.4f : 1), 0, flies + 0.03f, dress.Shot, when, fly: flies, more: Barrels == null ? 4.5f : 5.5f + 7 * Height);
            }
            if (_far > 110) continue;
            Shell(end - ahead * 0.75f, side, burst == 1 ? 0.06f : 0.045f, wait + 0.05f);
            // A puff that stays longer than the flash, so that one still sees who has fired. The large round of the East makes more of it, and its way hangs in the air for a moment.
            bool large = burst == 1;
            Add(Kind.Smoke, end + ahead * 0.25f, ahead * (large ? 2.6f : 1.8f) + Vector3.Up * 0.35f, large ? 0.24f : 0.17f, large ? 1.3f : 0.9f, Any(0.9f, 1.4f), dress.Smoke with { A = large ? 0.62f : 0.5f }, wait + (large ? 0.02f : burst * 0.07f), brake: 3);
            if (large || m == 0) Add(Kind.Ribbon, end, there, 0.03f, 0.16f, 0.45f, new Color(0.88f, 0.90f, 0.93f, large ? 0.30f : 0.20f), wait + flies * 0.5f, brake: _random.NextSingle());
        }
        Add(Kind.Light, from + way * 0.3f, Vector3.Zero, 1.9f, 0, 0.14f, hot * 0.28f);
    }

    /// <summary>A small case of brass that jumps out to the right.</summary>
    private void Shell(Vector3 place, Vector3 side, float size, float wait)
    {
        if (_far < 90) Add(Kind.Chip, place, -side * Any(1.6f, 2.6f) + Vector3.Up * Any(1.6f, 2.6f) + Around(0.4f), size * 0.5f, 0, 1.3f, new Color(1.0f, 0.68f, 0.26f), wait, Bottom(place) + 0.03f, 0.3f, more: 2.4f);
    }

    /// <summary>The pressure of a strong shot lifts some dust in front of who lies or kneels.</summary>
    private void Blown(Vector3 end, Vector3 way, float size)
    {
        Vector3 ground = end + way * 0.9f;
        ground.Y = Bottom(ground);
        if (_far > 160 || end.Y - ground.Y > 3.2f || Wet(ground)) return;
        for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, ground + Vector3.Up * 0.15f, (way * Any(1.5f, 4) + Around(1.6f)) with { Y = 0.3f }, 0.22f * size, 1.0f * size, Any(0.5f, 0.9f), DustOf(ground) with { A = 0.45f }, 0.03f, ground.Y, 3, 0.2f);
    }

    /// <summary>What a man fires that flies in a straight line: shot, light, a small shell. Returns whether it has drawn it.</summary>
    private bool HandShot(Weapon gun, in Dress dress, Vector3 from, Vector3 aim, Vector3 way, float wait, float flies)
    {
        if (Barrels == null) return false;
        Vector3 there = aim - from, side = new Vector3(way.Z, 0, -way.X).Normalized();
        if (gun.DamageType == DamageType.Energy)
        {
            // A needle of light, and a small cross where it leaves.
            Add(Kind.Tracer, from, there, 0.11f + 0.19f * Height, 0, flies + 0.04f, dress.Shot with { A = Spindle }, wait, fly: flies, more: 3.4f + 1.6f * Height);
            Add(Kind.Beam, from, there, 0.05f + 0.06f * Height, 0, 0.26f, dress.Shot * 0.6f, wait + flies * 0.5f);
            Glares(Glare.Cross, from + way * 0.1f, 1.3f * (1 + Height), dress.Hot, wait, 0.11f);
            Add(Kind.Flash, from, way * 1.9f, 0.42f, 0, 0.11f, dress.Shot, wait);
            Add(Kind.Light, from, Vector3.Zero, 2.2f, 0, 0.16f, dress.Shot * 0.3f, wait);
            foreach (int to in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Smoke, from, side * to * 2.6f + Vector3.Up * 0.8f, 0.13f, 0.75f, Any(0.7f, 1.0f), Steam with { A = 0.5f }, wait + 0.03f, brake: 3.4f);
            Add(Kind.Ribbon, from, there, 0.035f, 0.22f, 0.55f, new Color(0.80f, 0.90f, 1.0f, 0.24f), wait + flies, brake: _random.NextSingle());
            for (int n = 0; n < Some(2); n++) Add(Kind.Spark, from, way * Any(3, 7) + Around(2), 0.025f, 0, Any(0.1f, 0.2f), dress.Shot, wait);
            return true;
        }
        Color hot = Powder(dress);
        float might = Might(gun);
        if (Rattles(gun))
        {
            // A handful of shot: thin lines that spread, a wide short flash and a puff.
            for (int n = 0; n < 7; n++)
            {
            	// They fan out, and each kicks up its own dust where it ends.
            	Vector3 end = there + side * (n - 3) * 0.75f + way * Any(-1.2f, 0.8f);
            	Add(Kind.Tracer, from, n == 3 ? there : end, 0.025f + 0.055f * Height, 0, flies + 0.03f, dress.Shot, wait + Any(0, 0.02f), fly: flies, more: 2.0f + Height);
            	if (n % 2 == 0) { Vector3 dust = from + end; dust.Y = Bottom(dust) + 0.1f; Add(Kind.Smoke, dust, Vector3.Up * Any(2, 4) + way, 0.22f, 1.0f, Any(0.4f, 0.7f), DustOf(dust).Lerp(Colors.White, 0.2f) with { A = 0.7f }, wait + flies, brake: 3.2f, fly: 0.1f); }
            }
            Spit(from, way, hot, 2.4f, wait);
            foreach (int out_ in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Flash, from, (way + side * out_ * 0.6f) * (1.2f + 0.8f * Height), 0.22f + 0.14f * Height, 0, 0.06f, hot, wait, more: 1);
            for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, from + way * 0.2f * n, way * (2 + 2 * n) + Around(0.3f), 0.13f, 0.8f, Any(0.5f, 0.9f), dress.Smoke with { A = 0.42f }, wait + 0.02f, brake: 4);
            Shell(from - way * 0.8f, side, 0.10f, wait + 0.15f);
            return true;
        }
        // The cannon on a shoulder: a gun of a tank for one man.
        Add(Kind.Tracer, from, there, 0.07f + 0.05f * might, 0, flies + 0.04f, dress.Shot, wait, fly: flies, more: 6);
        Spit(from, way, hot, 2.6f, wait);
        foreach (int out_ in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Flash, from - way * 0.1f, (side * out_ + way * 0.4f) * 1.5f, 0.3f, 0, 0.07f, hot, wait, more: 1);
        Add(Kind.Light, from + way * 0.5f, Vector3.Zero, 3.2f, 0, 0.14f, hot * 0.3f, wait);
        for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, from + way * n * 0.35f, way * (4 + 4 * n) + Around(0.6f), 0.25f, 1.3f, Any(0.6f, 1.1f), dress.Smoke, wait + 0.02f, brake: 4);
        Blown(from, way, 1.5f);
        Shell(from - way * 1.4f, side, 0.16f, wait + 0.3f);
        return true;
    }

    /// <summary>A rocket leaves the tube on a shoulder: a puff in front, and behind him a short flame that at once becomes a cone of smoke and dust.</summary>
    private void Tube(Weapon gun, in Dress dress, Vector3 from, Vector3 way, float wait)
    {
        Vector3 rear = from - way * (gun.Flight == Flight.Rocket ? 3.1f : 2.3f), back = -way;
        Color hot = Powder(dress);
        float large = 1 + 0.6f * Height;
        Add(Kind.Flash, rear, back * 1.7f * large, 0.34f * large, 0, 0.09f, hot, wait, more: 1);
        Add(Kind.Flash, rear, back * 0.9f * large, 0.24f * large, 0, 0.14f, new Color(2.2f, 1.9f, 1.4f), wait, more: 1);
        Glares(Glare.Petals, from + way * 0.1f, 0.5f * large, hot, wait, 0.07f);
        Add(Kind.Light, rear, Vector3.Zero, 2.0f, 0, 0.15f, hot * 0.30f, wait);
        for (int n = 0; n < 3; n++) Add(Kind.Flash, rear + back * 0.2f, (back + Around(0.16f)) * Any(1.4f, 2.6f) * large, Any(0.4f, 0.6f) * large, 0, 0.08f + 0.03f * n, hot, wait + 0.02f * n, more: 1);
        for (int n = 0, all = Some(10); n < all; n++) Add(Kind.Smoke, rear + back * n * 0.26f, back * (4 + 3.4f * n) + Around(0.6f + 0.26f * n), 0.26f + 0.05f * n, (1.4f + 0.20f * n) * (0.6f + 0.4f * dress.Heavy), Any(0.8f, 1.6f), dress.Smoke with { A = 0.62f }, wait + 0.03f, brake: 4.4f);
        for (int n = 0; n < Some(2); n++) Add(Kind.Smoke, from, way * (2 + 3 * n), 0.15f, 0.8f, Any(0.4f, 0.8f), dress.Smoke with { A = 0.4f }, wait + 0.03f, brake: 4);
        Vector3 ground = rear + back * 1.8f;
        ground.Y = Bottom(ground);
        if (Wet(ground) || rear.Y - ground.Y > 6) return;
        for (int n = 0, all = Some(6); n < all; n++) Add(Kind.Smoke, ground + Around(0.6f) with { Y = 0.2f }, (back * Any(3, 8) + Around(2.5f)) with { Y = 0.4f }, 0.35f, 1.5f, Any(0.8f, 1.5f), DustOf(ground) with { A = 0.5f }, wait + 0.05f, ground.Y, 3, 0.25f);
    }

    /// <summary>A charge that a man throws: it leaves his hand without fire, and its fuse glows.</summary>
    internal static bool Thrown(Weapon gun) => gun.Id is "riding-charge" or "mole-charge";

    /// <summary>He strikes the fuse: a spark in his hand and a wisp of smoke, no flash of a gun.</summary>
    private void Strike(in Dress dress, Vector3 hand, Vector3 way)
    {
        Add(Kind.Light, hand, Vector3.Zero, 0.30f, 0, 0.12f, new Color(2.4f, 1.5f, 0.6f));
        Add(Kind.Smoke, hand, way * 0.8f + Vector3.Up * 0.5f, 0.10f, 0.5f, 0.6f, dress.Smoke with { A = 0.4f }, 0.02f, brake: 2);
    }

    /// <summary>A thrown charge on its way: a spark, and a thread of smoke behind it.</summary>
    private Vector3 Fuse(Vector3 last, Vector3 here, Vector3 way, float gone, float seed, float blink)
    {
        // It burns as it flies, so that one sees from whom to whom.
        Add(Kind.Light, here, Vector3.Zero, 1.1f + 1.3f * Height, 0, blink, Ember * 1.1f);
        Add(Kind.Light, here, Vector3.Zero, 0.34f + 0.36f * Height, 0, blink, new Color(2.3f, 1.9f, 1.2f));
        Add(Kind.Flash, here, -way * 1.7f * (1 + Height), 0.42f * (1 + Height), 0, blink, Ember * 1.5f);
        if (_random.NextSingle() < 0.7f) Add(Kind.Fire, here - way * 0.3f, -way * 1.5f + Around(0.5f), 0.20f, 0.55f, Any(0.22f, 0.38f), Colors.White, brake: 2);
        if (_random.NextSingle() < 0.5f) Add(Kind.Spark, here, Around(2.4f) - way * 2, 0.035f, 0, 0.22f, Ember);
        if (last.DistanceTo(here) < 0.9f * (1 + Height)) return last;
        Add(Kind.Ribbon, last, here - last, 0.10f + 0.16f * Height, 0.60f, 1.0f, new Color(0.62f, 0.58f, 0.53f, 0.70f), brake: seed, more: gone);
        return here;
    }

    /// <summary>Where a bullet ends: a small kick of dust, a spark on steel, a drop of water. Some more go past.</summary>
    private void Pock(Struck on, Vector3 place, Vector3 way, in Dress dress, bool strong = false)
    {
        float large = 1 + 0.5f * Height;
        if (strong)
        {
        	// The one round of a long rifle: one sees where it struck.
        	Glares(on is Struck.Steel or Struck.Air ? Glare.Splinters : Glare.Petals, place, 1.5f * large, WhiteHot, life: 0.09f);
        	for (int n = 0; n < Some(6); n++) Add(Kind.Spark, place, -way * Any(2, 9) + Around(5) + Vector3.Up * 3, 0.05f * large, 0, Any(0.2f, 0.45f), Ember);
        	Add(Kind.Smoke, place, way * 5 + Vector3.Up * 2, 0.35f * large, 1.6f, Any(0.6f, 0.9f), DustOf(place).Lerp(Colors.White, 0.25f) with { A = 0.75f }, 0.02f, brake: 3);
        }
        for (int n = 0, all = Some(3); n < all; n++)
        {
            float wait = n * Any(0.06f, 0.13f);
            Vector3 at = place + Around(on is Struck.Steel or Struck.Air or Struck.Stone ? 0.8f : 1.5f);
            if (on == Struck.Men || on is Struck.Ground or Struck.WetSand) at.Y = Bottom(at) + (on == Struck.Men && n == 0 ? 1.1f : 0.08f);
            switch (on)
            {
                case Struck.Steel or Struck.Air:
                    Glares(Glare.Splinters, at, Any(0.35f, 0.55f) * large, WhiteHot, wait, 0.05f);
                    for (int s = 0; s < Some(3); s++) Add(Kind.Spark, at, -way * Any(2, 6) + Around(4) + Vector3.Up * 2, 0.025f, 0, Any(0.12f, 0.3f), Ember, wait);
                    break;
                case Struck.Water: Add(Kind.Spray, at with { Y = _level }, Vector3.Up * Any(3, 4.5f), 0.14f * large, 0.35f, 0.45f, Foam, wait); break;
                case Struck.Stone:
                    Add(Kind.Smoke, at, -way * 2.4f + Vector3.Up * 0.6f, 0.12f * large, 0.8f, Any(0.4f, 0.7f), Plaster with { A = 0.65f }, wait, brake: 3);
                    if (_far < 130) for (int s = 0; s < 2; s++) Add(Kind.Chip, at, -way * Any(1, 4) + Around(1.6f) + Vector3.Up * Any(1, 3), Any(0.03f, 0.06f), 0, 1, Plaster * 0.8f, wait, Bottom(at) + 0.03f, 0.3f, more: 1.3f);
                    break;
                // People: only dust. No blood in this game.
                default:
                    Color dust = DustOf(at).Lerp(Colors.White, 0.25f);
                    Add(Kind.Smoke, at, Vector3.Up * Any(2.6f, 4.6f) - way * 0.8f, 0.13f * large + 0.12f * Height, 1.1f * large, Any(0.45f, 0.8f), dust with { A = 0.85f }, wait, brake: 3.4f, fly: 0.1f);
                    if (n == 0 && Height > 0.1f) Glares(Glare.Petals, at, 0.9f * Height, WhiteHot, wait, 0.06f); // from above nobody would see where it struck
                    if (_far < 130) for (int s = 0; s < 2; s++) Add(Kind.Chip, at, Around(1.4f) + Vector3.Up * Any(2, 4), Any(0.03f, 0.055f), 0, 0.9f, Clod, wait, Bottom(at) + 0.03f, 0.3f, more: 1.2f);
                    break;
            }
        }
    }

    // ---- What he leaves behind ----

    /// <summary>The colour of the ground, for a print in it.</summary>
    public Color GroundAt(Vector3 place) => DustOf(place) with { A = 1 };

    /// <summary>A boot comes down: a little dust, sand or snow behind it. One that pushes him ahead throws more of it back, and clods; the last one shoves it before him.</summary>
    /// <param name="to">-1: back, from a boot that pushes. 1: ahead of him, from the last step. 0: one step of many.</param>
    /// <param name="much">How much of it: 1 where it is dry and he runs.</param>
    public void StepOnLand(Vector3 place, Vector3 ahead, float to, float much)
    {
        if (_far > 105 || _random.NextSingle() > (to == 0 ? 1.1f : 1.6f) * much * Calm) return;
        Color under = DustOf(place), dust = (under.G > under.R * 1.02f && under.B < under.R ? new Color(0.80f, 0.68f, 0.50f) : under.Lerp(Dust, 0.2f)) with { A = 0.80f }; // between blades of grass there is earth
        Vector3 on = place + Vector3.Up * 0.10f;
        if (to == 0)
        {
            Add(Kind.Smoke, on, -ahead * Any(0.5f, 1.3f) + Vector3.Up * Any(0.3f, 0.8f), 0.34f, 1.5f, Any(0.8f, 1.3f), dust, 0, place.Y, 2.6f, 0.15f);
            return;
        }
        for (int n = 0; n < 3; n++)
            Add(Kind.Smoke, on + Around(0.10f), ahead * to * Any(0.8f, 2.4f) + Around(0.5f) + Vector3.Up * Any(0.3f, 0.9f), 0.40f, 1.75f, Any(0.8f, 1.3f), dust, 0.03f * n, place.Y, 2.4f, 0.12f);
        for (int n = 0; n < 3; n++)
            Add(Kind.Chip, on, ahead * to * Any(1.2f, 2.8f) + Around(0.7f) + Vector3.Up * Any(1.4f, 2.6f), Any(0.05f, 0.10f), 0, Any(0.6f, 0.9f), DustOf(place).Lerp(Clod, 0.5f) with { A = 1 }, 0, place.Y + 0.02f, 0.3f, more: 1);
    }

    /// <summary>A boot goes into the water.</summary>
    public void StepsInWater(Vector3 place, Vector3 ahead, float size)
    {
        for (int n = 0; n < 2; n++) Add(Kind.Spray, place, ahead * Any(0.5f, 2.0f) + Around(0.9f) + Vector3.Up * Any(1.2f, 2.4f) * size, 0.14f * size, 0.45f, Any(0.3f, 0.5f), Foam with { A = 0.75f });
        Add(Kind.Ring, place + Vector3.Up * 0.05f, Vector3.Zero, 0.2f, 1.6f * size, 0.6f, (Foam with { A = 0.35f }) * 0.6f, more: 0.3f, brake: 2.2f);
    }

    /// <summary>Breath in the cold, or the smoke of a cigarette.</summary>
    public void Breath(Vector3 place, Vector3 ahead, float size) =>
        Add(Kind.Smoke, place, ahead * Any(0.7f, 1.1f) + Vector3.Up * Any(0.05f, 0.25f), 0.06f * size, 0.30f * size, Any(0.8f, 1.3f), new Color(0.80f, 0.83f, 0.87f, 0.34f), 0, Nowhere, 2.2f, 0.12f);

    /// <summary>Between the two coils on a back a thread of lightning jumps, thin and gone at once.</summary>
    public void Coils(Vector3 from, Vector3 to)
    {
        Vector3 last = from, way = to - from;
        for (int n = 1; n <= 3; n++)
        {
            Vector3 next = n == 3 ? to : from + way * (n / 3f) + Around(0.30f * way.Length()) + Vector3.Up * Any(0.1f, 0.6f) * way.Length();
            Add(Kind.Bolt, last, (next - last) * 1.05f, 0.17f, 0, 0.14f, Azure);
            last = next;
        }
        Add(Kind.Light, from + way / 2, Vector3.Zero, 1.3f, 0, 0.14f, Azure * 0.45f);
    }

    /// <summary>Cold air runs down from a tank or a gun and creeps away over the ground.</summary>
    public void Mist(Vector3 place, float size = 1) =>
        Add(Kind.Smoke, place + Around(0.12f), Vector3.Down * Any(0.6f, 1.0f) + Around(0.25f), 0.14f * size, 0.34f * size, Any(1.3f, 2.0f), new Color(0.82f, 0.90f, 0.96f, 0.30f), 0, Bottom(place), 0.6f, 0.05f);

    /// <summary>A small puff out of a chimney or a pipe. dark: 0 steam, 1 soot.</summary>
    public void Chimney(Vector3 place, float dark, float size) =>
        Add(Kind.Smoke, place, Vector3.Up * Any(0.8f, 1.3f) + Around(0.12f), 0.09f * size, 0.42f * size, Any(1.0f, 1.7f), new Color(0.72f, 0.73f, 0.75f, 0.30f).Lerp(new Color(0.09f, 0.085f, 0.08f, 0.42f), dark), 0, Nowhere, 0.9f, 0.18f);

    /// <summary>Something blinks: a valve, a lamp, a screen.</summary>
    public void Blink(Vector3 place, Color colour, float size, float lasts) => Add(Kind.Light, place, Vector3.Zero, size, 0, lasts, colour);

    /// <summary>The end of a cigarette glows.</summary>
    public void Glows(Vector3 place, float size) => Add(Kind.Light, place, Vector3.Zero, 0.05f + 0.06f * size, 0, 0.09f, new Color(1.7f, 0.5f, 0.12f) * (0.6f + 0.6f * size));
}
