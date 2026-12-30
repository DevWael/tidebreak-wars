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
        // The word as at the end of every match, below it the whole way, and the two keys. The held shore stays in sight.
        var all = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        all.AddThemeConstantOverride("separation", 26);
        all.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddChild(all);
        all.Alignment = BoxContainer.AlignmentMode.Center;
        all.AddChild(new Headline(true, P(Survival.Goal, $"You survived {Survival.Goal} wave.", $"You survived {Survival.Goal} waves."), T("Victory").Caps()) { CustomMinimumSize = new Vector2(0, Headline.High(Menu.Tight)) });
        all.AddChild(new Way { CustomMinimumSize = new Vector2(800, 40), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        HBoxContainer row = Menu.Row(all, 14);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Key(row, T("Go on"), () => GoOn?.Invoke(), 350, 58, Menu.Kind.Main, 25, "play").Name = "GoOn";
        Menu.Key(row, T("Stop here"), () => End?.Invoke(), 350, 58, Menu.Kind.Plain, 25, "best").Name = "End";
    }

    private sealed partial class Way : Control
    {
        private float _full;
        public override void _Process(double delta) { if (_full < Survival.Goal) { _full = Mathf.MoveToward(_full, Survival.Goal, (float)delta * 16); QueueRedraw(); } }
        public override void _Draw() => WaveBar.Draw(this, new Rect2(Vector2.Zero, Size), _full);
    }
}
