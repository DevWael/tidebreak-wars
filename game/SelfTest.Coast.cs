using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=coast: a new coast in the set-up by mouse and keys, its name in every language, a match on it that is started while it is drawn, a save, a replay, and what stays of it.
public partial class SelfTest
{
    private async Task CheckCoast()
    {
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        Button Named(string name) => Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree());
        LineEdit Number() => Find<LineEdit>(main).Single(f => f.Name == "CoastNumber");
        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Equals(text, StringComparison.OrdinalIgnoreCase));
        Task Hit(Control on) => Click(on.GetGlobalRect().GetCenter(), MouseButton.Left);
        // A coast takes seconds. No picture may wait for it, so the longest of them is watched meanwhile.
        async Task<double> Drawn()
        {
            double longest = 0;
            ulong last = Time.GetTicksUsec(), end = Time.GetTicksMsec() + 90_000;
            while (!CoastWork.IsReady(MatchChoice.Map) && Time.GetTicksMsec() < end)
            {
                await Frames(1);
                ulong now = Time.GetTicksUsec();
                (longest, last) = (Math.Max(longest, (now - last) / 1000.0), now);
            }
            await Frames(3);
            return longest;
        }
        async Task Write(string text)
        {
            await Hit(Number());
            await Tap(Key.A, ctrl: true);
            foreach (char letter in text)
            {
                Input.ParseInputEvent(new InputEventKey { Unicode = letter, Keycode = (Key)letter, PhysicalKeycode = (Key)letter, Pressed = true });
                await Frames(1);
                Input.ParseInputEvent(new InputEventKey { Keycode = (Key)letter, PhysicalKeycode = (Key)letter, Pressed = false });
            }
            await Frames(1);
        }

        SampleRecord.Use();
        SampleSaves.Use(0);
        Settings.Set(Habit.PlainSides, false);

        // ---- The set-up ----

        MatchChoice.SetMap("Storm Coast");
        main.ShowStart();
        await Frames(4);
        await Hit(Named("Coast"));
        Check("a map made by hand has no number", !Number().IsVisibleInTree() && !MatchChoice.OnCoast);
        await Hit(Named("NewCoast"));
        Check("one press takes a new coast, and at once its name and its number are there", MatchChoice.OnCoast && Number().Text == $"{MatchChoice.CoastNumber}" && Says(CoastName.Of(MatchChoice.CoastNumber)) && Fits() && Inside());
        Check("while it is drawn its sign moves, and no start place is shown", Find<CoastSign>(main).Any(s => s.IsVisibleInTree()) && !Find<Button>(main).Any(b => b.Name == "Start1" && b.IsVisibleInTree()));
        Shoot("coast-drawing");
        for (int n = 0; n < 4; n++) await Hit(Named("AnotherCoast"));
        int last = MatchChoice.CoastNumber;
        double longest = await Drawn();
        Check("the last of many presses counts, and the menu goes on meanwhile", MatchChoice.CoastNumber == last && Number().Text == $"{last}" && CoastWork.IsReady(MatchChoice.Map) && longest < 1000, $"{last}, {longest:F0} ms");
        await Write("24");
        await Tap(Key.Enter);
        await Drawn();
        Check("a number that is typed in brings its coast", MatchChoice.Map == "New Coast 1.24" && Says(CoastName.Of(24)) && MatchChoice.Teams == 4, MatchChoice.Map);
        Check("the window has the coast large too", Number().Text == "24" && !Find<CoastSign>(main).Any(s => s.IsVisibleInTree()) && Fits() && Inside());
        await Tap(Key.Escape); // out of the number
        await Tap(Key.Escape);
        await Frames(3);
        Check("its places can be chosen", !Find<CoastSign>(main).Any(s => s.IsVisibleInTree()) && Find<Button>(main).Count(b => b.Name.ToString().StartsWith("Start") && b.IsVisibleInTree()) == 4 && Fits() && Inside());
        await Hit(Named("Start3"));
        Check("one press chooses one", MatchChoice.Start == 2);
        Shoot("coast-setup");
        await Hit(Named("Coast"));
        await Write("12x0");
        await Tap(Key.Escape);
        Check("only digits come in, and Esc brings the number back", Number().Text == "24" && MatchChoice.CoastNumber == 24 && Find<SetupScreen>(main).Any(), Number().Text);
        await Write("0");
        await Tap(Key.Enter);
        Check("what is no number changes nothing", Number().Text == "24" && MatchChoice.CoastNumber == 24);
        MatchChoice.SetMap("Salt Coast");
        MatchChoice.LoadAgain();
        Check("another map keeps the number for later, also when the game was closed", MatchChoice.Map == "Salt Coast" && MatchChoice.CoastNumber == 24);
        MatchChoice.ChooseCoast();
        MatchChoice.LoadAgain();
        Check("and the coast is remembered", MatchChoice.Map == "New Coast 1.24" && MatchChoice.Start == 2);

        main.ShowStart();
        await Frames(3);
        await Drawn();
        string Focus() => GetViewport().GuiGetFocusOwner()?.Name.ToString() ?? "";
        await Tap(Key.Right); // the first arrow finds a button
        await Hit(Named("Coast"));
        await Tap(Key.Right);
        Named("NewCoast").GrabFocus();
        var way = new List<string>();
        foreach (Key key in (Key[])[Key.Up, Key.Left, Key.Down, Key.Up]) { await Tap(key); way.Add(Focus()); }
        await Tap(Key.Enter);
        await Frames(2);
        Check("the arrows go from the maps to the number and to the button, and Enter draws another one", way.Contains("CoastNumber") && Focus() == "AnotherCoast" && MatchChoice.CoastNumber != 24, $"{string.Join(", ", way)}, {Focus()}, {MatchChoice.CoastNumber}");
        MatchChoice.SetCoast(24);

        // ---- At a table with friends ----

        main.ShowTogether();
        await Frames(3);
        string table = MatchChoice.Map;
        main.ShowHome();
        await Frames(3);
        Check("a match together is on the coast that was chosen", table == "New Coast 1.24" && MatchChoice.Map == "New Coast 1.24", $"{table}, {MatchChoice.Map}");

        // ---- Room for everybody ----

        MatchChoice.SetMap("Storm Coast");
        MatchChoice.Arrange(1, 2, 3, 4, 5, 6, 7);
        MatchChoice.ChooseCoast();
        Check("eight players get a coast with room for eight, right beside the number", MatchChoice.CoastNumber == 25 && MatchChoice.Seats.Count(s => s.Level != null) == 7, $"{MatchChoice.CoastNumber}");
        MatchChoice.DrawCoast();
        Check("and every other one has it too", MatchChoice.Teams == 8, MatchChoice.Map);
        Check("eight who play for themselves get a ring", NewCoast.Coast.IsRing(MatchChoice.CoastNumber), MatchChoice.Map);
        MatchChoice.Arrange(0, 0, 0, 1, 1, 1, 1);
        Check("a ring stays when teams are made", NewCoast.Coast.IsRing(MatchChoice.CoastNumber), MatchChoice.Map);
        for (int n = 0; n < 40 && NewCoast.Coast.IsRing(MatchChoice.CoastNumber); n++) MatchChoice.DrawCoast();
        bool row = !NewCoast.Coast.IsRing(MatchChoice.CoastNumber) && MatchChoice.Teams == 8;
        MatchChoice.Arrange(1, 2, 3, 4, 5, 6, 7);
        Check("two teams of four can get a long coast, and it gives way to a ring when the teams go", row && NewCoast.Coast.IsRing(MatchChoice.CoastNumber) && MatchChoice.Teams == 8, MatchChoice.Map);
        MatchChoice.SetCoast(35);
        MatchChoice.Arrange(0, 0, 0, 1, 1, 1, 1);
        MatchChoice.Arrange(1, 2, 3, 4, 5, 6, 7);
        MatchChoice.LoadAgain();
        MatchChoice.ChooseCoast();
        Check("but whoever typed a number in keeps its coast, also when the game was closed", MatchChoice.CoastNumber == 35, MatchChoice.Map);
        MatchChoice.Arrange(1);
        MatchChoice.SetStart(0, null);
        foreach (int number in (int[])[24, 25])
        {
            MatchChoice.SetCoast(number);
            int places = MatchChoice.Teams;
            MatchSetup[] many = [.. Enumerable.Range(1, 200).Select(n => MatchChoice.Setup((ulong)n))];
            Check($"two start beside each other on {places} places, on every pair of them", many.All(m => CoastStarts.AreNear(places, m.Players[0].Start!.Value, m.Players[1].Start!.Value)) && many.Select(m => m.Players[0].Start).Distinct().Count() == places);
            MatchChoice.Arrange(0, 1, 1);
            many = [.. Enumerable.Range(1, 50).Select(n => MatchChoice.Setup((ulong)n))];
            Check($"and two against two in a row on {places}, allies on one shore", many.All(m => m.Players.Select(p => p.Start).Distinct().Count() == 4 && m.Players[0].Start / 2 == m.Players[1].Start / 2 && m.Players[2].Start / 2 == m.Players[3].Start / 2));
            MatchChoice.Arrange(1);
        }

        // ---- Its name ----

        string here = Language.Now.Id;
        foreach (Language.Tongue tongue in Language.All)
        {
            Language.Use(tongue);
            string every = string.Concat(Enumerable.Range(1, CoastName.Count).Select(n => CoastName.Of(n, tongue.Id)).SelectMany(n => n).Distinct());
            string strange = string.Concat(every.Where(c => !Look.Title.HasChar(c) && !Look.Title.Fallbacks.Any(f => f.HasChar(c)) || !Look.Letters.HasChar(c) && !Look.Letters.Fallbacks.Any(f => f.HasChar(c))));
            Check($"{tongue.English} has every letter of the names, and shows no title", strange == "" && Shown("New Coast 1.24") == CoastName.Of(24, tongue.Id) && Shown("New Coast 0.7") == CoastName.Of(7, tongue.Id) && MapName.Full("New Coast 1.24") == CoastName.Of(24, tongue.Id) + " 24", strange);
        }
        Language.Use(Language.Find(here)!);

        // ---- A match that is started while its coast is drawn ----

        MatchChoice.SetCoast(24);
        main.ShowStart();
        await Frames(3);
        await Hit(Named("Coast"));
        await Write("34"); // four places, not drawn yet
        await Press("Done");
        await Frames(2);
        await Press("START");
        await Frames(3);
        Check("START works while the coast is drawn", main.HasScreen && Find<LoadingScreen>(main).Any() && MatchChoice.CoastNumber == 34, MatchChoice.Map);
        Shoot("coast-loading");
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        Battle battle = Running()!;
        Check("the match is on that coast", battle.Match.Setup.Map == "New Coast 1.34" && battle.Match.World.Map.Plan.Starts.Length == 4);
        await Until(() => battle.Now.Tick > 60, 600);
        Shoot("coast-match");
        Saves.Shelf.Save(new SaveHead { Name = "Old", Kind = SaveKind.Named, Match = "old", Map = "New Coast 0.34", Mode = "Bases", Tick = 900, Players = [new(0, "egypt"), new(1, "usa", "Easy")] }, [], [1], [1]);
        await Tap(Key.S, ctrl: true);
        await Done(() => Saves.Shelf.QuickSave() != null);
        await Saves.Written;
        SaveEntry quick = Saves.Shelf.QuickSave()!;
        int later = quick.Head!.Tick + 1500;
        battle.SkipTo(later);
        ulong print = battle.Match.Fingerprint();
        string file = Path.Combine(SampleSaves.Folder, quick.File);
        Check("a save has the title and not the land", quick.Head.Map == "New Coast 1.34" && new FileInfo(file).Length < 3_000_000, $"{new FileInfo(file).Length:N0} bytes");
        await Tap(Key.F9);
        Battle old = battle;
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        battle = Running()!;
        bool back = battle.Now.Tick < later;
        battle.SkipTo(later);
        Check("a loaded match goes on in the same way", back && battle.Match.World.Tick == later && battle.Match.Fingerprint() == print, $"{battle.Match.World.Tick}");
        await Tap(Key.Escape);
        await Frames(3);
        Check("the pause screen has its name", Says(CoastName.Of(34)) && !Find<Label>(main).Any(l => Plain(l).Contains("New Coast", StringComparison.OrdinalIgnoreCase)));
        await Press("Load");
        await Frames(4);
        SavesScreen page = Find<SavesScreen>(main).Single();
        page.Choose(Array.FindIndex(Saves.Shelf.List(), s => s.Head?.Name == "Old"));
        await Frames(3);
        Check("a save on a coast of another version says so and cannot be loaded", page.Chosen is { Trouble: SaveTrouble.OtherVersion } && FindButton(page, "Load") is { Disabled: true } && Says($"{CoastName.Of(34)} 34"), $"{page.Chosen?.Trouble}, Load off: {FindButton(page, "Load")?.Disabled}, names the coast: {Says($"{CoastName.Of(34)} 34")}");
        Shoot("coast-saves");
        await Tap(Key.Escape);
        await Frames(2);
        await Leave();
        await Replays.Written;

        // ---- What stays of it ----

        await Press("REPLAYS");
        await Frames(3);
        ReplayEntry? tape = Find<ReplaysScreen>(main).Single().Chosen;
        Check("the replay is in the list with its name and number", tape is { Trouble: SaveTrouble.None, Head.Map: "New Coast 1.34" } && Says($"{CoastName.Of(34)} 34"), $"{tape?.Trouble} {tape?.Head?.Map}");
        await Done(() => Find<MapPicture>(main).Any(p => p.Texture != null));
        await Frames(2);
        Shoot("coast-replays");
        old = battle;
        await Press("Watch");
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        battle = Running()!;
        await Until(() => battle.Now.Tick > 100, 600);
        Check("and it can be watched", battle.Replay != null && battle.Match.Setup.Map == "New Coast 1.34");
        main.ShowHome();
        await Frames(3);

        DateTime day = new(2027, 2, 1, 18, 0, 0, DateTimeKind.Utc);
        SampleRecord.Use([.. new[] { "New Coast 1.7", "New Coast 1.8", "New Coast 0.9", "Storm Coast" }.Select((map, n) => SampleRecord.Match(day.AddDays(n), (ulong)n + 1, "egypt", "germany", map, nameof(BotLevel.Easy), nameof(MatchMode.Bases), true, 900 + n))]);
        Check("in the record all coasts are one map", Records.Book.Tally.Maps.Count == 2 && Records.Book.Tally.Maps[PlayedMatch.NewCoast].Matches == 3);
        main.ShowRecord();
        await Frames(3);
        await Press("Coasts");
        await Frames(4);
        Check("its page says so", Says("New coast") && !Find<Label>(main).Any(l => Plain(l).Contains("New Coast 1")));
        Shoot("coast-record");

        // ---- A day on a coast ----

        Daily[] year = [.. Enumerable.Range(0, 400).Select(n => Daily.Of(Daily.First.AddDays(n)))];
        Check("every fifth day from January 9, 2027 is on a coast, and none before", year.All(d => MapFile.IsGone(d.Setup.Map) == false && (NewCoast.Coast.NumberOf(d.Setup.Map) != null) == (d.Date >= Daily.FirstCoast && (d.Date.DayNumber - Daily.FirstCoast.DayNumber) % 5 == 0)) && year.Where(d => NewCoast.Coast.IsTitle(d.Setup.Map)).Select(d => d.Setup.Map).Distinct().Count() > 70);
        SampleRecord.Use();
        Daily.Pretended = Daily.FirstCoast;
        main.ShowHome();
        await Frames(4);
        Check("the first screen does not wait for the picture of the day", FindButton(main, "DAILY CHALLENGE") != null && Fits() && Inside());
        main.ShowDays(Daily.Today);
        await Done(() => Find<MapPicture>(main).All(p => p.Texture != null));
        await Frames(2);
        Shoot("coast-daily");
        Daily.Pretended = null;
        MatchChoice.SetMap(MatchChoice.FirstMap);
        main.ShowHome();
        await Frames(2);
    }
}
