using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=players: the choice before a match of several players, all by mouse, up to the match itself.
public partial class SelfTest
{
    private async Task CheckPlayers()
    {
        async Task Hit(string name)
        {
            await Click(Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(3);
        }
        async Task About(int computer, string choice) { await Hit($"Country{computer}"); await Hit(choice); await Tap(Key.Escape); await Frames(3); }
        Task Level(int computer, string level) => About(computer, $"Level{level}");
        Task Team(int computer, int team) => About(computer, $"Team{team}");
        async Task<bool> There(int computer, string choice) { await Hit($"Country{computer}"); bool there = Find<Button>(main).Any(b => b.Name == choice && b.IsVisibleInTree()); await Tap(Key.Escape); await Frames(3); return there; }
        string Teams(MatchSetup of) => string.Join(" ", of.Players.Select(p => $"{p.Side}{(p.Computer == null ? "P" : $"{p.Computer}"[..1])}"));
        await CheckMaps();
        // The words of a player stand in the same columns with one enemy and with seven, on a high band and on a low one.
        string map = MatchChoice.Map;
        var columns = new HashSet<SidesScreen.Form>();
        foreach (string teams in (string[])["Usual1", "Usual011", "Usual0001111", "Usual1111111"])
        {
            MatchChoice.SetMap(MatchChoice.Open.First(m => m.Starts.Length == 8).Title);
            MatchChoice.Arrange([.. teams[5..].Select(t => t - '0')]);
            main.ShowStart();
            await Frames(4);
            foreach (SidesScreen.Band band in Find<SidesScreen.Band>(main).Where(b => b.IsVisibleInTree())) columns.Add(band.Columns with { Foes = false });
        }
        Check("flag, disc, name and level stand in the same columns at every size of the teams", columns.Count == 1, string.Join(", ", columns));
        MatchChoice.Arrange([1]);
        MatchChoice.SetMap(map);
        main.ShowStart();
        await Frames(4);
        MatchSetup duel = MatchChoice.Setup(7);
        Check("nobody has to know of it: the first choice is one computer", !MatchChoice.Many && duel.Players.Length == 2 && MatchChoice.Line == "1 against 1");

        // A map with two sides: up to two bases on each.
        Check("a map with two sides has four places, and begins with one computer", MatchChoice.Room == 4 && Find<Button>(main).Count(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("Country")) == 1 && Find<Button>(main).Any(b => b.Name == "AddComputer" && b.IsVisibleInTree()) && Fits() && Inside());
        Shoot("players-two-sides");
        Check("the last enemy cannot be sent away", !await There(1, "Away"));
        await Hit("AddComputer");
        await Level(2, "Hard");
        await Team(2, 1);
        await HitIn("Country1", "Away");
        await Tap(Key.Escape);
        await Frames(3);
        Check("nor when only a friend would be left", Teams(MatchChoice.Setup(7)) == "0P 1E 0H" && Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l) == "Somebody has to play against you"), Teams(MatchChoice.Setup(7)));
        Check("a computer can be a friend", Teams(MatchChoice.Setup(7)) == "0P 1E 0H", Teams(MatchChoice.Setup(7)));
        await Hit("AddComputer");
        await Level(3, "Medium");
        Check("two bases on each side", Teams(MatchChoice.Setup(7)) == "0P 1E 0H 1M", Teams(MatchChoice.Setup(7)));
        await Team(1, 1);
        Check("a third one does not fit beside you, so one friend changes sides", Teams(MatchChoice.Setup(7)) == "0P 0E 1H 1M", Teams(MatchChoice.Setup(7)));
        await Team(3, 1);
        Check("who is sent to a full side gets there, and the window says who had to go", Teams(MatchChoice.Setup(7)) == "0P 1E 1H 0M" && Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).StartsWith("Computer 1 plays against you now")), Teams(MatchChoice.Setup(7)));
        await Press("You against two");
        await HitIn("Country1", "Away");
        MatchSetup lone = MatchChoice.Setup(7);
        Check("one enemy in another place is a match of two like any other", !MatchChoice.Many && MatchChoice.Level == BotLevel.Hard && lone.Players.Length == 2 && lone.Players[1].Computer == BotLevel.Hard);
        await Hit("AddComputer");
        await Level(1, "Easy");
        await Press("2 against 2");
        await Press("You against two");
        await Hit("AddComputer");
        Check("a new one takes the room that is left, and the window says so", Teams(MatchChoice.Setup(7)) == "0P 1E 1H 0E" && Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).StartsWith("Computer 3 plays for you now")), Teams(MatchChoice.Setup(7)));
        await Press("You against two");
        Check("a press on a usual match sets all places", Teams(MatchChoice.Setup(7)) == "0P 1E 1H" && MatchChoice.Line == "You against all 2", Teams(MatchChoice.Setup(7)));
        await Press("One against one");
        Check("back to one computer it is the same match as before", !MatchChoice.Many && MatchChoice.Setup(7) is var again && again with { Players = duel.Players } == duel && again.Players.SequenceEqual(duel.Players));

        // Every coast is seen as a whole, at every size of the letters.
        var frames = new HashSet<(int, Rect2)>();
        foreach (string coast in (string[])[.. MatchChoice.Maps.Select(m => m.Title), "New Coast 1.24"])
            foreach (int size in (int[])[4, 2])
            {
                Video.Set(Setting.InterfaceSize, size);
                MatchChoice.SetMap(coast);
                main.ShowStart();
                await Done(() => CoastWork.IsReady(MatchChoice.Map));
                await Frames(4);
                Check($"{coast} is seen as a whole, size {size}", Find<SetupScreen>(main).Single().WholeCoast);
                frames.Add((size, Find<SetupScreen>(main).Single().CoastFrame));
                Shoot($"shore-{coast.Replace(' ', '-')}-{size}");
            }
        Check("every coast has the same frame", frames.Count == 2, string.Join(", ", frames));

        // The map for eight.
        MatchChoice.SetMap(MatchChoice.Open.First(m => m.Starts.Length == 8).Title);
        main.ShowStart();
        await Frames(4);
        Shoot("players-duel-on-eight");
        await Press("All against all");
        await Frames(2);
        MatchSetup all = MatchChoice.Setup(7);
        Check("eight teams, each with another country", all.Players.Select(p => p.Side).Distinct().Count() == 8 && all.Players.Select(p => p.Country).Distinct().Count() == 8, Teams(all));
        Shoot("players-everybody");
        await Press("4 against 4");
        await Frames(2);
        Check("4 against 4 gives you three friends", Teams(MatchChoice.Setup(7)).Count(c => c == '0') == 4 && MatchChoice.Line == "4 against 4");
        await HitIn("Country7", "Away");
        await Level(4, "Admiral");
        await Team(5, 3); // the first that nobody has yet
        await Hit("Country2");
        Check("the countries stand in the panel of the computer", Fits() && Inside() && Find<SetupScreen>(main).Single().KeyOf(MatchChoice.Any).IsVisibleInTree());
        await Click(Find<SetupScreen>(main).Single().KeyOf("china").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        Check("the panel stays open", Find<SetupScreen>(main).Single().KeyOf("china").IsVisibleInTree());
        await Click(Find<Button>(main).Single(b => b.Name == "Country3" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(6);
        Check("and a press on another band goes over to that one", Find<SidesScreen.Band>(main).Where(b => b.Open).Select(b => $"{b.Name}").SequenceEqual(["Country3"]));
        // What lies beside it is one press away: the rules, a field, and the field with its list open.
        await Hit("Rules");
        Check("with a panel open one press opens the rules", Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Name == "RuleKindField"));
        await Press("Done");
        await Frames(3);
        await Hit("Country3");
        await Hit("LevelOfAll");
        Check("or a list", Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Name == "AllHard"));
        await Hit("LevelOfAll");
        Check("a press on its own field only closes it", !Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Name == "AllHard"));
        await Hit("Country3");
        await Tap(Key.Escape);
        await Frames(3);
        Check("Esc closes the panel", Find<Button>(main).Any(b => b.Name == "TeamForm" && b.IsVisibleInTree()) && MatchChoice.Seats[3].Level == BotLevel.Admiral);
        MatchSetup own = MatchChoice.Setup(7);
        Check("each place has what was chosen", own.Players.Length == 7 && own.Players[2].Country == "china" && own.Players[4].Computer == BotLevel.Admiral && Teams(own) == "0P 0E 0E 0E 1A 2E 1E", Teams(own));
        // With an ally the coast between the two sides is there to draw on.
        ChalkBoard chalk = Find<ChalkBoard>(main).Single(b => b.IsVisibleInTree());
        Vector2 OnCoast(float x, float y) => chalk.GetGlobalRect().Position + chalk.Size * new Vector2(x, y);
        await Stroke(OnCoast(0.35f, 0.5f), OnCoast(0.55f, 0.62f));
        Check("a plan can be drawn on the coast", await SoonIs(() => EarlyPlan.Mine.Count == 1, 10), $"{EarlyPlan.Mine.Count}");
        Shoot("players-mixed");
        Button(Window(OnCoast(0.5f, 0.5f)), MouseButton.Right, true);
        await Frames(2);
        Button(Window(OnCoast(0.5f, 0.5f)), MouseButton.Right, false);
        Check("and the right button takes it back", await SoonIs(() => EarlyPlan.Mine.Count == 0, 10), $"{EarlyPlan.Mine.Count}");
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            Shoot($"players-size-{size}");
            Check($"the places fit, size {size}", Fits() && Inside() && Find<Button>(main).Count(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("Country")) == 6);
            Check($"and so does the set-up, size {size}", Fits() && Inside() && Find<SetupScreen>(main).Single().OpponentAbout == "4 against 2 against 1");
            await Hit("Coast");
            Check($"every map can be read in the window of the maps, size {size}", Find<SetupScreen>(main).Single().MapNamesFit && Fits() && Inside());
            await Tap(Key.Escape);
            await Frames(3);
            // Everything in the rules changed: START stays where it is.
            Rect2 go = Find<Button>(main).Single(b => b.Name == "Go" && b.IsVisibleInTree()).GetGlobalRect();
            (SeaSpeed sea, WeatherChoice weather, DayChoice day) = (MatchChoice.Sea, MatchChoice.Weather, MatchChoice.Day);
            Change(SeaSpeed.HighWater, WeatherChoice.Often, DayChoice.Changing, true);
            main.ShowStart();
            await Frames(5);
            Shoot($"players-rules-size-{size}");
            Check($"many changed rules do not push START away, size {size}", Fits() && Inside() && Find<Button>(main).Single(b => b.Name == "Go" && b.IsVisibleInTree()).GetGlobalRect().IsEqualApprox(go));
            Change(sea, weather, day, false);
            main.ShowStart();
            await Frames(5);
        }
        static void Change(SeaSpeed sea, WeatherChoice weather, DayChoice day, bool on)
        {
            MatchChoice.SetSea(sea);
            MatchChoice.SetWeather(weather);
            MatchChoice.SetDay(day);
            MatchChoice.SetMapKnown(on);
            MatchChoice.SetUnlimitedMoney(on);
            MatchChoice.SetWeapons(on ? MassWeapons.None : MassWeapons.All);
            MatchChoice.SetBoons(!on);
            MatchChoice.SetGiants(!on);
            MatchChoice.SetPlaces(!on);
        }

        var kept = new ConfigFile();
        kept.Load("user://match.cfg");
        Check("the places are remembered", kept.GetValue("match", "many").AsBool() && kept.GetValue("match", "players").AsString() == "Easy:germany:0,Easy:china:0,Easy:any:0,Admiral:any:1,Easy:any:2,Easy:any:1,Closed:any:1", kept.GetValue("match", "players").AsString());
        MatchChoice.SetMap(Map.WaddenSea);
        Check("a smaller map takes the first places", Teams(MatchChoice.Setup(7)) == "0P 0E 1E 1E", Teams(MatchChoice.Setup(7)));
        MatchChoice.SetMap(Map.PracticeEight);
        Check("and the large one has all of them again", Teams(MatchChoice.Setup(7)) == Teams(own));
        BotLevel?[] before = [.. own.Players.Select(p => p.Computer)];
        MatchChoice.Raise(1);
        Check("after a win each enemy is one level better, and friends stay as they are", MatchChoice.Setup(7).Players.Select((p, n) => p.Side == 0 || before[n] == BotLevel.Admiral ? p.Computer == before[n] : p.Computer == before[n] + 1).All(right => right));
        await Press("Hard");
        Check("a level in the set-up is for all computers", MatchChoice.Setup(7).Players.All(p => p.Computer is null or BotLevel.Hard));
        main.ShowHome();
        await Frames(3);
        Check("the first screen says how many play", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).EndsWith("7 players")) && Fits());
        await Press("PLAY");
        await Frames(3);

        // And now the match.
        await Press("Four teams of 2");
        await Frames(2);
        // With the list of the countries open one press is enough.
        await Hit("OwnCountry");
        await Press("START");
        await Frames(2);
        Check("one press on START begins the match, also with a list open", !Find<SetupScreen>(main).Any(s => s.IsVisibleInTree() && !s.IsQueuedForDeletion()));
        Shoot("players-loading");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        await Frames(4);
        World world = battle.Match.World;
        Check("the match starts as it was chosen", !main.HasScreen && battle.Match.Players.Length == 8 && world.Sides == 4 && Sides.Count == 4 && Sides.HasAllies && battle.Match.Setup.Map == Map.PracticeEight && battle.Match.HasBases, Teams(battle.Match.Setup));
        int friend = Enumerable.Range(1, 7).First(p => world.SideOf(p) == battle.Side), apart = Math.Abs(world.StartOf(friend) - world.StartOf(Battle.Player));
        Check("the friend starts beside you, and you see him", apart is 1 or 7 && Enumerable.Range(0, battle.Now.Count).Any(i => battle.Now.Alive[i] && world.Player[i] == friend));
        Shoot("players-match");
        MatchChoice.SetMap(Map.WaddenSea);
        MatchChoice.SetEnemy(MatchChoice.Any);
    }
}
