using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The last matches, to watch them again. It looks like the page of saved matches.</summary>
/// <param name="first">The file that is chosen at first, or nothing for the newest.</param>
public sealed partial class ReplaysScreen(string? first = null) : Control
{
    public event Action? Closed;
    public event Action<Kept>? Page;
    /// <summary>The name of a file.</summary>
    public event Action<string>? Watch, Film, Story;

    private static readonly Color Soft = new("d3e2ea"), Bad = new("ffb3a3");
    private ReplayEntry[] _all = [];
    private string? _chosen = first;
    private readonly Dictionary<string, string> _refused = [];
    private bool _tight;
    private string _said = "";
    private Control? _question;
    private ScrollContainer? _scroll;
    private VBoxContainer? _about;
    private Label? _foot;
    private readonly Dictionary<string, Button> _rows = [];

    public ReplayEntry? Chosen => _all.FirstOrDefault(s => s.File == _chosen);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
    }

    /// <summary>A replay could not be watched. It stays in the list with the reason.</summary>
    public void Refused(string file, string sentence)
    {
        _refused[file] = sentence;
        _chosen = file;
        Build();
    }

    /// <summary>Chooses a line of the list.</summary>
    public void Choose(int line) { if (line >= 0 && line < _all.Length) Choose(_all[line].File); }

    private void Build()
    {
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        _question = null;
        _rows.Clear();
        _tight = Menu.Tight;
        _all = Replays.Shelf.List();
        if (Chosen == null) _chosen = _all.FirstOrDefault()?.File;
        (Control root, VBoxContainer body) = Menu.Screen("above", T("Your matches"), false, 0.58f);
        AddChild(root);
        KeptPages.Keys(body, Kept.Replays, page => Page?.Invoke(page));
        HBoxContainer both = Menu.Row(body, _tight ? 12 : 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, _tight ? 8 : 12, 0, true, 24, _tight ? 16 : 22);
        if (_all.Length == 0) AddNothing(panel); else AddList(panel);
        _about = Menu.Panel(both, _tight ? 7 : 10, _tight ? 540 : 600, false, 26, _tight ? 18 : 26);
        _about.GetParent<Control>().Visible = _all.Length > 0;
        ShowChosen();
        HBoxContainer foot = Menu.Row(body, 18);
        Menu.Key(foot, T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        _foot = RecordScreen.Cut(Menu.Words(foot, _said, 18, Bad));
    }

    private static void AddNothing(VBoxContainer into)
    {
        Menu.Gap(into);
        Menu.Heading(into, T("No matches yet"), 40).HorizontalAlignment = HorizontalAlignment.Center;
        Menu.Gap(into);
    }

    private void AddList(VBoxContainer into)
    {
        (_scroll, VBoxContainer list) = RecordScreen.Scroll(into, 5);
        var group = new ButtonGroup();
        foreach (ReplayEntry one in _all)
        {
            Button key = _rows[one.File] = Menu.Key(list, "", () => Choose(one.File), 0, _tight ? 62 : 70, option: true);
            (key.ButtonGroup, key.ClipContents) = (group, true);
            key.SetPressedNoSignal(one.File == _chosen);
            key.GuiInput += input => { if (input is InputEventMouseButton { DoubleClick: true, Pressed: true, ButtonIndex: MouseButton.Left }) Callable.From(WatchChosen).CallDeferred(); };
            Fill(key, one);
        }
        Callable.From(ShowRow).CallDeferred();
    }

    private void ShowRow() { if (_chosen != null && _rows.TryGetValue(_chosen, out Button? row) && IsInstanceValid(row) && IsInstanceValid(_scroll)) _scroll!.EnsureControlVisible(row); }

    /// <summary>The same facts as a save has, for what both pages write in the same way.</summary>
    private static SaveHead Facts(ReplayHead head) => new() { Map = head.Map, Mode = head.Mode, Mission = head.Mission, Me = head.Me, Players = head.Players, Tick = head.Ticks };

    // Both flags, who played where, how it ended, and at the right how long it was and when.
    private void Fill(Button into, ReplayEntry one)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["left", "right"]) edges.AddThemeConstantOverride("margin_" + side, 14); // no text
        into.AddChild(edges);
        HBoxContainer row = Menu.Row(edges, _tight ? 10 : 14);
        string wrong = WrongWith(one);
        if (wrong != "") row.Modulate = new Color(1, 1, 1, 0.55f);
        Vector2 flag = _tight ? new(50, 32) : new(60, 39);
        VBoxContainer words;
        if (one.Head is { } head)
        {
            SaveHead facts = Facts(head);
            SavesScreen.Flag(row, facts.Players[facts.Me].Country, flag);
            SavesScreen.Flag(row, SavesScreen.Enemy(facts)?.Country, flag);
            words = Words();
            RecordScreen.Cut(Menu.Words(words, SavesScreen.Sides(facts), 21, Menu.Ink, Look.Strong));
            RecordScreen.Cut(Menu.Words(words, MapName.Full(head.Map), 18, Soft));
        }
        else
        {
            var room = new CenterContainer { CustomMinimumSize = new Vector2(flag.X * 2 + (_tight ? 10 : 14), 0), MouseFilter = MouseFilterEnum.Ignore };
            row.AddChild(room);
            Menu.Sign(room, "warning", 32, Bad);
            words = Words();
            RecordScreen.Cut(Menu.Words(words, wrong, 18, Soft));
        }
        if (one.Locked) Menu.Sign(row, "lock", 24, Menu.Gold);
        if (wrong != "") Menu.Tag(row, one.Trouble == SaveTrouble.OtherVersion ? T("Other version") : one.Trouble == SaveTrouble.None ? T("Cannot be loaded") : T("Damaged"), Bad, 18);
        else Menu.Tag(row, Replays.ResultOf(one.Head!.Result), Replays.ColourOf(one.Head.Result), 18);
        VBoxContainer when = Menu.Column(row, 0);
        when.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        RecordScreen.Right(Menu.Words(when, one.Head is { } played ? Replays.TimeOf(played.Ticks) : "", 21, Menu.Gold, Look.Strong), 126);
        RecordScreen.Right(Menu.Words(when, Records.Moment(one.Head?.Played ?? one.Changed), 18, Soft), 126);

        VBoxContainer Words()
        {
            VBoxContainer column = Menu.Column(row, 0, true);
            column.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            return column;
        }
    }

    private string WrongWith(ReplayEntry one) => _refused.TryGetValue(one.File, out string? said) ? said : Replays.Say(one.Trouble, one.Head);

    private void Choose(string file)
    {
        _chosen = file;
        if (_rows.TryGetValue(file, out Button? row)) row.ButtonPressed = true;
        ShowRow();
        ShowChosen();
        Say("");
    }

    private void Say(string text) => _foot!.Text = Shown(_said = text);

    // ---- The chosen one ----

    private void ShowChosen()
    {
        VBoxContainer into = _about!;
        foreach (Node old in into.GetChildren()) { into.RemoveChild(old); old.QueueFree(); }
        if (Chosen is not { } one) return;
        // The map from above.
        Vector2 room = new(0, _tight ? 230 : 320);
        TextureRect picture = one.Head is { } played && Rules.MapFile.Knows(played.Map) ? new MapPicture(played.Map, CoastWork.Page.List) { CustomMinimumSize = room, Name = "Shot" } // no text
            : new TextureRect { CustomMinimumSize = room, MouseFilter = MouseFilterEnum.Ignore, Name = "Shot" }; // no text
        into.AddChild(picture);
        string wrong = WrongWith(one);
        if (wrong == "" && one.Head != null) picture.AddChild(new StoryDoor(() => { if (_question == null && Chosen is { } two && WrongWith(two) == "") Story?.Invoke(two.File); }));
        if (one.Head is { } head)
        {
            SaveHead facts = Facts(head);
            RecordScreen.Cut(Menu.Heading(into, SavesScreen.Sides(facts), 30)).Name = "Title"; // no text
            if (wrong != "") Wrong();
            Menu.Line(into);
            Fact("flag", T("Map"), MapName.Full(head.Map));
            Fact("base", T("Match"), RecordScreen.NameOf(3, head.Mode));
            Fact("person", SavesScreen.Enemies(facts).Length > 1 ? T("Enemies") : T("Enemy"), SavesScreen.Levels(facts));
            Fact("best", T("Result"), Replays.ResultOf(head.Result), Replays.ColourOf(head.Result));
            Fact("wait", T("Time"), Replays.TimeOf(head.Ticks));
        }
        else { Wrong(); Menu.Line(into); Fact("folder", T("File"), one.File); }
        Fact("clock", T("Date"), Records.DayAndTime(one.Head?.Played ?? one.Changed));
        Menu.Gap(into);
        Button watch = Menu.Key(into, T("Watch"), WatchChosen, 0, 58, Menu.Kind.Main, 26, "play");
        (watch.SizeFlagsHorizontal, watch.Disabled) = (SizeFlags.ExpandFill, wrong != "");
        HBoxContainer keys = Menu.Row(into, 14);
        Button film = Menu.Key(keys, T("Film"), () => { if (_question == null && Chosen is { } two && WrongWith(two) == "") Film?.Invoke(two.File); }, 0, 52, size: 22, icon: "film");
        (film.Name, film.SizeFlagsHorizontal, film.Disabled) = ("Film", SizeFlags.ExpandFill, wrong != ""); // no text
        Button hold = Menu.Key(keys, one.Locked ? T("Unlock") : T("Lock"), SwitchLock, 0, 52, size: 22, icon: "lock");
        Button delete = Menu.Key(keys, T("Delete"), AskToDelete, 0, 52, Menu.Kind.Danger, 22);
        hold.SizeFlagsHorizontal = delete.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        void Wrong()
        {
            Label words = Menu.Words(into, wrong, 20, Bad, wrap: 300);
            (words.Name, words.SizeFlagsHorizontal) = ("Wrong", SizeFlags.ExpandFill); // no text
        }

        void Fact(string icon, string name, string text, Color? colour = null)
        {
            HBoxContainer line = Menu.Row(into, 12);
            Menu.Sign(line, icon, 22, Menu.Sea);
            Menu.Tag(line, name).CustomMinimumSize = new Vector2(78, 0);
            RecordScreen.Cut(Menu.Words(line, text, 20, colour));
        }
    }

    private void WatchChosen() { if (_question == null && Chosen is { } one && WrongWith(one) == "") Watch?.Invoke(one.File); }

    private void SwitchLock()
    {
        if (_question != null || Chosen is not { } one) return;
        if (Replays.Shelf.SetLock(one.File, !one.Locked) is not { } name) { Say(T("That did not work. Try again.")); return; }
        if (_refused.Remove(one.File, out string? why)) _refused[name] = why;
        (_chosen, _said) = (name, "");
        Callable.From(Build).CallDeferred();
    }

    /// <summary>Nothing is deleted without this question.</summary>
    public void AskToDelete()
    {
        if (_question != null || Chosen is not { } one) return;
        (_question, VBoxContainer body) = Menu.Question(this, T("Delete this replay?"), 760, Keep);
        if (one.Head is { } head) Menu.Words(body, Menu.Facts(SavesScreen.Sides(Facts(head)), Replays.TimeOf(head.Ticks), Records.Moment(head.Played)), 21, wrap: 690);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Delete"), () => { Keep(); Delete(one.File); }, 280, 58, Menu.Kind.Danger, 24);
        Menu.Gap(row);
        Menu.Key(row, T("Keep it"), Keep, 280, 58, Menu.Kind.Main, 24, "check");
    }

    private void Keep()
    {
        _question?.QueueFree();
        _question = null;
    }

    private void Delete(string file)
    {
        int line = Array.FindIndex(_all, s => s.File == file);
        bool gone = Replays.Shelf.Delete(file);
        _said = gone ? "" : T("Could not delete it. Try again.");
        if (gone) { _refused.Remove(file); _chosen = _all.ElementAtOrDefault(line + 1 < _all.Length ? line + 1 : line - 1)?.File; }
        Callable.From(Build).CallDeferred();
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true } key) return;
        switch (key.PhysicalKeycode)
        {
            case Key.Escape when _question != null: Keep(); break;
            case Key.Escape: Closed?.Invoke(); break;
            case Key.Delete: AskToDelete(); break;
            case Key.Enter or Key.KpEnter when _question == null: if (!key.Echo) WatchChosen(); break;
            case Key.Up or Key.Down when _question == null: Choose(Math.Clamp(Array.FindIndex(_all, s => s.File == _chosen) + (key.PhysicalKeycode == Key.Up ? -1 : 1), 0, Math.Max(0, _all.Length - 1))); break;
            default: return;
        }
        GetViewport()?.SetInputAsHandled();
    }
}

/// <summary>Lies over the picture of a map: a press shows the story of the match on it.</summary>
public sealed partial class StoryDoor(Action open) : Button
{
    public override void _Ready()
    {
        (Name, FocusMode, MouseDefaultCursorShape) = ("Story", FocusModeEnum.None, CursorShape.PointingHand); // no text
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
        Pressed += Main.Click;
        Pressed += open;
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }

    public override void _Draw()
    {
        bool hot = IsHovered();
        if (hot) DrawRect(new Rect2(Vector2.Zero, Size), Menu.Gold, false, 3);
        Look.Disc(this, Size / 2, 32, new Color(0, 0, 0, 0.6f));
        Look.Icon(this, "play", Size / 2 + new Vector2(2, 0), 36, hot ? Menu.Gold : Menu.Ink);
    }
}
