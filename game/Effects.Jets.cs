using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What an aircraft lets go: each has one of its own, so one knows from below who has fired. docs/light-and-fire.md</summary>
public enum Wing : byte { None, Dart, Brute, Pair, Bee, Stick, Glider, Spear, Silent, Crystal, Hand, Breath, Feathers, Deck, Gunship }

// Missiles and bombs of jets. They fall free of the wing, light up, and draw a line that stays longer than they fly.
public partial class Effects
{
    private static readonly Color Lilac = new(1.25f, 0.55f, 2.1f), Gleam = new(1.9f, 1.25f, 0.32f);
    /// <summary>So far a missile falls before its engine lights, in m of its way.</summary>
    public const float Free = 1.1f;

    public static Wing WingOf(UnitType type, Weapon gun) => type.Model switch
    {
        "kestrel" => Wing.Dart, "comet" => Wing.Brute, "swallow" => Wing.Pair, "wren" => Wing.Bee,
        "nightjar" => Wing.Stick, "ghost" => Wing.Glider, "arrow" => Wing.Spear, "night-owl" => Wing.Silent, "blizzard" => Wing.Crystal, "night-crane" => Wing.Hand,
        "dragon-kite" => Wing.Breath, "simurgh" => Wing.Feathers, "sky-carrier" => Wing.Deck, "cloudbreaker" => Wing.Gunship,
        _ => Wing.None,
    };

    /// <summary>Who fires next.</summary>
    public Wing Flier { get; set; }

    /// <summary>How long and how thick its body is, in m: as large as one has to see it from the usual height.</summary>
    public static Vector3 BodyOf(Wing wing) => wing switch
    {
        Wing.Dart => new(3.4f, 3.4f, 4.6f), Wing.Brute => new(6.2f, 6.2f, 4.6f), Wing.Pair => new(2.6f, 2.6f, 3.2f), Wing.Bee => new(2.4f, 2.4f, 2.2f),
        Wing.Stick => new(6.5f, 6.5f, 3.6f), Wing.Glider => new(8, 8, 5), Wing.Spear => new(4.6f, 4.6f, 6.4f), Wing.Silent => new(8, 8, 3.8f), Wing.Crystal => new(9.5f, 9.5f, 4.2f), _ => new(5.6f, 5.6f, 2.6f),
    };

    /// <summary>The paint of the body, and how much it is its own and not that of the side.</summary>
    public static Color? CoatOf(Wing wing) => wing switch { Wing.Crystal => new Color(0.70f, 0.92f, 1f), Wing.Silent => new Color(0.16f, 0.17f, 0.20f), Wing.Spear => new Color(0.95f, 0.96f, 1f), _ => null };

