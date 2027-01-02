using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What leaves a barrel. Each family of weapons has one look that one knows from far, and each union its own manner: NATO shoots
// clean, white and blue, the Soviet Union heavy, orange and with brass. A country adds its colour to the shot. docs/firepower.md
public partial class Effects
{
    /// <summary>The manner of a side.</summary>
    /// <param name="Hot">The colour of the flash.</param>
    /// <param name="Shot">The colour of what flies.</param>
    /// <param name="Heavy">How much smoke and fire there is.</param>
    public readonly record struct Dress(Color Hot, Color Shot, Color Smoke, float Heavy, bool Brass)
    {
        public static readonly Dress Nato = new(new Color(0.75f, 1.15f, 1.9f), new Color(0.50f, 1.05f, 2.0f), new Color(0.62f, 0.66f, 0.70f, 0.42f), 0.8f, false);
        public static readonly Dress Soviet = new(new Color(1.9f, 0.72f, 0.16f), new Color(2.0f, 0.70f, 0.14f), new Color(0.33f, 0.27f, 0.21f, 0.62f), 1.25f, true);

        private static readonly Dictionary<string, Color> Accents = new()
        {
            ["usa"] = new(0.35f, 0.85f, 2.1f), ["france"] = new(1.05f, 0.70f, 2.1f), ["germany"] = new(1.60f, 1.50f, 0.85f), ["pakistan"] = new(0.35f, 1.8f, 0.85f), ["ukraine"] = new(1.0f, 1.45f, 1.9f),
            ["russia"] = new(2.0f, 0.95f, 0.55f), ["china"] = new(2.1f, 0.42f, 0.16f), ["egypt"] = new(2.0f, 1.35f, 0.30f), ["north-korea"] = new(2.1f, 0.34f, 0.30f), ["iran"] = new(1.5f, 1.2f, 0.45f),
        };

        public static Dress Of(string army)
        {
            Dress own = army == "soviet" || Country.All.FirstOrDefault(c => c.Id == army)?.Union == Union.Soviet ? Soviet : Nato;
            return Accents.TryGetValue(army, out Color accent) ? own with { Shot = accent, Hot = own.Hot.Lerp(accent, 0.25f) } : own;
        }
    }

    /// <summary>One shot of a volley: where it lands, when it leaves and how long it flies, in s. The rules have worked that out.</summary>
    public readonly record struct Round(Vector3 To, float Wait, float Flies)
    {
        /// <summary>Its own tube, when not all leave from one place.</summary>
        public Vector3? From { get; init; }
    }

    /// <summary>Whether the next shot comes from an aircraft: what it fires goes straight ahead, not up.</summary>
    public bool Aloft { get; set; }
    /// <summary>And where its nose points: the fire of a rocket goes back along the wing, also when the target lies right below.</summary>
    public Vector3 Nose { get; set; }
    /// <summary>How far behind its tube the rear of a launcher is, in m: its fire comes out there, or it would hide who fires.</summary>
    public float Rear { get; set; }

    /// <summary>How strong a weapon looks: 1 is the gun of a tank.</summary>
    public static float Might(Weapon gun) => gun.Id == "isle-cannon" ? 1.9f : Math.Clamp(Mathf.Sqrt(gun.Damage / 120f) * (gun.Blast > 3000 ? 1 + gun.Blast / 40000f : 1), 0.4f, 2.3f); // that of a whole fortress

    /// <summary>Small quick guns, of which one hears a rattle and sees a dotted line.</summary>
    private static bool Rattles(Weapon gun) => gun.Flight == Flight.Bolt && gun.DamageType != DamageType.Energy && gun.Damage < 80;
    /// <summary>Only for aircraft.</summary>
    public static bool IsFlak(Weapon gun) => gun.Flight == Flight.Shell && gun.Prefers[(int)Armour.Air] > 0 && gun.Prefers[(int)Armour.Heavy] == 0;

    private static Color Pale(Color colour, float part) => colour.Lerp(new Color(2.2f, 2.2f, 2.2f), part);

