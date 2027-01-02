using System.Globalization;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The name above the map of a match. On a coast its number stands at the end of the same line, where another one can be typed, with a button that draws a
/// coast by chance. On the set-up and at the table of a match together.
/// </summary>
/// <param name="type">Takes a number that was typed, or nothing for somebody who may only look.</param>
/// <param name="named">Whether the name of the coast stands here, or already elsewhere on the page.</param>
/// <param name="another">Draws another coast.</param>
internal sealed partial class MapHead(bool tight, Action<int>? type = null, Action? another = null, bool named = true) : HBoxContainer
{
    private Label _name = null!;
    private Container? _row;
    private LineEdit _field = null!;
    private int _number;
    private double _typed; // so many seconds until a number that was typed counts, or 0

    /// <summary>The button for another coast, for the arrow keys.</summary>
    public Button? Another { get; private set; }

    public override void _Ready()
    {
        int high = tight ? 38 : 42;
        AddThemeConstantOverride("separation", 12);
        CustomMinimumSize = new Vector2(0, high); // the picture keeps its size from map to map
        _name = Menu.Heading(this, "", 28);
        (_name.SizeFlagsHorizontal, _name.SizeFlagsVertical, _name.ClipText, _name.TextOverrunBehavior) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter, true, TextServer.OverrunBehavior.TrimEllipsis);
        _name.Resized += Fit;
        if (type == null) return;
        _row = Menu.Row(this, 10);
        _row.Visible = false;
        Menu.Tag(_row, T("Number", "coast")).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _field = new LineEdit { Name = "CoastNumber", MaxLength = 5, CustomMinimumSize = new Vector2(tight ? 78 : 88, high), CaretBlink = true, SelectAllOnFocus = true, ContextMenuEnabled = false, TextDirection = TextDirection.Ltr }; // no text
        SavesScreen.Dress(_field, tight ? 19 : 21);
        _field.TextChanged += text =>
        {
            string digits = string.Concat(text.Where(char.IsAsciiDigit));
            if (digits != text) { int at = _field.CaretColumn; _field.Text = digits; _field.CaretColumn = Math.Max(0, at - (text.Length - digits.Length)); }
            _typed = 0.8;
        };
        _field.TextSubmitted += _ => TakeNumber();
        _field.FocusExited += TakeNumber;
        _row.AddChild(_field);
        Another = Menu.Key(_row, T("Another coast"), () => { _typed = 0; another?.Invoke(); WriteNumber(); }, 0, high, size: tight ? 17 : 19, icon: "again");
        Another.Name = "AnotherCoast"; // no text
    }

    /// <summary>Another map, or another coast.</summary>
    /// <param name="coast">The number of the coast, or nothing on a map made by hand.</param>
    /// <param name="more">Another map can be had with one press too, not only another coast.</param>
    public void Show(string name, int? coast, bool more = false)
    {
        _name.Text = named ? name : "";
        bool types = _row != null && (_typed > 0 || _field.HasFocus() && _field.Text != Number); // his digits stay
        _number = coast ?? 0;
        if (_row != null)
        {
            _row.Visible = coast != null || more;
            foreach (Control part in _row.GetChildren().OfType<Control>().Where(p => p != Another)) part.Visible = coast != null; // only a drawn coast has a number
        }
        Fit();
        if (_row != null && !types) WriteNumber();
    }

    /// <summary>The arrow keys go from the line to the maps below it.</summary>
    public void Below(Control map)
    {
        if (_row == null) return;
        _field.FocusNeighborBottom = _field.GetPathTo(map);
        Another!.FocusNeighborBottom = Another.GetPathTo(map);
    }

    // A long name beside a long word for the key gets smaller letters, and is not cut off.
    private void Fit()
    {
        int size = 28;
        while (size > Look.Least && Look.Wide(_name.Text, size, Look.Title) > _name.Size.X && _name.Size.X > 0) size--;
        _name.AddThemeFontSizeOverride("font_size", size); // no text
    }

    /// <summary>Esc while a number is typed: the one that was there comes back.</summary>
    /// <returns>Whether somebody was typing.</returns>
    public bool LeaveField()
    {
        if (_row == null || !_field.HasFocus()) return false;
        WriteNumber();
        _field.ReleaseFocus();
        return true;
    }

    private string Number => _number.ToString(CultureInfo.InvariantCulture);
    private void WriteNumber() => _field.Text = Number;

    // Whoever types is not done after the first digit: the coast changes a moment after the last one.
    public override void _Process(double delta)
    {
        if (_typed == 0) return;
        _typed = Math.Max(0, _typed - delta);
        if (_typed == 0) UseNumber();
    }

    /// <summary>He is done with the field. What is no number becomes the one that was there.</summary>
    public void TakeNumber()
    {
        _typed = 0;
        for (Node? node = this; node != null; node = node.GetParent()) if (node.IsQueuedForDeletion()) return;
        if (!IsInsideTree()) return;
        UseNumber();
        WriteNumber();
    }

    private void UseNumber()
    {
        if (_number == 0 || !int.TryParse(_field.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number < 1 || number == _number) return;
        _number = number; // at a table the answer comes a moment later, and it can be another one
        type!(number);
    }
}
