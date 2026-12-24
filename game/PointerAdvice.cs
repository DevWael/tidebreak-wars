using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Next to the mouse: what an order here would mean for the selected units and the tide. Also the scroll line and the selection box.</summary>
public sealed partial class PointerAdvice(Hud hud) : HudPart(hud)
{
    protected override void Paint(Snapshot now)
    {
        DrawAdvice(now);
        if (Battle.ScrollFrom is { } anchor)
        {
            Vector2 mouse = GetViewport().GetMousePosition();
            DrawArc(anchor, 14, 0, Mathf.Tau, 28, Ink, 3);
            DrawLine(anchor, mouse, new Color(Ink, 0.7f), 3);
            DrawCircle(mouse, 5, Ink);
        }
        if (Battle.DragBox is { } box) { DrawRect(box, new Color(Good, 0.12f)); DrawRect(box, Good, false, 2); }
    }

    /// <summary>Next to the mouse: what an order here would mean for the selected units and the tide.</summary>
    private void DrawAdvice(Snapshot now)
    {
        if (Battle.Pointer is not { } place || Battle.Selected.Count == 0 || Battle.HoverUnit >= 0 || Battle.Paused) return;
        Vector2 mouse = GetViewport().GetMousePosition();
        if (Hud.MapBox.Grow(6).HasPoint(mouse)) return;
        // The chart keeps its secrets, and so does the mouse.
        if (!now.Knows(place)) { Text(this, mouse + new Vector2(22, 28), "Not explored yet", 17, Quiet); return; }
        World world = Battle.Match.World;
        int cell = Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000)), line = 0;
        foreach (Mover kind in (ReadOnlySpan<Mover>)[Mover.Tank, Mover.Ship])
        {
            int first = Battle.Selected.Where(i => now.Kind[i] == kind).DefaultIfEmpty(-1).First();
            if (first < 0) continue;
            string who = kind == Mover.Tank ? "Tanks" : "Ships";
            (string text, Color colour) = Advice(world, kind, who, cell, now, first);
            if (text != "") Text(this, mouse + new Vector2(22, 28 + line++ * 22), text, 17, colour);
        }
    }

    private static (string, Color) Advice(World world, Mover kind, string who, int cell, Snapshot now, int unit)
    {
        Map map = world.Map;
        if (!map.EverOpen(kind, cell)) return ($"{who} cannot go here", Quiet);
        if (map.NeverCloses(kind, cell)) return ("", Ink);
        if (map.IsClosed(kind, cell, now.Tick)) return ($"{(kind == Mover.Tank ? "Under water" : "Too shallow")}: {who.ToLower()} can enter in {Minutes(map.UntilOpen(kind, cell, now.Tick))}", Gold);
        float way = new Vector2(now.Place[unit].X - Map.CentreX(cell) / 1000f, now.Place[unit].Z - Map.CentreY(cell) / 1000f).Length();
        int arrive = now.Tick + (int)(way * 1250 / MoverData.Speed[(int)kind]), left = map.UntilClosed(kind, cell, now.Tick);
        string end = kind == Mover.Tank ? "Floods" : "Dries out";
        return world.IsTrap(Battle.Player, kind, cell, arrive) || arrive - now.Tick > left
            ? ($"{end} in {Minutes(left)}: {who.ToLower()} may not get back", Bad)
            : ($"{end} in {Minutes(left)}", Quiet);
    }
}
