using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>
/// Watches a whole match, tick by tick, and writes down what a film could be about. It only reads. It runs beside the drawing on the
/// tape of a match: see Timeline. What it has seen becomes a film in <see cref="Editor"/>.
/// </summary>
/// <param name="eyes">Only what this side saw, or -1 for everything.</param>
public sealed class Scout(int eyes = -1)
{
    private const int Second = Tide.TicksPerSecond;

    /// <summary>Something that is gone. Value: what it cost. Side: who has lost it. By: the side that did it, or -1.</summary>
    public readonly record struct Loss(int Tick, int X, int Y, int Value, int Side, int By, int Id, bool Building, bool Sea, bool Ship);
    /// <summary>A victory of one unit over another.</summary>
    public readonly record struct Kill(int Tick, int Killer, int X, int Y, int Value, int Side);

    internal readonly List<Loss> Losses = [];
    internal readonly List<Kill> Kills = [];
    /// <summary>Scenes that are found while the match runs.</summary>
    internal readonly List<Scene> Found = [];
    /// <summary>What each side has in the field and at home, for each second.</summary>
    internal readonly List<long[]> Strength = [];
    internal int Ticks, Winner = -1, Sides, Ships, Units;
    internal MatchSetup? Setup;
    internal readonly List<(int Tick, int X, int Y)> Homes = [];

    private readonly Dictionary<int, (int Killer, int Tick)> _hit = [];   // who hit a slot last, as an id
    private readonly List<(int Id, int Tick, int X, int Y)> _wet = [];    // who stood at the edge of the sea while it rose
    private readonly HashSet<int> _atDoor = [];                           // sides that have been before an enemy's base
    private bool _fought;