    /// <summary>For the self-test: how long the last shot was given to its target, in s.</summary>
    internal float LastFlight { get; private set; }
    /// <summary>And how many shots the last volley had, and when the first of them left, in s.</summary>
    internal (int Rounds, float Wait) LastVolley { get; private set; }

    /// <summary>A volley leaves the barrel. What is slow flies by itself: see MissileModels and Fly.</summary>
    public void Shot(Weapon gun, in Dress dress, Vector3 from, Vector3 to, ReadOnlySpan<Round> rounds)
    {
        Vector3 way = to - from;
        float length = way.Length(), might = Might(gun);
        if (rounds.Length > 0) (LastFlight, LastVolley) = (rounds[0].Flies, (rounds.Length, rounds[0].Wait));
        if (length < 0.1f || !InView(from) && !InView(to)) return;
        way /= length;
        Vector3 side = new Vector3(way.Z, 0, -way.X).Normalized();
        if (Flier != Wing.None && LeavesWing(gun, dress, from, way, side, rounds) || ShotOfItsOwn(gun, dress, from, way, length, rounds)) return;
        bool low = from.Y - Bottom(from) < 5.5f;
        switch (gun.Flight)
        {
            case Flight.Instant: Rifles(gun, dress, from, way, length); return;
            case Flight.Rocket when Thrown(gun): Strike(dress, from, way); return;
            case Flight.Missile or Flight.Rocket when Barrels != null: Tube(gun, dress, from, way, rounds.Length > 0 ? rounds[0].Wait : 0); return;
            case Flight.Rocket when gun.Id == "guided-shells": // they fly like rockets, but leave a gun: its fire goes forward, not back over the cab
                foreach (Round round in rounds) Muzzle(dress, round.From ?? from, (way + Vector3.Up * 0.6f).Normalized(), side, might, round.Wait, low);
                return;
            case Flight.Missile or Flight.Rocket or Flight.Drone:
                for (int n = 0; n < Math.Max(1, rounds.Length); n++) BackBlast(gun, dress, rounds.Length > n && rounds[n].From is { } tube ? tube : from + side * (n % 2 - 0.5f) * (gun.Volley > 1 ? 1.2f : 0), way, rounds.Length > n ? rounds[n].Wait : 0, n, low);
                return;
            case Flight.Torpedo: Dive(dress, from, way); return;
            case Flight.Bomb: return; // it only falls
        }
        for (int n = 0; n < rounds.Length; n++)
        {
            (Vector3 aim, float wait, float flies) = rounds[n];
            if (HandShot(gun, dress, from, aim, way, wait, flies)) continue;
            Vector3 barrel = rounds[n].From is { } mouth ? mouth : from + side * (gun.Volley == 1 ? 0 : (n % 2 - 0.5f) * 0.9f * (gun.Volley > 2 ? 1.5f : 1));
            Vector3 there = aim - barrel;
            if (Rattles(gun))
            {
                if (Aloft) { Strafes(dress, barrel, there, way, side, might, wait, flies); continue; }
                // Three small rounds; the first of them is the one that counts.
                for (int r = 0; r < 3; r++) Add(Kind.Tracer, barrel, there + (r == 0 ? Vector3.Zero : Around(0.9f)), (0.17f + 0.08f * might) * (Naval ? 1.4f : 1), 0, flies + 0.03f, dress.Shot, wait + r * 0.05f, fly: flies, more: 5.6f);
                Rattle(dress, barrel, way, side, Naval ? Math.Max(1.25f, might * 1.5f) : might, wait, low);
                if (gun.Id == "skipping-guns") Skips(barrel, there, wait, flies);
            }
            else if (gun.DamageType == DamageType.Energy)
            {
            	// Two barrels, two lances beside each other.
            	if (gun.Id == "twin-lance") foreach (int hand in (ReadOnlySpan<int>)[-1, 1]) Lance(dress, barrel + side * hand * 0.75f, there, way, might * 0.8f, wait + (hand > 0 ? 0.05f : 0), flies);
            	else Lance(dress, barrel, there, way, might, wait, flies);
            }
            else
            {
                bool great = Naval || might > 1.12f || gun.Range >= 70_000 && gun.Damage >= 120;
                Add(Kind.Tracer, barrel, there, IsFlak(gun) ? 0.22f : (0.24f + 0.20f * might) * (Naval ? 1.35f : 1), 0, flies + 0.04f, dress.Shot with { A = Slug }, wait, fly: flies, more: great ? 15 : 9);
                if (IsFlak(gun)) { Rattle(dress, barrel, way, side, 2.1f, wait, false); continue; }
                // The line of hot air behind the shell of a great gun shows where it went.
                if (great) Add(Kind.Ribbon, barrel, there, (Naval ? 0.24f : 0.14f) * might, 0.7f, Naval ? 1.1f : 0.75f, new Color(0.86f, 0.88f, 0.9f, Naval ? 0.5f : 0.34f), wait + flies * 0.6f, brake: _random.NextSingle(), more: 0);
                Muzzle(dress, barrel, way, side, might, wait, low);
                if (Naval) Salvo(dress, barrel, way, side, might, wait, n);
            }
        }
    }

