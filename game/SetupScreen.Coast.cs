using System.Globalization;
using Godot;

namespace TidebreakWars.Game;

// What is different in the set-up on a coast that the game draws: its number, which can be typed in, and a button for another one.
public sealed partial class SetupScreen
{
    private CoastSign _drawing = null!;
    private CoastSign? _seatsDrawing; // in the window of the players
    private Container _coast = null!;
    private Label _teams = null!;
    private LineEdit _number = null!;
    private Button _another = null!;
    private double _typed; // so many seconds until a number that was typed counts, or 0

    private void AddCoast(VBoxContainer into)
    {
        _coast = Menu.Column(into, _tight ? 4 : 10);
        _coast.SizeFlagsVertical = SizeFlags.ExpandFill;
        _teams = Menu.Words(_coast, "", _tight ? 18 : 19, Menu.Gold, Look.Strong);
        HBoxContainer row = Menu.Row(_coast, 10);
        Menu.Tag(row, T("Number", "coast"));
        _number = new LineEdit { Name = "CoastNumber", MaxLength = 5, CustomMinimumSize = new Vector2(_tight ? 78 : 92, _tight ? 38 : 44), CaretBlink = true, SelectAllOnFocus = true, ContextMenuEnabled = false, TextDirection = TextDirection.Ltr }; // no text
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
        _another = Menu.Key(row, T("Another coast"), () => { _typed = 0; MatchChoice.DrawCoast(); WriteNumber(); Refresh(); }, 0, _tight ? 38 : 44, size: _tight ? 17 : 20, icon: "chance");
        (_another.Name, _another.SizeFlagsHorizontal) = ("AnotherCoast", SizeFlags.ExpandFill); // no text
        WriteNumber();
    }

    /// <summary>Only on a coast. Other maps have a line about themselves in its place.</summary>
    private void ShowCoast()
    {
        (_coast.Visible, _mapAbout.Visible) = (MatchChoice.OnCoast, !MatchChoice.OnCoast);
        _teams.Text = P(MatchChoice.Teams, $"{MatchChoice.Teams} teams", $"{MatchChoice.Teams} teams");
        // The arrows would jump over them: from the maps up to a flag far at the left.
        foreach (ShoreKey key in _shores) key.FocusNeighborTop = MatchChoice.OnCoast ? key.GetPathTo(_another) : "";
        _number.FocusNeighborBottom = _number.GetPathTo(_shores[0]);
        _another.FocusNeighborBottom = _another.GetPathTo(_shores[0]);
        if (_typed == 0 && !_number.HasFocus()) WriteNumber();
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
        Refresh();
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
        (_drawing.Visible, _tide.Visible, _sea) = (!ready, ready, -1);
        Refresh();
        if (!IsInstanceValid(_seats)) return ready;
        _seatsDrawing!.Visible = !ready;
        _seats!.Show();
        if (_list == null) Reach(_window!);
        return ready;
    }

    private void ArrangeMarks()
    {
        _marks.Arrange();
        if (IsInstanceValid(_seats)) _seats!.Arrange();
    }
}
