using TidebreakWars.Rules;

namespace TidebreakWars.Film.Music;

/// <summary>What a side knows about its match in one second, as far as the music wants to know it.</summary>
/// <param name="Heat">How hard is being fought: 100 is a real fight.</param>
/// <param name="Lost">What was lost within the last 24 seconds, by everybody, in money.</param>
/// <param name="Coming">What an attack is worth that is on its way and has not begun: of enemies that are seen near the own buildings, or of the own army near theirs.</param>
/// <param name="Met">An enemy is in sight, or the own units are far from home.</param>
/// <param name="Strike">A big weapon is on its way or works.</param>
/// <param name="Giant">A giant wakes, falls, or fights where the side sees it.</param>
/// <param name="Water">0 to 1 while the sea comes, or -1.</param>
/// <param name="AtHome">An own building was hit in the last ten seconds.</param>
/// <param name="Grown">0 to 1: how much of a base there is.</param>
public readonly record struct Reading(int Tick, int Heat, long Lost, long Coming, bool Met, bool Strike, bool Giant, float Water, bool Dark, bool Weak, bool Ahead, bool Last, float Grown, bool AtHome = false);

/// <summary>
/// Watches a match for the music. It only reads, and it asks the view of one side for everything that this side cannot know: the music
/// must never tell of an enemy whom nobody has seen. What everybody is told, such as a big weapon that starts, it knows too.
/// </summary>
/// <param name="side">Whose music it is.</param>
/// <param name="open">Everything may be known: a replay that shows all.</param>
public sealed class Sense(int side, bool open = false)
{
    private const int Second = Tide.TicksPerSecond;
    private const int Window = 24;                      // seconds, as in Story
    private const long Near = 170_000, Far = 210_000;   // mm: an attack that comes, and own units far from home

    private readonly Queue<(int Tick, long Value)> _losses = [];
    private readonly Dictionary<int, long> _distance = [];  // of enemies near home, when they were looked at last
    private readonly List<(long X, long Y)> _home = [], _theirs = [];
    private readonly HashSet<int> _fallen = [];             // players whose main building this side saw fall
    private double _heat;
    private long _lost;
    private int _most, _last = -1, _wave = -1, _giant = int.MinValue / 2, _seen = int.MinValue / 2, _hit = int.MinValue / 2;

    /// <summary>The match has jumped to another moment.</summary>
    private void Forget()
    {
        _losses.Clear();
        _distance.Clear();
        _fallen.Clear();
        (_heat, _lost, _most, _wave, _giant, _seen, _hit) = (0, 0, 0, -1, int.MinValue / 2, int.MinValue / 2, int.MinValue / 2);
    }

    /// <summary>After every tick, before its events are cleared. Gives a reading once in a second of the match.</summary>
    public Reading? Note(Match match)
    {
        World world = match.World;
        int tick = world.Tick;
        if (tick < _last || tick > _last + 5 * Second && _last >= 0) Forget();
        if (tick == _last) return null;
        bool turns = _last < 0 || tick / Second != _last / Second;
        _last = tick;
        TeamView view = world.Views[side];
        foreach (Event happened in world.Events) if (Matters(happened.Kind) && (open || view.Notices(happened))) Note(world, happened);
        return turns ? Read(match, world, view) : null;
    }

    private static bool Matters(EventKind kind) => kind is EventKind.Shot or EventKind.Miss or EventKind.Destroyed or EventKind.WaveCame or EventKind.GiantWakes or EventKind.GiantFalls or EventKind.GiantDown or EventKind.IsleTurns;