    /// <summary>What a gun at sea does besides: its light runs over the deck and the water, the water under the barrel is pressed flat, and a bank of smoke stands beside the ship until the wind has it.</summary>
    private void Salvo(in Dress dress, Vector3 end, Vector3 way, Vector3 side, float might, float wait, int number)
    {
        might = Math.Clamp(might, 0.7f, 1.8f);
        Add(Kind.Light, end - way * 3.5f * might, Vector3.Zero, 8.5f * might, 0, 0.24f, dress.Hot * 0.30f, wait);
        if (number % 2 != 0) return; // two barrels share their smoke
        Vector3 sea = (end + way * 4 * might) with { Y = _level + 0.2f };
        Add(Kind.Glow, sea, Vector3.Zero, 15 * might, 0, 0.30f, dress.Hot * 0.30f, wait);
        Add(Kind.Ring, sea, Vector3.Zero, 1, 11 * might, 0.8f, Foam with { A = 0.30f }, wait + 0.03f, more: 0.5f, brake: 2.4f);
        for (int n = 0, all = Some(5); n < all; n++) Add(Kind.Spray, sea + side * Any(-2, 2) * might, way * Any(5, 11) + Vector3.Up * Any(1, 2.6f) + Around(2), 0.35f * might, 1.2f * might, Any(0.45f, 0.8f), Foam with { A = 0.5f }, wait + 0.04f);
        for (int n = 0, all = Some(5); n < all; n++) Add(Kind.Smoke, end + way * (1 + n) * might, way * (9 - 1.3f * n) * might + Around(1.6f), 1.0f * might, (3.2f + 0.4f * n) * might, Any(2.2f, 3.6f), dress.Smoke with { A = 0.42f }, wait + 0.06f, brake: 2.6f);
    }

