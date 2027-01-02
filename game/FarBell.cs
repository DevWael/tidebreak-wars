using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// Somebody knocks at my table: his name, and yes or no with one press each. It is small and at the edge, also over a battle, and it sounds once.
/// One for the whole game, because a friend can come while the table stands or the match runs. docs/far-friends.md
/// </summary>
internal sealed partial class FarBell(Main main) : CanvasLayer
{
    private const float Wide = 400;
    private FarKnock[] _shown = [];
    private VBoxContainer? _all;
    private double _wait;
    private string _says = "";

    public override void _Ready() => Layer = 4;

    private Session? Table => main.Friends ?? (main.ScreenNow as TogetherScreen)?.Session;

    public override void _Process(double delta)
    {
        if ((_wait -= delta) > 0) return;
        _wait = 0.2;
        FarDoor.Follow();
        FarKnock[] now = main.Filming || main.Loads ? [] : Table?.Knocks ?? [];
        if (now.SequenceEqual(_shown) && _says == Language.Now.Id || Input.IsMouseButtonPressed(MouseButton.Left)) return; // not under a finger
        bool more = now.Any(n => _shown.All(s => s.Id != n.Id));
        (_shown, _says) = (now, Language.Now.Id);
        Build();
        if (more) Main.Click();
    }

    private void Build()
    {
        _all?.QueueFree();
        _all = null;
        if (_shown.Length == 0) return;
        bool battle = main.Running != null, rtl = Language.Rtl;
        AddChild(_all = new VBoxContainer { Name = "Knocks", Theme = Menu.Theme, MouseFilter = Control.MouseFilterEnum.Ignore }); // no text
        _all.AddThemeConstantOverride("separation", 8); // no text
        foreach (FarKnock knock in _shown)
        {
            VBoxContainer one = Menu.Panel(_all, 8, Wide, sides: 16, above: 10);
            string name = knock.Kind == KnockKind.NoWay ? T("A friend does not get through") : TogetherScreen.Full(knock.Name);
            int size = Menu.Letters(name, Kit.Title, Wide - 90, Look.Title, true);
            Label called = knock.Kind == KnockKind.NoWay ? Menu.Words(one, name, size, Kit.Rest, Look.Title) : Crest.Write(Menu.Row(one, 10), name, size, Kit.Rest, Kit.Chosen).Name;
            called.Name = "Called"; // no text
            string about = knock.Kind switch { KnockKind.NoWay => T("Another friend can connect them, and they see the address of that friend"), KnockKind.OtherKey => T("Another key than last time"), _ => T("wants to join") };
            Label says = Menu.Words(one, about, Kit.Small, knock.Kind == KnockKind.OtherKey ? Kit.Warning : Kit.Quiet);
            (says.AutowrapMode, says.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(Wide - 40, 0));
            HBoxContainer row = Menu.Row(one, 8);
            Menu.Key(row, knock.Kind == KnockKind.NoWay ? T("Connect") : T("Let in"), () => Answer(knock, true), (Wide - 48) / 2, Kit.Low, Menu.Kind.Main, icon: "check").Name = "LetIn"; // no text
            Menu.Key(row, T("No"), () => Answer(knock, false), (Wide - 48) / 2, Kit.Low).Name = "NotIn"; // no text
        }
        _all.SetAnchorsAndOffsetsPreset(rtl ? Control.LayoutPreset.TopLeft : Control.LayoutPreset.TopRight);
        float top = battle ? 120 : 56;
        (_all.OffsetTop, _all.OffsetLeft, _all.OffsetRight) = (top, rtl ? 12 : -Wide - 12, rtl ? Wide + 12 : -12);
    }

    private void Answer(FarKnock knock, bool yes)
    {
        Table?.Answer(knock, yes);
        _shown = [.. _shown.Where(k => k.Id != knock.Id)];
        Callable.From(Build).CallDeferred();
        _wait = 0.4;
    }
}
