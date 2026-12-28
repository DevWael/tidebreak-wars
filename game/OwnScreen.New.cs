using System.Globalization;
using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

// The window for another paper: empty in three sizes, or with a coast on it already.
internal sealed partial class OwnScreen
{
    private LineEdit? _number;
    private bool _fetches;

    internal void OpenNew()
    {
        (_window, VBoxContainer body) = Menu.Window(this, T("New", "coast"), _tight ? 1000 : 1100, Close);
        Menu.Tag(body, T("Empty sea"));
        HBoxContainer papers = Menu.Row(body, 12);
        (string, int)[] sizes = [(T("Small", "map"), 2), (T("Medium", "map"), 4), (T("Large", "map"), 8)];
        for (int n = 0; n < sizes.Length; n++)
        {
            int side = Drawing.Papers[n] / Peg.Step, players = sizes[n].Item2, metres = Drawing.Papers[n];
            Button key = Menu.Key(papers, T($"{sizes[n].Item1}, {metres:N0} m"), () => Take(new Drawing { Wide = side, High = side, Climate = _paper.Drawing.Climate, Places = players }), 0, 64, size: 22);
            (key.Name, key.SizeFlagsHorizontal) = ($"Paper{n}", SizeFlags.ExpandFill); // no text
        }
        Menu.Tag(body, T("New coast"));
        HBoxContainer line = Menu.Row(body, 12);
        _number = new LineEdit { Name = "UnderNumber", Text = MatchChoice.CoastNumber.ToString(CultureInfo.InvariantCulture), MaxLength = 5, CustomMinimumSize = new Vector2(120, 56), SelectAllOnFocus = true, ContextMenuEnabled = false, TextDirection = TextDirection.Ltr }; // no text
        SavesScreen.Dress(_number, 23);
        _number.TextSubmitted += _ => TakeNumber();
        line.AddChild(_number);
        Menu.Key(line, "", () => _number.Text = Random.Shared.Next(1, Coast.MostNumber + 1).ToString(CultureInfo.InvariantCulture), 62, 56, size: 26, icon: "chance");
        Menu.Key(line, T("Take it"), TakeNumber, 220, 56, size: 22, icon: "check").Name = "TakeNumber"; // no text
        Menu.Tag(body, T("Maps"));
        var maps = new GridContainer { Columns = 4 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) maps.AddThemeConstantOverride(gap, 8);
        body.AddChild(maps);
        for (int n = 0; n < Below.Maps.Count; n++)
        {
            int under = -1 - n;
            if (MatchChoice.Maps.FirstOrDefault(m => m.Title == Below.Maps[n]) is not { } plan) continue;
            var key = new SetupScreen.ShoreKey(plan) { Name = $"Under{n}", CustomMinimumSize = new Vector2(0, _tight ? 96 : 116), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
            key.Pressed += () => { Main.Click(); Take(Below.Begin(under)); };
            maps.AddChild(key);
        }
    }

    private void Take(Drawing drawing) { Close(); Begin(drawing); }

    // A coast by its number is drawn first. That takes seconds, and the window stays as long.
    private async void TakeNumber()
    {
        if (_fetches || !int.TryParse(_number!.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number is < 1 or > Coast.MostNumber) return;
        _fetches = true;
        var sign = new CoastSign();
        Control window = _window!;
        window.AddChild(sign);
        Drawing? drawing = null;
        Task work = Beside.Run(() => { try { drawing = Below.Begin(number); } catch (Exception problem) { GD.PushWarning($"Coast {number}: {problem.Message}"); } });
        while (!work.IsCompleted) { if (!IsInsideTree()) return; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        _fetches = false;
        if (!IsInstanceValid(sign)) return; // he went back meanwhile
        sign.QueueFree();
        if (drawing != null && _window == window) Take(drawing);
    }

    private void Close()
    {
        _window?.QueueFree();
        (_window, _number, _fetches) = (null, null, false);
    }
}
