namespace TidebreakWars.Rules;

// With unlimited money the first base is soon full, and a computer that stays in it grows no more. So it does what a person
// does: beside an extractor far from home it puts another command structure, and around that factories and guns.
public sealed partial class Builder
{
    private const long Apart = 130_000;             // mm between two bases, from middle to middle
    private const long Around1 = 75_000;            // mm: what stands this near to a command structure belongs to its base
    private const int Tries = 900;                  // places looked at beside one extractor

    private readonly bool[] _tight;                 // vents beside which no command structure fits
    private int _branch = -1, _sought;              // the vent of the next base, and how many places beside it were tried
    private int _branchFrom;                        // the tick from which it thinks of another base again

    private int _full = -1, _fullUntil;             // a base without room, and until when it is left alone

    private bool Spreads => _grows && _match.UnlimitedMoney;

    // What it makes of the battle, new at each look. Nothing here is a limit: it follows from what it sees and expects.
    private int _wants;                             // the strength of the army that it needs now
    private int _threat;                            // the strength of the enemies that it sees near its buildings
    private int _fleet;                             // the strength of the enemy ships it knows of

    private bool _crowded;                          // it has its share of what a match can carry and stay smooth

    private const int Smooth = 1200;                // units and buildings of all players together

    /// <summary>How well a level judges. What it cannot do well is what makes it easier, not a limit.</summary>
    /// <param name="Settles">The time it needs for each step from a poor player to a rich one.</param>
    /// <param name="Sure">How strong it wants to be against what it has seen, in percent.</param>
    /// <param name="Grows">How much it expects an enemy to grow in a minute that it does not see, in strength.</param>
    /// <param name="Quality">How well it knows that who has endless money pays with time and room and not with money, so that a tank is better than five squads, in percent.</param>
    private sealed record Judgement(int Settles, int Sure, int Grows, int Quality);

    private Judgement Mind => _level switch
    {
        BotLevel.Easy => new(300 * Second, 50, 2, 0),
        BotLevel.Medium => new(120 * Second, 120, 8, 40),
        BotLevel.Hard => new(90 * Second, 150, 14, 90),
        _ => new(75 * Second, 200, 20, 160),
    };