    private void Note(World world, in Event happened)
    {
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss when happened.Other >= 0 && world.Team[happened.Unit] != world.Team[happened.Other] && !world.TypeOf(happened.Unit).IsOfPlace && !world.TypeOf(happened.Other).IsOfPlace:
                // Strangers who fight each other are half as important.
                _heat += world.Team[happened.Unit] == side || world.Team[happened.Other] == side ? 4 : 2;
                if (happened.Kind == EventKind.Shot && world.Team[happened.Other] == side && world.Kind[happened.Other] == Mover.Fixed) _hit = world.Tick;
                break;
            case EventKind.Destroyed:
                UnitType type = world.TypeOf(happened.Unit);
                if (type.IsSnare || type.IsOfPlace || world.IsCopy(happened.Unit)) break;
                long value = Math.Max(100, type.Cost);
                _losses.Enqueue((world.Tick, value));
                _lost += value;
                _heat += 10 + value / 60.0;
                if (type.Role == Role.Command && world.Team[happened.Unit] != side) _fallen.Add(world.Player[happened.Unit]);
                break;
            case EventKind.WaveCame: _wave = world.Tick; break;
            case EventKind.IsleTurns when happened.Unit >= 0 && (IsleState)happened.Unit is IsleState.Walks or IsleState.Kneels: break; // it does both every tide
            case EventKind.IsleTurns or EventKind.GiantWakes or EventKind.GiantFalls or EventKind.GiantDown: _giant = world.Tick; break;
        }
    }

    private Reading Read(Match match, World world, TeamView view)
    {
        int tick = world.Tick;
        _heat = Math.Min(600, _heat * 0.88);
        while (_losses.TryPeek(out var old) && old.Tick < tick - Window * Second) _lost -= _losses.Dequeue().Value;

        _home.Clear();
        _theirs.Clear();
        int core = 0;
        bool main = false;
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Kind[i] != Mover.Fixed || world.TypeOf(i) is var type && (type.IsOfPlace || type.IsForNow)) continue;
            if (world.Team[i] == side)
            {
                _home.Add((world.X[i], world.Y[i]));
                if (type.IsCore) core++;
                if (type.Role == Role.Command) main = true;
            }
            else if (open || view.HasMet(i))
            {
                if (type.IsCore) _theirs.Add((world.X[i], world.Y[i]));
                if (type.Role == Role.Command && (open || view.CanSee(i))) _fallen.Remove(world.Player[i]);
            }
        }
        _most = Math.Max(_most, core);
        long coming = 0, going = 0;
        int away = 0;
        bool giant = false;
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Kind[i] == Mover.Fixed || world.TypeOf(i) is var type && type.Guns.Length == 0) continue;
            bool own = world.Team[i] == side;
            if (!own && !open && !view.CanSee(i)) continue;
            long cost = Math.Max(100, type.Cost);
            if (own)
            {
                if (_home.Count > 0 && !IsWithin(_home, world.X[i], world.Y[i], Far)) away++;
                if (IsWithin(_theirs, world.X[i], world.Y[i], Near)) going += cost;
                if (type.IsGiant && world.Aim[i] >= 0) giant = true;
                continue;
            }
            _seen = tick;
            if (type.IsGiant) giant = true;
            // Only who comes nearer: an army that stands at its own border is no attack.
            long x = world.X[i], y = world.Y[i], least = long.MaxValue;
            foreach ((long hx, long hy) in _home) least = Math.Min(least, (hx - x) * (hx - x) + (hy - y) * (hy - y));
            int id = world.IdOf(i);
            if (least < 4 * Near * Near)
            {
                long now = Root(least), before = _distance.GetValueOrDefault(id, now + 1);
                _distance[id] = now;
                if (now < Near && now < before) coming += cost;
            }
            else _distance.Remove(id);
        }
        if (_distance.Count > 4000) _distance.Clear();
        if (_wave >= 0 && tick - _wave < 25 * Second) coming += 3000;

        SeaClock sea = world.Map.Clock;
        bool rises = !sea.Still && sea.Phase(tick) == TidePhase.Rising;
        (bool ahead, bool last, bool weak) = Stands(match, world);
        if (match.HasBases && _most >= 4 && (core * 3 <= _most || !main && core * 2 <= _most)) weak = !match.IsOut(side); // who only watches has nothing to lose
        return new Reading(tick, (int)_heat, _lost, Math.Max(coming, going), away >= 3 || tick - _seen < 20 * Second, match.Strikes.Exists(s => s.Start <= tick && tick < s.Ends),
            giant || tick - _giant < 15 * Second, rises ? sea.Level(tick) / (float)Tide.FloodLevel : -1, world.Day.At(tick) == Daylight.Night, weak, ahead, last, match.HasBases ? Math.Clamp(core / 6f, 0, 1) : 1, tick - _hit < 10 * Second);
    }

    /// <summary>What the score says. It is on the screen, so everybody knows it. Of an enemy's base only what was seen counts.</summary>
    private (bool Ahead, bool Last, bool Weak) Stands(Match match, World world)
    {
        const int minute = 60 * Second;
        if (match.Mission is { Goal: >= 0, Peace: false } mission && match.MissionPlan!.Goals[mission.Goal] is { Seconds: not null } goal && match.TicksOfGoal(goal) is > 0 and < minute) return (false, true, false);
        if (match.Harbour is { } harbour)
        {
            int best = harbour.Leader;
            if (best >= 0 && harbour.Holder == best && !harbour.Contested && Harbour.Goal - harbour.Held[best] < minute) return (best == side, true, best != side);
            if (best >= 0 && harbour.Held[best] > Harbour.Goal * 85L / 100) return (best == side, false, best != side);
        }
        if (world.Isle is { } isle) return (isle.Act == 2, isle.Act == 3, isle.Ashore); // its heart is open: nothing counts any more but that
        if (match.Survival is { } waves) return (waves.Survived >= Survival.Goal - 1 && !waves.Won, false, false);
        if (!match.HasBases)
        {
            int first = 0, goalTicks = match.PointsToWin * Second;
            for (int s = 1; s < match.Points.Length; s++) if (match.Points[s] > match.Points[first]) first = s;
            int held = match.Owner.Count(o => o == first), left = goalTicks - match.Points[first];
            return (first == side && left < goalTicks * 15L / 100, held > 0 && left < held * minute, first != side && left < goalTicks * 15L / 100);
        }
        if (match.Mission != null) return default;
        int enemies = 0, beaten = 0;
        for (int p = 0; p < match.Setup.Players.Length; p++)
        {
            if (match.Setup.Players[p].Side == side || match.IsOut(match.Setup.Players[p].Side)) continue;
            enemies++;
            if (_fallen.Contains(p)) beaten++;
        }
        return (enemies > 0 && beaten == enemies, false, false);
    }

    private static bool IsWithin(List<(long X, long Y)> places, long x, long y, long reach)
    {
        foreach ((long px, long py) in places) if ((px - x) * (px - x) + (py - y) * (py - y) < reach * reach) return true;
        return false;
    }

    private static long Root(long square) => (long)Math.Sqrt(square);
}