    /// <summary>The fire, smoke and dust in front of a gun.</summary>
    private void Muzzle(in Dress dress, Vector3 end, Vector3 way, Vector3 side, float might, float wait, bool low)
    {
        float fat = dress.Heavy;
        Add(Kind.Flash, end, way * (5.2f + 0.8f * fat) * might, 1.7f * might * fat, 0, 0.13f, dress.Hot, wait);
        Add(Kind.Light, end + way * might, Vector3.Zero, 3.4f * might, 0, 0.12f, dress.Hot * 0.40f, wait);
        if (low) Add(Kind.Glow, (end + way * 2.5f * might) with { Y = Bottom(end) + 0.25f }, Vector3.Zero, 8 * might, 0, 0.16f, dress.Hot * 0.34f, wait); // the grass under it is lit
        // Out of the brake at the end of the barrel, to both sides.
        foreach (int to in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Flash, end - way * 0.2f, (side * to * 2.1f + way * (dress.Brass ? -0.3f : 0.7f)) * might, 0.75f * might * fat, 0, 0.08f, dress.Hot, wait);
        if (dress.Brass) for (int n = 0; n < 2; n++) Add(Kind.Fire, end + way * (1 + n) * might, way * (13 + 6 * n) * might, 0.7f * might, 1.6f * might, Any(0.18f, 0.30f), Colors.White, wait, brake: 5);
        for (int n = 0, all = Some((int)(4 * fat + might)); n < all; n++) Add(Kind.Smoke, end + way * n * 0.7f, way * (10 + 6 * n) * might + Around(1.8f), (0.95f + 0.15f * n) * might, 2.7f * might * fat, Any(0.7f, 1.4f) * (0.6f + 0.5f * fat), dress.Smoke, wait + 0.02f, brake: 4.2f);
        if (!low || might < 0.85f) return;
        // The pressure blows the dust, or the sea, away from under the barrel.
        Vector3 ground = end + way * 1.6f;
        ground.Y = Bottom(ground);
        bool wet = Wet(ground);
        if (wet)
        {
            Add(Kind.Ring, ground + Vector3.Up * 0.2f, Vector3.Zero, 1, 13 * might, 0.7f, (Foam with { A = 0.35f }) * 0.7f, wait, more: 0.5f, brake: 2.6f);
            for (int n = 0; n < Some(3); n++) Add(Kind.Spray, ground, way * Any(4, 9) + Around(3) + Vector3.Up * Any(1, 3), 0.4f * might, 1.1f, Any(0.4f, 0.7f), Foam with { A = 0.6f }, wait);
            return;
        }
        Color dust = DustOf(ground) with { A = 0.5f };
        for (int n = 0, all = Some((int)(7 * might)); n < all; n++)
        {
            float angle = (n + _random.NextSingle()) * Mathf.Tau / all;
            Add(Kind.Smoke, ground + Vector3.Up * 0.35f, (new Vector3(Mathf.Cos(angle), 0.07f, Mathf.Sin(angle)) * 8 + way * 5) * might * Any(0.7f, 1.2f), 0.55f * might, 1.7f * might, Any(0.6f, 1.1f), dust, wait + 0.03f, ground.Y, 3.2f, 0.3f);
        }
        if (dress.Brass || might > 1.3f) Case(end - way * 5.5f * might, side, 0.30f * might, wait + 0.35f);
    }

    /// <summary>The empty case of a shell flies out.</summary>
    private void Case(Vector3 place, Vector3 side, float size, float wait) =>
        Add(Kind.Chip, place, side * Any(2.4f, 4) + Vector3.Up * Any(3, 5) + Around(0.6f), size * 0.42f, 0, 1.7f, new Color(0.95f, 0.62f, 0.20f), wait, Bottom(place) + 0.1f, 0.3f, more: 2.6f);

    private void Rattle(in Dress dress, Vector3 end, Vector3 way, Vector3 side, float might, float wait, bool low)
    {
        // A small gun fires fast, so its fire has to stand for a moment, or most pictures of it would be dark.
        for (int n = 0; n < 2; n++) Add(Kind.Flash, end, way * Any(2.9f, 3.9f) * (0.6f + might), 1.1f * (0.6f + 0.6f * might), 0, Naval ? 0.12f : 0.085f, dress.Hot, wait + n * 0.09f);
        Add(Kind.Light, end + way * 0.6f, Vector3.Zero, 3 * (0.5f + might), 0, 0.17f, dress.Hot * 0.33f, wait);
        if (_random.NextSingle() < 1.1f * Calm) Add(Kind.Smoke, end + way, way * 5 + Vector3.Up, 0.45f, 1.8f * Math.Max(0.8f, might), Any(0.7f, 1.2f), dress.Smoke with { A = 0.5f }, wait + 0.05f, brake: 3);
        if (low && dress.Brass && _far < 170) Case(end - way * 1.8f, side, 0.13f, wait + 0.05f);
    }

