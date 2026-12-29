using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>What is marked on the line of a replay.</summary>
public enum HighlightKind : byte { FirstFight, MainLost, Strike, PlayerOut, TeamOut }

/// <summary>An important moment of a match.</summary>
/// <param name="Tick">The tick after which it was there.</param>
/// <param name="Player">Who began the fight, lost his main building, struck or is out. With TeamOut it is the side.</param>
/// <param name="What">FirstFight: whom he shot at. Strike: the building it came from, as a number in the catalogue. Otherwise -1.</param>
/// <param name="X">The place, in mm.</param>
public readonly record struct Highlight(int Tick, HighlightKind Kind, int Player, int What, int X, int Y);

/// <summary>
/// Writes down for a replay what the orders alone do not say: the important moments, and a fingerprint for each minute, so
/// that a replay can prove that it is the same match. It only reads. It is kept in saves with the rest of the screen.
/// </summary>
public sealed class Chronicle
{
    public const int Minute = 60 * Tide.TicksPerSecond;
    /// <summary>In the order in which they came.</summary>
    public List<Highlight> Highlights = [];
    /// <summary>The fingerprint at minute 0, 1, 2 and so on, before the orders of that tick.</summary>
    public List<ulong> Prints = [];
    private bool _fought;

    /// <summary>What it knew at a tick, for a match that goes on from there in another way.</summary>
    public Chronicle Until(int tick) => new() { Highlights = [.. Highlights.Where(h => h.Tick <= tick)], Prints = [.. Prints.Take(tick / Minute + 1)], _fought = Highlights.Exists(h => h.Kind == HighlightKind.FirstFight && h.Tick <= tick) };

    /// <summary>To be called at the start and after every tick, before anybody gives an order for the next one: some orders change the match at once.</summary>
    public void Print(Match match)
    {
        if (match.World.Tick % Minute == 0 && match.World.Tick / Minute == Prints.Count) Prints.Add(match.Fingerprint());
    }

    /// <summary>To be called after every tick, before its events are cleared.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        if (Highlights.Count > 0 && Highlights[^1].Tick == world.Tick) return; // seen already
        _fought |= Highlights.Exists(h => h.Kind == HighlightKind.FirstFight); // it came over the network, and that brings only the lists
        foreach (Event happened in world.Events)
            switch (happened.Kind)
            {
                case EventKind.Shot or EventKind.Miss when !_fought && happened.Other >= 0 && world.Team[happened.Unit] != world.Team[happened.Other] && !world.TypeOf(happened.Unit).IsOfPlace && !world.TypeOf(happened.Other).IsOfPlace:
                    _fought = true;
                    Add(HighlightKind.FirstFight, world.Player[happened.Unit], world.Player[happened.Other], world.X[happened.Other], world.Y[happened.Other]);
                    break;
                case EventKind.CommandLost:
                    (int x, int y) = LostMain(match, happened.Unit);
                    Add(HighlightKind.MainLost, happened.Unit, -1, x, y);
                    break;
                case EventKind.Launched: Add(HighlightKind.Strike, happened.Unit, happened.Other, happened.X, happened.Y); break;
                case EventKind.PlayerOut or EventKind.SideOut:
                    int home = world.Map.Home(world.StartOf(happened.Kind == EventKind.PlayerOut ? happened.Unit : Array.FindIndex(match.Setup.Players, p => p.Side == happened.Unit)), Mover.Land);
                    Add(happened.Kind == EventKind.PlayerOut ? HighlightKind.PlayerOut : HighlightKind.TeamOut, happened.Unit, -1, world.Map.CentreX(home), world.Map.CentreY(home));
                    break;
            }

        void Add(HighlightKind kind, int player, int what, int x, int y) => Highlights.Add(new Highlight(world.Tick, kind, player, what, x, y));
    }

    // The place of a lost building is not used again for ten seconds, so it still says where it stood.
    private static (int, int) LostMain(Match match, int player)
    {
        World world = match.World;
        foreach (Event happened in world.Events)
            if (happened.Kind is EventKind.Destroyed or EventKind.Captured or EventKind.Sold && world.Player[happened.Unit] == player && world.TypeOf(happened.Unit).Role == Role.Command) return (world.X[happened.Unit], world.Y[happened.Unit]);
        int home = world.Map.Home(world.StartOf(player), Mover.Land);
        return (world.Map.CentreX(home), world.Map.CentreY(home));
    }
}
