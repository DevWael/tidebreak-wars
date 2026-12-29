using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>All saved matches, and the chosen one with its picture. In a match it is also the place to save it with a name.</summary>
/// <param name="battle">The match that runs behind it, or nothing.</param>
/// <param name="naming">The player came here to save.</param>
public sealed partial class SavesScreen(Battle? battle, bool naming) : Control
{
    public event Action? Closed;
    public event Action<Kept>? Page;
    /// <summary>The name of a file.</summary>
    public event Action<string>? Load;
    /// <summary>The name that the player gives.</summary>
    public event Action<string>? Save;

    private static readonly Color Soft = new("d3e2ea"), Bad = new("ffb3a3");
    private SaveEntry[] _saves = [];
    private string? _chosen; // the file
    private readonly Dictionary<string, string> _refused = []; // what turned out to be wrong with a file when it was loaded
    private string _name = battle == null ? "" : FirstName(battle);
    private string _said = "";
    private bool _trouble, _tight;
    private Control? _question;
    private LineEdit? _field;
    private Button? _save;
    private ScrollContainer? _scroll;
    private VBoxContainer? _about;
    private readonly Dictionary<string, Button> _rows = [];
    private Label? _foot;

    /// <summary>The save that is chosen now.</summary>
    public SaveEntry? Chosen => _saves.FirstOrDefault(s => s.File == _chosen);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Build();
        Resized += () => { if (_tight != Menu.Tight) Callable.From(Build).CallDeferred(); };
        if (naming) Callable.From(() => { _field?.GrabFocus(); _field?.SelectAll(); }).CallDeferred();
    }

    private static string FirstName(Battle battle)
    {
        string time = Records.Time(battle.Now.Tick / (double)Tide.TicksPerSecond), map = Shown(battle.Match.Setup.Map);
        string name = battle.Nation is { } own ? $"{Menu.Facts(own.Name, map)} {time}" : $"{map} {time}";
        return SaveShelf.Clean(name) == name ? name : $"{map} {time}";
    }

    // ---- What Main tells ----

    /// <summary>A save could not be loaded. It stays in the list with the reason.</summary>
    public void Refused(string file, string sentence)
    {
        _refused[file] = sentence;
        (_chosen, _said, _trouble) = (file, "", false);
        Build();
    }

    /// <summary>The match was saved with a name, or not.</summary>
    public void WasSaved(string name, string? wrong)
    {
        (_said, _trouble) = (wrong ?? T($"Saved as \"{SaveShelf.Clean(name)}\"."), wrong != null);
        if (wrong == null) { _chosen = Saves.Shelf.Named(name)?.File; if (_chosen != null) _refused.Remove(_chosen); }
        Build();
    }

    /// <summary>Chooses a line of the list.</summary>
    public void Choose(int line) { if (line >= 0 && line < _saves.Length) Choose(_saves[line].File); }

    // ---- The page ----

    // Again when the size of the text changes so much that everything has to move closer together, and when there is another save.
    private void Build()
    {
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        _question = null;
        _rows.Clear();
        _tight = Menu.Tight;
        _saves = Saves.Shelf.List();
        if (Chosen == null) _chosen = _saves.FirstOrDefault()?.File;
        (Control root, VBoxContainer body) = Menu.Screen("above", battle != null ? T("Saved matches") : T("Your matches"), battle != null, battle != null ? Menu.OverBattle : 0.58f);
        AddChild(root);
        if (battle == null) KeptPages.Keys(body, Kept.Saves, page => Page?.Invoke(page));
        HBoxContainer both = Menu.Row(body, _tight ? 12 : 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, _tight ? 8 : 12, 0, true, 24, _tight ? 16 : 22);
        if (battle != null) AddName(panel);
        if (_saves.Length == 0) AddNothing(panel); else AddList(panel);
        _about = Menu.Panel(both, _tight ? 7 : 10, _tight ? 540 : 600, false, 26, _tight ? 18 : 26);
        _about.GetParent<Control>().Visible = _saves.Length > 0;
        ShowChosen();

        HBoxContainer foot = Menu.Row(body, 18);
        Menu.Key(foot, T("Back"), () => Closed?.Invoke(), 170, 56, size: 22, icon: "back");
        _foot = RecordScreen.Cut(Menu.Words(foot, "", 18));
        ShowFoot();
    }

    private void ShowFoot()
    {
        _foot!.Text = Shown(_said);
        _foot.AddThemeColorOverride("font_color", _said == "" ? Soft : _trouble ? Bad : Look.Good);
    }

    private void AddName(VBoxContainer into)
    {
        HBoxContainer row = Menu.Row(into, 14);
        Menu.Tag(row, T("Name"), Menu.Gold, 21);
        _field = new LineEdit { Text = _name, MaxLength = 40, CustomMinimumSize = new Vector2(200, 50), SizeFlagsHorizontal = SizeFlags.ExpandFill, CaretBlink = true, SelectAllOnFocus = true, Name = "NameField" };
        Dress(_field, 21);
        _field.TextChanged += text => { _name = text; _save!.Disabled = SaveShelf.Clean(text) == ""; };
        _field.TextSubmitted += _ => AskToSave();
        row.AddChild(_field);
        _save = Menu.Key(row, T("Save"), AskToSave, 190, 50, Menu.Kind.Main, 24, "disk");
        _save.Disabled = SaveShelf.Clean(_name) == "";
        Menu.Line(into);
    }

    /// <summary>The look of a field to type in.</summary>
    internal static void Dress(LineEdit field, int size)
    {
        var ground = new StyleBoxFlat { BgColor = new Color("06121a"), BorderColor = new Color("4d6472"), ContentMarginLeft = 14, ContentMarginRight = 14 };
        ground.SetBorderWidthAll(1);
        ground.SetCornerRadiusAll(3);
        var lit = (StyleBoxFlat)ground.Duplicate();
        lit.BorderColor = Menu.Sea;
        field.AddThemeStyleboxOverride("normal", ground);
        field.AddThemeStyleboxOverride("focus", lit);
        field.AddThemeFontOverride("font", Look.Strong);
        field.AddThemeFontSizeOverride("font_size", size);
        field.AddThemeColorOverride("font_color", Menu.Ink);
        field.AddThemeColorOverride("caret_color", Menu.Gold);
        field.AddThemeColorOverride("selection_color", new Color("1f6f9c"));
    }

    private void AddNothing(VBoxContainer into)
    {
        Menu.Gap(into);
        VBoxContainer words = Menu.Column(into, 8);
        words.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        Menu.Heading(words, T("Nothing saved yet"), 40).HorizontalAlignment = HorizontalAlignment.Center;
        Menu.Gap(into);
    }

    private void AddList(VBoxContainer into)
    {
        (_scroll, VBoxContainer list) = RecordScreen.Scroll(into, 5);
        var group = new ButtonGroup();
        foreach (SaveEntry save in _saves)
        {
            Button key = _rows[save.File] = Menu.Key(list, "", () => Choose(save.File), 0, _tight ? 62 : 70, option: true);
            (key.ButtonGroup, key.ClipContents) = (group, true);
            key.SetPressedNoSignal(save.File == _chosen);
            key.GuiInput += input => { if (input is InputEventMouseButton { DoubleClick: true, Pressed: true, ButtonIndex: MouseButton.Left }) Callable.From(LoadChosen).CallDeferred(); };
            Fill(key, save);
        }
        Callable.From(ShowRow).CallDeferred();
    }

    private void ShowRow() { if (_chosen != null && _rows.TryGetValue(_chosen, out Button? row) && IsInstanceValid(row) && IsInstanceValid(_scroll)) _scroll!.EnsureControlVisible(row); }

    // One line of the list: both flags, the name and who plays where, and at the right how long it has been going on and when it was saved.
    private void Fill(Button into, SaveEntry save)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["left", "right"]) edges.AddThemeConstantOverride("margin_" + side, 14);
        into.AddChild(edges);
        HBoxContainer row = Menu.Row(edges, _tight ? 10 : 14);
        if (WrongWith(save) != "") row.Modulate = new Color(1, 1, 1, 0.55f);
        Vector2 flag = _tight ? new(50, 32) : new(60, 39);
        if (save.Head is { } head)
        {
            Flag(row, head.Players[head.Me].Country, flag);
            Flag(row, Enemy(head)?.Country, flag);
        }
        else
        {
            var room = new CenterContainer { CustomMinimumSize = new Vector2(flag.X * 2 + (_tight ? 10 : 14), 0), MouseFilter = MouseFilterEnum.Ignore };
            row.AddChild(room);
            Menu.Sign(room, "warning", 32, Bad);
        }
        VBoxContainer words = Menu.Column(row, 0, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        RecordScreen.Cut(Menu.Words(words, Saves.NameOf(save), 21, Menu.Ink, Look.Strong));
        RecordScreen.Cut(Menu.Words(words, save.Head is { } facts ? Menu.Facts(Sides(facts), facts.Map) : WrongWith(save), 18, Soft));
        if (Kind(save) is { } kind) Menu.Tag(row, kind, WrongWith(save) != "" ? Bad : save.Ended ? Menu.Quiet : Menu.Sea, 18);
        VBoxContainer when = Menu.Column(row, 0);
        when.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        RecordScreen.Right(Menu.Words(when, save.Head is { } played ? Saves.TimeOf(played) : "", 21, Menu.Gold, Look.Strong), 126);
        RecordScreen.Right(Menu.Words(when, Records.Moment(save.Head?.Saved ?? save.Changed), 18, Soft), 126);
    }

    private string? Kind(SaveEntry save) => _refused.ContainsKey(save.File) ? T("Cannot be loaded") : save.Trouble switch { SaveTrouble.OtherVersion => T("Other version"), SaveTrouble.None => null, _ => T("Damaged") } ?? (save.Ended ? T("Played to its end") : save.Head?.Kind switch { SaveKind.Quick => T("Quick"), SaveKind.Auto => T("Auto"), _ => null });

    internal static void Flag(HBoxContainer into, string? country, Vector2 size)
    {
        Control flag = Nation.Find(country) is { } nation ? new PauseScreen.FlagFrame(nation) : new Control { MouseFilter = MouseFilterEnum.Ignore };
        flag.CustomMinimumSize = size;
        into.AddChild(flag);
    }

    internal static SavedPlace? Enemy(SaveHead head) => head.Players.FirstOrDefault(p => p.Side != head.Players[head.Me].Side);
    internal static SavedPlace[] Enemies(SaveHead head) => [.. head.Players.Where(p => p.Side != head.Players[head.Me].Side)];

    /// <summary>The colour that he has in the match, with the switch of the settings too.</summary>
    internal static Color Shade(int? chosen, int plain) => Game.Sides.Ink(Game.Sides.Shade(Settings.Has(Habit.PlainSides) ? plain : chosen ?? plain));

    /// <summary>Who plays against whom: "Egypt vs Russia", or "Egypt and 1 ally vs 6 enemies".</summary>
    internal static string Sides(SaveHead head)
    {
        if (head.Mission != "") return T(head.Mission);
        SavedPlace[] enemies = Enemies(head);
        int allies = head.Players.Length - enemies.Length - 1;
        string own = RecordScreen.NameOf(0, head.Players[head.Me].Country ?? "");
        own = allies > 0 ? P(allies, $"{own} and {allies} ally", $"{own} and {allies} allies") : Shown(own);
        return enemies.Length == 0 ? own : enemies.Length == 1 ? T($"{own} vs {RecordScreen.NameOf(0, enemies[0].Country ?? "")}") : P(enemies.Length, $"{own} vs {enemies.Length} enemies", $"{own} vs {enemies.Length} enemies");
    }

    internal static string Levels(SaveHead head)
    {
        SavedPlace[] enemies = Enemies(head);
        string?[] levels = [.. enemies.Select(e => e.Computer).Where(l => l != null).Distinct().OrderBy(l => Array.IndexOf(Enum.GetNames<BotLevel>(), l))];
        string level = levels.Length == 0 ? "" : levels.Length == 1 ? levels[0]! : T($"{levels[0]} to {levels[^1]}", "levels");
        if (enemies.Length == 1) return levels.Length == 0 ? T("Another player") : head.Mode == Record.PlayedMatch.Survival ? T($"The waves, {level}") : T($"The computer, {level}");
        int teams = enemies.Select(e => e.Side).Distinct().Count();
        return Menu.Facts(P(teams, $"{enemies.Length} on {teams} team", $"{enemies.Length} on {teams} teams"), level);
    }
    private string WrongWith(SaveEntry save) => _refused.TryGetValue(save.File, out string? said) ? said : Saves.Say(save.Trouble, save.Head);

    private void Choose(string file)
    {
        _chosen = file;
        if (_rows.TryGetValue(file, out Button? row)) row.ButtonPressed = true;
        ShowRow();
        ShowChosen();
        if (_said != "") { _said = ""; ShowFoot(); }
    }

    // ---- The chosen one ----

    private void ShowChosen()
    {
        VBoxContainer into = _about!;
        foreach (Node old in into.GetChildren()) { into.RemoveChild(old); old.QueueFree(); }
        // Its picture, or the shore from above.
        var frame = new AspectRatioContainer { Ratio = 16f / 9, StretchMode = AspectRatioContainer.StretchModeEnum.WidthControlsHeight, AlignmentVertical = AspectRatioContainer.AlignmentMode.Begin, CustomMinimumSize = new Vector2(0, ((_tight ? 540 : 600) - 52) * 9 / 16), MouseFilter = MouseFilterEnum.Ignore };
        into.AddChild(frame);
        Texture2D? shot = Chosen is { } picked ? SavePicture.Read(picked.Picture) : null;
        var picture = new TextureRect { Texture = shot ?? GD.Load<Texture2D>("res://assets/menu/loading.webp"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, Name = "Shot" };
        if (shot == null) picture.Modulate = new Color(1, 1, 1, 0.35f);
        frame.AddChild(picture);
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = new Color("8c7440"), BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        picture.AddChild(edge);
        if (Chosen is not { } save) { Menu.Gap(into); return; }

        RecordScreen.Cut(Menu.Heading(into, Saves.NameOf(save), 30)).Name = "Title";
        string wrong = WrongWith(save);
        if (wrong != "")
        {
            Label words = Menu.Words(into, wrong, 20, Bad, wrap: 300);
            (words.Name, words.SizeFlagsHorizontal) = ("Wrong", SizeFlags.ExpandFill); // no text
        }
        if (save.Head is { } head)
        {
            if (Enemies(head).Length == 1 && Nation.Find(head.Players[head.Me].Country) is { } own && Enemy(head) is { } enemy && Nation.Find(enemy.Country) is { } other)
            {
                HBoxContainer sides = Menu.Row(into, 12);
                Side(sides, own, Shade(head.Players[head.Me].Colour, 0));
                Menu.Heading(sides, T("vs"), 22, Menu.Quiet);
                Side(sides, other, Shade(enemy.Colour, 1));
            }
            else Menu.Words(into, Sides(head), 21, Menu.Ink, Look.Strong);
            Menu.Line(into);
            Fact("flag", T("Map"), MapName.Full(head.Map));
            Fact("base", T("Match"), RecordScreen.NameOf(3, head.Mode));
            Fact("person", Enemies(head).Length > 1 ? T("Enemies") : T("Enemy"), Levels(head));
            Fact("clock", T("Time"), Saves.TimeOf(head));
            if (save.Ended) Fact("best", T("Record"), T("Played to its end. It does not count again"));
        }
        else { Menu.Line(into); Fact("folder", T("File"), save.File); }
        Fact("disk", T("Saved", "date"), Records.DayAndTime(save.Head?.Saved ?? save.Changed));
        Menu.Gap(into);
        HBoxContainer keys = Menu.Row(into, 14);
        Button load = Menu.Key(keys, T("Load"), LoadChosen, 0, 58, Menu.Kind.Main, 26, "play");
        (load.SizeFlagsHorizontal, load.Disabled) = (SizeFlags.ExpandFill, wrong != "");
        Menu.Key(keys, T("Delete"), AskToDelete, 190, 58, Menu.Kind.Danger, 22);

        void Fact(string icon, string name, string text)
        {
            HBoxContainer line = Menu.Row(into, 12);
            Menu.Sign(line, icon, 22, Menu.Sea);
            Menu.Tag(line, name).CustomMinimumSize = new Vector2(78, 0);
            RecordScreen.Cut(Menu.Words(line, text, 20));
        }

        static void Side(HBoxContainer sides, Nation nation, Color colour)
        {
            Flag(sides, nation.Id, new Vector2(56, 36));
            RecordScreen.Cut(Menu.Heading(sides, nation.Name, 22, colour));
        }
    }

    private void LoadChosen() { if (_question == null && Chosen is { } save && WrongWith(save) == "") Load?.Invoke(save.File); }

    // ---- Questions ----

    private void AskToSave()
    {
        string name = SaveShelf.Clean(_name);
        if (_question != null || name == "" || battle == null) return;
        if (Saves.Shelf.Named(name) is not { } old) { Save?.Invoke(name); return; }
        Ask(T("Replace the save?"), T($"\"{old.Head!.Name}\", {Sides(old.Head)}, {Saves.TimeOf(old.Head)}, saved on {Records.Moment(old.Head.Saved)}."), T("Replace"), () => Save?.Invoke(name));
    }

    /// <summary>Nothing is deleted without this question.</summary>
    public void AskToDelete()
    {
        if (_question != null || Chosen is not { } save) return;
        Ask(T("Delete this save?"), save.Head is { } head ? T($"\"{Saves.NameOf(save)}\", {Sides(head)}, {Saves.TimeOf(head)}.\nIt cannot be brought back.") : T($"\"{Saves.NameOf(save)}\".\nIt cannot be brought back."), T("Delete"), () => Delete(save.File));
    }

    private void Ask(string title, string text, string yes, Action act)
    {
        _field?.ReleaseFocus();
        (_question, VBoxContainer body) = Menu.Question(this, title, 760, Keep);
        Menu.Words(body, text, 21, wrap: 690);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, yes, () => { Keep(); act(); }, 280, 58, Menu.Kind.Danger, 24);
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
        int line = Array.FindIndex(_saves, s => s.File == file);
        bool gone = Saves.Shelf.Delete(file);
        (_said, _trouble) = (gone ? "" : T("Could not delete it. Try again."), !gone);
        // The next one in the list is chosen then.
        if (gone) { _refused.Remove(file); _chosen = _saves.ElementAtOrDefault(line + 1 < _saves.Length ? line + 1 : line - 1)?.File; }
        Callable.From(Build).CallDeferred();
    }

    // Esc closes the question first, then the page. While a name is written the other keys belong to it.
    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true } key) return;
        bool writing = _field != null && IsInstanceValid(_field) && _field.HasFocus();
        switch (key.PhysicalKeycode)
        {
            case Key.Escape when _question != null: Keep(); break;
            case Key.Escape: Closed?.Invoke(); break;
            case Key.Delete when !writing: AskToDelete(); break;
            // Not when it is still held down, or pressed once more, from writing the name.
            case Key.Enter or Key.KpEnter when !writing && _question == null: if (!key.Echo && _said == "") LoadChosen(); break;
            case Key.Up or Key.Down when !writing && _question == null: Choose(Math.Clamp(Array.FindIndex(_saves, s => s.File == _chosen) + (key.PhysicalKeycode == Key.Up ? -1 : 1), 0, Math.Max(0, _saves.Length - 1))); break;
            default: return;
        }
        GetViewport()?.SetInputAsHandled();
    }
}
