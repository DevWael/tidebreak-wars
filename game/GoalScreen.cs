using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>All waves that count are beaten: go on without end, or stop as the winner.</summary>
public sealed partial class GoalScreen : Control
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
        Menu.Heading(panel, T("Victory"), 60, Menu.Gold);
        Menu.Words(panel, P(Survival.Goal, $"You survived {Survival.Goal} wave.", $"You survived {Survival.Goal} waves."), 21, wrap: 640);
        Menu.Line(panel);
        Menu.Words(panel, T("You can go on. The waves get bigger."), 20, new Color("d3e2ea"), wrap: 640);
        HBoxContainer row = Menu.Row(panel, 14);
        Menu.Key(row, T("Go on"), () => GoOn?.Invoke(), 350, 58, Menu.Kind.Main, 25, "play").Name = "GoOn";
        Menu.Key(row, T("Stop here"), () => End?.Invoke(), 350, 58, Menu.Kind.Plain, 25, "best").Name = "End";
    }
}