    /// <summary>A charge of light: a glowing slug, steam where it leaves, and no smoke.</summary>
    private void Lance(in Dress dress, Vector3 barrel, Vector3 there, Vector3 way, float might, float wait, float flies)
    {
        Add(Kind.Tracer, barrel, there, 0.72f * might, 0, flies + 0.05f, dress.Shot with { A = Spindle }, wait, fly: flies, more: 5 + 4 * might);
        Add(Kind.Beam, barrel, there, 0.13f * might, 0, 0.34f, dress.Shot * 0.6f, wait + flies * 0.5f); // the air glows after it
        Glares(Glare.Cross, barrel + way * 0.5f, 2.5f * might, dress.Hot, wait);
        Add(Kind.Flash, barrel, way * 3.6f * might, 1.0f * might, 0, 0.12f, dress.Shot, wait);
        Add(Kind.Light, barrel + way, Vector3.Zero, 3.6f * might, 0, 0.18f, dress.Shot * 0.4f, wait);
        for (int n = 0; n < Some(4); n++) Add(Kind.Spark, barrel, way * Any(6, 14) + Around(4), 0.07f, 0, Any(0.15f, 0.3f), dress.Shot, wait);
        // The coils are hot after it: steam leaves the brake to both sides, and the way of the shot hangs in the air until the wind has it.
        Vector3 side = new Vector3(way.Z, 0, -way.X).Normalized();
        foreach (int to in (ReadOnlySpan<int>)[-1, 1])
            for (int n = 0; n < (Height < 0.5f ? 2 : 1); n++) Add(Kind.Smoke, barrel - way * (0.3f + 0.9f * n) * might + side * to * 0.35f * might, side * to * (5.5f - 2.5f * n) * might + Vector3.Up * 1.2f, 0.42f * might, 2.1f * might, Any(0.9f, 1.4f), Steam with { A = 0.6f }, wait + 0.03f + 0.06f * n, brake: 3.4f);
        Add(Kind.Ribbon, barrel, there, 0.06f * might, 0.42f * might, 0.65f, new Color(0.80f, 0.90f, 1.0f, 0.26f), wait + flies, brake: _random.NextSingle());
    }

