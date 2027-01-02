using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=evening: an evening of three. Two matches with the score between them, somebody who comes late and gets the army of a computer,
// a tournament in which this player has to wait and watches, and the goodbye. The others are sessions in this program: see SelfTest.Friends.cs.
public partial class SelfTest
{
    private async Task CheckEvening()
    {
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
        async Task<bool> Soon(Func<bool> done, int seconds = 25)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
            return done();
        }
        Mate Sit(string name, string country, Session at, Passport? passport = null)
        {
            var mate = new Mate(FarDoor.Visit(at, passport ?? Passport.New(name, country)));
            AddChild(mate);
            return mate;
        }
        async Task<Battle> Begins()
        {
            await Soon(() => main.BattleTogether is { Now.Tick: > 5 }, 90);
            HideWorld(main.BattleTogether!);
            return main.BattleTogether!;
        }
        // A race for vents is over as soon as somebody has the points.
        async Task Wins(Battle battle, int side)
        {
            battle.Match.Points[side] = battle.Match.PointsToWin * Tide.TicksPerSecond;
            await Soon(() => main.ScreenNow is ResultScreen, 40);
            await Frames(4);
        }

        Evenings.Clear();
        Main.Curtains = false;
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowTogether();
        await Frames(4);
        await Hit("OpenMatch");
        await Soon(() => Seen("Go") != null);
        Session host = ((TogetherScreen)main.ScreenNow!).Session!;
        Passport samis = Passport.New("Sami", "germany");
        Mate sami = Sit("Sami", "germany", host, samis);
        await Soon(() => !Seen("Go")!.Disabled);
        await Frames(6);
        await HitKind("KindHarbour");
        Check("king of the harbour with one press", await Soon(() => sami.Session.Table!.Frame is { Harbour: true, Mode: MatchMode.Bases }) && await Soon(() => KindNow == "King of the harbour"));
        await HitKind("KindVents");
        Check("and a race for vents with another one", await Soon(() => sami.Session.Table!.Frame is { Harbour: false, Mode: MatchMode.Vents }) && !Find<SidesScreen.Band>(main).Any(k => !k.IsQueuedForDeletion() && k.Won?.Invoke().Number != null));
        sami.Session.Wish(sami.Session.Table!.Chairs[1] with { Ready = true });
        await Soon(() => !Seen("Go")!.Disabled);
        await Hit("Go");

        // ---- The first match, and the score ----
        Battle battle = await Begins();
        await Wins(battle, 0);
        Check("the match is in the evening at once", host.Evening is { Games.Length: 1 } && host.Evening.CupsOf(Identity.Passport.Print) == 1);
        // Sami is quicker, and nobody is pulled away by that.
        bool Reads() => main.ScreenNow is ResultScreen;
        Check("nobody waits yet", Seen("ToTable") is { } rests && !Find<Label>(rests).Any(l => l.Visible && l.Text != ""));
        sami.Session.Again();
        Check("who reads his result stays there, and his key says who waits", await Soon(() => host is { Stage: Phase.Table, IsAway: true } && Seen("ToTable") is { } key && Find<Label>(key).Any(l => l.Visible && Plain(l) == "Waiting: Sami")) && Reads());
        await Frames(20);
        Shoot("evening-waits");
        Check("and nothing begins without him", Reads() && Fits() && Inside() && sami.Session.Table!.Missing == "away" && !host.Start(1));
        await Press("To the table");
        Check("one press, and all are at the table with the score", await Soon(() => main.ScreenNow is TogetherScreen && Find<SidesScreen.Band>(main).Any(k => !k.IsQueuedForDeletion() && k.Won?.Invoke().Number == 1)) && Find<SidesScreen.Band>(main).Any(k => !k.IsQueuedForDeletion() && k.Won?.Invoke().Number == 0));
        await Frames(40);
        async Task<bool> Mixes() { await Hit("TeamForm"); bool there = Seen("NextTeams") != null; await Tap(Key.Escape); await Frames(2); return there; }
        Check("two have no teams to mix", !await Mixes());
        Check("everybody is ready, and the key says what comes", Seen("Go") is { Disabled: false, Text: "REVENGE" } && Seen("NextSides") != null && Fits() && Inside(), Seen("Go")!.Text);
        Shoot("evening-table");
        await Hit("Coast");
        Check("another coast can be had with one press in the window of the coasts", Seen("AnotherCoast") != null && Fits() && Inside());
        await Tap(Key.Escape);
        await Frames(4);
        int[] before = host.Last!.Value.Starts;
        await Hit("NextSides");
        battle = await Begins();
        Check("the sides are changed with one press", battle.Match.World.StartOf(0) == before[1] && battle.Match.World.StartOf(1) == before[0], $"{string.Join(",", before)} and {battle.Match.World.StartOf(0)}, {battle.Match.World.StartOf(1)}");

