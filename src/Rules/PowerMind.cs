namespace TidebreakWars.Rules;

/// <summary>
/// How the computer deals with weapons of mass destruction: when it can afford one, where it strikes, and how it gets its
/// units out of a target area. It knows what its side has seen, and what everybody is told. The rest is in Builder.
/// </summary>
public sealed class PowerMind
{
    /// <param name="Reaction">Ticks between two looks.</param>
    /// <param name="From">The tick from which it thinks of building one.</param>
    /// <param name="Rest">Ticks it lets go by when it could strike: a slower commander.</param>
    /// <param name="Extractors">How many it wants to have first.</param>
    private sealed record Habits(int Reaction, int From, int Rest, int Extractors);

    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private static Habits Of(BotLevel level) => level switch
    {
        BotLevel.Easy => new(4 * Second, 13 * Minute, 60 * Second, 2),
        BotLevel.Medium => new(2 * Second, 9 * Minute, 15 * Second, 3),
        BotLevel.Hard => new(1 * Second, 7 * Minute, 4 * Second, 3),
        _ => new(1 * Second, 7 * Minute, 2 * Second, 4),
    };

    private const int Margin = 6000;            // mm beyond the edge of a target area where units are safe
    private const int Army = 18;                // supply that guards the base while it saves
    private const int Enough = 2500;            // brine-fire that a strike should destroy
    private const int Patience = 2 * Minute;    // then a smaller target will do

    private readonly Match _match;
    private readonly World _world;
    private readonly byte _player, _side;
    private readonly Habits _habits;
    private Random64 _dice;
    private int _next, _ready = -1;

    public PowerMind(Match match, byte player, BotLevel level, ulong seed)
    {
        (_match, _world, _player, _side, _habits) = (match, match.World, player, match.Setup.Players[player].Side, Of(level));
        _dice = new Random64(seed * 53 + player + 1);
        _next = 30 + _dice.Next(20);
    }

    private PlayerState Me => _match.Players[_player];
    private TeamView View => _world.Views[_side];

    public void Think()
    {
        if (_world.Tick < _next || Me.Out) return;
        _next = _world.Tick + _habits.Reaction;
        Evacuate();
        Strike();
        Order();
    }

    // ---- Building one ----

    private void Order()
    {
        if (_world.Tick < _habits.From || Me.Queue.Any(j => Power.Of(_world.Types[j.Type]) != null) || _match.PowersOf(_player).Any()) return;
        int extractors = 0;
        for (int i = 0; i < _world.Count; i++) if (_world.Alive[i] && _world.Player[i] == _player && _world.TypeOf(i).OnVent) extractors++;
        if (extractors < _habits.Extractors) return;
        int[] choices = [.. Power.All.Select(p => _world.Types.Find(p.Id)).Where(t => _match.WhyNot(_player, t) == Lack.None)];
        if (choices.Length == 0) return;
        int type = choices[_dice.Next(choices.Length)], price = _match.PriceOf(_player, type);
        // It takes the income of a minute or two, so there must be an army that holds out that long.
        if (Me.Money < price / 6 || Me.Income < 1500 || Me.Supply < Army) return;
        if (Me.PowerMade - Me.PowerUsed + _world.Types[type].Power < 0)
        {
            int plant = Plant();
            if (plant >= 0 && Me.Queue.All(j => j.Type != plant)) Build(plant);
            return;
        }
        Build(type);
    }

    /// <summary>The cheapest building that makes power, or -1.</summary>
    private int Plant()
    {
        int best = -1;
        foreach (UnitType type in _world.Types.All)
            if (type.IsBuilding && type.Power > 0 && _match.WhyNot(_player, type.Index) == Lack.None && (best < 0 || type.Cost < _world.Types[best].Cost)) best = type.Index;
        return best;
    }

    private void Build(int type) => _match.Give(new Command(_player, OrderKind.Build, -1, -1, [_match.MakerFor(_player, type)], Type: type));

    // ---- Striking ----

    private void Strike()
    {
        if (_match.Countdown(_player) != 0 || _match.IsHeld(_player)) { _ready = -1; return; }
        if (_ready < 0) _ready = _world.Tick + _habits.Rest + _dice.Next(1 + _habits.Rest / 2);
        if (_world.Tick < _ready) return;
        int bestCell = -1, bestType = -1;
        long most = _world.Tick - _ready > Patience ? Enough / 4 : Enough;
        foreach (int building in _match.PowersOf(_player))
        {
            Power power = Power.Of(_world.TypeOf(building))!;
            foreach (int cell in Targets())
            {
                long worth = Worth(power, cell);
                if (worth > most) (most, bestCell, bestType) = (worth, cell, _world.Type[building]);
            }
        }
        if (bestCell >= 0) _match.Give(new Command(_player, OrderKind.Strike, bestCell, -1, [], Type: bestType));
    }

