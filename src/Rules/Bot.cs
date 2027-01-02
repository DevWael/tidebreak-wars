using System.Runtime.InteropServices;

namespace TidebreakWars.Rules;

public enum BotLevel { Easy, Medium, Hard, Admiral }

/// <summary>What a commander cares about most. It starts with one of these and changes when it does not work.</summary>
public enum Temper { Turtle, Rusher, TideTimer }

/// <summary>How well a level plays. The units themselves are equally clever at every level, and as clever as the player's.</summary>
/// <param name="OrdersPerMinute">A person has only two hands, and so has the computer.</param>
/// <param name="Reaction">Ticks between looks at the battlefield.</param>
/// <param name="Futures">How many plans it plays forward in its head each time it looks.</param>
/// <param name="Horizon">How far ahead it looks, in ticks.</param>
/// <param name="HurtBelow">Units below this share of their health are led separately, so they can go home. 0: never.</param>
/// <param name="Tide">Whether it remembers that the sea moves.</param>
/// <param name="Replies">Whether it thinks of the enemy's best answer, and learns the enemy's habits.</param>
/// <param name="Blunder">How far it can misjudge a plan, in points.</param>
/// <param name="Away">How many units it dares to have away from home at once.</param>
/// <param name="Extra">Units more, or fewer, in each wave.</param>
/// <param name="Scouts">How many units look around the map for it.</param>
/// <param name="ScoutRest">Ticks between the trips of a scout, once all vents are found.</param>
public sealed record Skill(int OrdersPerMinute, int Reaction, int Futures, int Horizon, int HurtBelow, bool Tide, bool Replies, int Blunder, int Away, int Extra, int Scouts, int ScoutRest)
{
    private const int Second = Rules.Tide.TicksPerSecond;
    public static Skill Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(30, 6 * Second, 10, 40 * Second, 0, false, false, 30, 10, -1, 1, 90 * Second),
        BotLevel.Medium => new(70, 2 * Second, 40, 60 * Second, 35, true, false, 5, 100, 0, 1, 40 * Second),
        BotLevel.Hard => new(140, 1 * Second, 60, 90 * Second, 40, true, true, 0, 100, 0, 2, 20 * Second),
        _ => new(200, 1 * Second, 80, 100 * Second, 40, true, true, 0, 100, 1, 2, 15 * Second),
    };
}

/// <summary>
/// The computer player. It gives the same orders a player can give and sees nothing extra: of the enemy and the map
/// it only knows what its <see cref="TeamView"/> says, and it sends out scouts to learn more. It has no script: each
/// time it looks, it sorts the units into groups, tries many plans in a <see cref="Forecast"/>, and orders the best.
/// It also learns during the match: how hard the enemy hits, and where the enemy likes to be at each stage of the tide.
/// </summary>
public sealed partial class Bot
{
    private Map Map => _world.Map;
    private const int Slices = 10;              // parts of the tide cycle for the habits
    private const int Commitment = 60;         // points a new plan must win to call back a group that has just set off
    private const int ChangeCost = 4;           // and to call back any other
    private const int CheckAfter = 10 * Tide.TicksPerSecond;

    public readonly BotLevel Level;
    public Temper Temper { get; private set; }
    /// <summary>How hard the enemy hits compared with what the commander expected, in percent.</summary>
    public int Respect => _forecast.Punch[Other];
    /// <summary>How many fights that opinion comes from.</summary>
    public int Lessons { get; private set; }
    private int _lostInFights, _fearedInFights;
    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _team;       // who it is, and its side
    private readonly int _start;                // where it starts
    private readonly bool _turned;              // and whether that is turned half around
    private int Other => _team == 0 ? 1 : 0;    // stands for all enemies together where there is one number for them
    private readonly Vent[] _vents;
    private readonly Skill _skill;
    private readonly Forecast _forecast;
    private readonly Roads _roads;
    private Random64 _dice;                     // its own, so that a replay without bots stays the same
    private int _next, _credit, _moodSince, _moodLead;

