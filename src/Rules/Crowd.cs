namespace TidebreakWars.Rules;

/// <summary>The stage 1 speed test: a crowd of units and stand-in players that keep sending squads around the map.</summary>
public sealed class Crowd
{
    private const int SquadSize = 10;
    public readonly World World;
    public int OrdersGiven { get; private set; }
    private readonly int[] _timer;

    public Crowd(int units, ulong seed)
    {
        units = units / SquadSize * SquadSize;
        World = new World(seed, units, WorldSettings.Crowd);
        int tank = World.Types.Find("halberd"), skiff = World.Types.Find("skiff-lancer"), ship = World.Types.Find("lamplighter");
        for (int i = 0; i < units; i++)
        {
            int squad = i / SquadSize, type = (squad / 2 % 5) switch { 3 => skiff, 4 => ship, _ => tank };
            World.Add(type, (byte)(squad % 2), Map.Home(squad % 2, World.Types[type].Mover));
        }
        _timer = new int[units / SquadSize];
        for (int s = 0; s < _timer.Length; s++) _timer[s] = 1 + World.Random(200);
    }

    public void Step()
    {
        for (int squad = 0; squad < _timer.Length; squad++)
        {
            if (--_timer[squad] > 0) continue;
            _timer[squad] = 800 + World.Random(1000);
            int first = squad * SquadSize, target = -1;
            Mover kind = World.Kind[first];
            byte team = World.Team[first];
            int type = World.Type[first], speed = World.TypeOf(first).Speed;
            int region = World.Map.Region(kind, World.CellOf(first));
            for (int tries = 0; tries < 50 && target < 0; tries++)
            {
                int cell = World.Random(Map.Cells);
                if (World.Map.Region(kind, cell) != region || !World.Map.CanPark(kind, cell) || World.Map.IsClosed(kind, cell, World.Tick)) continue;
                long dx = Map.CentreX(cell) - World.X[first], dy = Map.CentreY(cell) - World.Y[first];
                int trip = Numbers.Sqrt(dx * dx + dy * dy) * 3 / 2 / speed;
                // A sensible player does not send units to ground that floods before they can use it and leave.
                if (!World.IsTrap(team, type, cell, World.Tick) && (World.Map.NeverCloses(kind, cell) ||
                    World.Map.UntilClosed(kind, cell, World.Tick) > trip + World.Map.RetreatTime(team, kind, speed, cell) * 2 + 800)) target = cell;
            }
            if (target < 0) continue;
            int[] units = [.. Enumerable.Range(first, SquadSize)];
            OrdersGiven += SquadSize;
            World.Give(new Command(team, OrderKind.Move, target, -1, units, Cautious: true));
        }
        World.Step();
    }
}
