using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>All waves that count are beaten: go on without end, or stop as the winner.</summary>
public sealed partial class GoalScreen(Battle battle) : Control
{
    public event Action? GoOn, End;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Control root = Menu.Ground("", true, Menu.OverBattle);
        AddChild(root);
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(centre);
        VBoxContainer panel = Menu.Panel(centre, 14, 720, sides: 40, above: 30);
        Menu.Heading(panel, "Victory", 60, Menu.Gold);
        Menu.Words(panel, $"You held out against {Survival.Goal} waves on {battle.Match.Setup.Map}, on {battle.Level}.\nThis victory is yours, and nothing can take it from you.", 21, wrap: 640);
        Menu.Line(panel);
        Menu.Words(panel, "You may go on now. The waves grow without end, and your best wave counts. The next one comes after the usual break. You can stop at any time in the menu behind Esc.", 20, new Color("d3e2ea"), wrap: 640);
        HBoxContainer row = Menu.Row(panel, 14);
        Menu.Key(row, "Go on without end", () => GoOn?.Invoke(), 350, 58, Menu.Kind.Main, 25, "play").Name = "GoOn";
        Menu.Key(row, "Stop as the winner", () => End?.Invoke(), 350, 58, Menu.Kind.Plain, 25, "best").Name = "End";
    }
}
