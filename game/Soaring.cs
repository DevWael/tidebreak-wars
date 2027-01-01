using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// How aircraft hang in the air: they lean into a curve, put the nose down to go faster and up to stop, give way when they are hit, and rock on
/// their legs when they touch down. A small drone does it at once, an airship takes its time. It is also how a ship lies on dry ground.
/// All of it is for the eye: docs/weight.md.
/// </summary>
public sealed partial class Soaring
{
    private struct Wing
    {
        public Vector3 Place;
        public float Heading, Speed, Slow, Turn, Bank, BankPace, Nose, NosePace, Sinks, SinksPace, Sits, Lists, Drifts, DriftsPace, Aside, AsidePace, Yaw, YawPace, Beats, Rises, Flex, FlexPace, Beat, BeatPace, Pulls, Gear, Claws, Looks, Seeks, Wound, Rolls;
        public double Seen, NextLook;
        public bool Home;
        public UnitType? Of;
        public Manner How;
    }

    private readonly Wing[] _wings = new Wing[Snapshot.Capacity];

    /// <summary>Gas or a hull as long as a ship carries it. A gunship may be as hard to shoot down, but it hangs under its rotor: what can set down on the ground is one.</summary>
    private static bool Airship(UnitType type) => World.FallsHard(type) && type.Grounded < 0;

    /// <summary>How heavy it is for the eye: 0.35 for a drone, 1 for a fighter, up to 2.6 for an airship.</summary>
    private static float HeavyOf(UnitType type) => Airship(type) ? Math.Clamp(UnitModels.LengthOf(type) / 8, 1.7f, 2.6f) : Math.Clamp(UnitModels.LengthOf(type) / 11, 0.35f, 1.6f);

