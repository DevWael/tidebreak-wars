using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>What the map of a war together asks about the others: who is here, where they point, and who gets which gift. docs/war-together.md</summary>
internal sealed class CoastFriends(Session session, Alliance war)
{
    public Session Session => session;
    public Alliance Alliance => war;
    public bool IsHost => session.IsHost;
    public int Me => session.Chair;
    public string HostName => session.Table?.Chairs[0].Name ?? "";

    /// <summary>The chairs of the persons, in the order in which they play.</summary>
    public int[] Here => session.Table is not { } table ? [] : [.. Enumerable.Range(0, table.Chairs.Length).Where(n => table.Chairs[n].Kind == ChairKind.Person)];
    /// <summary>The names of those who are still at the result of the last battle.</summary>
    public string[] Away => session.Table is not { } table ? [] : [.. table.Chairs.Where(c => c is { Kind: ChairKind.Person, Away: true }).Select(c => c.Name)];
    public Chair ChairOf(int chair) => session.Table!.Chairs[chair];
    public Color ColourOf(int chair) => Sides.Shade(ChairOf(chair).Colour);

    /// <summary>The chair of whoever gets the gift of each region this round, or -1.</summary>
    public int[] Dealt()
    {
        // Asked in every picture, and it changes only with who is here.
        if (!ReferenceEquals(_dealtFor, session.Table)) (_dealtFor, _dealt) = (session.Table, DealNow());
        return _dealt;
    }

    private Table? _dealtFor;
    private int[] _dealt = [.. Coast.Regions.Select(_ => -1)];
    private int[] DealNow() { int[] here = Here; return here.Length == 0 ? [.. Coast.Regions.Select(_ => -1)] : [.. war.Dealt(here.Length).Select(p => p < 0 ? -1 : here[p])]; }

    /// <summary>The flags of all who are here, small, in the place of one.</summary>
    public void PaintFlags(CanvasItem on, Rect2 box)
    {
        int[] here = Here;
        if (here.Length == 0) return;
        int across = here.Length == 1 ? 1 : 2, down = (here.Length + across - 1) / across;
        Vector2 each = here.Length == 2 ? new Vector2(box.Size.X / 2 - 1, box.Size.X / 3) : new Vector2(box.Size.X / across - 1, box.Size.Y / down - 1);
        for (int n = 0; n < here.Length; n++)
            if (Nation.Find(ChairOf(here[n]).Country) is { } nation)
                Look.Unmirrored(on, nation.Flag, new Rect2(box.Position + new Vector2(n % across * (each.X + 2), n / across * (each.Y + 2) + (here.Length == 2 ? (box.Size.Y - each.Y) / 2 : 0)), each), Colors.White);
    }
}
