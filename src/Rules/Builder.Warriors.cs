namespace TidebreakWars.Rules;

// What makes a unit special, as the computer sees it: what an effect is worth in a fight, how many it wants of those who
// only help others, and how it uses who digs and answers who takes over. All of it asks for traits and effects, so a new
// row in units.csv is chosen and used without a line of code here.
public sealed partial class Builder
{
    private int _crowd;                             // how many units the enemy is likely to have, for what hits several at once
    private int _nextHelper;                        // one that is lost is not replaced at once
    private const int HelperRest = 70 * Second;
    private const int FromBehind = 90_000;          // mm: who reaches this far on land shoots over those in front of him

    /// <summary>What the effects of a gun add to what it destroys: lightning that jumps, a beam that heats up, an enemy who stands still or breaks more easily.</summary>
    private long WithEffects(UnitType unit, UnitType enemy, Weapon gun, long gain, long cost, int helped)
    {
        int beside = Math.Clamp(_crowd / 4, 0, 6);       // who is likely to stand beside the target
        if (gun.Arcs > 0)
        {
            int share = 100, all = 100;
            for (int n = 0; n < Math.Min(gun.Arcs, beside); n++) all += share = gun.Jumps || n == 0 ? share * gun.Keeps / 100 : share;
            gain = gain * all / 100;
        }
        if (gun.Heats > 0) gain = gain * (100 + Math.Min(gun.Hottest, gun.Heats * Math.Max(1, enemy.Health * 100 / Math.Max(1, _world.Types.Blow(unit.Index, enemy.Index))) / 2)) / 100;
        if (gun.Puts != null && gun.Puts.Works(enemy)) gain += enemy.Cost * (long)(Spoils(gun.Puts, gun.Reload) * (gun.Blast > 5000 ? 1 + Math.Min(beside, 3) : 1)) * (10 + 3 * Math.Min(helped, 4)) / cost;
        if (gun.Flushes && enemy.Armour == Armour.Infantry) gain = gain * 6 / 5;
        // Who goes through a line, or hits on all sides, finds one more for every few that the enemy has.
        gain = OutOfHouses(gun, enemy, gain);
        if (gun.Pierces) gain = gain * (100 + 25 * Math.Min(beside, 4)) / 100;
        if (gun.Around) gain = gain * (100 + 35 * Math.Min(beside, 4)) / 100;
        if (gun.Embers > 0) gain = gain * (100 + gun.Burns * Math.Min(gun.Embers, 2 * Second) / Math.Max(1, gun.Reload) / 2) / 100;
        if (unit.Ambush > 0) gain = gain * (100 + unit.Ambush / 4) / 100;
        if (unit.Ability is { Effect: Effect.Magazine } spare) gain = gain * (100 + spare.Lasts * (100 - spare.Reload) / Math.Max(1, spare.Rest)) / 100;
        if (unit.Ability is { Effect: Effect.FireWall } wall && enemy.Mover is not (Mover.Air or Mover.Ship)) gain = gain * (130 + 20 * Math.Min(beside, 4)) / 100; // its wall hits all who stand in a row
        return gain;
    }

    /// <summary>What a gun destroys with those who are likely to stand beside its target.</summary>
    private static long Blasted(Weapon? gun, long harm, int crowd) => gun is { Blast: > 0 } ? harm * (100 + Math.Clamp(crowd / 4, 0, 4) * gun.Blast / 300) / 100 : harm;

