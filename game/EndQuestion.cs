using Godot;

namespace TidebreakWars.Game;

/// <summary>Asks before a match that has gone on for a while is thrown away: a press by mistake may not cost an hour.</summary>
public sealed partial class EndQuestion(string title, string yes, Action done, string fact = "") : Control
{
    /// <summary>A match younger than two minutes begins anew without a question.</summary>
    private const int Free = 120 * Rules.Tide.TicksPerSecond;

    /// <summary>Does it at once in a young match, and asks in an older one.</summary>
    internal static void Before(Control page, Battle battle, string title, string yes, Action done, string fact)
    {
        if (battle.Now.Tick < Free) done();
        else page.AddChild(new EndQuestion(title, yes, done, fact));
    }

    public override void _Ready()
    {
        (Theme, MouseFilter) = (Menu.Theme, MouseFilterEnum.Stop);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_, VBoxContainer body) = Menu.Question(this, title, 700, QueueFree);
        if (fact != "") Menu.Words(body, fact, Kit.Text);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, yes, () => { QueueFree(); done(); }, 300, 58, Menu.Kind.Danger, 24).Name = "Yes"; // no text
        Menu.Gap(row);
        Menu.Key(row, T("Back"), QueueFree, 300, 58, Menu.Kind.Main, 24, "back").Name = "No"; // no text
    }

    // Esc closes the question, and not the page below it too.
    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { PhysicalKeycode: Key.Escape } key) return;
        GetViewport().SetInputAsHandled();
        if (key is { Pressed: true, Echo: false }) QueueFree();
    }
}
