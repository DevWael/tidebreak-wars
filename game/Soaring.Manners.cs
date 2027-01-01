using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Each jet has a way of flying of its own: docs/sky-alive.md. Where it is and where it aims is not touched: only how it lies there.
public sealed partial class Soaring
{
    /// <summary>Off for pictures of how it was before.</summary>
    public static bool Flies { get; internal set; } = UnitModels.Weighs && !OS.GetCmdlineUserArgs().Contains("--old-air");

    /// <param name="Most">How far it lies in its hardest curve, in radians.</param>
    /// <param name="Beat">How fast it rolls there: 9 snaps, 2 takes its time.</param>
    /// <param name="Damp">Below 1.2 it swings a little too far and back, like one whose pilot is in a hurry.</param>
    /// <param name="Lags">So long after its roll its nose comes around, in s.</param>
    /// <param name="Rears">How far its nose comes up at the start and before it touches the ground.</param>
    /// <param name="Soft">How far its wings bend.</param>
    /// <param name="Trembles">Wires and old engines: it is never quite still.</param>
    private readonly record struct Manner(float Most, float Beat, float Damp, float Lags, float Rears, float Soft, float Trembles = 0);

    /// <summary>Looked up once for each aircraft, not in every picture.</summary>
    private static Manner Own(ref Wing it, UnitType type)
    {
        if (it.Of != type) (it.Of, it.How) = (type, MannerOf(type));
        return it.How;
    }

    private static Manner MannerOf(UnitType type) => type.Model switch
    {
        "kestrel" => new(1.22f, 9.5f, 1.25f, 0.10f, 0.34f, 0.5f),            // an interceptor: it snaps over, and is round
        "swallow" => new(1.34f, 10.5f, 0.95f, 0.07f, 0.30f, 0.9f),           // a bird: farthest of all, and it swings back
        "comet" => new(0.98f, 5.2f, 0.85f, 0.24f, 0.40f, 0.4f, 0.006f),      // an engine with wings: it throws itself over, and wallows
        "arrow" => new(0.80f, 4.4f, 1.5f, 0.30f, 0.30f, 0.3f),               // too fast to turn
        "nightjar" => new(0.84f, 4.4f, 1.4f, 0.28f, 0.24f, 1.0f),            // calm and wide
        "ghost" => new(0.70f, 3.8f, 1.6f, 0.30f, 0.18f, 0.9f),               // flat as a tray: nobody is meant to see it lean
        "blizzard" => new(0.64f, 3.2f, 1.25f, 0.38f, 0.26f, 1.0f),            // heavy: it takes its time over, and back
        "night-owl" => new(0.68f, 4.0f, 1.1f, 0.26f, 0.22f, 1.0f),           // soft
        "cloudbreaker" => new(0.36f, 1.7f, 1.5f, 0.45f, 0.16f, 1.0f),        // a ship of the air
        "solar-ibis" => new(0.24f, 1.5f, 1.2f, 0.5f, 0.12f, 1.0f),           // all wing
        "night-crane" => new(0.80f, 4.4f, 0.75f, 0.16f, 0.24f, 0.6f, 0.02f), // wood, wire and cloth
        "dragon-kite" => new(0.86f, 4.6f, 0.7f, 0.14f, 0.2f, 0),
        "simurgh" => new(0.40f, 2.2f, 1.2f, 0.4f, 0.14f, 0),
        "wren" => new(1.3f, 12, 1.1f, 0.05f, 0.2f, 0.6f),
        "fledgling" => new(1.1f, 9, 0.8f, 0.08f, 0.2f, 0),
        _ => new(0.9f, 6, 1.2f, 0.15f, 0.25f, 0.5f),
    };

