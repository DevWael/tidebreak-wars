using Godot;
using TidebreakWars.Record;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>Leads from one screen to the next: the first screen, the set-up, the match, the pause and the results.</summary>
public partial class Main : Node
{
    // How the computer led its army, in the order of Temper.
    private static readonly string[] TemperText = [N("At the end the enemy played carefully, sparing its units."), N("At the end the enemy played boldly, trading units for ground."), N("At the end the enemy played patiently, playing for the next tide.")];

    /// <summary>What the computer made of the player. Only Hard and Admiral learn.</summary>
    private static string Opinion(Bot bot) => bot.Lessons < 4 || Math.Abs(bot.Respect - 100) < 15 ? "" : " " + (bot.Respect > 100 ? T("It found that your army fights better than it had expected.") : T("It found that your army fights worse than it had expected."));

    private Battle? _battle;
    private CanvasLayer _layer = null!;
    private Control? _screen;
    private Action? _back; // what Esc does on this screen
    private int _matches;
    private bool _loading;
    private const string SpeedTestScene = "res://SpeedTest.tscn";
    private Label? _told;
    private Label _rate = null!;
    private double _rateTime, _played;
    private static bool _begun;
    private int _drawn; // frames of the match so far, without pauses
    /// <summary>Of the game, for every report that comes back to us.</summary>
    public static string Version => ProjectSettings.GetSetting("application/config/version", "?").AsString();
    private int _rateFrames;
    private readonly Music _music = new();
    private static AudioStreamPlayer? _click, _point;
    private readonly AudioStreamPlayer _sample = new();
    private double _sampleLeft;