    /// <summary>What no duel on open ground shows, in percent: whoever crosses cliffs or water, is not seen, or covers others is worth more than his gun. What only its country has it knows best.</summary>
    private static int Trick(UnitType unit) => 100 + (unit.Crosses != Crossing.None ? 8 : 0) + (unit.Skates ? 8 : 0) + (unit.Rides ? 8 : 0) + (unit.Still > 0 ? 8 : 0) + (unit.Range >= FromBehind && unit.Mover is Mover.Land or Mover.Foot ? 12 : 0) + (unit.Screen > 0 ? 15 : 0) + (unit.Role is Role.Warrior or Role.Vehicle or Role.Vessel && unit.Army is not ("nato" or "soviet") ? 10 : 0)
        + (unit.Paves ? 10 : 0) + (unit.Joins > 0 ? 8 : 0) + (unit.Swims > 0 || unit.Stilts ? 6 : 0)
        + (unit.Foils ? 6 : 0) + (unit.Settles > 0 ? 8 : 0) + (unit.Mover == Mover.Ship && unit.Aura != null ? 15 : 0) + (unit.Breaks >= 0 ? 20 : 0) + (unit.Boats >= 0 ? 20 : 0) + AirTrick(unit);

    /// <summary>For the match tool: what it thinks of each unit now.</summary>
    internal IEnumerable<(string Id, int Worth)> JudgeUnits()
    {
        Consider();
        foreach (UnitType type in _world.Types.All) if (!type.IsBuilding && type.Damage > 0 && type.Tab != Tab.None && _match.IsFor(_player, type.Index)) yield return (type.Id, Worth(type));
    }

    /// <summary>What is left of its losses because of what it can do besides shooting.</summary>
    private static long Spared(UnitType unit, UnitType enemy, Weapon? theirs, long loss)
    {
        if (unit.Stealth > 0) loss = loss * 7 / 10;
        if (unit.Foils && theirs?.Flight == Flight.Torpedo) loss = loss * 4 / 10; // it is hit only while it lies still
        if (unit.Buried > 0) loss = loss * (100 + unit.Buried) / 200;
        if (unit.Joins > 0 && theirs is { IsDirect: true }) loss = loss * (100 - unit.Joint) / 100;
        if (unit.Still > 0) loss = loss * 6 / 10;
        if (unit.Low) loss = loss * 7 / 10;
        if (unit.Dodges > 0 && theirs is { IsDirect: false } or { CanBeStopped: true }) loss = loss * (100 - unit.Dodges) / 100;
        if (unit.Shield > 0 && unit.Jet) loss = loss * 7 / 10;
        if (unit.Screen > 0 && theirs is { IsDirect: true }) loss = loss * (100 - unit.Screens / 2) / 100;
        if (unit.Stout && enemy.Crushes) loss /= 2;     // Rate counts what drives over soldiers twice
        if (unit.Ability is { Use: AbilityUse.Burst, Taken: < 100 } dash) loss = loss * (100 - (100 - dash.Taken) * dash.Lasts / Math.Max(1, dash.Rest)) / 100;
        return loss;
    }

    /// <summary>
    /// How many it wants of a type without a weapon that helps those who have one. The larger the army, the more there is
    /// to help; and who takes over needs enemies that are worth it.
    /// </summary>
    private int HelpersWanted(UnitType unit)
    {
        if (_level == BotLevel.Easy || _world.Tick < _nextHelper) return 0;
        int least = unit.Tends > 0 ? 10 : _level >= BotLevel.Hard ? 12 : 16;
        if (Me.Supply < least || (_taste + unit.Index * 7) % 10 < 3) return 0; // not every commander likes each of them
        // Who repairs others has something to do as soon as there are a few machines.
        if (unit.Tends > 0) return _mine.Where(i => _world.Kind[i] is Mover.Land or Mover.Hover).Sum(i => _world.TypeOf(i).Cost) / 5000;
        // A magnet needs something dear that sticks to it, and friends who hit it then.
        if (unit.Pulls)
        {
            int iron = 0;
            foreach (UnitType enemy in _world.Types.All) if (enemy is { Mover: Mover.Land or Mover.Hover or Mover.Ship, Single: false } && enemy.Cost * 10 >= unit.Cost * 8) iron += _expects[enemy.Index];
            return Math.Min(2, iron / 4000);
        }
        if (unit.Charms > 0)
        {
            int prey = 0;
            foreach (UnitType enemy in _world.Types.All) if (enemy.Cost >= unit.Cost * 2 / 3 && World.IsCharmable(unit, enemy)) prey += _expects[enemy.Index];
            return Math.Min(2, prey / 4000);
        }
        return Me.Supply > 3 * least ? 2 : 1;
    }

