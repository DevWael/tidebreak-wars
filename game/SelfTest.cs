using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: uses the mouse and keys like a player and checks that the game reacts.</summary>
public partial class SelfTest(Main main) : Node
{
    private Map Map => main.Hud!.Battle.Map;
    /// <summary>The test itself comes back to the menu once, and must not start again then.</summary>
    public static bool Started { get; private set; }
    /// <summary>A match with the vents in the north, the middle and the south.</summary>
    public const ulong Seed = 2;

    // Without a graphics card nearly all of the time would go into pictures that nobody looks at. So only every 100th is drawn, which
    // is enough to find a broken shader, and each one that is kept. tools/selftest.sh gives every picture
    // 1/20 s, drawn or not: one tick, about as long as such a computer needs to draw one.
    // Nothing else is different: the game does the same in a picture that is not drawn. --every-picture draws all of them.
    private const int Drawn = 100;
    private bool _rests;

    public override void _Process(double delta)
    {
        if (_rests) RenderingServer.RenderLoopEnabled = SavePicture.AtWork || PhotoFilm.AtWork || Engine.GetProcessFrames() % Drawn == 0;
    }

    private int _failed;
    private readonly Errors _errors = new();

    public override async void _Ready()
    {
        Started = true;
        TogetherScreen.Meets = false;
        TableKept.Path = "";
        OS.AddLogger(_errors);
        // Most computers that run this have no graphics card. A tiny 3D picture is enough to check the game.
        Graphics.Smooth = false;
        Graphics.Set(Quality.Low, OS.GetCmdlineUserArgs().Contains("--world") ? 1 : 0.1f);
        _rests = !OS.GetCmdlineUserArgs().Contains("--every-picture");
        if (OS.GetCmdlineUserArgs().Contains("--sweep")) SweepAlways(); // the clean-up of C# without a pause: what is lost in the middle of a call shows itself soon
        try { await Run(); }
        catch (Exception problem) { _failed++; GD.Print("FAIL " + problem); }
        GD.Print(_failed == 0 ? "SELFTEST PASS" : $"SELFTEST FAIL {_failed}");
        if (!OS.GetCmdlineUserArgs().Contains("--hasty")) OS.RemoveLogger(_errors); // the engine reports to it until the very end, and C# is gone then
        Beside.Quit(GetTree(), _failed);
    }