    /// <summary>How an aircraft leans now. Call it once for each in every picture.</summary>
    /// <param name="sits">How far it is down on its legs, from 0 to 1.</param>
    /// <param name="jammed">Nobody holds the stick.</param>
    /// <param name="off">How far its body is from where it is: down into its legs, and on its way, because nothing holds it in the air. In m.</param>
    public Basis Lean(int unit, UnitType type, Vector3 place, float heading, float sits, bool jammed, double clock, float delta, out Vector3 off, float above = 99, bool aims = false)
    {
        ref Wing it = ref _wings[unit];
        if (!UnitModels.Weighs)
        {
            // How it was before, for pictures side by side.
            (float turned, float idle) = (delta > 0 && clock - it.Seen < 0.3 ? Mathf.AngleDifference(it.Heading, heading) / delta * 0.05f : 0, jammed ? 0.35f * Mathf.Sin((float)clock * 9 + unit) : 0.03f * Mathf.Sin((float)clock * 1.3f + unit * 2.1f));
            (it.Bank, bool stays, bool goes) = (Mathf.Lerp(it.Bank, sits > 0.6f ? 0 : Math.Clamp(turned * (type.Jet ? 9 : 2), type.Jet ? -0.95f : -0.3f, type.Jet ? 0.95f : 0.3f), 1 - Mathf.Exp(-5 * delta)), sits > 0.6f, place.DistanceTo(it.Place) > 0.01f);
            (it.Place, it.Heading, it.Seen, off) = (place, heading, clock, Vector3.Zero);
            return new Basis(Vector3.Up, heading) * new Basis(Vector3.Right, stays ? 0 : type.Jet ? idle * 0.5f : goes ? 0.22f + idle : idle) * new Basis(Vector3.Back, -it.Bank + (stays ? 0 : idle));
        }
        Vector3 went = place - it.Place;
        float dt = delta, heavy = HeavyOf(type), rests = Mathf.SmoothStep(0.55f, 0.98f, sits);
        bool jet = type.Jet, airship = Airship(type);
        Manner? flies = Flies && jet && !airship ? Own(ref it, type) : null;
        if (clock - it.Seen > Math.Max(0.3, delta * 2.5) || went.LengthSquared() > 400) it = new Wing { Heading = heading, Sits = sits, Gear = sits > 0.5f ? 1 : 0, Yaw = heading, Seeks = it.Seeks };
        else if (dt > 0)
        {
            float full = Math.Max(3, type.Speed * Tide.TicksPerSecond / 1000f), soon = 1 - Mathf.Exp(-dt / 0.09f);
            float before = it.Speed;
            it.Speed = Mathf.Lerp(it.Speed, (went.X * Mathf.Sin(heading) + went.Z * Mathf.Cos(heading)) / dt, soon);
            it.Slow = Mathf.Lerp(it.Slow, it.Speed, 1 - Mathf.Exp(-dt / (0.45f + 0.35f * heavy)));
            it.Turn = Mathf.Lerp(it.Turn, Mathf.AngleDifference(it.Heading, heading) / dt, soon);
            float climbs = Math.Clamp(went.Y / dt / full, -1, 1), hurries = Math.Clamp(it.Speed / full, 0, 1.2f), pushed = Math.Clamp((it.Speed - it.Slow) / full, -1, 1);
            // A wing turns by leaning, so it leans far. An airship hardly does, and to the outside.
            // What hangs under a rotor leans before it turns.
            // A drone may lie far over, a large one less, and nobody flies like that with a squad on board.
            float lies = (0.62f - 0.12f * Math.Clamp(heavy - 0.35f, 0, 1.2f)) * (type.Seats > 0 ? 0.72f : 1);
            float bank = airship ? -Math.Clamp(it.Turn * 0.5f, -0.09f, 0.09f) : jet ? Math.Clamp(it.Turn * 0.62f, -1.05f, 1.05f) : Math.Clamp(it.Turn * (0.42f + 0.58f * hurries) * 0.62f, -lies, lies);
            float nose = airship ? 0.05f * hurries + (Flies && pushed > 0 ? 0.14f : 0.30f) * pushed - 0.30f * climbs : jet ? 0.12f * pushed - 1.1f * climbs : (0.21f * hurries + 0.72f * pushed) * (type.Seats > 0 ? 0.72f : 1); // a helicopter pulls itself ahead with its nose down, and sits back to stop
            if (flies is { } how) Fly(ref it, how, type, heading, sits, above, climbs, full, dt, out bank, out nose);
            else if (Flies) Hangs(ref it, unit, type, pushed, airship, heading, dt, ref bank, ref nose);
            (bank, nose) = (bank * (1 - rests), nose * (1 - rests));
            // Down on its wheels it still rolls a little, and its nose stays up until it is slow.
            if (flies is { } comes && sits > 0.9f && it.Rolls > 0) nose = -comes.Rears * 0.8f * Mathf.SmoothStep(0.3f, 0.75f, it.Rolls / RollOf(type));
            float beat = (rests > 0.5f ? 8.5f : jet ? 6.5f : 5) / Mathf.Sqrt(heavy) / (airship ? 1.8f : 1), damp = beat * (rests > 0.5f ? 0.5f : airship ? 0.75f : jet ? 1.15f : 0.72f);
            if (flies is { } own_ && rests <= 0.5f) (beat, damp) = (own_.Beat, own_.Beat * own_.Damp);
            // It touches the ground: down into its legs, and a wobble.
            if (sits >= 0.97f && it.Sits < 0.97f)
            {
                it.SinksPace -= 1.5f;
                it.BankPace += (unit % 2 == 0 ? 0.30f : -0.30f) / Mathf.Sqrt(heavy);
                it.NosePace += 0.34f / Mathf.Sqrt(heavy);
            }
            // Nothing in the air holds it: it goes on where its rotors want to stop, and hangs back for a moment when they pull. Wings fly on anyhow.
            float slow_ = 0.55f * beat, far = Math.Min(2.6f, 0.45f + 0.15f * UnitModels.LengthOf(type));
            if (!jet || airship) (it.DriftsPace, it.AsidePace) = (it.DriftsPace - (it.Speed - before) / full * far * slow_ * 1.8f * (1 - rests), it.AsidePace - it.Turn * hurries * dt * far * slow_ * 0.9f * (1 - rests));
            for (float left = Math.Min(dt, 0.5f); left > 1e-5f; left -= 0.017f)
            {
                float step = Math.Min(left, 0.017f);
                it.DriftsPace -= (it.Drifts * slow_ * slow_ + it.DriftsPace * slow_ * 0.9f) * step;
                it.Drifts += it.DriftsPace * step;
                it.AsidePace -= (it.Aside * slow_ * slow_ + it.AsidePace * slow_ * 0.9f) * step;
                it.Aside += it.AsidePace * step;
                it.BankPace -= ((it.Bank - bank) * beat * beat + it.BankPace * damp * (jet || rests > 0.5f ? 1 : 1.5f)) * step;
                it.Bank += it.BankPace * step;
                it.NosePace -= ((it.Nose - nose) * beat * beat + it.NosePace * damp) * step;
                it.Nose += it.NosePace * step;
                it.SinksPace -= (it.Sinks * 90 + it.SinksPace * 7) * step;
                it.Sinks += it.SinksPace * step;
            }
        }
        if (Flies) Steer(ref it, unit, type, sits, above, aims, clock, dt, jet && !airship);
        (it.Place, it.Heading, it.Seen, it.Sits) = (place, heading, clock, sits);
        float now = (float)clock, own = unit * 2.1f, air = (1 - rests) * (jet ? 0.012f : airship ? 0.012f : 0.03f / Mathf.Sqrt(heavy)), slow = airship ? 0.5f : 1.3f;
        float sways = jammed ? (1 - rests) * 0.35f * Mathf.Sin(now * 9 + unit) : air * Mathf.Sin(now * slow + own), nods = jammed ? sways : air * 0.8f * Mathf.Sin(now * slow * 0.77f + own * 1.7f);
        float down = rests > 0 ? Math.Clamp(it.Sinks, -0.35f, 0.15f) * rests : (1 - rests) * (jet ? 0 : (airship ? 0.25f : 0.14f) * Mathf.Sin(now * slow * 0.6f + own));
        // Its tail does not go into the field while its nose is up.
        if (jet && Flies && !airship && it.Rolls > 0) down += Math.Clamp(-it.Nose, 0, 0.4f) * rests * 0.24f * UnitModels.LengthOf(type);
        // With its nose up it rises a little before it hangs still.
        if (!jet) down += (1 - rests) * Math.Clamp(-it.Nose, 0, 0.5f) * (airship ? 0 : 1.6f);
        // And with its nose far down it turns around its bow, or a long one would plough the ground.
        if (!jet && !airship) down += (1 - rests) * Math.Clamp(it.Nose - 0.22f, 0, 0.4f) * 0.42f * UnitModels.LengthOf(type);
        float along = it.Drifts - it.Rolls;
        off = new Vector3(Mathf.Sin(heading) * along + Mathf.Cos(heading) * it.Aside, down, Mathf.Cos(heading) * along - Mathf.Sin(heading) * it.Aside);
        return new Basis(Vector3.Up, Flies ? it.Yaw : heading) * new Basis(Vector3.Right, Math.Clamp(it.Nose, -0.6f, 0.6f) + nods) * new Basis(Vector3.Back, -Math.Clamp(it.Bank, -1.35f, 1.35f) + sways);
    }

