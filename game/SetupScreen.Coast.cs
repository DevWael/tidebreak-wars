using System.Globalization;
using Godot;

namespace TidebreakWars.Game;

// What is different in the set-up on a coast that the game draws: its number, which can be typed in, and a button for another one.
public sealed partial class SetupScreen
{
    private CoastSign _drawing = null!;
    private Container _coast = null!;
    private LineEdit _number = null!;
    private Button _another = null!;
    private double _typed; // so many seconds until a number that was typed counts, or 0

    /// <summary>The name above the map. On a coast its number stands at the end of the same line, with the button for another one.</summary>
    private void AddMapHead(VBoxContainer into)
    {
        int high = _tight ? 38 : 42;
        HBoxContainer line = Menu.Row(into, 14);
        line.CustomMinimumSize = new Vector2(0, high); // the picture keeps its size from map to map
        _mapName = Menu.Heading(line, "", 28);
        (_mapName.SizeFlagsHorizontal, _mapName.SizeFlagsVertical, _mapName.ClipText, _mapName.TextOverrunBehavior) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter, true, TextServer.OverrunBehavior.TrimEllipsis);
        _mapName.Resized += FitName;
        HBoxContainer row = Menu.Row(line, 10);
        _coast = row;
        Menu.Tag(row, T("Number", "coast")).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _number = new LineEdit { Name = "CoastNumber", MaxLength = 5, CustomMinimumSize = new Vector2(_tight ? 78 : 88, high), CaretBlink = true, SelectAllOnFocus = true, ContextMenuEnabled = false, TextDirection = TextDirection.Ltr }; // no text
        SavesScreen.Dress(_number, _tight ? 19 : 21);
        _number.TextChanged += text =>
        {
            string digits = string.Concat(text.Where(char.IsAsciiDigit));
            if (digits != text) { int at = _number.CaretColumn; _number.Text = digits; _number.CaretColumn = Math.Max(0, at - (text.Length - digits.Length)); }
            _typed = 0.8;
        };
        _number.TextSubmitted += _ => TakeNumber();
        _number.FocusExited += TakeNumber;
        row.AddChild(_number);
        _another = Menu.Key(row, T("Another coast"), () => { _typed = 0; MatchChoice.DrawCoast(); WriteNumber(); ShowMap(); }, 0, high, size: _tight ? 17 : 19, icon: "chance");
        _another.Name = "AnotherCoast"; // no text
        WriteNumber();
    }

    /// <summary>Only on a coast.</summary>
    private void ShowCoast()
    {
        _coast.Visible = MatchChoice.OnCoast;
        FitName();
        // The arrows would jump over them: from the maps up to a flag far at the left.
        foreach (ShoreKey key in _shores) key.FocusNeighborTop = MatchChoice.OnCoast ? key.GetPathTo(_another) : "";
        _number.FocusNeighborBottom = _number.GetPathTo(_shores[0]);
        _another.FocusNeighborBottom = _another.GetPathTo(_shores[0]);
        if (_typed == 0 && !_number.HasFocus()) WriteNumber();
    }

    // A long name beside a long word for the key gets smaller letters, and is not cut off.
    private void FitName()
    {
        int size = 28;
        while (size > Look.Least && Look.Wide(_mapName.Text, size, Look.Title) > _mapName.Size.X && _mapName.Size.X > 0) size--;
        _mapName.AddThemeFontSizeOverride("font_size", size); // no text
    }

    // The number that was there comes back.
    private protected override bool LeaveField()
    {
        if (!_number.HasFocus()) return false;
        WriteNumber();
        _number.ReleaseFocus();
        return true;
    }

    private void WriteNumber() => _number.Text = MatchChoice.CoastNumber.ToString(CultureInfo.InvariantCulture);

    // Whoever types is not done after the first digit: the coast changes a moment after the last one.
    private void ReadNumber(double delta)
    {
        if (_typed == 0) return;
        _typed = Math.Max(0, _typed - delta);
        if (_typed == 0) UseNumber();
    }

    /// <summary>He is done with the field. What is no number becomes the one that was there.</summary>
    private void TakeNumber()
    {
        _typed = 0;
        if (IsQueuedForDeletion() || !IsInsideTree()) return;
        UseNumber();
        WriteNumber();
    }

    private void UseNumber()
    {
        if (!MatchChoice.OnCoast || !int.TryParse(_number.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number < 1 || number == MatchChoice.CoastNumber) return;
        MatchChoice.SetCoast(number);
        ShowMap();
    }

    private string _painted = "";

    /// <summary>Whether the picture of the map can be painted. Until then the sign moves in its place.</summary>
    private bool ReadyToShow()
    {
        bool ready = CoastWork.Want(MatchChoice.Map, CoastWork.Page.Match);
        if (_painted != MatchChoice.Map)
        {
            (_painted, _sea) = (MatchChoice.Map, -1);
            Refresh();
        }
        if (ready != _drawing.Visible) return ready;
        (_drawing.Visible, _sea) = (!ready, -1);
        Refresh();
        return ready;
    }
}