    private async Task Run()
    {
        await Frames(5);
        main.ShowStart();
        await Frames(3);
        Check("menu is open", main.HasScreen);
        if (!FromTheMenus)
        {
            // The checks of the first menus are the same for every part, and take 10 s. So only those parts do them that go on from there; the others begin with what they leave behind.
            MatchChoice.SetSea(SeaSpeed.Normal);
            MatchChoice.SetMap(Map.WaddenSea);
            MatchChoice.SetCountry("north-korea");
            MatchChoice.SetEnemy("germany");
            Video.Set(Setting.InterfaceSize, 2);
            main.ShowStart();
            await Frames(3);
            await RunPart();
            return;
        }
        Check("the sound credits are there", Godot.FileAccess.GetFileAsString("res://sounds/credits.txt").Contains("Kevin MacLeod"));
        Check("with one enemy his level stands once, in his band", !Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Name == "LevelOfAll") && Find<SidesScreen.Band>(main).Single(b => b.IsVisibleInTree() && b.Name == "Country1").Says.Any(s => s.Words == $"{MatchChoice.Level}"));
        await HitKey("Country1");
        Check("all four levels can be chosen", Enum.GetNames<BotLevel>().All(l => Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Name == $"Level{l}" && GetViewport().GetVisibleRect().Encloses(b.GetGlobalRect()))));
        await Tap(Key.Escape);
        await Frames(2);
        Check("the sea is slow until the player chooses something else", MatchChoice.Sea == SeaSpeed.Slow && MatchChoice.Setup(1).Sea == SeaSpeed.Slow);
        MatchChoice.SetSea(SeaSpeed.Normal); // the rest of the test knows the moments of the normal tide
        Check("a new player starts on a big map", MatchChoice.Map == MatchChoice.FirstMap && MatchChoice.Open.Any(m => m.Title == MatchChoice.FirstMap));
        MatchChoice.SetMap(Map.WaddenSea); // and this land
        main.ShowStart();
        await Frames(3);
        await CheckCountries();
        Check("menu music plays", main.Music.Now == Music.Mood.Menu && main.Music.Playing);
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(3);
        Shoot("menu-large");
        Check("the largest text still fits the start menu", Fits());
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(3);
        Shoot("menu");
        await Press("Back");
        Check("Back goes to the first screen", FindButton(main, "PLAY") != null && Fits());
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(3);
        Shoot("home-large");
        Check("the largest text still fits the first screen", Fits());
        foreach (string page in (string[])["HOW TO PLAY", "CREDITS"])
        {
            await Press(page);
            await Frames(2);
            Shoot($"{page.ToLower().Replace(' ', '-')}-large");
            Check($"the largest text still fits {page.ToLower()}, and Esc goes back", Fits());
            await Tap(Key.Escape);
            await Frames(2);
        }
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(3);
        await Click(FindButton(main, "SETTINGS")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Sound")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        float music = Settings.Volume(1);
        HSlider slider = Find<HSlider>(main).ElementAt(1);
        Rect2 bar = slider.GetGlobalRect();
        await Click(new Vector2(bar.Position.X + bar.Size.X * 0.3f, bar.GetCenter().Y), MouseButton.Left);
        int bus = AudioServer.GetBusIndex("Music");
        Check("the music slider changes the music", Math.Abs(Settings.Volume(1) - 0.3f) < 0.06f && Math.Abs(Mathf.DbToLinear(AudioServer.GetBusVolumeDb(bus)) - Settings.Volume(1)) < 0.01f, $"{Settings.Volume(1)}");
        var kept = new ConfigFile();
        kept.Load("user://settings.cfg");
        Check("the choice is saved", Math.Abs(kept.GetValue("volume", "Music").AsSingle() - Settings.Volume(1)) < 0.001f);
        Settings.SetVolume(1, 0);
        Check("zero is silent", AudioServer.IsBusMute(bus));
        Settings.SetVolume(1, music);
        await Press("Back");
        await Press("PLAY");
        await Frames(3);
        // Most of the test plays for the vents, where there are units from the start.
        await PressRule("Vents only");
        Check("the match can be played without bases", !MatchChoice.Bases);
        await Press("Easy");
        await Press("START");
        Shoot("loading");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        await Frames(4);
        Check("menu closes and the match starts", !main.HasScreen && battle.Now.Count == 42);
        int[] enemies = [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Team[i] != Battle.Player)];
        Check("the enemy is hidden and leaves no trace", enemies.Length == 21 && enemies.All(i => !battle.Now.Alive[i] && battle.Now.Place[i] == Vector3.Zero && battle.Now.Health[i] == 0 && battle.HoverUnit != i) && battle.Now.Army[1] == 0 && Fog.IsOn);
        Check("only the own shore is known", !battle.Now.Found[1] && battle.Now.Knows(battle.Match.World.Map.Home(0, Mover.Land)) && !battle.Now.Knows(battle.Match.World.Map.Home(1, Mover.Land)));
        // The world is drawn once for certain, so a broken shader has shown itself. Without it the rest goes ten times faster.
        if (_rests) RenderingServer.ForceDraw();
        HideWorld(battle);
        // --only=orders, news, menus or settings checks one part. tools/selftest.sh runs all of them side by side.
        if (Wants("orders")) await CheckOrders(battle);
        else
        {
            battle.SelectAll(Mover.Land);
            for (int n = 0; n < 5; n++) await Tap(Key.S);
            await Tap(Key.Key5, ctrl: true);
        }
        if (Wants("news")) { await CheckGroupsAndNews(battle); await CheckView(battle); await CheckTheSeaWarns(battle); }
        if (Wants("menus")) { await CheckMenus(battle); battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion()); }
        if (Wants("settings")) { await Tap(Key.Escape); await CheckControls(battle); await CheckGraphicsSettings();
            if (Wants("bases"))
            {
                await Leave();
                await Press("PLAY");
                await PressRule("With bases");
                await CheckBases();
            }
            else await Leave();
            await CheckSpeedTest(battle);
        }
        CheckErrors();
    }

    /// <summary>Whether this run also checks the first menus: the whole test, and the parts that play the match which is started there.</summary>
    private static bool FromTheMenus => new[] { "orders", "news", "menus", "settings" }.Any(Wants);

    private async Task RunPart()
    {
        Battle.DivesForTest = true;
        if (OS.GetCmdlineUserArgs().Contains("--only=bases")) { await CheckBases(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=rebuild")) { foreach (string country in new[] { "france", "china" }) await CheckRebuild(country); await CheckLastStand(); await CheckCollapse(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=firsthour")) { await CheckFirstHour(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=pad")) { await CheckPad(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=rivals")) { await CheckRivals(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=cleanup")) { await CheckCleanUp(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=hands")) { await CheckHands(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=ways")) { await CheckWays(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=homeways")) { await CheckHomeWays(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=starts")) { await CheckStarts(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=wander")) { await CheckWander(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=padmenus")) { await CheckPadMenus(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=kit")) { await CheckKit(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=turns")) { await CheckTurns(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=weight")) { await CheckWeight(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=alive")) { await CheckAlive(); await CheckPosts(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=nature")) { await CheckNature(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=rising")) { await CheckRising(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=land")) { await CheckLand(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=breaking")) { await CheckBreaking(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=lightfire")) { await CheckLightFire(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=firepower")) { await CheckFirepower(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=film")) { await CheckFilm(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=story")) { await CheckStory(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=armoury")) { await CheckArmoury(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=photo")) { await CheckPhoto(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=scenes")) { await CheckScenes(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=giants")) { await CheckGiants(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=powers")) { await CheckPowers(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=size")) { await CheckSize(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=controls")) { await CheckAllControls(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=patrol")) { await CheckPatrol(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=life")) { await CheckLife(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=guns")) { await CheckGuns(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=walls")) { await CheckWalls(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=powerbar")) { await CheckPowerBar(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=spies")) { await CheckSpies(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=night")) { await CheckNight(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=weather")) { await CheckWeather(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=wild")) { await CheckWild(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=wrecks")) { await CheckWrecks(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=under")) { await CheckUnderSea(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=sea")) { await CheckSea(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=forts")) { await CheckForts(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=places")) { await CheckPlaces(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=houses")) { await CheckHouses(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=transports")) { await CheckTransports(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=plans")) { await CheckPlans(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=open")) { await CheckOpen(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=far")) { await CheckFar(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=planstogether")) { await CheckPlansTogether(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=allies")) { await CheckAllies(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=teams")) { await CheckTeams(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=shared")) { await CheckShared(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=survival")) { await CheckSurvival(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=conquest")) { await CheckConquest(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=last-battle")) { await CheckLastBattle(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=missions")) { await CheckMissions(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=eleven")) { await CheckEleven(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=twelve")) { await CheckTwelve(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=sharp")) { await CheckSharp(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=daily")) { await CheckDaily(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=isle")) { await CheckIsle(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=isle2")) { await CheckIsleSeams(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=hurry")) { await CheckHurry(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=kinds")) { await CheckKinds(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=mixed")) { await CheckMixed(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=harbour")) { await CheckHarbour(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=coast")) { await CheckCoast(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=own")) { await CheckOwn(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=own-match")) { await CheckOwnMatch(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=together")) { await CheckTogether(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=alliance")) { await CheckAlliance(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=evening")) { await CheckEvening(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=ends")) { await CheckEnds(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=duo")) { await CheckDuo(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=names")) { await CheckNames(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=race")) { await CheckRace(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=signs")) { await CheckSigns(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=friends")) { await CheckFriends(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=wishes")) { await CheckWishes(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=players")) { await CheckPlayers(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=fast")) { await CheckFast(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=gameplay")) { await CheckGameplay(); await CheckPace(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=remembered")) { SampleSaves.Use(0); await CheckRemembered(); CheckErrors(); return; } // a piece of the part saves
        if (OS.GetCmdlineUserArgs().Contains("--only=wild")) { SampleRecord.Use(); SampleSaves.Use(0); await CheckWildSaves(); CheckErrors(); return; } // another one
        if (OS.GetCmdlineUserArgs().Contains("--only=saves")) { await CheckSaves(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=loading")) { await CheckLoading(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=replays")) { await CheckReplays(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=record")) { await CheckRecord(); CheckErrors(); return; }
        // The ten national weapons in two halves, NATO and the Soviet Union, or one of them with --only=high-dam.
        Power[] national = [.. Power.All.Where(p => !p.Nuclear && OS.GetCmdlineUserArgs().Any(a => a == $"--only={p.Id}" || a == $"--only=weapons-{(Country.Find(p.Country)!.Union == Union.Nato ? "nato" : "soviet")}"))];
        foreach (Power power in national) await CheckNational(power);
        if (national.Length > 0) { CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=arsenal")) { await CheckArsenal(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=vehicles")) { await CheckVehicles(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=upgrades")) { await CheckUpgrades(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=flyers")) { await CheckFlyers(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=warriors")) { await CheckWarriors(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=companions")) { await CheckCompanies(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=vehicle")) { await CheckVehicle(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=alarms")) { await CheckAlarms(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=bane")) { await CheckBane(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=newplayer")) { await CheckNewPlayer(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=boons")) { await CheckBoons(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=mines")) { await CheckMines(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=gold")) { await CheckGold(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=ships")) { await CheckShips(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=units")) { await CheckUnits(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=narrator")) { await CheckNarrator(); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=commanders")) { await CheckCommanders(); CheckErrors(); return; }
        // Twelve languages take too long for one part: each of the four reads every fourth.
        for (int quarter = 0; quarter < 4; quarter++)
            if (OS.GetCmdlineUserArgs().Contains($"--only=languages{(quarter == 0 ? "" : $"{quarter + 1}")}")) { await CheckLanguages(quarter); CheckErrors(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--only=guide")) { await FollowTheGuide(); CheckErrors(); return; }
        Check("there is a part with this name", false, string.Join(' ', OS.GetCmdlineUserArgs()));
    }

    private async Task CheckCountries()
    {
        SetupScreen setup = Find<SetupScreen>(main).Single();
        await Click(Find<Button>(main).Single(b => b.Name == "Country1").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(2);
        Check("both unions fly their flags over their command buildings", new[] { "harbour-command", "bastion" }.All(b => Flags.FliesOn(Catalogue.Standard[Catalogue.Standard.Find(b)])));
        Check("all ten countries can be chosen for the enemy", Nation.All.Length == 10 && Nation.All.All(n => n.Flag != null && setup.KeyOf(n.Id).IsVisibleInTree()) && Fits());
        await Click(setup.KeyOf("germany").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(2);
        await Click(Find<Button>(main).Single(b => b.Name == "OwnCountry").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(2);
        Check("the own country too, by the picture of it", Nation.All.All(n => setup.KeyOf(n.Id).IsVisibleInTree()) && Fits());
        await Click(setup.KeyOf("north-korea").GetGlobalRect().GetCenter(), MouseButton.Left);
        var kept = new ConfigFile();
        kept.Load("user://match.cfg");
        Check("the countries are remembered", (MatchChoice.Country, MatchChoice.Enemy) == ("north-korea", "germany") && kept.GetValue("match", "country").AsString() == "north-korea" && kept.GetValue("match", "enemy").AsString() == "germany");
        MatchSetup match = MatchChoice.Setup(5);
        Check("the match gets both countries", match.Players[0].Country == "north-korea" && match.Players[1].Country == "germany" && match.Players[1].Computer == MatchChoice.Level);
        MatchChoice.SetEnemy(MatchChoice.Any);
        Check("chance picks an enemy of the other union", Enumerable.Range(1, 40).Select(n => Nation.Find(MatchChoice.Setup((ulong)n).Players[1].Country)!).ToArray() is var drawn && drawn.All(n => n.Union == Union.Nato) && drawn.Distinct().Count() == 5);
        MatchChoice.SetEnemy("germany");
        main.ShowStart();
        await Frames(3);
        await CheckHall();
        await CheckCompanies();
    }

    private void CheckErrors()
    {
        string[] errors = _errors.Seen;
        Check("no errors were printed", errors.Length == 0, string.Join("\n     ", errors.Distinct().Take(8)));
    }

    private static bool Wants(string part) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--only=")) is not { } only || only[7..].Split(',').Contains(part);

    /// <summary>The speed of the game is the speed of everything: of who drives as of what is built.</summary>
    private async Task CheckPace()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { StartMoney = 50_000 });
        await Frames(4);
        HideWorld(battle);
        World world = battle.Match.World;
        battle.Rest().Wait();
        int tank = world.Add(battle.Match.Own(Battle.Player, Role.Tank), Battle.Player, world.Map.Home(0, Mover.Land)), plant = battle.Match.Own(Battle.Player, Role.Power);
        while (battle.Speed > 1) battle.ChangeSpeed(-1);
        while (battle.Speed < 1) battle.ChangeSpeed(1);
        battle.Rest().Wait();
        world.Give(new Command(Battle.Player, OrderKind.Move, world.Map.Home(1, Mover.Land), -1, [world.IdOf(tank)]));
        battle.Build(plant);
        long Built() { battle.Rest().Wait(); return battle.Match.Players[Battle.Player].Queue.Where(j => j.Type == plant).Sum(j => (long)j.Work); } // never while the rules work
        await Until(() => Built() > 0 && battle.Now.Tick > 80, 400);
        // The test gives the battle its time itself, 3 s of it at each speed, and waits for every tick. So it is the same on a busy computer.
        const double frame = 1.0 / 60;
        List<(double Speed, int Ticks, double Way, long Work)> seen = [];
        battle.ProcessMode = ProcessModeEnum.Disabled;
        for (int n = 0; n < 3; n++)
        {
            battle.Rest().Wait();
            List<Job> jobs = battle.Match.Players[Battle.Player].Queue;
            for (int j = 0; j < jobs.Count; j++) if (jobs[j].Type == plant) jobs[j] = jobs[j] with { Work = 1, State = JobState.Working }; // or it is finished before the end
            await battle.PlayForTest(frame);
            Vector3 last = battle.Now.Place[tank];
            long work = Built();
            int tick = battle.Now.Tick;
            double way = 0;
            for (int f = 0; f < 180; f++) { await battle.PlayForTest(frame); way += battle.Now.Place[tank].DistanceTo(last); last = battle.Now.Place[tank]; }
            seen.Add((battle.Speed, battle.Now.Tick - tick, way, Built() - work));
            battle.ChangeSpeed(1);
        }
        battle.ProcessMode = ProcessModeEnum.Inherit;
        bool Near(double value, double wanted, double share) => Math.Abs(value - wanted) <= wanted * share;
        bool Faster() => seen[0].Way > 5 && seen[0].Work > 0 && seen.All(s => Near(s.Ticks, 60 * s.Speed, 0.04) && Near(s.Way, seen[0].Way * s.Speed, 0.12) && Near(s.Work, seen[0].Work * s.Speed, 0.05));
        Check("at a higher speed of the game everything is faster, who drives as what is built", Faster(),
            string.Join(", ", seen.Select(x => $"{x.Speed}x: {x.Way:F1} m and {x.Work:F0} of work a second")));
    }

    // A place just before the eye is millions of points away on the screen. With an arrow for each 64 of them the game stood still for minutes.
    private void CheckArrows()
    {
        var picture = new Rect2(0, 0, 1920, 1080);
        float next = 10;
        int far = OrderLines.OnPicture(picture, new(900, 500), new Vector2(0.6f, 0.8f), 5e8f, 64, ref next).Count;
        bool same = next is >= 0 and <= 64;
        var chance = new Random(3);
        for (int n = 0; n < 300; n++)
        {
            Vector2 from = new(chance.Next(-600, 2600), chance.Next(-600, 1700)), way = Vector2.FromAngle(chance.NextSingle() * Mathf.Tau);
            float length = chance.Next(5, 1500), plain = chance.Next(0, 640) / 10f, quick = plain;
            List<float> all = [];
            for (; plain < length; plain += 64) if (picture.HasPoint(from + way * plain)) all.Add(plain);
            float[] seen = [.. OrderLines.OnPicture(picture, from, way, length, 64, ref quick).Where(a => picture.HasPoint(from + way * a))];
            same &= Math.Abs(plain - length - quick) < 0.1f && all.Count == seen.Length && all.Zip(seen).All(p => Math.Abs(p.First - p.Second) < 0.1f);
        }
        Check("a way that ends far outside the picture has only the arrows one can see", far is > 5 and < 30 && same, $"{far} arrows, {(same ? "the same" : "others")} as one by one");
    }

    private async Task CheckOrders(Battle battle)
    {
        Vector2 At(Vector3 place) => battle.Camera.UnprojectPosition(place);
        OrderKind? Last() => battle.LastOrder?.Kind;
        await Tap(Key.Q);
        Check("Q selects the army", battle.Selected.Count == 21, $"{battle.Selected.Count}");
        await Tap(Key.Tab);
        int second = battle.Subgroup;
        await Tap(Key.Tab);
        Check("Tab changes the unit type", battle.Subgroup != second);

        battle.LookAt(Flat(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land))));
        await Frames(8);
        int tank = Enumerable.Range(0, battle.Now.Count).First(i => battle.Now.Team[i] == Battle.Player && battle.Now.Kind[i] == Mover.Tank);
        await Click(At(battle.PlaceOf(tank) + Vector3.Up * 1.5f), MouseButton.Left);
        Check("a click selects one unit", battle.Selected.Count == 1, $"{battle.Selected.Count}");
        await Tap(Key.T);
        await Tap(Key.T);
        Check("T twice selects that type everywhere", battle.Selected.Count == 10 && battle.Selected.All(i => battle.Now.Kind[i] == Mover.Tank), $"{battle.Selected.Count}");
        int other = battle.Selected.First(i => i != tank && new Rect2(300, 200, 1300, 650).HasPoint(At(battle.PlaceOf(i))));
        await Click(At(battle.PlaceOf(other) + Vector3.Up * 1.5f), MouseButton.Left, shift: true);
        Check("Shift-click drops a unit", battle.Selected.Count == 9, $"{battle.Selected.Count}");
        await Tap(Key.Key5, ctrl: true);
        await Tap(Key.Q);
        await Tap(Key.Key5);
        Check("Ctrl and a number make a group", battle.Selected.Count == 9, $"{battle.Selected.Count}");
        await Drag(new Vector2(320, 200), new Vector2(1500, 800), MouseButton.Left);
        Check("a dragged box selects units", battle.Selected.Count > 3, $"{battle.Selected.Count}");

        await Tap(Key.Key5);
        battle.LookAt(Flat(battle.VentPlace(1).Lerp(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land)), 0.2f)));
        await Frames(8);
        Vector3 vent = battle.VentPlace(1);
        await Click(At(vent), MouseButton.Right);
        Check("right-click moves", Last() == OrderKind.Move && Close(battle.LastOrder!.Cell, battle.Match.World.Map.Vents[1].Cell));
        await Until(() => battle.Selected.Count(i => battle.Now.Moving[i]) > 5, 100);
        Check("the tanks set off", battle.Selected.Count(i => battle.Now.Moving[i]) > 5);
        await Tap(Key.S);
        await Until(() => battle.Selected.All(i => !battle.Now.Moving[i]), 100);
        Check("S stops them", battle.Selected.All(i => !battle.Now.Moving[i]));

        foreach ((Key key, OrderKind kind) in new[] { (Key.A, OrderKind.AttackMove), (Key.D, OrderKind.Reverse), (Key.G, OrderKind.Move) })
        {
            await Tap(key);
            bool waits = battle.Pending == kind;
            await Click(At(vent), MouseButton.Right);
            Check($"{key} and right-click give {kind}", waits && Last() == kind && battle.Pending == null, $"{Last()}");
        }
        await Click(At(vent), MouseButton.Left, ctrl: true);
        Check("Ctrl-click forces an attack", Last() == OrderKind.ForceFire && battle.Selected.Count == 9);
        await Tap(Key.X);
        Check("X scatters", Last() == OrderKind.Scatter);
        await Tap(Key.D, alt: true);
        await Until(() => battle.Selected.All(i => battle.Now.Stances[i] == Stance.HoldGround), 60);
        Check("Alt-D holds ground", battle.Selected.All(i => battle.Now.Stances[i] == Stance.HoldGround));
        await Tap(Key.S, alt: true);
        await Tap(Key.F, ctrl: true);
        await Until(() => battle.Selected.All(i => battle.Now.Auto[i]), 60);
        Check("Ctrl-F lets tanks lock down by themselves", battle.Selected.All(i => battle.Now.Auto[i] && !battle.Now.Locked[i]));
        await Tap(Key.F, ctrl: true);
        await Tap(Key.F);
        await Until(() => battle.Selected.All(i => battle.Now.Locked[i]), 60);
        Check("F locks the tanks down", battle.Selected.All(i => battle.Now.Locked[i]));

        await CheckQueue(battle, vent, At);

        await Click(At(vent), MouseButton.Right);
        await Click(At(vent + new Vector3(30, 0, 0)), MouseButton.Right, alt: true);
        await Until(() => battle.Selected.Any(i => battle.Now.Plan[i].Length > 0), 60);
        Check("Alt-click adds waypoints", battle.LastOrder!.Queue && battle.Selected.Any(i => battle.Now.Plan[i].Length > 0));

        await Drag(At(vent + new Vector3(-30, 0, 0)), At(vent + new Vector3(30, 0, 0)), MouseButton.Right, MouseButton.Left);
        Check("both buttons draw a formation", Last() == OrderKind.Move && battle.LastOrder!.CellEnd >= 0 && battle.Selected.Count == 9, $"{battle.LastOrder}");

        await Tap(Key.Z, ctrl: true);
        int given = battle.OrdersGiven;
        await Click(At(vent), MouseButton.Right);
        bool planning = battle.Planning;
        await Tap(Key.Z, ctrl: true);
        Check("Ctrl-Z plans and starts orders", planning && !battle.Planning && battle.OrdersGiven == given + 1);
        // They keep silent for ten seconds, and while somebody else speaks. A voice takes its time however quick the pictures are.
        for (int n = 0; n < 30 && battle.Sounds.Voices.CrewLines < 2; n++) { await Click(At(vent), MouseButton.Right); await Until(() => battle.Sounds.Voices.CrewLines >= 2, 60); }
        Check("the crews answered, once in ten seconds at most", battle.Sounds.Voices.CrewLines is >= 2 and var answers && answers <= battle.Seconds / Voices.BetweenCrews + 1, $"{battle.Sounds.Voices.CrewLines} in {battle.Seconds:F0} s");


        // Same type: once for those on the screen, twice for the whole map, and nothing else that also drives on tracks.
        World field = battle.Match.World;
        int type = battle.Now.Type[Enumerable.Range(0, battle.Now.Count).First(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Kind[i] == Mover.Tank)];
        int one = field.Add(type, Battle.Player, field.Map.Home(0, Mover.Land)); // at home: those from above are on their way or in a fight, and would leave the picture
        int stranger = field.Add(field.Types.All.First(t => t.Mover == Mover.Tank && t.Damage > 0 && t.Index != type).Index, Battle.Player, field.CellOf(one) + 6);
        // The far one stands off the screen and away from the enemies: in their base it was lost before the key was pressed.
        int home = field.Map.Home(0, Mover.Land), theirs = field.Map.Home(1, Mover.Land);
        int far = Enumerable.Range(0, field.Map.Width * field.Map.Height).Where(c => field.Map.Region(Mover.Land, c) == field.Map.Region(Mover.Land, home) && !field.Map.IsClosed(Mover.Land, c, field.Tick) && field.Map.Between(c, field.CellOf(one)) > 120_000L * 120_000).MaxBy(c => field.Map.Between(c, theirs));
        int away = field.Add(type, Battle.Player, far), beside = field.Add(type, Battle.Player, field.CellOf(one) - 6);
        await Until(() => battle.Now.Count > Math.Max(stranger, Math.Max(away, beside)), 60);
        battle.LookFrom(Flat(battle.PlaceOf(one)), 40, 0);
        await Frames(3);
        battle.SelectOnly(one);
        ulong before = Time.GetTicksMsec();
        while (Time.GetTicksMsec() < before + 1200) await Frames(1); // the next press is a first one
        int[] Same(bool seen) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Type[i] == type && (!seen || GetViewport().GetVisibleRect().HasPoint(At(battle.PlaceOf(i)))))];
        await Tap(Key.T);
        int first = battle.Selected.Count;
        Check("T once selects that type on the screen", first >= 2 && first < Same(false).Length && battle.Selected.All(i => battle.Now.Type[i] == type), $"{first} of {Same(false).Length}, {Same(true).Length} on the screen");
        await Tap(Key.T);
        Check("T again selects that type on the whole map, and no other tank", battle.Selected.SetEquals(Same(false)) && !battle.Selected.Contains(stranger), $"{battle.Selected.Count} of {Same(false).Length}");

        // The whole army in the same way, whatever type it is.
        while (Time.GetTicksMsec() < before + 4000) await Frames(1);
        int[] Fighters() => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Kind[i] != Mover.Fixed && field.Types[battle.Now.Type[i]] is { Role: not (Role.BaseVehicle or Role.GoldTruck or Role.Transport), Robs: false })];
        await Tap(Key.O);
        int seen = battle.Selected.Count;
        Check("O once selects all units on the screen, of every type", battle.Selected.Contains(one) && battle.Selected.Contains(stranger) && !battle.Selected.Contains(away) && battle.Selected.All(i => GetViewport().GetVisibleRect().HasPoint(At(battle.PlaceOf(i)))), $"{seen} of {Fighters().Length}");
        await Tap(Key.O);
        Check("O again selects all on the whole map", battle.Selected.Contains(away) && battle.Selected.SetEquals(Fighters()), $"{battle.Selected.Count} of {Fighters().Length}");
    }

    private async Task CheckView(Battle battle)
    {
        await Tap(Key.Key5);
        Vector3 before = battle.Focus;
        int given = battle.OrdersGiven, size = battle.Selected.Count;
        Vector2 hold = Window(new Vector2(700, 400)), pull = Window(new Vector2(1000, 400));
        Input.WarpMouse(hold);
        Button(hold, MouseButton.Right, true);
        await Frames(2);
        Input.WarpMouse(pull);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = pull, GlobalPosition = pull, Relative = pull - hold });
        await Frames(4);
        Vector3 halfway = battle.Focus;
        await Frames(6);
        Check("holding the right button keeps scrolling", halfway.X > before.X && battle.Focus.X > halfway.X, $"{before} {halfway} {battle.Focus}");
        Button(pull, MouseButton.Right, false);
        await Frames(2);
        Vector3 rest = battle.Focus;
        await Frames(4);
        Check("letting go stops it and gives no order", battle.Focus.DistanceTo(rest) < 0.5f && battle.OrdersGiven == given);
        await Tap(Key.J, ctrl: true);
        Vector3 saved = battle.Focus;
        await Tap(Key.H);
        bool home = battle.Focus.DistanceTo(battle.StartView) < 5;
        await Tap(Key.J);
        Check("H goes to base and J to a saved view", home && battle.Focus.DistanceTo(saved) < 5);
        await Tap(Key.Kp6);
        bool turned = battle.Yaw != 0;
        await Tap(Key.Kp5);
        Check("keypad 6 turns and 5 resets", turned && battle.Yaw == 0);
        await Tap(Key.B);
        Check("B sends units home", battle.LastOrder is { Kind: OrderKind.Retreat, Cell: >= 0 }, $"{battle.LastOrder}");
        Hold(Key.V, true);
        await Frames(3);
        Check("V shows the tide preview", battle.ShowTide);
        Hold(Key.V, false);

        Rect2 map = main.Hud!.MapBox;
        await Click(map.Position + map.Size * new Vector2(0.8f, 0.8f), MouseButton.Left);
        Check("the minimap moves the view", battle.Focus.X > 300 && battle.Focus.Z > 250, battle.Focus.ToString());
        Check("a minimap click keeps the selection", battle.Selected.Count == size);
        battle.LookFrom(new Vector2(320, 288), 205, 0);
        await Frames(2);
        var corner = new Vector2(600, 400);
        float zoom = battle.WantedZoom;
        Vector3 under = battle.GroundUnder(corner)!.Value;
        for (int n = 0; n < 3; n++) await Click(corner, MouseButton.WheelUp);
        await Until(() => Math.Abs(battle.Camera.Position.DistanceTo(battle.Focus) - battle.WantedZoom * 1.232f) < 1, 60);
        Check("the wheel zooms towards the mouse", battle.WantedZoom < zoom * 0.8f && battle.GroundUnder(corner) is { } still && still.DistanceTo(under) < 5, $"{under} {battle.GroundUnder(corner)}");
        zoom = battle.WantedZoom;
        await Tap(Key.Kp2);
        await Tap(Key.J, ctrl: true);
        await Tap(Key.Space, shift: true);
        bool bars = Settings.Has(Habit.HealthBars);
        await Tap(Key.Space, shift: true);
        Check("the keypad zooms, and Shift with Space shows all health bars", battle.WantedZoom > zoom && bars && !Settings.Has(Habit.HealthBars));

    }

    private async Task CheckMenus(Battle battle)
    {
        await Tap(Key.Escape);
        int tick = battle.Now.Tick;
        await Frames(20);
        await Click(FindButton(main, "Settings")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("sound settings open during a match", Find<HSlider>(main).Count() == Settings.Volumes.Length && battle.Paused);
        await Click(FindButton(main, "Back")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("Esc pauses", battle.Paused && main.HasScreen && battle.Now.Tick - tick <= 1);
        AudioStreamPlayer surf = battle.Sounds.GetChildren().OfType<AudioStreamPlayer>().First(p => p.Stream is AudioStreamOggVorbis { Loop: true });
        await Until(() => main.Music.Silent && surf.VolumeDb < -50, 600);
        Check("the music and the sea are silent while the match is paused", main.Music.Silent && surf.VolumeDb < -50, $"{surf.VolumeDb:F0} dB");
        await Tap(Key.Escape);
        await Frames(20);
        Check("Esc resumes", !battle.Paused && !main.HasScreen && battle.Now.Tick > tick + 1);
        await Until(() => main.Music.Playing, 60);
        Check("then the music goes on", !main.Music.Silent && main.Music.Playing);
        await Tap(Key.P);
        await Until(() => main.Music.Silent, 600);
        Check("it also rests while the player gives orders in a pause", battle.Frozen && main.Music.Silent);
        await Tap(Key.P);
        await Until(() => main.Music.Playing, 60);

        Sounds sounds = battle.Sounds;
        AudioStreamPlayer[] loops = [.. sounds.GetChildren().OfType<AudioStreamPlayer>().Where(p => p.Stream is AudioStreamOggVorbis { Loop: true })];
        Check("every background loop runs", loops.Length == Sounds.LoopNames.Length && loops.All(p => p.Playing), $"{loops.Length}");
        sounds.Play("siren");
        for (int i = 0; i < 12; i++) sounds.Play(i % 2 == 0 ? "select" : "order");
        Check("quick clicking does not cut the siren", sounds.SirenPlaying);
        Check("the announcer spoke", sounds.Voices.NewsLines > 0);
        Check("calm music plays before the fight", main.Music.Now == Music.Mood.Calm && main.Music.Playing, $"{main.Music.Now}");
        battle.SkipTo(int.MaxValue);
        ulong ended = Time.GetTicksMsec();
        await Until(() => main.HasScreen, Graphics.InOneRound ? 1800 : 60); // its picture waits in one line with the shaders, and without a graphics card they take long
        Check("the results appear", battle.Now.Winner >= 0 && FindButton(main, "Play again") != null && Fits(), $"{battle.Now.Winner} {main.HasScreen} {FindButton(main, "Play again") != null} {Fits()} after {Time.GetTicksMsec() - ended} ms");
        await Press("Send feedback");
        Check("the notes have the whole report", FindButton(main, "Copy") != null && Find<Label>(main).Any(l => Plain(l).Contains($"Version {Main.Version}. Wadden Sea, ") && Plain(l).Contains("frames a second")));
        Check("the ending has its own music", main.Music.Now is Music.Mood.Won or Music.Mood.Lost && main.Music.Playing);
        await Click(FindButton(main, "5 great")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Copy")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the answers are copied", FindButton(main, "Copied") != null);
        await Press("Back");
        await Click(FindButton(main, "Play again")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.IsQueuedForDeletion() && !b.Paused && b.Now.Winner < 0));
        HideWorld(main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion()));
        await Frames(10);
        Check("play again starts a new match", !main.HasScreen && main.GetChildren().OfType<Battle>().Any(b => b.Now.Tick < 200 && !b.IsQueuedForDeletion()));
        Check("the map is hidden again", Fog.IsOn);
    }

    private async Task CheckSpeedTest(Battle battle)
    {
        List<string> misread = Landscape.Of(battle.Match.World.Map).Check(battle.Match.World.Map);
        Check("the landscape shows what the rules say", misread.Count == 0, string.Join("; ", misread));
        foreach (string unit in (string[])["halberd", "skiff-lancer", "lamplighter"]) CheckModel(unit);

        // The speed test replaces the whole scene, so this node moves out of it first.
        SceneTree tree = GetTree();
        Callable.From(() => Reparent(tree.Root)).CallDeferred();
        await Frames(2);
        await Click(FindButton(main, "SETTINGS")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Graphics")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Speed test")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Until(() => tree.CurrentScene is SpeedTest, 10);
        await Until(() => tree.CurrentScene.GetChildren().OfType<Battle>().Any(), 40);
        await Frames(3);
        int units = tree.CurrentScene.GetChildren().OfType<Battle>().Sum(b => b.Match.World.Alive.Count(a => a));
        bool measures = units >= 300;
        await Tap(Key.Escape);
        await Until(() => tree.CurrentScene is Main, 10);
        await Frames(2);
        Check("the speed test starts and Esc returns to the menu", measures && tree.CurrentScene is Main { HasScreen: true } menu && FindButton(menu, "PLAY") != null, $"{units} units, {tree.CurrentScene?.Name}");
        Check("the record of the player is never opened by the test", !Records.IsOwn);
    }

    /// <summary>Shift puts every kind of order behind the others, the way of the whole queue is shown, and Shift still adds to the selection.</summary>
    private async Task CheckQueue(Battle battle, Vector3 vent, Func<Vector3, Vector2> at)
    {
        int unit = battle.Selected.Min(), size = battle.Selected.Count;
        IReadOnlyList<Step> steps = battle.Book.Of(unit);
        OrderKind[] Kinds() => [.. steps.Select(s => s.Order.Kind)];
        Hold(Key.Shift, true);
        await Tap(Key.S); // with Shift this key does nothing
        Hold(Key.Shift, false);
        await Click(at(vent), MouseButton.Right);
        Check("a plain order starts a new list", steps.Count == 1);
        Hold(Key.Shift, true);
        await Click(at(vent + new Vector3(30, 0, 0)), MouseButton.Right, shift: true);
        Hold(Key.A, true, shift: true);
        Hold(Key.A, false, shift: true);
        await Click(at(vent + new Vector3(30, 0, -20)), MouseButton.Left, shift: true);
        bool stays = battle.Pending == OrderKind.AttackMove;
        await Click(at(vent + new Vector3(0, 0, -20)), MouseButton.Left, shift: true);
        Hold(Key.Shift, false);
        await Frames(2);
        Check("with Shift held the next click is the same kind of order, and letting go ends it", stays && battle.Pending == null && battle.Selected.Count == size, $"{stays} {battle.Pending} {battle.Selected.Count}");
        await Click(at(vent + new Vector3(10, 0, 10)), MouseButton.Left, ctrl: true, shift: true);
        await Tap(Key.X, shift: true);
        await Tap(Key.V, shift: true);
        await Tap(Key.F, shift: true);
        await Tap(Key.B, shift: true);
        OrderKind[] wanted = [OrderKind.Move, OrderKind.Move, OrderKind.AttackMove, OrderKind.AttackMove, OrderKind.ForceFire, OrderKind.Scatter, OrderKind.AwaitTide, OrderKind.Ability, OrderKind.Retreat];
        Check("Shift queues every kind of order", Kinds().SequenceEqual(wanted), string.Join(" ", Kinds()));
        await Until(() => battle.Now.Plan[unit].Length == wanted.Length - 1, 60);
        Check("the rules hold the same queue", battle.Now.Plan[unit].Length == wanted.Length - 1 && steps.Count == wanted.Length, $"{battle.Now.Plan[unit].Length} {steps.Count}");
        int answers = battle.Routes.Answers;
        await Until(() => battle.Routes.Answers > answers + 1 && battle.Routes.Groups.Any(r => r.Steps.Length == wanted.Length), 200);
        Hold(Key.Shift, true);
        await Frames(3);
        GroupRoute? route = battle.Routes.Groups.FirstOrDefault();
        Check("the way of the queue is worked out and drawn", route is { Legs.Count: 9 } && route.Legs[0].Points.Count > 10 && route.Legs[1].Arrive > route.Legs[0].Arrive && main.Hud!.Part<OrderLines>().StepsShown >= 5,
            $"{route?.Legs.Count} legs, {main.Hud!.Part<OrderLines>().StepsShown} signs");
        Shoot("queue");
        CheckArrows();
        // What stopped the game goes into stalls.txt by name: "panels" alone tells nobody where to look.
        Spent.Switch(true);
        Spent.TakePanel();
        await Frames(4);
        string painted = Spent.TakePanel().Name;
        using (Spent.OfPanel(main.Hud!.Part<OrderLines>())) System.Threading.Thread.Sleep(60);
        (string slow, double took) = Spent.TakePanel();
        Spent.Switch(false);
        Check("the panel that took longest is known by its name", painted != "" && slow == nameof(OrderLines) && took >= 50, $"{painted}, then {slow} {took:F0} ms");
        // Shift and a click on a unit is about the selection, never an order.
        int given = battle.OrdersGiven, own = battle.Selected.FirstOrDefault(i => new Rect2(300, 200, 1200, 600).HasPoint(at(battle.PlaceOf(i))), -1);
        if (own >= 0)
        {
            await Click(at(battle.PlaceOf(own) + Vector3.Up * 1.5f), MouseButton.Left, shift: true);
            Check("Shift-click on a unit still changes the selection", battle.OrdersGiven == given && battle.Selected.Count != size, $"{battle.OrdersGiven - given} orders, {battle.Selected.Count} units");
        }
        Hold(Key.Shift, false);
        await Tap(Key.Key5);

        // Standing still: orders wait, and start when the match goes on.
        await Tap(Key.P);
        int tick = battle.Now.Tick;
        await Click(at(vent), MouseButton.Right);
        await Frames(10);
        bool waits = battle.Frozen && battle.Now.Tick - tick <= 1 && steps.Count == 1 && steps[0].SentAt == int.MaxValue;
        await Click(main.Hud!.Part<MatchControls>().FreezeBox.GetCenter(), MouseButton.Left);
        await Until(() => steps.Count == 1 && steps[0].SentAt < battle.Now.Tick, 60);
        Check("P stops the match, orders wait for it, and the button on the screen starts it again", waits && !battle.Frozen && steps[0].SentAt < battle.Now.Tick, $"{waits} {battle.Frozen}");
        await Tap(Key.Period);
        bool faster = battle.Speed == 1.5;
        await Tap(Key.Comma);
        await Tap(Key.Comma);
        Check("the comma and the full stop change the speed", faster && battle.Speed == 0.75, $"{battle.Speed}");
        await Tap(Key.Period);

        // Nobody has seen the middle vent yet, so the mouse says nothing about it. The beach below the base is known, and floods.
        async Task Point(Vector3 place, string words)
        {
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(at(place)), GlobalPosition = Window(at(place)) });
            Input.WarpMouse(Window(at(place)));
            await Until(() => main.Hud!.Part<PointerAdvice>().Said.Contains(words), 60);
            Check($"the mouse says \"{words}\"", main.Hud!.Part<PointerAdvice>().Said.Contains(words) && Cursors.Now == Cursors.Shape.Move, $"{main.Hud!.Part<PointerAdvice>().Said} {Cursors.Now}");
        }
        if (!battle.Now.Found[1]) await Point(vent, "not explored");
        // That it floods much later is only told with Shift.
        Hold(Key.Shift, true);
        // Where the army has walked meanwhile differs a little from run to run, so the way to the nearest beach can lead through what nobody has seen. Then the next one is asked.
        int beach = Flats(battle, true);
        for (List<int> asked = [beach]; asked.Count < 6; asked.Add(beach = Flats(battle, true, asked)))
        {
            Vector2 on = Window(at(battle.GroundOf(beach)));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = on, GlobalPosition = on });
            Input.WarpMouse(on);
            await Until(() => main.Hud!.Part<PointerAdvice>().Said.Contains("floods"), 60);
            if (!main.Hud!.Part<PointerAdvice>().Said.Contains("the way there is not explored")) break;
        }
        await Point(battle.GroundOf(beach), "floods");
        Hold(Key.Shift, false);
        // Using an ability ends no order by itself: a tank that locks down gives up its way, and only then the list is empty.
        await Tap(Key.Z, ctrl: true);
        await Click(at(vent), MouseButton.Right);
        await Tap(Key.S);
        await Tap(Key.Z, ctrl: true);
        await Until(() => steps.Count == 0, 60);
        await Frames(5);
        Check("Stop takes back what was planned", steps.Count == 0 && battle.Selected.All(i => battle.Now.Order[i] == OrderKind.None), $"{steps.Count}");

        // A button that is let go while the menu is open must not stay down.
        await Click(at(vent), MouseButton.Right);
        Button(Window(new Vector2(700, 400)), MouseButton.Right, true);
        await Frames(1);
        await Tap(Key.Escape);
        Button(Window(new Vector2(700, 400)), MouseButton.Right, false);
        await Tap(Key.Escape);
        int before = battle.OrdersGiven;
        await Click(new Vector2(900, 500), MouseButton.Left);
        Check("a mouse button let go in the menu is not held after it", battle.OrdersGiven == before && battle.ScrollFrom == null, $"{battle.OrdersGiven - before}");
        await Tap(Key.Key5);
        await Tap(Key.A);
        battle.SelectOnly(-1);
        Check("an order without anybody to carry it out is dropped", battle.Pending == null && battle.Selected.Count == 0);
        await Tap(Key.Key5);
        await Click(at(vent), MouseButton.Right);
        await Tap(Key.S);
        await Until(() => steps.Count == 0, 60);
        Check("S clears the list", steps.Count == 0 && battle.Now.Plan[unit].Length == 0);
    }

    private async Task CheckGroupsAndNews(Battle battle)
    {
        GroupBar groups = main.Hud!.Part<GroupBar>();
        int tanks = battle.GroupMembers(5)!.Length;
        await Tap(Key.Q);
        for (int n = 0; n < 3 && battle.SubgroupType.Mover != Mover.Ship; n++) await Tap(Key.Tab);
        battle.SelectAll(Mover.Ship);
        await Tap(Key.Key2, ctrl: true);
        int ships = battle.Selected.Count;
        await Frames(2);
        Check("the groups have tabs in the order of the keyboard", groups.Tabs.Select(t => t.Number).SequenceEqual([2, 5]), string.Join(" ", groups.Tabs.Select(t => t.Number)));
        Rect2 tab = groups.Tabs.First(t => t.Number == 5).Box;
        await Click(tab.GetCenter(), MouseButton.Left);
        bool one = battle.Selected.Count == tanks;
        await Click(tab.GetCenter(), MouseButton.Left, twice: true);
        Vector3 middle = battle.Focus;
        await Tap(Key.Key2, shift: true);
        Check("a click on a tab selects the group, a second one goes there, and Shift with the number adds one", one && battle.Selected.Count == tanks + ships && middle.DistanceTo(battle.Focus) < 1 && battle.Selected.Any(i => battle.Now.Place[i].DistanceTo(battle.Focus) < 60),
            $"{one} {battle.Selected.Count} {tanks} {ships}, moved {middle.DistanceTo(battle.Focus):F1}, nearest {battle.Selected.Min(i => battle.Now.Place[i].DistanceTo(battle.Focus)):F0} m, group {string.Join(' ', battle.GroupMembers(5)!.Select(i => $"{battle.Now.Place[i].X:F0},{battle.Now.Place[i].Z:F0}"))}");
        await Tap(Key.Key2, ctrl: true, shift: true);
        Check("Ctrl, Shift and a number put more units into a group", battle.GroupMembers(2)!.Length == tanks + ships, $"{battle.GroupMembers(2)!.Length}");
        battle.SelectAll(Mover.Ship);
        await Tap(Key.Key2, ctrl: true);
        await Tap(Key.Key5);

        // The unit card does with the mouse what the keys do.
        SelectionPanel card = main.Hud!.Part<SelectionPanel>();
        await Frames(2);
        Check("three orders and the stance are there at first, with their names", !Settings.AllOrders && card.Buttons.ContainsKey(Act.Retreat) && !card.Buttons.ContainsKey(Act.Patrol) && !card.Buttons.ContainsKey(Act.HoldGround));
        // Every key of the keyboard gives its order while only the few are shown.
        var deaf = new List<string>();
        foreach ((Act act, OrderKind kind) in new[] { (Act.AttackMove, OrderKind.AttackMove), (Act.Patrol, OrderKind.Patrol), (Act.Escort, OrderKind.Escort), (Act.ReverseMove, OrderKind.Reverse) })
        {
            await Strike(act);
            if (battle.Pending != kind) deaf.Add($"{act}: {battle.Pending}");
            await Tap(Key.Escape);
        }
        foreach ((Act act, Stance stance) in new[] { (Act.Aggressive, Stance.Aggressive), (Act.HoldGround, Stance.HoldGround), (Act.HoldFire, Stance.HoldFire), (Act.Guard, Stance.Guard) })
        {
            await Strike(act);
            await Until(() => battle.Selected.All(i => battle.Now.Stances[i] == stance), 60);
            if (!battle.Selected.All(i => battle.Now.Stances[i] == stance)) deaf.Add($"{act}");
        }
        foreach ((Act act, OrderKind kind) in new[] { (Act.Scatter, OrderKind.Move), (Act.Retreat, OrderKind.Retreat), (Act.Stop, OrderKind.None), (Act.AwaitTide, OrderKind.AwaitTide), (Act.Stop, OrderKind.None) }) // waiting is added behind what they do
        {
            await Strike(act);
            bool Heard() => battle.LastOrder?.Kind == kind || battle.Selected.Any(i => battle.Now.Order[i] == kind); // who is safe already stays, and who has nothing to wait for goes on
            await Until(Heard, 60);
            if (!Heard()) deaf.Add($"{act}: {string.Join(" ", battle.Selected.Select(i => battle.Now.Order[i]).Distinct())}");
        }
        await Strike(Act.GoHome);
        await Until(() => battle.Selected.All(i => battle.Now.Cares[i]), 60);
        if (!battle.Selected.All(i => battle.Now.Cares[i])) deaf.Add("GoHome");
        await Strike(Act.GoHome);
        await Until(() => battle.Selected.All(i => !battle.Now.Cares[i]), 60);
        Check("while only the few are shown every key still gives its order", !Settings.AllOrders && deaf.Count == 0, string.Join(", ", deaf));
        Rect2 plus = card.MoreOrders, first = card.Buttons[Act.AttackMove];
        await Click(plus.GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("the rest opens beside the mouse, and nothing else moves", card.MoreOrders == plus && card.Buttons[Act.AttackMove] == first && new[] { Act.Patrol, Act.Escort, Act.ReverseMove, Act.Scatter, Act.AwaitTide, Act.Aggressive, Act.Guard, Act.HoldGround, Act.HoldFire, Act.GoHome }.All(a => card.Buttons[a].GetCenter().DistanceTo(plus.GetCenter()) < 420 && GetViewport().GetVisibleRect().Encloses(card.Buttons[a])));
        async Task Strike(Act act) { Combo key = Keys.Get(act); await Tap(key.Code, key.Ctrl, key.Alt, key.Shift); await Frames(2); }
        Check("one key brings all of them, and they stay", Settings.AllOrders && card.Buttons.ContainsKey(Act.Patrol) && card.Buttons.ContainsKey(Act.HoldGround) && card.Buttons.ContainsKey(Act.GoHome));
        await Click(card.Buttons[Act.AttackMove].GetCenter(), MouseButton.Left);
        bool waits = battle.Pending == OrderKind.AttackMove;
        await Click(card.Buttons[Act.HoldGround].GetCenter(), MouseButton.Left);
        await Until(() => battle.Selected.All(i => battle.Now.Stances[i] == Stance.HoldGround), 60);
        bool holds = battle.Selected.All(i => battle.Now.Stances[i] == Stance.HoldGround);
        await Click(card.Buttons[Act.Guard].GetCenter(), MouseButton.Left);
        await Click(card.Buttons[Act.OwnAbility].GetCenter(), MouseButton.Left);
        await Until(() => battle.Selected.All(i => battle.Now.Auto[i]), 60);
        bool self = battle.Selected.All(i => battle.Now.Auto[i]);
        await Click(card.Buttons[Act.OwnAbility].GetCenter(), MouseButton.Left);
        await Click(card.Buttons[Act.GoHome].GetCenter(), MouseButton.Left);
        await Until(() => battle.Selected.All(i => battle.Now.Cares[i]), 60);
        bool home = battle.Selected.All(i => battle.Now.Cares[i]);
        await Tap(Key.C, ctrl: true);
        await Until(() => battle.Selected.All(i => !battle.Now.Cares[i]), 60);
        Check("the button and the key let hurt units drive home for repairs, or not", home && battle.Selected.All(i => !battle.Now.Cares[i]));
        Check("the buttons of the unit card work", waits && holds && self && battle.Selected.Count == tanks, $"{waits} {holds} {self} {battle.Selected.Count}");
        Input.WarpMouse(Window(card.Buttons[Act.Retreat].GetCenter()));
        await Until(() => main.Hud!.Part<Tooltip>().Said != "", 120);
        Check("a button says what it does and which key it has", main.Hud!.Part<Tooltip>().Said == "Retreat B" && battle.PointerOnScreen, main.Hud!.Part<Tooltip>().Said);
        await Tap(Key.G);
        await Click(card.Buttons[Act.Stop].GetCenter(), MouseButton.Left);

        // Three events, the last one about two tanks. No list of them is on the screen, but Space knows them.
        foreach (Alert old in battle.Alerts.Newest.ToArray()) battle.Alerts.Drop(old);
        int[] hurt = battle.GroupMembers(5)![..2];
        battle.Alerts.Add(AlertKind.VentLost, battle.VentPlace(0), vent: 0);
        battle.Alerts.Add(AlertKind.Lost, new Vector3(300, 0, 100), type: 0);
        foreach (int i in hurt) battle.Alerts.Add(AlertKind.Attacked, new Vector3(200, 0, 300), i, battle.Now.Type[i]);
        await Frames(3);
        Check("news of the same kind close by are one event", battle.Alerts.Newest.Count() == 3 && battle.Alerts.Newest.First().Text.StartsWith("2 Halberds under attack"), string.Join("; ", battle.Alerts.Newest.Select(a => a.Text)));
        Shoot("news");
        string said = "";
        battle.Announced += Hear;
        var seen = new List<Vector3>();
        for (int n = 0; n < 4; n++) { await Tap(Key.Space); seen.Add(battle.Focus); }
        battle.Announced -= Hear;
        Check("Space steps back through the events and starts again", Near(seen[0], 200, 300) && Near(seen[1], 300, 100) && Near(seen[2], battle.VentPlace(0).X, battle.VentPlace(0).Z) && Near(seen[3], 200, 300), string.Join(" ", seen));
        Check("and says what happened there", said.StartsWith("2 Halberds under attack"), said);
        await Tap(Key.Key5);
        battle.LookAt(Flat(battle.VentPlace(1).Lerp(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land)), 0.2f)));
        await Frames(8);

        void Hear(string text, Color colour) => said = text;
        bool Near(Vector3 a, float x, float z) => new Vector2(a.X - x, a.Z - z).Length() < 12;
    }

    /// <summary>Tanks that hold their ground on the flats are named before the sea takes them.</summary>
    private async Task CheckTheSeaWarns(Battle battle)
    {
        await Tap(Key.Key5);
        await Tap(Key.D, alt: true);
        battle.Give(OrderKind.Move, Flats(battle), -1); // on the flats, far from the enemy
        await Frames(6);
        battle.SkipTo(Tide.RisingAt + 740); // the flats are too deep for tanks some 14 seconds later
        await Until(() => battle.Alerts.Newest.Any(a => a.Kind == AlertKind.TideRisk), 200);
        Alert? risk = battle.Alerts.Newest.FirstOrDefault(a => a.Kind == AlertKind.TideRisk);
        Check("tanks that stay on the flats are named before the sea comes", risk is { Count: > 0 } && risk.Text.Contains("drown"), risk?.Text ?? "no warning");
        await Frames(3);
        Shoot("risk");
        await CheckKeyNames("clock", battle, Enum.GetValues<Act>().Where(a => a is >= Act.AttackMove and <= Act.GoHome and not Act.OwnAbility && main.Hud!.Part<SelectionPanel>().Buttons.ContainsKey(a)).Select(a => $"SelectionPanel {a}").Append("TideClock Retreat"));
        if (risk == null) return;
        int warned = risk.Count;
        battle.Alerts.Drop(risk);
        await Frames(40);
        Check("a warning that was taken away stays away", !battle.Alerts.Newest.Any(a => a.Kind == AlertKind.TideRisk) && warned > 0);
        await Tap(Key.B);
        await Until(() => battle.Selected.Count(i => battle.Now.Moving[i]) > 0, 100);
        Check("B sends them home", battle.LastOrder?.Kind == OrderKind.Retreat && battle.Selected.Any(i => battle.Now.Moving[i]));
    }

    /// <summary>The names of a Mac, then the longest keys there are, at the normal and the largest size: none of them is wider than its button.</summary>
    /// <param name="wanted">The buttons that have to be there.</param>
    private async Task CheckKeyNames(string where, Battle battle, IEnumerable<string> wanted)
    {
        string[] all = [.. wanted];
        bool mac = Keys.IsMac;
        Keys.IsMac = Look.AllKeys = true;
        foreach (bool longest in (bool[])[false, true])
        {
            if (longest) LongestKeys();
            foreach (int size in (int[])[2, 4])
            {
                Video.Set(Setting.InterfaceSize, size);
                await Frames(3);
                Look.KeyNames.Clear();
                await Frames(4);
                Shoot($"mac-{where}{(longest ? "-longest" : "")}{(size == 4 ? "-large" : "")}");
                (Rect2 On, Rect2 Text, string Says)[] stances = [.. Look.KeyNames.Where(k => k.Key is "SelectionPanel Aggressive" or "SelectionPanel Guard" or "SelectionPanel HoldGround" or "SelectionPanel HoldFire").Select(k => k.Value)];
                string[] wrong = [.. all.Where(n => !Look.KeyNames.ContainsKey(n)).Select(n => n + " is missing"), .. Look.KeyNames.Where(k => !k.Value.On.Encloses(k.Value.Text)).Select(k => $"{k.Key} \"{k.Value.Says}\" {k.Value.Text} leaves {k.Value.On}")];
                Check($"{(longest ? "the longest keys" : "the names of a Mac")} stay on their buttons, {where}, size {size}", wrong.Length == 0, string.Join("; ", wrong));
                Check($"and each stance shows another key, {where}, size {size}", stances.Length == 4 && stances.Select(s => s.Says).Distinct().Count() == 4, string.Join(" ", stances.Select(s => s.Says)));
                if (!longest) Check("and the stances have their whole names", Look.KeyNames["SelectionPanel Aggressive"].Says == "Opt+A" && Look.KeyNames["SelectionPanel HoldFire"].Says == "Opt+F", Look.KeyNames["SelectionPanel Aggressive"].Says);
            }
        }
        Keys.Reset();
        (Keys.IsMac, Look.AllKeys) = (mac, false);
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(3);
    }

    /// <summary>Gives every action a key that is as long as a player can make it.</summary>
    private static void LongestKeys()
    {
        Key[] codes = [Key.Pagedown, Key.Pageup, Key.Backspace, Key.KpMultiply, Key.KpSubtract, Key.KpPeriod, Key.KpDivide, Key.Kp0, Key.Kp1, Key.Insert, Key.Delete];
        int n = 0;
        // The stances come first and get the longest of them.
        foreach (Act act in Enum.GetValues<Act>().OrderBy(a => a is >= Act.Aggressive and <= Act.HoldFire ? 0 : 1))
        {
            int held = n / codes.Length;
            Keys.Set(act, 0, new Combo(codes[n++ % codes.Length], Ctrl: held is 0 or 1 or 2 or 4, Alt: held is 0 or 2 or 3 or 5, Shift: held is 0 or 1 or 3 or 6));
        }
    }

    /// <summary>Plays like somebody who knows nothing: clicks only what the hints point at, until the first tank drives out.</summary>
    private async Task FollowTheGuide()
    {
        Settings.Set(Habit.Hints, true);
        await Press("Easy");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        Guide guide = main.Hud!.Part<Guide>();
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        var way = new List<string>();
        await Frames(30);
        // The light lay beside the menu in Arabic, because the card of the hint above it is turned round.
        Language.Tongue spoken = Language.Now;
        Language.Use(Language.Find("ar")!); // no text
        await Frames(30);
        (guide, menu) = (main.Hud!.Part<Guide>(), main.Hud.Part<BuildMenu>());
        Check("in Arabic the light of the hint lies on what it means", guide.Picture >= 0 && (guide.Lit == menu.PageBox(battle.Match.World.Types[guide.Picture].Tab) || menu.Pictures.TryGetValue(guide.Picture, out Rect2 meant) && guide.Lit == meant), $"{guide.Picture} {guide.Lit}");
        Language.Use(spoken);
        await Frames(30);
        (guide, menu) = (main.Hud!.Part<Guide>(), main.Hud.Part<BuildMenu>());
        for (int step = 0; step < 60 && Settings.Has(Habit.Hints); step++)
        {
            string said = guide.Said.Split(':')[0];
            if (way.Count == 0 || way[^1] != said) { way.Add(said); GD.Print($"     {Time.GetTicksMsec() / 1000.0:F0} s, tick {battle.Now.Tick}, hint: {said}"); }
            if (battle.Placing >= 0)
            {
                // The guide says green ground, or a vent that the player holds.
                UnitType type = battle.Match.World.Types[battle.Placing];
                int spot = type.OnVent ? battle.Match.World.Map.Vents[Enumerable.Range(0, battle.Now.Owner.Length).First(v => battle.Now.Owner[v] == Battle.Player && battle.Now.Found[v])].Cell : await Green(type.Index);
                Vector3 at = battle.GroundOf(spot);
                battle.LookAt(new Vector2(at.X, at.Z));
                await Frames(3);
                await Click(battle.Camera.UnprojectPosition(at), MouseButton.Left);
            }
            else if (guide.Picture >= 0)
            {
                Tab page = battle.Match.World.Types[guide.Picture].Tab;
                await Click((page == battle.OpenTab ? menu.Pictures[guide.Picture] : menu.PageBox(page)).GetCenter(), MouseButton.Left);
            }
            else if (guide.Place is { } vent)
            {
                await Tap(Key.Q);
                battle.LookAt(new Vector2(vent.X, vent.Z));
                await Frames(3);
                await Click(battle.Camera.UnprojectPosition(vent + new Vector3(8, 0, 0)), MouseButton.Right);
                battle.SkipTo(battle.Now.Tick + 400);
            }
            else battle.SkipTo(battle.Now.Tick + 100);
            await Frames(30);
        }
        Shoot("guided");
        Check("following the hints leads to money and to the first tank", way.Any(w => w.Contains("vent")) && !Settings.Has(Habit.Hints) && way[^1] != "" && battle.Now.Winner < 0, $"at {battle.Now.Tick / Tide.TicksPerSecond} s: {string.Join(" > ", way)}");
        GD.Print($"     the way took {battle.Now.Tick / Tide.TicksPerSecond} s of the match: {string.Join(" > ", way)}");

        async Task<int> Green(int type)
        {
            battle.Freeze();
            await Frames(3);
            int found = -1, home = Map.CellAt((int)(battle.HomePlace.X * 1000), (int)(battle.HomePlace.Z * 1000));
            for (int ring = 10; ring < 60 && found < 0; ring++)
                for (int turn = 0; turn < 32 && found < 0; turn++)
                {
                    int cell = home + (int)(ring * Math.Sin(turn * Math.PI / 16)) + (int)(ring * Math.Cos(turn * Math.PI / 16)) * Map.Width;
                    if (((int[])[0, 1, -1, Map.Width, -Map.Width]).All(near => battle.Match.CheckPlace(Battle.Player, type, cell + near, false) == Site.Fine) && battle.Match.GroundUnder(type, cell) == Footing.Dry) found = cell;
                }
            battle.Freeze();
            await Frames(2);
            return found;
        }
    }

    /// <summary>A nuclear strike from the countdown to the fallout, aimed and launched with keys and mouse.</summary>
    private async Task CheckPowers()
    {
        await Press("Easy");
        await Rule("RuleWeaponsLess");
        bool none = MatchChoice.Weapons == MassWeapons.None && new Match(MatchChoice.Setup(1)) is var without && without.IsForbidden(without.World.Types.Find("missile-silo"));
        await Rule("RuleWeaponsMore");
        Check("weapons of mass destruction can be forbidden before the match", none && MatchChoice.Weapons == MassWeapons.All);
        // Nobody plays the other side: the computer would hunt the silo.
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("egypt", "germany"));
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        PowerPanel panel = main.Hud!.Part<PowerPanel>();
        int silo = world.Types.Find("missile-silo"), slot = -1, theirs = world.Map.Home(1, Mover.Land);
        await Tap(Key.O, shift: true);
        Check("without a weapon the key only says so", battle.Aiming < 0 && panel.Own == null);
        battle.SkipTo(battle.Now.Tick);
        foreach (string id in new[] { "fusion-plant", "fusion-plant", "missile-silo" })
            for (int n = 0, placed = -1; n < 4000 && placed < 0; n++)
            {
                int cell = world.Map.Home(0, Mover.Land) + n % 60 - 30 + (n / 60 - 30) * Map.Width, type = world.Types.Find(id);
                if (world.CanPlace(type, cell)) slot = placed = world.Add(type, 0, cell);
            }
        await Until(() => panel.Own != null && world.Views[1].CanSee(slot), 200);
        Check("everybody sees a countdown for the silo", panel.Own != null && battle.PowerOf(Battle.Player) is { Held: false, Left: > 0 } && world.Views[1].CanSee(slot));
        battle.SkipTo(battle.Now.Tick + Power.FirstCharge + 5);
        await Until(() => battle.PowerOf(Battle.Player)?.Left == 0, 60);
        await Click(panel.Own!.Value.GetCenter(), MouseButton.Left);
        bool clicked = battle.Aiming == silo;
        await Tap(Key.Escape);
        bool ended = battle.Aiming < 0 && !main.HasScreen;
        await Tap(Key.O, shift: true);
        Check("a click or the key aims, and Esc ends it", clicked && ended && battle.Aiming == silo);
        battle.LookFrom(new Vector2(Map.CentreX(theirs) / 1000f, Map.CentreY(theirs) / 1000f), 200, 0);
        await Frames(4);
        Vector2 aim = battle.Camera.UnprojectPosition(battle.GroundOf(theirs));
        Input.ParseInputEvent(new InputEventMouseMotion { Position = GetViewport().GetScreenTransform() * aim, GlobalPosition = GetViewport().GetScreenTransform() * aim });
        await Until(() => panel.Said != "", 60);
        Check("the mouse says what a strike would do there", panel.Said.Contains("enem"), panel.Said);
        Shoot("aim");
        await Click(aim, MouseButton.Left);
        await Until(() => battle.Now.Strikes.Count > 0, 60);
        Check("the strike is on its way and everybody is warned", battle.Now.Strikes.Count == 1 && battle.Aiming < 0 && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.Strike) && battle.PowerOf(Battle.Player)!.Left > Power.NextCharge - 200);
        await Frames(10);
        Messages news = main.Hud!.Part<Messages>();
        Check("messages stand below the countdowns", news.Top > panel.Own!.Value.End.Y + 50 && news.Top >= panel.Bottom, $"{news.Top} {panel.Bottom} {panel.Own!.Value.End.Y}");
        Shoot("strike");
        int command = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).Id == "harbour-command");
        battle.SkipTo(battle.Now.Tick + 16 * Tide.TicksPerSecond);
        await Until(() => battle.Now.Strikes.Any(s => s.Done > 0), 60);
        await Frames(6);
        Check("it hits, and a healthy command building outlives it", world.Alive[command] && world.Health[command] < world.TypeOf(command).Health * 30 && battle.Now.Strikes[0].Done == 1);
        StrikeState fell = battle.Now.Strikes[0];
        int[][] burnt = battle.Strikes.Marks.Kept;
        Check("the ground stays burnt there, as a replay and a save know it", burnt.Any(b => Math.Abs(b[0] - fell.Landed[0].X) < 5 && Math.Abs(b[1] - fell.Landed[0].Y) < 5 && Math.Abs(b[2] - BurntList.Of(fell.Power)!.Value.Size * 1000) < 5) && StrikeMarks.Fit(burnt), $"{burnt.Length} places");
        Check("only a missile of which nothing arrives was shot down", Battle.StoppedText(fell, battle.Now.Tick) == null && Battle.StoppedText(fell with { Landed = [], Coming = [], Stopped = fell.Landed }, battle.Now.Tick) != null, $"{fell.Landed.Length} hits");
        battle.SkipTo(battle.Now.Tick + 70 * Tide.TicksPerSecond);
        await Until(() => battle.Now.Strikes.Count == 0, 60);
        await Frames(4);
        Check("nothing is left of it after a minute", battle.Now.Strikes.Count == 0 && battle.Strikes.Flash < 0.01f && battle.Strikes.Shake < 0.01f);
    }

    /// <summary>The weapon of one country, aimed with the mouse in the way it asks for, until nothing is left of it.</summary>
    private async Task CheckNational(Power power)
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With(power.Country, power.Country == "germany" ? "egypt" : "germany"));
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        Map map = world.Map;
        int type = world.Types.Find(power.Id), theirs = map.Home(1, Mover.Land), home = map.Home(0, Mover.Land);
        battle.SkipTo(battle.Now.Tick);
        foreach (int kind in new[] { world.Types.Find("fusion-plant"), world.Types.Find("fusion-plant"), type })
        {
            int cell = Enumerable.Range(0, Map.Cells).Where(c => world.CanPlace(kind, c)).MinBy(c => map.Between(c, home));
            world.Add(kind, 0, cell);
        }
        // At Ebb the plateaus are safe from a wave.
        battle.SkipTo(power.Works == Works.Wave ? Tide.Cycle + Tide.FloodAt + 20 : Power.FirstCharge + 20);
        await Until(() => battle.PowerOf(Battle.Player)?.Left == 0, 60);
        await Tap(Key.O, shift: true);
        // Two places near the enemy's base, a little beside it.
        battle.LookFrom(new Vector2(Map.CentreX(theirs) / 1000f, Map.CentreY(theirs) / 1000f), 200, 0);
        await Frames(4);
        Vector2 From(float x, float z) => battle.Camera.UnprojectPosition(battle.GroundOf(theirs) + new Vector3(x, 0, z));
        Vector2 first = From(-30, 20), second = From(10, -10), third = From(25, 25);
        await Move(first);
        await Until(() => battle.AimPlaces != null, 60);
        bool shown = battle.AimPlaces != null && main.Hud!.Part<PowerPanel>().Said != "";
        Shoot($"aim-{power.Id}");
        if (power.Aim is Aim.Line or Aim.Way)
        {
            // Drawn: press at the beginning, let go at the end.
            Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true }, first);
            await Frames(2);
            await Move(second);
            Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false }, second);
        }
        else for (int n = 0; n < power.Clicks; n++) await Click(n == 0 ? first : n == 1 ? second : third, MouseButton.Left);
        await Until(() => battle.Now.Strikes.Count > 0, 60);
        Check($"{world.Types[type].Name}: aimed and launched with the mouse", shown && battle.Now.Strikes.Count == 1 && battle.Aiming < 0, $"{shown} {battle.Now.Strikes.Count} {battle.Aiming}");
        if (battle.Now.Strikes.Count == 0) return;
        await Frames(2);
        bool heard = battle.Sounds.Mixer.Playing.Any(p => p.Name == battle.Sounds.LaunchOf(power)), alarm = false;
        int start = battle.Now.Strikes[0].Start, before = Enumerable.Range(0, world.Count).Where(i => world.Player[i] == 1 && world.Alive[i]).Sum(i => world.Health[i]);
        foreach (float part in new[] { -0.2f, 0.05f, 0.3f, 0.6f, 0.95f })
        {
            battle.SkipTo(start + power.Warning + (int)(part * (part < 0 ? power.Warning : power.Lasts)) + 2);
            await Frames(3);
            if (part < 0) alarm = battle.Sounds.AlarmPlaying;
        }
        await Until(() => !battle.Sounds.AlarmPlaying, 60);
        Check($"{world.Types[type].Name}: its launch is heard, and the alarm goes on until it hits", heard && alarm && !battle.Sounds.AlarmPlaying, $"{heard} {alarm} {battle.Sounds.AlarmPlaying}");
        int after = Enumerable.Range(0, world.Count).Where(i => world.Player[i] == 1 && world.Alive[i]).Sum(i => world.Health[i]);
        battle.SkipTo(start + power.Warning + power.Lasts + 170 * Tide.TicksPerSecond); // the rods of the Orbital Hammer stand in the ground for 150 s
        await Until(() => battle.Now.Strikes.Count == 0, 60);
        await Frames(4);
        Check($"{world.Types[type].Name}: it does harm, and then nothing is left of it", after < before && battle.Now.Strikes.Count == 0 && battle.Strikes.GetChildCount() == 0, $"{before} {after} {battle.Now.Strikes.Count} {battle.Strikes.GetChildCount()}");

        async Task Move(Vector2 to) { Send(new InputEventMouseMotion(), to); await Frames(3); }
        void Send(InputEventMouse what, Vector2 to) { what.Position = what.GlobalPosition = GetViewport().GetScreenTransform() * to; Input.WarpMouse(what.Position); Input.ParseInputEvent(what); }
    }

    /// <summary>Builds a small base with the mouse, from the first power plant to the first unit.</summary>
    private async Task CheckBases()
    {
        await Press("Easy");
        MatchChoice.SetCountry("france"); // it has all the usual buildings and units of NATO
        MatchChoice.SetEnemy("germany");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        await Frames(4);
        BaseView own = battle.Base!;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        PlacementView view = main.Hud!.Part<PlacementView>();
        int plant = Type("fusion-plant"), hangar = Type("war-hangar"), skiff = Type("skiff-lancer");
        int Type(string id) => battle.Match.World.Types.Find(id);
        int[] Mine(int type) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Type[i] == type)];
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            Rect2 purse = main.Hud!.Part<ResourcePanel>().Frame, power = main.Hud!.Part<PowerBar>().Box, screen = GetViewport().GetVisibleRect();
            Check($"money and the power stand between the minimap and the build menu, and its bar at the side of the map, size {size}", main.Hud!.MapFrame.End.Y < purse.Position.Y && purse.End.Y < menu.PageBox(Tab.Structures).Position.Y && main.Hud!.MapFrame.Encloses(power) && power.End.X <= main.Hud!.MapRoom.Position.X && power.Size.Y > 230
                && menu.Pictures.Values.Max(p => p.End.Y) + 8 <= screen.End.Y && main.Hud!.Part<BuildMenu>().Foot <= screen.End.Y, $"{main.Hud!.MapFrame} {purse} {power} {screen}");
        }
        Check("a match with bases starts with a headquarters and money", Mine(Type("harbour-command")).Length == 1 && own.Money > 1000 && menu.Pictures.Count >= 5, $"{own.Money} {menu.Pictures.Count}");
        battle.LookFrom(Flat(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land))) + new Vector2(9, 14), 190, 0);
        await Frames(3);

        battle.SelectAll(null);
        Settings.SetAllOrders(true); // the few have no key for each stance
        // The three tools have a word on them: a long key would lie over it, so only their cards name it. Where it stands it stays on the button like all others.
        await CheckKeyNames("base", battle, new[] { Act.Structures, Act.Support, Act.Infantry, Act.Vehicles, Act.Aircraft, Act.Ships }.Select(a => $"BuildMenu {a}").Concat(new[] { Act.Aggressive, Act.Guard, Act.HoldGround, Act.HoldFire }.Select(a => $"SelectionPanel {a}")));
        Settings.SetAllOrders(false);
        battle.Selected.Clear();

        // Power: order it, wait, find a place.
        await Click(menu.Pictures[hangar].GetCenter(), MouseButton.Left);
        Check("what is not possible yet says why", own.Jobs.Count == 0 && own.Why(hangar) == "Needs Fusion Plant", own.Why(hangar));
        Guide guide = main.Hud!.Part<Guide>();
        await Until(() => guide.Said != "", 60);
        string first = guide.Said;
        Shoot("hint");
        int money = own.Money;
        await Order(plant);
        await Until(() => guide.Said.Contains("is ready"), 60);
        Check("a new player is led to the first power plant", first.StartsWith("Order a Fusion Plant") && guide.Said.StartsWith("The Fusion Plant is ready"), $"{first} / {guide.Said}");
        Check("a building is made, paid bit by bit, and then waits for a place", own.Jobs.Count == 1 && own.Jobs[0].State == JobState.Ready && own.Money < money - 500 && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.Ready), $"{own.Jobs.Count} {own.Money}");
        await Click(menu.Pictures[plant].GetCenter(), MouseButton.Left);
        bool placing = battle.Placing == plant;
        await Tap(Key.Escape);
        Check("Esc ends the search for a place and opens no menu", placing && battle.Placing < 0 && !main.HasScreen);
        await Tap(Key.Y);
        await Frames(2);
        await Click(menu.PageBox(Tab.Structures).GetCenter(), MouseButton.Left);
        Check("from another page one press on the green tab opens it and takes up what is ready", battle.OpenTab == Tab.Structures && battle.Placing == plant, $"{battle.OpenTab} {battle.Placing}");
        await Tap(Key.Escape);
        await Tap(Key.E); // the open page again takes up what is ready
        int home = battle.Match.World.Map.Home(0, Mover.Land);
        await Point(At(home));
        // A place that is taken: it slips beside it (more in SelfTest.NewPlayer.cs).
        await Until(() => battle.PlaceState == Site.Fine && battle.PlaceCell != home, 60);
        Check("over a building it slips to the nearest place", battle.PlaceState == Site.Fine && battle.PlaceCell != home && battle.Placing == plant, $"{battle.PlaceState} {battle.PlaceCell}");
        int plantAt = await Spot(plant);
        await Point(At(plantAt));
        await Until(() => battle.PlaceState == Site.Fine && view.Said == "", 30);
        Check("a good place on dry ground needs no words", battle.PlaceState == Site.Fine && view.Said == "", $"{battle.PlaceState} {view.Said}");
        Shoot("placing");
        Rect2 strip = Look.Seen(main.Hud!.Part<SelectionPanel>().Strip ?? default);
        await Point(strip.GetCenter());
        Check("the strip that says what to do is in no way of the place", strip.Size.X > 0 && !main.Hud!.Covers(strip.GetCenter()), $"{strip}");
        battle.SelectOnly(Enumerable.Range(0, battle.Now.Count).First(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Kind[i] != Mover.Fixed));
        await Tap(Key.A);
        Check("A puts the building away, so that the next click is the attack-move", battle.Placing < 0 && battle.Pending == OrderKind.AttackMove && own.Jobs[0].State == JobState.Ready, $"{battle.Placing} {battle.Pending}");
        await Tap(Key.Escape);
        await Tap(Key.E);
        await Point(At(plantAt));
        await Until(() => battle.PlaceState == Site.Fine, 30);
        int made = own.PowerMade;
        await Click(At(plantAt), MouseButton.Left);
        await Until(() => Mine(plant).Length == 1 && own.PowerMade > made, 60);
        Check("a click puts the building down", Mine(plant).Length == 1 && battle.Placing < 0 && own.PowerMade == made + battle.Match.World.Types[plant].Power, $"{Mine(plant).Length} {own.PowerMade}");

        // The next hint follows from what is missing. The cross ends them for good.
        await Until(() => !guide.Said.Contains("Fusion Plant"), 60);
        string next = guide.Said;
        await Click(guide.Cross.GetCenter(), MouseButton.Left);
        await Frames(3);
        Check("then comes the next hint, and the cross ends them", (next.Contains("vent") || next.Contains("Brine Extractor") || next.Contains("War Hangar")) && guide.Said == "" && !Settings.Has(Habit.Hints), $"{next} / {guide.Said}");

        // A factory and its first units.
        await Order(hangar);
        await Click(menu.Pictures[hangar].GetCenter(), MouseButton.Left);
        int hangarAt = await Spot(hangar);
        await Point(At(hangarAt)); await Until(() => battle.PlaceState == Site.Fine, 60);
        await Tap(Key.P);
        await Click(At(hangarAt), MouseButton.Left);
        await Frames(3);
        bool ghost = battle.Frozen && battle.Placing < 0 && battle.LaidInPause?.Cell == hangarAt && battle.Buildings.ShowsGhost;
        await Click(menu.Pictures[hangar].GetCenter(), MouseButton.Left);
        await Point(At(hangarAt)); await Until(() => battle.PlaceCell == hangarAt, 60);
        await Click(At(hangarAt), MouseButton.Left);
        Check("what is put down in the pause is seen at once, and a second time it only moves", ghost && battle.OrdersWaiting(OrderKind.Place) == 1, $"{ghost} {battle.LaidInPause} {battle.OrdersWaiting(OrderKind.Place)}");
        await Tap(Key.P);
        await Until(() => Mine(hangar).Length == 1, 60);
        Check("the factory stands", Mine(hangar).Length == 1, $"{battle.PlaceState}, {own.Jobs.Count} jobs: {view.Said}, mouse {GetViewport().GetMousePosition()} for {At(hangarAt)}, at {battle.PlaceCell} and not {hangarAt}, the plant at {plantAt}");
        await Tap(Key.Y);
        await Frames(3);
        await Click(menu.Pictures[skiff].GetCenter(), MouseButton.Left, shift: true);
        await Until(() => own.Jobs.Count == BuildMenu.WithShift, 60);
        int ten = own.Jobs.Count;
        await Click(menu.Pictures[skiff].GetCenter(), MouseButton.Right);
        await Until(() => own.Jobs.Count == ten - 1, 60);
        Check("Shift-click orders ten, a right-click takes one back", Mine(hangar).Length == 1 && battle.OpenTab == Tab.Vehicles && ten == 10 && own.Jobs.Count == 9, $"{Mine(hangar).Length} {ten} {own.Jobs.Count}");
        await Click(menu.Pictures[skiff].GetCenter(), MouseButton.Left, shift: true);
        await Until(() => own.Jobs.Count > 9, 60);
        int more = own.Jobs.Count;
        await Click(menu.Pictures[skiff].GetCenter(), MouseButton.Right, shift: true);
        await Until(() => own.Jobs.Count == more - 10, 60);
        Check("Shift and a right-click take ten back", more == 19 && own.Jobs.Count == 9, $"{more} {own.Jobs.Count}");
        for (int n = 8; n >= 4; n--)
        {
            await Click(menu.Pictures[skiff].GetCenter(), MouseButton.Right);
            await Until(() => own.Jobs.Count == n, 60);
        }
        await Click(At(hangarAt), MouseButton.Left);
        bool chosen = battle.Selected.SetEquals(Mine(hangar));
        await Click(At(home + 26 * Map.Width), MouseButton.Right);
        await Until(() => own.Rally[Mine(hangar)[0]] >= 0, 60);
        Check("a click selects the factory, a right-click sends its new units there", chosen && own.Rally[Mine(hangar)[0]] >= 0);
        Check("a building that is placed is no news for the announcer, the player has just placed it", Mine(plant).Length > 0 && battle.Sounds.Voices.Asked.All(a => a is "welcome" or "ready" or "job_cancelled" or "bad_place"), string.Join(" ", battle.Sounds.Voices.Asked));
        int skiffs = Mine(skiff).Length;
        battle.SkipTo(battle.Now.Tick + own.Jobs[0].TicksLeft - 5);
        await Until(() => Mine(skiff).Length > skiffs, 60);
        await Frames(3);
        Shoot("base");
        Check("every building has its own news", battle.Alerts.Newest.Any(a => a.Text == "War Hangar finished") && !battle.Alerts.Newest.Any(a => a.Kind == AlertKind.Ready), string.Join("; ", battle.Alerts.Newest.Select(a => a.Text)));
        Check("new units come with a sound and without words", !battle.Sounds.Voices.Asked.Contains("special_ready"), string.Join(" ", battle.Sounds.Voices.Asked));
        Check("the first unit drives out", Mine(skiff).Length == skiffs + 1 && own.Jobs.Count == 3, $"{Mine(skiff).Length} {own.Jobs.Count}");

        // Selling.
        await Tap(Key.Q); // no building is selected, so the tool waits for a click
        await Tap(Key.Z);
        bool sells = battle.Tool == Tool.Sell && Cursors.Now == Cursors.Shape.Sell;
        money = own.Money;
        await Click(At(plantAt), MouseButton.Left);
        Command? given = battle.LastOrder;
        await Click(At(plantAt), MouseButton.Right);
        Check("a right-click just after a sale is for the tool and sends nobody", battle.Selected.Count > 0 && Equals(battle.LastOrder, given), $"{battle.Selected.Count} chosen, {battle.LastOrder}");
        await Until(() => Mine(plant).Length == 0, 60);
        await Frames(4);
        Check("a building is sold, and then there is too little power", Mine(plant).Length == 0 && battle.Tool == Tool.None && own.LowPower == own.PowerUsed > own.PowerMade, $"{sells} {Mine(plant).Length}");

        // A new main building is chosen by itself: who presses SELL then means another one.
        battle.SelectOnly(Mine(Type("harbour-command"))[0]);
        await Tap(Key.Z);
        await Frames(4);
        Check("the main building is not sold by the press alone", battle.Tool == Tool.Sell && Mine(Type("harbour-command")).Length == 1, $"{battle.Tool}");
        await Tap(Key.Escape);

        // Without anything that makes units or buildings the match is lost.
        battle.SelectOnly(Mine(hangar)[0]);
        await Tap(Key.Z);
        battle.SelectOnly(Mine(Type("harbour-command"))[0]);
        await Tap(Key.Z);
        await Frames(3);
        BuildMenu tools = main.Hud!.Part<BuildMenu>();
        bool asks = battle.AsksForLast && main.Hud.Part<PlacementView>().Said.Contains("this match is lost");
        Shoot("base-last-sale");
        await Tap(Key.Z); // a double-click
        await Frames(2);
        Check("the sale that would lose the match is asked for once more, and a double-click is no answer", asks && battle.AsksForLast && battle.Now.Winner < 0 && Mine(Type("harbour-command")).Length == 1, $"{asks} {battle.AsksForLast} {battle.Now.Winner}");
        await Tap(Key.Escape);
        Check("Esc takes it back", !battle.AsksForLast && !battle.Paused);
        await Tap(Key.Z);
        await Frames(15);
        await Tap(Key.Z);
        await Until(() => main.HasScreen, 200);
        Check("the result does not say that the enemy did it", ResultScreen.Reason(battle) == "Your base is lost", ResultScreen.Reason(battle));
        Check("a lost base ends the match with a result", battle.Now.Winner == 1 && FindButton(main, "Play again") != null, $"{battle.Now.Winner}");
        await Click(FindButton(main, "Main menu")!.GetGlobalRect().GetCenter(), MouseButton.Left);

        // A free place near the headquarters that is on the screen and not under a panel. The match stands still while the rules are asked.
        async Task<int> Spot(int type)
        {
            battle.Freeze();
            await Frames(3);
            int found = -1;
            for (int ring = 14; ring < 40 && found < 0; ring++)
                for (int turn = 0; turn < 32 && found < 0; turn++)
                {
                    int cell = home + (int)(ring * Math.Sin(turn * Math.PI / 16)) + (int)(ring * Math.Cos(turn * Math.PI / 16)) * Map.Width;
                    if (new Rect2(460, 180, 1040, 660).HasPoint(At(cell)) && ((int[])[0, 1, -1, Map.Width, -Map.Width]).All(near => battle.Match.CheckPlace(Battle.Player, type, cell + near, false) == Site.Fine) && battle.Match.GroundUnder(type, cell) == Footing.Dry) found = cell;
                }
            battle.Freeze();
            await Frames(2);
            return found;
        }

        async Task Order(int type)
        {
            await Click(menu.Pictures[type].GetCenter(), MouseButton.Left);
            await Until(() => own.Jobs.Count > 0, 60);
            if (own.Jobs.Count > 0) battle.SkipTo(battle.Now.Tick + own.Jobs[0].TicksLeft - 8); // what happens while it skips is not told
            await Until(() => own.Jobs.Any(j => j.State == JobState.Ready), 150);
            await Frames(2);
        }

        async Task Point(Vector2 place)
        {
            Input.WarpMouse(Window(place));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) });
            await Frames(3);
        }
    }

    /// <summary>The last command structure is shot down. The player finds the button for a new one, builds and places it with the mouse, and then builds something else.</summary>
    private async Task CheckRebuild(string country)
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With(country, country == "china" ? "france" : "china"));
        await Frames(6);
        HideWorld(battle);
        Match match = battle.Match;
        World world = match.World;
        BaseView own = battle.Base!;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        Guide guide = main.Hud!.Part<Guide>();
        int command = match.Own(Battle.Player, Role.Command), plant = match.Own(Battle.Player, Role.Power), barracks = match.Own(Battle.Player, Role.Barracks), home = world.Map.Home(0, Mover.Land);
        string name = world.Types[command].Name;
        int[] Mine(int type) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Type[i] == type)];
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        battle.LookFrom(Flat(battle.GroundOf(home)) + new Vector2(9, 14), 190, 0);
        await Frames(3);
        battle.SkipTo(battle.Now.Tick);
        Check($"{country}: nothing speaks of a lost command structure while it stands", guide.Rebuild == null && !own.LacksCommand && own.Why(command).StartsWith("Needs"), own.Why(command));
        world.Add(barracks, 0, Near(barracks));
        // A finished power plant waits for its place, and another one is begun.
        match.Players[0].Queue.Add(new Job(plant, world.IdOf(Mine(command)[0]), match.PriceOf(0, plant), 0, JobState.Ready));
        match.Players[0].Queue.Add(new Job(plant, world.IdOf(Mine(command)[0]), 200, 100));
        // An enemy tank finishes it off.
        int hall = Mine(command)[0];
        world.Health[hall] = 1;
        world.Add(match.Own(1, Role.Tank), 1, home + 16);
        battle.OpenPage(Tab.Vehicles);
        battle.Selected.Clear();
        await Until(() => own.LacksCommand, 900);
        await Frames(4);
        Shoot($"rebuild-{country}-lost");
        Check($"{country}: the loss is told at once, with a button and the page of the buildings", own.LacksCommand && guide.Rebuild != null && battle.OpenTab == Tab.Structures && menu.Pictures.Keys.First() == command, $"{own.LacksCommand} {guide.Rebuild} {battle.OpenTab}");
        Check($"{country}: other buildings say what to do", own.Why(plant) == $"Needs {name}" && own.Lack[command] == Lack.None, own.Why(plant));
        Check($"{country}: what was finished still waits, what was begun is paid back", own.Jobs.Count == 1 && own.Jobs[0] is { State: JobState.Ready } kept && kept.Type == plant, string.Join(" ", own.Jobs.Select(j => $"{j.Type}:{j.State}")));
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == 1 && !world.TypeOf(i).IsBuilding) world.Health[i] = 1; // the turret or the first tank ends it

        // Any page may be open: the button is always there. The second time the picture of the menu does the same.
        if (country == "china") { await Click(menu.PageBox(Tab.Infantry).GetCenter(), MouseButton.Left); await Click(guide.Rebuild!.Value.GetCenter(), MouseButton.Left); }
        else await Click(menu.Pictures[command].GetCenter(), MouseButton.Left);
        await Until(() => own.Jobs.Any(j => j.Type == command), 60);
        await Frames(4);
        Shoot($"rebuild-{country}-work");
        Check($"{country}: one click orders a new {name}", battle.Selected.Count == 0 && own.Jobs.Count(j => j.Type == command && j.State == JobState.Working) == 1, string.Join(" ", own.Jobs.Select(j => $"{j.Type}:{j.State}")));
        battle.SkipTo(battle.Now.Tick + own.Jobs.First(j => j.Type == command).TicksLeft - 8);
        await Until(() => own.Jobs.Any(j => j.Type == command && j.State == JobState.Ready), 150);
        await Frames(3);
        await Click(guide.Rebuild!.Value.GetCenter(), MouseButton.Left);
        Check($"{country}: the same button takes it up when it is ready", battle.Placing == command);
        int place = Near(command);
        await Point(At(place));
        await Until(() => battle.PlaceState == Site.Fine, 60);
        Shoot($"rebuild-{country}-place");
        await Point(At(place)); await Click(At(place), MouseButton.Left);
        await Until(() => Mine(command).Length == 1, 60);
        await Frames(4);
        Check($"{country}: it stands, and the button is gone", Mine(command).Length == 1 && !own.LacksCommand && guide.Rebuild == null, $"{battle.PlaceState} {Mine(command).Length}");

        // Now everything goes on: first what was waiting, then something new.
        await Click(menu.PageBox(Tab.Structures).GetCenter(), MouseButton.Left);
        if (battle.Placing != plant) await Click(menu.Pictures[plant].GetCenter(), MouseButton.Left);
        place = Near(plant);
        await Point(At(place)); await Click(At(place), MouseButton.Left);
        await Until(() => Mine(plant).Length == 1, 60);
        match.Players[0].Money += 5000;
        await Click(menu.Pictures[plant].GetCenter(), MouseButton.Left);
        await Until(() => own.Jobs.Count == 1, 60);
        if (own.Jobs.Count > 0) battle.SkipTo(battle.Now.Tick + own.Jobs[0].TicksLeft - 8);
        await Until(() => own.Jobs.Any(j => j.State == JobState.Ready), 150);
        await Click(menu.Pictures[plant].GetCenter(), MouseButton.Left);
        place = Near(plant);
        await Point(At(place)); await Click(At(place), MouseButton.Left);
        await Until(() => Mine(plant).Length == 2, 60);
        Check($"{country}: the kept building and a new one can be placed again", Mine(plant).Length == 2, $"{Mine(plant).Length} {battle.PlaceState}, in hand {battle.Placing}, asks {string.Join(" ", own.Jobs.Select(j => $"{j.Type}:{j.State}:{j.TicksLeft}"))}, money {own.Money}, tick {battle.Now.Tick}, mouse {GetViewport().GetMousePosition()} for {At(place)}, at {battle.PlaceCell}, place {place} {(place >= 0 ? match.CheckPlace(Battle.Player, plant, place, false) : null)}");

        // The panel of a chosen building: two of every kind, and a full line of work. Nothing may leave its box.
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        int[] kinds = [.. Enum.GetValues<Role>().Select(r => match.Own(Battle.Player, r)).Where(t => t >= 0 && world.Types[t].IsBuilding).Distinct()];
        foreach (int kind in kinds) while (Mine(kind).Length < 2) { battle.SkipTo(battle.Now.Tick); world.Add(kind, 0, home + 3); battle.SkipTo(battle.Now.Tick + 1); await Frames(3); }
        match.Players[0].Queue.Clear();
        int maker = world.IdOf(Mine(command)[0]);
        match.Players[0].Queue.Add(new Job(command, maker, match.PriceOf(0, command), 0, JobState.Ready));
        for (int i = 0; i < 15; i++) match.Players[0].Queue.Add(new Job(plant, maker));
        await Until(() => own.Jobs.Count == 16, 60);
        List<string> outside = [];
        foreach (int kind in kinds)
            foreach (int count in new[] { 1, 2 })
            {
                battle.Selected.Clear();
                foreach (int i in Mine(kind).Take(count)) battle.Selected.Add(i);
                await Frames(3);
                if (panel.TitleRoom < 0 || kind == command && panel.WorkRoom < 0) outside.Add($"{world.Types[kind].Name} x{count}: {panel.TitleRoom:0} {panel.WorkRoom:0}");
                if (kind == command) Shoot($"rebuild-{country}-line-{count}");
            }
        Check($"{country}: the panel of every building holds its health and a full line of work", kinds.Length > 6 && own.Jobs.Count == 16 && outside.Count == 0, $"{kinds.Length} kinds, {own.Jobs.Count} jobs, {string.Join(", ", outside)}");

        // The nearest free dry place to the start that is on the screen and under no panel. The rules must stand still while they are asked.
        int Near(int type)
        {
            battle.SkipTo(battle.Now.Tick);
            return Enumerable.Range(0, Map.Cells).Where(c => world.DistanceTo(c, home) < 70_000L * 70_000).OrderBy(c => world.DistanceTo(c, home)).FirstOrDefault(c => new Rect2(460, 180, 1040, 660).HasPoint(At(c)) && ((int[])[0, 1, -1, Map.Width, -Map.Width]).All(near => match.CheckPlace(Battle.Player, type, c + near, false) == Site.Fine) && match.GroundUnder(type, c) == Footing.Dry, -1);
        }

        async Task Point(Vector2 to)
        {
            Input.WarpMouse(Window(to));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(to), GlobalPosition = Window(to) });
            await Frames(3);
        }
    }

    /// <summary>Unlimited money from the start screen, and a base that is built at the highest speed.</summary>
    private async Task CheckFast()
    {
        await Press("Easy");
        await PressRule("Vents only");
        await Press("Rules");
        bool closed = !Find<Button>(main).Any(b => b.Name == "RuleMoneySwitch");
        await Press("Done");
        await PressRule("With bases");
        await Rule("RuleMoneySwitch");
        var kept = new ConfigFile();
        kept.Load("user://match.cfg");
        Check("unlimited money can be chosen for a match with bases, and is remembered", closed && MatchChoice.Setup(1).UnlimitedMoney && kept.GetValue("match", "unlimited_money").AsBool());
        await Frames(2);
        Shoot("menu-unlimited");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        await Frames(4);
        HideWorld(battle);
        BaseView own = battle.Base!;
        for (int n = 0; n < Battle.Speeds.Length; n++) await Tap(Key.Period);
        await Frames(3);
        Shoot("fast");
        Check("the key for faster goes up to 16 times", battle.Speed == 16, $"{battle.Speed}");

        // At 16 times a fast computer has the plant ready before one can look at it.
        for (int n = 0; n < Battle.Speeds.Length; n++) await Tap(Key.Comma);
        Check("and the one for slower back again", battle.Speed == Battle.Speeds[0], $"{battle.Speed}");
        int plant = battle.Match.Own(Battle.Player, Role.Power), extractor = battle.Match.Own(Battle.Player, Role.Extractor); // each union has its own
        await Click(main.Hud!.Part<BuildMenu>().Pictures[plant].GetCenter(), MouseButton.Left);
        await Click(main.Hud!.Part<BuildMenu>().Pictures[extractor].GetCenter(), MouseButton.Left);
        await Until(() => own.Jobs.Count == 2, 60);
        await Frames(3);
        bool waits = own.Jobs.Count == 2 && own.Jobs[1].State == JobState.Waiting;
        Settings.SetAtOnce(2); // as the page Gameplay does, in the middle of the match
        await Frames(6);
        Shoot("two-at-once");
        Check("two buildings are made at the same time as soon as the player wants it", waits && own.Jobs.Count == 2 && own.Jobs.All(j => j.State == JobState.Working), string.Join(" ", own.Jobs.Select(j => j.State)));
        for (int n = 0; n < Battle.Speeds.Length; n++) await Tap(Key.Period);
        Settings.SetAtOnce(1);
        await Click(main.Hud!.Part<BuildMenu>().Pictures[extractor].GetCenter(), MouseButton.Right);
        await Until(() => own.Jobs.Any(j => j.State == JobState.Ready), 600);
        Check("a building is made and the money does not get less", own.Jobs.Any(j => j.State == JobState.Ready) && own is { Unlimited: true, Money: Match.Plenty }, $"{own.Money}");

        // The rules never rest at this speed, and still they have to say where the building may stand.
        await Click(main.Hud!.Part<BuildMenu>().Pictures[plant].GetCenter(), MouseButton.Left);
        Vector2 home = battle.Camera.UnprojectPosition(battle.GroundOf(battle.Match.World.Map.Home(0, Mover.Land)));
        for (int n = 0; n < 32 && !(battle.Placing == plant && battle.PlaceState == Site.Fine && battle.PlaceCell >= 0); n++)
        {
            Vector2 place = home + Vector2.FromAngle(n * 2.4f) * (130 + 5 * n);
            Input.WarpMouse(Window(place));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) });
            await Frames(3);
        }
        Check("a place for a building is found at the highest speed", battle.Placing == plant && battle.PlaceState == Site.Fine && battle.PlaceCell >= 0, $"{battle.PlaceState}");
        await Tap(Key.Escape);

        // Counted in frames and not in seconds, so that a busy computer does not fail it. At normal speed a frame never has more than one tick.
        int tick = battle.Now.Tick;
        await Frames(30);
        Check("a frame plays several ticks at the highest speed", battle.Now.Tick - tick > 45, $"{battle.Now.Tick - tick} ticks in 30 frames");
        for (int n = 0; n < Battle.Speeds.Length; n++) await Tap(Key.Comma);
        Check("the key for slower goes all the way back", battle.Speed == 0.5, $"{battle.Speed}");
        await CheckCrowd(battle);
    }

    /// <summary>An army has no limit: far more units than any list in the game has room for at first, at the highest speed.</summary>
    private async Task CheckCrowd(Battle battle)
    {
        const int many = 1300;
        World world = battle.Match.World;
        UnitType skiff = world.Types[world.Types.Find("skiff-lancer")];
        battle.SkipTo(battle.Now.Tick); // waits for the rules
        int before = world.Count, home = world.Map.Home(0, Mover.Land);
        for (int n = 0; n < many; n++) world.Add(skiff.Index, Battle.Player, home);
        await Until(() => battle.Now.Count >= before + many, 200);
        battle.LookFrom(Flat(battle.GroundOf(home)), 400, 0);
        battle.SelectAll(Mover.Hover);
        await Frames(4);
        Snapshot now = battle.Now;
        int[] all = [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Type[i] == skiff.Index)];
        MultiMesh[] drawn = [.. Find<MultiMeshInstance3D>(battle).Select(m => m.Multimesh)];
        MultiMesh largest = drawn.Where(m => m.Mesh is ArrayMesh).MaxBy(m => m.VisibleInstanceCount)!;
        // The whole list grew, and what was in it before is still there: each hull stands where a unit is.
        Vector3[] hulls = [.. drawn.Where(m => m.Mesh is ArrayMesh).SelectMany(m => Enumerable.Range(0, Math.Max(0, m.VisibleInstanceCount)).Select(m.GetInstanceTransform)).Select(t => t.Origin)];
        int missing = all.Count(i => new Rect2(Vector2.Zero, main.Hud!.GetViewportRect().Size).HasPoint(battle.Camera.UnprojectPosition(battle.PlaceOf(i))) && !hulls.Any(h => h.DistanceTo(battle.PlaceOf(i)) < 1.5f));
        int right = Enumerable.Range(0, largest.VisibleInstanceCount).Select(largest.GetInstanceTransform).Count(t => all.Any(i => now.Place[i].DistanceTo(t.Origin) < 8));
        Check("far more units than 500 are there, chosen and drawn", all.Length >= many && battle.Selected.Count >= many && largest.VisibleInstanceCount > 600 && right == largest.VisibleInstanceCount && missing == 0
            && drawn.Any(m => m.Mesh is PlaneMesh && m.VisibleInstanceCount >= many), $"{all.Length} units, {battle.Selected.Count} chosen, {largest.VisibleInstanceCount} drawn, {right} in the right place, {missing} missing, rings {drawn.Where(m => m.Mesh is PlaneMesh).Max(m => m.VisibleInstanceCount)}");
        Check("the panel says how large the army is, and nothing is full", battle.Base!.Supply >= many && battle.Base.Jobs.All(j => j.State != JobState.MapFull), $"{battle.Base.Supply}");
        await Click(main.Hud!.GetViewportRect().Size / 2, MouseButton.Right); // all of them get an order
        for (int n = 0; n < Battle.Speeds.Length; n++) await Tap(Key.Period);
        int tick = battle.Now.Tick;
        await Until(() => battle.Now.Tick > tick + 60, 900);
        Shoot("crowd");
        Check("the match goes on at the highest speed with all of them", battle.Now.Tick > tick + 60 && battle.Speed == 16 && all.Count(i => battle.Now.Alive[i]) > many - 60, $"{battle.Now.Tick - tick} ticks, {all.Count(i => battle.Now.Alive[i])} left");
    }

    /// <summary>The speed of the sea in both places where it can be chosen, and a whole match for the vents with a sea that stands still.</summary>
    private async Task CheckStillSea(Battle old)
    {
        await Tap(Key.Escape);
        await Press("Settings");
        await Press("Gameplay");
        for (int n = 0; n < 2; n++) await Turn("SeaMore");
        await Frames(2);
        Find<Button>(main).Single(b => b.Name == "Sea").GetParent().GetParent<Control>().EmitSignal(Control.SignalName.MouseEntered);
        await Frames(2);
        Shoot("settings-sea-in-match");
        Check("the settings change the sea of the next match and say so", MatchChoice.Sea == SeaSpeed.LowWater && old.Tides.Speed == SeaSpeed.Normal && Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l) == "Speed of the sea, next match"));
        await Press("Back");
        await Leave();
        await Press("PLAY");
        await Press("Rules");
        await Frames(2);
        Shoot("rules-sea");
        Check("the rules of the match show what the settings chose", Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Name == "RuleSeaField" && b.GetMeta(ChoiceScreen.Stands).AsString() == "Low water, no tide") && Fits());
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(4);
        Shoot("setup-sea-large");
        Check("the largest text still fits the line with the rules", Fits());
        await Press("Rules");
        await Frames(3);
        Shoot("rules-sea-large");
        Check("the largest text still fits the rules", Fits());
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(4);
        await Press("Rules");
        await Frames(3);
        await Turn("RuleSeaMore");
        await Press("Done");
        await Frames(3);
        Shoot("setup-sea");
        var kept = new ConfigFile();
        kept.Load("user://match.cfg");
        Check("the rules change the same saved choice", MatchChoice.Sea == SeaSpeed.HighWater && kept.GetValue("match", "sea").AsString() == "HighWater" && Fits());
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.IsQueuedForDeletion() && b != old && !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        await Frames(3);
        Shoot("still-high");
        HideWorld(battle);
        Check("the match has a sea that stands high, and ships instead of tanks", battle.Tides.Speed == SeaSpeed.HighWater && battle.WaterLevel == 3 && battle.Match.World.Kind.Take(battle.Match.World.Count).All(k => k is Mover.Ship or Mover.Hover));
        await Tap(Key.Q);
        int orders = battle.OrdersGiven;
        await Tap(Key.V, shift: true);
        Check("nobody can wait for a sea that stands still", battle.OrdersGiven == orders && battle.Match.World.Order.All(o => o != OrderKind.AwaitTide));
        bool calm = true;
        for (int tick = 1000; battle.Now.Winner < 0 && tick < 30 * 60 * Tide.TicksPerSecond; tick += 1000)
        {
            battle.SkipTo(tick);
            await Frames(2);
            calm &= battle.WaterLevel == 3 && main.Hud?.Part<TideClock>().Endangered == 0 && !battle.Alerts.Newest.Any(a => a.Kind is AlertKind.TideRisk or AlertKind.Drowned);
        }
        Check("the match is played to its end, without a warning of the sea", battle.Now.Winner >= 0 && calm && battle.Now.LostToWater.Sum() == 0, $"{battle.Now.Winner} at {battle.Now.Tick}");
        await Until(() => main.HasScreen, 200);
        Shoot("still-result");
        Check("the file of the last match holds the choice", Godot.FileAccess.GetFileAsString("user://last-match.txt").Contains(" sea HighWater "));
        MatchChoice.SetSea(SeaSpeed.Normal);
    }

    /// <summary>The page Gameplay of the settings, and a match that begins as it says.</summary>
    private async Task CheckGameplay()
    {
        await Press("Easy");
        await PressRule("Vents only");
        await Press("Back"); // the settings are in the first menu
        await OpenPage();
        await Frames(2);
        Shoot("settings-Gameplay");
        bool first = Settings.GameSpeed == 1 && Settings.NewStance == Stance.Guard && !Settings.Has(Habit.PauseAway) && !Settings.Has(Habit.AllAbilities);
        for (int n = 0; n < 3; n++) await Choose("GameSpeedMore");
        await Choose("NewStanceLess");
        await Choose("AtOnceMore");
        await Choose("RecordLess");
        await Choose("CommandersMore");
        await Choose("RivalsSwitch");
        await Choose("AllAbilitiesSwitch");
        await Choose("PauseAwaySwitch");
        await Press("View");
        await Frames(2);
        await Choose("ZoomLess");
        await Choose("TiltMore");
        await Choose("TurnMore");
        first &= Settings.Has(Habit.CameraShake);
        Settings.Set(Habit.CameraShake, false); // its switch is further down the page
        await Frames(2);
        Shoot("settings-Gameplay-changed");
        var kept = new ConfigFile();
        kept.Load("user://settings.cfg");
        Check("the page Gameplay starts with the usual match, and its changes are saved", first && Settings.Recording == Recording.Off && kept.GetValue("gameplay", "record").AsString() == "Off" && !Settings.RivalsRemember && !kept.GetValue("gameplay", "rivals_remember").AsBool() && Settings.CommanderTalk == CommanderTalk.Text && kept.GetValue("gameplay", "commanders").AsString() == "Text" && kept.GetValue("gameplay", "speed").AsDouble() == 4 && kept.GetValue("gameplay", "at_once").AsInt32() == 2 && kept.GetValue("gameplay", "stance").AsString() == "HoldGround" && kept.GetValue("controls", "all_abilities").AsBool() && kept.GetValue("controls", "pause_away").AsBool() && !kept.GetValue("controls", "camera_shake").AsBool());
        await Press("Back");

        await Press("PLAY");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        Check("the match starts at the chosen speed", battle.Speed == 4, $"{battle.Speed}");
        Check("the match starts with the chosen distance, angle and rotation", battle.WantedZoom == 150 && Mathf.IsEqualApprox(battle.Yaw, Mathf.Pi / 4) && Math.Abs(Angle() - 62) < 0.5f && Math.Abs(battle.Camera.Position.DistanceTo(battle.Focus) - 150 * 1.232f) < 1, $"{battle.WantedZoom} {Angle()}");
        await Tap(Key.Kp2);
        await Tap(Key.Kp2);
        await Tap(Key.Kp6);
        string far = $"{battle.WantedZoom} {battle.Yaw}";
        bool farther = battle.WantedZoom > 155 && battle.Yaw > 0.8f;
        await Tap(Key.Kp5);
        Check("the key for the normal view goes back to the chosen distance and rotation", farther && battle.WantedZoom == 150 && Mathf.IsEqualApprox(battle.Yaw, Mathf.Pi / 4), $"{far}, then {battle.WantedZoom} {battle.Yaw}");
        await Until(() => Mine().Length > 0 && Mine().All(Greeted), 60);
        int before = Mine().Length;
        Check("the first units have the chosen stance and use every ability by themselves", before > 0 && Mine().All(Greeted) && Theirs().All(i => battle.Match.World.Stances[i] == Stance.Guard));
        battle.SkipTo(Match.ReinforceEvery - 5);
        await Until(() => Mine().Length > before && Mine().All(Greeted), 60);
        Check("units that come later have them too", Mine().Length > before && Mine().All(Greeted), $"{before} {Mine().Length}");
        Check("the orders for them are kept with the match", battle.Match.Log.Count(l => l.Command.Player == Battle.Player && l.Command.Kind == OrderKind.SetStance) == 2);

        main.Notification((int)NotificationApplicationFocusOut);
        int tick = battle.Now.Tick;
        await Frames(5);
        bool stops = battle.Paused && FindButton(main, "Resume") != null && battle.Now.Tick == tick;
        main.Notification((int)NotificationApplicationFocusIn);
        await Frames(2);
        Check("the match waits while another window is in front, and until the player goes on", stops && battle.Paused);
        await OpenPage();
        await Press("View");
        await Frames(2);
        await Choose("ZoomMore");
        await Choose("ZoomMore");
        await Choose("TiltLess");
        await Choose("TiltLess");
        await Choose("TurnMore");
        await Frames(4);
        Check("a change shows at once in the match behind the settings", battle.WantedZoom == 265 && Math.Abs(Angle() - 47) < 0.5f && Mathf.IsEqualApprox(battle.Yaw, Mathf.Pi / 2), $"{battle.WantedZoom} {Angle()}");
        Settings.SetPace(0, 1.5f);
        await Press("Back to normal");
        bool looks = (Settings.Zoom, Settings.Tilt, Settings.Turn) == (Battle.NormalZoom, Battle.NormalTilt, 0) && Settings.GameSpeed == 4; // each page turns back what stands on it
        await Press("Gameplay");
        await Press("Reset Gameplay");
        Check("reset makes the sea slow again, and the match that runs keeps its own", MatchChoice.Sea == SeaSpeed.Slow && battle.Tides.Speed == SeaSpeed.Normal);
        Check("reset brings the usual match back and leaves the controls alone", looks && Settings.GameSpeed == 1 && Settings.AtOnce == 1 && Settings.Recording == Recording.On && Settings.CommanderTalk == CommanderTalk.Voice && Settings.NewStance == Stance.Guard && !Settings.Has(Habit.PauseAway) && !Settings.Has(Habit.AllAbilities) && (Settings.Zoom, Settings.Tilt, Settings.Turn) == (Battle.NormalZoom, Battle.NormalTilt, 0) && Settings.Has(Habit.CameraShake) && Settings.ScrollSpeed == 1.5f);
        await Press("Back");
        await Press("Resume");
        main.Notification((int)NotificationApplicationFocusOut);
        await Frames(2);
        Check("without the pause the match goes on in the background", !battle.Paused && !main.HasScreen);
        main.Notification((int)NotificationApplicationFocusIn);
        // A button that is let go over another window: nobody tells.
        Vector2 field = Window(new Vector2(900, 480));
        void Move(Vector2 to) => Input.ParseInputEvent(new InputEventMouseMotion { Position = to, GlobalPosition = to });
        Move(field);
        await Frames(2);
        Button(field, MouseButton.Left, true);
        Move(field + new Vector2(90, 60));
        await Frames(3);
        bool draws = battle.DragBox != null;
        main.Notification((int)NotificationApplicationFocusOut);
        main.Notification((int)NotificationApplicationFocusIn);
        Move(field + new Vector2(120, 90));
        await Frames(3);
        Check("a mouse button that is held when another window comes is not held any more afterwards", draws && battle.DragBox == null, $"{draws}, {battle.DragBox}");
        Button(field, MouseButton.Left, false);
        await Frames(2);
        await CheckStillSea(battle);

        float Angle() => Mathf.RadToDeg(Mathf.Asin((battle.Camera.Position.Y - battle.Focus.Y) / battle.Camera.Position.DistanceTo(battle.Focus)));
        int[] Mine() => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player)];
        IEnumerable<int> Theirs() => Enumerable.Range(0, battle.Match.World.Count).Where(i => battle.Match.World.Player[i] != Battle.Player);
        bool Greeted(int i) => battle.Now.Stances[i] == Stance.HoldGround && (battle.Now.Auto[i] || battle.Match.World.Types[battle.Now.Type[i]].Ability == Ability.None);
        async Task OpenPage() { await Press("Settings"); await Press("Gameplay"); }
        Task Choose(string name) => Turn(name);
    }

    /// <summary>The page Your record, what counts for it, how it is deleted, and "new best" on the result.</summary>
    private async Task CheckRecord()
    {
        SampleRecord.Use();
        await Press("Easy");
        await PressRule("Vents only");
        await Press("Back");
        Check("the first screen says nothing about matches before the first one", !Says("No matches yet") && !Says("0 won, 0 lost"));
        await Press("YOUR RECORD");
        await Frames(2);
        Check("without a match the page says so, and there is nothing to delete", Says("NO MATCHES YET") && FindButton(main, "Delete the record") == null && Fits() && Inside());
        await Tap(Key.Delete);
        Check("the key Del does nothing then", FindButton(main, "Keep it") == null);
        await Press("Play");
        Check("Play leads to the set-up", Find<SetupScreen>(main).Any());

        // A match of a person, who does nothing and loses.
        await Press("START");
        Battle battle = await Begun();
        battle.SkipTo(3000);
        battle.Match.Points[1] = battle.Match.PointsToWin * Tide.TicksPerSecond; // the last ticks are drawn, as when somebody plays
        await Until(() => main.HasScreen, 60);
        await Frames(2);
        PlayedMatch? saved = Again().Matches.SingleOrDefault();
        Check("the witness for the medals has seen every tick, the skipped and the drawn ones", saved?.Deeds is { Behind: > 900 }, $"{saved?.Deeds}");
        Check("a finished match is counted once and is in the file", Records.Book.Matches.Count == 1 && saved is { Lost: true, Level: "Easy", Kind: nameof(MatchMode.Vents) } && saved.Seed == battle.Seed && saved.Map == battle.Match.Setup.Map && (int)saved.Seconds == battle.Now.Tick / Tide.TicksPerSecond);
        Check("a match without news says nothing about a best", FindButton(main, "Play again") != null && News() == null);
        await Press("Send feedback");
        await Press("Back");
        await Press("Send feedback");
        await Tap(Key.Escape);
        await Frames(2);
        Check("coming back from the feedback does not count it again", FindButton(main, "Play again") != null && Records.Book.Matches.Count == 1 && Again().Matches.Count == 1);
        await Press("Play again");
        await Begun();
        await Tap(Key.Escape);
        await Leave();
        await Frames(3);
        Check("a match that is left does not count", Records.Book.Matches.Count == 1 && Again().Matches.Count == 1);
        await Press("YOUR RECORD");
        await Frames(3);
        Shoot("record-one");
        Check("the page shows the one match", Says("1") && Says("0 of 1") && Says("0%") && Fits() && Inside());
        await Tap(Key.Escape);
        Check("Esc goes back to the first screen", Find<HomeScreen>(main).Any());

        // Many matches, some of them with long names that this version does not know, at every size of the text.
        SampleRecord.Use(SampleRecord.Varied(1000, true));
        await Press("YOUR RECORD");
        foreach ((int size, string name) in new[] { (4, "large"), (0, "small"), (2, "normal") })
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            foreach ((string group, string first, string strange) in new[] { ("Countries", "United States", "The United Islands Of The Southern Sea"), ("Levels", "Easy", "Grand Admiral of the Fleet"), ("Coasts", MatchChoice.Maps[0].Title, "The long shore between the two old lighthouses"), ("Kinds of match", "With bases", "King of the harbour with eight teams") })
            {
                await Press(group);
                await Frames(3);
                Shoot($"record-{group.ToLower().Replace(' ', '-')}-{name}");
                Check($"{group} of 1,000 matches fit at the {name} size, unknown names too", Says($"{Records.Book.Tally.All.Won:N0} of 1,000") && Says(first) && Says(strange) && Fits() && Inside());
            }
            Check("a table of few rows needs no scroll bar", !Find<ScrollContainer>(main).First().GetVScrollBar().Visible);
            await Press("Last matches");
            await Frames(3);
            Shoot($"record-last-matches-{name}");
            Check($"the last matches fit at the {name} size", Says("The newest 50 of 1,000") && Fits() && Inside());
            Check("only the newest matches are listed", Find<Label>(main).Count() < 700, $"{Find<Label>(main).Count()} labels");
            await Tap(Key.Delete);
            await Frames(2);
            Shoot($"record-delete-{name}");
            Check($"the question fits at the {name} size", FindButton(main, "Keep it") != null && Find<Label>(main).Any(l => Plain(l).StartsWith("1,000 matches, ")) && Fits() && Inside());
            await Tap(Key.Escape);
            await Frames(2);
            Check("Esc closes only the question", FindButton(main, "Keep it") == null && Find<RecordScreen>(main).Any() && Again().Matches.Count == 1000);
        }

        await CheckMedals();

        // The question: keep, a click beside it, a file that cannot be deleted, and delete.
        await Press("Delete the record");
        await Press("Keep it");
        await Frames(2);
        bool kept = FindButton(main, "Keep it") == null;
        await Press("Delete the record");
        await Click(new Vector2(30, 500), MouseButton.Left);
        await Frames(2);
        Check("Keep it and a click beside the question delete nothing", kept && FindButton(main, "Keep it") == null && Records.Book.Matches.Count == 1000 && Again().Matches.Count == 1000);
        string file = ProjectSettings.GlobalizePath(SampleRecord.Path), aside = file + ".aside";
        File.Move(file, aside);
        Directory.CreateDirectory(file); // a folder in its place cannot be deleted like a file
        await Press("Delete the record");
        await Press("Delete");
        await Frames(3);
        Shoot("record-trouble");
        Check("when it cannot be deleted the page says so and keeps the matches", Says("The record could not be deleted, and nothing was changed. Close other programs that use its file, and try again.") && Records.Book.Matches.Count == 1000 && FindButton(main, "Delete the record") != null && Fits() && Inside());
        Directory.Delete(file);
        File.Move(aside, file);
        await Tap(Key.Delete);
        await Press("Delete");
        await Frames(3);
        Check("Delete deletes everything and the page is empty", Says("NO MATCHES YET") && FindButton(main, "Delete the record") == null && Records.Book.Matches.Count == 0 && !File.Exists(file));

        // A broken line, and the longest words about it, with the largest text.
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(4);
        Shoot("record-empty-large");
        SampleRecord.Use(SampleRecord.Varied(3));
        File.AppendAllText(file, "{\"ended\":\n");
        await Press("Back");
        await Press("YOUR RECORD");
        await Frames(4);
        Shoot("record-damaged-large");
        Check("the page says that the file was damaged", Records.Book.Trouble != "" && Says(Records.Book.Trouble) && Records.Book.Matches.Count == 3 && Fits() && Inside());

        // A win that is faster than before and the third in a row. The computer plays it, and then it counts as the player's.
        await WinTheThird();
        Shoot("result-best-large");
        string time = Records.Time(battle.Now.Tick / (double)Tide.TicksPerSecond);
        Check("the result shows the new medal", Medals() != null && Find<MedalPicture>(Medals()!).Any() && Says("TWO FLAGS") && Records.Book.Medals.Single(m => m.Medal.Id == "two-flags").Won == Records.Book.Matches[^1]);
        Check("the result says what is new, also with the largest text", News() != null && Says($"Fastest win on Easy at Wadden Sea: {time} (old best 15:00)") && Says("3 wins in a row, your longest streak yet") && Records.Book.Matches.Count == 3 && Fits() && Inside());
        await Press("Send feedback");
        await Press("Back");
        await Frames(2);
        Check("the news stay after the feedback, and so do the medals", News() != null && Medals() != null && Says("TWO FLAGS") && Records.Book.Matches.Count == 3);
        Best[] best = [new(BestKind.Faster, Records.Book.Matches[0]), new(BestKind.Row, Count: 12)];
        foreach ((int size, string name) in new[] { (0, "small"), (4, "large") })
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (Medal[] won in (Medal[][])[[], [Medal.Find("from-the-ruins")!], [.. Medal.All.Where((_, n) => n % 9 == 5)], [.. Medal.All.Where((_, n) => n % 5 == 3)], [.. Medal.All]])
            {
                main.PreviewResult(best, won);
                await Frames(4);
                Shoot($"result-medals-{won.Length}-{name}");
                int shown = Medals() is { } plate ? Find<MedalPicture>(plate).Count() : 0;
                Check($"{won.Length} new medals and two new bests fit on the result at the {name} size", shown == (won.Length > 5 ? 4 : won.Length) && (won.Length <= 5 || Says($"AND {won.Length - 4}\nMORE")) && News() != null && Fits() && Inside());
            }
        }
        await Press("Main menu");
        await Frames(2);
        Shoot("home-record-large");
        Check("the record counts it, and the first screen still fits", Records.Book.Tally.All is { Won: 3, Lost: 0 } && Records.Book.Medals.Any(m => m.Won != null) && Fits() && Inside());

        // The same win with the other two choices of the settings.
        Settings.SetRecording(Recording.Quiet);
        await WinTheThird();
        Check("without praise the match is saved and the result says nothing about it, not even about medals", News() == null && Medals() == null && Records.Book.Medals.Any(m => m.Won != null) && Records.Book.Matches.Count == 3 && Again().Matches.Count == 3);
        Settings.SetRecording(Recording.Off);
        await WinTheThird();
        Check("switched off, a match is not saved and nothing that is there goes away", News() == null && Medals() == null && Records.Book.Medals.Single(m => m.Medal.Id == "two-flags").Won == null && Records.Book.Matches.Count == 2 && Again().Matches.Count == 2);
        await Press("Main menu");
        await Press("YOUR RECORD");
        await Frames(3);
        Shoot("record-off-large");
        Check("the page says that new matches are not saved", Says("Your record is off. Switch it on in Settings.") && Fits() && Inside());
        await Press("Medals");
        await Frames(3);
        Shoot("medals-off-large");
        Check("the page of the medals says it too", Says("Your record is off. Switch it on in Settings.") && Cards().Length == Medal.All.Count && Fits() && Inside());
        SampleRecord.Use();
        await Press("Back");
        await Press("YOUR RECORD");
        await Frames(3);
        Shoot("record-off-empty-large");
        Check("the empty page says it too", Says("NO MATCHES YET") && Says("Your record is off. Switch it on in Settings.") && Fits() && Inside());
        await Press("Back");
        await Press("SETTINGS");
        await Press("Gameplay");
        await Frames(3);
        Rect2 more = Find<Button>(main).Single(b => b.Name == "Record").GetGlobalRect();
        await Click(more.GetCenter() + Vector2.Left * 500, MouseButton.Left); // over the name: then the panel explains it
        await Turn("RecordMore");
        await Frames(3);
        Shoot("settings-record-large");
        Check("the settings switch it on again, and the page fits at the largest text", Settings.Recording == Recording.On && Find<Label>(main).Any(l => Plain(l).StartsWith("Off: no new matches")) && Fits() && Inside());
        await Press("Back");
        Video.Set(Setting.InterfaceSize, 2);

        async Task WinTheThird()
        {
            SampleRecord.Use([.. new[] { (1, 900), (2, 950) }.Select(w => SampleRecord.Match(new DateTime(2026, 11, w.Item1, 12, 0, 0, DateTimeKind.Utc), (ulong)w.Item1, "germany", "egypt", Map.WaddenSea, nameof(BotLevel.Easy), nameof(MatchMode.Vents), true, w.Item2))]);
            battle = main.StartMatch(MatchSetup.Duel(4, BotLevel.Medium, BotLevel.Easy).With("egypt", "germany"));
            HideWorld(battle);
            battle.SkipTo(int.MaxValue);
            battle.Match.Setup.Players[Battle.Player] = battle.Match.Setup.Players[Battle.Player] with { Computer = null };
            await Until(() => main.HasScreen, 60);
            await Frames(3);
        }
        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text) == text);
        Node? News() => Find<HBoxContainer>(main).FirstOrDefault(p => p.Name == "News");
        Node? Medals() => Find<HBoxContainer>(main).FirstOrDefault(p => p.Name == "Medals");
        // Godot numbers equal names, so the cards are known by their picture.
        MedalPicture[] Cards() => [.. Find<MedalPicture>(main).Where(p => p.GetParent()?.GetParent() is Button)];

        // The page of the medals: from the page of the matches, with nothing, with some and with all, at the smallest and the largest text.
        async Task CheckMedals()
        {
            Check("every medal has a picture of its own", Medal.All.All(m => MedalArt.Has(m.Id)) && Medal.All.Select(m => MedalArt.Shapes(m.Id, m.Rank, true)).Distinct().Count() == Medal.All.Count, string.Join(", ", Medal.All.Where(m => !MedalArt.Has(m.Id)).Select(m => m.Id)));
            foreach ((string what, PlayedMatch[] matches) in ((string, PlayedMatch[])[])[("none", []), ("some", SampleRecord.SomeMedals()), ("all", SampleRecord.AllMedals())])
            {
                await Tap(Key.Escape);
                SampleRecord.Use(matches);
                await Press("YOUR RECORD");
                await Press("Medals");
                int won = Records.Book.Medals.Count(m => m.Won != null);
                Check($"the page of the medals has {what} of them won", (what == "none" ? won == 0 : what == "all" ? won == Medal.All.Count : won > 5 && won < Medal.All.Count), $"{won} won");
                foreach ((int size, string name) in new[] { (4, "large"), (0, "small") })
                {
                    Video.Set(Setting.InterfaceSize, size);
                    await Frames(4);
                    Shoot($"medals-{what}-{name}");
                    MedalPicture[] cards = Cards();
                    bool tells = true, fits = true;
                    foreach (Medal medal in Medal.All)
                    {
                        Vector2 place = Window(cards.First(c => Find<Label>(c.GetParent()).Any(l => Plain(l) == medal.Name)).GetGlobalRect().GetCenter());
                        Input.ParseInputEvent(new InputEventMouseMotion { Position = place, GlobalPosition = place });
                        await Frames(2);
                        tells &= Says(medal.About);
                        fits &= Fits() && Inside();
                    }
                    Check($"all medals are there with their names, the one under the mouse says what it is for, and all fits at the {name} size", cards.Length == Medal.All.Count && tells && fits && Whole(), $"{tells} {fits}");
                }
                await Tap(Key.Delete);
                Check("the key Del deletes nothing while no matches are seen", FindButton(main, "Keep it") == null);
                await Press("Record");
                Check("Record leads back to its page", (what == "none" ? Says("NO MATCHES YET") : FindButton(main, "Last matches") != null) && Cards().Length == 0);
            }
            Vector2 toMedals = FindButton(main, "Medals")!.GetGlobalRect().GetCenter();
            await Press("Delete the record");
            await Click(toMedals, MouseButton.Left);
            await Frames(3);
            Check("behind the question nobody gets to the medals: the click only closes it", FindButton(main, "Keep it") == null && Cards().Length == 0);
            await Press("Delete the record");
            Check("the question says that the medals go too", Find<Label>(main).Any(l => Plain(l).Contains($", {Medal.All.Count} medals and all best times")) && Inside());
            await Tap(Key.Escape);
            await Press("Medals");
            Video.Set(Setting.InterfaceSize, 4);
            await Frames(4);
            Check("the medals need no list that scrolls", !Find<ScrollContainer>(main).Any() && Whole());
            System.IO.File.AppendAllText(ProjectSettings.GlobalizePath(SampleRecord.Path), "broken\n");
            Records.Reload();
            await Tap(Key.Escape);
            await Press("YOUR RECORD");
            await Press("Medals");
            await Frames(3);
            Shoot("medals-trouble-large");
            Label? trouble = Find<Label>(main).FirstOrDefault(l => l.Name == "Trouble");
            Check("the page of the medals says all of what went wrong with the file", trouble != null && trouble.Text == Records.Book.Trouble && trouble.Text != "" && Look.Letters.GetStringSize(trouble.Text, HorizontalAlignment.Left, -1, 18).X <= trouble.Size.X && Fits() && Inside() && Whole());
            await Tap(Key.Escape);
            Check("Esc goes from the medals to the first screen", Find<HomeScreen>(main).Any());
            Video.Set(Setting.InterfaceSize, 2);
            await Frames(3); // everything moves to its new place
            SampleRecord.Use(SampleRecord.Varied(1000, true));
            await Press("YOUR RECORD");
            await Frames(3);
        }

        // Each medal is on the screen, and its name is inside its card.
        bool Whole() => Cards().Select(c => c.GetParent().GetParent<Control>()).All(card => GetViewport().GetVisibleRect().Encloses(card.GetGlobalRect()) && Find<Label>(card).All(l => card.GetGlobalRect().Encloses(l.GetGlobalRect())));
        RecordBook Again() => new(ProjectSettings.GlobalizePath(SampleRecord.Path)); // reads the file once more
        async Task<Battle> Begun()
        {
            await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.IsQueuedForDeletion() && !b.Paused && b.Now.Winner < 0) && !main.HasScreen);
            Battle begun = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
            HideWorld(begun);
            await Frames(4);
            return begun;
        }
    }

    /// <summary>No words reach over the edge of the screen, a panel or a list. Only the height of a list may go on below.</summary>
    private bool Inside()
    {
        foreach (Label label in Find<Label>(main).Where(l => l.IsVisibleInTree() && l.Text != ""))
        {
            Rect2 words = label.GetGlobalRect();
            bool listed = false;
            for (Node? node = label.GetParent(); node is Control room; node = node.GetParent())
            {
                if (room is not (PanelContainer or ScrollContainer or BaseButton)) continue;
                listed |= room is ScrollContainer;
                Rect2 edge = room.GetGlobalRect().Grow(1);
                if (words.Position.X >= edge.Position.X && words.End.X <= edge.End.X && (words.Size.X >= 20 || label.Text.Length == 1 || label.Text == "...") && (listed || words.Position.Y >= edge.Position.Y && words.End.Y <= edge.End.Y)) continue;
                GD.Print($"     '{label.Text}' {words} is not inside {room.GetType().Name} {edge}");
                return false;
            }
            if (!listed && !GetViewport().GetVisibleRect().Grow(1).Encloses(words)) { GD.Print($"     '{label.Text}' {words} is not on the screen"); return false; }
        }
        return true;
    }

    /// <summary>With --shots=FOLDER the test saves pictures of the screens it sees.</summary>
    private void Shoot(string name)
    {
        if (_rests) RenderingServer.ForceDraw();
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots=")) is not { } folder) return;
        using Image picture = Hdr.Plain(GetViewport().GetTexture().GetImage()); // 6 MB that the collector of C# knows nothing of
        QuickPng.Save(picture, $"{folder[8..]}/{name}.png");
    }

    /// <summary>One press on the switch of a rule or a setting. A name that ends with More or Less is a field: its list opens, and the line after or before the chosen one is pressed.</summary>
    private async Task Turn(string key)
    {
        Button? on = Find<Button>(main).SingleOrDefault(b => b.Name == key && b.IsVisibleInTree());
        if (on == null)
        {
            string name = key[..^4];
            Button field = Find<Button>(main).Single(b => (b.Name == name || b.Name == name + "Field") && b.IsVisibleInTree());
            string[] all = field.GetMeta(ChoiceScreen.Lists).AsStringArray();
            await Click(field.GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(2);
            Button[] lines = [.. Enumerable.Range(0, all.Length).Select(n => Find<Button>(main).Last(b => b.Name == $"{field.Name}{n}" && b.IsVisibleInTree()))];
            int now = Array.FindIndex(lines, l => l.HasMeta(PadMenus.Now));
            on = lines[(now + (key.EndsWith("More") ? 1 : -1) + all.Length) % all.Length];
        }
        await Click(on.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(2);
    }

    /// <summary>The same with the window opened before and closed after it.</summary>
    private async Task Rule(string key)
    {
        await Press("Rules");
        await Frames(2);
        await Turn(key);
        await Frames(2);
        await Press("Done");
        await Frames(3);
    }

    private async Task PressRule(string rule)
    {
        // A kind of match stands in the list of its field.
        bool There() => FindButton(main, rule) != null || Find<Button>(main).Any(b => b.IsVisibleInTree() && b.HasMeta(ChoiceScreen.Lists) && b.GetMeta(ChoiceScreen.Lists).AsStringArray().Contains(rule));
        if (!There()) await Press("Rules");
        await Frames(2);
        Check($"the rules fit the screen, and {rule} is there", There() && Fits());
        await Press(rule);
        await Frames(3);
        if (FindButton(main, "Done") != null) await Press("Done");
        await Frames(3);
    }

    /// <summary>The pages with all keys, with the names of a Mac and with the longest keys: nothing leaves its button, its column or the picture.</summary>
    private async Task CheckKeysInMenus()
    {
        bool mac = Keys.IsMac;
        Keys.IsMac = true;
        foreach (bool longest in (bool[])[false, true])
        {
            if (longest) LongestKeys();
            foreach (int size in (int[])[2, 4])
            {
                Video.Set(Setting.InterfaceSize, size);
                string name = $"{(longest ? "-longest" : "")}{(size == 4 ? "-large" : "")}";
                main.Preview("keys");
                await Frames(4);
                Shoot("mac-help" + name);
                Rect2 screen = GetViewport().GetVisibleRect();
                HashSet<string> seen = [], wrong = [];
                bool fits = true;
                for (int group = 0; group < HelpScreen.Groups; group++)
                {
                    Find<HelpScreen>(main).Single().ShowGroup(group);
                    await Frames(3);
                    foreach (HBoxContainer l in Find<HBoxContainer>(main).Where(l => l.Name.ToString().StartsWith("KeyOf")))
                    {
                        seen.Add(l.Name);
                        if (!screen.Encloses(l.GetGlobalRect()) || !l.GetGlobalRect().Grow(1).Encloses(l.GetChild<Control>(0).GetGlobalRect()) || l.GetChild<Control>(1).Size.X < 60) wrong.Add($"{group}: {l.Name} {l.GetGlobalRect()}");
                    }
                    fits &= Fits();
                }
                Find<HelpScreen>(main).Single().ShowGroup(2);
                Check($"How to play has room for {(longest ? "the longest keys" : "the names of a Mac")}, size {size}", seen.Count > 30 && wrong.Count == 0 && fits, $"{seen.Count} {string.Join("; ", wrong)}");
                main.Preview("orders");
                Find<SettingsScreen>(main).Single().OpenKeys(Act.Aggressive);
                await Frames(4);
                Shoot("mac-settings" + name);
                Button[] keys = [.. Find<Button>(main).Where(b => b.IsVisibleInTree() && Enum.GetNames<Act>().Any(a => b.Name == a + "0"))];
                wrong = [.. keys.Where(b => Look.Wide(b.Text, b.GetThemeFontSize("font_size"), Look.Strong) > b.Size.X - 8 || b.Size.X > 147).Select(b => $"{b.Text} {b.Size}")];
                Check($"and so has Settings, size {size}", keys.Length == 5 && wrong.Count == 0 && Fits(), string.Join("; ", wrong));
            }
        }
        Keys.Reset();
        Keys.IsMac = mac;
        Video.Set(Setting.InterfaceSize, 2);
        main.Preview("pause");
        await Frames(3);
    }

    /// <summary>The words of a label with common spaces. <see cref="Look.Together"/> holds the last two words of a longer text with a space that does not break.</summary>
    private static string Plain(Label label) => label.Text.Replace('\u00A0', ' '); // no text

    /// <summary>All buttons of the menu are inside the picture.</summary>
    private bool Fits()
    {
        Button? off = Find<Button>(main).FirstOrDefault(b => b.IsVisibleInTree() && !GetViewport().GetVisibleRect().Encloses(b.GetGlobalRect()));
        if (off != null) GD.Print($"     the key '{off.Text}' {off.Name} {off.GetGlobalRect()} is not on the screen");
        return off == null && IsFree();
    }

    /// <summary>No card lies over the golden key or under it. A question that takes the whole page may.</summary>
    private bool IsFree()
    {
        Rect2 page = GetViewport().GetVisibleRect();
        foreach (SlabFoot foot in Find<SlabFoot>(main).Where(f => f.IsVisibleInTree() && f.Main.GetChildCount() > 0))
        {
            Rect2 key = foot.Main.GetChild<Control>(0).GetGlobalRect().Grow(-2);
            // A page that lies over this one, such as a question.
            if (Find<Control>(main).Any(c => c is not PanelContainer && c.MouseFilter == Control.MouseFilterEnum.Stop && c.IsVisibleInTree() && c.GetGlobalRect().Encloses(page) && c.IsGreaterThan(foot) && !c.IsAncestorOf(foot))) continue;
            if (Find<PanelContainer>(main).FirstOrDefault(p => p.IsVisibleInTree() && !p.IsAncestorOf(foot) && !foot.IsAncestorOf(p) && p.GetGlobalRect().Intersects(key)) is not { } card) continue;
            GD.Print($"     a card {card.GetGlobalRect()} lies over the golden key {key}");
            return false;
        }
        return true;
    }

    /// <summary>Changes a key on the screen like a player, uses it in the match, and brings the standard keys back.</summary>
    private async Task CheckControls(Battle battle)
    {
        await Click(FindButton(main, "Settings")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Controls")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the keys start with those of Red Alert 3", Keys.AllStandard);
        await Frames(2);
        Shoot("settings-Controls");
        await Press("Stop0", Key.K);
        bool taken = Keys.Get(Act.Stop) == Key.K && Keys.Get(Act.View2) == default;
        await Press("Scatter1", Key.F5, ctrl: true);
        await Press("Retreat0", Key.Key4); // a number stays with the groups
        bool waits = Find<Button>(main).Single(b => b.Name == "Retreat0").Text == "Press a key";
        await Tap(Key.Escape);
        Check("a new key takes the place of the old one, numbers stay with the groups, and Esc only ends the question", taken && waits && Keys.Get(Act.Scatter, 1) == new Combo(Key.F5, Ctrl: true) && Keys.Get(Act.Retreat) == Key.B && Find<SettingsScreen>(main).Any());
        var kept = new ConfigFile();
        kept.Load("user://settings.cfg");
        Check("only the changed keys are saved", kept.GetSectionKeys("keys").Order().SequenceEqual(["Scatter", "Stop", "View2"]), string.Join(" ", kept.GetSectionKeys("keys")));
        await Tap(Key.Escape);
        await Click(FindButton(main, "How to play")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "All keys")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the list of keys says what they do now", Find<HBoxContainer>(main).Any(row => row.Name == "KeyOfStop" && Find<Label>(row).Any(l => Plain(l) == "K") && !Find<Label>(row).Any(l => Plain(l) == "S")));
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        battle.SelectAll(Mover.Land);
        int given = battle.OrdersGiven;
        await Tap(Key.S);
        bool silent = battle.OrdersGiven == given;
        await Tap(Key.K);
        Check("the new key works in the match and the old one does not", silent && battle.LastOrder?.Kind == OrderKind.None && battle.OrdersGiven == given + 1);
        await Tap(Key.Escape);
        await Click(FindButton(main, "Settings")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Reset this page")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("reset brings the standard keys back", Keys.AllStandard);
        await Tap(Key.Escape);
        await CheckKeysInMenus();

        async Task Press(string name, Key key, bool ctrl = false)
        {
            Find<SettingsScreen>(main).Single().OpenKeys(Enum.Parse<Act>(name[..^1]));
            await Frames(2);
            Button button = Find<Button>(main).Single(b => b.Name == name);
            await Frames(2);
            await Click(button.GetGlobalRect().GetCenter(), MouseButton.Left);
            await Tap(key, ctrl: ctrl);
        }
    }

    private async Task CheckGraphicsSettings()
    {
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(3);
        Shoot("pause-large");
        Check("the largest text still fits the pause screen", Fits());
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(3);
        await Click(FindButton(main, "Settings")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Graphics")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Medium")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        bool medium = Graphics.Level == Quality.Medium;
        Graphics.Set(Quality.High, 0.1f);
        Video.Load();
        Check("the graphics preset works and is remembered", medium && Graphics.Level == Quality.Medium, $"{medium} {Graphics.Level}");
        CheckHdr();
        // Every line of every setting, so that each value is really applied once.
        foreach (SettingsScreen.Tab tab in (SettingsScreen.Tab[])[SettingsScreen.Tab.Graphics, SettingsScreen.Tab.Video])
        {
            await Click(FindButton(main, tab.ToString())!.GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(3);
            if (tab == SettingsScreen.Tab.Graphics)
            {
                Check("only the four qualities stand there at first", !Find<Button>(main).Any(b => b.Name == $"{Setting.Smoothing}"));
                await Click(Find<Button>(main).Single(b => b.Name == "Details").GetGlobalRect().GetCenter(), MouseButton.Left);
                await Frames(3);
                Check("and a press shows the rest", Fits() && Find<Button>(main).Any(b => b.Name == $"{Setting.Smoothing}"));
            }
            Shoot($"settings-{tab}");
            foreach (Setting setting in Enum.GetValues<Setting>())
            {
                if (Find<HSlider>(main).FirstOrDefault(b => b.Name == $"{setting}Slider") is { } slider)
                {
                    int before = Video.Get(setting), all = Video.Of(setting).Values.Length;
                    bool each = true;
                    for (int n = 0; n < all; n++) { slider.Value = n; each &= Video.Get(setting) == n; await Frames(1); }
                    slider.Value = before;
                    await Frames(1);
                    Check($"setting {setting}", each && slider.MaxValue == all - 1 && Video.Get(setting) == before);
                    continue;
                }
                string name = Find<CheckButton>(main).Any(b => b.Name == $"{setting}More") ? $"{setting}More" : $"{setting}";
                if (Find<Button>(main).FirstOrDefault(b => b.Name == name) is not { } key) continue;
                if (setting == Setting.WindowSize) { Video.Set(Setting.Mode, 2); await Frames(1); } // the size only counts for a window
                int first = Video.Get(setting), count = Video.Of(setting).Values.Length;
                var seen = new HashSet<int>();
                for (int n = 0; n < count; n++)
                {
                    if (key is CheckButton turn && n > 0) turn.ButtonPressed = !turn.ButtonPressed;
                    else if (key is CheckButton) await Click(key.GetGlobalRect().GetCenter(), MouseButton.Left);
                    else
                    {
                        // Its list, and the next line of it. The size of the window can have changed meanwhile, so only the first is a click.
                        if (n == 0) await Click(key.GetGlobalRect().GetCenter(), MouseButton.Left); else key.EmitSignal(BaseButton.SignalName.Pressed);
                        await Frames(1);
                        Find<Button>(main).Last(b => b.Name == $"{setting}{(Video.Get(setting) + 1) % count}").EmitSignal(BaseButton.SignalName.Pressed);
                    }
                    seen.Add(Video.Get(setting));
                    await Frames(1);
                }
                if (setting == Setting.WindowSize) Video.Set(Setting.Mode, 0);
                Check($"setting {setting}", seen.Count == count && Video.Get(setting) == first, $"saw {seen.Count} of {count}");
            }
        }
        Video.SetPreset((int)Quality.High);
        float most = Video.DrawnLines;
        // What a player chose stays. A slow battle takes two things that make nothing anew, the settings do not show it, and it comes back.
        var quiet = new Easing.Look(Video.Values, most);
        for (int n = 0; n < 9; n++) quiet = Easing.Quieter(quiet);
        bool takes = Video.LowerTo(quiet) == Video.Lowering.Settings && Video.Get(Setting.Effects) == 1 && Video.Get(Setting.Scenery) == 1 && Graphics.Level == Quality.High && Video.DrawnLines == most && Video.Get(Setting.Shadows) == Video.Own(Setting.Shadows);
        Video.Set(Setting.ShowRate, 1); // writes the file while something is taken
        Video.GiveBack();
        bool back = Video.Get(Setting.Effects) == 2 && Video.Get(Setting.Scenery) == 2;
        Video.LowerTo(quiet);
        Video.Set(Setting.Water, 0);
        bool own = Video.Get(Setting.Effects) == 2 && Video.Get(Setting.Water) == 0; // he goes on from his own choice
        Video.SetPreset((int)Quality.High);
        Video.LowerTo(quiet);
        Video.Load();
        Check("what the player chose stays: a slow battle only takes a little for a moment", takes && back && own && Video.Picked && Graphics.Level == Quality.High && Video.Get(Setting.Effects) == 2 && Video.DrawnLines == most, $"{takes} {back} {own} {Video.Picked} {Graphics.Level} {Video.DrawnLines}");
        Video.Set(Setting.ShowRate, 0);
        Video.Picked = false; // from here on nobody ever chose anything
        bool less = Video.LowerTo((int)Quality.Medium, most * 0.6f) == Video.Lowering.Settings && Graphics.Level == Quality.Medium;
        Video.Set(Setting.ShowRate, 1);
        Video.Load();
        bool still = Graphics.Level == Quality.Medium && Video.DrawnLines < most * 0.61f;
        Video.SetPreset((int)Quality.Low);
        Video.Set(Setting.Scenery, 2);
        Video.Picked = false;
        for (int n = 0; n < 50 && Video.LowerTo((int)Quality.Low, Video.FewestLines) != Video.Lowering.Nothing; n++) { }
        Check("automatic lowering never raises a value and is remembered", less && still && Graphics.Level == Quality.Low, $"{less} {still} {Graphics.Level}");
        // A file of version 0.13: High, when it still had contact shading and the resolution was a part of the window.
        var old = new ConfigFile();
        foreach (Setting setting in Enum.GetValues<Setting>()) old.SetValue("video", setting.ToString(), setting == Setting.Shade ? 1 : Video.Of(setting).Levels?[2] ?? Video.Of(setting).Usual);
        old.Save("user://graphics-old.cfg");
        Video.Load("user://graphics-old.cfg");
        Check("the settings of an old version still mean High", Graphics.Level == Quality.High && !Video.Has(Setting.Shade), $"{Graphics.Level}");
        // Version 0.13.1 had to lower more than is needed now, and somebody had added contact shading to Medium.
        old.SetValue("video", "Version", 2);
        old.SetValue("lowered", "Preset", true);
        old.SetValue("lowered", "Lines", 300f);
        foreach (Setting setting in Enum.GetValues<Setting>()) old.SetValue("video", setting.ToString(), setting == Setting.Shade ? 1 : Video.Of(setting).Levels?[1] ?? Video.Of(setting).Usual);
        old.Save("user://graphics-old.cfg");
        Video.Load("user://graphics-old.cfg");
        Check("what an older version had lowered is forgotten, and an own mix stays", Video.DrawnLines > 301 && Video.Has(Setting.Shade) && Video.Get(Setting.Smoothing) == 3, $"{Video.DrawnLines} lines");
        // Version 0.18 had lowered High to Low with 743 lines. High comes back, and stays.
        old.SetValue("video", "Version", 4);
        old.SetValue("lowered", "Lines", 743f);
        foreach (Setting setting in Enum.GetValues<Setting>())
        {
            old.SetValue("video", setting.ToString(), Video.Of(setting).Levels?[2] ?? Video.Of(setting).Usual);
            old.SetValue("lowered", setting.ToString(), Video.Of(setting).Levels?[0] ?? Video.Of(setting).Usual);
        }
        old.Save("user://graphics-old.cfg");
        Video.Load("user://graphics-old.cfg");
        Check("High that an older version had lowered comes back", Graphics.Level == Quality.High && Video.Picked && Video.Get(Setting.Resolution) == 5 && Video.DrawnLines == Video.Wanted && Video.Get(Setting.Shadows) == 3, $"{Graphics.Level} {Video.Picked} {Video.DrawnLines}");
        // Which Mac draws half of the points along each side: only one with a very large screen, and both ways of drawing come to the same answer.
        bool large = WindowPoints.Fewer(new(6720, 3780), 2, true, false) && WindowPoints.Fewer(new(3360, 1890), 1, false, false) && WindowPoints.Fewer(new(5120, 2880), 2, true, false);
        bool small = !WindowPoints.Fewer(new(3456, 2168), 2, true, false) && !WindowPoints.Fewer(new(1728, 1084), 1, false, false) && !WindowPoints.Fewer(new(3840, 2160), 2, true, false) && !WindowPoints.Fewer(new(5120, 2880), 1, true, false);
        bool wants = !WindowPoints.Fewer(new(6720, 3780), 2, true, true) && !WindowPoints.Fewer(new(3360, 1890), 1, false, true);
        const string points = "user://window-test.cfg";
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(points));
        bool once = !WindowPoints.Write(points, true) && WindowPoints.Write(points, false) && !WindowPoints.Write(points, false) && WindowPoints.Write(points, true) && ProjectSettings.GetSetting("application/config/project_settings_override").AsString() == "user://window.cfg";
        Check("a very large screen of a Mac is drawn with fewer points, and the game begins again at most once for it", large && small && wants && once && WindowPoints.All, $"{large} {small} {wants} {once}");
        Check("the game begins again from a checkout and as a finished program with what it was started with", WindowPoints.Same("/a b/game/", ["--path", "game", "--verbose"], []).SequenceEqual(["--path", "/a b/game/", "--verbose"])
            && WindowPoints.Same("/game/", [], ["--mac"]).SequenceEqual(["--path", "/game/", "++", "--mac"]) && WindowPoints.Same(null, ["--verbose"], []).SequenceEqual(["--verbose"]));
        Video.Load("user://graphics-test.cfg");
        CheckResolution();
        await CheckEasing();
        Video.SetPreset((int)Quality.High);
        Video.Set(Setting.ShowRate, 0);
        Video.Set(Setting.Water, 0);
        Check("one changed setting makes an own mix", Video.Preset == -1);
        await Click(FindButton(main, "Graphics")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Reset graphics")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("reset brings High back", Graphics.Level == Quality.High);
        await Tap(Key.Escape);
        Check("Esc goes from the settings to the pause screen", FindButton(main, "Resume") != null && !Graphics.Holds);
        Graphics.Set(Quality.Low, 0.1f);
    }

    /// <summary>The 3D resolution is a number of points, whatever the window has. These are the two windows of the owner's Mac.</summary>
    private void CheckResolution()
    {
        float room = Video.Room;
        foreach ((Vector2I window, Vector2I high) in (ReadOnlySpan<(Vector2I, Vector2I)>)[(new(6720, 3780), new(2560, 1440)), (new(3456, 2168), new(2424, 1521))])
        {
            float lines = Graphics.LinesOf(window);
            var drawn = new List<float>();
            for (int level = 0; level < Video.Presets.Length; level++)
            {
                Video.SetPreset(level, save: false);
                Video.Room = Math.Min(lines, Video.Lines[^1]); // instead of that of this small window
                drawn.Add(Video.DrawnLines / lines);
            }
            bool aims = ((Vector2)window * drawn[2] - high).Length() < 4 && drawn.SequenceEqual(drawn.Order()) && drawn.Distinct().Count() == 4 && drawn[3] <= 1;
            // From High at 24 frames a second it goes to something that is fast enough at once, and that is no lower than needed.
            (int easier, float fewer) = Graphics.Easier((int)Quality.High, 1440, 24 / 58f);
            Check($"presets aim at a number of points in a window of {window.X} x {window.Y}", aims && easier <= 1 && fewer is >= 900 and < 1300, $"{string.Join(' ', drawn)}, then {easier} with {fewer} lines");
        }
        (int last, float least) = Graphics.Easier((int)Quality.Ultra, 2160, 0.02f);
        Video.Room = room;
        // An own mix also gets there, however far it is, and then stays.
        foreach (int level in (ReadOnlySpan<int>)[1, 0])
        {
            Video.SetPreset(level, save: false);
            Video.Set(Setting.Shade, 0, save: false);
            Video.Set(Setting.Glow, level == 0 ? 1 : 0, save: false);
            int steps = 0;
            while (steps < 60 && Graphics.Easier(Video.Nearest, Video.DrawnLines, 0.9f) is var (next, lower) && Video.LowerTo(next, lower) != Video.Lowering.Nothing) steps++;
            Check("an own mix can be lowered to the end", steps is > 0 and < 60 && Video.Nearest == 0 && Video.DrawnLines <= Math.Max(Video.FewestLines, 0) + 1, $"{steps} steps, {Video.Nearest}, {Video.DrawnLines} lines");
        }
        Check("a very slow computer gets the least at once", last == 0 && least == Video.FewestLines, $"{last} {least}");
    }

    private static void HideWorld(Battle battle)
    {
        foreach (Terrain terrain in battle.GetChildren().OfType<Terrain>()) terrain.Visible = false;
    }

    /// <summary>Four levels of detail, each clearly lighter than the one before, and both textures with their smaller copies.</summary>
    private void CheckModel(string unit)
    {
        int[] triangles = [.. UnitModels.LoadLevels($"res://assets/units/{unit}.glb").Take(4).Select(m => m is ArrayMesh shape ? shape.SurfaceGetArrayIndexLen(0) / 3 : 0)];
        bool lighter = triangles[3] > 0 && Enumerable.Range(1, 3).All(n => triangles[n] < triangles[n - 1] * 0.8f);
        bool painted = ((string[])["colour", "detail"]).All(map => GD.Load<Texture2D>($"res://assets/units/{unit}_{map}.webp") is CompressedTexture2D { } picture
            && picture.GetWidth() >= 1024 && picture.GetImage() is { } image && image.HasMipmaps() && image.IsCompressed());
        Check($"{unit} has 4 levels of detail and its textures", lighter && painted, $"triangles {string.Join(", ", triangles)}, textures {(painted ? "good" : "missing or not compressed")}");
    }

    /// <summary>Collects what Godot reports as an error, also exceptions in scripts. It can be called from any thread.</summary>
    private sealed partial class Errors : Logger
    {
        private readonly List<string> _seen = [];
        public string[] Seen { get { lock (_seen) return [.. _seen]; } }
        /// <summary>An error with these words is made on purpose.</summary>
        public string? Meant { get; set; }
        /// <summary>Forgets what came after the first ones: a test has caused it on purpose.</summary>
        public void Forget(int first) { lock (_seen) _seen.RemoveRange(first, _seen.Count - first); }

        public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
        {
            if (errorType == (int)ErrorType.Warning || Meant is { } meant && (rationale + code).Contains(meant)) return;
            Console.Error.WriteLine($"ERROR {rationale} {code}"); // with all lines that say where it came from
            lock (_seen) _seen.Add($"{(rationale.Length > 0 ? rationale : code)} ({file}:{line})");
        }
    }

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    /// <summary>Level seabed in front of the player's base that is dry at Ebb.</summary>
    /// <param name="shown">Only what he knows and what is on the screen, away from the panels.</param>
    private static int Flats(Battle battle, bool shown = false, List<int>? except = null)
    {
        Map map = battle.Match.World.Map;
        int front = map.Front(0);
        return Enumerable.Range(0, map.Cells).Where(c => map.Ground[c] is > 200 and < 700 && (except == null || except.All(e => map.Between(c, e) > 12_000L * 12_000)) && map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, front) && (!shown || battle.Now.Knows(c) && new Rect2(420, 180, 1080, 640).HasPoint(battle.Camera.UnprojectPosition(battle.GroundOf(c)))))
            .OrderBy(c => map.Between(c, front)).FirstOrDefault(front);
    }

    private bool Close(int a, int b) => Math.Abs(a % Map.Width - b % Map.Width) < 14 && Math.Abs(a / Map.Width - b / Map.Width) < 14;

    /// <summary>A text as it is read: the space that holds the last two words of a longer one together is a space (Look.Together).</summary>
    private static string Read(string text) => text.Replace('\u00A0', ' ');

    private void Check(string what, bool good, string detail = "")
    {
        if (!good) _failed++;
        GD.Print($"{(good ? "ok  " : "FAIL")} {Time.GetTicksMsec() / 1000.0,5:F1} s  {what} {(good ? "" : detail)}");
    }

    private async Task Frames(int count) { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    /// <summary>Waits for work that another thread does, such as a save on its way to the disk. How many pictures come meanwhile says nothing about it, so this goes by the clock, and gives up only when it hangs.</summary>
    private async Task Done(Func<bool> ready)
    {
        ulong last = Time.GetTicksMsec() + 90_000;
        while (!ready() && Time.GetTicksMsec() < last) await Frames(1);
    }
    /// <summary>Waits for so many pictures at most, and for no less than the time that they take on a screen: much goes on beside the drawing, and a picture that is not drawn is over at once.</summary>
    private async Task Until(Func<bool> ready, int frames)
    {
        ulong last = Time.GetTicksMsec() + (ulong)frames * 1000 / 60;
        for (int i = 0; (i < frames || Time.GetTicksMsec() < last) && !ready(); i++) await Frames(1);
    }

    private static void Hold(Key key, bool down, bool ctrl = false, bool alt = false, bool shift = false) =>
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down, CtrlPressed = ctrl, AltPressed = alt, ShiftPressed = shift });

    private async Task Tap(Key key, bool ctrl = false, bool alt = false, bool shift = false)
    {
        Hold(key, true, ctrl, alt, shift);
        await Frames(1);
        Hold(key, false, ctrl, alt, shift);
        await Frames(1);
    }

    // Input events use window pixels; the game works in its own 1920 x 1080 space.
    private Vector2 Window(Vector2 place) => GetViewport().GetScreenTransform() * place;

    private static void Button(Vector2 at, MouseButton button, bool down, bool ctrl = false, bool alt = false, bool shift = false, bool twice = false) => Input.ParseInputEvent(new InputEventMouseButton
        { DoubleClick = twice && down, Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = down, CtrlPressed = ctrl, AltPressed = alt, ShiftPressed = shift });

    /// <summary>Leaves the match from the pause screen. It is saved first, and that takes some frames.</summary>
    private async Task Leave()
    {
        await Press("Leave the match");
        await Until(() => Find<HomeScreen>(main).Any(), 300);
        await Frames(2);
    }

    /// <summary>Clicks a button of a menu by its text.</summary>
    private async Task Press(string text)
    {
        // What was played stands behind one key of the first screen.
        string? page = text.ToUpperInvariant() switch { "SAVED MATCHES" => "Saved matches", "REPLAYS" => "Replays", "YOUR RECORD" => "Record", _ => null };
        if (page != null && Find<HomeScreen>(main).Any()) await Click(FindButton(main, Shown("Your matches"))!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Button? key = FindButton(main, page == null ? text : Shown(page));
        // With one enemy his level is chosen in his own panel.
        if (key == null && Enum.TryParse(text, out BotLevel _) && Find<SidesScreen.Band>(main).Where(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("Country")).ToArray() is [var only])
        {
            await Click(only.GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(2);
            key = Find<Button>(main).First(b => b.IsVisibleInTree() && b.Name == $"Level{text}");
            await Click(key.GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(3);
            await Tap(Key.Escape);
            await Frames(2);
            return;
        }
        // Not a key, but a line in the list of a field: the field first.
        if (key == null && Find<Button>(main).FirstOrDefault(b => b.IsVisibleInTree() && b.HasMeta(ChoiceScreen.Lists) && b.GetMeta(ChoiceScreen.Lists).AsStringArray().Contains(text)) is { } field)
        {
            await Click(field.GetGlobalRect().GetCenter(), MouseButton.Left);
            key = Find<Button>(main).First(b => b.IsVisibleInTree() && b.HasMeta(ChoiceScreen.Says) && b.GetMeta(ChoiceScreen.Says).AsString() == text);
        }
        await Click(key!.GetGlobalRect().GetCenter(), MouseButton.Left);
    }

    private async Task Click(Vector2 place, MouseButton button, bool ctrl = false, bool alt = false, bool shift = false, bool twice = false)
    {
        place = Window(place);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = place, GlobalPosition = place });
        await Frames(1);
        Button(place, button, true, ctrl, alt, shift, twice);
        await Frames(1);
        Button(place, button, false, ctrl, alt, shift);
        await Frames(2);
    }

    private async Task Drag(Vector2 from, Vector2 to, params MouseButton[] buttons)
    {
        from = Window(from);
        to = Window(to);
        foreach (MouseButton button in buttons) Button(from, button, true);
        for (int i = 1; i <= 5; i++)
        {
            Vector2 at = from.Lerp(to, i / 5f);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = (to - from) / 5 });
            await Frames(1);
        }
        foreach (MouseButton button in buttons) { Button(to, button, false); await Frames(1); }
        await Frames(1);
    }

    private static IEnumerable<T> Find<T>(Node node) where T : Node =>
        node.GetChildren().Where(c => !c.IsQueuedForDeletion()).SelectMany(c => (c is T found ? [found] : (IEnumerable<T>)[]).Concat(Find<T>(c)));

    private static Button? FindButton(Node node, string text)
    {
        if (node is Button button && button.Text.Equals(text, StringComparison.OrdinalIgnoreCase) && !button.IsQueuedForDeletion()) return button;
        return node.GetChildren().Where(c => !c.IsQueuedForDeletion()).Select(child => FindButton(child, text)).FirstOrDefault(found => found != null);
    }
}
