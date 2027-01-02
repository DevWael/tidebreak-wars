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
    public event Action? Play;
    /// <summary>The name of a file.</summary>
    public event Action<string>? Load;
    /// <summary>The name of a file: it goes on with the friends who were in it.</summary>
    public event Action<string>? Together;
    /// <summary>The name that the player gives.</summary>
    public event Action<string>? Save;

    private SaveEntry[] _saves = [];
    private string? _chosen; // the file
    private readonly Dictionary<string, string> _refused = []; // what turned out to be wrong with a file when it was loaded
    private string _name = battle == null ? "" : FirstName(battle);
    private string _said = "";
    private bool _trouble, _tight;
    private Control? _question;
    private LineEdit? _field;
    private Button? _save, _load;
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
        (_question, _save, _load) = (null, null, null);
        _rows.Clear();
        _tight = Menu.Tight;
        _saves = Saves.Shelf.List();
        if (Chosen == null) _chosen = _saves.FirstOrDefault()?.File;
        (Control root, VBoxContainer body) = Menu.Screen(Bare ? "ebb" : "above", battle != null ? T("Saved matches") : T("Your matches"), battle != null, battle != null ? Menu.OverBattle : Bare ? KeptPages.Bright : 0.58f);
        AddChild(root);
        if (battle == null) KeptPages.Keys(body, Kept.Saves, page => Page?.Invoke(page));
        if (Bare)
        {
            KeptPages.Nothing(body, T("Nothing saved yet"));
            SlabFoot only = SlabFoot.Under(body, () => Closed?.Invoke());
            _foot = RecordScreen.Cut(Menu.Words(only.Keys, "", Kit.Small));
            only.Begin(T("Play"), () => Play?.Invoke());
            ShowFoot();
            return;
        }
        HBoxContainer both = Menu.Row(body, _tight ? 12 : 18);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        VBoxContainer panel = Menu.Panel(both, _tight ? 8 : 12, 0, true, 24, _tight ? 16 : 22);
        if (battle != null) AddName(panel);
        if (_saves.Length == 0) AddNothing(panel); else AddList(panel);
        _about = Menu.Panel(both, _tight ? 10 : 14, Aside, false, 26, _tight ? 18 : 26);
        _about.GetParent<Control>().Visible = _saves.Length > 0;

        SlabFoot steel = SlabFoot.Under(body, () => Closed?.Invoke());
        HBoxContainer foot = steel.Keys;
        _foot = RecordScreen.Cut(Menu.Words(foot, "", Kit.Small));
        // What he came for is the golden key. The other one stands small beside what it belongs to.
        if (naming) _save = steel.Begin(T("Save"), AskToSave);
        else if (_saves.Length > 0) _load = steel.Begin(T("Load"), GoldenChosen);
        if (_save != null) _save.Disabled = SaveShelf.Clean(_name) == "";
        ShowChosen();
        ShowFoot();
    }

    /// <summary>Opened from the first screen, and nothing is saved.</summary>
    private bool Bare => battle == null && _saves.Length == 0;

    private int Aside => _tight ? 600 : 700;

    private void ShowFoot()
    {
        _foot!.Text = Shown(_said);
        _foot.AddThemeColorOverride("font_color", _said == "" ? Kit.Quiet : _trouble ? Kit.Warning : Kit.Ally);
    }

    private void AddName(VBoxContainer into)
    {
        HBoxContainer row = Menu.Row(into, 14);
        Menu.Tag(row, T("Name"), Kit.Rest, Kit.Text);
        _field = new LineEdit { Text = _name, MaxLength = 40, CustomMinimumSize = new Vector2(200, Kit.High), SizeFlagsHorizontal = SizeFlags.ExpandFill, CaretBlink = true, SelectAllOnFocus = true, Name = "NameField" };
        Dress(_field, Kit.Text);
        _field.TextChanged += text => { _name = text; _save!.Disabled = SaveShelf.Clean(text) == ""; };
        _field.TextSubmitted += _ => AskToSave();
        row.AddChild(_field);
        if (!naming) _save = Menu.Key(row, T("Save"), AskToSave, 190, Kit.High, size: Kit.Text, icon: "disk");
        Menu.Line(into);
    }

    /// <summary>The look of a field to type in.</summary>
    internal static void Dress(LineEdit field, int size)
    {
        var ground = new StyleBoxFlat { BgColor = Look.Dark, BorderColor = new Color(Kit.Chosen, 0.35f), ContentMarginLeft = 14, ContentMarginRight = 14 };
        ground.SetBorderWidthAll(1);
        ground.SetCornerRadiusAll(3);
        var lit = (StyleBoxFlat)ground.Duplicate();
        lit.BorderColor = Kit.Chosen;
        field.AddThemeStyleboxOverride("normal", ground);
        field.AddThemeStyleboxOverride("focus", lit);
        field.AddThemeFontOverride("font", Look.Strong);
        field.AddThemeFontSizeOverride("font_size", size);
        field.AddThemeColorOverride("font_color", Kit.Rest);
        field.AddThemeColorOverride("caret_color", Kit.Chosen);
        field.AddThemeColorOverride("selection_color", new Color(Kit.Chosen, 0.35f));
    }

    private void AddNothing(VBoxContainer into)
    {
        Menu.Gap(into);
        VBoxContainer words = Menu.Column(into, 8);
        words.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        Menu.Heading(words, T("Nothing saved yet"), Kit.Page).HorizontalAlignment = HorizontalAlignment.Center;
        Menu.Gap(into);
    }

    private void AddList(VBoxContainer into)
    {
        (_scroll, VBoxContainer list) = RecordScreen.Scroll(into, 5, true);
        var group = new ButtonGroup();
        foreach (SaveEntry save in _saves)
        {
            Button key = _rows[save.File] = Menu.Key(list, "", () => Choose(save.File), 0, _tight ? 62 : 70, option: true);
            (key.ButtonGroup, key.ClipContents) = (group, true);
            key.SetPressedNoSignal(save.File == _chosen);
            key.GuiInput += input => { if (input is InputEventMouseButton { DoubleClick: true, Pressed: true, ButtonIndex: MouseButton.Left }) Callable.From(GoldenChosen).CallDeferred(); };
            Fill(key, save);
        }
        Callable.From(ShowRow).CallDeferred();
    }

    private void ShowRow() { if (_chosen != null && _rows.TryGetValue(_chosen, out Button? row) && IsInstanceValid(row) && IsInstanceValid(_scroll)) _scroll!.EnsureControlVisible(row); }

    // One line of the list: both flags, the name and the coast, and at the right how long it has been going on and when it was saved.
    private void Fill(Button into, SaveEntry save)
    {
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (string side in (ReadOnlySpan<string>)["left", "right"]) edges.AddThemeConstantOverride("margin_" + side, 14);
        into.AddChild(edges);
        HBoxContainer row = Menu.Row(edges, _tight ? 10 : 14);
        if (WrongWith(save) != "") row.Modulate = new Color(1, 1, 1, KeptPages.Faint);
        KeptPages.Flags(row, save.Head);
        VBoxContainer words = Menu.Column(row, 0, true);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (save.Head != null) RecordScreen.Cut(Menu.Words(words, Saves.NameOf(save), Kit.Text, Kit.Rest, Look.Strong));
        if (WrongWith(save) is { Length: > 0 } wrong) KeptPages.Reason(words, wrong);
        else RecordScreen.Cut(Menu.Words(words, Menu.Facts(MapName.Full(save.Head!.Map), KeptPages.Beside(save.Head)), Kit.Small, Kit.Quiet));
        if (save.Ended && WrongWith(save) == "") Menu.Tag(row, T("Played to its end"), Kit.Quiet, Kit.Small);
        VBoxContainer when = Menu.Column(row, 0);
        when.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        RecordScreen.Right(Menu.Words(when, save.Head is { } played ? Saves.TimeOf(played) : "", Kit.Text, Kit.Rest, Look.Strong), 126);
        RecordScreen.Right(Menu.Words(when, Records.Moment(save.Head?.Saved ?? save.Changed), Kit.Small, Kit.Quiet), 126);
    }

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
        if (enemies.Length == 1) return levels.Length == 0 ? T("Another player") : head.Mode == Record.PlayedMatch.Survival ? T($"The waves, {level}") : head.Mode == Record.PlayedMatch.Isle ? T($"The walking island, {level}") : T($"The computer, {level}");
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
        // Its picture, or the map from above. Of a broken file there is only a sign.
        Texture2D? shot = Chosen is { } picked ? SavePicture.Read(picked.Picture) : null;
        TextureRect picture = shot == null && Chosen?.Head is { } seen && MapFile.Knows(seen.Map) ? new MapPicture(seen.Map, CoastWork.Page.List) { Name = "Shot" } // no text
            : new TextureRect { Texture = shot, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, Name = "Shot" }; // no text
        (picture.CustomMinimumSize, picture.SizeFlagsVertical) = (new Vector2(0, 230), SizeFlags.ExpandFill); // it takes all the room that the facts leave
        into.AddChild(picture);
        var edge = new ReferenceRect { EditorOnly = false, BorderColor = Kit.Corner, BorderWidth = 2, MouseFilter = MouseFilterEnum.Ignore };
        edge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        picture.AddChild(edge);
        if (Chosen is { Head: null })
        {
            var middle = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
            middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            picture.AddChild(middle);
            Menu.Sign(middle, "warning", 120, new Color(Kit.Warning, 0.7f)); // no text
        }
        if (Chosen is not { } save) return;
        if (save.Head is { } head) KeptPages.Facts(into, head, WrongWith(save) != "");
        if (save.Head is { IsForFriends: true } ours) KeptPages.Fact(into, "person", Menu.Facts([.. ours.Friends!.Where(f => f.Player != ours.Me).Select(f => f.Name)]), T("Friends")); // no text
        if (save.Head == null) KeptPages.Fact(into, "folder", save.File); // no text
        HBoxContainer keys = Menu.Row(into, 14);
        if (naming && !WithFriends) _load = Menu.Key(keys, T("Load"), LoadChosen, 190, Kit.High, size: Kit.Text);
        if (_load != null) _load.Disabled = WrongWith(save) != "";
        if (_load != null && battle == null)
        {
            // With friends it goes on with them, and beside that alone.
            _load.Text = Shown(ForFriends ? T("PLAY TOGETHER") : T("Load")).Caps();
            _load.AddThemeFontSizeOverride("font_size", Menu.Letters(_load.Text, Kit.Vast, SlabFoot.Wide - 72, Look.Title, true)); // no text
            if (ForFriends) { Button alone = Menu.Key(keys, T("Play alone"), LoadChosen, 210, Kit.High, size: Kit.Text); (alone.Name, alone.Disabled) = ("Alone", _load.Disabled); } // no text
        }
        Menu.Gap(keys);
        Menu.Key(keys, T("Delete"), AskToDelete, 190, Kit.High, Menu.Kind.Danger, Kit.Text);
    }

    // Another match would take him out of the one with his friends, and a click on a row would be enough.
    private bool WithFriends => battle is { Together: not null };
    private bool ForFriends => battle == null && Chosen is { Head.IsForFriends: true };
    private void GoldenChosen() { if (!ForFriends) LoadChosen(); else if (_question == null && Chosen is { } save && WrongWith(save) == "") Together?.Invoke(save.File); }
    private void LoadChosen() { if (_question == null && !WithFriends && Chosen is { } save && WrongWith(save) == "") Load?.Invoke(save.File); }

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
        Menu.Words(body, text, Kit.Text, wrap: 690);
        Menu.Line(body);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, yes, () => { Keep(); act(); }, 280, Kit.High, Menu.Kind.Danger, Kit.Text);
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
            case Key.Enter or Key.KpEnter when !writing && _question == null: if (!key.Echo && _said == "") GoldenChosen(); break;
            case Key.Up or Key.Down when !writing && _question == null: Choose(Math.Clamp(Array.FindIndex(_saves, s => s.File == _chosen) + (key.PhysicalKeycode == Key.Up ? -1 : 1), 0, Math.Max(0, _saves.Length - 1))); break;
            default: return;
        }
        GetViewport()?.SetInputAsHandled();
    }
}
