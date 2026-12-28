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

    private int _about = -1;                        // the player it studies
    private int _noteAt, _doorAt;                   // when it notes again, and when the door was counted last for what comes at once
    private readonly int[] _atDoor = new int[4], _lately = new int[4], _atHis = new int[4], _wave = new int[4]; // by Way: at its buildings, the same but fading, its own at his, and those of the attack under way
    private int[] _notedDoor = [], _notedMet = [], _notedOut = []; // for each unit: the generation that was counted already
    private int _firstAt, _met, _flew, _sailed, _walls, _secondAt;
    private Way _firstBy;
    private int _aboutThen = -1;                    // the player whom its memory is about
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
        _aboutThen = memory.About;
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
        if (_firstBy != Way.Air) _lean[(int)Habit.Air] /= 3;
        if (_firstBy != Way.Sea) _lean[(int)Habit.Sea] /= 3;
        _lean[(int)Habit.Walls] /= 3;                // whoever comes does not sit behind walls
    }

    // ---- What follows ----
    // Measured one by one, see docs/rivals.md. What would help against anybody is left out here: that would be hidden strength and no memory.

    /// <summary>Guns against aircraft before it has seen one: the first after three minutes, a second after five, a third after seven when it is sure. Without aircraft they stand there for nothing.</summary>
    private int Foreseen(int flyers)
    {
        if (!Counts(Habit.Air) || _world.Tick < 3 * Minute) return flyers;
        return Math.Max(flyers, _world.Tick > 7 * Minute && Counts(Habit.Air, 75) ? 5000 : _world.Tick > 5 * Minute ? 2500 : 1);
    }

    /// <summary>One gun more at the door before a rush, and one less against somebody who comes another way or stays at home, until somebody does come to the door.</summary>
    private int GunsAhead => Counts(Habit.Rush) ? _world.Tick < 9 * Minute ? 1 : 0 : _firstBy != Way.Land && (Counts(Habit.Air) || Counts(Habit.Sea) || Counts(Habit.Walls)) ? -1 : 0;

    /// <summary>Ships that it reckons with for the guns at its shore and the mines before its harbour, in money.</summary>
    private int ShipsAhead => !Counts(Habit.Sea) || _world.Tick < 5 * Minute ? 0 : Counts(Habit.Sea, 75) ? 5000 : 1500;

    /// <summary>What it plans before the match begins: somebody who gathers aircraft comes late, so an extractor may come first.</summary>
    private void PlanAhead()
    {
        if (Counts(Habit.Air)) Prefer(_plan, [(_extractor, 2)]).CopyTo(_plan, 0);
    }

    /// <summary>What it likes more than usual, in percent: long guns, against somebody who sits behind walls or comes early and straight on.</summary>
    private int LikesNow(UnitType type) =>
        _lean.Length > 0 && type.Range >= LongGun && type.Mover != Mover.Air && !type.IsBuilding ? 100 + Math.Max(Lean(Habit.Walls), Lean(Habit.Rush)) * 30 / 100 : 100;

    private const int LongGun = 74_000;             // mm: further than a turret, as in Character

    /// <summary>What it goes for first, because it knows on what the player leans: the airfields of somebody who flies, when it knows where one is. Or -1.</summary>
    private int HeartOfHabit(int from)
    {
        if (!Counts(Habit.Air)) return -1;
        int best = -1;
        foreach ((int enemy, int at) in Enemies())
            if (_world.Player[enemy] == _aboutThen && _world.TypeOf(enemy).Role == Role.Airfield && (best < 0 || Far(from, at) < Far(from, best)) && CanReach(at, false)) best = at;
        return best;
    }
}
