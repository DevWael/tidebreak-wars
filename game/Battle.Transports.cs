using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Transports: a right click on one loads, the key X or the button lets everybody out. The same as soldiers and houses.
public partial class Battle
{
    /// <summary>Of the selected units those who fit into a transport of the player.</summary>
    private int[] Boarding(int transport)
    {
        if (transport < 0 || !Now.Alive[transport] || Now.Player[transport] != Player || Match.World.Types[Now.Type[transport]] is not { Seats: > 0 } type) return [];
        int[] units = [.. Selected.Where(i => i != transport && Now.Alive[i] && !Now.Charms.Any(c => c.Unit == i && c.Done) && World.SeatsFor(type, Match.World.Types[Now.Type[i]]) > 0).Order()];
        // Engineers alone repair it first.
        return Now.Health[transport] < 0.999f && units.All(i => Match.World.Types[Now.Type[i]].Repairs) ? [] : units;
    }

    /// <summary>The places of a transport that nobody has, or is on his way to.</summary>
    public int RoomIn(int transport) => Match.World.Types[Now.Type[transport]].Seats - Now.Cargo[transport] - Now.Coming[transport];

    /// <summary>What a right-click on a transport would do, for the line beside the mouse.</summary>
    public (string Text, bool Can)? BoardAdvice()
    {
        if (Pending != null || HoverUnit < 0 || Boarding(HoverUnit) is not { Length: > 0 } units) return null;
        UnitType type = Match.World.Types[Now.Type[HoverUnit]];
        // Those who are on their way have their places already.
        int room = RoomIn(HoverUnit) + units.Where(i => Now.Boards[i] == HoverUnit).Sum(i => World.SeatsFor(type, Match.World.Types[Now.Type[i]]));
        return units.All(i => World.SeatsFor(type, Match.World.Types[Now.Type[i]]) > room) ? (T("Full", "house"), false) : (T($"Go in: room for {room}"), true);
    }

    private bool OrderToTransport(int transport, bool queue)
    {
        int[] units = Boarding(transport);
        if (units.Length == 0) return false;
        UnitType type = Match.World.Types[Now.Type[transport]];
        if (!queue && !Planning && units.All(i => World.SeatsFor(type, Match.World.Types[Now.Type[i]]) > type.Seats - Now.Cargo[transport])) { _sounds.Play("deny"); return true; }
        Submit(new Command(Player, OrderKind.Enter, CellAt(Now.Place[transport]), transport, units, Queue: queue || Planning));
        Mark(Now.Place[transport], new Color("8ff0a8"));
        return true;
    }

    /// <summary>Whether the button says "Out": somebody selected is in a house, or has somebody inside.</summary>
    public bool AnyoneInside => Selected.Any(i => Now.Within[i] >= 0 || Now.Cargo[i] > 0);

    /// <summary>Everybody comes out of the houses and the transports that are selected. False when nobody is inside.</summary>
    private bool ComeOut(bool later)
    {
        int[] men = later ? [] : [.. Selected.Where(i => Now.Within[i] >= 0).Order()];
        // Behind other orders it can also be for those who get in before.
        bool queue = later || Planning;
        int[] ships = [.. Selected.Where(i => queue ? Match.World.Types[Now.Type[i]].Seats > 0 : Now.Cargo[i] > 0).Order()];
        if (men.Length > 0) Submit(new Command(Player, OrderKind.Leave, -1, -1, men));
        if (ships.Length > 0) Submit(new Command(Player, OrderKind.Leave, -1, -1, ships, Queue: queue));
        return men.Length + ships.Length > 0;
    }

    private void ReactToTransport(Event happened, Vector3 place)
    {
        if (happened.Other < 0 || !Now.Alive[happened.Other]) return;
        _boarded[happened.Other] = _clock;
        if (Now.Team[happened.Other] == Side) _sounds.PlayAt("lock", Now.Place[happened.Other], softer: 9);
    }

    private readonly double[] _boarded = [.. Enumerable.Repeat(-10.0, Snapshot.Capacity)];
    /// <summary>When somebody last got in or out: the sign jumps.</summary>
    public double BoardedAt(int transport) => _boarded[transport];
}
