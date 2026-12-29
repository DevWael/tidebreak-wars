namespace TidebreakWars.Rules;

// The aircraft of the big arsenal, as the computer sees them. As everywhere it asks what a type can do and never which it is:
// who starts from a field, bombs and comes back; who circles over a place; who carries small ones; who lifts vehicles; and how
// much of the anti-air on the way each of them has to fear.
public sealed partial class Builder
{
    private bool[]? _possible;                      // for each type: whether an enemy of this match could build it

    /// <summary>Whether it could meet a type at all. What only a country has that is not here is nothing to prepare for.</summary>
    private bool CouldMeet(UnitType type)
    {
        if (_possible == null)
        {
            _possible = new bool[_world.Types.Count];
            foreach (UnitType any in _world.Types.All)
                for (int p = 0; p < _match.Players.Length; p++) if (_match.Setup.Players[p].Side != _side && _match.IsFor(p, any.Index)) _possible[any.Index] = true;
        }
        return _possible[type.Index];
    }

    /// <summary>It starts from a field with something for the ground on board, and comes back for more.</summary>
    private static bool Strikes(UnitType type) => type is { Jet: true, NeedsPad: true, Damage: > 0 } && type.Role != Role.Fighter && type.Prefers[(int)Armour.Heavy] > 0;

    /// <summary>It stays over a place and fires at what is below.</summary>
    private static bool Rounds(UnitType type) => type is { Circles: > 0, Damage: > 0 };

    /// <summary>What part of the anti-air on its way counts for it, in percent: who is too fast, too low or not heard gets through more often.</summary>
    private static int Daring(UnitType type) => (100 - type.Dodges * 8 / 10) * (type.Glides > 0 ? 45 : 100) / 100 * (type.Low ? 60 : 100) / 100;

    /// <summary>What a type does besides its own guns, in the measure of Rate: its small ones shoot too, and who is carried away is lost.</summary>
    private long Besides(UnitType from, UnitType to)
    {
        long more = 0;
        if (from.Brood >= 0) { UnitType young = _world.Types[from.Brood]; more += Rate(young, to) * young.Cost * from.BroodSize / from.Cost; }
        if (from.Lifts > 0 && World.IsLiftable(from, to)) more += 900L * to.Cost / from.Cost;
        return more;
    }

    /// <summary>What no duel shows about an aircraft, in percent.</summary>
    private static int AirTrick(UnitType unit) => (unit.Pops ? 8 : 0) + (unit.GroundedId != "" ? 8 : 0) + (unit.Photo > 0 ? 10 : 0) + (unit.Role == Role.Flyer && unit.Army is not ("nato" or "soviet") ? 10 : 0);

    /// <summary>Those that circle go over what is worth most and is not guarded, and come home before they fall.</summary>
    private void SendRounds()
    {
        foreach (int i in _mine)
        {
            UnitType type = _world.TypeOf(i);
            if (!Rounds(type) || _world.Tick - _sentAt[i] < 6 * Second) continue;
            int health = _world.Health[i] / type.Health;
            if (_role[i] == Post.Attacker && health < (_level == BotLevel.Easy ? 25 : 45))
            {
                (_role[i], _sentAt[i], _way[i]) = (Post.Army, _world.Tick, -1);
                Give(OrderKind.Retreat, Base, [i]);
                continue;
            }
            if (_role[i] == Post.Army && health < 85) continue;
            int from = _world.CellOf(i), best = -1;
            long most = 0;
            foreach ((int enemy, int at) in Enemies())
            {
                UnitType prey = _world.TypeOf(enemy);
                if (_world.Types.Blow(type.Index, prey.Index) == 0 || !prey.IsBuilding && !View.CanSee(enemy)) continue;
                if (_many && _world.Player[enemy] != _rival && Far(at, Base) > 300_000L * 300_000 || IsTooRough(i, at, away: _role[i] == Post.Attacker) || IsTooDark(i, enemy, at)) continue;
                long gain = WorthAround(type, at) * LeftInAir(i, at) / 100 * LeftInDark(i, enemy, at) / 100;
                // The guns on the way only make it less, and to look at them all is most of the work: not for a place that would lose without them.
                if ((gain + (Far(at, Base) < 110_000L * 110_000 ? 1500 : 0)) * (_way[i] == at ? 5 : 4) / 4 <= most) continue;
                long worth = gain - Flak(from, at) * 2L * Daring(type) / 100 - Numbers.Sqrt(Far(from, at)) / 1000;
                // Something at its door comes before all else.
                if (Far(at, Base) < 110_000L * 110_000) worth += 1500;
                if (_way[i] == at) worth = worth * 5 / 4;
                if (worth > most) (most, best) = (worth, at);
            }
            if (best < 0 || best == _way[i] && _world.Order[i] == OrderKind.None) { if (best < 0 && _role[i] == Post.Attacker) { _role[i] = Post.Army; _way[i] = -1; Give(OrderKind.Move, Base, [i]); _sentAt[i] = _world.Tick; } continue; }
            if (best == _way[i]) continue;
            (_role[i], _way[i], _sentAt[i]) = (Post.Attacker, best, _world.Tick);
            Give(OrderKind.AttackMove, best, [i]);
        }
        _circled.Clear();
    }
}
