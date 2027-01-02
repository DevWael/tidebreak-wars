using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// The code of a table: how it stands there and is copied, and how a friend types or pastes it. docs/far-friends.md
public sealed partial class TogetherScreen
{
    // ---- At the table ----

    private Button? _copy, _who;
    private string _codeStood = "";

    /// <summary>The code that a friend types, wherever he is. A press anywhere on it copies it. Under the mouse stands the address of this computer, for a house without internet.</summary>
    private void AddCode()
    {
        (_copy, _who) = (null, null);
        if (_code4 == null && _session?.Code == null) return;
        _codeStood = CodeShown;
        _copy = _foot.Small(_codeStood == "" ? "··· ···" : _codeStood, "", () => FarDoor.Copy(_copy!, CodeShown)); // no text
        (_copy.Name, _copy.TextDirection, _copy.Disabled) = ("Copy", TextDirection.Ltr, _codeStood == ""); // no text
        SlabFoot.Enlarge(_copy);
        _copy.AddThemeColorOverride("font_color", Kit.Chosen); // it is what a friend needs // no text
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) _copy.GetThemeStylebox(state).ContentMarginBottom = 24; // no text
        Label says = Slab.Under(_copy, T("Copy").Caps(), 4, 4, 6, Kit.Rest, Look.Strong);
        (says.Name, says.HorizontalAlignment) = ("CopySays", HorizontalAlignment.Center); // no text
        if (_code4 == null && HouseCall.Own() is { } own && IsHost) _copy.TooltipText = $"{T("Address")}: {own}{(_session!.Port == UdpCarrier.UsualPort ? "" : $":{_session.Port}")}"; // no text
        if (!IsHost) return;
        Sign("NewCode", "again", T("New code"), false, () => { FarDoor.Forget(); _session!.NewCode(); ShowTable(); }); // no text
        Sign("KeepCode", "pin", T("Keep this code for the next evenings"), FarDoor.Keeps, () => { FarDoor.KeepOwn(_session!.Code, !FarDoor.Keeps); ShowTable(); }); // no text
        // Who may come in. One press changes it, and it stays for the next table.
        bool near = _session!.Near, shut = _session.OnlyKnown;
        bool open = _session.Open;
        if (open) shut = false;
        _who = SlabFoot.ShrinksToSign(_foot.Small(open ? T("Everybody") : shut ? T("Only known friends") : near ? T("Everybody near me") : T("Only with the code"), open ? "globe" : !shut && near ? "home" : "lock", NextWho)); // no text
        (_who.Name, _who.TooltipText) = ("Who", T("Who may join")); // no text
        if (open || _session.CanBeOpen)
        {
            Button who = _who;
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) who.GetThemeStylebox(state).ContentMarginBottom = 24; // no text
            Label asks = Slab.Under(who, T("Who may join"), 16, 8, 6, Kit.Rest, Look.Strong);
            asks.Name = "WhoSays"; // no text
            who.Resized += () => asks.Visible = who.Text != "";     // as a sign alone it has no room for it
        }
        _wasShut = shut;
        if (open) Sign("MayWatch", FarDoor.MayWatch ? "eye" : "eye-off", T("Others may watch"), FarDoor.MayWatch, () => { FarDoor.MayWatch = !FarDoor.MayWatch; _session.SetOpen(true, FarDoor.MayWatch); ShowTable(); }); // no text

        void Sign(string name, string icon, string says, bool lit, Action press)
        {
            Button key = _foot.Small("", icon, press, lit);
            (key.Name, key.TooltipText, key.Disabled) = (name, says, _codeStood == "" && name != "MayWatch");
        }
    }

    private bool _wasShut;
    private void FollowCode()
    {
        if (!_stands || _window != null || _copy == null || _code4 != null || Input.IsMouseButtonPressed(MouseButton.Left)) return;
        if (_codeStood == CodeShown && _wasShut == (_session!.OnlyKnown && !_session.Open)) return;
        if (IsHost && _session!.IsCodeReady) FarDoor.KeepOwn(_session.Code, FarDoor.Keeps);
        ShowTable();
    }

    private string CodeShown => _code4 ?? (_session is { IsCodeReady: true, Code: { } code } ? code.Text : "");
    private string? _code4;
    /// <summary>For pictures: they show no real code.</summary>
    internal void PretendCode(string code) => _code4 = code;

    // ---- Where a friend comes in ----

    private Button? _join;
    private string _typed = "";

    private void AddField(string typed)
    {
        _join = _foot.Small(T("JOIN"), "door", () => { if (Pad.InUse) OpenDigits(); else JoinTyped(); }); // no text
        (_join.Name, _join.Disabled) = ("JoinTyped", typed.Trim() == "" && !Pad.InUse); // no text
        _address = Letters(_foot.Keys, "AddressField", _typed = typed, 60, T("Code"), Kit.Title); // no text
        (_address.CustomMinimumSize, _address.VirtualKeyboardType) = (new Vector2(190, Kit.High), LineEdit.VirtualKeyboardTypeEnum.Number);
        _address.TextDirection = TextDirection.Ltr;
        _foot.Keys.MoveChild(_address, _join.GetIndex());
        Button paste = _foot.Small(T("Paste"), "paste", Paste); // no text
        paste.Name = "Paste"; // no text
        _foot.Keys.MoveChild(paste, _join.GetIndex());
        _address.TextSubmitted += _ => JoinTyped();
        _address.TextChanged += Typed;
        _ways.AddRange([_join, paste]);
    }

    // The gap comes by itself, a group that no code has is told at once, and the last digit goes to the table.
    private void Typed(string text)
    {
        bool grew = text.Length > _typed.Length || TableCode.Digits(text).Length > TableCode.Digits(_typed).Length;
        if (TableCode.IsMeant(text))
        {
            string digits = TableCode.Digits(text);
            bool wrong = digits.Length > TableCode.Length || digits.Length >= 3 && !TableCode.HasRhythm(digits[..3]) || digits.Length == TableCode.Length && !TableCode.HasRhythm(digits[3..]);
            string shown = digits.Length > 3 ? $"{digits[..3]} {digits[3..]}" : digits; // no text
            if (shown != text) { bool end = _address!.CaretColumn >= text.Length; int at = _address.CaretColumn; _address.Text = shown; _address.CaretColumn = end ? shown.Length : at; }
            _address!.AddThemeColorOverride("font_color", wrong ? Kit.Warning : Kit.Rest); // no text
            string said = wrong ? T("No code has these digits") : "";
            if (_said != said) { _said = said; ShowFoot(); }
            _typed = shown;
            _join!.Disabled = _session != null;
            if (!wrong && grew && digits.Length == TableCode.Length) JoinTyped();
            return;
        }
        _typed = text;
        _address!.AddThemeColorOverride("font_color", Kit.Rest); // no text
        // A whole message was put into the field.
        if (grew && text.Length > 8 && TableCode.Read(text) is { } inside) { GoWith(inside.Text); return; }
        _join!.Disabled = text.Trim() == "" && !Pad.InUse || _session != null;
    }

    /// <summary>What a friend has sent. The clipboard is read only when somebody asks for it.</summary>
    private void Paste()
    {
        if (_session != null || _finds) return;
        if (TableCode.Read(DisplayServer.ClipboardGet()) is { } sent) { GoWith(sent.Text); return; }
        _said = T("There is no code in it");
        ShowFoot();
    }

    public override void _Input(InputEvent input)
    {
        base._Input(input);
        if (input is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Y } && _window == null && _letters == null) { if (CopyOrPaste(_stands)) GetViewport().SetInputAsHandled(); return; }
        if (input is not InputEventKey { Pressed: true, Echo: false } key || !(key.CtrlPressed || key.MetaPressed) || key.AltPressed || _window != null) return;
        Key pressed = key.Keycode is Key.C or Key.V ? key.Keycode : key.PhysicalKeycode; // on an Arabic keyboard they have other letters
        bool types = GetViewport().GuiGetFocusOwner() is LineEdit field && (field != _address || TableCode.Read(DisplayServer.ClipboardGet()) == null);
        if (pressed is not (Key.C or Key.V) || types || pressed == Key.C != _stands) return;
        if (CopyOrPaste(pressed == Key.C)) GetViewport().SetInputAsHandled();
    }

    private bool CopyOrPaste(bool copies)
    {
        if (!copies) { if (_address == null || _session != null) return false; Paste(); return true; }
        if (_copy is not { Disabled: false }) return false;
        FarDoor.Copy(_copy, CodeShown);
        return true;
    }

    private void GoWith(string code)
    {
        CloseDigits();
        if (_address == null) return;
        _address.Text = _typed = code;
        _address.AddThemeColorOverride("font_color", Kit.Rest); // no text
        JoinTyped();
    }

    // ---- A controller has no keys with digits ----

    private Control? _letters;
    private string _spelled = "";

    private void OpenDigits()
    {
        if (_letters != null || _session != null || _finds) return;
        _spelled = "";
        (_letters, VBoxContainer body) = Menu.Window(this, T("Code"), 560, CloseDigits);
        _letters.Name = "Digits"; // no text
        _letters.AddChild(new LanguageWindow.OnEsc(CloseDigits));
        Label shown = Menu.Words(body, "", Kit.Great, Kit.Chosen, Look.Strong);
        (shown.Name, shown.HorizontalAlignment, shown.TextDirection) = ("Spelled", HorizontalAlignment.Center, TextDirection.Ltr); // no text
        var board = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ShrinkCenter, LayoutDirection = LayoutDirectionEnum.Ltr };
        foreach (string way in (ReadOnlySpan<string>)["h_separation", "v_separation"]) board.AddThemeConstantOverride(way, 10); // no text
        body.AddChild(board);
        foreach (char digit in "123456789") Menu.Key(board, $"{digit}", () => Spell(digit), 130, Kit.High, size: Kit.Title).Name = $"Digit{digit}"; // no text
        Menu.Key(board, "", () => { if (_spelled != "") _spelled = _spelled[..^1]; Say(); }, 130, Kit.High, icon: "back").Name = "Less"; // no text
        Menu.Key(board, "0", () => Spell('0'), 130, Kit.High, size: Kit.Title).Name = "Digit0"; // no text
        Menu.Key(board, "", Paste, 130, Kit.High, icon: "paste").Name = "Pasted"; // no text
        if (TableCode.Read(FarDoor.Last) is { } last) Menu.Key(Menu.Row(body, 0), last.Text, () => GoWith(last.Text), 410, Kit.High, icon: "again").Name = "LastOne"; // no text
        Say();
        Reach(_letters);
        board.GetChild<Button>(0).GrabFocus();

        void Say() { string all = _spelled.PadRight(TableCode.Length, '_'); shown.Text = $"{all[..3]} {all[3..]}"; } // no text
        void Spell(char digit)
        {
            string next = _spelled + digit;
            // No code has such a group, so this digit is a wrong one.
            if (next.Length % 3 == 0 && !TableCode.HasRhythm(next[^3..])) { shown.AddThemeColorOverride("font_color", Kit.Warning); return; } // no text
            _spelled = next;
            shown.AddThemeColorOverride("font_color", Kit.Chosen); // no text
            Say();
            if (_spelled.Length == TableCode.Length) GoWith(_spelled);
        }
    }

    private void CloseDigits()
    {
        if (_letters == null) return;
        _letters.QueueFree();
        _letters = null;
        Reach(this);
        FocusOn("JoinTyped"); // no text
    }

    // ---- At the door ----

    private FarTable[] _choices = [];
    private FarTable? _stoodAt;

    // The host is asked, or two tables have this code and the friend says to whom he goes.
    private void FollowDoor(Session session)
    {
        FarTable? at = session.AtDoor;
        FarTable[] choices = session.Choices;
        if (at == _stoodAt && choices.SequenceEqual(_choices)) return;
        (_stoodAt, _choices) = (at, choices);
        ShowFoot();
        ShowHouses(Houses);
    }

    private void ShowChoices(VBoxContainer list)
    {
        foreach (FarTable one in _choices)
        {
            var key = new HouseKey("", Full(one.Host), one.OtherKey ? T("Another key than last time") : _session?.Code?.Text ?? "", T("JOIN"), this) { Name = $"Table{one.Id}", SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
            key.SetMeta(Says, Full(one.Host));
            key.Pressed += () => { Main.Click(); _session?.Choose(one); };
            list.AddChild(key);
        }
    }
}