    private readonly List<Group> _groups = [];
    private readonly List<List<int>> _members = [];
    private readonly List<Duty> _plan = [], _try = [], _enemyHabit = [], _reply = [], _underWay = [];
    private int _mine;                          // the first groups are its own, the rest are the enemy's
    private int _known;                         // up to here it saw the groups; those after it are a guess
    private readonly Duty[] _duty;              // the duty each unit was last given
    private readonly int[] _oldX, _oldY, _oldTick, _orderedAt, _doubted, _generation, _changeCost = new int[Forecast.Most];
    private readonly int[,] _habit;             // for each part of the tide: the enemy's strength at each vent, and elsewhere
    private (int Tick, int Before, int After) _expected = (-1, 0, 0); // what its army should be worth after the fight it is in

    internal byte Who => _player;
    public Bot(Match match, byte player, BotLevel level, ulong seed)
    {
        _match = match;
        _world = match.World;
        _player = player;
        _team = match.Setup.Players[player].Side;
        _start = _world.StartOf(player);
        _turned = _world.Map.IsTurned(_start);
        _vents = _world.Map.Vents;
        _habit = new int[Slices, _vents.Length + 1];
        Level = level;
        _skill = Skill.Of(level);
        _roads = match.Roads;
        _forecast = new Forecast(match, _roads);
        _dice = new Random64(seed * 31 + (ulong)match.TurnOf(player) + 1);
        for (int n = 0; n < 8; n++) _dice.Next(2);
        Temper = (Temper)_dice.Next(3);
        _next = 20;
        _duty = new Duty[_world.X.Length];
        _oldX = new int[_duty.Length]; _oldY = new int[_duty.Length]; _oldTick = new int[_duty.Length];
        _orderedAt = new int[_duty.Length]; _doubted = new int[_duty.Length]; _generation = new int[_duty.Length];
        _view = _world.Views[_team];
        (_x, _y, _health) = (new int[_duty.Length], new int[_duty.Length], new int[_duty.Length]);
        (_knows, _sees, _scouts, _wayOf, _sentAt) = (new bool[_duty.Length], new bool[_duty.Length], new bool[_duty.Length], new int[_duty.Length], new int[_duty.Length]);
        Array.Fill(_oldTick, -1);
        Array.Fill(_orderedAt, -1000);
    }

    public void Think()
    {
        if (_world.Tick < _next) return;
        _next = _world.Tick + _skill.Reaction;
        _credit = Math.Min(_credit + _skill.OrdersPerMinute * _skill.Reaction, 12 * 60 * Tide.TicksPerSecond);
        Look();
        if (_mine == 0) return;
        Learn();
        Plan();
        if (_skill.Tide) LeaveTheFlats();
        Act();
    }

    // ---- What it sees ----

    /// <summary>Sorts all units it knows of into groups. This is the only place where it looks at the enemy.</summary>
    private void Look()
    {
        for (int i = 0; i < _world.Count; i++)
        {
            if (_generation[i] == _world.Generation[i]) continue;
            // Another unit has this slot now.
            _generation[i] = _world.Generation[i];
            _scouts[i] = false;
            (_duty[i], _oldTick[i], _orderedAt[i], _doubted[i]) = (default, -1, -1000, 0);
        }
        Remember();
        Explore(); // before the others are sorted into groups
        _groups.Clear();
        _members.Clear();
        _plan.Clear();
        Gather(own: true);
        _mine = _groups.Count;
        for (int g = 0; g < _mine; g++) _plan.Add(OldDuty(_members[g]));
        int tanks = 0;
        for (int g = 0; g < _mine; g++) if (_groups[g].Kind == Mover.Land && !_world.Map.InBase(_team, CellOf(g))) tanks += _groups[g].Count;
        _forecast.InHand[_team] = tanks * 15;
        Gather(own: false);
        _known = _groups.Count;
        GuessTheRest();
        _enemyHabit.Clear();
        for (int g = _mine; g < _groups.Count; g++) _enemyHabit.Add(Foresee(g));
        for (int g = 0; g < _mine; g++)
        {
            // A hunt goes on after the same prey, wherever its group is now.
            if (_plan[g].Goal != Goal.Hunt) continue;
            int prey = KnownSlot(_plan[g].Index), at = _members.FindIndex(_mine, m => m.Contains(prey));
            _plan[g] = at < 0 ? default : new Duty(Goal.Hunt, at);
        }
        for (int i = 0; i < _world.Count; i++) { _oldX[i] = _x[i]; _oldY[i] = _y[i]; _oldTick[i] = _sees[i] ? _world.Tick : -1; }
    }

