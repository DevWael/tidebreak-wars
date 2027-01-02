using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A controller has no letters. JOIN opens a window with those of a code then, and its last letter goes to the table at once.
public sealed partial class TogetherScreen
{
    private Control? _letters;
    private string _spelled = "";

    private void OpenLetters()
    {
        if (_letters != null || _session != null || _finds) return;
        _spelled = "";
        (_letters, VBoxContainer body) = Menu.Window(this, T("Code"), 940, CloseLetters);
        _letters.Name = "Letters"; // no text
        _letters.AddChild(new LanguageWindow.OnEsc(CloseLetters));
        Label shown = Menu.Words(body, "", Kit.Great, Kit.Chosen, Look.Strong);
        (shown.Name, shown.HorizontalAlignment, shown.TextDirection) = ("Spelled", HorizontalAlignment.Center, TextDirection.Ltr); // no text
        var board = new GridContainer { Columns = 8, SizeFlagsHorizontal = SizeFlags.ShrinkCenter, LayoutDirection = LayoutDirectionEnum.Ltr };
        foreach (string way in (ReadOnlySpan<string>)["h_separation", "v_separation"]) board.AddThemeConstantOverride(way, 10); // no text
        body.AddChild(board);
        foreach (char letter in TableCode.Letters) Menu.Key(board, $"{letter}", () => Spell(letter), 96, Kit.High, size: Kit.Title).Name = $"Letter{letter}"; // no text
        HBoxContainer row = Menu.Row(body, 12);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Menu.Key(row, T("Delete"), () => { if (_spelled != "") _spelled = _spelled[..^1]; Say(); }, 240, Kit.High, icon: "back").Name = "Less"; // no text
        // What a friend has sent to this computer.
        if (TableCode.Read(DisplayServer.ClipboardGet()) is { } sent) Menu.Key(row, sent.Text, () => GoWith(sent.Text), 300, Kit.High, icon: "copy").Name = "Pasted"; // no text
        if (TableCode.Read(FarDoor.Last) is { } last) Menu.Key(row, last.Text, () => GoWith(last.Text), 300, Kit.High, icon: "again").Name = "LastOne"; // no text
        Say();
        Reach(_letters);
        board.GetChild<Button>(0).GrabFocus();

        void Say() { string all = _spelled.PadRight(TableCode.Length, '_'); shown.Text = $"{all[..4]} {all[4..8]} {all[8..]}"; } // no text
        void Spell(char letter)
        {
            _spelled += letter;
            Say();
            if (_spelled.Length < TableCode.Length) return;
            if (TableCode.Read(_spelled) != null) { GoWith(_spelled); return; }
            shown.AddThemeColorOverride("font_color", Kit.Warning); // one of them is wrong: it can be taken back
            _spelled = _spelled[..^1];
        }
    }

    private void GoWith(string code)
    {
        CloseLetters();
        if (_address != null) _address.Text = code;
        JoinTyped();
    }

    private void CloseLetters()
    {
        _letters?.QueueFree();
        _letters = null;
        Reach(this);
        FocusOn("JoinTyped"); // no text
    }
}
