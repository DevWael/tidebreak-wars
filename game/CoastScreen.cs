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
        _war = war ?? Offer();
        AddChild(_view = new CoastView(_war));
        AddChild(_signs = new CoastSigns(this));
        AddFriends();
        AddChild(_panels = new Control { MouseFilter = MouseFilterEnum.Ignore });
        _panels.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddFrame();
        if (IsNew) { ShowStart(); return; }
        if (_war.News.Count > 0 && !(_friends != null && Wars.IsTold(_friends.Alliance))) { PlayNews(); return; }
        Rest();
    }

    private static (string, BotLevel, int, War War)? _next;
    /// <summary>The war that would begin here. It is drawn before anybody opens the map, so that the pictures of its powers come from the disk meanwhile, and it stays the same until one begins.</summary>
    internal static War Offer()
    {
        if (_next is { } n && (n.Item1, n.Item2, n.Item3) == (MatchChoice.Country, MatchChoice.Level, MatchChoice.Colour) && !SelfTest.Started) return n.War;
        War war = War.Begin(NewSeed(), MatchChoice.Country, MatchChoice.Level, MatchChoice.Colour);
        _next = (MatchChoice.Country, MatchChoice.Level, MatchChoice.Colour, war);
        return war;
    }
    internal static void TakeOffer() => _next = null;

    internal static ulong SeedOfTests = 7;
    private static ulong NewSeed() => SelfTest.Started || OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--screens=")) ? SeedOfTests : (ulong)Time.GetUnixTimeFromSystem();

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
        if (IsFreshTogether) { ShowStartTogether(); return; }
        foreach (Region region in Coast.Regions) _view.SetArmy(region.Number, _war.Posts[region.Number].Army);
        _threat?.QueueFree();
        _threat = null;
        if (_war.Threat is { } threat) _threat = _view.Point(threat.From, threat.To, Sides.Colour(_war.Posts[threat.From].Owner));
        if (_war.IsLast) { RestAtLast(); return; }
        // The first evening: where to begin is open already. A press on the map leads elsewhere.
        bool offers = _war.Fight == null && _war.Round == 1 && _friends == null;
        Choose(offers ? Best() : _war.Fight?.Region);
        _offered = offers;
    }

    private bool _offered; // nobody has pressed for it, so Escape leaves the map

    /// <summary>Where a win brings the most.</summary>
    private int Best() => Coast.Regions.Select(r => r.Number).Where(r => _war.FightFor(r) != null).OrderByDescending(r => _war.Gains(r).Length).ThenBy(r => _war.EnemyAids(_war.FightFor(r)!).Length).First();

    internal void Choose(int? region)
    {
        if (IsFreshTogether) return; // first the host says how the war begins
        if (_war.Fight is { } fight) region = fight.Region; // until it is over nothing else can be done
        _offered = false;
        int? before = _chosen;
        _chosen = region;
        _attack?.QueueFree();
        _attack = null;
        Fight? next = region is { } r ? _war.Fight ?? _war.FightFor(r) : null;
        if (next is { Attack: true } && !_war.IsLast) _attack = _view.Point(next.From, next.Region, Sides.Colour(War.Player));
        LightUp();
        PointAt(region);
        _view.Dim(next != null && !_war.IsLast); // there all of the coast counts
        _view.Look(region, next != null ? (Language.Rtl ? -0.24f : 0.24f) : 0, near: _war.IsLast ? 0.95f : next != null ? 0.60f : 0.86f);
        if (_war.IsLast && next != null) ShowLast(next); else if (region is { } shown) ShowRegion(shown, next); else { Clear(); if (before is { } last) _signs.Hold(last); }
    }

    private void LightUp()
    {
        int[] along = _chosen is { } r && _war.FightFor(r) != null ? _war.FallAlong(r) : [];
        foreach (Region region in Coast.Regions)
        {
            int n = region.Number;
            bool open = _news == null && !IsNew && !_war.Over && _war.FightFor(n) != null;
            _view.Light(n, n == _chosen ? 2 : along.Contains(n) ? 1.5f : _war.IsLast ? 0.45f : _chosen != null && _war.FightFor(_chosen.Value) != null ? 0 : n == _under && open ? 2 : open ? 0.8f : n == _under ? 0.3f : 0);
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (IsNew) return;
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } button)
        {
            if (_news != null) { Hurry(); AcceptEvent(); return; }
            if (_war.Over || _war.Fight != null) return;
            int region = button.ButtonIndex == MouseButton.Left ? _signs.Under(button.Position) is >= 0 and var sign ? sign : _view.RegionUnder(button.Position) : -1;
            if (region >= 0) Main.Click();
            if (!_war.IsLast && (region < 0 || region != _chosen)) Choose(region < 0 ? null : region); // there it is about all. A second press leaves it chosen: whoever clicks twice had nothing in the hand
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
            if (_question != null) CloseQuestion();
            else if (_news != null) Hurry();
            else if (_chosen != null && _war.Fight == null && !_war.IsLast && !_offered) Choose(null);
            else Closed?.Invoke();
        }
        else if (key.PhysicalKeycode is Key.Enter or Key.KpEnter or Key.Space)
        {
            if (_news != null && _question == null) Hurry(); else return;
        }
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void Begin()
    {
        if (_friends != null) { BeginTogether(); return; }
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
    /// <summary>Where the names of the regions stand, so that nothing else is written over them.</summary>
    internal readonly Rect2[] Names = new Rect2[Coast.Regions.Length];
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
        AddKeys();
    }

    // For the controller: the cross goes from button to button, so what can be chosen has one while it is in use. And one for all that plays by itself.
    private readonly Button[] _keys = [.. Coast.Regions.Select(_ => new Button())];
    private readonly Button _skip = new();

    private void AddKeys()
    {
        foreach (Button key in (Button[])[.. _keys, _skip])
        {
            (key.Visible, key.FocusMode, key.Size) = (false, FocusModeEnum.None, new Vector2(66, 66));
            foreach (string look in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"]) key.AddThemeStyleboxOverride(look, new StyleBoxEmpty());
            AddChild(key);
        }
        for (int n = 0; n < _keys.Length; n++) { int region = n; (_keys[n].Name, _keys[n].Size) = ($"Region{n}", new Vector2(66, 66)); _keys[n].Pressed += () => { Main.Click(); screen.Choose(region); }; } // no text
        _skip.Name = "Skip"; // no text
        _skip.Pressed += screen.Hurry;
    }

    // The camera glides after a choice. Until it stands the ring stays on this one, unless the player goes on.
    private Control? _held;
    private double _until;
    private bool _had;

    public void Hold(int region) { PlaceKeys(); (_held, _until) = (_keys[region], _clock + 1.6); PadHand.Show(_held); }

    private void PlaceKeys()
    {
        Rect2 room = new Rect2(0, Menu.HeadHigh, Size.X, Size.Y - Menu.HeadHigh - SlabFoot.High).Grow(-34);
        _skip.Visible = Pad.InUse && screen.Plays;
        (_skip.Position, _skip.Size) = (new Vector2(Size.X / 2 - 200, Size.Y - SlabFoot.Low - 96), new Vector2(400, 80));
        for (int n = 0; n < _keys.Length; n++)
        {
            Vector2 at = screen.View.Camera.UnprojectPosition(screen.View.PlaceOf(n) + Above);
            (bool open, bool threatened, _) = State(n);
            _keys[n].Visible = Pad.InUse && (open || threatened) && room.HasPoint(at);
            _keys[n].Position = at - _keys[n].Size / 2;
        }
        // The first look goes to the map, and not to the button that leaves it.
        Control? first = _skip.Visible ? _skip : _keys.FirstOrDefault(k => k.Visible);
        if (first != null && !_had && _held == null) { (_held, _until) = (first, _clock + 0.3); PadHand.Show(first); }
        _had = first != null;
        if (_held == null) return;
        if (_clock > _until || PadHand.Goal is { } other && other != _held || !_held.Visible) _held = null; else PadHand.Show(_held);
    }

    internal static readonly Vector3 Above = new(0, 26, -13);

    public override void _Process(double delta) { _clock += delta; PlaceKeys(); QueueRedraw(); }

    /// <summary>The region whose sign is at a place, or -1.</summary>
    public int Under(Vector2 point)
    {
        int near = Enumerable.Range(0, _at.Length).MinBy(n => point.DistanceSquaredTo(_at[n]));
        if (point.DistanceTo(_at[near]) < 44) return near;
        return Array.FindIndex(Names, name => name.HasPoint(point)); // its name belongs to it
    }

    public override void _Draw()
    {
        CoastView view = screen.View;
        foreach (Region region in Coast.Regions.OrderBy(r => r.Y))
        {
            int n = region.Number, owner = view.OwnerOf(n);
            Vector3 place = view.PlaceOf(n) + Above;
            if (view.Camera.IsPositionBehind(place)) continue;
            Vector2 at = _at[n] = view.Camera.UnprojectPosition(place);
            if (at.Y + 24 < Menu.HeadHigh || screen.Covers(new Rect2(at - new Vector2(70, 34), 140, 110))) continue; // nothing looks out from behind a panel or through the line at the top
            (bool open, bool threatened, bool chosen) = State(n);
            Color colour = Sides.Colour(owner), ring = threatened ? Look.Danger : open || chosen ? Menu.Gold : new Color("0a141b");
            float beat = 0.5f + 0.5f * Mathf.Sin((float)_clock * 4), size = chosen ? 34 : open || threatened ? 31 + 2 * beat : 16, strong = _loud < 0 || _loud == n ? 1 : 0.55f;
            DrawLine(at + new Vector2(0, size), at + new Vector2(0, size + 9), new Color(ring, strong), 3, true);
            if (open || threatened) DrawCircle(at, size + 5 + 5 * beat, new Color(ring, 0.30f * (1 - beat) * strong), true, -1, true);
            DrawCircle(at, size + 3, new Color(new Color("05090c"), strong), true, -1, true);
            DrawCircle(at, size + 1.5f, new Color(ring == new Color("0a141b") ? colour.Lightened(0.45f) : ring, strong), true, -1, true);
            DrawCircle(at, size - 1.5f, new Color(colour.Darkened(0.42f), strong), true, -1, true);
            Look.Icon(this, IconOf(region.Aid), at, size * 1.22f, new Color(1, 1, 1, strong));
            // What a win there brings, all that falls along with it: the best one is seen at once.
            if (open && !War.IsLast && War.Gains(n).Length is > 1 and var gains)
            {
                (string more, var beside) = ($"+{gains}", at + new Vector2(size + 8, 11)); // no text
                DrawStringOutline(Look.Title, beside, more, HorizontalAlignment.Left, -1, 34, 12, new Color(0.01f, 0.03f, 0.045f, 0.95f * strong));
                DrawString(Look.Title, beside, more, HorizontalAlignment.Left, -1, 34, new Color(Menu.Gold, strong));
            }
            // The last region of an enemy has a star.
            if (War.IsCapital(n)) Look.Relief(this, "best", at + new Vector2(size * 0.86f, -size * 0.86f), 21, Menu.Gold); // no text
            string name = Shown(region.Name);
            int letters = 21;
            float wide = Look.Wide(name, letters, Look.Strong);
            var text = new Vector2(at.X - wide / 2, at.Y + size + 28);
            Names[n] = new Rect2(at.X - wide / 2 - 4, at.Y - size, wide + 8, 2 * size + 46);
            DrawStringOutline(Look.Strong, text, name, HorizontalAlignment.Left, -1, letters, 11, new Color(0.01f, 0.03f, 0.045f, 0.95f * strong));
            DrawString(Look.Strong, text, name, HorizontalAlignment.Left, -1, letters, new Color(open || chosen ? Menu.Ink : new Color("cfdde4"), strong));
            // Armies: one bar for each. None: whoever takes the region beside it gets this one too.
            int army = view.ArmyOf(n);
            for (int a = 0; a < army; a++) { var box = new Rect2(at.X - (army * 14 - 3) / 2f + a * 14, at.Y + size + 35, 11, 8); DrawRect(box.Grow(1.5f), new Color(0.01f, 0.03f, 0.045f, 0.9f * strong)); DrawRect(box, new Color(Sides.Ink(colour), strong)); }
        }
    }
}
