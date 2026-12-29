namespace TidebreakWars.Rules;

// The parts of the walking island are units like others: one can click on them, they shoot by themselves, and whoever is near aims at them. Only they do not
// walk: the island carries them. What it does is in Match.Isle.cs.
public sealed partial class World
{
    private const int IsleShows = 240_000;          // mm: from so far one sees what its parts do, over every hill
    private const int MostOfPart = 35;              // percent of a part that one blow of a big weapon takes at most

    /// <summary>The walking island, or null in every other match.</summary>
    public Isle? Isle { get; internal set; }

    public bool OfIsle(int i) => Isle != null && TypeOf(i).IsOfIsle;

    /// <summary>The number of a part of the island in IslePlan.Parts, or -1.</summary>
    public int PartOf(int i) => OfIsle(i) ? Array.IndexOf(Isle!.Parts, IdOf(i)) : -1;

    /// <summary>Nobody can see or hit it: the island sleeps, or it is the heart behind its rock.</summary>
    public bool IsShut(int i) => Isle is { } isle && TypeOf(i).IsOfIsle && (isle.State == IsleState.Sleeps || !isle.IsOpen && isle.Parts[IslePlan.Heart] == IdOf(i));

    /// <summary>What is left of a hit on a part.</summary>
    private int OnIsle(int i, long harm)
    {
        if (IsShut(i)) return 0;
        // Two defenders are more than twice as strong as one, so the island takes more too.
        long tough = Isle!.Level.Tough * (long)(100 + 125 * (Isle.Defenders - 1)) / 100;
        return (int)Math.Min(int.MaxValue / 2, harm * 100 / Math.Max(1, tough));
    }

    /// <summary>Whether somebody sees what a part of the island does.</summary>
    internal bool ShowsPart(int i, List<int> eyes)
    {
        if (IsShut(i)) return false;
        foreach (int eye in eyes) if (DistanceBetween(i, eye) < (long)IsleShows * IsleShows) return true;
        return false;
    }

    /// <summary>Puts a part where the island carries it.</summary>
    internal void Carry(int i, int x, int y, int faceX, int faceY)
    {
        (x, y) = (InMap(x, Map.Wide), InMap(y, Map.High));
        (_wayX[i], _wayY[i]) = (x - X[i], y - Y[i]);
        (X[i], Y[i], FaceX[i], FaceY[i]) = (x, y, faceX, faceY);
        (_checkX[i], _checkY[i], _moved[i]) = (x, y, false);
    }

    /// <summary>The shield lives from the sea: while the island kneels there is none.</summary>
    internal void Drain(int i) => (_store[i], _empty[i]) = (0, true);
    /// <summary>How full the shield is, from 0 to 1000, or -1 while it is down.</summary>
    public int ShieldOfIsle => Isle is { } isle && SlotOf(isle.Parts[7]) is >= 0 and var i ? _empty[i] ? -1 : (int)(_store[i] * 1000L / (TypeOf(i).Store * 100L)) : -1;

    /// <summary>A shell or the burning line of the island hits a place.</summary>
    internal void Pound(int x, int y, int reach, long harm, int walls, byte player)
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Team[i] == SideOf(player) || IsUp(i) || TypeOf(i).IsOfPlace || FarFrom(i, x, y, reach) is var far && far >= reach) continue;
            long blow = harm * (1000 - 600L * far / reach) / 1000;
            if (Kind[i] == Mover.Fixed) blow = blow * walls / 100;
            Harm(i, Taken(i, (int)blow), player);
        }
        HurtWalls(x, y, reach, _ => harm);
        HurtHouses(x, y, away => away < reach ? 900 : 0, 60, player);
    }

    /// <summary>Everything of the others that touches a place on the ground or in the water.</summary>
    internal List<int> Below(byte side, Func<int, int, bool> under)
    {
        var list = new List<int>();
        for (int i = 0; i < Count; i++) if (Alive[i] && Team[i] != side && Kind[i] != Mover.Air && !TypeOf(i).IsOfPlace && !IsAboard(i) && under(X[i], Y[i])) list.Add(i);
        return list;
    }

    private void AddIsle(ref Hash hash)
    {
        if (Isle is not { } isle) return;
        hash.Add((long)isle.X << 32 | (uint)isle.Y); hash.Add((long)isle.FaceX << 32 | (uint)isle.FaceY);
        hash.Add((long)isle.Since << 32 | (uint)((int)isle.State << 8 | isle.Act)); hash.Add((long)isle.Turned << 32 | (uint)isle.FellAt);
        foreach (int part in isle.Parts) hash.Add(part);
        foreach (int lost in isle.Lost) hash.Add(lost);
        hash.Add((long)isle.BrokeAt << 32 | (uint)isle.BrokeX); hash.Add((long)isle.BrokeY << 32 | (uint)isle.BrokeLift);
        for (int n = 0; n < 6; n++) { hash.Add((long)isle.FootX[n] << 32 | (uint)isle.FootY[n]); hash.Add((long)isle.FromX[n] << 32 | (uint)isle.FromY[n]); hash.Add(isle.Lifted[n]); }
        hash.Add((long)isle.Turn << 32 | (uint)isle.NextStep); hash.Add((long)isle.GoalX << 32 | (uint)isle.GoalY); hash.Add((long)isle.EyesAt << 32 | (uint)isle.StompAt);
        foreach (int loaded in isle.Loaded) hash.Add(loaded);
        foreach (IsleMark mark in isle.Marks) { hash.Add((long)mark.X << 32 | (uint)mark.Y); hash.Add((long)mark.ToX << 32 | (uint)mark.ToY); hash.Add((long)mark.At << 32 | (uint)mark.Part); }
        hash.Add((isle.Ashore ? 2 : 0) | (isle.Walled ? 1 : 0));
    }
}