    /// <summary>The army that is out, or its middle at home.</summary>
    private int ArmyPlace()
    {
        int[] away = [.. _mine.Where(i => _role[i] == Post.Attacker && _world.Kind[i] != Mover.Ship)];
        return away.Length == 0 ? _world.Map.Front(_start) : Map.CellAt((int)away.Average(i => (long)_world.X[i]), (int)away.Average(i => (long)_world.Y[i]));
    }

    private const int DigParty = 2;

    /// <summary>Who digs comes up beside something dear that nobody guards, while the way there is dry.</summary>
    private void SendDiggers()
    {
        if (_level == BotLevel.Easy) return;
        foreach (int i in _mine)
            // It is over: they go on with the army.
            if (_role[i] == Post.Digger && _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && !_world.IsBelow(i) && _world.Tick - _sentAt[i] > 6 * Second) (_role[i], _sentAt[i]) = (Post.Army, _world.Tick);
        int[] ready = [.. _mine.Where(i => _role[i] == Post.Army && _world.TypeOf(i) is { Crosses: Crossing.Dig, Damage: > 0 } && _world.Aim[i] < 0 && !_world.IsBelow(i) && _world.Health[i] > _world.TypeOf(i).Health * 60)];
        if (ready.Length < DigParty) return;
        int best = -1, from = _world.CellOf(ready[0]);
        long most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            UnitType type = _world.TypeOf(enemy);
            if (!type.IsBuilding || type.Damage > 0 || type.OnWater || Guarded(at) || _many && _world.Player[enemy] != _rival) continue;
            long worth = type.Cost * (type.OnVent ? 3L : type.IsCore ? 2 : 1) * 1000 / (100 + Numbers.Sqrt(Far(from, at)) / 1000);
            if (worth <= most) continue;
            int beside = _world.Map.CellAt(_world.Map.CentreX(at) + Math.Sign(_world.Map.CentreX(from) - _world.Map.CentreX(at)) * (type.Reach + 9000), _world.Map.CentreY(at) + Math.Sign(_world.Map.CentreY(from) - _world.Map.CentreY(at)) * (type.Reach + 5000));
            if (_world.DigEnd(ready[0], beside) is not (>= 0 and var end) || Far(end, at) > 30_000L * 30_000 + (long)type.Reach * type.Reach) continue;
            (most, best) = (worth, end);
        }
        if (best < 0) return;
        foreach (int i in ready) (_role[i], _sentAt[i], _way[i]) = (Post.Digger, _world.Tick, best);
        Give(OrderKind.Move, best, ready);
    }

    /// <summary>Somebody leads one of its units: everybody near goes for him before all others, for then it is free.</summary>
    private void FreeCharmed()
    {
        if (_level == BotLevel.Easy) return;
        for (int i = 0; i < _world.Count; i++)
            if (_world.Alive[i] && _world.IsCharmed(i) && _world.NativeOf(i) == _player && _world.CharmerOf(i) is >= 0 and var by && View.CanSee(by)) Catch(by, 90_000, 6, attackers: true);
    }

    /// <summary>The nearest units that can hurt somebody go for him.</summary>
    private void Catch(int foe, int reach, int most, bool attackers)
    {
        int at = _world.CellOf(foe);
        int[] guards = [.. _mine.Where(i => (attackers || _role[i] != Post.Attacker) && _world.Types.Blow(_world.Type[i], _world.Type[foe]) > 0 && !_world.TypeOf(i).Jet && MayGo(i, at) && Far(_world.CellOf(i), at) < (long)reach * reach && _world.TargetOf(i) != foe)
            .OrderBy(i => Numbers.Sqrt(Far(_world.CellOf(i), at)) / Math.Max(1, _world.SpeedOf(i))).Take(most)];
        if (guards.Length == 0) return;
        foreach (int i in guards) _sentAt[i] = _world.Tick;
        _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(foe), [.. guards.Select(_world.IdOf)], Cautious: true));
    }
}
