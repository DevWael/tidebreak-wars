using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The walking island as everybody sees it: nothing so large can hide. A copy, because the rules work beside the drawing. docs/walking-island.md.</summary>
/// <param name="Health">What is left of each part, from 0 to 1. 0: it is gone.</param>
/// <param name="Lost">The tick in which each part was lost, or 0, and LostAt where that was.</param>
/// <param name="Homeless">Which of the players have no base any more.</param>
/// <param name="Next">Ticks until it kneels or stands up again, or -1.</param>
/// <param name="Broke">The tick in which its rock broke off, or 0, and where it was then.</param>
public sealed record IsleView(int Player, int Team, IsleState State, int Since, int Act, int Turned, int FellAt, Vector2 Place, Vector2 Face, float[] Health, int[] Lost, Vector3[] LostAt,
    (Vector3 To, Vector3 From, int Lifted)[] Feet, int Broke, Vector2 BrokeAt, Vector2 BrokeFace, float BrokeLift, IsleMark[] Marks, float Shield, Vector2 Goal, bool Ashore, bool Down, int[] Slots, int Walked, int Next, bool[] Homeless)
{
    /// <summary>The peak and the deck are never lower than this under the highest sea, or it would drown while it sleeps.</summary>
    public const float Deepest = -8.5f;

    /// <summary>Where a part is, on the ground below it. It is known also while nobody can hit it.</summary>
    public Vector2 SpotOf(int part)
    {
        (IslePart kind, _, int side, int ahead) = IslePlan.Parts[part];
        if (kind == IslePart.Leg) return new Vector2(Feet[part - IslePlan.FirstLeg].To.X, Feet[part - IslePlan.FirstLeg].To.Z);
        return Place + new Vector2(Face.Y, -Face.X) * (side / 1000f) + Face * (ahead / 1000f);
    }

    public int Gone => Lost.Take(IslePlan.Heart).Count(l => l != 0);

    public static IsleView? Of(Match match)
    {
        World world = match.World;
        if (world.Isle is not { } isle) return null;
        Map map = world.Map;
        Vector3 Under(int x, int y) => new(x / 1000f, Landscape.Of(map).HeightAt(x / 1000f, y / 1000f), y / 1000f);
        int count = IslePlan.Parts.Length;
        var health = new float[count];
        var slots = new int[count];
        for (int n = 0; n < count; n++)
        {
            slots[n] = world.SlotOf(isle.Parts[n]);
            health[n] = slots[n] is >= 0 and var i ? Math.Max(0.001f, world.Health[i] / (world.TypeOf(i).Health * 100f)) : 0;
        }
        bool[] homeless = [.. Enumerable.Repeat(true, isle.Player)];
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] < isle.Player && world.TypeOf(i).KeepsAlive) homeless[world.Player[i]] = false;
        var feet = new (Vector3, Vector3, int)[6];
        for (int n = 0; n < 6; n++) feet[n] = (Under(isle.FootX[n], isle.FootY[n]), Under(isle.FromX[n], isle.FromY[n]), isle.Lifted[n]);
        return new IsleView(isle.Player, world.SideOf(isle.Player), isle.State, isle.Since, isle.Act, isle.Turned, isle.FellAt, new Vector2(isle.X, isle.Y) / 1000f, new Vector2(isle.FaceX, isle.FaceY) / 1000f, health, [.. isle.Lost],
            [.. Enumerable.Range(0, count).Select(n => Under(isle.LostX[n], isle.LostY[n]))], feet, isle.BrokeAt, new Vector2(isle.BrokeX, isle.BrokeY) / 1000f, new Vector2(isle.BrokeFaceX, isle.BrokeFaceY) / 1000f, isle.BrokeLift / 1000f,
            [.. isle.Marks], world.ShieldOfIsle / 1000f, new Vector2(isle.GoalX, isle.GoalY) / 1000f, isle.Ashore, isle.IsDown, slots, isle.WalkedAt, match.IsleNext(), homeless);
    }

    /// <summary>How high it stands, from 0 to 1. It gets up with a heave: slowly out of the mud, and then all at once.</summary>
    public float LiftAt(float tick)
    {
        float part = State switch
        {
            IsleState.Sleeps or IsleState.Sits or IsleState.Shakes => 0,
            IsleState.Rises => Math.Clamp((tick - Since) / IslePlan.RisesFor, 0, 1),
            IsleState.Kneels => 1 - Math.Clamp((tick - Since) / IslePlan.KneelsFor, 0, 1),
            _ => 1,
        };
        if (State == IsleState.Rises) return 0.12f * Mathf.SmoothStep(0.05f, 0.3f, part) + 0.88f * Mathf.SmoothStep(0.36f, 0.98f, part);
        return Mathf.SmoothStep(0, 1, part);
    }

    /// <summary>The ground on which it lies, at the middle of it.</summary>
    public static float FloorAt(Landscape land, float x, float z) => Math.Max(land.HeightAt(x, z), Deepest);

    /// <summary>Whether a place is in its rock or its village, seen from the middle of its belly: to its left side, up and ahead, in m. Below its belly counts too.</summary>
    /// <param name="room">So far around it a camera needs to be free.</param>
    public static bool IsRock(float side, float high, float ahead, float room)
    {
        float Oval(float wide, float deep, float from) => new Vector2(side / (wide + room), (ahead - from) / (deep + room)).Length();
        if (high < IslePlan.Deck / 1000f + 1.5f + room * 0.3f) return Oval(IslePlan.Wide / 1000f, IslePlan.Long / 1000f, 0) < 1;
        return high < 70 && Oval(IslePlan.PeakWide / 1000f, IslePlan.PeakLong / 1000f, IslePlan.PeakAhead / 1000f) < 1 - high / 160;
    }

    /// <summary>The ground of a place on the kneeling island. Its ramps begin on the mud.</summary>
    public static float Raised(Map map, Map.IsleGround isle, int x, int y, int deck) =>
        Math.Max(Landscape.Of(map).HeightAt(x / 1000f, y / 1000f), FloorAt(Landscape.Of(map), isle.X / 1000f, isle.Y / 1000f) + deck / 1000f);
}

public sealed partial class Snapshot
{
    /// <summary>The walking island, or null in every other match.</summary>
    public IsleView? Isle;

    /// <summary>Its parts are as high as it carries them, for everything that aims at them or writes above them.</summary>
    private void ReadIsle(Match match)
    {
        Isle = IsleView.Of(match);
        if (Isle is not { } isle) return;
        float floor = IsleView.FloorAt(Landscape.Of(_map), isle.Place.X, isle.Place.Y) + IslePlan.Stands / 1000f * isle.LiftAt(Tick);
        for (int n = 0; n < isle.Slots.Length; n++)
        {
            if (isle.Slots[n] is not (>= 0 and var i) || !Alive[i]) continue;
            float high = IslePlan.Parts[n].Kind switch
            {
                IslePart.Leg => 0.5f * (floor + 12 + isle.Feet[n - IslePlan.FirstLeg].To.Y) + 8,
                IslePart.Heart => floor + (isle.Act == 3 ? 52 : 31),
                _ => floor + IslePlan.Deck / 1000f + 3,
            };
            Place[i] = Place[i] with { Y = high };
        }
    }
}
