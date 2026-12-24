using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The start screen, the pause screen and the results.</summary>
public partial class Main : Node
{
    // The order of BotLevel. Extra or missing units are always mentioned here.
    private static readonly string[] LevelText =
    [
        "Slow, forgets the tide and sends few units at a time. A tank less in each wave, at most 30 units.",
        "Knows the tide and sends hurt units home. Same units as you, at most 36.",
        "Quick, looks far ahead and learns your habits. Same units as you.",
        "Like Hard, but it compares more plans. One extra unit in each wave, at most 42.",
    ];

    // In a match with bases the computer has the same money, prices and army limit as the player.
    private static readonly string[] BaseLevelText =
    [
        "Builds slowly, with long rests. One factory, small attacks.",
        "Builds steadily with two factories and four extractors.",
        "Builds without a rest and attacks with larger armies.",
        "Like Hard, with more factories, extractors and scouts.",
    ];

    // How the computer led its army, in the order of Temper.
    private static readonly string[] TemperText = ["carefully, sparing its units", "boldly, trading units for ground", "patiently, playing for the next tide"];

    /// <summary>What the computer made of the player. Only Hard and Admiral learn.</summary>
    private static string Opinion(Bot bot) => bot.Lessons < 4 || Math.Abs(bot.Respect - 100) < 15 ? "" : $" It found that your army fights {(bot.Respect > 100 ? "better" : "worse")} than it had expected.";

    private Battle? _battle;
    private CanvasLayer _layer = null!;
    private Control? _screen;
    private int _matches;
    private bool _loading;
    private const string SpeedTestScene = "res://SpeedTest.tscn";
    private Label? _told;
    private Label _rate = null!;
    private double _rateTime;
    private int _rateFrames;
    private readonly Music _music = new();
    private static AudioStreamPlayer? _click;
    private readonly AudioStreamPlayer _sample = new();
    private double _sampleLeft;

