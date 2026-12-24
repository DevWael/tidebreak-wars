using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The start screen, the pause screen and the results.</summary>
public partial class Main : Node
{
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
    private double _rateTime, _played;
    private int _drawn; // frames of the match so far, without pauses
    /// <summary>Of the game, for every report that comes back to us.</summary>
    public static string Version => ProjectSettings.GetSetting("application/config/version", "?").AsString();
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
        else if (arguments.FirstOrDefault(a => a.StartsWith("--parade=")) is { } parade) AddChild(new Parade(parade[9..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--showcase=")) is { } showcase) AddChild(new Showcase(this, showcase[11..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--screens=")) is { } screens) AddChild(new Screens(this, screens[10..]));
        else if (arguments.Contains("--budget"))
        {
            List<string> wrong;
            try { wrong = Budget.Check(); }
            catch (Exception problem) { wrong = [problem.ToString()]; } // without this the program would go on forever
            foreach (string line in wrong) GD.Print("FAIL " + line);
            GD.Print(wrong.Count == 0 ? "BUDGET PASS" : $"BUDGET FAIL {wrong.Count}");
            GetTree().Quit(wrong.Count);
        }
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
        if (_battle is { Paused: false } && _battle.Now.Winner < 0) (_played, _drawn) = (_played + delta, _drawn + 1);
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

    /// <summary>For development pictures and tests: a match with a level and nothing else chosen.</summary>
    public Battle StartMatch(BotLevel level, bool demo = false, bool open = false, bool bases = false)
    {
        ulong seed = demo ? 3 : NewSeed();
        BotLevel? blue = demo ? BotLevel.Medium : null;
        string map = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map="))?[6..] ?? Map.WaddenSea;
        return StartMatch((bases ? MatchSetup.Bases(seed, blue, level) : MatchSetup.Duel(seed, blue, level)) with { Map = map }, open);
    }

    private static ulong NewSeed() => SelfTest.Started ? SelfTest.Seed : (ulong)Time.GetUnixTimeFromSystem();

    public Battle StartMatch(MatchSetup setup, bool open = false)
    {
        Close();
        EndBattle();
        _matches++;
        (_played, _drawn) = (0, 0);
        _battle = new Battle(setup, open);
        AddChild(_battle);
        var layer = new CanvasLayer { Layer = 1 };
        _battle.AddChild(layer);
        layer.AddChild(Hud = new Hud(_battle));
        _battle.Finished += ShowResult;
        return _battle;
    }

