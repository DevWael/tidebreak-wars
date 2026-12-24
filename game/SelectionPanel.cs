using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The selected units and what they can do, or the main keys when nothing is selected.</summary>
public sealed partial class SelectionPanel(Hud hud) : HudPart(hud)
{
    public Rect2 Card => new(Mathf.Max(16, Size.X / 2 - 442), Size.Y - 184, 884, 168);

    private const int ChipWide = 44, ChipHigh = 30;

    /// <summary>The selection window: a small tile for each unit. Left-click keeps only that unit, right-click drops it.</summary>
    private IEnumerable<(int Unit, Rect2 Box)> Chips()
    {
        int n = 0;
        foreach (int unit in Battle.Selected.OrderBy(i => Battle.Now.Kind[i]).ThenBy(i => i).Take(36))
            yield return (unit, new Rect2(Card.Position.X + 16 + n % 18 * (ChipWide + 4), Size.Y - 112 + n++ / 18 * (ChipHigh + 4), ChipWide, ChipHigh));
    }

    protected override void Paint(Snapshot now)
    {
        Rect2 box = Card;
        Box(this, box);
        Area(box);
        Vector2 at = box.Position + new Vector2(16, 30);
        if (Battle.Selected.Count == 0)
        {
            string N(Act act) => Keys.Name(act);
            Text(this, at, $"{N(Act.Army)}: select the whole army, or drag a box around units", 21, Ink);
            Text(this, at + new Vector2(0, 32), $"Right-click: move or attack     {N(Act.AttackMove)}: attack-move     {N(Act.ReverseMove)}: reverse     Ctrl-click: force attack     {N(Act.Stop)}: stop     {N(Act.Scatter)}: scatter", 16, Quiet);
            Text(this, at + new Vector2(0, 56), $"Shift: queue orders     {N(Act.Freeze)}: stand still     {N(Act.Ability)}: ability     {N(Act.NextType)}: next type     {N(Act.SameType)}: same type, twice for all", 16, Quiet);
            Text(this, at + new Vector2(0, 80), $"Ctrl + number: make a group     {N(Act.Base)}: base     {N(Act.LastEvent)}: last event     {N(Act.Retreat)}: back to safe ground     Hold {N(Act.TidePreview)}: tide     Esc: all keys", 16, Quiet);
            return;
        }
        UnitType type = Battle.SubgroupType;
        string ability = type.Ability switch { Ability.LockDown => "Lock Down", Ability.SurgeBoost => "Surge Boost", _ => "" };
        int first = Battle.Selected.Where(i => now.Type[i] == Battle.Subgroup).DefaultIfEmpty(-1).Min();
        string state = first < 0 ? "" : now.Locked[first] ? " (on)" : now.AbilityReady[first] > now.Tick ? $" in {(now.AbilityReady[first] - now.Tick) / Tide.TicksPerSecond + 1} s" : "";
        if (first >= 0 && now.Auto[first]) state += " (by itself)";
        string waiting = Battle.Pending switch { OrderKind.AttackMove => "Attack-move: click a place", OrderKind.Reverse => "Reverse: click a place", OrderKind.Move => "Force move: click a place", _ => "" };
        Text(this, at, waiting != "" ? waiting : $"{type.Name} · {(ability == "" ? "" : $"{Keys.Name(Act.Ability)}: {ability}{state} · ")} {(first < 0 ? "" : now.Stances[first] switch { Stance.HoldGround => "Hold Ground", Stance.HoldFire => "Hold Fire", var s => s.ToString() })}", 21, waiting != "" ? Gold : Ink);
        Text(this, at + new Vector2(850, 0), $"{Battle.Selected.Count} selected", 18, Quiet, HorizontalAlignment.Right);
        foreach ((int unit, Rect2 chip) in Chips())
        {
            Button(chip, press => { if (press.ButtonIndex == MouseButton.Right) Battle.Deselect(unit); else Battle.SelectOnly(unit); });
            bool active = now.Type[unit] == Battle.Subgroup;
            DrawRect(chip, active ? new Color("2f5f86") : new Color("1b2f3c"));
            DrawRect(new Rect2(chip.Position + new Vector2(3, ChipHigh - 7), new Vector2((ChipWide - 6) * now.Health[unit], 4)), now.Health[unit] > 0.6f ? Good : now.Health[unit] > 0.3f ? Gold : Bad);
            DrawString(Letters, chip.Position + new Vector2(0, 17), now.Kind[unit] switch { Mover.Tank => "Tank", Mover.Hover => "Skiff", _ => "Ship" }, HorizontalAlignment.Center, ChipWide, 13, Ink);
            if (active) DrawRect(chip, Gold, false, 1.5f);
        }
    }
}