    public override void _Ready()
    {
        AddChild(_music);
        AddChild(_click = new AudioStreamPlayer { Bus = "Effects", Stream = Sounds.Load("click"), VolumeDb = -2 });
        AddChild(_sample);
        AddChild(_layer = new CanvasLayer { Layer = 2 });
        string[] arguments = OS.GetCmdlineUserArgs();
        string? pictures = arguments.FirstOrDefault(a => a.StartsWith("--pictures="))?[11..];
        string? views = arguments.FirstOrDefault(a => a.StartsWith("--views="))?[8..];
        Graphics.Adapts = Graphics.OwnsWindow = arguments.Length == 0;
        if (arguments.Contains("--selftest")) Video.Load("user://graphics-test.cfg"); // the player's own choice stays as it is
        else if (arguments.Length == 0 || arguments.Contains("--speedtest")) Video.Load();
        Graphics.ReadOptions(arguments);
        Graphics.Lowered += Tell;
        AddChild(new Graphics());
        _rate = Words(_layer, "", 18, new Color("f5b041"));
        _rate.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _rate.Position = new Vector2(_rate.Position.X - 220, 46);
        _rate.CustomMinimumSize = new Vector2(200, 0);
        _rate.HorizontalAlignment = HorizontalAlignment.Right;
        if (views != null) AddChild(new Views(this, views, arguments.First(a => a.StartsWith("--at="))[5..]));
        else if (pictures != null) AddChild(new Pictures(this, pictures));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--stage=")) is { } stage) AddChild(new Stage(this, stage[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--portraits=")) is { } portraits) AddChild(new Portraits(portraits[12..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--showcase=")) is { } showcase) AddChild(new Showcase(this, showcase[11..]));
        else if (arguments.Contains("--speedtest")) GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, SpeedTestScene);
        else if (arguments.FirstOrDefault(x => x.StartsWith("--reel=")) is { } reel) AddChild(new Reel(this, reel[7..].ToFloat()));
        else if (arguments.Contains("--selftest") && !SelfTest.Started) AddChild(new SelfTest(this));
        else ShowStart();
    }

    public Music Music => _music;

    public override void _ExitTree() => Graphics.Lowered -= Tell;

    /// <summary>A short message that stays for a while, over the battle.</summary>
    private void Tell(string text)
    {
        StopTelling();
        Label label = _told = Words(_layer, text, 24, new Color("f5b041"));
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 8);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        label.Position += Vector2.Down * 330; // under the tide clock and the messages of the battle
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.CreateTween().TweenCallback(Callable.From(StopTelling)).SetDelay(9);
    }

    private void StopTelling()
    {
        _told?.QueueFree();
        _told = null;
    }

    private void ShowRate(double delta)
    {
        _rate.Visible = Video.Has(Setting.ShowRate) && _battle != null;
        _rateTime += delta;
        _rateFrames++;
        if (_rateTime < 0.5) return;
        _rate.Text = $"{_rateFrames / _rateTime:F0} fps";
        _rateTime = _rateFrames = 0;
    }

    public override void _Process(double delta)
    {
        ShowRate(delta);
        if (_sample.Playing && (_sampleLeft -= delta) < 0) _sample.Stop();
        if (_battle != null && _battle.Now.Winner < 0) _music.FollowBattle(_battle.Heat);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) return;
        if (_screen is SettingsScreen settings) { settings.GoBack(); GetViewport().SetInputAsHandled(); return; }
        if (_battle == null || _battle.Now.Winner >= 0 || _loading) return;
        if (_battle.Paused) Resume(); else ShowPause();
        GetViewport().SetInputAsHandled();
    }

    public Hud? Hud { get; private set; }
    public bool HasScreen => _screen != null;

    public Battle StartMatch(BotLevel level, bool demo = false, bool open = false, bool bases = false)
    {
        Close();
        EndBattle();
        _matches++;
        _battle = new Battle(level, demo ? 3 : SelfTest.Started ? SelfTest.Seed : (ulong)Time.GetUnixTimeFromSystem(), Settings.MapKnown && !demo, demo, open, bases);
        AddChild(_battle);
        var layer = new CanvasLayer { Layer = 1 };
        _battle.AddChild(layer);
        layer.AddChild(Hud = new Hud(_battle));
        _battle.Finished += ShowResult;
        return _battle;
    }

    /// <summary>Building the world takes a moment. The loading screen stays until the first pictures are drawn.</summary>
    private async void LoadMatch(BotLevel level)
    {
        Open("LOADING", "The tide is coming in");
        for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        StartMatch(level, bases: Settings.WithBases);
        Battle battle = _battle!;
        _loading = true;
        Open("LOADING", "The tide is coming in", solid: true);
        battle.Paused = true;
        for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _loading = false;
        if (!IsInstanceValid(this) || !IsInsideTree() || _battle != battle) return;
        Close();
        battle.Paused = false;
    }

    private void EndBattle()
    {
        _battle?.QueueFree();
        _battle = null;
    }

    public void ShowStart()
    {
        EndBattle();
        _music.Set(Music.Mood.Menu);
        Task.Run(() => Landscape.Of(new Map(Settings.WithBases ? Map.Harbour : Map.Name))); // so that the first match starts sooner
        VBoxContainer box = Open("TIDEBREAK WARS", Settings.WithBases ? "Build a base, use the tide, destroy the enemy" : "Tide test: is the moving sea fun?");
        Words(box, Settings.WithBases ? BasesText : "The map is hidden. Send units out to find the enemy and the vents on the seabed, which lie elsewhere in every match. A vent you hold earns a point a second, 1,000 win.\n" +
            "At Ebb the seabed is dry and tanks take the vents. At Flood ships take them, and see over the cliffs. Tanks left on the flats then will drown.\n" +
            "Hovercraft go anywhere and see far, but they are fragile. From a cliff you see down, from below you do not see up.\n" +
            "The computer sees only what its units see, too. Fresh units arrive every 30 seconds, damaged ones repair at your base. A match takes 8 to 10 minutes.", 20);
        Words(box, Keys.Overview(), 16, new Color("a9bfca"));
        HBoxContainer levels = Row(box);
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            var column = new VBoxContainer();
            levels.AddChild(column);
            AddKey(column, $"Start: {level}", () => LoadMatch(level), level == BotLevel.Easy).CustomMinimumSize = new Vector2(270, 56);
            Label about = Words(column, (Settings.WithBases ? BaseLevelText : LevelText)[(int)level], 15, new Color("a9bfca"));
            about.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            about.CustomMinimumSize = new Vector2(270, 0);
        }
        HBoxContainer row = Row(box);
        AddKey(row, ModeText, () => { Settings.SetWithBases(!Settings.WithBases); ShowStart(); });
        Button map = AddKey(row, MapText, () => Settings.SetMapKnown(!Settings.MapKnown));
        map.Pressed += () => map.Text = MapText;
        AddKey(row, "Settings", () => ShowSettings(ShowStart));
        AddKey(row, "Speed test", () => GetTree().ChangeSceneToFile(SpeedTestScene));
        AddKey(row, "Sound credits", ShowCredits);
        AddKey(row, "Quit", () => GetTree().Quit());
    }

    private const string BasesText =
        "Your Harbour Command makes buildings. Power first (Fusion Plant), then brine extractors on vents you hold: they pay for everything. War Hangar and Naval Yard make units.\n" +
        "Destroy every enemy building that makes something, and you win. A ready building waits until you find a place for it.\n" +
        "On the flats a building stops at Flood, unless it stands on sea legs. Tanks left there drown. At Flood ships pass where tanks drove before.\n" +
        "The map is hidden, and the computer sees only what its units see. Wrecks hold brine-fire for whoever gets there first.";

    private static string ModeText => Settings.WithBases ? "Match: with bases" : "Match: vents only";
    private static string MapText => Settings.MapKnown ? "Map: known" : "Map: hidden";

    private void ShowCredits()
    {
        VBoxContainer box = Open("SOUND CREDITS", "The people behind the sounds");
        Words(box, Godot.FileAccess.GetFileAsString("res://sounds/credits.txt"), 18);
        AddKey(Row(box), "Back", ShowStart, true);
    }

    private void ShowPause()
    {
        _battle!.Paused = true;
        VBoxContainer box = Open("PAUSED", "The tide is waiting for you");
        Words(box, Keys.Overview(), 17);
        HBoxContainer row = Row(box);
        AddKey(row, "Resume", Resume, true);
        AddKey(row, "Settings", () => ShowSettings(ShowPause));
        AddKey(row, "Give up", ShowStart);
    }

    private void ShowSettings(Action back)
    {
        Close();
        var settings = new SettingsScreen(_battle != null);
        settings.Closed += back;
        settings.Sample += Sample;
        settings.Measure += () => { SpeedTest.Chooses = true; GetTree().ChangeSceneToFile(SpeedTestScene); };
        _layer.AddChild(settings);
        _screen = settings;
    }

    // Lets the player hear what a slider does. Music is always playing, so it needs no sample.
    private void Sample(string bus)
    {
        string? name = bus switch { "Effects" => "lance0", "Voices" => "a_vent_taken1", "Ambience" => "surf", "Master" => "lance1", _ => null };
        if (name == null || _sample.Playing && _sample.Bus == bus) return;
        _sample.Stream = Sounds.Load(name);
        _sample.Bus = bus == "Master" ? "Effects" : bus;
        _sample.Play();
        _sampleLeft = 2;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && Settings.SilentInBackground) AudioServer.SetBusMute(0, true);
        else if (what == NotificationApplicationFocusIn) AudioServer.SetBusMute(0, Settings.Volume(0) < 0.01f);
    }

    private void Resume()
    {
        Close();
        if (_battle != null) _battle.Paused = false;
    }

    private void ShowResult()
    {
        Battle battle = _battle!;
        Snapshot now = battle.Now;
        bool won = now.Winner == Battle.Player;
        _music.Set(won ? Music.Mood.Won : Music.Mood.Lost);
        int seconds = now.Tick / Tide.TicksPerSecond;
        string facts =
            $"{(won ? "Won" : "Lost")} {(battle.Base == null ? $"{now.Score[0]} to {now.Score[1]} " : "")}against {battle.Level} in {seconds / 60}:{seconds % 60:00}\n" +
            $"Vents taken: you {now.VentsTaken[0]}, enemy {now.VentsTaken[1]}. " + (battle.Base == null ? $"The lead changed {now.LeadChanges} times.\n" : $"Brine-fire earned: you {battle.Match.Players[0].Earned:N0}, enemy {battle.Match.Players[1].Earned:N0}.\n") +
            $"Lost in battle: you {now.LostInBattle[0]}, enemy {now.LostInBattle[1]}. Lost to the sea: you {now.LostToWater[0]}, enemy {now.LostToWater[1]}.\n" +
            (battle.Match.Bots.Count > 0 ? $"At the end the enemy played {TemperText[(int)battle.Match.Bots[0].Temper]}.{Opinion(battle.Match.Bots[0])}\n" : "") +
            $"Orders given: {battle.OrdersGiven}. Longest time without an order: {battle.LongestWait:F0} seconds.";
        SaveMatch(battle, facts);
        VBoxContainer box = Open(won ? "VICTORY" : "DEFEAT", won ? "You used the sea better" : "The sea was on their side");
        Words(box, facts, 20);
        Words(box, "Three quick questions, then paste the answers to Claude:", 20, new Color("f5b041"));
        Ask(box, "Was the moving sea fun?", ["1 annoying", "2", "3", "4", "5 great"]);
        Ask(box, "Were you ever just waiting?", ["Often", "Sometimes", "Rarely", "Never"]);
        Ask(box, "Do you want to play again now?", ["Yes", "Maybe later", "No"]);
        HBoxContainer row = Row(box);
        Button copy = AddKey(row, "Copy for Claude", () => { }, true);
        copy.Pressed += () =>
        {
            DisplayServer.ClipboardSet($"Tidebreak Wars tide test, match {_matches}\n{facts}\n{Answers()}");
            copy.Text = "Copied";
        };
        AddKey(row, "Play again", () => LoadMatch(battle.Level));
        AddKey(row, "Menu", ShowStart);
    }

    private readonly Dictionary<string, string> _chosen = [];
    private string Answers() => string.Join("\n", _chosen.Select(a => $"{a.Key} {a.Value}"));

    private void Ask(VBoxContainer box, string question, string[] answers)
    {
        _chosen[question] = "(no answer)";
        HBoxContainer row = Row(box);
        row.AddThemeConstantOverride("separation", 10);
        Words(row, question, 20).CustomMinimumSize = new Vector2(360, 0);
        var group = new ButtonGroup();
        foreach (string answer in answers)
        {
            Button button = AddKey(row, answer, () => _chosen[question] = answer);
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.CustomMinimumSize = new Vector2(120, 44);
        }
    }

    /// <summary>The seed and the orders are enough to play the whole match again.</summary>
    private static void SaveMatch(Battle battle, string facts)
    {
        using var file = Godot.FileAccess.Open("user://last-match.txt", Godot.FileAccess.ModeFlags.Write);
        if (file == null) return;
        file.StoreLine(facts);
        file.StoreLine($"seed {battle.Seed} level {battle.Level} map {(battle.Match.Setup.MapKnown ? "known" : "hidden")} mode {battle.Match.Setup.Mode} fingerprint {battle.Match.Fingerprint():X16}");
        foreach ((int tick, Command order) in battle.Match.Log)
            if (order.Player == Battle.Player) file.StoreLine($"{tick} {order.Kind} {order.Cell} {order.Target} {string.Join(",", order.Units)}");
    }

    // ---- Building blocks ----

    private VBoxContainer Open(string title, string line, bool solid = false)
    {
        Close();
        var shade = new ColorRect { Color = new Color(0.02f, 0.05f, 0.08f, _battle == null || solid ? 1 : 0.78f) };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _layer.AddChild(shade);
        _screen = shade;
        var centre = new CenterContainer();
        centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        shade.AddChild(centre);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 22);
        centre.AddChild(box);
        Words(box, title, 64);
        Words(box, line, 24, new Color("f5b041"));
        return box;
    }

    private void Close()
    {
        StopTelling();
        _screen?.QueueFree();
        _screen = null;
    }

    private static Label Words(Node into, string text, int size, Color? colour = null)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", colour ?? new Color("eaf4f8"));
        label.AddThemeConstantOverride("line_spacing", 6);
        into.AddChild(label);
        return label;
    }

    private static HBoxContainer Row(VBoxContainer box)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        box.AddChild(row);
        return row;
    }

    private static Button AddKey(Container into, string text, Action press, bool main = false)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(190, 56), FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 20);
        foreach ((string state, Color colour) in (ReadOnlySpan<(string, Color)>)[
            ("normal", main ? new Color("f5b041") : new Color("1b2f3c")), ("hover", main ? new Color("ffc766") : new Color("2a4658")), ("pressed", new Color("3f8f5a"))])
        {
            var style = new StyleBoxFlat { BgColor = colour, ContentMarginLeft = 16, ContentMarginRight = 16 };
            style.SetCornerRadiusAll(6);
            button.AddThemeStyleboxOverride(state, style);
        }
        button.AddThemeColorOverride("font_color", main ? new Color("1a1200") : new Color("eaf4f8"));
        button.AddThemeColorOverride("font_hover_color", main ? new Color("1a1200") : Colors.White);
        button.Pressed += () => _click?.Play();
        button.Pressed += press;
        into.AddChild(button);
        return button;
    }
}