    /// <summary>Building the world takes a moment. The loading screen stays until the first pictures are drawn.</summary>
    private async void LoadMatch()
    {
        MatchSetup setup = MatchChoice.Setup(NewSeed());
        ShowLoading(setup);
        for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(this) || !IsInsideTree()) return;
        StartMatch(setup);
        Battle battle = _battle!;
        _loading = true;
        ShowLoading(setup);
        battle.Paused = true;
        for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _loading = false;
        if (!IsInstanceValid(this) || !IsInsideTree() || _battle != battle) return;
        Close();
        battle.Paused = false;
    }

    /// <summary>Who plays against whom, while the world is built.</summary>
    private void ShowLoading(MatchSetup setup)
    {
        VBoxContainer box = Open("LOADING", "The tide is coming in", solid: true);
        if (Nation.Find(setup.Players[Battle.Player].Country) is not { } own || Nation.Find(setup.Players[1].Country) is not { } enemy) return;
        HBoxContainer row = Row(box);
        row.AddThemeConstantOverride("separation", 40);
        AddFlag(row, own);
        Words(row, "against", 24, new Color("a9bfca"));
        AddFlag(row, enemy);
    }

    private static void AddFlag(Container into, Nation nation)
    {
        var column = new VBoxContainer();
        into.AddChild(column);
        column.AddChild(new TextureRect { Texture = nation.Flag, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(330, 220), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps });
        Label name = Words(column, nation.Name, 30);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.AddThemeFontOverride("font", Look.Title);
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
        Task.Run(() => Landscape.Of(new Map(MatchChoice.Map))); // so that the first match starts sooner
        Close();
        var setup = new SetupScreen();
        setup.Start += LoadMatch;
        setup.Help += ShowHelp;
        setup.Options += () => ShowSettings(ShowStart);
        setup.SpeedTest += () => GetTree().ChangeSceneToFile(SpeedTestScene);
        setup.Credits += ShowCredits;
        setup.Quit += () => GetTree().Quit();
        _layer.AddChild(setup);
        _screen = setup;
    }

    /// <summary>For development pictures: the menus that need no battle.</summary>
    internal static readonly string[] Previews = ["start", "help", "credits", "graphics", "video", "sound", "controls", "loading"];

    internal void Preview(string name)
    {
        switch (name)
        {
            case "help": ShowHelp(); break;
            case "credits": ShowCredits(); break;
            case "loading": MatchChoice.Load(); ShowLoading(MatchChoice.Setup(1)); break;
            case "pause": ShowPause(); break;
            case "graphics" or "video" or "sound" or "controls": ShowSettings(_battle != null ? ShowPause : ShowStart); ((SettingsScreen)_screen!).Open(Enum.Parse<SettingsScreen.Tab>(name, true)); break;
            default: ShowStart(); break;
        }
    }

    private void ShowHelp()
    {
        VBoxContainer box = Open("HOW TO PLAY", MatchChoice.Bases ? "Build a base, use the tide, destroy the enemy" : "Hold the vents, use the tide, get 1,000 points");
        Words(box, MatchChoice.Bases ? BasesText : VentsText, 20);
        Words(box, Keys.Overview(), 16, new Color("a9bfca"));
        AddKey(Row(box), "Back", ShowStart, true);
    }

    private const string VentsText =
        "The map is hidden. Send units out to find the enemy and the vents on the seabed, which lie elsewhere in every match. A vent you hold earns a point a second, 1,000 win.\n" +
        "At Ebb the seabed is dry and tanks take the vents. At Flood ships take them, and see over the cliffs. Tanks left on the flats then will drown.\n" +
        "Hovercraft go anywhere and see far, but they are fragile. From a cliff you see down, from below you do not see up.\n" +
        "The computer sees only what its units see, too. Fresh units arrive every 30 seconds, damaged ones repair at your base. A match takes 8 to 10 minutes.";

    private const string BasesText =
        "Your Harbour Command makes buildings. Power first (Fusion Plant), then brine extractors on vents you hold: they pay for everything. War Hangar and Naval Yard make units.\n" +
        "Destroy every enemy building that makes something, and you win. A ready building waits until you find a place for it.\n" +
        "On the flats a building stops at Flood, unless it stands on sea legs. Tanks left there drown. At Flood ships pass where tanks drove before.\n" +
        "The map is hidden, and the computer sees only what its units see. Wrecks hold brine-fire for whoever gets there first.";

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
            $"{(won ? "Won" : "Lost")} {(battle.Base == null ? $"{now.Score[0]} to {now.Score[1]} " : "")}against {battle.EnemyName} in {seconds / 60}:{seconds % 60:00}\n" +
            $"Vents taken: you {now.VentsTaken[0]}, enemy {now.VentsTaken[1]}. " + (battle.Base == null ? $"The lead changed {now.LeadChanges} times.\n" : $"Brine-fire earned: you {battle.Match.Players[0].Earned:N0}, enemy {battle.Match.Players[1].Earned:N0}.\n") +
            $"Lost in battle: you {now.LostInBattle[0]}, enemy {now.LostInBattle[1]}. Lost to the sea: you {now.LostToWater[0]}, enemy {now.LostToWater[1]}.\n" +
            (battle.Match.Bots.Count > 0 ? $"At the end the enemy played {TemperText[(int)battle.Match.Bots[0].Temper]}.{Opinion(battle.Match.Bots[0])}\n" : "") +
            $"Orders given: {battle.OrdersGiven}. Longest time without an order: {battle.LongestWait:F0} seconds.\n" +
            $"Version {Version}. {battle.Match.Setup.Map}, {(battle.Base == null ? "vents only" : "with bases")}. Graphics {Graphics.Level?.ToString() ?? "your own mix"} at {Video.DrawnLines:F0}p, {_drawn / Math.Max(_played, 0.001):F0} frames a second on average.";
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
        AddKey(row, "Play again", LoadMatch);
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
        file.StoreLine($"seed {battle.Seed} level {battle.Level} countries {string.Join(" ", battle.Match.Setup.Players.Select(p => p.Country ?? "none"))} weapons {battle.Match.Setup.Weapons} map {(battle.Match.Setup.MapKnown ? "known" : "hidden")} mode {battle.Match.Setup.Mode} fingerprint {battle.Match.Fingerprint():X16}");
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

    internal static Label Words(Node into, string text, int size, Color? colour = null)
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

    /// <summary>The sound of a button.</summary>
    internal static void Click() => _click?.Play();

    internal static Button AddKey(Container into, string text, Action press, bool main = false)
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