    /// <summary>A rocket leaves: fire and smoke go backwards, and the ground behind it smokes.</summary>
    private void BackBlast(Weapon gun, in Dress dress, Vector3 from, Vector3 way, float wait, int number, bool low)
    {
        float might = Math.Clamp(Mathf.Sqrt(gun.Damage / 90f), 0.6f, 2.2f);
        bool drone = gun.Flight == Flight.Drone;
        Vector3 up = Aloft ? (Nose + way * 0.3f).Normalized() : gun.Flight == Flight.Rocket || drone ? (way + Vector3.Up * 0.9f).Normalized() : (way + Vector3.Up * 0.3f).Normalized();
        Add(Kind.Light, from, Vector3.Zero, (Aloft ? 2.2f : 2.8f) * might, 0, 0.16f, dress.Hot * (Aloft ? 0.32f : 0.4f), wait);
        if (drone)
        {
            // A catapult: a puff of air, no fire.
            for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, from, Around(3) - up * 3, 0.5f, 1.6f, Any(0.5f, 0.9f), dress.Smoke with { A = 0.35f }, wait, brake: 3);
            return;
        }
        // It comes out behind the launcher, low over the ground, and not out of its roof.
        Vector3 stern = Aloft || Rear < 1 ? from : (from - way * Rear) with { Y = Mathf.Lerp(from.Y, Bottom(from), 0.45f) };
        Add(Kind.Flash, stern, (Aloft ? -up : -way) * (Aloft ? 3.0f : 4.2f) * Math.Min(might, Aloft ? 0.9f : 2), (Aloft ? 0.7f : 1.2f) * Math.Min(might, Aloft ? 0.9f : 2), 0, 0.14f, dress.Hot, wait);
        int clouds = !low ? 1 : Some(number == 0 ? 6 : 3);
        for (int n = 0; n < clouds; n++) Add(Kind.Smoke, stern - (Aloft ? up : way) * (0.4f + n * 0.4f), (Aloft ? -up : -way) * (5 + 5 * n) * might + Around(1), (0.5f + 0.1f * n) * might, 2.0f * might * dress.Heavy, Any(0.9f, 1.8f), dress.Smoke with { A = 0.55f }, wait, brake: 3.4f);
        if (!low || number > 0 || might < 0.8f) return;
        Vector3 ground = stern - way * 1.5f;
        ground.Y = Bottom(ground);
        if (Wet(ground)) return;
        for (int n = 0; n < Some(6); n++) Add(Kind.Smoke, ground + Vector3.Up * 0.4f, -way * Any(6, 13) + new Vector3(Any(-6, 6), 0.5f, Any(-6, 6)), 0.7f, 2, Any(0.8f, 1.5f), DustOf(ground) with { A = 0.45f }, wait + 0.04f, ground.Y, 2.6f, 0.4f);
    }

    /// <summary>A torpedo goes into the water.</summary>
    private void Dive(in Dress dress, Vector3 from, Vector3 way)
    {
        Vector3 sea = (from + way * 3) with { Y = Math.Max(_level, Bottom(from)) + 0.2f };
        Add(Kind.Flash, from, way * 2.6f, 0.7f, 0, 0.10f, dress.Hot * 0.7f);
        for (int n = 0; n < 3; n++) Add(Kind.Smoke, from, way * Any(3, 8) + Around(1), 0.5f, 1.4f, Any(0.5f, 0.9f), dress.Smoke, brake: 3);
        for (int n = 0; n < Some(8); n++) Add(Kind.Spray, sea, new Vector3(Any(-3, 3), Any(3, 7), Any(-3, 3)) + way * 5, 0.6f, 1.2f, Any(0.5f, 0.9f), Foam, 0.12f);
        Add(Kind.Ring, sea, Vector3.Zero, 0.8f, 7, 0.9f, (Foam with { A = 0.7f }) * 0.8f, 0.12f, more: 0.3f);
    }

    // ---- On the way ----

    /// <summary>The fire and the smoke behind what flies with an engine. Call it in every picture.</summary>
    /// <param name="last">Where the smoke ends that is there already.</param>
    /// <param name="gone">How far it has flown.</param>
    /// <param name="seed">Its own number, so that the pieces of its smoke fit together.</param>
    /// <returns>Where the smoke ends now.</returns>
    public Vector3 Fly(Weapon gun, in Dress dress, Vector3 last, Vector3 here, Vector3 way, float gone, float seed, float delta, Wing wing = Wing.None, bool between = false)
    {
        if (!InView(here)) return here;
        if (delta <= 0) return last; // the match stands still, and so does what was lit in the last picture
        float might = Math.Clamp(Mathf.Sqrt(gun.Damage / 90f), 0.6f, 2.2f), blink = Math.Max(0.05f, delta * 1.6f);
        if (wing != Wing.None) return Soars(wing, dress, last, here, way, gone, seed, blink, between);
        if (Thrown(gun)) return Fuse(last, here, way, gone, seed, blink);
        switch (gun.Flight)
        {
            case Flight.Torpedo when gun.Id == "snare-hold": return here; // a net closes under water
            case Flight.Rocket when gun.Id == "talon-charge":
                // Three feathers of light close together, and a thin trace that fades at once.
                for (int n = 0; n < 3; n++)
                {
                    float turn = gone * 0.5f + n * Mathf.Tau / 3;
                    Vector3 beside = new Vector3(way.Z, 0, -way.X).Normalized() * Mathf.Cos(turn) * 0.32f + Vector3.Up * Mathf.Sin(turn) * 0.32f;
                    Add(Kind.Flash, here + beside, -way * 2.6f, 0.26f, 0, blink, Turquoise);
                }
                Add(Kind.Light, here, Vector3.Zero, 1.3f, 0, blink, Turquoise * 0.7f);
                if (last.DistanceTo(here) < 2) return last;
                Add(Kind.Beam, last, here - last, 0.10f, 0, 0.22f, Turquoise * 0.5f);
                return here;
            case Flight.Torpedo:
                // A pale light under the water, and air that comes up behind it.
                Add(Kind.Light, here with { Y = here.Y + 0.2f }, Vector3.Zero, 2.6f, 0, blink, (dress.Brass ? new Color(0.9f, 0.55f, 0.2f) : new Color(0.25f, 0.8f, 1.1f)) * 0.4f);
                if (last.DistanceTo(here) < 1.3f) return last;
                Add(Kind.Ribbon, last + Vector3.Up * 0.3f, here - last, 0.42f, 0.8f, 1.1f, Foam with { A = 0.75f }, brake: seed, more: gone);
                if (_random.NextSingle() < 0.35f) Add(Kind.Spray, here + Vector3.Up * 0.2f, Vector3.Up * Any(1.5f, 3) + Around(0.5f), 0.4f, 0.7f, 0.6f, Foam);
                return here;
            case Flight.Bomb:
                if (gun.Damage >= 300 && last.DistanceTo(here) > 2.5f) { Add(Kind.Ribbon, last, here - last, 0.10f, 0.4f, 0.5f, new Color(0.9f, 0.92f, 0.95f, 0.28f), brake: seed, more: gone); return here; }
                return last.DistanceTo(here) > 2.5f ? here : last;
            case Flight.Drone:
                Add(Kind.Light, here - way * 0.7f, Vector3.Zero, 1.5f, 0, blink, dress.Shot);
                Add(Kind.Flash, here - way * 1.2f, -way * 2.2f, 0.45f, 0, blink, dress.Hot);
                if (last.DistanceTo(here) < 2.6f) return last;
                Add(Kind.Ribbon, last, here - last, 0.17f, 0.5f, 1.0f, new Color(0.8f, 0.82f, 0.85f, 0.5f), brake: seed, more: gone);
                return here;
            case Flight.Lob:
                // The great shells glow, so that one can follow them and get out of the way.
                Add(Kind.Light, here, Vector3.Zero, 2.4f * might, 0, blink, dress.Hot * 0.8f);
                Glares(Glare.Ball, here, 1.1f * might, dress.Hot, life: blink);
                break;
            default:
                Add(Kind.Flash, here - way * 0.4f, -way * Any(2.4f, 3.4f) * might, 0.75f * might, 0, blink, dress.Hot);
                Add(Kind.Light, here - way * 0.9f, Vector3.Zero, 1.5f * might, 0, blink, dress.Hot * 0.55f);
                Add(Kind.Light, here - way * 0.2f, Vector3.Zero, 0.45f * might, 0, blink, new Color(2.2f, 2.0f, 1.7f)); // the bright point that the eye follows
                break;
        }
        // One long piece of smoke after another, longer ones when many fly or when one looks from far.
        if (last.DistanceTo(here) < 2.6f / Calm * (_far > 230 ? 1.6f : 1)) return last;
        bool lob = gun.Flight == Flight.Lob, rocket = gun.Flight == Flight.Rocket;
        Color smoke = lob ? dress.Smoke with { A = 0.30f } : rocket ? (dress.Brass ? new Color(0.42f, 0.36f, 0.31f, 0.52f) : new Color(0.72f, 0.74f, 0.76f, 0.55f)) : dress.Brass ? new Color(0.52f, 0.46f, 0.41f, 0.6f) : new Color(0.86f, 0.89f, 0.93f, 0.6f);
        // The bands of a great salvo are thinner and clearer, or nobody would see who stands below.
        float salvo = gun.Volley > 5 ? 0.72f : 1;
        smoke.A *= salvo * salvo * (0.55f + 0.45f * Calm);
        Add(Kind.Ribbon, last, here - last, (rocket ? 0.32f : 0.24f) * might * salvo, (rocket ? 0.85f : 0.62f) * might * dress.Heavy * salvo, (rocket ? 1.45f : lob ? 1.1f : 1.25f) * (0.5f + 0.5f * Calm), smoke, brake: seed, more: gone);
        return here;
    }
}
