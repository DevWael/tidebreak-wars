using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// All coasts, as tiles below the one that is chosen: it stays in sight above them, and every press shows the next one there at once. On a coast that the game draws its number stands over them (MapHead).
public abstract partial class SidesScreen
{
    private MapHead? _head;
    private Control? _strip;
    private readonly List<SetupScreen.ShoreKey> _shores = [];

    /// <summary>For the self-test: every map can be read among the tiles.</summary>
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
        // A press beside the tiles closes them, and counts for what it meets.
        var window = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Stop, Name = "Coasts" }; // no text
        _window = window;
        AddChild(window);
        window.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        window.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true } press) Callable.From(() => { if (_window != window) return; Close(); PassOn(this, press.GlobalPosition, _name); }).CallDeferred(); };

        int count = MatchChoice.Open.Length + 2;
        float wide = StageSize.X - 2 * 16;
        int across = new[] { (count + 1) / 2, (count + 2) / 3 }.FirstOrDefault(n => (wide - 8 * (n - 1)) / n >= 168, (count + 3) / 4), rows = (count + across - 1) / across;
        var strip = new PanelContainer { MouseFilter = MouseFilterEnum.Stop };
        strip.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("08141c"), BorderColor = Kit.Corner, BorderWidthTop = 2, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 14 }); // no text
        window.AddChild(_strip = strip);
        var shores = new GridContainer { Columns = across };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) shores.AddThemeConstantOverride(gap, 8); // no text
        strip.AddChild(shores);
        var tile = new Vector2((wide - 8 * (across - 1)) / across, rows > 2 ? _tight ? 84 : 100 : _tight ? 96 : 112);
        foreach (MapPlan plan in MatchChoice.Open) Shore(plan, () => MatchChoice.SetMap(plan.Title)).Name = $"Coast{plan.Id}"; // no text
        Shore(null, () => { if (!MatchChoice.OnCoast) ChooseCoast(); }).Name = "NewCoast"; // no text

        // What one can do with the coast that is chosen stands over the tiles.
        var over = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        window.AddChild(over);
        over.AddChild(_head = new MapHead(_tight, number => { TypeCoast(number); ShowMap(); }, () => { DrawCoast(); ShowMap(); }, named: false) { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        AddOwn(shores, over, tile.Y);
        strip.Size = new Vector2(StageSize.X, strip.GetCombinedMinimumSize().Y);
        strip.Position = new Vector2(Game.Language.Rtl ? 0 : Room, FootTop - strip.Size.Y);
        (over.Size, over.Position) = (new Vector2(wide, Kit.Low), strip.Position + new Vector2(16, -Kit.Low - 10));
        Refresh();
        Reach(window);
        if (_byKeys) (_shores.FirstOrDefault(s => s.Told != "") ?? _shores[0]).GrabFocus();

        SetupScreen.ShoreKey Shore(MapPlan? plan, Action choose)
        {
            var key = new SetupScreen.ShoreKey(plan) { CustomMinimumSize = tile };
            key.Pressed += () => { Main.Click(); choose(); ShowMap(); };
            shores.AddChild(key);
            _shores.Add(key);
            return key;
        }
    }

    /// <summary>The tiles go: a number that was typed counts, and they are forgotten.</summary>
    private protected void LeaveCoasts()
    {
        if (_head is { } head && IsInstanceValid(head)) { _head = null; head.TakeNumber(); }
        _strip = null;
        _shores.Clear();
    }

    /// <summary>Another map was chosen. It can have more places, or fewer, so the computers are shown anew too.</summary>
    private protected virtual void ShowMap()
    {
        _note = "";
        Refresh();
        Callable.From(Fill).CallDeferred();
    }

    private void ShowCoast()
    {
        ShowName();
        if (_head is not { } head || !IsInstanceValid(head) || _shores.Count == 0) return;
        head.Show(Shown(MatchChoice.Map).Caps(), MatchChoice.OnCoast ? MatchChoice.CoastNumber : null, OffersAnother);
        // The arrows would jump over them.
        foreach (SetupScreen.ShoreKey key in _shores) key.FocusNeighborTop = MatchChoice.OnCoast && key.GetIndex() < key.GetParent<GridContainer>().Columns ? key.GetPathTo(head.Another) : "";
        head.Below(_shores[0]);
    }
}