    /// <summary>It leaves. No fire at the wing yet: a missile drops first, and a bomb only falls.</summary>
    private bool LeavesWing(Weapon gun, in Dress dress, Vector3 from, Vector3 way, Vector3 side, ReadOnlySpan<Round> rounds)
    {
        switch (Flier)
        {
            case Wing.Dart or Wing.Brute or Wing.Pair or Wing.Bee:
                // The bolts that hold it are blown off.
                Add(Kind.Light, from, Vector3.Zero, 2.2f, 0, 0.12f, dress.Hot * 0.5f);
                Add(Kind.Flash, from, way * 4.2f, 0.9f, 0, 0.11f, dress.Hot);
                for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, from, Vector3.Down * Any(1, 3) + Around(1), 0.35f, 1.3f, Any(0.5f, 0.8f), new Color(0.86f, 0.88f, 0.90f, 0.45f), brake: 3);
                return true;
            case Wing.Stick or Wing.Glider or Wing.Spear or Wing.Silent or Wing.Crystal or Wing.Hand:
                // Cold air out of the open bay.
                Color air = Flier == Wing.Crystal ? new Color(0.84f, 0.94f, 1f, 0.6f) : new Color(0.84f, 0.86f, 0.88f, 0.38f);
                for (int n = 0; n < Some(Flier == Wing.Silent ? 1 : 4); n++) Add(Kind.Smoke, from + Around(0.5f), Vector3.Down * Any(1, 4) + Around(1.5f), 0.5f, 1.8f, Any(0.5f, 0.9f), air, brake: 2.6f);
                return true;
            case Wing.Breath: Breathes(dress, from, way, side, rounds); return true;
            case Wing.Feathers: Feathers(from, way, side, rounds); return true;
            case Wing.Deck: DeckGuns(dress, from, way, rounds); return true;
            case Wing.Gunship: SideGuns(dress, from, way, side, rounds); return true;
        }
        return false;
    }

    /// <summary>The engine of a missile lights, a little below the wing.</summary>
    public void Ignites(Wing wing, in Dress dress, Vector3 here, Vector3 way)
    {
        if (wing is not (Wing.Dart or Wing.Brute or Wing.Pair or Wing.Bee) || !InView(here)) return;
        float size = wing switch { Wing.Brute => 1.5f, Wing.Dart => 1.1f, Wing.Pair => 0.8f, _ => 0.7f };
        Color hot = wing == Wing.Pair ? Lilac : wing == Wing.Brute ? new Color(2.0f, 0.75f, 0.16f) : dress.Hot;
        Add(Kind.Flash, here, -way * 4.6f * size, 1.0f * size, 0, 0.10f, hot);
        Add(Kind.Light, here - way * size, Vector3.Zero, 1.9f * size, 0, 0.12f, hot * 0.35f);
        for (int n = 0, all = Some(wing == Wing.Brute ? 6 : 4); n < all; n++) Add(Kind.Smoke, here - way * n * 0.5f, -way * Any(3, 9) * size + Around(1.2f), 0.5f * size, 2.0f * size, Any(1.0f, 1.7f), TrailOf(wing) with { A = 0.6f }, brake: 3);
    }

    private static Color TrailOf(Wing wing) => wing switch
    {
        Wing.Brute => new(0.60f, 0.52f, 0.45f, 0.88f), Wing.Pair => new(0.80f, 0.74f, 0.93f, 0.66f), Wing.Bee => new(0.92f, 0.92f, 0.90f, 0.70f), Wing.Crystal => new(0.86f, 0.95f, 1f, 0.62f),
        Wing.Silent => new(0.34f, 0.35f, 0.38f, 0.34f), Wing.Hand => new(0.45f, 0.42f, 0.38f, 0.5f), _ => new(0.95f, 0.97f, 1f, 0.78f),
    };

    /// <summary>What is seen behind one of them on its way. Call it in every picture, as Fly.</summary>
    /// <param name="between">It is only a point of its way since the last picture: its smoke goes through there, and it is a curve and no corner.</param>
    private Vector3 Soars(Wing wing, in Dress dress, Vector3 last, Vector3 here, Vector3 way, float gone, float seed, float blink, bool between)
    {
        bool falls = wing is Wing.Stick or Wing.Glider or Wing.Spear or Wing.Silent or Wing.Crystal or Wing.Hand;
        if (!falls && gone < Free) return last; // it has not lit yet. Its smoke begins at the wing all the same
        Color smoke = TrailOf(wing);
        void Flame(float size, Color hot)
        {
            Add(Kind.Flash, here, -way * Any(3.6f, 4.8f) * size, 0.95f * size, 0, blink, hot);
            Add(Kind.Light, here - way * 1.2f * size, Vector3.Zero, 1.5f * size, 0, blink, hot * 0.45f);
            Add(Kind.Light, here - way * 0.4f, Vector3.Zero, 0.5f * size, 0, blink, new Color(2.3f, 2.2f, 2.0f));
        }
        if (!between) switch (wing)
        {
            case Wing.Dart: Flame(1.15f, dress.Hot); break;
            case Wing.Brute: Flame(1.7f, new Color(2.0f, 0.75f, 0.16f)); break;
            case Wing.Pair: Flame(0.9f, Lilac); break;
            case Wing.Bee: Flame(0.8f, dress.Hot); break;
            case Wing.Glider: Add(Kind.Light, here - way * 1.4f, Vector3.Zero, 1.0f, 0, blink, new Color(0.35f, 1.0f, 2.2f)); break; // the lamp by which it is steered
            case Wing.Silent: if (gone * 0.16f % 1 < 0.4f) Add(Kind.Light, here, Vector3.Zero, 0.9f, 0, blink, new Color(1.7f, 0.75f, 0.12f)); break;
            case Wing.Hand:
                Add(Kind.Light, here, Vector3.Zero, 0.8f, 0, blink, Warm * 1.4f);
                if (_random.NextSingle() < 0.7f) Add(Kind.Spark, here, Around(3) + Vector3.Up * 2, 0.06f, 0, Any(0.2f, 0.4f), Ember);
                break;
            case Wing.Spear:
                // Faster than its own sound: a white-hot head, and cones of air that open behind it.
                Add(Kind.Flash, here + way * 2.6f, -way * 10, 0.75f, 0, blink, new Color(1.5f, 1.7f, 2.2f));
                Add(Kind.Light, here + way * 2.6f, Vector3.Zero, 0.7f, 0, blink, new Color(1.7f, 1.8f, 2.1f));
                break;
            case Wing.Crystal:
                Add(Kind.Light, here, Vector3.Zero, 1.5f, 0, blink, Frosty * 0.35f);
                for (int n = 0; n < Some(2); n++) Add(Kind.Smoke, here + Around(0.5f), Vector3.Down * 1.5f + Around(1.2f), 0.4f, 0.9f, Any(0.7f, 1.3f), new Color(0.93f, 0.98f, 1f, 0.7f), brake: 1.5f, fly: -0.4f);
                break;
        }
        float step = last.DistanceTo(here);
        if (step < 1.5f) return last;
        (float thick, float grows, float lasts) = wing switch
        {
            Wing.Dart => (0.34f, 0.55f, 2.0f), Wing.Brute => (0.62f, 1.30f, 2.3f), Wing.Pair => (0.20f, 0.42f, 1.7f), Wing.Bee => (0.24f + 0.16f * Mathf.Sin(gone * 0.9f), 0.60f, 1.4f), Wing.Spear => (0.42f, 0.55f, 1.6f),
            Wing.Glider or Wing.Stick => (0.26f, 0.60f, 1.2f), Wing.Crystal => (0.55f, 1.3f, 1.6f), _ => (0.22f, 0.6f, 1.0f),
        };
        if (wing is Wing.Glider or Wing.Stick) smoke.A = 0.66f;
        smoke.A *= 0.6f + 0.4f * Calm;
        Add(Kind.Ribbon, last, here - last, thick, grows, lasts * (0.5f + 0.5f * Calm), smoke, brake: seed, more: gone);
        // For a moment the smoke glows where the flame has been.
        if (wing is Wing.Dart or Wing.Pair or Wing.Brute or Wing.Spear) Add(Kind.Flash, here, last - here, thick * 2.2f, 0, 0.16f, (wing == Wing.Pair ? Lilac : wing == Wing.Brute ? new Color(1.9f, 0.6f, 0.1f) : new Color(0.7f, 1.0f, 1.8f)) * 0.30f);
        if (wing == Wing.Spear) Add(Kind.Ring, here with { Y = here.Y }, Vector3.Zero, 0.5f, 9, 0.35f, new Color(0.55f, 0.62f, 0.75f, 0.12f), more: 0.3f, brake: 2.4f);
        return here;
    }

    /// <summary>What only these leave where they land, besides their blast.</summary>
    /// <param name="along">The way in which the aircraft flew, flat.</param>
    public void Lands(Wing wing, in Dress dress, Struck on, Vector3 place, Vector3 way, Vector3 along)
    {
        if (!InView(place)) return;
        Vector3 Beside(float far) { Vector3 at = place + along * far; return at with { Y = on == Struck.Air ? at.Y : Bottom(at) + 0.3f }; }
        switch (wing)
        {
            case Wing.Dart: Glares(Glare.Cross, place, 5, dress.Hot, life: 0.12f); break;
            case Wing.Brute: Boom(dress, on, place, way, 0.75f, false); break;
            case Wing.Pair:
                foreach (float far in (ReadOnlySpan<float>)[-1.6f, 1.6f]) { Glares(Glare.Crooked, place + new Vector3(along.Z, 0, -along.X) * far, 3.4f, Lilac, far > 0 ? 0.07f : 0, 0.12f); Blow(place + new Vector3(along.Z, 0, -along.X) * far, 2.8f, 1.0f, 0.6f, far > 0 ? 0.07f : 0); }
                break;
            case Wing.Stick:
                // The bombs of the row fall one after the other along its way. The middle one is the one that counts.
                foreach (float far in (ReadOnlySpan<float>)[-4.6f, 4.6f])
                {
                    Vector3 at = Beside(far);
                    bool wet = Wet(at);
                    if (wet) { Column(at, 1.1f); continue; }
                    float wait = far > 0 ? 0.13f : 0.02f;
                    Glares(Glare.Ball, at + Vector3.Up, 3.0f, WhiteHot, wait, 0.08f);
                    Blow(at + Vector3.Up * 0.6f, 4.4f, 1.3f, 0.7f, wait, Vector3.Up * 3);
                    for (int n = 0, all = Some(4); n < all; n++) Add(Kind.Smoke, at, Vector3.Up * Any(8, 15) + Around(3), 0.6f, 1.5f, Any(0.8f, 1.4f), DustOf(at).Lerp(Clod, 0.5f) with { A = 0.85f }, wait, at.Y, 2.8f, 0.1f);
                }
                break;
            case Wing.Hand:
                // The others of the handful.
                foreach (float far in (ReadOnlySpan<float>)[-2.6f, 2.6f])
                {
                    Vector3 at = Beside(far) + new Vector3(along.Z, 0, -along.X) * far * 0.6f;
                    if (Wet(at)) { Jet(at, 1, 4); continue; }
                    Glares(Glare.Petals, at, 2.0f, Warm * 1.6f, far > 0 ? 0.10f : 0.04f);
                    Blow(at, 2.4f, 0.8f, 0.7f, far > 0 ? 0.10f : 0.04f, Vector3.Up * 2);
                }
                break;
            case Wing.Silent:
                // Nobody heard it come: first a wide dark front over the ground, and only then the fire.
                Add(Kind.Ring, place + Vector3.Up * 0.4f, Vector3.Zero, 2, 30, 0.6f, new Color(0.05f, 0.05f, 0.08f, 0.55f), more: 0.5f, brake: 2.4f);
                break;
            case Wing.Glider: if (on != Struck.Water) Add(Kind.Ring, place, Vector3.Zero, 1, 26, 0.5f, new Color(0.35f, 0.75f, 1.5f, 0.10f) * 0.8f, more: 0.3f, brake: 2.2f); break;
            case Wing.Spear:
                // It goes into the ground: one jet of fire straight up, and light that stands over it for a moment.
                Glares(Glare.Cross, place + Vector3.Up * 2, 9, new Color(1.3f, 1.5f, 2.0f), life: 0.14f);
                for (int n = 0; n < 3; n++) Blow(place + Vector3.Up * (3 + 4 * n), 5.4f - 1.1f * n, 1.5f, 0.7f, 0.04f + 0.06f * n, Vector3.Up * (8 + 5 * n));
                break;
        }
    }

    /// <summary>Fire out of the mouth of the dragon: a tongue that rolls to its target, with its shots in it.</summary>
    private void Breathes(in Dress dress, Vector3 from, Vector3 way, Vector3 side, ReadOnlySpan<Round> rounds)
    {
        Color red = new(2.1f, 0.55f, 0.12f);
        float length = rounds.Length > 0 ? rounds[0].To.DistanceTo(from) : 30, flies = 0.30f;
        Glares(Glare.Petals, from + way, 2.6f, red, life: 0.3f);
        Add(Kind.Light, from + way, Vector3.Zero, 4.5f, 0, 0.4f, red * 0.35f);
        // The first ones stand on the way already, so the tongue is closed from the first moment. Each slows down where the target is, and is wider there.
        const float life = 0.55f;
        float speed = length * 1.8f / (1 - Mathf.Exp(-1.8f * life));
        Add(Kind.Flash, from, way * length * 0.45f, 0.9f, 0, 0.35f, red);
        for (int n = -8; n < 12; n++)
        {
            Vector3 aim = (way + Around(0.035f)) * speed * Any(0.85f, 1.02f);
            float ahead = n < 0 ? -n / 9f : 0;
            Add(Kind.Fire, from + way * (length * ahead * 0.8f + Any(0.4f, 1.4f)), aim * (1 - ahead * 0.75f), 0.75f + 1.6f * ahead, 4.4f, life * Any(0.85f, 1.15f), Colors.White, Math.Max(0, n) * 0.026f, brake: 1.8f);
        }
        for (int n = 0; n < rounds.Length; n++) Add(Kind.Fire, from, (rounds[n].To - from) / Math.Max(0.05f, rounds[n].Flies), 0.9f, 2.4f, rounds[n].Flies + 0.03f, Colors.White, rounds[n].Wait); // no lines: its shots are fire, too
        for (int n = 0, all = Some(4); n < all; n++) Add(Kind.Smoke, from + way * length * (0.4f + 0.18f * n), way * 4 + Vector3.Up * 2, 0.9f, 1.9f, Any(1.1f, 1.8f), Soot with { A = 0.5f }, 0.3f + 0.05f * n, brake: 1.4f);
        Vector3 end = from + way * length;
        for (int n = 0; n < Some(3); n++) Flame(end + Around(1.4f) + Vector3.Down * 0.6f, Any(1.6f, 2.6f), Any(0.7f, 1.2f), flies + n * 0.06f);
    }

    /// <summary>Golden feathers from both wings that close on the target like a fan, and a light at the beak.</summary>
    private void Feathers(Vector3 from, Vector3 way, Vector3 side, ReadOnlySpan<Round> rounds)
    {
        Glares(Glare.Petals, from, 3.2f, Gleam, life: 0.16f);
        Add(Kind.Light, from, Vector3.Zero, 4.5f, 0, 0.22f, Gleam * 0.3f);
        for (int n = 0; n < rounds.Length; n++)
            for (int f = -2; f <= 2; f++)
            {
                Vector3 start = from + side * f * 3.0f - way * Math.Abs(f) * 1.8f;
                float wait = rounds[n].Wait + Math.Abs(f) * 0.025f, flies = Math.Max(rounds[n].Flies, 0.16f);
                Color light = (f + n) % 2 == 0 ? Gleam : Turquoise;
                Add(Kind.Tracer, start, rounds[n].To - start, 0.50f, 0, flies + 0.04f, light with { A = Spindle }, wait, fly: flies, more: 5.5f);
                Add(Kind.Beam, start, rounds[n].To - start, 0.10f, 0, 0.32f, light * 0.30f, wait + flies * 0.6f);
            }
    }

    /// <summary>The guns along the deck of a flying ship: one after the other, each with its fire, its smoke and a shell that one can follow up to its flower.</summary>
    private void DeckGuns(in Dress dress, Vector3 from, Vector3 way, ReadOnlySpan<Round> rounds)
    {
        for (int n = 0; n < rounds.Length; n++)
        {
            Vector3 end = rounds[n].From ?? from, there = rounds[n].To + Around(2) - end, to = there.Normalized();
            float wait = rounds[n].Wait;
            Add(Kind.Flash, end, to * 7.5f, 2.3f, 0, 0.13f, dress.Hot, wait);
            Add(Kind.Light, end + to, Vector3.Zero, 4.4f, 0, 0.14f, dress.Hot * 0.4f, wait);
            Add(Kind.Tracer, end, there, 0.70f, 0, rounds[n].Flies + 0.05f, dress.Shot with { A = Slug }, wait, fly: rounds[n].Flies, more: 9);
            Add(Kind.Ribbon, end, there, 0.16f, 0.6f, 0.9f, new Color(0.88f, 0.90f, 0.93f, 0.5f), wait + rounds[n].Flies * 0.6f, brake: _random.NextSingle());
            for (int k = 0, all = Some(3); k < all; k++) Add(Kind.Smoke, end + to * k, to * (7 + 5 * k) + Around(1), 0.7f, 2.2f, Any(0.9f, 1.5f), dress.Smoke with { A = 0.5f }, wait + 0.02f, brake: 3.4f);
        }
    }

    /// <summary>Four heavy guns in the side of a great aircraft: a row of fires from the nose to the tail, and cases that rain down.</summary>
    private void SideGuns(in Dress dress, Vector3 from, Vector3 way, Vector3 side, ReadOnlySpan<Round> rounds)
    {
        Vector3 along = (Nose with { Y = 0 }).Normalized();
        for (int n = 0; n < rounds.Length; n++)
            for (int gun = 0; gun < 4; gun++)
            {
                Vector3 end = (rounds[n].From ?? from) + along * (gun - 1.5f) * 1.7f, aim = rounds[n].To + (gun == 1 ? Vector3.Zero : Around(1.6f)), there = aim - end, to = there.Normalized();
                float wait = rounds[n].Wait + gun * 0.035f;
                Add(Kind.Flash, end, to * Any(3.4f, 4.4f), 1.0f, 0, 0.09f, dress.Hot, wait);
                Add(Kind.Tracer, end, there, 0.34f, 0, rounds[n].Flies + 0.04f, dress.Shot, wait, fly: rounds[n].Flies, more: 6.5f);
                if (gun % 2 == 0) Add(Kind.Smoke, end + to, to * 6 + Vector3.Up, 0.6f, 2.0f, Any(0.8f, 1.3f), dress.Smoke with { A = 0.48f }, wait + 0.03f, brake: 3);
                if (_far < 230) Add(Kind.Chip, end - to, -along * 2 + Around(1.5f), 0.14f, 0, 1.5f, new Color(0.95f, 0.66f, 0.24f), wait + 0.04f, Bottom(end) + 0.1f, 0.3f, more: 2.4f);
                if (gun % 2 != 0) continue;
                // Where they strike the earth jumps in a row.
                Vector3 at = aim with { Y = Bottom(aim) + 0.1f };
                if (Wet(at)) Add(Kind.Spray, at, Vector3.Up * Any(5, 8), 0.45f, 0.8f, 0.6f, Foam, wait + rounds[n].Flies);
                else if (aim.Y < at.Y + 7) Add(Kind.Smoke, at, Vector3.Up * Any(5, 8), 0.45f, 1.5f, Any(0.6f, 0.9f), DustOf(at).Lerp(Colors.White, 0.15f) with { A = 0.78f }, wait + rounds[n].Flies, at.Y, 3.2f, 0.1f);
            }
        Add(Kind.Light, from, Vector3.Zero, 4.2f, 0, 0.3f, dress.Hot * 0.28f);
    }
}
