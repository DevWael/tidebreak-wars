using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The window of all coasts: the chosen one large, with its number and a button for another one (MapHead), and a tile for each.
public abstract partial class SidesScreen
{
    private MapHead? _head;
    private readonly List<CoastSign> _drawing = []; // on the page and in the window: a sign until the coast is drawn
    private readonly List<SetupScreen.ShoreKey> _shores = [];

    /// <summary>For the self-test: every map can be read in the window of the maps.</summary>
    internal bool MapNamesFit => _shores.Count > 0 && _shores.All(k => k.Fits);

    // What a match together does in its own way: it has more people to think of.
    private protected virtual void TypeCoast(int number) => MatchChoice.SetCoast(number);
    private protected virtual void DrawCoast() => MatchChoice.DrawCoast();
    private protected virtual void ChooseCoast() => MatchChoice.ChooseCoast();
    /// <summary>Another map can be had with one press also when this one was made by hand.</summary>
    private protected virtual bool OffersAnother => false;

    public void OpenCoasts()
    {
        Shut();
        NoteOpener();
        _leave = null;
        float side = _tight ? 560 : 660, high = _tight ? 150 : 176;
        (_window, VBoxContainer body) = Menu.Window(this, T("Coasts"), _tight ? 1460 : 1640, Close);
        HBoxContainer both = Menu.Row(body, 24);
        VBoxContainer left = Menu.Column(both, 8);
        left.CustomMinimumSize = new Vector2(side, 0);
        left.AddChild(_head = new MapHead(_tight, number => { TypeCoast(number); ShowMap(); }, () => { DrawCoast(); ShowMap(); }));
        var room = new MapRoom(_mapPicture) { CustomMinimumSize = new Vector2(side, side) };
        left.AddChild(room);
        AddSign(room, _drawing.Count > 0 && _drawing[0].Visible);

        // The two that one makes stand above those that are there. Together they are as high as the large picture, and no row has a hole.
        VBoxContainer all = Menu.Column(both, 8, true);
        HBoxContainer first = Menu.Row(all, 8);
        int count = MatchChoice.Open.Length;
        var shores = new GridContainer { Columns = new[] { 4, 3, 5 }.MinBy(c => (c - count % c) % c), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        first.SizeFlagsVertical = SizeFlags.ExpandFill;
        shores.SizeFlagsStretchRatio = (count + shores.Columns - 1) / shores.Columns;
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) shores.AddThemeConstantOverride(gap, 8); // no text
        all.AddChild(shores);
        Shore(first, null, () => { if (!MatchChoice.OnCoast) ChooseCoast(); }).Name = "NewCoast"; // no text
        AddOwn(first, room, high);
        foreach (MapPlan plan in MatchChoice.Open) Shore(shores, plan, () => MatchChoice.SetMap(plan.Title)).Name = $"Coast{plan.Id}"; // no text
        Refresh();
        Reach(_window);

        SetupScreen.ShoreKey Shore(Container into, MapPlan? plan, Action choose)
        {
            var key = new SetupScreen.ShoreKey(plan) { CustomMinimumSize = new Vector2(0, high), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
            key.Pressed += () => { Main.Click(); choose(); ShowMap(); };
            into.AddChild(key);
            _shores.Add(key);
            return key;
        }
    }

    /// <summary>The window of the coasts goes: a number that was typed counts, and its keys are forgotten.</summary>
    private protected void LeaveCoasts()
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
    private protected virtual void ShowMap()
    {
        (_sea, _note) = (-1, "");
        Refresh();
        Callable.From(Fill).CallDeferred();
    }

    private void ShowCoast()
    {
        ShowName();
        if (_head is not { } head || !IsInstanceValid(head) || _shores.Count == 0) return;
        head.Show(Shown(MatchChoice.Map).Caps(), MatchChoice.OnCoast ? MatchChoice.CoastNumber : null, OffersAnother);
        // The arrows would jump over them.
        foreach (SetupScreen.ShoreKey key in _shores) key.FocusNeighborTop = MatchChoice.OnCoast && key.GetParent() == _shores[0].GetParent() ? key.GetPathTo(head.Another) : "";
        head.Below(_shores[0]);
    }

    private string _painted = "";

    /// <summary>Whether the picture of the map can be painted. Until then the sign moves in its place.</summary>
    private bool ReadyToShow()
    {
        bool ready = CoastWork.Want(MapNow, CoastWork.Page.Match);
        if (_painted != MapNow)
        {
            (_painted, _sea) = (MapNow, -1);
            Refresh();
        }
        if (ready != _drawing[0].Visible) return ready;
        foreach (CoastSign sign in _drawing) sign.Visible = !ready;
        _sea = -1;
        Refresh();
        return ready;
    }
}
