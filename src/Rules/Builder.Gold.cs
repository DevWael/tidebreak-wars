namespace TidebreakWars.Rules;

// How the computers live from gold and oil: a refinery beside the nearest field, trucks for it, oil that earns out of the
// base. They keep an eye on their own trucks, and the better ones hunt those of others with what is fast. They know of a
// field, and of a truck, only what their side has seen.
public sealed partial class Builder
{
    /// <param name="Trucks">How many it wants for its first refinery. Each further one brings two more.</param>
    /// <param name="OilFrom">The tick from which it thinks of oil, when nothing else presses.</param>
    /// <param name="Oil">Oil refineries in each base.</param>
    /// <param name="Recalls">How long it goes for a truck that it has lost out of sight. 0: it does not hunt.</param>
    /// <param name="Party">So many go together at least.</param>
    private sealed record GoldHabits(int Trucks, int OilFrom, int Oil, int Recalls, int Party);

    private GoldHabits OnGold => _level switch
    {
        BotLevel.Easy => new(2, 12 * Minute, 1, 0, 0),
        BotLevel.Medium => new(Holds(Calm.Trucks) ? CalmTrucks : 3, 9 * Minute, 1, Holds(Calm.Hunts) ? 0 : 5 * Second, 4),
        BotLevel.Hard => new(4, 7 * Minute, 2, 40 * Second, 3),
        _ => new(5, 5 * Minute, 2, 90 * Second, 2),
    };

    private const long OfBase = 230_000L * 230_000;  // square mm: a field that belongs to a base
    private const int WorthARefinery = 3000;
    private readonly List<int> _trucks = [];        // its own. They work by themselves and are not part of its army

    private int OwnGold => _match.Own(_player, Role.GoldRefinery);
    private int OwnOil => _match.Own(_player, Role.OilRefinery);

    /// <summary>Whether it earns something that does not come from a vent.</summary>
    private bool EarnsWithoutVent => _match.HasGold && (Count(OwnOil) > 0 || Count(OwnGold) > 0 && _trucks.Count > 0);

    /// <summary>What leads back to money when nothing earns any more: refineries, a truck, and what makes trucks.</summary>
    private bool HelpsToEarn(int type) => _match.HasGold && (_world.Types[type].Role is Role.GoldRefinery or Role.GoldTruck or Role.OilRefinery || type == _hangar && Count(_hangar) == 0);

    /// <summary>
    /// Next to nothing earns any more, but a truck or a refinery would: then everything goes into that. What it has begun and cannot
    /// pay it calls off, because the little that a base earns, shared among five things, finishes none of them.
    /// </summary>
    /// <returns>Whether it makes nothing else now.</returns>
    private bool EarnsAgain()
    {
        // Who lives from gold alone is as good as ruined with one or two trucks, but then he fights off an attack first.
        bool few = !Ruined && _world.Tick > 3 * Minute && Count(_extractor) == 0 && Count(OwnOil) == 0 && _trucks.Count < 3 && !IsPressed;
        if (!_match.HasGold || !Ruined && !few || _level == BotLevel.Easy) return false;
        bool truck = Count(OwnGold) > 0 && Count(_hangar) > 0 && _trucks.Count < Math.Min(few ? 3 : 1, WantedTrucks());
        if (!truck && (few || !Me.Queue.Any(j => HelpsToEarn(j.Type)))) return false;
        foreach (Job job in Me.Queue)
        {
            if (job.State != JobState.NoMoney || HelpsToEarn(job.Type) || job.Type == _extractor || job.Type == _plant || job.Type == _command) continue;
            _match.Give(new Command(_player, OrderKind.Cancel, -1, -1, [job.Maker], Type: job.Type));
            _busyAt[_world.SlotOf(job.Maker) is >= 0 and var maker ? maker : 0] = 0;
            return true;
        }
        int type = _match.Own(_player, Role.GoldTruck), factory = _match.MakerFor(_player, type);
        if (truck && Queued(type) == 0 && factory >= 0 && _match.WhyNot(_player, type) == Lack.None) _match.Give(new Command(_player, OrderKind.Build, -1, -1, [factory], Type: type));
        return true;
    }

    /// <summary>Then it lives from gold and oil, and wants more of both.</summary>
    private bool HasFewVents => Count(_extractor) < 2 && _level > BotLevel.Easy && _world.Tick > 3 * Minute;

    /// <summary>The field from which a base lives: the nearest one with enough in it, as far as it knows. Or -1.</summary>
    private int FieldOf(int home)
    {
        int best = -1;
        for (int f = 0; f < _match.Gold.Length; f++)
        {
            GoldField field = _match.Gold[f];
            if (!View.Knows(field.Cell) || field.Seen[_side] < (field.Size == GoldSize.Small ? 600 : WorthARefinery) || Far(field.Cell, home) > OfBase || Map.Region(Mover.Land, field.Cell) != Map.Region(Mover.Land, home)) continue;
            if (best < 0 || Far(field.Cell, home) < Far(_match.Gold[best].Cell, home)) best = f;
        }
        return best;
    }