    public override void _Ready()
    {
        GetTree().AutoAcceptQuit = false; // closing the window saves the match first: see CloseGame
        AddChild(_music);
        AddChild(_click = new AudioStreamPlayer { Bus = "Effects", Stream = Sounds.Load("click"), VolumeDb = -2 }); // no text
        AddChild(_point = new AudioStreamPlayer { Bus = "Effects", Stream = Sounds.Load("click"), VolumeDb = -20, PitchScale = 1.5f }); // no text
        AddChild(_sample);
        AddChild(_layer = new CanvasLayer { Layer = 2 });
        PadHand.Serve(this);
        string[] arguments = OS.GetCmdlineUserArgs();
        FarDoor.Begin(arguments);
        AddChild(new FarBell(this));
        // The speed test has begun the game again for its next part. After that it is a game like every other.
        bool part = !_begun && arguments.Length == 0 && SpeedTest.GoesOn();
        if (!part && !_begun && arguments.Length == 0) SpeedTest.TidyParts();
        WindowPoints.Rests = part;
        string? pictures = arguments.FirstOrDefault(a => a.StartsWith("--pictures="))?[11..];
        string? views = arguments.FirstOrDefault(a => a.StartsWith("--views="))?[8..];
        Graphics.Adapts = Graphics.OwnsWindow = arguments.Length == 0;
        if (arguments.Contains("--selftest")) Video.Load("user://graphics-test.cfg"); // the player's own choice stays as it is
        else if (arguments.Length == 0 || arguments.Contains("--speedtest") || arguments.Any(a => a.StartsWith("--earned"))) Video.Load();
        Graphics.ReadOptions(arguments);
        if (arguments.Contains("--plain-sides")) Settings.Pretend(Habit.PlainSides);
        // Before Graphics writes the same thing down. A visit from the speed test has begun long ago.
        bool again = Graphics.OwnsWindow && !_begun && WindowPoints.BeginAgain(GetTree());
        _begun = true;
        if (again) Graphics.OwnsWindow = false; // no full screen for a moment
        Graphics.Lowered += Tell;
        AddChild(new Graphics());
        _rate = Words(_layer, "", 18, new Color("f5b041"));
        _rate.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _rate.Position = new Vector2(_rate.Position.X - 220, 46);
        _rate.CustomMinimumSize = new Vector2(200, 0);
        _rate.HorizontalAlignment = HorizontalAlignment.Right;
        if (views != null) AddChild(new Views(this, views, arguments.First(a => a.StartsWith("--at="))[5..]));
        else if (pictures != null) AddChild(new Pictures(this, pictures));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--diary=")) is { } diary) AddChild(new Diary(this, diary[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--stage=")) is { } stage) AddChild(new Stage(this, stage[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--abilities=")) is { } shown) AddChild(new AbilityStage(this, shown[12..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--range=")) is { } range) AddChild(new Range(this, range[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--inspect=")) is { } inspect) AddChild(new Inspect(this, inspect[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--curtain=")) is { } curtain) AddChild(new Curtain(this, curtain[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--saga=")) is { } saga) AddChild(new StoryLook(this, saga[7..]));
        else if (arguments.Any(a => a.StartsWith("--match-film="))) AddChild(new FilmStrip(this));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--trailer=")) is { } trailer) AddChild(new Trailer(this, trailer[10..]));
        else if (arguments.Any(a => a.StartsWith("--photos="))) AddChild(new PhotoStrip(this));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--twelve=")) is { } twelve) AddChild(new Twelve(this, twelve[9..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--under=")) is { } under) AddChild(new UnderLook(this, under[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--sea-look=")) is { } seaLook) AddChild(new SeaLook(this, seaLook[11..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--great=")) is { } great) AddChild(new GreatRow(this, great[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--hits=")) is { } hits) AddChild(new HitsRow(this, hits[7..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--hours-row=")) is { } hours) AddChild(new HoursRow(this, hours[12..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--film=")) is { } film) AddChild(new Film(this, film[7..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--portraits=")) is { } portraits) AddChild(new Portraits(portraits[12..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--parade=")) is { } parade) AddChild(new Parade(parade[9..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--lifegallery=")) is { } gallery) AddChild(new LifeGallery(gallery[14..]));
        else if (arguments.Contains("--armoury-pack")) { Standins.Make(); Beside.Quit(GetTree()); }
        else if (arguments.FirstOrDefault(a => a.StartsWith("--armoury=")) is { } armoury) AddChild(new ArmouryLook(this, armoury[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--coast=")) is { } coast) AddChild(new CoastLook(this, coast[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--showcase=")) is { } showcase) AddChild(new Showcase(this, showcase[11..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--screens=")) is { } screens) AddChild(new Screens(this, screens[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--sea-field=")) is { } field)
        {
            var land = Landscape.Of(WantedMap ?? MapFile.All[0].Title);
            ulong from = Time.GetTicksMsec();
            var sea = new SeaField(land);
            GD.Print($"sea field: {Time.GetTicksMsec() - from} ms");
            sea.Save(field[12..]);
            Beside.Quit(GetTree());
        }
        else if (arguments.FirstOrDefault(a => a.StartsWith("--goodbye=")) is { } goodbye) AddChild(new Goodbye(this, goodbye[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--apart=")) is { } apart) AddChild(new KnownApart(this, apart[8..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--weigh=")) is { } weigh) AddChild(new Weigh(this, weigh[8..]));
        else if (arguments.Contains("--budget"))
        {
            List<string> wrong;
            try { wrong = Budget.Check(); }
            catch (Exception problem) { wrong = [problem.ToString()]; } // without this the program would go on forever
            if (Budget.CountsPictures) AddChild(new Weigh(this, "fight", kilobytes => Say([.. wrong, .. Budget.Check(kilobytes)]))); // no text
            else Say(wrong);

            void Say(List<string> wrong)
            {
                foreach (string line in wrong) GD.Print("FAIL " + line);
                GD.Print(wrong.Count == 0 ? "BUDGET PASS" : $"BUDGET FAIL {wrong.Count}");
                Beside.Quit(GetTree(), wrong.Count);
            }
        }
        else if (arguments.FirstOrDefault(a => a.StartsWith("--lifemap=")) is { } life) Beside.Quit(GetTree(), LifeMapCheck.Run(life[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--landmap=")) is { } sown) Beside.Quit(GetTree(), LandMapCheck.Run(sown[10..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--daily=")) is { } days) Beside.Quit(GetTree(), DailyCheck.Run(days[8..]));
        else if (arguments.Contains("--speedtest")) GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, SpeedTestScene);
        else if (arguments.FirstOrDefault(x => x.StartsWith("--reel=")) is { } reel) AddChild(new Reel(this, reel[7..].ToFloat()));
        else if (arguments.Contains("--selftest") && !SelfTest.Started) AddChild(new SelfTest(this));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--narrator=")) is { } narrated) AddChild(new NarratorCheck(this, narrated[11..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--loads=")) is { } loads) { ShowHome(); AddChild(new LoadTest(this, loads[8..].Split(';'))); }
        else if (arguments.FirstOrDefault(a => a == "--pages" || a.StartsWith("--pages=")) is { } pages) { Records.Use(Records.Own); Saves.Use(Saves.Own); Replays.Use(Replays.Own); ShowHome(); Rehearsal.BeginPages(); AddChild(new PageTimes(this, pages.Length > 8 ? pages[8..] : "")); } // no text
        else if (arguments.FirstOrDefault(a => a.StartsWith("--firsts=")) is { } firsts) { ShowHome(); AddChild(new Firsts(this, firsts[9..])); if (arguments.FirstOrDefault(a => a.StartsWith("--stall=")) is { } length) AddChild(new Stalls(this, length[8..].ToFloat())); }
        else if (arguments.FirstOrDefault(a => a.StartsWith("--together=")) is { } friends) AddChild(new TogetherShow(this, friends[11..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--break-play=")) is { } breaks) AddChild(new BreakPlay(this, breaks[13..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--evening-show=")) is { } evening) AddChild(new EveningShow(this, evening[15..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--friends-show=")) is { } company) AddChild(new FriendsShow(this, company[15..]));
        else if (arguments.FirstOrDefault(a => a.StartsWith("--war-show=")) is { } war) AddChild(new WarShow(this, war[11..]));
        else if (arguments.Contains("--soundtest")) AddChild(new SoundTest(this));
        else if (arguments.Contains("--skirmish")) // straight into a match, for example with --map=practice-eight
        {
            MatchChoice.Load();
            AddChild(new Stalls(this));
            if (WantedMap is { } map) MatchChoice.UseMap(map); // before the places are dealt out
            MatchSetup wanted = WantedMission(BotLevel.Medium) ?? WantedTeams(NewSeed(), true) ?? MatchChoice.Setup(NewSeed());
            // Development only: --from=12 lets an Admiral lead your army for twelve minutes and gives it to you then
            if (arguments.FirstOrDefault(a => a.StartsWith("--from=")) is not { } from) LoadMatch(wanted);
            else
            {
                Battle late = StartMatch(wanted);
                late.Match.StandIn(0, BotLevel.Admiral);
                late.SkipTo((int)(from[7..].ToFloat() * 60 * Tide.TicksPerSecond));
                late.Match.StandAside(0);
            }
        }
        else if (part) GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, SpeedTestScene);
        else if (!again) { if (!SelfTest.Started) { Records.Use(Records.Own); Saves.Use(Saves.Own); Replays.Use(Replays.Own); AddChild(new Stalls(this)); Rehearsal.BeginPages(); } ShowHome(); if (arguments.FirstOrDefault(a => a.StartsWith("--visit=")) is { } visit) AddChild(new Visitor(this, visit[8..])); if (arguments.FirstOrDefault(a => a.StartsWith("--earned=")) is { } earned) AddChild(new Earned(this, earned[9..])); if (arguments.FirstOrDefault(a => a.StartsWith("--many-matches=")) is { } many) AddChild(new ManyMatches(this, many[15..].ToInt())); if (arguments.FirstOrDefault(a => a.StartsWith("--monkey=")) is { } monkey) AddChild(new Monkey(this, monkey[9..].ToInt())); } // the self-test comes here after the speed test
    }

    public Music Music => _music;

    public override void _ExitTree()
    {
        HomeFilm.Forget();
        CoastView.LetGo(now: true);
        Graphics.Lowered -= Tell;
        LeaveTogether();
        LeaveRace();
        DropPeak();
        TidebreakWars.Together.FarCarrier.LastWords(); // a door that the router has opened is closed again
        GetTree().AutoAcceptQuit = true; // the speed test has nothing to save
    }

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
        _rate.Visible = Video.Has(Setting.ShowRate) && _battle is { Now.Winner: < 0 }; // the page of the end has its own words in that corner
        _rateTime += delta;
        _rateFrames++;
        if (_rateTime < 0.5) return;
        _rate.Text = T($"{_rateFrames / _rateTime:F0} fps");
        _rateTime = _rateFrames = 0;
    }

    public override void _Process(double delta)
    {
        ShowRate(delta);
        Ahead.SameEdges(GetViewport());
        DoOneOfTheRest();
        Jump();
        FollowMoments();
        TellOfFiles();
        CountToSave(delta);
        LookTogether();
        LookRace();
        if (_battle == null && !_loading)
        {
            Ahead.Go(this);
            if (Ahead.Ready && !SelfTest.Started) Rehearsal.Begin();
        }
        if (_battle is { Paused: false } && _battle.Now.Winner < 0) (_played, _drawn) = (_played + delta, _drawn + 1);
        Graphics.Fights = _battle is { Paused: false, Frozen: false } && _battle.Now.Winner < 0 && _played > 20; // before that nobody is near an enemy
        if (_sample.Playing && (_sampleLeft -= delta) < 0) _sample.Stop();
        if (Filming) return; // it has its own music
        _music.Rests = !_loading && _battle is { } match && (match.Paused || match.Frozen) && match.Now.Winner < 0;
        if (_battle != null && _battle.Now.Winner < 0 && !_music.Rests) _music.FollowBattle(_battle);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) return;
        if (_back is { } back && !_loading) { back(); GetViewport().SetInputAsHandled(); return; }
        if (_battle == null || _battle.Now.Winner >= 0 || _loading) return;
        if (_battle.Replay != null) LeaveReplay(); else if (_battle.Paused) Resume(); else ShowPause();
        GetViewport().SetInputAsHandled();
    }

    public Hud? Hud { get; private set; }
    public bool HasScreen => _screen != null;
    /// <summary>For tests and pictures.</summary>
    internal Control? ScreenNow => _screen;
    internal bool Loads => _loading;
    internal Battle? Running => _battle;
    /// <summary>Which screen it is, for the controller, which comes back to where it was.</summary>
    public string ScreenName => _screen?.GetType().Name ?? "";

    /// <summary>For development pictures and tests: a match with a level and nothing else chosen.</summary>
    public Battle StartMatch(BotLevel level, bool demo = false, bool open = false, bool bases = false)
    {
        ulong seed = demo ? 3 : NewSeed();
        if (WantedMission(level, demo ? level : null) is { } mission) return StartMatch(mission, open);
        if (WantedTeams(seed, !demo) is { } teams) return StartMatch(teams, open);
        // Development only: --isle, or --isle=3 for three on the shore.
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--isle")) is { } isle)
            return StartMatch(MatchSetup.AgainstIsle(seed, NewCoast.SkerryBay.Title, level, [.. Enumerable.Range(0, isle.Length > 7 ? isle[7..].ToInt() : 1).Select(n => n == 0 && !demo && !OS.GetCmdlineUserArgs().Contains("--watch") ? (BotLevel?)null : BotLevel.Medium)]) with { Hour = OS.GetCmdlineUserArgs().Contains("--night") ? DayChoice.Night : DayChoice.Day }, open);
        // Development only: --survival, with --friend=Medium, --map=NAME and --sea=Slow.
        if (OS.GetCmdlineUserArgs().Contains("--survival"))
        {
            BotLevel? friend = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--friend="))?[9..] is { } ally ? Enum.Parse<BotLevel>(ally, true) : null;
            MatchSetup survive = MatchSetup.Survive(seed, WantedMap ?? MatchChoice.FirstMap, level, demo ? BotLevel.Medium : null, friend);
            return StartMatch((friend == null ? survive.With("france", "russia") : survive.With("france", "usa", "russia")) with { Sea = MatchChoice.SeaOption ?? SeaSpeed.Slow, Landmarks = OS.GetCmdlineUserArgs().Contains("--places"), Boons = OS.GetCmdlineUserArgs().Contains("--powers"), Giants = OS.GetCmdlineUserArgs().Contains("--giants") }, open);
        }
        BotLevel? blue = demo ? BotLevel.Medium : null;
        return StartMatch((bases ? MatchSetup.Bases(seed, blue, level) : MatchSetup.Duel(seed, blue, level)) with { Map = WantedMap ?? Map.WaddenSea, Sea = MatchChoice.SeaOption ?? SeaSpeed.Normal, Landmarks = OS.GetCmdlineUserArgs().Contains("--places"), Boons = OS.GetCmdlineUserArgs().Contains("--powers"), Giants = OS.GetCmdlineUserArgs().Contains("--giants"), Wild = OS.GetCmdlineUserArgs().Contains("--wild"), Harbour = OS.GetCmdlineUserArgs().Contains("--harbour") }, open);
    }

    /// <summary>
    /// Development only, --map=NAME: the title of a map or the name of its file, also of the plain ones for tests that nobody
    /// can choose in the menu. --map=practice-eight is the largest there can be.
    /// </summary>
    public static string? WantedMap
    {
        get
        {
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map="))?[6..] is not { } name) return null;
            if (MapFile.All.FirstOrDefault(m => m.Id == name || m.Title == name) is { } plan) return plan.Title;
            if (MapFile.Knows(name)) return name; // --map="New Coast 1.48213"
            GD.PrintErr($"There is no map '{name}'. There are: {string.Join(", ", MapFile.All.Select(m => m.Title))}");
            return null;
        }
    }

    /// <summary>
    /// Development only: --teams=1v7 with --level=Hard, --map=practice-eight, --vents instead of bases and --countries=ID,ID,...
    /// (left out: one after the other), --colours=2,0,... (numbers of docs/teams.md, from 0 on), and --places for the places to capture. It works with --skirmish, --views and --pictures.
    /// </summary>
    /// <param name="person">The first player is the person at the screen, not a computer.</param>
    public static MatchSetup? WantedTeams(ulong seed, bool person)
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        if (arguments.FirstOrDefault(a => a.StartsWith("--teams="))?[8..] is not { } teams) return null;
        BotLevel level = arguments.FirstOrDefault(a => a.StartsWith("--level="))?[8..] is { } name && Enum.TryParse(name, true, out BotLevel wanted) ? wanted : BotLevel.Medium;
        MatchSetup setup;
        try { setup = MatchSetup.Teams(seed, WantedMap ?? Map.PracticeEight, teams, level, person, arguments.Contains("--vents") ? MatchMode.Vents : MatchMode.Bases); }
        catch (ArgumentException problem) { GD.PrintErr(problem.Message); return null; }
        string[] countries = arguments.FirstOrDefault(a => a.StartsWith("--countries="))?[12..].Split(',') ?? [.. Nation.All.Select(n => n.Id)];
        setup = setup.With([.. setup.Players.Select((_, n) => countries[n % countries.Length])]);
        if (arguments.FirstOrDefault(a => a.StartsWith("--colours="))?[10..].Split(',') is { } colours)
            setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Colour = n < colours.Length && int.TryParse(colours[n], out int colour) ? colour : null })] };
        if (OS.GetCmdlineUserArgs().Contains("--near")) setup = MatchChoice.Near(setup); // the start places of the game; without it as far apart as possible, as the pictures want it
        return setup with { Sea = MatchChoice.SeaOption ?? SeaSpeed.Normal, SeaFrom = UsualMatch.BeginsAt(MatchChoice.SeaOption ?? SeaSpeed.Normal, setup), Landmarks = OS.GetCmdlineUserArgs().Contains("--places"), Boons = OS.GetCmdlineUserArgs().Contains("--powers"), Giants = OS.GetCmdlineUserArgs().Contains("--giants"), Harbour = OS.GetCmdlineUserArgs().Contains("--harbour") };
    }

    private static ulong NewSeed() => SelfTest.Started ? SelfTest.Seed : (ulong)Time.GetUnixTimeFromSystem();

    public Battle StartMatch(MatchSetup setup, bool open = false)
    {
        Ahead.Finish(setup.Map, setup.Sea); // or the menu would go on with the map that is chosen there
        Close();
        EndBattle();
        Create(setup, open);
        Enter();
        return _battle!;
    }

    private void Create(MatchSetup setup, bool open)
    {
        Begin(new Battle(NightView.WantedDay is { } day ? setup with { Hour = day } : setup, open));
    }

    private void Begin(Battle battle)
    {
        _matches++;
        (_played, _drawn, _sinceSave) = (0, 0, 0);
        _battle = battle;
        battle.Race = Racing;
    }

    private void Enter()
    {
        AddChild(_battle);
        BeginWatching(_battle!);
        var layer = new CanvasLayer { Layer = 1 };
        _battle!.AddChild(layer);
        LoadClock.Of("the panels", () => layer.AddChild(Hud = new Hud(_battle)));
        _battle.Finished += ShowResult;
        _battle.SaveWanted += SaveOrLoadQuickly;
        _battle.PhotoWanted += () => BeginPhoto();
        _battle.FellOut += ShowOut;
        _battle.RetryWanted += Retry;
        _battle.BackWanted += GoBack;
        Battle battle = _battle;
        battle.SideFell += () => { if (battle.Together == null) battle.Saved = Records.Save(battle); Saves.End(battle.Id); }; // for him it is decided, whether he watches or leaves
        battle.GoalReached += () => { KeepRecord(battle); ShowGoal(); };
    }

    /// <summary>Building the world takes a moment. The loading screen says what is being done, and stays until the first pictures are drawn.</summary>
    private void LoadMatch() => LoadMatch(MatchChoice.Setup(NewSeed()));

    internal async void LoadMatch(MatchSetup setup)
    {
        if (_loading) return;
        _loading = true;
        if (!await SaveBeforeTheEnd()) { _loading = false; return; }
        setup = WithRivals(setup); // after the last match was saved: a match that is started again knows that one too
        // A mission for two that was saved and is begun anew by one: a computer leads the friend.
        bool two = MissionPlan.Find(setup.Mission)?.IsTwo == true;
        int me = two ? Battle.Player : 0;
        try { await Build(setup, () => { MatchState state = MatchState.Begin(new Match(setup)); if (two) Battle.LeaveToComputers(state.Match, me); return state; }, player: me); }
        catch (Exception problem)
        {
            // Without this the loading screen would stay for ever.
            if (Beside.Ends) return;
            GD.PushError($"The match could not begin: {problem}");
            _loading = false;
            if (IsInstanceValid(this) && IsInsideTree()) ShowHome();
        }
    }

    /// <param name="saved">What the screen remembers, when the match comes out of a save.</param>
    /// <param name="replay">The match is only shown.</param>
    private async Task Build(MatchSetup setup, Func<MatchState> begin, SavedBattle? saved = null, Showing? replay = null, Session? together = null, int player = 0, Chronicle? chronicle = null, IReadOnlyDictionary<int, string>? persons = null, (int Player, Vector2 Place, Sunk[] Sunken)? whatIf = null, Past? past = null)
    {
        LoadClock.Start();
        Battle.Player = (byte)(together != null ? player : saved?.Head.Me ?? replay?.Head.Me ?? whatIf?.Player ?? 0);
        byte me = Battle.Player;
        if (persons != null) Sides.Persons = persons; // the page that waits has their names too
        if (replay != null) Persons.Take(replay.Head.Persons);
        var screen = new LoadingScreen(setup, saved == null && replay == null && together == null, saved == null && replay == null && whatIf == null && chronicle == null, together);
        LoadClock.Of("the loading screen", () => Show(screen));
        EndBattle(); // first: only the ground of one map is kept, and the old battle still draws on its own
        Battle.Player = me;
        if (persons != null) Sides.Persons = persons;
        if (replay != null) Persons.Take(replay.Head.Persons);
        if (!await Step(0.35f)) return;
        // The last battle is gone now, but its pictures and lists lie in the memory until somebody tidies up: on another map that was one GB more.
        if (_matches > 0) LoadClock.Of("what the last match left", TidyUp);
        // The largest part of the work goes on beside the drawing, so that the sign of life keeps moving.
        Task<MatchState> land = Beside.Run(() =>
        {
            LoadClock.Of("what the menu has begun", () => Ahead.Finish(setup.Map, setup.Sea));
            // What is seen and what the rules know of the land do not need each other.
            Task seen = Beside.Run(() => LoadClock.Of("the land", () => Landscape.Of(setup.Map).Prepare()));
            MatchState state = LoadClock.Of("the match", begin);
            if (replay == null) LoadClock.Of("room for its saves", state.MakeReady); // no text
            seen.GetAwaiter().GetResult();
            return state;
        });
        Task practised = Beside.Run(() => Rehearsal.FirstTicks(setup.Map, setup.Sea)); // when the menu had no time for it
        while (!land.IsCompleted) if (!await Frame()) return;
        if (!await Step(0.55f)) return;
        LoadClock.Of("the battle", () => Begin(new Battle(land.Result, saved: saved, replay: replay, projector: replay == null ? null : new Projector(replay.Tape), chronicle: chronicle) { Together = together, WhatIf = whatIf != null }));
        Battle battle = _battle!;
        if (past != null) battle.Know(past);
        if (!await Step(0.8f)) { battle.Free(); return; }
        LoadClock.Of("the world of the battle", Enter);
        long pictures = LoadClock.Mark;
        if (saved == null) battle.FollowSettings();
        if (saved == null) battle.AwaitFirstOrder(whatIf != null);
        if (whatIf != null) battle.KnowSunken(whatIf.Value.Sunken);
        if (whatIf is { Place.X: >= 0 } there) battle.LookAt(there.Place);
        if (whatIf != null) foreach (Highlight gone in chronicle!.Highlights.Where(h => h.Kind == HighlightKind.TeamOut)) battle.Course.FellAt[gone.Player] = gone.Tick; // the table at the end names who fell before that
        battle.Paused = true;
        // Beside the first pictures. A sharp battle has none: its R begins again in one second.
        Task<bool> start = saved == null && replay == null && together == null && whatIf == null && battle.Mission?.IsSharp != true ? PrepareStart(battle) : Task.FromResult(false);
        if (!await Step(1)) return;
        for (int n = 0; n < 3; n++) if (!await Frame()) return;
        LoadClock.Since($"the first pictures, {Ahead.Shaders} shaders", pictures); // no text
        battle.HurryOverture();
        long waits = LoadClock.Mark;
        while (!start.IsCompleted) if (!await Frame()) return;
        LoadClock.Since("waits for the way in", waits); // no text
        long ticks = LoadClock.Mark;
        while (!practised.IsCompleted) if (!await Frame()) return;
        LoadClock.Since("waits for the first ticks", ticks); // no text
        if (together != null && chronicle == null && saved == null && HasCurtains)
        {
            // The others hear at once that this world stands. The way in is flown only when some of them still load.
            TidyUp();
            together.Loaded();
            start = PrepareStart(battle, true);
            for (ulong since = Time.GetTicksMsec(); together.Waiting == 0 && (!start.IsCompleted || Time.GetTicksMsec() - since < 500);) if (!await Frame()) return;
            if (together.Waiting > 0) { battle.DropOverture(); start = Task.FromResult(false); }
        }
        LoadClock.Of("who lives on the land", () => battle.Life?.WakeAll()); // no text
        if (together == null || chronicle != null || saved != null || !HasCurtains) LoadClock.Of("what the loading left", TidyUp); // now, and not in the first minute of the battle
        _ = Beside.Run(Saves.WarmUp); // when the menu had no time for it
        LoadClock.Of("the sizes for the last scene", () => FilmSet.Measure(Landscape.Of(battle.Match.World.Map))); // no text; or it holds up the moment of victory
        _loading = false;
        if (_battle != battle) return;
        screen.EndPlan();
        Close();
        battle.Paused = false;
        if (saved == null && replay == null && whatIf == null && chronicle == null) EarlyPlan.Give(battle);
        if (start.IsFaulted) GD.PushWarning($"There is no way in: {start.Exception}"); else if (start.Result) OpenStart(battle);
        if (_away && Settings.Has(Habit.PauseAway) && replay == null && together == null) ShowPause();

        async Task<bool> Frame()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return IsInstanceValid(this) && IsInsideTree();
        }

        // Two pictures, so that the bar is on the screen before the work begins.
        async Task<bool> Step(float share)
        {
            screen.Show(share);
            return await Frame() && await Frame();
        }
    }

    private static void TidyUp()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers(); // these give back what the engine still held for them
        GC.Collect(2, GCCollectionMode.Aggressive, true, true);
    }

    /// <summary>For --loads: a click on a map in the menu.</summary>
    internal void ChooseForTest(string map)
    {
        MatchChoice.UseMap(map);
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
    }

    /// <summary>For --loads: starts a match as the button START does, and waits for its first picture. Tells the ms, and the longest time in which nothing moved.</summary>
    internal async Task<(double All, double Longest)> TimeLoading(string map, MatchSetup? setup = null)
    {
        MatchChoice.UseMap(map);
        LoadMatch(setup ?? (WantedTeams(1, true) is { } teams ? teams with { Map = map } : MatchChoice.Setup(1)));
        return await UntilLoaded();
    }

    private async Task<(double All, double Longest)> UntilLoaded()
    {
        double last = LoadClock.Now, longest = 0;
        do
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            (longest, last) = (Math.Max(longest, LoadClock.Now - last), LoadClock.Now);
        }
        while (_loading);
        return (LoadClock.Now, longest);
    }

    /// <param name="keeps">Its replay is written down.</param>
    private void EndBattle(bool keeps = true)
    {
        DoTheRest();
        _thenTable = null;
        EndPhoto(false);
        if (!Filming && !_jumping) DropFilm();
        if (keeps) Replays.Keep(_battle);
        if (!_jumping) _battle?.Replay?.Dispose();
        if (_battle != null) _battle.ProcessMode = ProcessModeEnum.Disabled; // it goes at the end of the frame, and until then the next match may have other teams
        _battle?.GiveBackLand();
        _battle?.QueueFree();
        _battle = null;
        if (!_jumping) (Battle.Player, Sides.Persons, Persons.Kept) = (0, new Dictionary<int, string>(), null);
        if (!_staysTogether && !_jumping) LeaveTogether();
        Hud = null; // it would hold the whole match in the memory until the next one stands
    }

    /// <summary>The first screen.</summary>
    public void ShowHome()
    {
        if (BackFromRace()) return; // from a sharp battle for all he goes back to the table
        EndBattle();
        _music.Set(Music.Mood.Menu);
        var home = new HomeScreen();
        home.Changed += ShowHome;
        home.First += () => { Campaign.Level = BotLevel.Easy; LoadMatch(MissionPlan.Find(Newcomer.First)!.Setup(BotLevel.Easy)); };
        home.Play += () => ShowStart(false); // survival has a way of its own
        home.Survive += () => ShowStart(true);
        home.Missions += () => ShowMissions();
        home.Conquest += EnterCoast;
        home.Rivals += ShowRivals;
        home.Together += () => ShowTogether();
        home.Again += LoadMatch;
        home.Help += () => ShowHelp(false, ShowHome);
        home.Options += () => ShowSettings(ShowHome);
        home.Credits += ShowCredits;
        home.Continue += Continue;
        home.Kept += () => ShowKept(_kept ?? (Saves.Shelf.List().Length > 0 ? Kept.Saves : Kept.Record));
        home.Quit += CloseGame;
        home.Calendar += () => ShowDays(Daily.Today);
        home.Armoury += EnterArmoury;
        Show(home);
        // Who has begun a match most likely goes on with it.
        if (home.GoesOnAt is { } map && MapFile.Knows(map)) Ahead.Want(map, MatchChoice.Sea);
        else if (Newcomer.IsNew && MissionPlan.Find(Newcomer.First) is { } first) Ahead.Want(first.Map, first.Sea); else Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
    }

    /// <summary>The same, from the first screen.</summary>
    internal void ShowStart(bool survival)
    {
        if (survival) Newcomer.OpenSetup();
        MatchChoice.SetSurvival(survival);
        ShowStart();
    }

    /// <summary>The choice of countries, map and rules.</summary>
    public void ShowStart()
    {
        EndBattle();
        _music.Set(Music.Mood.Menu);
        var setup = new SetupScreen();
        setup.Start += LoadMatch;
        setup.Back += ShowHome;
        setup.Draw_ += ShowOwn;
        Show(setup, ShowHome);
        Ahead.Want(MatchChoice.Map, MatchChoice.Sea, race: !MatchChoice.Bases);
    }

    /// <summary>For development pictures: the menus that need no battle.</summary>
    internal static readonly string[] Previews = ["mouse", "orders", "fixed", "pad", "pad-buttons", "pad-actions", "pad-place", "parts", "home-new", "start-new", "home", "home-rivals", "rivals", "rivals-new", "rivals-revenge", "loading-rival", "loading-rivals", "coast-new", "coast", "coast-attack", "coast-left", "coast-defend", "coast-continue", "coast-news", "coast-night", "coast-fallen", "coast-last", "coast-stand", "coast-end", "missions", "missions-xi", "missions-won", "sharp", "sharp-new", "sharp-old", "home-daily", "daily", "start", "own", "own-high", "own-empty", "own-new", "own-faults", "own-start", "own-all", "help", "keys", "credits", "record", "record-empty", "record-delete", "medals", "medals-empty", "medals-all", "medals-old", "medal-art", "saves", "saves-other", "saves-damaged", "saves-delete", "saves-empty", "replays", "replays-other", "replays-delete", "replays-empty", "home-continue", "graphics", "video", "sound", "gameplay", "view", "controls", "language", "loading", "loading-teams", "loading-eight", "opponent", "players-list", "start-eight", "start-teams", "start-all", "start-seven", "start-friends", "start-nobody", "start-wadden", "start-survival", "start-harbour", "start-vents", "start-coasts", "start-country", "rules", "orders", "match-keys", "fixed", "faces", "faces-cards", "start-isle", "together", "together-empty", "together-host", "together-guest", "together-list", "together-coast", "together-survival", "together-guest-survival", "together-mission", "together-guest-mission", "together-guest-coast", "together-evening", "together-guest-evening", "together-evening-eight", "together-plan", "together-goodbye", "together-sharp", "start-drawing", "start-coast", "together-isle", "together-guest-isle"];

    internal void Preview(string name)
    {
        MatchChoice.Load();
        if (MatchChoice.SeaOption is { } sea) MatchChoice.SetSea(sea);
        switch (name)
        {
            case "coast-new" or "coast" or "coast-attack" or "coast-left" or "coast-defend" or "coast-continue" or "coast-news" or "coast-night" or "coast-fallen" or "coast-end" or "coast-won" or "coast-last" or "coast-stand": PreviewCoast(name); break;
            case "rivals" or "rivals-new" or "rivals-revenge" or "home-rivals" or "loading-rival" or "loading-rivals": PreviewRivals(name); break;
            case "help" or "keys": ShowHelp(name == "keys", ShowHome); break;
            case "together" or "together-empty" or "together-host" or "together-guest" or "together-list" or "together-coast" or "together-survival" or "together-guest-survival" or "together-guest-coast" or "together-mission" or "together-guest-mission" or "together-evening" or "together-guest-evening" or "together-evening-eight" or "together-plan" or "together-goodbye" or "together-sharp" or "together-isle" or "together-guest-isle": PreviewTogether(name); break;
            case "home-new" or "start-new": // as somebody meets them who has never played
                Newcomer.Pretends = true;
                Newcomer.Forget();
                if (name == "home-new") ShowHome(); else ShowStart();
                Newcomer.Pretends = null;
                Newcomer.Forget();
                break;
            case "start": ShowStart(); break;
            case "own" or "own-high" or "own-empty" or "own-new" or "own-faults" or "own-start" or "own-all": PreviewOwn(name); break;
            case "faces" or "faces-cards": Show(new FacesPage(name != "faces"), ShowHome); break;
            case "start-drawing" or "start-coast": MatchChoice.SetBases(true); MatchChoice.SetCoast(name == "start-drawing" ? 501 : 24); ShowStart(); break; // last in the list, because the choice stays
            case "start-isle": MatchChoice.SetIsle(); ShowStart(); break;
            case "opponent": MatchChoice.SetBases(true); MatchChoice.Arrange(1); ShowStart(); ((SetupScreen)_screen!).PressField("Country1"); break;
            case "players-list" or "start-eight": SampleSeats.Take(); ShowStart(); if (name == "players-list") ((SetupScreen)_screen!).PressField("Country4"); break;
            case "start-teams": SampleSeats.Take(0, 0, 1, 1, 1, 2, 2); ShowStart(); break;
            case "start-all": SampleSeats.Take(1, 2, 3, 4, 5, 6, 7); MatchChoice.SetDay(DayChoice.Night); MatchChoice.SetWeapons(MassWeapons.None); MatchChoice.SetUnlimitedMoney(true); MatchChoice.SetGiants(false); ShowStart(); break;
            case "start-seven": MatchChoice.SetUsualRules(); SampleSeats.Take(1, 1, 1, 1, 1, 1, 1); ShowStart(); break;
            case "start-nobody": MatchChoice.SetUsualRules(); SampleSeats.Take(0, 0, 1, 1, 1, 1, 1); for (int n = 0; n < 7; n++) MatchChoice.SetSeat(n, MatchChoice.Seats[n] with { Country = MatchChoice.Any }); ShowStart(); break;
            case "start-wadden": SampleSeats.Take(1); MatchChoice.SetMap(Map.WaddenSea); ShowStart(); break;
            case "start-friends": SampleSeats.Take(0, 0, 0, 0, 0, 0, 1); ShowStart(); break;
            case "start-survival": MatchChoice.SetSurvival(true); ShowStart(); break;
            case "start-harbour": MatchChoice.SetHarbour(); ShowStart(); break;
            case "start-vents": MatchChoice.SetBases(false); ShowStart(); break;
            case "start-coasts": MatchChoice.SetBases(true); ShowStart(); ((SetupScreen)_screen!).OpenCoasts(); break;
            case "start-country": MatchChoice.SetBases(true); ShowStart(); ((SetupScreen)_screen!).PressField("OwnCountry"); break;
            case "parts": Show(new PartsScreen()); break;
            case "rules": MatchChoice.SetBases(true); ShowStart(); ((SetupScreen)_screen!).OpenRules(); break;
            case "orders": ShowSettings(ShowHome); ((SettingsScreen)_screen!).OpenKeys(Act.Retreat); break;
            case "match-keys": ShowSettings(ShowHome); ((SettingsScreen)_screen!).OpenKeys(Act.QuickSave); break;
            case "fixed": ShowSettings(ShowHome); ((SettingsScreen)_screen!).OpenFixed(); break;
            case "pad" or "pad-buttons" or "pad-actions": ShowSettings(ShowHome); ((SettingsScreen)_screen!).OpenPad(name == "pad" ? 0 : name == "pad-buttons" ? 1 : 2); break;
            case "mouse": ShowSettings(ShowHome); ((SettingsScreen)_screen!).OpenMouse(); break;
            case "pad-place": ShowSettings(ShowHome); ((SettingsScreen)_screen!).OpenPad(2, 0); ((SettingsScreen)_screen!).AskDeed(Act.InView); break;
            case "credits": ShowCredits(); break;
            case "missions": Campaign.Pretend(); ShowMissions(); break;
            case "missions-xi": Campaign.Pretend(); ShowMissions("xi1"); break;
            case "missions-won": Campaign.Pretend([.. TidebreakWars.Rules.MissionPlan.All.Where(m => m.Campaign == "nine").Select(m => (m.Id, BotLevel.Hard, 900 + 37 * m.Number))]); ShowMissions(); break; // no text
            case "sharp" or "sharp-new" or "sharp-old": Campaign.PretendStars(name == "sharp-new" ? [] : [("bait", 7, 222), ("mortars", 3, 240), ("reef", 7, 177), ("bridge", 1, 204), ("wood", 5, 179)]); ShowMissions(name == "sharp-old" ? "reef" : TidebreakWars.Rules.MissionPlan.Sharp[name == "sharp" ? 5 : 0].Id); break; // no text
            case "record": SampleRecord.Use(SampleRecord.Varied(37)); ShowRecord(); break;
            case "daily": SampleRecord.Use(SampleRecord.SomeDays()); ShowDays(Daily.Today); break;
            case "home-daily": SampleRecord.Use(SampleRecord.SomeDays()); ShowHome(); break;
            case "record-empty": SampleRecord.Use(); ShowRecord(); break;
            case "record-delete": SampleRecord.Use(SampleRecord.Varied(37)); ShowRecord(); ((RecordScreen)_screen!).Ask(); break;
            case "home-continue": SampleSaves.Use(9); ShowHome(); break;
            case "saves" or "saves-other" or "saves-damaged" or "saves-delete": SampleSaves.Use(9); SavesScreen saves = ShowSaves(); if (name == "saves-other") saves.Choose(2); if (name == "saves-damaged") saves.Choose(7); if (name == "saves-delete") saves.AskToDelete(); break;
            case "saves-empty": SampleSaves.Use(0); ShowSaves(); break;
            case "replays" or "replays-other" or "replays-delete": SampleReplays.Use(9); ReplaysScreen replays = ShowReplays(); if (name == "replays-other") replays.Choose(4); if (name == "replays-delete") replays.AskToDelete(); break;
            case "replays-empty": SampleReplays.Use(0); ShowReplays(); break;
            case "saves-name": ShowSaves(true); break;
            case "medals": SampleRecord.Use(SampleRecord.SomeMedals()); ShowRecord(true); break;
            case "medals-empty": SampleRecord.Use(); ShowRecord(true); break;
            case "medals-all": SampleRecord.Use(SampleRecord.AllMedals()); ShowRecord(true); break;
            case "medals-old": SampleRecord.Use([.. SampleRecord.Varied(37).Select(m => m with { Deeds = null })]); ShowRecord(true); break;
            case "medal-art": Show(new MedalSheet()); break;
            case "loading": MatchChoice.Load(); var loading = new LoadingScreen(MatchChoice.Setup(1)); Show(loading); loading.Show(0.62f); break;
            case "loading-teams" or "loading-eight":
                string[] countries = ["egypt", "germany", "usa", "france", "pakistan", "ukraine", "russia", "iran"];
                var many = new LoadingScreen(new MatchSetup(1, [.. countries.Take(name == "loading-teams" ? 4 : 8).Select((c, n) => new PlayerSetup((byte)n, n == 0 ? null : BotLevel.Medium, Country: c))], Map: Map.PracticeEight, Mode: MatchMode.Bases));
                Show(many);
                many.Show(0.62f);
                break;
            case "pause": ShowPause(); break;
            case "armoury": ShowArmoury(); break;
            case "graphics" or "video" or "sound" or "gameplay" or "view" or "controls" or "language": ShowSettings(_battle != null ? ShowPause : ShowHome); ((SettingsScreen)_screen!).Open(Enum.Parse<SettingsScreen.Tab>(name, true)); break;
            default: ShowHome(); break;
        }
    }

    internal void ShowHelp(bool keys, Action back)
    {
        var help = new HelpScreen(keys, _battle != null, _battle?.Tides);
        help.Closed += back;
        Show(help, back);
    }

    internal void ShowCredits()
    {
        var credits = new CreditsScreen();
        credits.Closed += ShowHome;
        Show(credits, ShowHome);
    }

    private static Kept? _kept; // the page of "Your matches" that was open last

    internal void ShowKept(Kept page)
    {
        switch (page)
        {
            case Kept.Saves: ShowSaves(); break;
            case Kept.Replays: ShowReplays(); break;
            default: ShowRecord(page == Kept.Medals); break;
        }
    }

    /// <summary>All finished matches, counted, and the medals.</summary>
    internal void ShowRecord() => ShowRecord(false);

    private void ShowRecord(bool medals)
    {
        _kept = medals ? Kept.Medals : Kept.Record;
        var record = new RecordScreen(medals);
        record.Page += ShowKept;
        record.Closed += ShowHome;
        record.Play += ShowStart;
        Show(record, ShowHome);
    }

    /// <summary>For development pictures and the self-test: the result of the match that is over, with other news.</summary>
    internal void PreviewResult(Best[] news, Medal[] medals)
    {
        var result = new ResultScreen(_battle!, news, medals);
        result.Home += ShowHome;
        result.Calendar += () => ShowDays(Daily.DateOf(_battle!.Match.Setup.Day) ?? Daily.Today);
        result.Onward += () => ShowCoast();
        result.NextRival += next => LoadMatch(MatchChoice.Rival(next, NewSeed(), _battle!.Match.Setup.Players[Battle.Player].Country, _battle.Level));
        Show(result);
    }

    private void ShowPause()
    {
        _battle!.Paused = true;
        var pause = new PauseScreen(_battle);
        pause.Resume += Resume;
        pause.Options += () => ShowSettings(ShowPause);
        pause.Finish += () => { Resume(); _battle?.EndSurvival(); };
        pause.Restart += () => EndQuestion.Before(pause, _battle, T("This match ends"), _battle.Mission != null ? T("Restart mission") : T("Restart match"), () => { if (_battle.CanRetry) Retry(); else LoadMatch(_battle.Match.Setup); }, _battle.CanRetry ? T("This match is not saved") : pause.Ends.Says);
        pause.Help += () => ShowHelp(false, ShowPause);
        pause.Save += () => ShowSaves(true);
        pause.Load += () => ShowSaves();
        pause.Leave += LeaveMatch;
        pause.GiveUp += () => AskToGiveUp(pause);
        pause.Photo += () => BeginPhoto(ShowPause);
        Show(pause, Resume);
    }

    internal void ShowSettings(Action back)
    {
        var settings = new SettingsScreen(_battle != null);
        settings.Closed += back;
        settings.Changed += () => ShowSettings(back);
        settings.Sample += Sample;
        settings.Measure += only => { if (Monkey.Runs) return; SpeedTest.Chooses = only; GetTree().ChangeSceneToFile(SpeedTestScene); };
        Show(settings, back);
    }

    // Lets the player hear what a slider does. Music needs no sample of its own: it plays, or goes on for a moment.
    private void Sample(string bus)
    {
        if (bus is "Music" or "Master") _music.Sample(); // no text
        string? name = bus switch { "Effects" => "lance0", "Voices" => Voices.Sample(), "Ambience" => "surf", "Master" => "lance1", "Commanders" => Commander.All.Select(c => $"e_{c.Country}_greeting0").FirstOrDefault(Language.IsRecorded) ?? Voices.Sample(), _ => null }; // no text
        if (name == null || _sample.Playing && _sample.Bus == bus) return;
        _sample.Stream = Sounds.Load(name);
        _sample.Bus = bus == "Master" ? "Effects" : bus; // no text
        _sample.Play();
        _sampleLeft = 2;
    }

    private bool _away; // another window is in front

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) CloseGame();
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn) _away = what == NotificationApplicationFocusOut;
        if (what == NotificationApplicationFocusOut && _battle is { } held && IsInstanceValid(held))
        {
            held.LetGo();
            if (Hud is { } hud && IsInstanceValid(hud)) hud.Part<Minimap>().LetGo();
        }
        if (what == NotificationApplicationFocusOut && Settings.Has(Habit.PauseAway) && _armoury == null && _battle is { Paused: false, Replay: null, Together: null } && _battle.Now.Winner < 0 && !_loading) ShowPause();
        if (what == NotificationApplicationFocusOut && Settings.SilentInBackground) AudioServer.SetBusMute(0, true);
        else if (what == NotificationApplicationFocusIn) AudioServer.SetBusMute(0, Settings.Volume(0) < 0.01f);
    }

    private void Resume()
    {
        Close();
        if (_battle != null) _battle.Paused = false;
    }

    /// <summary>The player has lost everything and others fight on.</summary>
    private void ShowOut()
    {
        Battle battle = _battle!;
        battle.Paused = true;
        var screen = new OutScreen(battle);
        screen.Watch += Watch;
        screen.Leave += () => { if (!Monkey.Stays) ShowHome(); };
        Show(screen, Watch);

        void Watch() { battle.Watch(); Resume(); }
    }

    private void ShowResult()
    {
        Battle battle = _battle!;
        Snapshot now = battle.Now;
        bool won = battle.Won;
        _music.Set(won ? Music.Mood.Won : Music.Mood.Lost);
        int me = battle.Side, other = Enumerable.Range(0, now.Score.Length).Where(s => s != me).MaxBy(s => s == now.Winner ? int.MaxValue : now.Score[s]); // of several the winner, or the best
        string them = Sides.Many ? Sides.FullName(other) : T("enemy"), time = Look.Minutes(now.Tick), sea = Shown(MatchChoice.NameOf(battle.Match.Setup.Sea)).Lower(), map = MapName.Full(battle.Match.Setup.Map);
        int waited = (int)Math.Round(battle.LongestWait), leads = now.LeadChanges;
        string facts =
            (battle.Base == null
                ? won ? T($"Won {now.Score[me]} to {now.Score[other]} against {battle.EnemyName} in {time}") : T($"Lost {now.Score[me]} to {now.Score[other]} against {battle.EnemyName} in {time}")
                : won ? T($"Won against {battle.EnemyName} in {time}") : T($"Lost against {battle.EnemyName} in {time}")) + "\n" +
            T($"Vents taken: you {now.VentsTaken[me]}, {them} {now.VentsTaken[other]}.") + " " + (battle.Base == null ? P(leads, $"The lead changed {leads} times.", $"The lead changed {leads} times.") : T($"Money earned: you {Course.WorthOf(battle.Match, me):N0}, {them} {Course.WorthOf(battle.Match, other):N0}.")) + "\n" +
            T($"Lost in battle: you {now.LostInBattle[me]}, {them} {now.LostInBattle[other]}.") + " " + T($"Lost to the sea: you {now.LostToWater[me]}, {them} {now.LostToWater[other]}.") + "\n" +
            (battle.Match.Bots.Count > 0 && !Sides.Many ? Shown(TemperText[(int)battle.Match.Bots[0].Temper]) + Opinion(battle.Match.Bots[0]) + "\n" : "") +
            T($"Orders given: {battle.OrdersGiven}.") + " " + P(waited, $"Longest time without an order: {battle.LongestWait:F0} seconds.", $"Longest time without an order: {battle.LongestWait:F0} seconds.") + "\n" +
            T($"Version {Version}.") + " " + (battle.Base == null ? T($"{map}, vents only, speed of the sea: {sea}.")
                : battle.Match.Survival is { Survived: var waves } ? P(waves, $"{map}, survival, {waves} waves, speed of the sea: {sea}.", $"{map}, survival, {waves} waves, speed of the sea: {sea}.")
                : battle.Now.Isle != null ? T($"{map}, the walking island, speed of the sea: {sea}.")
                : T($"{map}, with bases, speed of the sea: {sea}.")) + " " +
            T($"Graphics {(Video.Preset < 0 ? T("your own mix") : Video.NameOf(Video.Presets[Video.Preset]))} at {Video.DrawnLines:F0}p, {_drawn / Math.Max(_played, 0.001):F0} frames a second on average.");
        Later(() => SaveMatch(battle, facts));
        Later(() => Replays.Keep(battle));
        Later(() =>
        {
            if (battle.Together != null || battle.Match.Setup.Players[Battle.Player].Computer == null) Saves.End(battle.Id);
            Conquests.Finish(battle);
        });
        if (battle.Race != null) DoTheRest(); // its table comes at once
        if (ShowRaceResult(battle)) return;
        if (battle.Together != null)
        {
            if (!battle.Together.Watches) Later(() => SharedBest.Keep(battle.Match));
            Later(() => BeginFilm(battle));
            ShowResultTogether(battle, facts);
            return;
        }
        if (battle.Mission != null) { Later(() => Campaign.Keep(battle)); Later(() => BeginFilm(battle)); PlayEnd(battle, () => ShowMissionResult(battle)); return; }
        (Best[] news, Medal[] medals) = ([], []);
        LaterBeside(() => (news, medals) = battle.Match.Survival != null ? KeepRecord(battle) : battle.Saved ?? Records.Save(battle)); // here and not in ShowTable: that one comes again after the notes
        Later(() => BeginFilm(battle));
        PlayEnd(battle, ShowTable);

        void ShowTable()
        {
            var result = new ResultScreen(battle, news, medals) { Still = _still, Story = _story, Told = StoryTold, Saga = SagaNow };
            result.Replayed += turn => WatchMoment(turn, ShowTable);
            RivalMatch? rival = RivalMatch.Of(battle.Match.Setup);
            bool teams = battle.Match.Players.Length > 2 || battle.Match.Setup.AgainstOne;
            if (_matchFilm != null) result.Film += () => FilmMatch(ShowTable);
            if (_matchFilm != null) result.Opened += seconds => ShowStory(ShowTable, seconds);
            result.Again += () => { if (battle.Match.Setup.Day != 0) LoadMatch(battle.Match.Setup); else if (teams) LoadMatch(battle.Match.Setup with { Seed = NewSeed() }); else if (rival != null) LoadMatch(MatchChoice.Rival(rival, NewSeed(), battle.Match.Setup.Players[Battle.Player].Country, battle.Level)); else LoadMatch(); };
            result.Elsewhere += () => { MatchChoice.DrawCoast(); LoadMatch(); };
            result.Harder += () => OnLevel(1);
            result.Easier += () => OnLevel(-1);
            void OnLevel(int by)
            {
                if (rival != null) { MatchChoice.SetRivalLevel(battle.Level + by); LoadMatch(MatchChoice.Rival(rival, NewSeed(), battle.Match.Setup.Players[Battle.Player].Country)); return; }
                if (!teams) { MatchChoice.SetLevel(battle.Level + by); LoadMatch(); return; }
                if (MatchChoice.Many) MatchChoice.Raise(by);
                if (battle.Match.Setup.AgainstOne) MatchChoice.SetLevel(battle.Level + by);
                LoadMatch(battle.Match.Setup with { Seed = NewSeed(), Players = [.. battle.Match.Setup.Players.Select(p => p.Side != battle.Side && p.Computer is { } level ? p with { Computer = MatchChoice.Beside(level, by) } : p)] });
            }
            result.Home += ShowHome;
            result.Onward += () => ShowCoast();
            result.Change += ShowStart;
            result.Rivals += ShowRivals;
            result.NextRival += next => LoadMatch(MatchChoice.Rival(next, NewSeed(), battle.Match.Setup.Players[Battle.Player].Country, battle.Level));
            result.Calendar += () => ShowDays(Daily.DateOf(battle.Match.Setup.Day) ?? Daily.Today);
            result.Notes += () =>
            {
                var notes = new NotesScreen(facts, _matches);
                notes.Closed += ShowTable;
                Show(notes, ShowTable);
            };
            Show(result);
        }
    }

    /// <summary>The seed and the orders are enough to play the whole match again.</summary>
    private static void SaveMatch(Battle battle, string facts)
    {
        using var file = Godot.FileAccess.Open("user://last-match.txt", Godot.FileAccess.ModeFlags.Write);
        if (file == null) return;
        file.StoreLine(facts);
        file.StoreLine($"seed {battle.Seed} level {battle.Level} countries {string.Join(" ", battle.Match.Setup.Players.Select(p => p.Country ?? "none"))} weapons {battle.Match.Setup.Weapons} money {(battle.Match.UnlimitedMoney ? "unlimited" : "earned")} map {(battle.Match.Setup.MapKnown ? "known" : "hidden")} mode {battle.Match.Setup.Mode} sea {battle.Match.Setup.Sea} weather {battle.Match.Setup.Weather} day {battle.Match.Setup.Day} fingerprint {battle.Match.Fingerprint():X16}"); // no text
        foreach ((int tick, Command order) in battle.Match.Log)
            if (order.Player == Battle.Player) file.StoreLine($"{tick} {order.Kind} {order.Cell} {order.Target} {string.Join(",", order.Units)}");
    }

    // ---- Building blocks ----

    /// <param name="back">What Esc does there.</param>
    internal void Show(Control screen, Action? back = null)
    {
        Close();
        _layer.AddChild(_screen = screen);
        _back = back;
        if (_battle != null && Hud != null && IsInstanceValid(Hud)) Hud.Visible = false; // a menu and the panels of the battle do not mix
    }

    internal void Close()
    {
        StopTelling();
        _screen?.QueueFree();
        (_screen, _back) = (null, null);
        if (_battle != null && Hud != null && IsInstanceValid(Hud)) Hud.Visible = true;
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

    /// <summary>The sound of a button.</summary>
    internal static void Click() => _click?.Play();

    /// <summary>The mouse has come onto a key: the same sound, far away.</summary>
    internal static void Point() => _point?.Play();
}
