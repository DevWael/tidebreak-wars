namespace TidebreakWars.Rules;

// Giants, for a computer: when one is worth it, how it is led, and what to do against that of an enemy. It asks what the type is
// good for like for every other one (Worth), so no line here names one of the two. docs/giants.md, "The computers".
public sealed partial class Builder
{
    /// <summary>How a level deals with giants.</summary>
    /// <param name="From">The tick from which it thinks of one.</param>
    /// <param name="Income">Money a minute that it wants to have first: the work eats the income of some minutes.</param>
    /// <param name="Rests">Percent of its health at which it goes home, and comes back at Fit.</param>
    private sealed record GiantHabits(int From, int Income, int Rests, int Fit);

    private GiantHabits OnGiants => _level switch
    {
        BotLevel.Easy => new(_gentle ? GreatThings : 18 * Minute, 1500, 0, 0),
        BotLevel.Medium => new(10 * Minute, 1000, 25, 70),
        BotLevel.Hard => new(9 * Minute, 1200, 35, 75),
        _ => new(8 * Minute, 1300, 35, 80),
    };

    private const int LeastArmy = 6;               // strength that guards the base while it saves
    private const int NearHome = 230_000;           // mm: a giant this near to the base is everybody's business
    private readonly List<int> _giants = [];        // the slots of its own: more than one only when it has taken over that of an ally
    private readonly int[] _giantGoal = new int[Match.MostThings]; // where each was sent, plus 1
    private readonly bool[] _giantRests = new bool[Match.MostThings]; // it is at home to be repaired

    private void MindGiants()
    {
        if (!_match.HasGiants) return;
        if (!Saves && !_match.HasRaised(_player)) OrderGiant();
        foreach (int giant in _giants) LeadGiant(giant);
        AnswerGiant();
    }

    // ---- To build one ----