        // ---- Somebody comes late ----
        Mate lena = Sit("Lena", "france", host);
        Check("who comes late watches", await Soon(() => lena.Session is { Watches: true, Stage: Phase.Playing }) && host.Persons.Count == 2);
        Check("both are there before it ends", await Soon(() => host.Persons.All(p => p.Presence != Presence.Led), 30), string.Join(", ", host.Persons.Select(p => $"{p.Name} {p.Presence}"))); // whom a computer leads does not win
        // This time the one at the screen gives up.
        sami.Reads = true;
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("GiveUp");
        Check("it asks before somebody gives up", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).Equals("You lose this match", StringComparison.OrdinalIgnoreCase)) && Fits() && Inside());
        Shoot("evening-giveup");
        await Hit("No");
        Check("and then nothing has happened", battle.Match.Winner < 0 && !battle.Match.Players[0].GaveUp);
        await Hit("GiveUp");
        await Hit("Yes");
        await Soon(Reads, 40);
        await Frames(4);
        Check("who gives up against a friend has lost, and reads it", battle.Match.Winner == 1 && Find<Headline>(main).Any(h => !h.IsQueuedForDeletion() && h.Says == "You gave up"));
        Shoot("evening-gaveup");
        Check("and the other one has the cup", host.Evening!.Games is [_, { Won: [var second] }] && second == samis.Print, $"{host.Evening!.Games.Length} {string.Join(",", host.Evening.Games[^1].Won)}");
        await Press("To the table");
        Check("whoever is first at the table sees who still reads", await Soon(() => main.ScreenNow is TogetherScreen && Seen("Go") is { Disabled: true } go && Find<Label>(go).Any(l => Plain(l) == "At the result: Sami")) && Fits() && Inside());
        Shoot("evening-away");
        sami.Reads = false;
        Check("and has a chair afterwards", await Soon(() => main.ScreenNow is TogetherScreen && host.Table?.Chairs.Count(c => c.Kind == ChairKind.Person) == 3 && Seen("Go") is { Disabled: false }));
        Check("the third one can be mixed in", await Mixes());
        await Frames(6);

        // ---- Two against one, and one of the two gives up ----
        host.Arrange([.. host.Table!.Chairs.Select((c, n) => (n < 2 ? 0 : 1, -1))]);
        await Soon(() => Seen("Go") is { Disabled: false } && lena.Session.Table!.Chairs[1].Team == 0, 10);
        await Frames(6);
        await Hit("Go");
        battle = await Begins();
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("GiveUp");
        Check("with a friend it says who plays on", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).Equals("The computer plays on for you", StringComparison.OrdinalIgnoreCase)) && Fits() && Inside());
        await Hit("Yes");
        Check("his army goes on under a computer, and he looks on", await Soon(() => battle.Match.Players[0].GaveUp && battle.LooksOn) && battle.Match.IsLed(0) && !battle.Match.IsLed(1) && battle.Match.Winner < 0);
        await Tap(Key.Escape);
        await Frames(4);
        Check("nobody gives up twice", Seen("GiveUp") == null && Seen("Leave") != null);
        Check("the menu of the match has the code for a friend who fell out", Seen("Code") is { } shown && shown.Text.Contains(host.Code!.Text) && Fits() && Inside());
        Shoot("evening-menu-code");
        Shoot("evening-looks-on");
        await Tap(Key.Escape);
        await Wins(battle, 0);
        Check("and wins with his friend", battle.Won && host.Evening!.Games[^1].Won.Length == 2);
        await Press("To the table");
        await Soon(() => main.ScreenNow is TogetherScreen && Seen("Go") is { Disabled: false });
        int cups = host.Evening!.Games.Length;

        // ---- A tournament ----
        await HitKind("KindTourney");
        Check("a tournament of three has three matches", await Soon(() => host.Table!.Tourney is { Duels.Length: 3 } && Find<TourneyPlan>(main).Any()) && Seen("Go") is { Disabled: false, Text: "NEXT MATCH" } && KindNow == "Tournament");
        await Frames(4);
        Shoot("evening-tourney");
        Tourney tourney = host.Table!.Tourney!;
        bool plays = tourney.SideOf(Identity.Passport.Print) >= 0;
        for (int n = 0; plays && n < 2; n++) // until this player has to wait
        {
            await Hit("Go");
            await Wins(await Begins(), 0);
            await Press("To the table");
            await Soon(() => main.ScreenNow is TogetherScreen && host.Table?.Tourney is { } now && now.Duels[n].Won >= 0 && Seen("Go") != null);
            plays = host.Table!.Tourney!.SideOf(Identity.Passport.Print) >= 0;
        }
        await Hit("Go");
        battle = await Begins();
        WatchPanel watch = main.Hud!.Part<WatchPanel>();
        Check("who waits watches the match that runs", host.Watches && battle.LooksOn && !battle.Now.Open && await Soon(() => watch.Pressed.Count(k => k.Key.StartsWith("eyes")) == 2));
        Shoot("evening-watch");
        int looked = Battle.Player, orders = battle.Match.Log.Count, there = battle.Match.World.Map.Front(0);
        battle.Submit(new Command((byte)looked, OrderKind.Move, there, -1, [0]));
        await Frames(20);
        Command[] since = [.. battle.Match.Log.Skip(orders).Select(l => l.Command)]; // the two who play may give some of their own meanwhile
        Check("he gives no orders", !since.Any(c => c.Kind == OrderKind.Move && c.Cell == there), string.Join(", ", since.Select(c => $"{c.Kind} of {c.Player}")));
        // A ship of the other side goes down: whoever looks through its eyes finds the wreck, and the course of the match stays.
        World sea = battle.Match.World;
        int ship = sea.Add(sea.Types.Find("groundswell"), (byte)(1 - looked), Enumerable.Range(0, sea.Map.Cells).First(c => sea.Map.NeverCloses(Mover.Ship, c)), quietly: true); // no text
        battle.Wreck(ship);
        int written = battle.Course.Moments.Count;
        await Click(watch.Pressed[$"eyes{1 - looked}"].GetCenter(), MouseButton.Left);
        Check("and looks through the eyes of the other one with one press", await Soon(() => Battle.Player == 1 - looked && main.BattleTogether != battle && main.BattleTogether!.Now.Tick > 0));
        battle = main.BattleTogether!;
        HideWorld(battle);
        Check("what has sunk and how it went so far comes along", battle.SunkShips.Count == 1 && battle.Course.Moments.Count >= written && battle.Course.Moments[0].Tick < 100, $"{battle.SunkShips.Count} ships, {battle.Course.Moments.Count} moments of {written}");
        int then = battle.Now.Tick;
        Check("while the match goes on", await Soon(() => battle.Now.Tick > then + 20) && battle.LooksOn && Sides.PersonOf(0) != null);
        await Wins(battle, 0);
        Check("at the end he reads who has won", battle.Verdict == $"{Sides.FullName(0)} WINS".ToUpperInvariant(), battle.Verdict);
        Shoot("evening-verdict");
        await Press("To the table");
        await Soon(() => main.ScreenNow is TogetherScreen && Seen("Go") != null);
        // By chance this player has had to wait at once, or only in the last match.
        bool over = host.Table!.Tourney!.Champion >= 0;
        Check("a match of a tournament gives no cup, and the whole gives one", host.Evening!.Games.Length == cups + (over ? 1 : 0) && host.Table.Tourney.Duels.Any(d => d.Won >= 0), $"{host.Evening.Games.Length}");
        await Frames(8);
        Shoot("evening-plan");

        // ---- The army of a computer ----
        if (!over) await HitKind("KindVents");
        await Soon(() => host.Table!.Running == null && KindNow == "Vents only");
        lena.Session.Dispose();
        lena.QueueFree();
        await Soon(() => host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == 2);
        await Hit("AddComputer");
        await Soon(() => host.Table!.Chairs.Any(c => c.Kind == ChairKind.Computer) && Seen("Go") is { Disabled: false });
        await Frames(4);
        await Hit("Go");
        battle = await Begins();
        sea = battle.Match.World;
        battle.Wreck(sea.Add(sea.Types.Find("groundswell"), 0, Enumerable.Range(0, sea.Map.Cells).First(c => sea.Map.NeverCloses(Mover.Ship, c)), quietly: true)); // no text
        await Soon(() => battle.Now.Tick > 220, 60); // before that she would get the match from its start
        lena = Sit("Lena", "france", host);
        await Soon(() => lena.Session is { Watches: true, Stage: Phase.Playing });
        Check("who comes late hears of what has sunk, and how it went so far", await Soon(() => lena.CameWith != null) && lena.CameWith!.Past is { Sunken.Length: 1, Course.Length: > 0, FellAt.Length: 2 or 3 }, $"{lena.CameWith?.Past.Sunken.Length} {lena.CameWith?.Past.Course.Length}");
        lena.Session.Ask(2);
        watch = main.Hud!.Part<WatchPanel>();
        Check("somebody asks for the army of the computer, and everybody has a key for it", await Soon(() => watch.Pressed.ContainsKey("yes")) && host.Asking is { Player: 2, Name: "Lena" });
        Shoot("evening-asks");
        await Click(watch.Pressed["yes"].GetCenter(), MouseButton.Left);
        Check("one yes is not enough", await Soon(() => host.Asking is { Yes: [0] }) && !watch.Pressed.ContainsKey("yes") && lena.Session.Watches);
        sami.Session.Answer(true);
        Check("when all agree it is hers", await Soon(() => host.PersonOf(2)?.Name == "Lena" && !battle.Match.IsLed(2)) && lena.Session is { Watches: false, Player: 2 });
        lena.Session.Dispose();
        Check("and when she leaves a computer has it again", await Soon(() => battle.Match.IsLed(2)));

        // ---- Goodbye ----
        host.NotePeak(host.Evening.Games[1].Seed, new Peak(400, 3, 700_000, 900_000, 12_000, host.Evening.Games[1].Won[0]));
        await Wins(battle, 0);
        await Press("Main menu");
        Check("whoever goes home sees who has won the evening", await Soon(() => main.ScreenNow is GoodbyeScreen) && Seen("Goodbye") != null && Fits() && Inside());
        await Soon(() => false, 2); // they have come up
        Shoot("evening-goodbye");
        Check("and the others play on at another computer", await Soon(() => sami.Session.IsHost, 30));
        Check("the evening is kept", Evenings.All is [{ Games.Length: var games }] && games == (over ? 5 : 4));
        ulong[] both = [Identity.Passport.Print, .. host.Evening.Friends.Select(f => f.Key)];
        Check("and the next one knows who won it", Evenings.LastWinners(both, null).SequenceEqual(host.Evening.Winners) && Evenings.LastWinners(both, host.Evening).Length == 0);
        await Hit("Goodbye");
        Check("and then the first screen", Find<HomeScreen>(main).Any() && host.Stage == Phase.Ended);
        sami.Session.Dispose();

        // ---- The next evening ----
        Evenings.Clear();
        Evenings.Keep(host.Evening with { Id = 77, Last = host.Evening.Last - 2 * Evening.Ends });
        main.ShowTogether();
        await Frames(4);
        await Hit("OpenMatch");
        await Soon(() => Seen("Go") != null);
        Session next = ((TogetherScreen)main.ScreenNow!).Session!;
        sami = Sit("Sami", "germany", next, samis);
        Check("the next evening begins without a score", await Soon(() => next.Persons.Count == 2 && Seen("Go") is { Disabled: false }) && !Find<SidesScreen.Band>(main).Any(k => !k.IsQueuedForDeletion() && k.Won?.Invoke().Number != null) && next.Evening is { IsEmpty: true });
        await Frames(20);
        Shoot("evening-next");
        await Press("Back");
        sami.Session.Dispose();
        Main.Curtains = null;
        MatchChoice.SetBases(true);
        Evenings.Clear();
    }
}