    /// <summary>The enemies it sees, and the buildings it remembers.</summary>
    private IEnumerable<(int Unit, int X, int Y)> Known()
    {
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == _side) continue;
            if (View.CanSee(i)) yield return (i, _world.X[i], _world.Y[i]);
            else if (View.Remembers(i) && _world.TypeOf(i).IsBuilding) yield return (i, View.LastSeen(i).X, View.LastSeen(i).Y);
        }
    }

    /// <summary>Places worth a thought: each building it knows, and the middle between any two that stand near each other.</summary>
    private IEnumerable<int> Targets()
    {
        (int Unit, int X, int Y)[] known = [.. Known().Where(k => _world.TypeOf(k.Unit).IsBuilding)];
        for (int a = 0; a < known.Length; a++)
            for (int b = a; b < known.Length; b++)
                if (Math.Abs((long)known[a].X - known[b].X) < 70_000 && Math.Abs((long)known[a].Y - known[b].Y) < 70_000) yield return Map.CellAt((known[a].X + known[b].X) / 2, (known[a].Y + known[b].Y) / 2);
    }

    /// <summary>What a strike there would destroy, in brine-fire, as far as this side knows. Own losses count double.</summary>
    private long Worth(Power power, int cell)
    {
        long sum = 0;
        int x = Map.CentreX(cell), y = Map.CentreY(cell);
        foreach ((int unit, int ux, int uy) in Known()) sum += Loss(unit, ux, uy) * (_world.TypeOf(unit).IsBuilding ? 100 : 40) / 100; // units run away
        for (int i = 0; i < _world.Count; i++) if (_world.Alive[i] && _world.Team[i] == _side) sum -= 2 * Loss(i, _world.X[i], _world.Y[i]) * (_world.TypeOf(i).IsBuilding ? 100 : 40) / 100;
        return sum;

        long Loss(int unit, int ux, int uy)
        {
            UnitType type = _world.TypeOf(unit);
            long dx = Math.Max(0, Math.Abs((long)ux - x) - type.Wide * Map.CellSize / 2), dy = Math.Max(0, Math.Abs((long)uy - y) - type.Deep * Map.CellSize / 2);
            if (dx > power.Outer || dy > power.Outer) return 0;
            int harm = power.HarmAt(Numbers.Sqrt(dx * dx + dy * dy), type.IsBuilding);
            return harm == 0 ? 0 : (long)type.Cost * Math.Min(harm, type.Health) / type.Health;
        }
    }

    // ---- Getting away ----

    /// <summary>Everybody hears the siren and sees the red area. Units inside go straight out, the shortest way that is open.</summary>
    private void Evacuate()
    {
        foreach (Strike strike in _match.Strikes)
        {
            if (strike.Done > 0) continue;
            (int x, int y) = strike.Places[0];
            int safe = strike.Power.Outer + Margin;
            for (int i = 0; i < _world.Count; i++)
            {
                if (!_world.Alive[i] || _world.Player[i] != _player || _world.Kind[i] == Mover.Fixed || _world.DistanceTo(i, x, y) >= safe) continue;
                if (_world.Order[i] == OrderKind.Move && _world.GoalOf(i) is >= 0 and var goal && Far(goal, x, y) >= safe - 2000) continue; // on its way
                int way = WayOut(i, x, y, safe + 4000);
                if (way >= 0) _match.Give(new Command(_player, OrderKind.Move, way, -1, [_world.IdOf(i)]));
            }
        }
    }

    private static int Far(int cell, int x, int y)
    {
        long dx = Map.CentreX(cell) - x, dy = Map.CentreY(cell) - y;
        return Numbers.Sqrt(dx * dx + dy * dy);
    }

    // The sixteen directions, 1000 long.
    private static readonly (int X, int Y)[] _ways = [(1000, 0), (924, 383), (707, 707), (383, 924), (0, 1000), (-383, 924), (-707, 707), (-924, 383), (-1000, 0), (-924, -383), (-707, -707), (-383, -924), (0, -1000), (383, -924), (707, -707), (924, -383)];

    private int WayOut(int unit, int x, int y, int reach)
    {
        Mover mover = _world.Kind[unit];
        int here = _world.CellOf(unit), best = -1;
        long nearest = long.MaxValue;
        foreach ((int wx, int wy) in _ways)
        {
            long gx = x + (long)wx * reach / 1000, gy = y + (long)wy * reach / 1000;
            if (gx < 4000 || gy < 4000 || gx >= Map.Width * Map.CellSize - 4000 || gy >= Map.Height * Map.CellSize - 4000) continue;
            int cell = Map.CellAt((int)gx, (int)gy);
            if (_world.Map.IsClosed(mover, cell, _world.Tick) || _world.Map.Region(mover, cell) != _world.Map.Region(mover, here) || !_world.Map.CanPark(mover, cell)) continue;
            long far = World.DistanceTo(here, cell);
            if (far < nearest) (nearest, best) = (far, cell);
        }
        return best;
    }
}
