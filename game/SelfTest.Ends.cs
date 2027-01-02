using System.Net;
using System.Reflection;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=ends: what friends do together comes to its very end. A whole tournament of three, the next one after it, the goodbye with the replay of the last match,
// and the last round of a war for the coast: its result, the map of the end for the host and for a guest, and the war after it.
public partial class SelfTest
{
    private async Task CheckEnds()
    {
        SampleSaves.Use(0);
        Evenings.Clear();
        Wars.Clear();
        Main.Curtains = false;
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        bool Reads(string text) => Find<Label>(main).Any(l => Plain(l) == text && l.IsVisibleInTree() && !l.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(5); }
        async Task<bool> Soon(Func<bool> done, int seconds = 30)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
            return done();
        }
        Mate Sit(Session session) { var mate = new Mate(session); AddChild(mate); return mate; }
        Session Guest(string name, string country, int port) => TogetherScreen.Ready(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, port), Passport.New(name, country), version: Main.Version));
        async Task<Battle> Begins(Battle? before = null)
        {
            await Soon(() => main.BattleTogether is { Now.Tick: > 5 } now && now != before, 90);
            HideWorld(main.BattleTogether!);
            return main.BattleTogether!;
        }

        // ---- A tournament ----
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowTogether();
        await Frames(4);
        await Hit("OpenMatch");
        await Soon(() => Seen("Go") != null);
        Session host = ((TogetherScreen)main.ScreenNow!).Session!;
        await Hit("AddPerson"); // a coast for two has two chairs at first
        Mate sami = Sit(Guest("Sami", "germany", host.Port)), lena = Sit(Guest("Lena", "france", host.Port));
        await Soon(() => host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == 3 && !Seen("Go")!.Disabled);
        await Frames(6);
        await Soon(() => Seen("Rules") is { Disabled: false });
        await HitKind("KindTourney");
        await Soon(() => host.Table!.Tourney != null && Seen("Go") is { Disabled: false });
        ulong me = Identity.Passport.Print;
        Battle? battle = null;
        for (int n = 0; n < 3; n++)
        {
            await Hit("Go");
            if (await Soon(() => Find<LoadingScreen>(main).Any(l => !l.IsQueuedForDeletion()), 10))
            {
                await Frames(2);
                string[] names = [.. Find<Label>(Find<LoadingScreen>(main).Last()).Select(l => l.Text.ToUpperInvariant())];
                Check("only who plays reads \"You\" while it loads, who watches two names", names.Contains("YOU") != host.Watches && (!host.Watches || names.Contains("SAMI") && names.Contains("LENA")), string.Join(", ", names));
            }
            battle = await Begins(battle);
            Check($"match {n + 1} of the tournament: who has to wait watches", host.Watches == battle.LooksOn && host.Watches == host.Persons.All(p => p.Key != me));
            await Soon(() => main.Hud!.Part<ScorePanel>().Rows.Count == 2, 10);
            Check("the own row of the score is the first one", host.Watches ? main.Hud!.Part<ScorePanel>().Rows is [{ Side: 0 }, { Side: 1 }] : main.Hud!.Part<ScorePanel>().Rows is [{ Name: "YOU" } mine, _] && mine.Side == battle.Side, string.Join(", ", main.Hud!.Part<ScorePanel>().Rows));
            // The last one is long enough for a replay.
            if (n == 2) { host.SetPace(1600, false); await Soon(() => battle.Now.Tick > 70 * Tide.TicksPerSecond, 120); host.SetPace(100, false); }
            battle.Match.Points[0] = battle.Match.PointsToWin * Tide.TicksPerSecond;
            await Soon(() => main.ScreenNow is ResultScreen, 60);
            await Frames(6);
            Check("the page has both names, and only the last one the cup", await Soon(() => Find<Control>(main).Count(c => c.Name == "Champion" && c.IsVisibleInTree()) == (n == 2 ? 1 : 0)) && battle.Match.Setup.Players.Select((_, p) => Sides.PersonOf(p)).All(name => name != null && Find<Label>(main).Any(l => l.IsVisibleInTree() && Called.NameOf(l.Text).Equals(Called.NameOf(name), StringComparison.CurrentCultureIgnoreCase))));
            Check($"and its result fits", Fits() && Inside());
            Shoot($"ends-duel{n + 1}");
            if (n == 2) break;
            await Press("To the table");
            await Soon(() => main.ScreenNow is TogetherScreen && host.Table?.Tourney is { } now && now.Duels[n].Won >= 0 && Seen("Go") is { Disabled: false });
        }
        Evening evening = host.Evening!;
        Check("the whole tournament gives one cup, to somebody with a name", evening.Games is [{ Way: Way.Tournament }] && evening.Winners is [var best] && evening.Find(best) != null, $"{evening.Games.Length}");
        await Replays.Written;
        ReplayEntryOf(evening, out string found);
        foreach (Mate mate in (Mate[])[sami, lena]) { mate.Session.FinishMatch(battle!.Match, Evenings.Now); mate.Session.IsOver(); } // as every computer does
        host.NotePeak(evening.Games[0].Seed, new Peak(400, 3, 700_000, 900_000, 12_000, evening.Games[0].Won[0]));
        await Press("Main menu");
        await Soon(() => main.ScreenNow is GoodbyeScreen);
        Check("the goodbye has the greatest moment of the tournament, and its replay", await Soon(() => Seen("WatchMoment") != null, 10), $"{Evenings.All[0].Greatest} {found}");
        Shoot("ends-goodbye");
        Check("the others are at the table again and see who has won", await Soon(() => { Session? next = new[] { sami, lena }.Select(m => m.Session).FirstOrDefault(s => s.IsHost); next?.Again(); return next is { Stage: Phase.Table } && next.Evening?.Games.Length == 1; }, 60));
        await Soon(() => Seen("Goodbye") != null);
        await Hit("Goodbye");
        foreach (Mate mate in (Mate[])[sami, lena]) { mate.Session.Dispose(); mate.QueueFree(); }

        // ---- The last round of a war ----
        TogetherScreen Page() => Find<TogetherScreen>(main).Last(p => !p.IsQueuedForDeletion());
        CoastScreen Coastal() => Find<CoastScreen>(main).Last(s => !s.IsQueuedForDeletion());
        void Quick() => GetViewport().Disable3D = true;
        Alliance war = Alliance.Begin(7, "egypt", BotLevel.Medium), last = war;
        for (int n = 0; n < 80 && !war.War.Over; n++) { last = Alliance.Read(war.Write())!; CoastSample.Round(war, n); }
        ulong number = last.Id;
        int rounds = last.Rounds.Count;
        Wars.Keep(last);
        main.ShowTogether();
        await Soon(() => Seen("OpenWar") != null);
        Quick();
        await Frames(4);
        await Hit("OpenWar");
        await Soon(() => Page().OnCoast != null);
        host = Page().Session!;
        Mate friend = Sit(Guest("Sami", "germany", host.Port));
        await Soon(() => friend.Session is { Stage: Phase.Table, War: not null } && Coastal() is { Plays: true } or { Chosen: null }, 40);
        await Frames(6);
        if (Coastal().Plays) await Tap(Key.Space);
        await Frames(6);
        int goal = CoastSample.Best(host.War!.War);
        Coastal().Choose(goal);
        await Frames(6);
        await Hit("Fight");
        GetViewport().Disable3D = false;
        battle = await Begins(battle);
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        host.SetPace(100, true);
        await Frames(12);
        World world = battle.Match.World;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] > 1) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
        host.SetPace(100, false);
        Check("the last round is won", await Soon(() => FindButton(main, "To the map") != null, 90) && host.War is { War.Over: true } && Wars.Of(number) is { War.Over: true });
        Check("and written down once", host.War!.Rounds.Count == rounds + 1);
        Shoot("ends-round");
        // The friend counts it on his own computer as every one does.
        friend.Session.FinishRound(battle.Match, true);
        Quick();
        await Press("To the map");
        Check("all come to the end of the war", await Soon(() => Page().OnCoast is { Plays: true } && friend.Session is { Stage: Phase.Table, War.War.Over: true }, 60) && friend.Session.WarsApart == 0);
        await Frames(4);
        Coastal().Hurry();
        if (Coastal().Plays) Coastal().Hurry();
        await Frames(10);
        Check("the map tells the whole war, and what comes after it", Seen("New") != null && Reads("The coast is ours".Caps()) && Fits() && Inside());
        Shoot("ends-war");

        // Somebody who was away tonight comes while the end is on the map.
        Mate late = Sit(Guest("Lena", "france", host.Port));
        Check("who comes now sees the end too", await Soon(() => late.Session is { Stage: Phase.Table, War.War.Over: true }));
        await Frames(6);
        Check("and the page stays as it is", Seen("New") != null && !Coastal().Plays && Reads("The coast is ours".Caps()));

        // A long war has seen many friends, and the key for the next one is below them all.
        Alliance many = Alliance.Read(Wars.Of(number)!.Write())!;
        many.War.Seed = 99; // another war, or the page stays as it is
        for (int n = many.Friends.Count; n < 12; n++)
        {
            many.Friends.Add(new Conquest.Friend((ulong)(900 + n), $"Friend number {n}", "france", n % 8));
            int round = n % many.Rounds.Count; // with the last battle a war has fewer rounds than friends
            many.Rounds[round] = many.Rounds[round] with { Deeds = [.. many.Rounds[round].Deeds.TakeLast(3), new Conquest.Deed(n, 7 + n, 3)] };
        }
        host.SetWar(many);
        await Soon(() => host.War is { War.Over: true, Friends.Count: 12 } && Page().OnCoast is { Plays: true });
        await Frames(4);
        Coastal().Hurry();
        if (Coastal().Plays) Coastal().Hurry();
        await Frames(10);
        Rect2 screen = GetViewport().GetVisibleRect();
        Check("the end of a war with twelve friends fits too", Find<Label>(main).Any(l => Plain(l) == "Friend number 11" && !l.IsQueuedForDeletion()) && Seen("New") is { } next && screen.Encloses(next.GetGlobalRect()) && screen.Encloses(next.GetParent().GetParent<Control>().GetGlobalRect()) && Fits() && Inside());
        Shoot("ends-many");
        await Press("Back");
        await Soon(() => Seen("OpenWar") != null);
        Check("the door has a new war now", !Seen("OpenWar")!.Text.Contains("ROUND"), Seen("OpenWar")!.Text);
        Check("and all friends are told that the table is no more", await Soon(() => friend.Session.Stage == Phase.Refused && late.Session.Stage == Phase.Refused));
        foreach (Mate mate in (Mate[])[friend, late]) { mate.Session.Dispose(); mate.QueueFree(); }

        // ---- The same end as a guest ----
        var leader = new Mate(TogetherScreen.Ready(Session.Host(new UdpCarrier(), Passport.New("Sami", "germany"), TogetherScreen.WarTable(Wars.Of(number)!), version: Main.Version)));
        AddChild(leader);
        Session guest = TogetherScreen.Ready(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, leader.Session.Port), Identity.Passport, version: Main.Version));
        await Soon(() => { guest.Look(); return guest.Stage == Phase.Table && guest.War != null; });
        main.ShowForPictures(guest);
        await Soon(() => Page().OnCoast is { Plays: true });
        await Frames(4);
        Coastal().Hurry();
        if (Coastal().Plays) Coastal().Hurry();
        await Frames(10);
        Check("a guest sees the same end, without the key of the host", Seen("New") == null && Reads("The coast is ours".Caps()) && Fits() && Inside());
        Shoot("ends-guest");
        leader.Session.SetWar(Alliance.Begin(12, "germany", BotLevel.Easy));
        Check("and the next war comes to him by itself", await Soon(() => guest.War!.Id == 12 && Page().OnCoast != null && !Reads("The coast is ours".Caps())) && Fits() && Inside());
        await Frames(6);
        Shoot("ends-next");
        Check("while the one that was won stays written down", Wars.Of(number) is { War.Over: true });
        main.ShowHome();
        await Frames(4);
        leader.Session.Dispose();
        leader.QueueFree();
        GetViewport().Disable3D = false;
        Evenings.Clear();
        Wars.Clear();

        void ReplayEntryOf(Evening of, out string told) => told = string.Join(", ", Replays.Shelf.List().Select(r => $"{r.Head?.Map} {r.Head?.Ticks / Tide.TicksPerSecond} s")) + $"; the match has {of.Games[^1].Map} {of.Games[^1].Seconds} s";
    }
}