    private void OrderGiant()
    {
        int dock = _match.Own(_player, Role.GiantDock), type = _match.Own(_player, Role.Giant);
        if (dock < 0 || type < 0 || _world.Tick < OnGiants.From || _noPlace.Contains(dock) || Queued(dock) + Queued(type) > 0) return;
        if (Count(dock) > 0)
        {
            // It stands, and nobody works there: somebody has called it off.
            if (_match.WhyNot(_player, type) == Lack.None && Me.Money > 1500) _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, type)], Type: type));
            return;
        }
        if (_match.WhyNot(_player, dock) != Lack.None || Me.Queue.Any(j => _world.Types[j.Type].Tab == Tab.Structures && !j.Ready)) return;
        int army = Strength(_mine), feared = Feared();
        if (Me.Income < OnGiants.Income && Me.Money < 8000 || army < LeastArmy || army * 10 < feared * 3 || _threat > 6) return;
        // Who is far ahead ends the match with what he has. A giant is for those who need one.
        if (army * 10 > feared * 14) return;
        Consider();
        UnitType giant = _world.Types[type];
        int best = 0;
        foreach (int i in _buildings) foreach (int other in _match.Offers(_player, _world.Type[i])) if (_world.Types[other] is { IsBuilding: false, Damage: > 0, IsGiant: false, Mover: Mover.Land or Mover.Hover } unit) best = Math.Max(best, Worth(unit));
        // All its weapons fire at once and it needs nobody beside it, so a little less than the best tank is enough.
        if (Worth(giant) * 10 < best * 6) return;
        int need = Me.PowerMade - Me.PowerUsed + _world.Types[dock].Power < 0 ? _plant : dock;
        if (_match.WhyNot(_player, need) == Lack.None) _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, need)], Type: need));
    }

    /// <summary>There is no ground for the dock near the base: it takes the money back and does without.</summary>
    private bool GivesUpDock(Job job)
    {
        if (_world.Types[job.Type].Role != Role.GiantDock) return false;
        _noPlace.Add(job.Type);
        _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
        return true;
    }

    /// <summary>
    /// A giant or its dock is at work and waits for money. Then new units wait too, as long as there are enough to guard the base: half
    /// a giant is worth nothing.
    /// </summary>
    private bool SavesForGiant()
    {
        if (!_match.HasGiants || Strength(_mine) < LeastArmy * 7 / 10) return false;
        foreach (Job job in Me.Queue) if (_world.Types[job.Type].OfGiants && !job.Ready && job.State != JobState.Waiting) return true;
        return false;
    }

    // ---- To lead it ----

    private void LeadGiant(int giant)
    {
        if (!_world.Alive[giant] || _world.IsHelpless(giant)) return;
        int here = _world.CellOf(giant), health = _world.Health[giant] / _world.TypeOf(giant).Health;
        if (health < OnGiants.Rests && Far(here, Base) > 60_000L * 60_000) _giantRests[giant] = true; else if (health >= OnGiants.Fit) _giantRests[giant] = false;
        int dock = _buildings.FirstOrDefault(b => _world.TypeOf(giant).MadeBy.Contains(_world.Type[b]), -1);
        if (_giantRests[giant] && dock >= 0) { Send(_world.CellOf(dock), OrderKind.Move); return; }
        int foe = NearestGiant(here, 200_000);
        int goal = foe >= 0 ? _world.CellOf(foe) : AtTheDoor() is >= 0 and var door && Far(here, door) < (long)NearHome * NearHome ? door : _many ? _rival >= 0 ? Goal(here, false, true) : -1 : Target(here, false, true);
        if (goal < 0) goal = _many && _rival >= 0 ? HomeOf(_rival) : EnemyHome(here);
        // The one likes the sea and the other does not. At home it waits for its tide, and once it is out it goes on.
        if (foe < 0 && Far(here, Base) < 90_000L * 90_000 && Far(goal, Base) > 130_000L * 130_000 && !IsItsTide(giant)) return;
        Send(goal, OrderKind.AttackMove);

        void Send(int cell, OrderKind how)
        {
            if (_world.Order[giant] == how && _giantGoal[giant] > 0 && Far(_giantGoal[giant] - 1, cell) < 25_000L * 25_000 || Far(here, cell) < 8000L * 8000) return;
            _giantGoal[giant] = cell + 1;
            Give(how, cell, [giant]);
        }
    }

    private bool IsItsTide(int giant)
    {
        SeaClock clock = Map.Clock;
        if (clock.Still) return true;
        bool sea = clock.Phase(_world.Tick) is TidePhase.Flood or TidePhase.Rising;
        return GiantPlan.Of(_world.TypeOf(giant)).Shield > 0 ? sea : !sea;
    }

    /// <summary>The place of an enemy who is at one of its buildings, or -1.</summary>
    private int AtTheDoor()
    {
        int worth = 0, best = -1;
        foreach ((int enemy, int at) in Enemies())
            if (_world.TypeOf(enemy) is { IsBuilding: false, Damage: > 0, Jet: false } type && View.CanSee(enemy) && type.Cost > 600 && _buildings.Any(b => Far(_world.CellOf(b), at) < 80_000L * 80_000)) { worth += type.Cost; best = at; }
        return worth >= 4000 ? best : -1;
    }

    private int NearestGiant(int from, long within)
    {
        int best = -1;
        foreach (Giant giant in _world.Giants)
            if (_world.SlotOf(giant.Unit) is >= 0 and var i && _world.Team[i] != _side && !giant.Falls && View.CanSee(i) && Far(from, _world.CellOf(i)) < within * within && (best < 0 || Far(from, _world.CellOf(i)) < Far(from, _world.CellOf(best)))) best = i;
        return best;
    }

    // ---- Against one ----

    /// <summary>The cell of an enemy dock where a giant grows, or -1. Everybody sees those.</summary>
    private int DockToBreak(int from)
    {
        if (!_match.HasGiants || _level == BotLevel.Easy) return -1;
        int best = -1;
        foreach ((int enemy, int at) in Enemies())
            if (_world.TypeOf(enemy).Role == Role.GiantDock && View.CanSee(enemy) && _match.GiantAt(enemy) >= 0 && (best < 0 || Far(from, at) < Far(from, best)) && CanReach(at, false)) best = at;
        return best;
    }

    /// <summary>What more a dock is worth to bombers while a giant grows there: nearly all of him.</summary>
    private long WorthOfDock(int enemy, long worth) => _match.HasGiants && _level != BotLevel.Easy && _world.TypeOf(enemy).Role == Role.GiantDock && _match.GiantAt(enemy) >= 0 ? worth * 5 : worth;

    /// <summary>
    /// A giant near the base: everybody who can hurt it goes for it at once and together, and not one by one. While the sea is with
    /// it they wait at home for its weak hour, unless it is at the walls already.
    /// </summary>
    private void AnswerGiant()
    {
        if (_level == BotLevel.Easy || NearestGiant(Base, NearHome) is not (>= 0 and var foe)) return;
        int at = _world.CellOf(foe), id = _world.IdOf(foe);
        bool weak = _world.StandsInSea(foe) == (GiantPlan.Of(_world.TypeOf(foe)).Shield == 0), close = _buildings.Any(b => Far(_world.CellOf(b), at) < 100_000L * 100_000);
        if (!weak && !close) return;
        int[] ready = [.. _mine.Where(i => _role[i] is Post.Army or Post.Attacker && Far(_world.CellOf(i), at) < (long)NearHome * NearHome && !_world.TypeOf(i).Jet && _world.Types.Blow(_world.Type[i], _world.Type[foe]) > 0 && _world.TargetOf(i) != foe && MayGo(i, at))];
        if (ready.Length == 0) return;
        foreach (int i in ready) _sentAt[i] = _world.Tick;
        _match.Give(new Command(_player, OrderKind.Attack, -1, id, [.. ready.Select(_world.IdOf)], true));
    }
}