    /// <summary>To be called after every tick, before the events are cleared.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        (Setup, Sides, Ticks, Winner) = (match.Setup, world.Sides, world.Tick, match.Winner);
        TeamView? view = eyes < 0 ? null : world.Views[eyes];
        foreach (Event happened in world.Events)
            if (view == null || view.Notices(happened)) Note(match, happened);
        if (world.Tick % Second != 0) return;
        Weigh(world);
        if (world.Tick % (2 * Second) == 0) WatchDoors(world, view);
        WatchShore(world, view);
    }

    private void Note(Match match, in Event happened)
    {
        World world = match.World;
        int unit = happened.Unit;
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss when happened.Other >= 0 && world.Team[unit] != world.Team[happened.Other]:
                _hit[happened.Other] = (world.IdOf(unit), world.Tick);
                if (_fought || world.TypeOf(unit).IsOfPlace || world.TypeOf(happened.Other).IsOfPlace) break;
                _fought = true;
                Found.Add(new Scene(SceneKind.FirstFight, world.Tick, world.X[happened.Other], world.Y[happened.Other], 1500) { Side = world.Team[unit] });
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                UnitType type = world.TypeOf(unit);
                if (type.IsSnare || world.IsCopy(unit)) break;
                int value = Math.Max(100, type.Cost), by = happened.Kind == EventKind.Drowned || happened.Other < 0 ? -1 : world.SideOf(happened.Other);
                Losses.Add(new Loss(world.Tick, world.X[unit], world.Y[unit], value, world.Team[unit], by, world.IdOf(unit), type.IsBuilding, happened.Kind == EventKind.Drowned, type.Mover == Mover.Ship));
                if (_hit.Remove(unit, out var hit) && world.Tick - hit.Tick < 6 * Second && by >= 0 && world.SlotOf(hit.Killer) is >= 0 and var killer && !world.TypeOf(killer).IsBuilding)
                    Kills.Add(new Kill(world.Tick, hit.Killer, world.X[killer], world.Y[killer], value, world.Team[killer]));
                break;
            case EventKind.CommandLost:
                // The rules tell it at the beginning of the tick after the blow. The slot of what is lost is not used again for ten seconds.
                if (Losses.FindLastIndex(l => l.Tick >= world.Tick - 1 && l.Building && world.Player[l.Id & 0xffff] == unit && world.TypeOf(l.Id & 0xffff).Role == Role.Command) is >= 0 and var main)
                    Losses[main] = Losses[main] with { Value = Losses[main].Value + 4000 };
                break;
            case EventKind.Launched when Power.Of(world.Types[happened.Other]) is { } power && match.Strikes.LastOrDefault(s => s.Player == unit && s.Start >= world.Tick - 1) is { } strike:
                Found.Add(new Scene(SceneKind.Strike, strike.Hits, happened.X, happened.Y, 5000) { Side = world.SideOf(unit), Weapon = happened.Other, From = (strike.From.X, strike.From.Y, strike.Start) });
                break;
            case EventKind.CalledOff:
                int weapon = happened.Other;
                Found.RemoveAll(s => s.Kind == SceneKind.Strike && s.Weapon == weapon && s.Side == world.SideOf(unit) && s.Tick > world.Tick);
                break;
            case EventKind.GiantWakes:
                // It stands up in the middle of its nine seconds.
                Found.Add(new Scene(SceneKind.GiantWakes, world.Tick + 6 * Second, happened.X, happened.Y, 9000) { Unit = world.IdOf(unit), Side = world.Team[unit] });
                break;
            case EventKind.GiantDown when world.Giants.Find(g => g.Unit == world.IdOf(unit)) is { } giant:
                // Nothing in this game is larger. The place is the middle of where it lies.
                int half = GiantPlan.Of(world.TypeOf(unit)).Long / 2;
                Found.Add(new Scene(SceneKind.GiantFalls, world.Tick, happened.X + (int)((long)giant.FallX * half / 1000), happened.Y + (int)((long)giant.FallY * half / 1000), 40_000) { Unit = giant.Unit, Side = giant.FelledBy < 0 ? -1 : world.SideOf(giant.FelledBy) });
                break;
            case EventKind.IsleTurns when unit == (int)IsleState.Rises && !Found.Exists(s => s.Kind == SceneKind.IsleRises): // the first time; later it does so with every tide
                Found.Add(new Scene(SceneKind.IsleRises, world.Tick + IslePlan.RisesFor * 2 / 3, happened.X, happened.Y, 30_000) { Isle = true });
                break;
            case EventKind.IsleTurns when unit < 0:
                Found.Add(new Scene(SceneKind.IsleBreaks, world.Tick + Second, happened.X, happened.Y, 14_000 + 4000 * happened.Other) { Isle = true });
                break;
            case EventKind.IsleFalls: IsleFell = new Scene(SceneKind.End, world.Tick + IslePlan.DropsAfter, world.Isle!.X, world.Isle.Y, 60_000) { Isle = true }; break;
            case EventKind.BridgeDown: Found.Add(new Scene(SceneKind.Bridge, world.Tick, happened.X, happened.Y, 2500)); break;
            case EventKind.WaveCame when Match.IsGreat(unit) && match.Survival is { Groups.Count: > 0 } waves:
                int from = waves.Groups[0].From;
                Found.Add(new Scene(SceneKind.Wave, world.Tick + 5 * Second, world.Map.CentreX(from), world.Map.CentreY(from), 1200 + unit * 100) { Side = world.Sides - 1 });
                break;
        }
    }

    /// <summary>The walking island comes down into the sea, or null.</summary>
    public Scene? IsleFell { get; private set; }

    private void Weigh(World world)
    {
        var all = new long[world.Sides];
        int ships = 0, units = 0;
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.TypeOf(i).IsOfPlace) continue;
            all[world.Team[i]] += Math.Max(100, world.TypeOf(i).Cost);
            if (world.Kind[i] == Mover.Fixed) continue;
            units++;
            if (world.Kind[i] == Mover.Ship) ships++;
        }
        (Ships, Units) = (Ships + ships, Units + units);
        Strength.Add(all);
    }

    /// <summary>The first time that at least four of a side stand before a building of an enemy.</summary>
    private void WatchDoors(World world, TeamView? view)
    {
        if (_atDoor.Count == world.Sides || world.Map.Width <= 0) return;
        const int size = 64_000; // mm
        int wide = world.Map.Width * 2000 / size + 1;
        var built = new Dictionary<int, int>(); // which sides have a building in a square, one bit each
        for (int i = 0; i < world.Count; i++)
            if (world.Alive[i] && world.Kind[i] == Mover.Fixed && !world.TypeOf(i).IsOfPlace && !world.TypeOf(i).IsForNow && world.TypeOf(i).IsCore)
            {
                int at = world.Y[i] / size * wide + world.X[i] / size;
                built[at] = built.GetValueOrDefault(at) | 1 << world.Team[i];
            }
        if (built.Count == 0) return;
        for (int side = 0; side < world.Sides; side++)
        {
            if (_atDoor.Contains(side)) continue;
            int count = 0, wet = 0;
            long x = 0, y = 0, worth = 0;
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.Team[i] != side || world.Kind[i] is Mover.Fixed or Mover.Air || world.TypeOf(i).Guns.Length == 0 || view != null && !view.CanSee(i)) continue;
                int square = world.Y[i] / size * wide + world.X[i] / size;
                if ((built.GetValueOrDefault(square) & ~(1 << side)) == 0) continue;
                count++;
                if (world.Kind[i] is Mover.Hover or Mover.Ship) wet++;
                (x, y, worth) = (x + world.X[i], y + world.Y[i], worth + Math.Max(100, world.TypeOf(i).Cost));
            }
            if (count < 4) continue;
            _atDoor.Add(side);
            Found.Add(new Scene(SceneKind.Landing, world.Tick, (int)(x / count), (int)(y / count), 1800 + worth / 3 + (wet * 2 > count ? 1200 : 0)) { Side = side });
        }
    }

    /// <summary>Many who stood at the edge of the rising sea and are on dry ground twelve seconds later.</summary>
    private void WatchShore(World world, TeamView? view)
    {
        const int wait = 12 * Second;
        if (world.Map.Clock.Still) return;
        int level = world.Map.Clock.Level(world.Tick);
        if (world.Map.Clock.Phase(world.Tick) == TidePhase.Rising)
            for (int i = 0; i < world.Count; i++)
                if (world.Alive[i] && world.Kind[i] == Mover.Land && world.TypeOf(i).Swims == 0 && !world.IsAboard(i) && (view == null || view.CanSee(i)) && level - world.Map.Ground[world.CellOf(i)] is > 200 and < Map.WadeDepth + 200 && world.IsMoving(i))
                    if (!_wet.Exists(w => w.Id == world.IdOf(i))) _wet.Add((world.IdOf(i), world.Tick, world.X[i], world.Y[i]));
        int saved = 0, drowned = 0;
        long x = 0, y = 0, worth = 0;
        foreach ((int id, int tick, int fromX, int fromY) in _wet)
        {
            if (world.Tick - tick < wait) continue;
            if (world.SlotOf(id) is not (>= 0 and var slot) || !world.Alive[slot]) { drowned++; continue; }
            if (level - world.Map.Ground[world.CellOf(slot)] > 0) continue;
            (saved, x, y, worth) = (saved + 1, x + fromX, y + fromY, worth + world.TypeOf(slot).Cost);
        }
        // They leave the water one after the other, so those of some seconds are one escape.
        if (saved < 3 || saved < 3 * drowned) { _wet.RemoveAll(w => world.Tick - w.Tick >= wait + 4 * Second); return; }
        _wet.RemoveAll(w => world.Tick - w.Tick >= wait);
        if (saved >= 3) Found.Add(new Scene(SceneKind.Escape, world.Tick - wait / 2, (int)(x / saved), (int)(y / saved), 800 + worth));
    }

    /// <summary>Whose eyes it sees with, or -1.</summary>
    public int Eyes => eyes;
}
