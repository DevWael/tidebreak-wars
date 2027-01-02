using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The last matches, to watch them again. It looks like the page of saved matches.</summary>
/// <param name="first">The file that is chosen at first, or nothing for the newest.</param>
public sealed partial class ReplaysScreen(string? first = null) : Control
{
    public event Action? Closed, Play;
    public event Action<Kept>? Page;
    /// <summary>The name of a file.</summary>
    public event Action<string>? Watch, Film, Story;

    private ReplayEntry[] _all = [];
    private string? _chosen = first;
    private readonly Dictionary<string, string> _refused = [];
    private bool _tight;
    private string _said = "";
    private Control? _question;
    private ScrollContainer? _scroll;
    private VBoxContainer? _about;
    private Label? _foot;
    private Button? _watch;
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
        (_question, _about, _foot, _watch) = (null, null, null, null);
        _rows.Clear();
        _tight = Menu.Tight;
        _all = Replays.Shelf.List();
        if (Chosen == null) _chosen = _all.FirstOrDefault()?.File;
        (Control root, VBoxContainer body) = Menu.Screen(_all.Length == 0 ? "flood" : "above", T("Your matches"), false, _all.Length == 0 ? KeptPages.Bright : 0.58f);
        AddChild(root);
        KeptPages.Keys(body, Kept.Replays, page => Page?.Invoke(page));
        if (_all.Length == 0)
        {
            KeptPages.Nothing(body, T("No matches yet", "replays"));
            SlabFoot.Under(body, () => Closed?.Invoke()).Begin(T("Play"), () => Play?.Invoke());
            return;
        }
        HBoxContainer both = Menu.Row(body, _tight ? 12 : 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, _tight ? 8 : 12, 0, true, 24, _tight ? 16 : 22);
        AddList(panel);
        _about = Menu.Panel(both, _tight ? 10 : 14, _tight ? 600 : 700, false, 26, _tight ? 18 : 26);
        SlabFoot steel = SlabFoot.Under(body, () => Closed?.Invoke());
        HBoxContainer foot = steel.Keys;
        _foot = RecordScreen.Cut(Menu.Words(foot, _said, Kit.Small, Kit.Warning));
        _watch = steel.Begin(T("Watch"), WatchChosen);
        ShowChosen();
    }

    private void AddList(VBoxContainer into)
    {
        (_scroll, VBoxContainer list) = RecordScreen.Scroll(into, 5, true);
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

    // Both flags, the coast, how it ended, and at the right how long it was and when.
    private void Fill(Button into, ReplayEntry one)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["left", "right"]) edges.AddThemeConstantOverride("margin_" + side, 14); // no text
        into.AddChild(edges);
        HBoxContainer row = Menu.Row(edges, _tight ? 10 : 14);
        string wrong = WrongWith(one);
        if (wrong != "") row.Modulate = new Color(1, 1, 1, KeptPages.Faint);
        SaveHead? facts = one.Head is { } head ? Facts(head) : null;
        KeptPages.Flags(row, facts);
        VBoxContainer words = Menu.Column(row, 0, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (facts != null) RecordScreen.Cut(Menu.Words(words, MapName.Full(facts.Map), Kit.Text, Kit.Rest, Look.Strong));
        if (wrong != "") KeptPages.Reason(words, wrong);
        else if (KeptPages.Beside(facts!) is not "" and var beside) RecordScreen.Cut(Menu.Words(words, beside, Kit.Small, Kit.Quiet));
        if (one.Locked) Menu.Sign(row, "lock", 24, Kit.Quiet);
        if (wrong == "") Menu.Tag(row, Replays.ResultOf(one.Head!.Result), Replays.ColourOf(one.Head.Result), Kit.Text);
        VBoxContainer when = Menu.Column(row, 0);
        when.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        RecordScreen.Right(Menu.Words(when, one.Head is { } played ? Replays.TimeOf(played.Ticks) : "", Kit.Text, Kit.Rest, Look.Strong), 126);
        RecordScreen.Right(Menu.Words(when, Records.Moment(one.Head?.Played ?? one.Changed), Kit.Small, Kit.Quiet), 126);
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
        picture.SizeFlagsVertical = SizeFlags.ExpandFill;
        into.AddChild(picture);
        string wrong = WrongWith(one);
        if (wrong == "" && one.Head != null) picture.AddChild(new StoryDoor(() => { if (_question == null && Chosen is { } two && WrongWith(two) == "") Story?.Invoke(two.File); }));
        if (one.Head is { } head)
        {
            KeptPages.Facts(into, Facts(head), false);
            // As a save: with whom it was played.
            if (head.Persons is { Count: > 1 } persons) KeptPages.Fact(into, "person", T("Friends"), Menu.Facts([.. persons.Where(p => p.Key != head.Me).OrderBy(p => p.Key).Select(p => Together.Called.Clean(p.Value, Together.Post.MostName))])); // no text
        }
        else KeptPages.Fact(into, "folder", T("File"), one.File); // no text
        if (_watch != null) _watch.Disabled = wrong != "";
        HBoxContainer keys = Menu.Row(into, 14);
        Button film = Menu.Key(keys, T("Film"), () => { if (_question == null && Chosen is { } two && WrongWith(two) == "") Film?.Invoke(two.File); }, 0, Kit.High, size: Kit.Text, icon: "film");
        (film.Name, film.SizeFlagsHorizontal, film.Disabled) = ("Film", SizeFlags.ExpandFill, wrong != ""); // no text
        Button hold = Menu.Key(keys, one.Locked ? T("Unlock") : T("Lock"), SwitchLock, 0, Kit.High, size: Kit.Text, icon: "lock");
        Button delete = Menu.Key(keys, T("Delete"), AskToDelete, 0, Kit.High, Menu.Kind.Danger, Kit.Text);
        hold.SizeFlagsHorizontal = delete.SizeFlagsHorizontal = SizeFlags.ExpandFill;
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
        if (one.Head is { } head) Menu.Words(body, Menu.Facts(SavesScreen.Sides(Facts(head)), Replays.TimeOf(head.Ticks), Records.Moment(head.Played)), Kit.Text, wrap: 690);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Delete"), () => { Keep(); Delete(one.File); }, 280, Kit.High, Menu.Kind.Danger, Kit.Text);
        Menu.Gap(row);
        Menu.Key(row, T("Keep it"), Keep, 280, Kit.High, Menu.Kind.Main, Kit.Title);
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
        if (!IsHovered()) return;
        DrawRect(new Rect2(Vector2.Zero, Size), Look.Pointed);
        Look.Disc(this, Size / 2, 32, new Color(0, 0, 0, 0.6f));
        Look.Icon(this, "play", Size / 2 + new Vector2(2, 0), 36, Kit.Rest);
    }
}
