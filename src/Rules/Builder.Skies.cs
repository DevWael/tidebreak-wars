namespace TidebreakWars.Rules;

// An answer to what flies. Which unit is good for its money says nothing about what an army lacks: a hundred good tanks are worth nothing
// against ten airships that none of them can hit. So it asks for each kind of aircraft that it has seen how much of it nobody can answer,
// and what can answer it comes before one more tank until that is little. Which units these are follows from the guns alone.
public sealed partial class Builder
{
    private readonly long[] _bare;                  // for each type of aircraft: what of it is seen and not answered yet, in brine-fire
    private const int Bearable = 1200;              // so much of it everybody lives with

    /// <summary>A look at the sky before it orders buildings: what it makes of it must not be older than what it has.</summary>
    private void CountSkies()
    {
        if (!Has(Thought.Skies)) return;
        Consider();
        if (_grows) CountQueue();
        FindBare();
    }

    /// <summary>Counts what flies against it and what it has against that, orders included.</summary>
    private void FindBare()
    {
        Array.Clear(_bare);
        if (!Has(Thought.Skies) || _aloft < Bearable) return;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || _world.Kind[i] != Mover.Air || !View.HasMet(i) || View.SawFall(i) || _world.TypeOf(i) is not { Damage: > 0, OneWay: false, Role: not (Role.Fighter or Role.Scout) } type) continue;
            if (_many && _world.Player[i] != _rival && _hurts[_world.Player[i]] == 0) continue;
            int age = View.CanSee(i) ? 0 : _world.Tick - View.LastSeen(i).Tick;
            _bare[type.Index] += type.Cost * (long)Math.Max(40, 100 - age / (3 * Second)) / 100;
        }
        foreach (UnitType own in _world.Types.All) if (!own.IsBuilding && _have[own.Index] > 0) Cover(own, _have[own.Index]);
        foreach (int i in _buildings) if (_world.TypeOf(i).Damage > 0 && !_world.NoPower[i]) Cover(_world.TypeOf(i), _world.TypeOf(i).Cost);
        foreach (Job job in Me.Queue) if (_world.Types[job.Type] is { IsBuilding: true, Damage: > 0 } type) Cover(type, type.Cost);
    }

    /// <summary>Takes from the open account what somebody new answers. Who can also shoot at the ground has other things to do, and what does not move is not always where it is needed.</summary>
    private void Cover(UnitType own, long worth)
    {
        if (own.Damage == 0 || !Has(Thought.Skies)) return;
        long all = 0, prey = 0;
        foreach (UnitType enemy in _world.Types.All)
        {
            if (_expects[enemy.Index] == 0 && _bare[enemy.Index] == 0 || _world.Types.GunFor(own.Index, enemy.Index) == null) continue;
            all += Math.Max(_expects[enemy.Index], _bare[enemy.Index]);
            prey += _bare[enemy.Index];
        }
        if (prey == 0) return;
        if (own.IsBuilding || own.Mover == Mover.Ship) worth /= 2;
        foreach (UnitType enemy in _world.Types.All)
            if (_bare[enemy.Index] is > 0 and var bare && AnswerTo(own, enemy) is > 0 and var good) _bare[enemy.Index] = Math.Max(0, bare - worth * bare / all * good / 50);
    }

    /// <summary>How well one does against another, in percent: 50 is an even fight for the same money.</summary>
    private long AnswerTo(UnitType own, UnitType enemy) => Rate(own, enemy) is > 0 and var gain ? gain * 100 / (gain + Math.Max(Rate(enemy, own), gain / 7) + 1) : 0;

    /// <summary>What flies against it and is not answered, as far as one more of a type would help. 0: enough of that.</summary>
    private long Bare(UnitType unit)
    {
        long sum = 0;
        foreach (UnitType enemy in _world.Types.All) if (_bare[enemy.Index] is > 0 and var bare) sum += bare * AnswerTo(unit, enemy) / 100;
        return sum;
    }

    /// <summary>How much a type is wanted because of what flies, from 0 to 900. It has to be made for that: who only can do it as well is judged like everybody.</summary>
    private int WantedInTheSky(UnitType unit)
    {
        if (unit.Role is not (Role.Flak or Role.Fighter) && !(unit is { Jet: true, Damage: > 0 } && unit.Prefers[(int)Armour.Air] > 0) || Bare(unit) < Bearable / 2) return 0;
        return (500 + 4 * Answers(unit)) * (Spreads ? 2 : 1);
    }

    /// <summary>How well a type answers all that flies and is not answered yet, in percent.</summary>
    private int Answers(UnitType unit)
    {
        long good = 0, all = 0;
        foreach (UnitType enemy in _world.Types.All) if (_bare[enemy.Index] is > 0 and var open) { all += open; good += open * AnswerTo(unit, enemy); }
        return all < Bearable ? 0 : (int)(good / all);
    }

    /// <summary>For the match tool: what of the enemy's aircraft is not answered, and what waits for ground.</summary>
    internal string Sky => $"open {_bare.Sum()}, power {Me.PowerMade - Me.PowerUsed}, pads {_world.FreePads(_player)}, waits for ground: {string.Join(" ", Me.Queue.Where(j => j.Ready).Select(j => _world.Types[j.Type].Id))}";

    /// <summary>Whether one more battery is wanted at home.</summary>
    private bool WantsFlak => _bare.Sum() > Bearable;

    /// <summary>How many defences it lets build at the same time.</summary>
    private int GunsAtOnce => Has(Thought.Skies) && Spreads && WantsFlak ? Math.Min(4, 1 + Wealth) : 1;

    /// <summary>
    /// How many fighters it keeps. With ordinary money two were the most, whether two airships came or twelve. A fighter hits nothing on the ground, so it follows what it has seen of them.
    /// </summary>
    private int FightersWanted => Math.Min(2, _aloft / WorthAFighter) is var few && Spreads ? Math.Max(few, _aloft / 9000) : Has(Thought.Hunts) ? Math.Max(few, Math.Min(MostFighters, _aloft / 4500)) : few;
    private const int MostFighters = 6;
}