    /// <summary>A base that could live from gold and has no refinery yet, the first one before the others. Or -1.</summary>
    private int BaseForGold()
    {
        int first = Base, gold = OwnGold;
        foreach (int home in Bases.Select(_world.CellOf).OrderBy(c => c == first ? 0 : 1).ThenBy(c => Far(c, first)).ThenBy(c => c))
            if (!_buildings.Any(b => _world.Type[b] == gold && Far(_world.CellOf(b), home) < 190_000L * 190_000) && FieldOf(home) >= 0 && !Guarded(home)) return home;
        return -1;
    }

    private int BaseForOil()
    {
        int oil = OwnOil, best = -1, least = HasFewVents ? OnGold.Oil + 4 : OnGold.Oil; // who has no vents lives from it
        foreach (int home in Bases.Where(b => !_world.IsFolding(b)).OrderBy(b => _world.Born[b]).ThenBy(b => b).Select(_world.CellOf))
        {
            int has = _buildings.Count(b => _world.Type[b] == oil && Bases.MinBy(h => Far(_world.CellOf(h), _world.CellOf(b))) is var near && _world.CellOf(near) == home);
            if (has < least && !Guarded(home)) (best, least) = (home, has);
        }
        return best;
    }

    /// <summary>The first refinery comes right behind the first extractor, or before it when there is no vent to have.</summary>
    private int FirstRefinery() => _match.HasGold && Count(_plant) > 0 && Count(OwnGold) + Queued(OwnGold) == 0 && (Count(_extractor) + Queued(_extractor) > 0 || !WantsExtractor())
        && _match.WhyNot(_player, OwnGold) == Lack.None && BaseForGold() >= 0 ? OwnGold : -1;

    /// <summary>One more refinery of either kind, or -1.</summary>
    private int NextEarner()
    {
        if (!_match.HasGold || Count(_hangar) == 0) return -1;
        // Who has no vent does not wait with the oil.
        if (Count(OwnGold) > 0 && Queued(OwnGold) == 0 && Me.Money > 1000 && _match.WhyNot(_player, OwnGold) == Lack.None && BaseForGold() >= 0) return OwnGold;
        bool poor = Count(_extractor) < 2 && _world.Tick > 3 * Minute;
        if ((_world.Tick > OnGold.OilFrom || poor) && Queued(OwnOil) == 0 && _match.WhyNot(_player, OwnOil) == Lack.None && BaseForOil() >= 0) return OwnOil;
        return -1;
    }

    /// <summary>Where it looks for a place: between a base and its field, or behind the base, where fire hurts least.</summary>
    private int PlaceForEarner(int type)
    {
        if (type == OwnGold && BaseForGold() is >= 0 and var home && FieldOf(home) is >= 0 and var f)
        {
            GoldField field = _match.Gold[f];
            long far = Math.Max(1, Numbers.Sqrt(Far(home, field.Cell))), way = Math.Clamp(far - field.Radius - 26_000, 0, 112_000 + 40_000);
            return Along(home, field.Cell, way, far);
        }
        if (type == OwnOil && BaseForOil() is >= 0 and var other && EnemyHome(other) is var enemy) return Along(other, enemy, -55_000, Math.Max(1, Numbers.Sqrt(Far(other, enemy))));
        return -1;
    }

    private int Along(int from, int to, long way, long far)
    {
        int x = (int)(from % Map.Width + (to % Map.Width - from % Map.Width) * way / far), y = (int)(from / Map.Width + (to / Map.Width - from / Map.Width) * way / far);
        return Math.Clamp(y, 4, Map.High - 5) * Map.Width + Math.Clamp(x, 4, Map.Wide - 5);
    }

    /// <summary>How many trucks have something to do: no more than there is gold for within reach.</summary>
    private int WantedTrucks()
    {
        int refineries = _match.HasGold ? Count(OwnGold) : 0;
        if (refineries == 0) return 0;
        long gold = 0;
        int home = Base;
        foreach (GoldField field in _match.Gold)
            if (View.Knows(field.Cell) && !Guarded(field.Cell) && _buildings.Any(b => _world.Type[b] == OwnGold && Far(_world.CellOf(b), field.Cell) < 420_000L * 420_000)) gold += field.Seen[_side];
        return (int)Math.Min(OnGold.Trucks + 2 * (refineries - 1) + (HasFewVents ? 3 : 0), gold / 1200);
    }

    // ---- Those of others ----

    /// <summary>The nearest truck of an enemy that it sees, or saw a moment ago, and that nobody guards. Or -1.</summary>
    private int TruckToHunt(int from)
    {
        int recalls = _match.HasGold ? OnGold.Recalls : 0, best = -1;
        if (recalls == 0) return -1;
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side || _world.TypeOf(i).Role != Role.GoldTruck || !View.HasMet(i) || View.SawFall(i)) continue;
            (int x, int y, _, int tick) = View.LastSeen(i);
            int at = Map.CellAt(x, y);
            if (_world.Tick - tick > recalls || Guarded(at) || _world.Player[i] != _rival && Far(from, at) > 400_000L * 400_000 || best >= 0 && Far(from, at) >= Far(from, best)) continue;
            best = at;
        }
        return best;
    }

    /// <summary>Who drives after its trucks is an intruder too, as far as its guards can be there in time.</summary>
    private bool IsAtTruck(int cell)
    {
        if (_level == BotLevel.Easy) return false;
        foreach (int truck in _trucks) if (Far(_world.CellOf(truck), cell) < 65_000L * 65_000 && Far(cell, Base) < 300_000L * 300_000) return true;
        return false;
    }
}
