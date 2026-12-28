namespace TidebreakWars.Rules;

// A rival who remembers. First what it notes of the player in this match, for the next one: only what its side sees. Then what it does with what
// it brought along: it expects something before it has seen it, as anybody would who has met somebody before. It sees no more, has no more
// money, and nothing of it is better. And when the player comes in another way it notices that at the first real attack and lets go.
public sealed partial class Builder
{
    /// <summary>For the match tool: about whom a computer takes notes when no person plays, or -1.</summary>
    internal static Func<Match, byte, int>? Studies;

    private const int DoorReach = 110_000;             // mm: who is this near to a building of its own has come to it
    private const int RealAttack = 1500;            // money: less is somebody who looks round
    private const int Forgets = 14 * Minute;        // after so long what it sees counts, and no longer what it expected
    internal static readonly Dictionary<string, int> Tune = (Environment.GetEnvironmentVariable("TUNE") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=')).ToDictionary(x => x[0], x => int.Parse(x[1])); // TEMP
    internal static int T(string n, int d) => Tune.GetValueOrDefault(n, d); // TEMP
    private static int Expected => T("exp", 5000);              // money: so much of a kind it expects when it is certain

    private int _about = -1;                        // the player it studies
    private int _noteAt, _doorAt;                   // when it notes again, and when the door was counted last for what comes at once
    private readonly int[] _atDoor = new int[4], _lately = new int[4], _atHis = new int[4], _wave = new int[4]; // by Way: at its buildings, the same but fading, its own at his, and those of the attack under way
    private int[] _notedDoor = [], _notedMet = [], _notedOut = []; // for each unit: the generation that was counted already
    private int _firstAt, _met, _flew, _sailed, _walls, _secondAt;
    private Way _firstBy;
    private int[] _lean = [];                       // by Habit: how much it prepares now, from 0 to 100. Empty without a memory

    /// <summary>What it takes home from this match, or null when it has studied nobody.</summary>
    internal Meeting? Notes => _about < 0 ? null : new Meeting(_firstAt, _firstBy, _atDoor[1], _atDoor[2], _atDoor[3], _met, _flew, _sailed, _walls, _secondAt, Most(_lately), Most(_atHis), _world.Tick / Second);

    private static Way Most(int[] sums) { int best = 0; for (int n = 1; n < sums.Length; n++) if (sums[n] > sums[best]) best = n; return (Way)best; }

    private static Way WayOf(Mover mover) => mover switch { Mover.Air => Way.Air, Mover.Ship => Way.Sea, _ => Way.Land };

    private void Remember()
    {
        MatchSetup setup = _match.Setup;
        if (Studies != null) _about = Studies(_match, _player);
        else if (Recall.IsFor(setup) && Array.FindIndex(setup.Players, p => p.Computer == null) is var person && setup.Players[person].Side != _side) _about = person;
        if (_about >= 0) (_notedDoor, _notedMet, _notedOut) = (new int[_world.X.Length], new int[_world.X.Length], new int[_world.X.Length]);
        if (setup.Players[_player].Memory is not { } memory) return;
        Preparation ways = Preparation.Of(setup.Players[_player].Country);
        int level = _level switch { BotLevel.Easy => 20, BotLevel.Medium => 85, _ => 100 };
        _lean = [.. Enum.GetValues<Habit>().Select(h => memory.Of(h) * ways.For(h) / 100 * level / 100)];
    }

    /// <summary>How much it prepares for something, from 0 to 100. It fades while the match shows what is really there.</summary>
    private int Lean(Habit habit) => _lean.Length == 0 ? 0 : _lean[(int)habit] * Math.Max(0, Forgets - _world.Tick) / Forgets;

    /// <summary>Whether it is sure enough of something to do it.</summary>
    private bool Counts(Habit habit, int from = 45) => _lean.Length > 0 && _lean[(int)habit] >= from && _world.Tick < Forgets;

    // ---- What it notes ----

    private void TakeNotes()
    {
        if (_about < 0 || _world.Tick < _noteAt) return;
        _noteAt = _world.Tick + 3 * Second;
        for (int n = 1; n < 4; n++) _lately[n] = _lately[n] * 98 / 100;   // half of it is gone after two minutes
        if (_world.Tick - _doorAt > 40 * Second) Array.Clear(_wave);
        foreach ((int enemy, int at) in _known)
        {
            if (_world.Player[enemy] != _about || !View.CanSee(enemy)) continue;
            UnitType type = _world.TypeOf(enemy);
            int life = _world.Generation[enemy] + 1, cost = type.OneWay ? type.Cost / 2 : type.Cost;
            if (_notedMet[enemy] != life)
            {
                _notedMet[enemy] = life;
                if (type.IsBuilding) { if (IsDefence(type)) _walls += cost; else if (type.Role == Role.Command && _secondAt == 0 && Far(at, Map.Home(_world.StartOf(_about), Mover.Land)) > 130_000L * 130_000) _secondAt = _world.Tick / Second; }
                else if (type.Damage > 0) { _met += cost; if (type.Mover == Mover.Air) _flew += cost; if (type.Mover == Mover.Ship) _sailed += cost; }
            }
            if (type.IsBuilding || type.Damage == 0 || _notedDoor[enemy] == life || !_buildings.Exists(b => !_world.TypeOf(b).OnVent && Far(_world.CellOf(b), at) < (long)DoorReach * DoorReach)) continue;
            _notedDoor[enemy] = life;
            int way = (int)WayOf(type.Mover);
            _atDoor[way] += cost;
            _lately[way] += cost;
            _wave[way] += cost;
            _doorAt = _world.Tick;
        }
        if (_firstAt == 0 && _wave[1] + _wave[2] + _wave[3] >= RealAttack) { (_firstAt, _firstBy) = (_world.Tick / Second, Most(_wave)); LetGo(); }
        foreach (int i in _mine)
        {
            int life = _world.Generation[i] + 1;
            if (_notedOut[i] == life || _world.TypeOf(i).Damage == 0 || !_known.Exists(k => _world.Player[k.Unit] == _about && _world.TypeOf(k.Unit).IsBuilding && Far(k.Cell, _world.CellOf(i)) < (long)DoorReach * DoorReach)) continue;
            _notedOut[i] = life;
            _atHis[(int)WayOf(_world.Kind[i])] += _world.TypeOf(i).Cost;
        }
    }

    /// <summary>The first real attack came in another way than expected: it was fooled, and does not go on with it.</summary>
    private void LetGo()
    {
        if (_lean.Length == 0) return;
        if (_firstBy != Way.Air) _lean[(int)Habit.Air] /= 2;
        if (_firstBy != Way.Sea) _lean[(int)Habit.Sea] /= 2;
        _lean[(int)Habit.Walls] /= 3;                // whoever comes does not sit behind walls
    }

    // ---- What follows ----

    /// <summary>What it expects to meet besides what it has seen, shared among all types of that kind that the player could have.</summary>
    private void ExpectHabits()
    {
        if (_lean.Length == 0) return;
        Expect(Habit.Air, t => t.Mover == Mover.Air);
        Expect(Habit.Sea, t => t.Mover == Mover.Ship);
        Expect(Habit.Walls, t => IsDefence(t) && t.Damage > 0);

        void Expect(Habit habit, Func<UnitType, bool> kind)
        {
            int worth = Expected * Lean(habit) / 100;
            if (habit == Habit.Air && worth < 100) _aloft += T("aloft", 0) * Lean(habit) / 100;
            if (worth < 100) return;
            UnitType[] types = [.. _world.Types.All.Where(t => t.Tab != Tab.None && t.Damage > 0 && !t.IsGiant && kind(t) && CouldMeet(t))];
            foreach (UnitType type in types) _expects[type.Index] += worth / types.Length;
            if (habit == Habit.Air) _aloft += worth + T("aloft", 0) * Lean(habit) / 100;
        }
    }

    /// <summary>What it knows of aircraft for its guns: somebody who always comes by air needs none to be believed.</summary>
    private int Foreseen(int flyers) => !Counts(Habit.Air) || T("flak", 1) == 0 || _world.Tick < T("flakat", 120) * Second ? flyers : Math.Max(flyers, Counts(Habit.Air, 75) && _world.Tick > T("flak3", 9999) * Second ? 5000 : Counts(Habit.Air, 75) && _world.Tick > T("flak2", 300) * Second ? 2500 : 1);

    /// <summary>Guns that it wants at the door before a rush.</summary>
    private int GunsAhead => T("swap", 0) > 0 && _firstBy != Way.Land && (Counts(Habit.Air) || Counts(Habit.Sea) || Counts(Habit.Walls)) ? -T("swap", 0) :  Counts(Habit.Rush) && _world.Tick < 9 * Minute ? Counts(Habit.Rush, 75) ? T("guns", 2) : 1 : 0;

    /// <summary>What it plans before the match begins: a yard early against a fleet.</summary>
    private void PlanAhead()
    {
        if (T("greed", 0) > 0 && _lean.Length > 0) { int[] more = Prefer(_plan, [(_extractor, 2)]); if (T("greed", 0) > 1) more = Prefer(more, [(_extractor, 4)]); more.CopyTo(_plan, 0); }
        if (!Counts(Habit.Sea) || T("yard", 1) == 0 || _level == BotLevel.Easy || Sea == SeaWorth.None) return;
        int yard = Array.IndexOf(_plan, _yard), to = Array.IndexOf(_plan, _hangar) + 2;
        if (yard <= to) return;
        for (int n = yard; n > to; n--) _plan[n] = _plan[n - 1];
        _plan[to] = _yard;
    }

    /// <summary>What it likes more than usual now, in percent.</summary>
    private int LikesNow(UnitType type)
    {
        if (_lean.Length == 0 || type.IsBuilding) return 100;
        int lean = Enum.GetValues<Habit>().Max(Lean), more = 0;
        if (type.Mover == Mover.Air) more = T("lair", 0); else if (type.Mover == Mover.Ship) more = T("lship", 0); else if (type.Mover == Mover.Foot) more = T("lfoot", 0); else if (type.Mover == Mover.Hover) more = T("lhover", 0); else more = type.Armour == Armour.Heavy ? T("lheavy", 0) : T("llight", 0);
        if (type.Range >= 74_000 && type.Mover != Mover.Air) more += T("lfar", 0);
        return Math.Max(10, 100 + more * lean / 100);
    }

    /// <summary>How strong its first army has to be, in percent of what is usual.</summary>
    private int ArmyNow => _lean.Length == 0 ? 100 : 100 - Lean(Habit.Air) * T("aarmy", 0) / 100 - Lean(Habit.Sea) * T("sarmy", 0) / 100 - Lean(Habit.Rush) * T("rarmy", 0) / 100 - Lean(Habit.Walls) * T("warmy", 0) / 100;

    /// <summary>How many guards it wants for each extractor before it builds on, in percent of what is usual.</summary>
    private int GuardsNow => _lean.Length == 0 ? 100 : Math.Max(10, 100 - Lean(Habit.Air) * T("aguard", 0) / 100 - Lean(Habit.Sea) * T("sguard", 0) / 100 - Lean(Habit.Rush) * T("rguard", 0) / 100 - Lean(Habit.Walls) * T("wguard", 33) / 100);

    /// <summary>What it goes for first, because it knows on what the player leans: the airfields of somebody who flies.</summary>
    private int HeartOfHabit(int from)
    {
        if (T("aim", 0) == 0 || !Counts(Habit.Air)) return -1;
        int best = -1;
        foreach ((int enemy, int at) in Enemies()) if (_world.TypeOf(enemy).Role == Role.Airfield && (best < 0 || Far(from, at) < Far(from, best)) && CanReach(at, false)) best = at;
        return best;
    }
}