    /// <summary>
    /// Looks at the battle: how strong the enemies are as far as it knows, what they may have by now that it has not seen,
    /// and who stands at its door. From that follows how large its army has to be, and from the army how many factories,
    /// how much at the same time, how many guns and whether another base is safe.
    /// </summary>
    private void Survey()
    {
        if (!Spreads) return;
        int enemies = 0;
        // Nobody enjoys a match that stutters. Whoever has his share makes no more until he has lost some, and goes to fight with most of what he has.
        _crowded = _mine.Count + _buildings.Count >= Smooth / Math.Max(2, _match.Players.Count(p => !p.Out));
        for (int p = 0; p < _match.Players.Length; p++) if (_match.Setup.Players[p].Side != _side && !_match.Players[p].Out) enemies++;
        // Several enemies do not all come at once, but they are more than one.
        int unseen = Mind.Grows * (_world.Tick / Minute) * (2 + enemies) / 3;
        _wants = Math.Max(_habits.Attack * 2, Math.Max(unseen, Feared() * Mind.Sure / 100));
        long near = 0, ships = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || !View.HasMet(i) || View.SawFall(i) || _world.TypeOf(i) is not { Damage: > 0, IsBuilding: false } type) continue;
            if (type.Mover == Mover.Ship) ships += type.Cost;
            if (View.CanSee(i) && _buildings.Any(b => Far(_world.CellOf(b), _world.CellOf(i)) < Around1 * Around1)) near += type.Cost;
        }
        (_threat, _fleet) = ((int)(near / OneStrong), (int)(ships / OneStrong));
    }

    /// <summary>Whether it is so much stronger than what it knows of that waiting would only help the enemy. Then nobody stays at home.</summary>
    private bool IsFarAhead => Spreads && _level > BotLevel.Easy && Strength(_mine) >= Math.Max(Strong * 2, Feared() * 2);

    /// <summary>What more speaks for a dear unit where money does not count, in percent.</summary>
    private int Dear(UnitType unit) => 100 + (Math.Clamp(unit.Cost / 8, 40, 250) - 100) * Mind.Quality / 200 + Mind.Quality / 4;

    /// <summary>The strength with which a rich one strikes: half of its army at once. Whoever sends small groups against somebody with endless money only feeds him.</summary>
    private int Fist => Strength(_mine.Where(i => _world.Kind[i] is not (Mover.Ship or Mover.Air))) / 2;

    /// <summary>On how many things each building has to work at the same time to have the army it needs in about two minutes.</summary>
    private int NeededAtOnce => 1 + Math.Max(0, _wants + _threat - Strength(_mine)) / Math.Max(1, 2 * Count(_hangar) + Count(_match.Own(_player, Role.Barracks)));

    /// <summary>Whether another base is wise: nobody is at the door, each base it has can work and defend itself, and the army is a match for what it knows of.</summary>
    private bool IsSafeToSpread => !_crowded && _threat < 4 && Wealth >= 1 && Strength(_mine) >= Math.Max(_habits.Attack, Feared() * Math.Min(100, Mind.Sure) / 100)
        && Commands.All(c => Around(_world.CellOf(c), t => t == _hangar) >= 1 && Around(_world.CellOf(c), t => _world.Types[t].Tab == Tab.Defences) >= 2);

    private int Around(int cell, Func<int, bool> kind) => _buildings.Count(i => kind(_world.Type[i]) && Far(_world.CellOf(i), cell) < Around1 * Around1);

    private IEnumerable<int> Commands => _buildings.Where(i => _world.Type[i] == _command);

    private bool WantsBase() => Spreads && _world.Tick >= _branchFrom && Count(_command) > 0 && Queued(_command) == 0 && _match.WhyNot(_player, _command) == Lack.None && IsSafeToSpread && NextBranch() >= 0;

    /// <summary>The vent beside which the next base goes: that of its own extractor nearest to home which is far enough from every base, its own and those of others. Or -1.</summary>
    private int NextBranch()
    {
        int best = -1;
        foreach (int i in _buildings)
        {
            if (_world.Type[i] != _extractor) continue;
            int cell = _world.CellOf(i), vent = Array.FindIndex(_world.Map.Vents, v => v.Cell == cell);
            if (vent < 0 || _tight[vent] || Commands.Any(c => Far(_world.CellOf(c), cell) < Apart * Apart)) continue;
            if (best < 0 || Far(Base, cell) < Far(Base, _world.Map.Vents[best].Cell)) best = vent;
        }
        return best;
    }

    /// <summary>Looks for a place for another command structure, a few each time. When there is none beside any extractor, it takes the money back.</summary>
    private void PlaceBranch(Job job)
    {
        if (_branch < 0) (_branch, _sought) = (NextBranch(), 0);
        if (_branch < 0)
        {
            _branchFrom = _world.Tick + 2 * Minute;
            _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
            return;
        }
        int middle = _world.Map.Vents[_branch].Cell;
        for (int n = 0; n < 70; n++)
        {
            (int x, int y) = Around(_sought++);
            (x, y) = (middle % Map.Width + 2 * x, middle / Map.Width + 2 * y);
            if (OnMap(x, y) && TryPlace(job.Type, y * Map.Width + x)) { _branch = -1; return; }
        }
        if (_sought < Tries) return;
        _tight[_branch] = true;
        _branch = -1;
    }

    /// <summary>The base that gets the next building: the one with the fewest of its kind, so that a new one soon has a factory and guns of its own.</summary>
    private int BaseFor(UnitType building)
    {
        int best = Base, fewest = int.MaxValue;
        if (!Spreads) return best;
        foreach (int command in Commands)
        {
            int at = _world.CellOf(command);
            if (at == _full && _world.Tick < _fullUntil) continue;
            int count = _buildings.Count(i => _world.TypeOf(i) is var type && (building.Tab == Tab.Defences ? type.Tab == Tab.Defences : type.Role == building.Role) && Far(_world.CellOf(i), at) < Around1 * Around1);
            if (count < fewest) (best, fewest) = (at, count);
        }
        return best;
    }

    private bool IsElsewhere(int cell) => Spreads && Commands.Any(c => _world.CellOf(c) == cell);

    /// <summary>There is no room for a building anywhere. It takes the money back, because what waits for a place keeps everything after it waiting.</summary>
    private bool GivesUp(Job job)
    {
        if (!Spreads || job.Type == _command || job.Type == _yard) return false;
        _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
        return true;
    }

    /// <summary>Whether a building goes to another base than the first.</summary>
    private bool Elsewhere(UnitType building, out int middle) => (middle = BaseFor(building)) != Base;
}