    /// <param name="own">Its own units, or those of all enemies.</param>
    private void Gather(bool own)
    {
        int first = _groups.Count;
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_knows[i] || _world.Team[i] == _team != own || _scouts[i] || own && _world.Player[i] != _player) continue;
            if (_world.Kind[i] == Mover.Fixed && (own || _world.TypeOf(i).Damage == 0)) continue; // it does not lead buildings, and only counts the enemy's that shoot
            int home = -1;
            long nearest = 28_000L * 28_000;
            bool full = _groups.Count - first == Forecast.Most;
            for (int g = first; g < _groups.Count; g++)
            {
                int leader = _members[g][0];
                if (_world.Type[leader] != _world.Type[i] || _world.Team[leader] != _world.Team[i] || own && IsHurt(leader) != IsHurt(i) || !full && (_members[g].Count >= 6 || own && _duty[leader] != _duty[i])) continue; // units with different orders stay apart
                long dx = _x[i] - _x[leader], dy = _y[i] - _y[leader], far = dx * dx + dy * dy;
                if (full ? home >= 0 && far >= nearest : far >= nearest) continue;
                nearest = far;
                home = g;
            }
            if (home >= 0) { _members[home].Add(i); continue; }
            if (full) continue; // more kinds of groups than it can keep in mind
            _groups.Add(default);
            _members.Add([i]);
        }
        for (int g = first; g < _groups.Count; g++)
        {
            long x = 0, y = 0, health = 0;
            foreach (int i in _members[g]) { x += _x[i]; y += _y[i]; health += _health[i]; }
            int count = _members[g].Count;
            _groups[g] = new Group { Team = _world.Team[_members[g][0]], Start = _world.StartOf(_world.Player[_members[g][0]]), Type = _world.TypeOf(_members[g][0]), Count = count, X = (int)(x / count), Y = (int)(y / count), Health = (int)(health / 100) };
        }
    }

    private bool IsHurt(int i)
    {
        int full = _world.TypeOf(i).Health * 100, below = _skill.HurtBelow;
        // Once it is home a unit stays with the hurt ones until it is nearly whole again.
        if (below > 0 && _duty[i].Goal == Goal.Home) below = 85;
        return _world.Health[i] < (long)full * below / 100;
    }

    private Duty OldDuty(List<int> members)
    {
        // The duty most of them have. The groups are small, so counting pairs is quick.
        Duty best = default;
        int most = 0;
        foreach (int i in members)
        {
            int same = 0;
            foreach (int j in members) if (_duty[j] == _duty[i]) same++;
            if (same > most) { most = same; best = _duty[i]; }
        }
        return best;
    }

    /// <summary>Guesses where an enemy group is going: from the way it moves, or from what the enemy usually does at this tide.</summary>
    private Duty Foresee(int g)
    {
        Group group = _groups[g];
        long wayX = 0, wayY = 0;
        int known = 0;
        foreach (int i in _members[g])
        {
            if (_oldTick[i] < 0 || !_sees[i]) continue;
            wayX += _x[i] - _oldX[i];
            wayY += _y[i] - _oldY[i];
            known++;
        }
        int best = -1;
        if (known > 0)
        {
            wayX /= known;
            wayY /= known;
            int way = Numbers.Sqrt(wayX * wayX + wayY * wayY);
            if (way > group.Type.Speed * _skill.Reaction / 3)
            {
                long most = 800; // it must really head that way
                for (int v = 0; v <= _vents.Length; v++)
                {
                    if (!KnowsVent(v)) continue;
                    int cell = v < _vents.Length ? _vents[v].Cell : _world.Map.Home(group.Start, group.Kind);
                    long dx = Map.CentreX(cell) - group.X, dy = Map.CentreY(cell) - group.Y;
                    long along = (dx * wayX + dy * wayY) / Math.Max(1, (long)Numbers.Sqrt(dx * dx + dy * dy) * way / 1000);
                    if (along > most) { most = along; best = v; }
                }
            }
        }
        if (best >= 0) return best == _vents.Length ? new Duty(Goal.Home) : new Duty(Goal.Vent, best);
        for (int v = 0; v < _vents.Length; v++) if (KnowsVent(v) && Near(group, v)) return new Duty(Goal.Vent, v);
        if (!_skill.Replies) return default;
        int slice = Slice(_world.Tick + 20 * Tide.TicksPerSecond), liked = 0;
        for (int v = 1; v < _vents.Length; v++) if (_habit[slice, v] > _habit[slice, liked]) liked = v;
        return KnowsVent(liked) && _habit[slice, liked] > _habit[slice, _vents.Length] / 3 ? new Duty(Goal.Vent, liked) : default;
    }

    private bool Near(in Group group, int vent)
    {
        long dx = _vents[vent].X - group.X, dy = _vents[vent].Y - group.Y;
        return dx * dx + dy * dy < 45_000L * 45_000;
    }

    /// <summary>Counts the vents from its own side of the map, so both sides think alike.</summary>
    private int Vent(int n) => !_turned ? n : _vents.Length - 1 - n;

    /// <summary>A vent can lie on the corner of four cells, and each side aims for the one on its own side.</summary>
    private int VentCell(int vent) => _world.Map.VentCell(_start, vent);

    private int Slice(int tick) => _world.Map.Clock.At(tick) * Slices / Tide.Cycle;

    // ---- What it learns ----

    private void Learn()
    {
        if (!_skill.Replies) return;
        int slice = Slice(_world.Tick), mine = Total(0, _mine);
        Span<int> seen = stackalloc int[_vents.Length + 1];
        for (int g = _mine; g < _known; g++)
        {
            int at = _vents.Length;
            for (int v = 0; v < _vents.Length; v++) if (Near(_groups[g], v)) at = v;
            seen[at] += Forecast.WorthOf(_groups[g]);
        }
        // Of a vent it cannot see now it learns nothing.
        for (int v = 0; v <= _vents.Length; v++) if (v == _vents.Length || _view.Sees(VentCell(v))) _habit[slice, v] += (seen[v] - _habit[slice, v]) / 8;

        // Was the last fight as costly as expected? A clever enemy earns respect, a careless one invites attack.
        if (_expected.Tick >= 0 && _world.Tick >= _expected.Tick)
        {
            int lost = _expected.Before - mine, feared = _expected.Before - _expected.After;
            bool reinforced = _world.Tick / Match.ReinforceEvery != (_expected.Tick - CheckAfter) / Match.ReinforceEvery;
            if (!reinforced && feared > 0 && Math.Max(lost, feared) > 600)
            {
                // It judges by all its fights, the last ones most, because one fight says little.
                _lostInFights = _lostInFights * 9 / 10 + Math.Max(0, lost);
                _fearedInFights = _fearedInFights * 9 / 10 + feared * 100 / Respect;
                int respect = Math.Clamp((_lostInFights + 4000) * 100 / (_fearedInFights + 4000), 60, 180);
                for (int side = 0; side < _world.Sides; side++) if (side != _team) _forecast.Punch[side] = respect;
                Lessons++;
            }
            _expected.Tick = -1;
        }

        // A way of playing that falls behind is given up for another one.
        int lead = _match.Score(_team) - BestOf(_match.Points) / Tide.TicksPerSecond;
        if (_world.Tick - _moodSince > 100 * Tide.TicksPerSecond)
        {
            if (lead < _moodLead - 40) Temper = (Temper)(((int)Temper + 1 + _dice.Next(2)) % 3);
            _moodSince = _world.Tick;
            _moodLead = lead;
        }
    }

    /// <summary>The most that any enemy has of something.</summary>
    private int BestOf(int[] sides)
    {
        int most = 0;
        for (int side = 0; side < sides.Length; side++) if (side != _team) most = Math.Max(most, sides[side]);
        return most;
    }

    private int Total(int from, int to)
    {
        int worth = 0;
        for (int g = from; g < to; g++) worth += Forecast.WorthOf(_groups[g]);
        return worth;
    }

    // ---- How it plans ----

    private void Plan()
    {
        Choose();
        _tried.Clear();
        _triedAll.Clear();
    }

    private void Choose()
    {
        int enemies = _known - _mine;
        _underWay.Clear();
        _underWay.AddRange(_plan);
        for (int g = 0; g < _mine; g++)
        {
            // A group that has just set off is given time to get somewhere.
            int since = (_world.Tick - _orderedAt[_members[g][0]]) / Tide.TicksPerSecond;
            bool hurt = IsHurt(_members[g][0]), onItsWayHome = hurt && _plan[g].Goal == Goal.Home && !_world.Map.InBase(_team, CellOf(g));
            // Nor is a hurt unit turned round on its way home.
            _changeCost[g] = _plan[g].Goal == Goal.Stand ? 0 : onItsWayHome ? ChangeCost + Commitment : hurt ? ChangeCost : ChangeCost + Commitment * Math.Max(0, 20 - since) / 20;
        }
        int best = Judge(_plan);
        for (int n = 0; n < _skill.Futures; n++)
        {
            _try.Clear();
            _try.AddRange(_plan);
            if (n < _vents.Length) for (int g = 0; g < _mine; g++) { if (!IsHurt(_members[g][0])) _try[g] = ToVent(Vent(n)); } // everything at one place
            else if (n == _vents.Length) for (int g = 0; g < _mine; g++) { if (IsHurt(_members[g][0])) _try[g] = new Duty(Goal.Home); } // repair everyone who needs it
            else
            {
                Change(_try, _mine, enemies);
                if (_dice.Next(3) == 0) Change(_try, _mine, enemies);
            }
            int value = Judge(_try);
            if (value > best) { best = value; _plan.Clear(); _plan.AddRange(_try); }
        }
        if (!_skill.Replies || _groups.Count == _mine || _plan.SequenceEqual(_underWay)) return;
        // Before it changes its mind it looks at both plans with the enemy's eyes: what is the worst answer to each?
        if (best * 2 + WorstCase(_plan) - CostOf(_plan) > Judge(_underWay) * 2 + WorstCase(_underWay)) return;
        _plan.Clear();
        _plan.AddRange(_underWay);
    }

    private int WorstCase(List<Duty> plan)
    {
        _reply.Clear();
        _reply.AddRange(_enemyHabit);
        int worst = Score(plan, _reply);
        for (int n = 0; n < _skill.Futures / 5; n++)
        {
            _try.Clear();
            _try.AddRange(_reply);
            Change(_try, _groups.Count - _mine, 0);
            int value = Score(plan, _try);
            if (value >= worst) continue;
            worst = value;
            _reply.Clear();
            _reply.AddRange(_try);
        }
        return worst;
    }

    /// <summary>New orders cost time and confusion, so a change has to be worth it.</summary>
    private int CostOf(List<Duty> plan)
    {
        int cost = 0;
        for (int g = 0; g < _mine; g++) if (plan[g] != _underWay[g]) cost += _changeCost[g];
        return cost;
    }

    /// <summary>Gives one group of a side, sometimes with the one next to it in the list, something else to do.</summary>
    private void Change(List<Duty> duties, int count, int prey)
    {
        int g = _dice.Next(count), what = _dice.Next(10);
        Duty duty = what < 6 ? ToVent(Vent(_dice.Next(_vents.Length)), _dice.Next(4) == 0 ? (1 + _dice.Next(4)) * 100 : 0)
            : what < 8 ? new Duty(Goal.Home)
            : what == 8 && prey > 0 ? new Duty(Goal.Hunt, _mine + _dice.Next(prey))
            : default;
        if (duty.Goal == Goal.Home && prey > 0 && _skill.HurtBelow == 0) duty = default;
        duties[g] = duty;
        if (_dice.Next(2) == 0) duties[(g + 1) % count] = duty;
    }

    private int Judge(List<Duty> plan)
    {
        int value = Score(plan, _enemyHabit) - CostOf(plan);
        return _skill.Blunder == 0 ? value : value + _dice.Next(_skill.Blunder * 2 + 1) - _skill.Blunder;
    }

    private readonly List<Duty> _all = [];

    /// <summary>How good the future looks, in points: vents held, armies kept, and what comes after.</summary>
    private int Score(List<Duty> mine, List<Duty> theirs)
    {
        _all.Clear();
        _all.AddRange(mine);
        _all.AddRange(theirs);
        // Many a change is none, or was tried before. What comes of it is known then.
        var hash = new Hash();
        foreach (Duty duty in _all) hash.Add((long)duty.Index << 32 | (long)duty.Delay << 2 | (long)duty.Goal);
        for (int n = 0; n < _tried.Count; n++) if (_tried[n].Print == hash.Value && CollectionsMarshal.AsSpan(_triedAll).Slice(n * _all.Count, _all.Count).SequenceEqual(CollectionsMarshal.AsSpan(_all))) return _tried[n].Score;
        int score = Foresee();
        _tried.Add((hash.Value, score));
        _triedAll.AddRange(_all);
        return score;
    }

    // All plans that were looked at since Plan began, with their scores. Empty when nobody plans.
    private readonly List<(ulong Print, int Score)> _tried = [];
    private readonly List<Duty> _triedAll = [];

    private int Foresee()
    {
        _forecast.Play(_groups, _all, _skill.Horizon, _skill.Tide);
        // Everybody else counts together where it is about armies, and the one who is ahead where it is about points.
        int me = _team, others = 0;
        for (int side = 0; side < _world.Sides; side++) if (side != me) others += _forecast.Worth[side];
        (int own, int kill, int after) = Temper switch { Temper.Turtle => (130, 90, 25), Temper.Rusher => (85, 100, 30), _ => (100, 100, 40) };
        int points = (_forecast.Points[me] - BestOf(_forecast.Points)) / Tide.TicksPerSecond;
        int kept = 0;
        for (int v = 0; v < _vents.Length; v++) kept += _forecast.OwnerAtEnd(v) == me ? after : _forecast.OwnerAtEnd(v) >= 0 ? -after : 0;
        // Near the end of the match only points count.
        int left = Math.Min(250, _match.PointsToWin - _match.Points.Max() / Tide.TicksPerSecond);
        return points + (kept + (_forecast.Worth[me] * own - others * kill) / 10_000) * left / 250;
    }

    /// <summary>Tanks leave the flats before the sea returns, and earlier when there are many of them.</summary>
    private void LeaveTheFlats()
    {
        for (int g = 0; g < _mine; g++)
        {
            int cell = CellOf(g);
            if (_groups[g].Kind != Mover.Land || !_world.Map.EverOpen(Mover.Land, cell) || _world.Map.NeverCloses(Mover.Land, cell)) continue;
            if (_world.IsTrap(_team, _groups[g].Type.Index, cell, _world.Tick + _forecast.InHand[_team])) _plan[g] = new Duty(Goal.Home);
        }
    }

    private int CellOf(int g) => Map.CellAt(_groups[g].X, _groups[g].Y);

    // ---- What it orders ----

    private void Act()
    {
        if (_skill.Replies && _expected.Tick < 0)
        {
            _all.Clear();
            _all.AddRange(_plan);
            _all.AddRange(_enemyHabit);
            _forecast.Play(_groups, _all, CheckAfter, true);
            _expected = (_world.Tick + CheckAfter, Total(0, _mine), _forecast.Worth[_team]);
        }
        PermitAbilities();
        CallOff();
        int away = 0;
        for (int g = 0; g < _mine; g++) if (!_world.Map.InBase(_team, CellOf(g))) away += _groups[g].Count;
        for (int g = 0; g < _mine; g++)
        {
            if (_plan[g].Goal == Goal.Stand || _plan[g].Delay > 0) continue;
            // Groups with the same duty are sent with one order, as a player would.
            var units = new List<int>();
            for (int other = g; other < _mine; other++)
            {
                if (_plan[other] != _plan[g] || !IsTime(other)) continue;
                if (_plan[g].Goal != Goal.Home && _world.Map.InBase(_team, CellOf(other)))
                {
                    if (away + _groups[other].Count > _skill.Away) continue; // the rest guards the base
                    away += _groups[other].Count;
                }
                foreach (int i in _members[other]) if (NeedsOrder(i, _plan[g])) units.Add(i);
            }
            if (units.Count == 0) continue;
            if (!Pay()) return;
            Duty duty = _plan[g];
            foreach (int i in units)
            {
                _duty[i] = Lasting(duty);
                _orderedAt[i] = _world.Tick;
            }
            if (duty.Goal == Goal.Home)
            {
                // Healthy tanks only need dry ground, the nearest will do. The others go all the way, to be repaired.
                bool NearestWillDo(int i) => _world.Kind[i] == Mover.Land && !IsHurt(i);
                int[] healthy = [.. units.Where(NearestWillDo)];
                if (healthy.Length > 0) Send(OrderKind.Retreat, -1, healthy);
                foreach (bool ships in (ReadOnlySpan<bool>)[false, true])
                {
                    int[] part = [.. units.Where(i => _world.Kind[i] == Mover.Ship == ships && !NearestWillDo(i))];
                    if (part.Length > 0) Send(OrderKind.Move, _world.Map.Home(_start, _world.Kind[part[0]]), part);
                }
            }
            else Send(OrderKind.AttackMove, duty.Goal == Goal.Vent ? VentCell(duty.Index) : Map.CellAt(_groups[duty.Index].X, _groups[duty.Index].Y), [.. units]);
        }
    }

    /// <summary>Stops the groups that are on their way to something it no longer wants, or not yet.</summary>
    private void CallOff()
    {
        var units = new List<int>();
        for (int g = 0; g < _mine; g++)
        {
            if (_plan[g].Goal == Goal.Home || _plan[g].Goal != Goal.Stand && _plan[g].Delay == 0 && IsTime(g)) continue;
            foreach (int i in _members[g])
            {
                bool drives = _world.Order[i] is OrderKind.Move or OrderKind.AttackMove;
                if (!drives && _plan[g].Goal == Goal.Stand) _duty[i] = default;
                if (drives && _duty[i].Goal != Goal.Stand && _duty[i] != Lasting(_plan[g]) && !_world.Map.InBase(_team, _world.CellOf(i)))
                {
                    // One look may be a whim. It stops them when it still thinks so at the next.
                    if (_doubted[i] == _world.Tick - _skill.Reaction) units.Add(i);
                    _doubted[i] = _world.Tick;
                }
            }
        }
        if (units.Count == 0 || !Pay()) return;
        foreach (int i in units) _duty[i] = default;
        Send(OrderKind.None, -1, [.. units]);
    }

    /// <summary>Takes one order from what it may still give. False when it has to wait.</summary>
    private bool Pay()
    {
        if (_credit < 60 * Tide.TicksPerSecond) return false;
        _credit -= 60 * Tide.TicksPerSecond;
        return true;
    }

    /// <summary>Sets off so that the group arrives when the sea lets it, not before.</summary>
    private bool IsTime(int g)
    {
        Duty duty = _plan[g];
        if (duty.Goal != Goal.Vent || !_skill.Tide) return true;
        int length = _roads.ToVent(_groups[g].Kind, duty.Index, CellOf(g));
        return _forecast.MayArrive(_team, _start, _groups[g].Type, duty.Index, _world.Tick + Math.Max(0, length) * 1100 / _groups[g].Type.Speed);
    }

    /// <summary>Groups get new numbers every time it looks, so a hunt is remembered by the id of a unit it is after.</summary>
    private Duty Lasting(Duty duty) => duty.Goal == Goal.Hunt ? new Duty(Goal.Hunt, _world.IdOf(_members[duty.Index][0])) : duty;

    private bool NeedsOrder(int i, Duty duty)
    {
        if (duty.Goal == Goal.Hunt)
        {
            if (_duty[i].Goal != Goal.Hunt || !_members[duty.Index].Contains(KnownSlot(_duty[i].Index))) return true;
            // The prey moves, so now and then the hunters need a new direction.
            return _world.Tick - _orderedAt[i] > (_world.Order[i] == OrderKind.None ? 4 : 10) * Tide.TicksPerSecond && _world.Aim[i] < 0;
        }
        if (_duty[i] != duty) return true;
        if (_world.Order[i] != OrderKind.None || _world.Tick - _orderedAt[i] < 4 * Tide.TicksPerSecond) return false;
        if (duty.Goal == Goal.Home) return !_world.Map.InBase(_team, _world.CellOf(i)) && (IsHurt(i) || _world.Kind[i] != Mover.Land || !_world.Map.IsSafe(_team, Mover.Land, _world.CellOf(i)));
        long dx = _vents[duty.Index].X - _world.X[i], dy = _vents[duty.Index].Y - _world.Y[i];
        return dx * dx + dy * dy > 30_000L * 30_000 && _world.Aim[i] < 0;
    }

    /// <summary>Easy forgets about abilities. Medium leaves them to the crews, all but the one that nails a tank to its place: that is for better players.</summary>
    private void PermitAbilities()
    {
        foreach (Ability ability in _world.Types.Abilities)
        {
            bool wanted = ability.Auto || ability.Range == 100 ? Level > BotLevel.Easy : Level >= BotLevel.Hard;
            var units = new List<int>();
            for (int g = 0; g < _mine; g++) foreach (int i in _members[g]) if (_world.TypeOf(i).Ability == ability && _world.Auto[i] != wanted) units.Add(i);
            if (units.Count > 0) Send(OrderKind.SetAuto, wanted ? 1 : 0, [.. units]);
        }
    }

    private void Send(OrderKind kind, int cell, int[] units) => _match.Give(new Command(_player, kind, cell, -1, [.. units.Select(_world.IdOf)], Cautious: _skill.Tide));
}
