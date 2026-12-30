using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>What turned a match, in the order of how much it matters when two are at the same moment.</summary>
public enum TurnKind : byte { FirstFight, Battle, Strike, GiantFalls, MainLost, Out, End, Vent }

/// <summary>A turning point.</summary>
/// <param name="Side">Who gained by it, or -1.</param>
/// <param name="X">The place, in mm.</param>
public readonly record struct Turn(int Tick, TurnKind Kind, int Side, int X, int Y, long Worth);

/// <summary>What one unit did.</summary>
/// <param name="Type">Its number in the catalogue.</param>
/// <param name="Beaten">How many it destroyed, and what they were worth together.</param>
/// <param name="Began">When it destroyed something for the first time.</param>
/// <param name="FellAt">The tick in which it was lost, or -1.</param>
public readonly record struct Hero(int Id, int Type, int Player, int Side, int Beaten, long Worth, int FellAt, int Rank, int Began);

/// <summary>
/// The story of a match for the table at its end: how strong each side was from second to second, the few moments that turned it, and the
/// unit that did most. It watches the tape together with the scout of the film and only reads. Whole numbers and no chance: the same match
/// always has the same story.
/// </summary>
public sealed class Story
{
    private const int Second = Tide.TicksPerSecond;
    /// <summary>A battle is what is lost within so many seconds.</summary>
    private const int Window = 24;
    /// <summary>How many moments are shown at most, without the end.</summary>
    public const int Most = 5;

    private readonly record struct Loss(int Tick, int X, int Y, long Value, int Side);
    private readonly List<long[]> _strength = [];
    private readonly List<Loss> _losses = [];
    private readonly List<Turn> _found = [];
    private readonly Dictionary<int, (int Killer, int Type, int Tick)> _hit = [];
    private readonly List<(int Player, int By, long Worth)> _fallen = [];  // of the armies, for what destroyed most of one
    private readonly Dictionary<int, Hero> _heroes = [];
    private readonly Dictionary<int, Loss> _mains = [];                  // the last main building that a player lost
    private readonly List<(int Player, int Weapon, Turn Turn)> _strikes = [];
    private int _sides, _ticks;
    private bool _fought;
    private readonly Lock _lock = new();

    /// <summary>So far, in ticks.</summary>
    public int Ticks => _ticks;

    /// <summary>What each side has in the field and at home, for each second so far.</summary>
    public long[][] Strength { get { lock (_lock) return [.. _strength]; } }