    /// <summary>Something burst at it: it is thrown aside, and catches itself again.</summary>
    /// <param name="way">Where it is pushed, in the world.</param>
    public void Struck(int unit, UnitType type, Vector3 way, float damage)
    {
        ref Wing it = ref _wings[unit];
        float strong = Math.Min(0.9f, 3.2f * damage / Math.Max(1, type.Health)) / Mathf.Sqrt(HeavyOf(type));
        if (strong < 0.05f) return;
        float to = Mathf.Atan2(way.X, way.Z) - it.Heading;
        it.BankPace = Math.Clamp(it.BankPace + Mathf.Sin(to) * strong * 2.2f, -2.5f, 2.5f);
        it.NosePace = Math.Clamp(it.NosePace + Mathf.Cos(to) * strong * 1.2f, -1.5f, 1.5f);
        it.BeatPace = Math.Clamp(it.BeatPace + Mathf.Sin(to) * strong * 9, -8, 8);
        it.Wound = Mathf.Sin(to) > 0 ? 1 : -1; // it was pushed to there, so it was hit on the other side
    }

    /// <summary>A ship on dry ground lies down on one side, slowly, and comes up again with the water.</summary>
    public Basis Lists(int unit, UnitType type, bool dry, bool isNew, float delta)
    {
        ref Wing it = ref _wings[unit];
        it.Lists = isNew ? dry ? 1 : 0 : Mathf.MoveToward(it.Lists, dry ? 1 : 0, delta * (dry ? 0.32f : 0.5f));
        if (it.Lists <= 0) return Basis.Identity;
        float lies = Mathf.SmoothStep(0, 1, it.Lists), side = unit % 2 == 0 ? 1 : -1;
        return Basis.FromEuler(new Vector3(-0.03f * lies, 0, side * lies * Math.Clamp(3.2f / UnitModels.LengthOf(type), 0.07f, 0.17f)));
    }
}
