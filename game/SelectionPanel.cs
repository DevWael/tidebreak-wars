using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The selected units and what they can do, or the main keys when nothing is selected.</summary>
public sealed partial class SelectionPanel(Hud hud) : HudPart(hud)
{
    private const int ChipWide = 44, ChipHigh = 30;

    /// <summary>The selection window: a small tile for each unit. Left-click keeps only that unit, right-click drops it.</summary>
    private IEnumerable<(int Unit, Rect2 Box)> Chips()
    {
        int n = 0;
        foreach (int unit in Battle.Selected.OrderBy(i => Battle.Now.Kind[i]).ThenBy(i => i).Take(36))
            yield return (unit, new Rect2(36 + n % 18 * (ChipWide + 4), Size.Y - 112 + n++ / 18 * (ChipHigh + 4), ChipWide, ChipHigh));
    }

    public override void _Input(InputEvent input)
    {
        if (Battle.Paused || Battle.Now.Winner >= 0) return;
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } press) return;
        foreach ((int unit, Rect2 chip) in Chips().ToArray())
        {
            if (!chip.HasPoint(press.Position)) continue;
            if (press.ButtonIndex == MouseButton.Right) Battle.Deselect(unit); else Battle.SelectOnly(unit);
            GetViewport().SetInputAsHandled();
            return;
        }
    }

    protected override void Paint(Snapshot now)
    {
        var box = new Rect2(20, Size.Y - 188, 884, 168);
        Box(this, box);
        Vector2 at = box.Position + new Vector2(16, 30);
        if (Battle.Selected.Count == 0)
        {
            Text(this, at, "Q: select the whole army, or drag a box around units", 21, Ink);
            Text(this, at + new Vector2(0, 32), "Right-click: move or attack     A then right-click: attack-move     D: reverse     G: force move     Ctrl-click: force attack", 15, Quiet);
            Text(this, at + new Vector2(0, 56), "S: stop     X: scatter     F: ability     Tab: next unit type     W: same type on screen, twice for all     Alt-click: waypoints", 15, Quiet);
            Text(this, at + new Vector2(0, 80), "Ctrl + number: make a group     H: base     Space: last event     B: back to safe ground     Hold V: tide preview     Esc: all keys", 15, Quiet);
            return;
        }
        string[] ability = ["Lock Down", "Surge Boost", "Flare"];
        int first = Battle.Selected.Where(i => now.Kind[i] == Battle.Subgroup).DefaultIfEmpty(-1).Min();
        string state = first < 0 ? "" : now.Locked[first] ? " (on)" : now.AbilityReady[first] > now.Tick ? $" in {(now.AbilityReady[first] - now.Tick) / Tide.TicksPerSecond + 1} s" : "";
        if (first >= 0 && now.Auto[first]) state += " (by itself)";
        string waiting = Battle.Pending switch { OrderKind.AttackMove => "Attack-move: click a place", OrderKind.Reverse => "Reverse: click a place", OrderKind.Move => "Force move: click a place", _ => "" };
        Text(this, at, waiting != "" ? waiting : $"{MoverData.Name[(int)Battle.Subgroup]} · F: {ability[(int)Battle.Subgroup]}{state} · {(first < 0 ? "" : now.Stances[first] switch { Stance.HoldGround => "Hold Ground", Stance.HoldFire => "Hold Fire", var s => s.ToString() })}", 21, waiting != "" ? Gold : Ink);
        Text(this, at + new Vector2(850, 0), $"{Battle.Selected.Count} selected", 18, Quiet, HorizontalAlignment.Right);
        foreach ((int unit, Rect2 chip) in Chips())
        {
            bool active = now.Kind[unit] == Battle.Subgroup;
            DrawRect(chip, active ? new Color("2f5f86") : new Color("1b2f3c"));
            DrawRect(new Rect2(chip.Position + new Vector2(3, ChipHigh - 7), new Vector2((ChipWide - 6) * now.Health[unit], 4)), now.Health[unit] > 0.6f ? Good : now.Health[unit] > 0.3f ? Gold : Bad);
            DrawString(Letters, chip.Position + new Vector2(0, 17), now.Kind[unit] switch { Mover.Tank => "Tank", Mover.Hover => "Skiff", _ => "Ship" }, HorizontalAlignment.Center, ChipWide, 13, Ink);
            if (active) DrawRect(chip, Gold, false, 1.5f);
        }
    }
}