    /// <summary>It rolls first, and only then does its nose come around. Away from a curve it is level before it flies straight.</summary>
    private void Fly(ref Wing it, in Manner how, UnitType type, float heading, float sits, float above, float climbs, float full, float dt, out float bank, out float nose)
    {
        float most = Math.Max(0.2f, type.Turn * Tide.TicksPerSecond / 1000f), part = Math.Clamp(it.Turn / most, -1.3f, 1.3f);
        bank = how.Most * Math.Sign(part) * Math.Min(1, Mathf.Pow(Math.Abs(part), 0.8f) * 1.08f);
        // Slow, and close over the ground: nobody lies on his wing there.
        float low = type.Low ? 0 : 1 - Mathf.SmoothStep(2, 9, above);
        bank *= 1 - 0.75f * low;
        bank += it.Wound * 0.10f * Hurts;
        float rises = Mathf.SmoothStep(0.01f, 0.12f, climbs), sinks = Mathf.SmoothStep(-0.02f, -0.15f, climbs);
        // It was up, and is low now: it comes home. Near the field its way is flat, so how fast it sinks says nothing there.
        it.Home = sits < 0.9f && !type.Low && (it.Home || above > 12);
        float comes = it.Home ? 1 - Mathf.SmoothStep(1.5f, 8.5f, above) : 0;
        // It rears up from the field. It comes down with its nose a little low, and pulls it up before it touches.
        nose = -how.Rears * rises * (0.55f + 0.45f * low) + 0.10f * sinks * (1 - comes) - how.Rears * 0.9f * comes;
        it.Rises = rises;
        // It touches the field short of its place, and rolls there.
        if (!it.Home) it.Rolls = Math.Max(0, it.Rolls - dt * Math.Max(0.5f, it.Rolls * 1.9f));
        else it.Rolls = Mathf.Lerp(it.Rolls, RollOf(type) * comes, 1 - Mathf.Exp(-dt / 0.25f));
        // In a hard curve it pulls.
        nose -= 0.13f * Math.Abs(it.Bank) / Math.Max(0.5f, how.Most) * (1 - low);
        nose = Math.Clamp(nose, -0.5f, 0.5f);
        it.Pulls = Math.Abs(it.Bank) / 1.1f * Math.Min(1, Math.Abs(part)) + 0.7f * rises * (1 - low * 0.5f);
        // The nose follows. It never looks far from where it flies, and a shot leaves straight ahead.
        float follows = 1 - Mathf.Exp(-dt / Math.Max(0.02f, how.Lags * (1 - 0.7f * low)));
        it.Yaw = Mathf.LerpAngle(it.Yaw, heading, sits > 0.9f ? 1 - Mathf.Exp(-9 * dt) : follows);
        float off = Mathf.AngleDifference(heading, it.Yaw);
        if (Math.Abs(off) > 0.30f) it.Yaw = heading + 0.30f * Math.Sign(off);
    }

    /// <summary>So far it rolls after it has touched the ground, in m. A pad is not long.</summary>
    private static float RollOf(UnitType type) => Math.Min(4.2f, 0.4f * UnitModels.LengthOf(type));

    /// <summary>How hurt the one is that is drawn now, 0 to 1. Told before <see cref="Lean"/>.</summary>
    public float Hurts { get; set; }
    /// <summary>How strong the wind is, 0 to 1: airships and light ones sway in it.</summary>
    public float Wind { get; set; }

    /// <summary>What hangs in the air: an airship sways on the wind, and whoever is hit badly hangs on one side and is caught again and again.</summary>
    private void Hangs(ref Wing it, int unit, UnitType type, float pushed, bool airship, float heading, float dt, ref float bank, ref float nose)
    {
        // It leans first, then its nose goes around, and its tail swings out a little too far.
        float quick = (airship ? 2.2f : 8) / Mathf.Sqrt(HeavyOf(type));
        for (float left = Math.Min(dt, 0.5f); left > 1e-5f; left -= 0.017f)
        {
            float step = Math.Min(left, 0.017f);
            it.YawPace += (Mathf.AngleDifference(it.Yaw, heading) * quick * quick - it.YawPace * quick * 1.05f) * step;
            it.Yaw += it.YawPace * step;
        }
        if (Mathf.AngleDifference(heading, it.Yaw) is var off && Math.Abs(off) > 0.42f) it.Yaw = heading + 0.42f * Math.Sign(off);
        float t = (float)it.Seen + unit * 1.7f;
        if (airship)
        {
            bank += (0.022f + 0.05f * Wind) * (Mathf.Sin(t * 0.46f) + 0.5f * Mathf.Sin(t * 0.83f + 1));
            nose += (0.014f + 0.03f * Wind) * Mathf.Sin(t * 0.37f + 2);
        }
        // What pulls itself ahead looks down a little, no more: it is no toy on a string. A bird beats its wings instead.
        else if (nose > 0)
        {
            float most = type.Lifts > 0 ? 0.18f : 0.28f + 0.35f * (1 - Math.Min(1, HeavyOf(type))); // small drones may lunge
            nose = most * MathF.Tanh(nose / most);
        }
        if (Hurts > 0.35f) bank += it.Wound * (Hurts - 0.35f) * (0.20f + 0.10f * Mathf.Sin(t * 2.3f) * Mathf.Sin(t * 0.7f));
        it.Pulls = airship ? 0 : Math.Clamp(Math.Abs(it.Bank) * 0.9f + 0.9f * Math.Max(0, pushed) + 1.5f * Math.Max(0, -it.Nose), 0, 1);
    }

