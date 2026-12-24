namespace TidebreakWars.Rules;

/// <summary>One thing a player has ordered to be made.</summary>
/// <param name="Type">What it will be, in the catalogue.</param>
/// <param name="Maker">The id of the building that makes it.</param>
/// <param name="Paid">Brine-fire paid so far. A cancelled job gives it back.</param>
/// <param name="Ready">A building that is finished and waits for its place on the map.</param>
public readonly record struct Job(int Type, int Maker, int Paid = 0, bool Ready = false);

/// <summary>What a player has besides units.</summary>
public sealed class PlayerState(int money)
{
    /// <summary>Brine-fire.</summary>
    public int Money = money;
    /// <summary>Power is a capacity, not a store: what all buildings make and use together. Counted anew each tick.</summary>
    public int PowerMade, PowerUsed;
    public bool LowPower => PowerUsed > PowerMade;
    /// <summary>Everything that is ordered, the oldest first. Each maker works on the first job that has its id.</summary>
    public readonly List<Job> Queue = [];
}

// Bases: what players own besides units, and the orders to build. This is only the frame. Nothing makes money or works
// on the jobs yet, and nothing asks yet whether a building may make a thing or a place is near enough to a base.
public sealed partial class Match
{
    private readonly List<Command> _baseOrders = [];
    /// <summary>One for each player of the set-up.</summary>
    public readonly PlayerState[] Players;

    private static bool IsForBase(OrderKind kind) => kind is OrderKind.Build or OrderKind.Cancel or OrderKind.Place or OrderKind.Sell;

    /// <summary>Carries out the orders for bases. Those for units go to the world.</summary>
    private void RunBases()
    {
        foreach (Command order in _baseOrders) Obey(order);
        _baseOrders.Clear();
        foreach (PlayerState player in Players) player.PowerMade = player.PowerUsed = 0;
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.TypeOf(i).Power is not (var power and not 0)) continue;
            if (power > 0) Players[World.Player[i]].PowerMade += power; else Players[World.Player[i]].PowerUsed -= power;
        }
        // Nobody works for a building that is gone.
        foreach (PlayerState player in Players) player.Queue.RemoveAll(job => !job.Ready && World.SlotOf(job.Maker) < 0);
    }

    private void Obey(Command order)
    {
        if (order.Player >= Players.Length) return;
        PlayerState player = Players[order.Player];
        int[] buildings = [.. order.Units.Select(World.SlotOf).Where(i => i >= 0 && World.Player[i] == order.Player && World.TypeOf(i).IsBuilding)];
        bool known = order.Type >= 0 && order.Type < World.Types.Count;
        switch (order.Kind)
        {
            case OrderKind.Build when known:
                foreach (int maker in buildings) player.Queue.Add(new Job(order.Type, World.IdOf(maker)));
                break;
            case OrderKind.Cancel:
                // The newest one of this type goes first.
                foreach (int maker in buildings)
                {
                    int job = player.Queue.FindLastIndex(j => j.Type == order.Type && j.Maker == World.IdOf(maker));
                    if (job < 0) continue;
                    player.Money += player.Queue[job].Paid;
                    player.Queue.RemoveAt(job);
                }
                break;
            case OrderKind.Place when known && order.Cell is >= 0 and < Map.Cells:
                int ready = player.Queue.FindIndex(j => j.Type == order.Type && j.Ready);
                if (ready < 0 || !World.CanPlace(order.Type, order.Cell) || World.Add(order.Type, order.Player, order.Cell) < 0) break;
                player.Queue.RemoveAt(ready);
                break;
            case OrderKind.Sell:
                foreach (int i in buildings)
                {
                    if (!World.Alive[i]) continue; // named twice
                    player.Money += (int)((long)World.TypeOf(i).Cost * World.Health[i] / (World.TypeOf(i).Health * 200L)); // half the price of what is left of it
                    World.Remove(i);
                }
                break;
        }
    }
}
