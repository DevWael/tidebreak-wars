using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The window of all coasts: the chosen one large, with its number and a button for another one (MapHead), and a tile for each.
public sealed partial class SetupScreen
{
    private MapHead? _head;
    private readonly List<CoastSign> _drawing = []; // on the page and in the window: a sign until the coast is drawn
    private readonly List<ShoreKey> _shores = [];

    /// <summary>For the self-test: every map can be read in the window of the maps.</summary>
    internal bool MapNamesFit => _shores.Count > 0 && _shores.All(k => k.Fits);

    public void OpenCoasts()
    {
        NoteOpener();
        _leave = null;
        float side = _tight ? 560 : 660, high = _tight ? 150 : 176;
        (_window, VBoxContainer body) = Menu.Window(this, T("Coasts"), _tight ? 1460 : 1640, Close);
        HBoxContainer both = Menu.Row(body, 24);
        VBoxContainer left = Menu.Column(both, 8);
        left.CustomMinimumSize = new Vector2(side, 0);
        left.AddChild(_head = new MapHead(_tight, number => { MatchChoice.SetCoast(number); ShowMap(); }, () => { MatchChoice.DrawCoast(); ShowMap(); }));
        var room = new MapRoom(_mapPicture) { CustomMinimumSize = new Vector2(side, side) };
        left.AddChild(room);
        AddSign(room.Map, _drawing.Count > 0 && _drawing[0].Visible);

        var shores = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) shores.AddThemeConstantOverride(gap, 8); // no text
        both.AddChild(shores);
        Shore(null, () => { if (!MatchChoice.OnCoast) MatchChoice.ChooseCoast(); }).Name = "NewCoast"; // no text
        AddOwn(shores, room.Map, high);
        foreach (MapPlan plan in MatchChoice.Open) Shore(plan, () => MatchChoice.SetMap(plan.Title)).Name = $"Coast{plan.Id}"; // no text
        Refresh();
        Reach(_window);

        ShoreKey Shore(MapPlan? plan, Action choose)
        {
            var key = new ShoreKey(plan) { CustomMinimumSize = new Vector2(0, high), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            key.Pressed += () => { Main.Click(); choose(); ShowMap(); };
            shores.AddChild(key);
            _shores.Add(key);
            return key;
        }
    }

    /// <summary>The window of the coasts goes: a number that was typed counts, and its keys are forgotten.</summary>
    private void LeaveCoasts()
    {
        if (_head is { } head && IsInstanceValid(head)) { _head = null; head.TakeNumber(); }
        _shores.Clear();
        if (_drawing.Count > 1) _drawing.RemoveRange(1, _drawing.Count - 1);
    }

    private void AddSign(Control on, bool seen)
    {
        var sign = new CoastSign { Visible = seen };
        on.AddChild(sign);
        _drawing.Add(sign);
    }

    /// <summary>Another map was chosen. It can have more places, or fewer, so the computers are shown anew too.</summary>
    private void ShowMap()
    {
        (_sea, _note) = (-1, "");
        Refresh();
        Callable.From(FillPlayers).CallDeferred();
    }

    private void ShowCoast()
    {
        ShowName();
        if (_head is not { } head || !IsInstanceValid(head) || _shores.Count == 0) return;
        head.Show(Shown(MatchChoice.Map).Caps(), MatchChoice.OnCoast ? MatchChoice.CoastNumber : null);
        // The arrows would jump over them.
        foreach (ShoreKey key in _shores) key.FocusNeighborTop = MatchChoice.OnCoast && key.GetIndex() < 3 ? key.GetPathTo(head.Another) : "";
        head.Below(_shores[0]);
    }

    private protected override bool LeaveField() => _head is { } head && IsInstanceValid(head) && head.LeaveField();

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
        if (ready != _drawing[0].Visible) return ready;
        foreach (CoastSign sign in _drawing) sign.Visible = !ready;
        _sea = -1;
        Refresh();
        return ready;
    }
}