    /// <summary>What its crew does with stick and lever, and what the air does to its wings.</summary>
    private void Steer(ref Wing it, int unit, UnitType type, float sits, float above, bool aims, double clock, float dt, bool jet)
    {
        bool grounded = sits >= 0.97f;
        // Wheels come down when it is nearly home, and go up when it has left.
        float low = type.Low ? 0 : 1 - Mathf.SmoothStep(9, 13, above);
        it.Gear = Mathf.MoveToward(it.Gear, grounded || jet && low > 0.3f ? 1 : 0, dt * 1.3f);
        if (Hurts > 0 && it.Wound == 0) it.Wound = unit % 2 == 0 ? 1 : -1;
        if (dt <= 0) return;
        Manner how = jet ? Own(ref it, type) : new(0.5f, 4, 1, 0.1f, 0, 1);
        // The tips go up when the wings carry more than its weight, and hang a little when they carry nothing.
        float wanted = (grounded ? -0.45f : -0.05f + 0.95f * it.Pulls) * how.Soft, t = (float)clock;
        if (!grounded) wanted += how.Soft * (0.10f + 0.16f * Wind) * (Mathf.Sin(t * 1.9f + unit) + 0.6f * Mathf.Sin(t * 3.3f + unit * 2.3f));
        if (type.Lifts > 0 && !grounded) wanted += (0.34f + 0.45f * Math.Clamp(it.Pulls, 0, 1)) * Mathf.Sin(it.Beats);
        it.Beats = (it.Beats + dt * (2.6f + 4.2f * Math.Clamp(it.Pulls, 0, 1))) % Mathf.Tau;
        float beat = 13 / Mathf.Sqrt(Math.Max(0.5f, HeavyOf(type)));
        if (sits >= 0.97f && it.Sits < 0.97f) it.FlexPace -= 7 * how.Soft;
        for (float left = Math.Min(dt, 0.5f); left > 1e-5f; left -= 0.017f)
        {
            float step = Math.Min(left, 0.017f);
            it.FlexPace -= ((it.Flex - wanted) * beat * beat + it.FlexPace * beat * 0.42f) * step;
            it.Flex += it.FlexPace * step;
            it.BeatPace -= ((it.Beat - Math.Clamp(it.BankPace * 0.25f, -1, 1)) * beat * beat + it.BeatPace * beat * 0.5f) * step;
            it.Beat += it.BeatPace * step;
        }
        // A bird carries its claws under its tail while it flies, stretches them out where it stays, and opens them over what it wants.
        if (type.Lifts > 0) it.Claws = Mathf.MoveToward(it.Claws, aims ? 1 : it.Speed > 9 ? -1 : 0.25f, dt * 1.6f);
        if (aims) it.Seeks = 0;
        else if (clock > it.NextLook)
        {
            // It looks for something below: to one side, to the other, and a while ahead.
            float luck = Luck(unit, clock);
            (it.Seeks, it.NextLook) = (luck < 0.3f ? 0 : (luck - 0.3f) / 0.7f * (it.Seeks > 0 ? -1 : 1), clock + 1.2 + 2.6 * Luck(unit + 5, clock));
        }
        it.Looks = Mathf.Lerp(it.Looks, it.Seeks + Math.Clamp(it.Turn * 0.4f, -0.6f, 0.6f), 1 - Mathf.Exp(-4.5f * dt));
    }

    private static float Luck(int unit, double clock) { float s = Mathf.Sin(unit * 12.9898f + (float)(clock % 1000) * 7.13f) * 43758.547f; return s - MathF.Floor(s); }

    /// <summary>How it is steered now, for the parts that move: UnitModels.Wings.cs.</summary>
    public Steering SteeringOf(int unit, UnitType type)
    {
        ref Wing it = ref _wings[unit];
        if (!Flies) return default;
        // The rudders of an airship are all it has, and they stand long before it turns.
        if (Airship(type)) return new Steering(Math.Clamp(it.Turn * 2.2f, -1, 1), Math.Clamp(-it.Nose * 5, -1, 1), 0, Math.Clamp(it.Looks, -1, 1), Math.Clamp(it.Flex, -1, 1), Math.Clamp(it.Beat, -1, 1));
        // Ailerons work while it rolls, and a little against it while it lies still in its curve. The tail pulls in every curve.
        return new Steering(Math.Clamp(it.BankPace * 0.55f - 0.12f * it.Bank, -1, 1), Math.Clamp(-it.Nose * 1.9f - it.NosePace * 0.5f + 0.35f * Math.Abs(it.Bank), -1, 1),
            type.Lifts > 0 ? it.Claws : type.Jet ? it.Gear : 0, Math.Clamp(it.Looks, -1, 1), Math.Clamp(it.Flex, -1, 1), Math.Clamp(it.Beat, -1, 1));
    }

    /// <summary>How far its wheels are out, how hard its wings pull, from 0 to 1, how far it lies over, on which side it was hit (-1 is its right), and how hard it climbs.</summary>
    public (float Wheels, float Pulls, float Bank, float Wound, float Rises) StateOf(int unit) => (_wings[unit].Gear, _wings[unit].Pulls, _wings[unit].Bank, _wings[unit].Wound, _wings[unit].Rises);
}
