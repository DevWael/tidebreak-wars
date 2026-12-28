using Godot;

namespace TidebreakWars.Game;

/// <summary>The game is to be closed, and a save is not on the disk yet. Waiting is what happens when he does nothing or presses a key without looking.</summary>
public sealed partial class StillSaving : Control
{
    private readonly TaskCompletionSource<bool> _answer = new();
    /// <summary>Whether to close without it.</summary>
    public Task<bool> Closes => _answer.Task;

    public override void _Ready()
    {
        (Theme, MouseFilter) = (Menu.Theme, MouseFilterEnum.Stop);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_, VBoxContainer body) = Menu.Question(this, T("Still saving"), 820, () => Say(false));
        Menu.Words(body, T("This takes longer than usual. If you close the game now, what is not saved yet is lost."), 21, wrap: 740);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Close"), () => Say(true), 330, 58, Menu.Kind.Danger, 24);
        Menu.Gap(row);
        Menu.Key(row, T("Wait"), () => Say(false), 330, 58, Menu.Kind.Main, 24);
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey) return;
        GetViewport().SetInputAsHandled();
        if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape or Key.Enter or Key.KpEnter or Key.Space }) Say(false);
    }

    public override void _ExitTree() => Say(false);
    private void Say(bool closes) => _answer.TrySetResult(closes);
}
