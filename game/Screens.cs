using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: saves a picture of every menu and of the battle screen in its important moments, always the same ones, so
/// that two versions of the look can be compared. --screens=FOLDER, with --only=NAME,NAME for some of them.
/// </summary>
public partial class Screens(Main main, string folder) : Node
{
    private Map Map => _battle.Map;
    private Battle _battle = null!;
    private readonly string[]? _only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--only="))?[7..].Split(',');

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
    }

    private bool Wants(string name) => _only == null || _only.Contains(name);

    private async Task Run()
    {
        await Menus();
        await BattleParts();
        await FirstBase();
        await Rebuild();
        await LargeBase();
        await PowerStates();
        await Commander();
        await LateMatch();
        await ShortOfMoney();
        await Colours();
        await Allies();
        await Plans();
        await SharedWaves();
        await OwnNames();
        await WalkingIsland();
        await Replay();
        await Army();
        await Fleet();
        await Patrol();
        await Strike();
        await Ends();
        await Rivals();
        await NewMedals();
        await Sharp();
    }

    private async Task Menus()
    {
        foreach (string name in Main.Previews)
        {
            if (!Wants(name)) continue;
            main.Preview(name);
            for (int n = 0; n < 3000 && (name.EndsWith("-coast") || name.EndsWith("-isle")) && !CoastWork.IsReady(MatchChoice.Map); n++) { await Frames(1); await Task.Delay(10); } // no text
            // A drawn coast is made beside the page.
            for (int n = 0; n < 3000 && name is "own" or "own-high" or "own-faults" && main.GetChildren().OfType<OwnScreen>().LastOrDefault() is { Paper: { } paper } && (!paper.IsReal || paper.Busy); n++) { await Frames(1); await Task.Delay(10); }
            for (int n = 0; n < 2000 && main.FindChildren("Hall", "", true, false).OfType<CountryHall>().Any(h => !h.Ready_); n++) { await Frames(1); await Task.Delay(5); }
            if (name.StartsWith("own")) { for (int n = 0; n < 1500 && name.StartsWith("own-start") && !CoastWork.IsReady(MatchChoice.Map); n++) { await Frames(1); await Task.Delay(10); } await Frames(40); }
            await Mouse(1900, 1060);
            await Save(name, 6);
        }
    }

    /// <summary>The first minute: the hints, the first power plant, and a place for it.</summary>
    private async Task FirstBase()
    {
        if (Wants("place"))
        {
            Open(MatchSetup.Bases(2, red: BotLevel.Easy));
            await Settle();
            _battle.Build(Type("heat-plant"));
            await Settle();
            _battle.SkipTo(330);
            await Pass(1);
            _battle.StartPlacing(Type("heat-plant"));
            Vector2 home = Home;
            Vector2 at = _battle.Camera.UnprojectPosition(new Vector3(home.X + 30, 4, home.Y - 24));
            await Mouse(at.X, at.Y);
            await Save("place");
            // What opens a locked card.
            Rect2 locked = main.Hud!.Part<BuildMenu>().Pictures[Type("foundry")];
            await Mouse(locked.GetCenter().X, locked.GetCenter().Y);
            await Pass(1);
            await Save("place-locked");
        }
    }

    /// <summary>The last command structure has fallen: the message and the button, the work, and a place for the new one.</summary>
    private async Task Rebuild()
    {
        if (!Wants("rebuild")) return;
        Open(MatchSetup.Bases(2));
        await Settle();
        _battle.SkipTo(_battle.Now.Tick);
        World world = _battle.Match.World;
        int home = world.Map.Home(0, Mover.Land), command = Mine(i => TypeName(i) == "bastion");
        world.Add(Type("drill-hall"), 0, home + 22);
        world.Add(Type("foundry"), 0, home - 22);
        _battle.Match.Players[0].Queue.Add(new Job(Type("heat-plant"), world.IdOf(command), 650, 0, JobState.Ready));
        _battle.Match.Players[0].Queue.Add(new Job(Type("tech-works"), world.IdOf(command), 400, 100));
        world.Health[command] = 1;
        world.Add(Type("halberd"), 1, home + 18 * Map.Width);
        _battle.LookFrom(Home + new Vector2(14, 6), 150, 0);
        await Mouse(960, 560);
        for (int n = 0; n < 300 && !_battle.Base!.LacksCommand; n++) await Frames(1);
        await Pass(1);
        await Save("rebuild");
        _battle.Build(Type("bastion"));
        await Settle();
        _battle.SkipTo(_battle.Now.Tick + 500);
        await Pass(1);
        await Save("rebuild-work");
        _battle.SkipTo(_battle.Now.Tick + 2 * world.Types[Type("bastion")].BuildTicks);
        await Pass(1);
        _battle.StartPlacing(Type("bastion"));
        Vector2 at = _battle.Camera.UnprojectPosition(new Vector3(Home.X, 4, Home.Y));
        await Mouse(at.X, at.Y);
        await Save("rebuild-place");
    }

    /// <summary>A base in the middle of a match, built by the computer, with a factory at work and the mouse on a unit.</summary>
    private async Task LargeBase()
    {
        if (!Wants("base") && !Wants("unit") && !Wants("structures")) return;
        Open(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Easy));
        _battle.SkipTo(8400);
        _battle.LookFrom(Home + new Vector2(14, 6), 150, 0);
        await Pass(7);
        _battle.Match.Players[Battle.Player].Money = 900;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        int hangar = Mine(i => TypeName(i) == "foundry");
        if (hangar >= 0) _battle.SelectOnly(hangar);
        _battle.OpenPage(Tab.Vehicles);
        foreach (string id in (string[])["bulwark", "mule", "bulwark"]) _battle.Build(Type(id));
        await Pass(2);
        if (Wants("base"))
        {
            Rect2 picture = menu.Pictures.GetValueOrDefault(menu.Pictures.Keys.Order().Skip(1).FirstOrDefault());
            await Mouse(picture.GetCenter().X, picture.GetCenter().Y);
            for (int n = 0; n < 10; n++) await Frames(2);
            await Save("base");
        }
        if (Wants("structures"))
        {
            _battle.Selected.Clear();
            _battle.Match.Players[Battle.Player].Money = 4200;
            _battle.OpenPage(Tab.Structures);
            await Mouse(960, 560);
            await Pass(1);
            await Save("structures");
        }
        if (!Wants("unit")) return;
        int tank = Mine(i => TypeName(i) == "bulwark");
        if (tank < 0) tank = Mine(i => !_battle.Match.World.Types[_battle.Now.Type[i]].IsBuilding);
        _battle.SelectOnly(tank);
        _battle.LookFrom(new Vector2(_battle.Now.Place[tank].X, _battle.Now.Place[tank].Z), 110, 0);
        await Settle();
        Rect2 key = main.Hud!.Part<SelectionPanel>().Buttons[Act.Retreat];
        await Mouse(key.GetCenter().X, key.GetCenter().Y);
        for (int n = 0; n < 10; n++) await Frames(2);
        await Save("unit");
        // The card of its picture: what never changes.
        Rect2 face = main.Hud!.Part<SelectionPanel>().PictureBox;
        await Mouse(face.GetCenter().X, face.GetCenter().Y);
        for (int n = 0; n < 10; n++) await Frames(2);
        await Save("unit-card");
    }

    /// <summary>What one looks at for hours: a late match by day and at night, with a large base, an army, powers, upgrades and a giant.</summary>
    private async Task LateMatch()
    {
        foreach (DayChoice day in (DayChoice[])[DayChoice.Day, DayChoice.Night])
        {
            string end = day == DayChoice.Night ? "-night" : "";
            if (!((string[])["late-base", "late-army", "late-chosen", "late-giant"]).Any(n => Wants(n + end))) continue;
            Open(MatchSetup.Teams(5, "Storm Coast", "1v1", BotLevel.Hard) with { Boons = true, Giants = true, Hour = day }); // no text
            Settings.Set(Habit.Hints, false); // they are for the first match
            _battle.SkipTo(18000);
            Match match = _battle.Match;
            World world = match.World;
            // The middle of what it built, and not where its first start place would be: places are dealt.
            int seat = Enumerable.Range(0, world.Count).First(i => world.Health[i] > 0 && world.Player[i] == 0 && world.TypeOf(i).Role == Role.Command), home = Map.CellAt(world.X[seat], world.Y[seat]);
            var middle = new Vector2(world.X[seat] / 1000f, world.Y[seat] / 1000f);
            int Count(bool buildings) => Enumerable.Range(0, world.Count).Count(i => world.Health[i] > 0 && world.Player[i] == 0 && world.TypeOf(i).IsBuilding == buildings);
            // What the computer did not build in this time is put beside its base, always in the same way.
            string[] buildings = ["heat-plant", "foundry", "drill-hall", "tech-works", "fusion-plant", "airfield", "sentinel-turret"], units = ["bulwark", "halberd", "mule", "crossing-rig"];
            Fill(true, 40, 12, 70, buildings);
            Fill(false, 60, 14, 60, units);
            Fill(false, Count(false) + 1, 24, 60, [.. world.Types.All.Where(t => t.IsGiant).Take(1).Select(t => t.Id)]);
            int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Health[i] > 0 && world.Player[i] == 0 && !world.TypeOf(i).IsBuilding)];
            for (int n = 0; n < own.Length; n++) (world.Rank[own[n]], world.Health[own[n]]) = ((byte)(n % 4), world.TypeOf(own[n]).Health * (100 - n * 37 % 70) / 100);
            match.GiveBoons(0, 60, BoonKind.Repair, BoonKind.Photo, BoonKind.Smoke, BoonKind.Rush);
            match.Players[0].Money = 9000;
            _battle.LookFrom(middle + new Vector2(14, 6), 150, 0);
            await Pass(7);
            _battle.OpenPage(Tab.Vehicles);
            foreach (string id in (string[])["bulwark", "mule", "bulwark", "bulwark"]) _battle.Build(Type(id));
            await Pass(2);
            await Mouse(960, 470);
            if (Wants("late-base" + end)) await Save("late-base" + end);
            _battle.SelectAll(Mover.Land);
            await Tap(Key.Key1);
            Snapshot seen = _battle.Now;
            _battle.SelectOnly(i => seen.Kind[i] != Mover.Fixed);
            LookAtFight(140);
            await Pass(1);
            main.Hud!.LieStill();
            await Frames(2);
            if (Wants("late-army" + end)) { GD.Print($"covered: {main.Hud!.Covered:P1}, alarms {string.Join(" ", main.Hud.Alarms.Calls)}"); await Save("late-army" + end); } // no text
            if (Wants("late-chosen" + end)) // the same army after a press on its picture
            {
                _battle.LookAtSelected();
                await Pass(1);
                main.Hud!.LieStill();
                await Frames(2);
                await Save("late-chosen" + end);
            }
            int giant = Mine(i => world.Types[_battle.Now.Type[i]].IsGiant);
            if (giant >= 0)
            {
                _battle.SelectOnly(giant);
                _battle.LookFrom(new Vector2(_battle.Now.Place[giant].X, _battle.Now.Place[giant].Z), 120, 0);
            }
            await Pass(1);
            if (Wants("late-giant" + end)) await Save("late-giant" + end);

            void Fill(bool building, int wanted, int from, int to, string[] ids)
            {
                int next = 0;
                for (int ring = from; ring < to && Count(building) < wanted; ring += building ? 6 : 3)
                    for (int turn = 0; turn < 24 && Count(building) < wanted; turn++)
                    {
                        int cell = home + (int)(ring * Mathf.Cos(turn * Mathf.Tau / 24)) + (int)(ring * Mathf.Sin(turn * Mathf.Tau / 24)) * Map.Width, type = Type(ids[next % ids.Length]);
                        if (building ? world.CanPlace(type, cell) : world.Map.CanPark(Mover.Land, cell)) { world.Add(type, 0, cell); next++; }
                    }
            }
        }
    }

    /// <summary>The commander of the enemy speaks while a base is at work and units are selected.</summary>
    private async Task Commander()
    {
        if (!Wants("commander")) return;
        Open(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Easy));
        _battle.SkipTo(8400);
        _battle.LookFrom(Home + new Vector2(14, 6), 150, 0);
        await Pass(3);
        _battle.SelectAll(null);
        await Tap(Key.Key1);
        await Mouse(960, 470);
        _battle.Speak(new TidebreakWars.Commanders.Said(1, TidebreakWars.Commanders.Commander.Lines.First(l => l.File == "e_germany_tide_bad0")));
        await Pass(1);
        await Save("commander");
        // Two enemies of one country and one of another: the sign says which of them speaks.
        GetViewport().Disable3D = true;
        _battle = main.StartMatch(new MatchSetup(3, [new(0, Country: "egypt"), new(1, BotLevel.Easy, Country: "germany"), new(2, BotLevel.Easy, Country: "usa"), new(3, BotLevel.Easy, Country: "germany")], Map: TidebreakWars.Rules.Map.PracticeEight, Mode: MatchMode.Vents), open: false);
        await Settle();
        _battle.Speak(new TidebreakWars.Commanders.Said(3, TidebreakWars.Commanders.Commander.Lines.First(l => l.File == "e_germany_free1")));
        await Pass(1);
        await Save("commander-teams");
    }

    /// <summary>The whole army in a fight for a vent, with groups and news.</summary>
    private async Task Army()
    {
        if (!Wants("army")) return;
        Open(MatchSetup.Duel(3, BotLevel.Medium, BotLevel.Medium));
        _battle.SkipTo(Tide.RisingAt - 440);
        await Settle();
        _battle.SelectAll(Mover.Land);
        await Tap(Key.Key1);
        _battle.SelectAll(Mover.Hover);
        await Tap(Key.Key2);
        _battle.SelectAll(Mover.Ship);
        await Tap(Key.Key3);
        _battle.SelectAll(null);
        await Pass(7);
        LookAtFight(165);
        await Mouse(960, 470);
        await Pass(1);
        await Save("army");
    }

    /// <summary>Flood: ships over the flats.</summary>
    private async Task Fleet()
    {
        if (!Wants("fleet")) return;
        Open(MatchSetup.Duel(5, BotLevel.Medium, BotLevel.Medium));
        _battle.SkipTo(Tide.FloodAt + 600);
        await Pass(7);
        _battle.SelectAll(Mover.Ship);
        if (_battle.Selected.Count == 0) _battle.SelectAll(Mover.Hover);
        LookAtFight(180);
        await Mouse(960, 470);
        await Pass(1);
        await Save("fleet");
    }

    /// <summary>A patrol there and back, a circle, an escort, and a plan with all of them.</summary>
    private async Task Patrol()
    {
        if (!Wants("patrol")) return;
        Open(MatchSetup.Duel(3));
        await Settle();
        Map map = _battle.Map;
        Snapshot now = _battle.Now;
        int home = map.Home(0, Mover.Land);
        Vector3 tanks = now.Place[Mine(i => now.Kind[i] == Mover.Tank)];
        // Dry places in front of the tanks, towards the enemy.
        int At(float right, float down) => Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, home)).MinBy(c => new Vector2(Map.CentreX(c) / 1000f, Map.CentreY(c) / 1000f).DistanceSquaredTo(new Vector2(tanks.X + right, tanks.Z + down)));
        int a = At(45, -22), b = At(62, 30), c = At(16, 46);
        _battle.LookFrom(new Vector2(tanks.X + 28, tanks.Z + 14), 125, 0);
        int[] army = [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Team[i] == Battle.Player && now.Kind[i] == Mover.Tank)];
        int first = _battle.CellOf(now.Place[army[0]]);
        await Pass(7); // the words of the start go away
        void Points(int[] units, params int[] cells) { _battle.SelectOnly(units.Contains<int>); _battle.SelectAll(Mover.Land); _battle.SelectOnly(units.Contains<int>); foreach (int cell in cells) _battle.Give(OrderKind.Patrol, cell, -1, true); }
        Points(army[..4], a, b);
        await Mouse(300, 700);
        await Pass(4);
        await Save("patrol-there-and-back");
        _battle.Submit(new Command(Battle.Player, OrderKind.Patrol, first, -1, army[..4], CellEnd: first, Queue: true));
        await Pass(4);
        await Save("patrol-circle");
        _battle.SelectOnly(army[^1]);
        _battle.Give(OrderKind.Escort, _battle.CellOf(_battle.Now.Place[army[0]]), army[0]);
        await Pass(9);
        await Save("patrol-escort");
        _battle.SelectOnly(army[^2]);
        await Tap(Key.Z);
        _battle.Give(OrderKind.Move, c, -1);
        Points([army[^2]], a, b);
        _battle.Give(OrderKind.Escort, _battle.CellOf(_battle.Now.Place[army[^3]]), army[^3], true);
        await Pass(2);
        await Save("patrol-planned");
    }

    /// <summary>Choosing the target of a weapon of mass destruction.</summary>
    private async Task Strike()
    {
        if (!Wants("strike")) return;
        Open(MatchSetup.Bases(2), open: true);
        Match match = _battle.Match;
        Map map = match.World.Map;
        foreach ((byte player, string id) in new (byte, string)[] { (1, "war-hangar"), (1, "fusion-plant"), (1, "radar-uplink"), (0, "foundry"), (0, "heat-plant"), (0, "heat-plant"), (0, "missile-silo") })
            for (int ring = 10, placed = -1; ring < 60 && placed < 0; ring++)
                for (int turn = 0; turn < 24 && placed < 0; turn++)
                {
                    int cell = map.Home(player, Mover.Land) + (int)(ring * Mathf.Cos(turn * Mathf.Tau / 24)) + (int)(ring * Mathf.Sin(turn * Mathf.Tau / 24)) * Map.Width;
                    if (match.World.CanPlace(Type(id), cell)) placed = match.World.Add(Type(id), player, cell);
                }
        _battle.SkipTo(Power.FirstCharge + 100);
        int to = map.Home(1, Mover.Land);
        _battle.LookFrom(new Vector2(Map.CentreX(to) / 1000f, Map.CentreY(to) / 1000f), 200, 0);
        await Pass(7);
        _battle.AimStrike(Type("missile-silo"));
        await Mouse(960, 520);
        for (int n = 0; n < 10; n++) await Frames(2);
        await Save("strike");
    }

    /// <summary>The pause screen over a battle and both results.</summary>
    private async Task Ends()
    {
        if (Wants("pause") || Wants("options") || Wants("saves-name"))
        {
            Open(MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Easy));
            _battle.SkipTo(8400);
            await Pass(7);
            main.Preview("pause");
            await Save("pause");
            if (Wants("saves-name"))
            {
                var shots = new List<byte[]>();
                foreach ((float zoom, float turn) in new[] { (150f, 0f), (110, 0.6f), (190, -0.4f) }) { LookAtFight(zoom); _battle.LookFrom(new Vector2(_battle.Focus.X, _battle.Focus.Z), zoom, turn); await Frames(2); shots.Add(await _battle.TakePicture()); }
                GD.PrintErr($"pictures of {string.Join(", ", shots.Select(s => s.Length))} bytes, {_battle.PictureCost:F1} ms");
                SampleSaves.Use(9, [.. shots]);
                main.Preview("saves-name");
                await Save("saves-name");
            }
            if (Wants("options")) { main.Preview("graphics"); await Save("options"); }
        }
        foreach ((string name, BotLevel own, BotLevel other) in ((string, BotLevel, BotLevel)[])[("victory", BotLevel.Medium, BotLevel.Easy), ("defeat", BotLevel.Easy, BotLevel.Medium)])
        {
            if (Wants(name)) await End(name, own, other);
        }
        if (!Wants("victory-best")) return;
        // Two wins came before it, one of them slower on the same shore.
        SampleRecord.Use(
            SampleRecord.Match(new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc), 1, "egypt", "germany", Map.WaddenSea, nameof(BotLevel.Easy), nameof(MatchMode.Vents), true, 521),
            SampleRecord.Match(new DateTime(2026, 12, 21, 18, 0, 0, DateTimeKind.Utc), 2, "egypt", "france", Map.WaddenSea, nameof(BotLevel.Easy), nameof(MatchMode.Vents), true, 548));
        await End("victory-best", BotLevel.Medium, BotLevel.Easy, true);
    }

    /// <summary>The end of a match against somebody who remembers: won and lost.</summary>
    private async Task Rivals()
    {
        foreach ((string name, string country, int winner) in ((string, string, int)[])[("rival-won", "egypt", 0), ("rival-lost", "north-korea", 1)])
        {
            if (!Wants(name)) continue;
            SampleRecord.Use(SampleRecord.SomeRivals());
            GetViewport().Disable3D = true;
            // A computer plays for the player until the end, so that there is a match to look back at.
            MatchSetup setup = Rivalry.Bring(MatchChoice.Rival(RivalMatch.Of(country)!, 7, "usa", BotLevel.Hard), Records.Book.Matches);
            _battle = main.StartMatch(setup with { Players = [setup.Players[0] with { Computer = BotLevel.Hard }, setup.Players[1]] });
            await Settle();
            _battle.SkipTo(15000);
            _battle.Match.Setup.Players[0] = setup.Players[0];
            await Pass(1);
            SampleRecord.Remember(_battle.Match, 1, won: winner == 0);
            typeof(Match).GetProperty("Winner")!.SetValue(_battle.Match, winner);
            for (int n = 0; n < 400 && !main.HasScreen; n++) await Frames(1);
            await Mouse(1900, 1060);
            await Frames(45); // the words come one after the other, and the world is only drawn for the picture
            await Save(name);
        }
    }

    /// <summary>A sharp battle at its beginning and later, and both ends. With --battle=ID.</summary>
    private async Task Sharp()
    {
        MissionPlan plan = MissionPlan.Find(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--battle="))?[9..]) ?? MissionPlan.Sharp[0];
        foreach ((string name, SharpWay way) in ((string, SharpWay)[])[("sharp-battle", SharpWay.Trick), ("sharp-won", SharpWay.Trick), ("sharp-one", SharpWay.Plain), ("sharp-lost", SharpWay.Nothing)])
        {
            if (!Wants(name)) continue;
            Campaign.PretendStars();
            GetViewport().Disable3D = true;
            _battle = main.StartMatch(plan.Setup(BotLevel.Medium));
            _battle.Pilot = new SharpPilot(_battle.Match, way).Think;
            if (name == "sharp-battle")
            {
                _battle.AwaitFirstOrder(true);
                await Pass(1);
                await Mouse(1900, 1060);
                await Save("sharp-begin");
                if (_battle.Frozen) _battle.Freeze();
                _battle.SkipTo(plan.Minutes * Tide.TicksPerSecond * 25);
                await Pass(1);
                await Save(name);
                // A gun that was taken: a building in a battle without bases.
                Snapshot now = _battle.Now;
                int gun = Enumerable.Range(0, now.Count).FirstOrDefault(i => now.Alive[i] && now.Player[i] == Battle.Player && _battle.Match.World.Types[now.Type[i]].IsBuilding, -1);
                if (gun < 0) continue;
                _battle.SelectOnly(gun);
                _battle.LookAtSelected();
                await Pass(1);
                await Save("sharp-gun");
                continue;
            }
            _battle.SkipTo(int.MaxValue);
            for (int n = 0; n < 200 && !main.HasScreen; n++) await Frames(1);
            await Mouse(1900, 1060);
            await Frames(45); // until the stars have come
            await Save(name, 2);
        }
    }

    /// <summary>A result with one new medal, with five and a new best, and with all at once.</summary>
    private async Task NewMedals()
    {
        if (!Wants("victory-medals")) return;
        SampleRecord.Use();
        await End("victory-medal", BotLevel.Medium, BotLevel.Easy, true);
        Best[] news = [new(BestKind.FirstWin), new(BestKind.Row, Count: 12)];
        foreach ((string name, Best[] best, string[] medals) in ((string, Best[], string[])[])[("victory-medals", news, ["two-flags", "dry-boots", "old-hands"]), ("victory-medals-five", news, ["two-flags", "sand-and-sea", "rock-in-the-surf", "against-the-current", "nothing-for-the-sea"]), ("victory-medals-all", news, [.. Medal.All.Select(m => m.Id)])])
        {
            main.PreviewResult(best, [.. medals.Select(id => Medal.Find(id)!)]);
            await Save(name, 30); // the lines run in
        }
    }

    /// <param name="counts">It counts as played by a person, so it comes into the record.</param>
    private async Task End(string name, BotLevel own, BotLevel other, bool counts = false)
    {
        Open(MatchSetup.Duel(4, own, other));
        await Settle();
        _battle.SkipTo(int.MaxValue);
        if (counts) _battle.Match.Setup.Players[Battle.Player] = _battle.Match.Setup.Players[Battle.Player] with { Computer = null };
        for (int n = 0; n < 200 && !main.HasScreen; n++) await Frames(1);
        await Mouse(1900, 1060);
        await Save(name, 30); // the lines run in
    }

    // ---- Building blocks ----

    private void Open(MatchSetup setup, bool open = false)
    {
        GetViewport().Disable3D = true; // the world is only drawn for the picture itself
        _battle = main.StartMatch(setup.With("egypt", "germany"), open);
    }

    private void LookAtFight(float zoom)
    {
        Snapshot now = _battle.Now;
        int unit = Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Team[i] == Sides.Own && now.Kind[i] != Mover.Fixed).OrderByDescending(i => (now.Aim[i] >= 0 ? 1000 : 0) + Enumerable.Range(0, now.Count).Count(o => now.Alive[o] && now.Place[o].DistanceSquaredTo(now.Place[i]) < 1600)).First();
        _battle.LookFrom(new Vector2(now.Place[unit].X, now.Place[unit].Z), zoom, 0);
    }

    private Vector2 Home { get { int home = _battle.Match.World.Map.Home(0, Mover.Land); return new(Map.CentreX(home) / 1000f, Map.CentreY(home) / 1000f); } }
    private int Mine(Func<int, bool> wanted) => Enumerable.Range(0, _battle.Now.Count).Where(i => _battle.Now.Alive[i] && _battle.Now.Team[i] == Sides.Own && wanted(i)).DefaultIfEmpty(-1).First();
    private string TypeName(int i) => _battle.Match.World.Types[_battle.Now.Type[i]].Id;
    private int Type(string id) => _battle.Match.World.Types.Find(id);
    private Task Settle() => Frames(4);
    /// <summary>Lets the match run, so that the words of the start are gone and the news of the moment have come.</summary>
    private Task Pass(int seconds) => Frames(seconds * 15);
    private async Task Frames(int count) { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    private async Task Tap(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, CtrlPressed = true });
        await Frames(1);
    }

    private async Task Mouse(float x, float y)
    {
        Vector2 at = GetViewport().GetScreenTransform() * new Vector2(x, y);
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Frames(2);
    }

    private async Task Save(string name, int frames = 3)
    {
        GetViewport().Disable3D = false;
        await Frames(frames);
        using Image picture = Hdr.Plain(GetViewport().GetTexture().GetImage());
        picture.SavePng($"{folder}/{name}.png");
        GD.PrintErr($"{Time.GetTicksMsec() / 1000f:F0} s {name}");
        GetViewport().Disable3D = true;
    }
}