    /// <summary>After every tick, before its events are cleared.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        (_sides, _ticks) = (world.Sides, world.Tick);
        foreach (Event happened in world.Events) Note(match, happened);
        if (match.Winner >= 0) lock (_lock) _found.Add(End(match));
        if (world.Tick % Second != 0 && match.Winner < 0) return;
        var all = new long[world.Sides];
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && !world.TypeOf(i).IsOfPlace && !world.IsCopy(i)) all[world.Team[i]] += Math.Max(100, world.TypeOf(i).Cost);
        lock (_lock) _strength.Add(all);
    }

    /// <summary>The side that is out in this tick while others go on, or -1. What it still had vanishes with it.</summary>
    internal static int SideThatLeaves(Match match)
    {
        foreach (Event happened in match.World.Events) if (happened.Kind == EventKind.SideOut) return happened.Unit;
        return -1;
    }

    private void Note(Match match, in Event happened)
    {
        World world = match.World;
        int unit = happened.Unit;
        if (happened.Kind == EventKind.Destroyed && happened.Other < 0 && SideThatLeaves(match) is >= 0 and var leaves && world.Team[unit] == leaves) return; // it did not fall in battle
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss when happened.Other >= 0 && world.Team[unit] != world.Team[happened.Other]:
                _hit[happened.Other] = (world.IdOf(unit), world.Type[unit], world.Tick);
                if (_fought || world.TypeOf(unit).IsOfPlace || world.TypeOf(happened.Other).IsOfPlace) break;
                _fought = true;
                Find(new Turn(world.Tick, TurnKind.FirstFight, -1, world.X[happened.Other], world.Y[happened.Other], 1));
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                UnitType type = world.TypeOf(unit);
                if (type.IsSnare || world.IsCopy(unit) || type.IsOfPlace) break;
                long value = Math.Max(100, type.Cost);
                var lost = new Loss(world.Tick, world.X[unit], world.Y[unit], value, world.Team[unit]);
                lock (_lock) _losses.Add(lost);
                if (type.Role == Role.Command) _mains[world.Player[unit]] = lost;
                if (_heroes.TryGetValue(world.IdOf(unit), out Hero gone)) _heroes[gone.Id] = gone with { FellAt = world.Tick };
                bool known = _hit.Remove(unit, out var hit);
                if (!type.IsBuilding && !type.IsFree) lock (_lock) _fallen.Add((world.Player[unit], known && happened.Kind == EventKind.Destroyed && world.Tick - hit.Tick <= 6 * Second ? Maker(world.Types, hit.Type) : -1, value));
                if (!known || world.Tick - hit.Tick > 6 * Second || happened.Kind == EventKind.Drowned || world.SlotOf(hit.Killer) is not (>= 0 and var by) || world.TypeOf(by).IsBuilding || world.Team[by] == world.Team[unit]) break;
                Hero so = _heroes.GetValueOrDefault(hit.Killer, new Hero(hit.Killer, world.Type[by], world.Player[by], world.Team[by], 0, 0, -1, 0, world.Tick));
                _heroes[hit.Killer] = so with { Beaten = so.Beaten + 1, Worth = so.Worth + value, Rank = world.Rank[by] };
                break;
            case EventKind.CommandLost:
                // The rules tell it at the beginning of the tick after the blow.
                if (_mains.Remove(unit, out Loss at) && world.Tick - at.Tick < Second) Find(new Turn(world.Tick, TurnKind.MainLost, Other(match, at.Side), at.X, at.Y, 9000));
                break;
            case EventKind.Launched when match.Strikes.LastOrDefault(s => s.Player == unit && s.Start >= world.Tick - 1) is { } strike:
                var blow = new Turn(strike.Hits, TurnKind.Strike, world.SideOf(unit), happened.X, happened.Y, 8000);
                _strikes.Add((unit, happened.Other, blow));
                Find(blow);
                break;
            case EventKind.CalledOff:
                // Shot down, or its silo is gone: it turned nothing.
                foreach ((int player, int weapon, Turn none) in _strikes) if (player == unit && weapon == happened.Other && none.Tick > world.Tick) lock (_lock) _found.Remove(none);
                break;
            case EventKind.GiantDown: Find(new Turn(world.Tick, TurnKind.GiantFalls, Other(match, world.Team[unit]), happened.X, happened.Y, 12_000)); break;
            case EventKind.SideOut when match.Winner < 0:
                int home = world.Map.Home(world.StartOf(Array.FindIndex(match.Setup.Players, p => p.Side == unit)), Mover.Land);
                var over = new Turn(world.Tick, TurnKind.Out, -1, world.Map.CentreX(home), world.Map.CentreY(home), 10_000);
                Find(over);
                lock (_lock) _outs.Add(over with { Side = unit });
                break;
        }
    }

    private void Find(Turn turn) { lock (_lock) _found.Add(turn); }
    private static int Other(Match match, int side) => match.World.Sides == 2 ? 1 - side : -1;

    private Turn End(Match match)
    {
        World world = match.World;
        Loss? last = _losses.Count > 0 && _losses[^1].Tick >= world.Tick - 1 ? _losses[^1] : null;
        int home = world.Map.Home(world.StartOf(Array.FindIndex(match.Setup.Players, p => p.Side == match.Winner)), Mover.Land);
        return new Turn(world.Tick, TurnKind.End, match.Winner, last?.X ?? world.Map.CentreX(home), last?.Y ?? world.Map.CentreY(home), long.MaxValue);
    }

    /// <summary>The unit of the match: the one of a side that destroyed the most by its worth.</summary>
    /// <param name="side">Whose, or -1 for anybody's.</param>
    public Hero? Best(int side) => _heroes.Values.Where(h => side < 0 || h.Side == side).OrderByDescending(h => h.Worth).ThenByDescending(h => h.Beaten).ThenBy(h => h.Id).Select(h => (Hero?)h).FirstOrDefault();

    /// <summary>What destroyed the most of a player's army, or null when it was no one thing.</summary>
    public Bane? BaneOf(int player) { lock (_lock) return Bane.Of([.. _fallen.Where(f => f.Player == player).Select(f => (f.By, f.Worth))]); }

    /// <summary>A drone that flies out of a ship or a truck is a weapon of that one.</summary>
    private static int Maker(Catalogue types, int type)
    {
        foreach (UnitType other in types.All) if (other.Brood == type) return other.Index;
        return type;
    }

    /// <summary>Where and when a side was out while others went on. Here <see cref="Turn.Side"/> is that side.</summary>
    public Turn[] Outs { get { lock (_lock) return [.. _outs]; } }
    private readonly List<Turn> _outs = [];

    /// <summary>Everybody who destroyed something.</summary>
    public Hero[] Heroes => [.. _heroes.Values];

    /// <summary>The moments that turned the match, in their order. Two are never nearer to each other than a twelfth of the match.</summary>
    public Turn[] Turns()
    {
        lock (_lock)
        {
            var all = new List<Turn>(_found.Where(t => t.Tick <= _ticks));
            all.AddRange(Battles());
            var chosen = new List<Turn>();
            int apart = Math.Max(10 * Second, _ticks / 12);
            foreach (Turn turn in all.Where(t => t.Kind == TurnKind.End).Concat(all.Where(t => t.Kind != TurnKind.End && t.Kind != TurnKind.FirstFight).OrderByDescending(t => t.Worth).ThenBy(t => t.Tick)).Concat(all.Where(t => t.Kind == TurnKind.FirstFight)))
            {
                if (chosen.Count > Most) break;
                if (chosen.All(c => Math.Abs(c.Tick - turn.Tick) >= apart)) chosen.Add(turn);
            }
            return [.. chosen.OrderBy(t => t.Tick)];
        }
    }

    // A battle counts by what one side lost more than the other, and a little by its size.
    private IEnumerable<Turn> Battles()
    {
        for (int first = 0, last = 0; first < _losses.Count; first++)
        {
            while (last < _losses.Count && _losses[last].Tick < _losses[first].Tick + Window * Second) last++;
            if (last - first < 3) continue;
            var lost = new long[Math.Max(2, _sides)];
            Loss worst = _losses[first];
            for (int n = first; n < last; n++) { lost[_losses[n].Side] += _losses[n].Value; if (_losses[n].Value > worst.Value) worst = _losses[n]; }
            int most = Array.IndexOf(lost, lost.Max());
            long all = lost.Sum(), rest = all - lost[most], worth = lost[most] - rest + all / 4;
            if (all < 2000) continue;
            yield return new Turn((_losses[first].Tick + worst.Tick) / 2, TurnKind.Battle, _sides == 2 ? 1 - most : -1, worst.X, worst.Y, Math.Min(worth, 11_000));
        }
    }
}
