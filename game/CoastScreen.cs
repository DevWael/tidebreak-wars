using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The war for the coast: the map over the whole screen, and little on top of it. A click on a region opens who holds it and
/// what both sides bring; one more click begins the match. What happened since the last time is played on the map first.
/// The other parts: CoastScreen.News.cs, CoastScreen.Panels.cs.
/// </summary>
/// <param name="war">Null: one begins here.</param>
public sealed partial class CoastScreen(War? war) : Control
{
    public event Action? Closed;
    /// <summary>Another war, or none: the screen has to be made anew.</summary>
    public event Action? Changed;
    public event Action<War>? Fight;
    /// <summary>The coast is his: time for other music.</summary>
    public event Action? Triumph;

    private War _war = null!;
    private CoastView _view = null!;
    private CoastSigns _signs = null!;
    private Control _panels = null!;
    private int? _chosen;
    private int _under = -1;
    private readonly AudioStreamPlayer[] _players = [.. Enumerable.Range(0, 6).Select(_ => new AudioStreamPlayer { Bus = "Effects" })]; // no text
    private int _player;
    private CoastView.Arrow? _threat, _attack;
    private bool IsNew => war == null;

    /// <summary>For the self-test.</summary>
    internal int? Chosen => _chosen;
    internal CoastView View => _view;
    internal bool Plays => _news != null;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (Theme, TextureFilter) = (Menu.Theme, TextureFilterEnum.LinearWithMipmaps);
        MouseFilter = MouseFilterEnum.Stop;
        foreach (AudioStreamPlayer player in _players) AddChild(player);
        // The coast can be heard: surf, and now and then gulls.
        foreach ((string name, float volume) in (ReadOnlySpan<(string, float)>)[("surf", -17), ("gulls", -23)]) // no text
        {
            var sea = new AudioStreamPlayer { Bus = "Effects", Stream = Sounds.Load(name), VolumeDb = volume, Autoplay = true }; // no text
            sea.Finished += () => sea.Play();
            AddChild(sea);
        }
        _war = war ?? War.Begin(NewSeed(), MatchChoice.Country, MatchChoice.Level, MatchChoice.Colour);
        AddChild(_view = new CoastView(_war));
        AddChild(_signs = new CoastSigns(this));
        AddChild(_panels = new Control { MouseFilter = MouseFilterEnum.Ignore });
        _panels.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddFrame();
        if (IsNew) { ShowStart(); return; }
        if (_war.News.Count > 0) { PlayNews(); return; }
        Rest();
    }

    private static ulong NewSeed() => SelfTest.Started || OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--screens=")) ? 7 : (ulong)Time.GetUnixTimeFromSystem();

    private void Sound(string name, float volume = 0, float pitch = 1)
    {
        AudioStreamPlayer player = _players[_player++ % _players.Length];
        (player.Stream, player.VolumeDb, player.PitchScale) = (Sounds.Load(name), volume, pitch);
        player.Play();
    }

    // ---- At rest: the player looks and chooses ----

    /// <summary>Everything has happened. The map waits for the player.</summary>
    private void Rest()
    {
        if (_war.Over) { ShowEnd(); return; }
        foreach (Region region in Coast.Regions) _view.SetArmy(region.Number, _war.Posts[region.Number].Army);
        _threat?.QueueFree();
        _threat = null;
        if (_war.Threat is { } threat) _threat = _view.Point(threat.From, threat.To, Sides.Colour(_war.Posts[threat.From].Owner));
        Choose(_war.Fight?.Region);
    }

    internal void Choose(int? region)
    {
        if (_war.Fight is { } fight) region = fight.Region; // until it is over nothing else can be done
        _chosen = region;
        _attack?.QueueFree();
        _attack = null;
        Fight? next = region is { } r ? _war.Fight ?? _war.FightFor(r) : null;
        if (next is { Attack: true }) _attack = _view.Point(next.From, next.Region, Sides.Colour(War.Player));
        LightUp();
        _view.Dim(next != null);
        _view.Look(region, next != null ? (Language.Rtl ? -0.24f : 0.24f) : 0, near: next != null ? 0.60f : 0.86f);
        if (region is { } shown) ShowRegion(shown, next); else Clear();
    }

    private void LightUp()
    {
        int[] along = _chosen is { } r && _war.FightFor(r) != null ? _war.FallAlong(r) : [];
        foreach (Region region in Coast.Regions)
        {
            int n = region.Number;
            bool open = _news == null && !IsNew && !_war.Over && _war.FightFor(n) != null;
            _view.Light(n, n == _chosen ? 2 : along.Contains(n) ? 1.5f : _chosen != null && _war.FightFor(_chosen.Value) != null ? 0 : n == _under && open ? 2 : open ? 0.8f : n == _under ? 0.3f : 0);
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (IsNew) return;
        if (input is InputEventMouseButton { Pressed: true } button)
        {
            if (_news != null) { Hurry(); AcceptEvent(); return; }
            if (_war.Over || _war.Fight != null) return;
            int region = button.ButtonIndex == MouseButton.Left ? _signs.Under(button.Position) is >= 0 and var sign ? sign : _view.RegionUnder(button.Position) : -1;
            if (region >= 0) Main.Click();
            Choose(region < 0 || region == _chosen ? null : region);
            AcceptEvent();
        }
        else if (input is InputEventMouseMotion motion && _news == null && !_war.Over)
        {
            int under = _signs.Under(motion.Position) is >= 0 and var sign ? sign : _view.RegionUnder(motion.Position);
            if (under == _under) return;
            _under = under;
            MouseDefaultCursorShape = under >= 0 && _war.FightFor(under) != null ? CursorShape.PointingHand : CursorShape.Arrow;
            LightUp();
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.PhysicalKeycode == Key.Escape)
        {
            if (_news != null) Hurry();
            else if (_question != null) CloseQuestion();
            else if (_chosen != null && _war.Fight == null) Choose(null);
            else Closed?.Invoke();
        }
        else if (key.PhysicalKeycode is Key.Enter or Key.KpEnter or Key.Space)
        {
            if (_news != null) Hurry(); else return;
        }
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void Begin()
    {
        if (_chosen is not { } region || _war.Fight == null && !_war.Choose(region)) return;
        Conquests.Keep();
        Fight?.Invoke(_war);
    }
}

/// <summary>What stands over the regions: the sign of what each gives, in the colour of whose it is, with its name and its armies.</summary>
public sealed partial class CoastSigns(CoastScreen screen) : Control
{
    public War War { get; set; } = null!;
    private double _clock;
    private readonly Vector2[] _at = new Vector2[Coast.Regions.Length];
    private int _loud = -1;

    public static string IconOf(Aid aid) => aid switch { Aid.Ship => "ship", Aid.Money => "rig", Aid.Walls => "fortress", Aid.Sight => "eye", Aid.Aircraft => "plane", _ => "tank" };

    /// <summary>How strongly each sign shows that it can be chosen, set by the screen.</summary>
    public Func<int, (bool Open, bool Threatened, bool Chosen)> State { get; set; } = _ => default;

    /// <summary>All signs step back while the news are played, but for one.</summary>
    public int Loud { set => _loud = value; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Process(double delta) { _clock += delta; QueueRedraw(); }

    /// <summary>The region whose sign is at a place, or -1.</summary>
    public int Under(Vector2 point)
    {
        for (int n = 0; n < _at.Length; n++) if (point.DistanceTo(_at[n]) < 30) return n;
        return -1;
    }

    public override void _Draw()
    {
        CoastView view = screen.View;
        foreach (Region region in Coast.Regions.OrderBy(r => r.Y))
        {
            int n = region.Number, owner = view.OwnerOf(n);
            Vector3 place = view.PlaceOf(n) + new Vector3(0, 26, -13);
            if (view.Camera.IsPositionBehind(place)) continue;
            Vector2 at = _at[n] = view.Camera.UnprojectPosition(place);
            (bool open, bool threatened, bool chosen) = State(n);
            Color colour = Sides.Colour(owner), ring = threatened ? Look.Danger : open || chosen ? Menu.Gold : new Color("0a141b");
            float beat = 0.5f + 0.5f * Mathf.Sin((float)_clock * 4), size = chosen ? 27 : open || threatened ? 23 + 1.5f * beat : 19, strong = _loud < 0 || _loud == n ? 1 : 0.55f;
            DrawLine(at + new Vector2(0, size), at + new Vector2(0, size + 9), new Color(ring, strong), 3, true);
            if (open || threatened) DrawCircle(at, size + 5 + 5 * beat, new Color(ring, 0.30f * (1 - beat) * strong), true, -1, true);
            DrawCircle(at, size + 3, new Color(new Color("05090c"), strong), true, -1, true);
            DrawCircle(at, size + 1.5f, new Color(ring == new Color("0a141b") ? colour.Lightened(0.45f) : ring, strong), true, -1, true);
            DrawCircle(at, size - 1.5f, new Color(colour.Darkened(0.42f), strong), true, -1, true);
            Look.Icon(this, IconOf(region.Aid), at, size * 1.22f, new Color(1, 1, 1, strong));
            // The last region of an enemy has a star.
            if (War.IsCapital(n)) Look.Relief(this, "best", at + new Vector2(size * 0.86f, -size * 0.86f), 21, Menu.Gold); // no text
            string name = Shown(region.Name);
            int letters = chosen || open ? 18 : 16;
            float wide = Look.Wide(name, letters, Look.Strong);
            var text = new Vector2(at.X - wide / 2, at.Y + size + 25);
            DrawStringOutline(Look.Strong, text, name, HorizontalAlignment.Left, -1, letters, 7, new Color(0.01f, 0.03f, 0.045f, 0.85f * strong));
            DrawString(Look.Strong, text, name, HorizontalAlignment.Left, -1, letters, new Color(open || chosen ? Menu.Ink : new Color("cfdde4"), strong));
            // Armies: one bar for each. None: whoever takes the region beside it gets this one too.
            int army = view.ArmyOf(n);
            for (int a = 0; a < army; a++) { var box = new Rect2(at.X - (army * 11 - 2) / 2f + a * 11, at.Y + size + 31, 9, 6); DrawRect(box.Grow(1.5f), new Color(0.01f, 0.03f, 0.045f, 0.9f * strong)); DrawRect(box, new Color(Sides.Ink(colour), strong)); }
        }
    }
}
