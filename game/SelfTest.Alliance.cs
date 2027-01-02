using System.Net;
using System.Reflection;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=alliance: the war for the coast with friends, by mouse and keys: begun by the host, a friend comes, both point, a round
// given up and one won, left and gone on with, the map of a guest, and the end. The friend is a second session in this program.
// That all computers have the same war is proven by src/TogetherTest.
public partial class SelfTest
{
    private async Task CheckAlliance()
    {
        SampleSaves.Use(0);
        Wars.Clear();
        CoastScreen Coastal() => Find<CoastScreen>(main).Last(s => !s.IsQueuedForDeletion());
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        bool Reads(string text) => Find<Label>(main).Any(l => Plain(l) == text && l.IsVisibleInTree() && !l.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(5); }
        async Task<bool> Soon(Func<bool> done, int seconds = 20)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
            return done();
        }
        void Rest() => GetViewport().Disable3D = true; // here only what lies on the map counts
        TogetherScreen Page() => Find<TogetherScreen>(main).Last(p => !p.IsQueuedForDeletion());

        // ---- The host begins ----

        MatchChoice.SetCountry("egypt");
        MatchChoice.SetLevel(BotLevel.Medium);
        Rest();
        main.ShowTogether();
        await Frames(4);
        Check("the door has the war beside the matches, and it fits", Seen("OpenWar") != null && Seen("OpenMatch") != null && Fits() && Inside());
        await Hit("OpenWar");
        await Soon(() => Seen("Begin") != null);
        Session host = Page().Session!;
        CoastScreen map = Coastal();
        Check("one press leads to the coast", host is { IsHost: true, War.War.Round: 1 } && Fits() && Inside());
        Shoot("alliance-start");
        await Hit("Level0");
        Check("another level is another war for all, on the same map", await Soon(() => host.War!.War.FirstSkill == 0) && Coastal() == map);
        ulong id = host.War!.Id;
        await Hit("OtherWar");
        Check("other enemies are one press away", await Soon(() => host.War!.Id != id && Seen("Begin") != null && Coastal() != map) && host.War!.War.FirstSkill == 0, $"{host.War!.War.FirstSkill}");
        await Hit("Begin");
        Check("then the map waits, and nobody has to be ready", Seen("Begin") == null && !Coastal().Plays && Fits() && Inside());

        // ---- A friend comes, and both point ----

        Passport sami = Passport.New("Sami", "france");
        async Task<Mate> Come() { var mate = new Mate(TogetherScreen.Ready(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), sami, version: Main.Version))); AddChild(mate); await Soon(() => mate.Session.Stage == Phase.Table && host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == 2); await Frames(4); return mate; }
        Mate friend = await Come();
        Check("a friend has the same war, and a colour of his own", friend.Session.War!.Print() == host.War!.Print() && host.Table!.Chairs[1].Colour != host.Table.Chairs[0].Colour && Find<FriendPlate>(main).Count(p => p.IsVisibleInTree()) == Alliance.Most);
        War war = host.War!.War;
        int goal = CoastSample.Best(war), other = Coast.Regions.Select(r => r.Number).First(r => r != goal && war.FightFor(r) != null);
        friend.Session.Point(other, 400, 250);
        Check("his flag stands on the region that he wants", await Soon(() => Coastal().MarksOnMap!.Want(other).SequenceEqual([1])));
        await Click(Coastal().View.Camera.UnprojectPosition(Coastal().View.PlaceOf(goal)), MouseButton.Left);
        await Frames(40);
        Check("a click opens the fight, with a row for each friend and the enemy", Coastal().Chosen == goal && Seen("Fight") != null && Reads(Identity.Called) && Reads("Sami") && Reads("Enemy 1") && Reads("Enemy 2") && Fits() && Inside());
        Check("and my flag stands there for him", await Soon(() => friend.Session.Marks.Any(m => m.Chair == 0 && m.Region == goal)));
        Shoot("alliance-region");
        await Hit("MyColour");
        await Hit("Pick7");
        Check("my colour can be changed on my plate", await Soon(() => friend.Session.Table!.Chairs[0].Colour == 7) && Seen("Pick7") == null, $"{friend.Session.Table!.Chairs[0].Colour}");
        await Hit("MyCountry");
        await Hit("Flag-germany");
        Check("and my country", await Soon(() => friend.Session.Table!.Chairs[0].Country == "germany") && Coastal().Chosen == goal, friend.Session.Table!.Chairs[0].Country);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            Coastal().Choose(goal);
            await Frames(6);
            Check($"that fits, size {size}", Seen("Fight") != null && Fits() && Inside());
        }

        // Four at the table.
        List<Mate> more = [];
        foreach ((string name, string country) in (ReadOnlySpan<(string, string)>)[("Maximiliane Weber", "china"), ("Lena", "iran")]) // no text
        {
            var mate = new Mate(TogetherScreen.Ready(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New(name, country), version: Main.Version)));
            AddChild(mate);
            more.Add(mate);
        }
        Check("four are at the table", await Soon(() => host.Table!.Chairs.All(c => c.Kind == ChairKind.Person)) && await Soon(() => Reads("Enemy 4")));
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            Coastal().Choose(goal);
            await Frames(6);
            Check($"four friends fit, size {size}", Seen("Fight") != null && Reads("Lena") && Fits() && Inside());
            Shoot($"alliance-four-{size}");
            Shoot($"alliance-four-{size}");
        }
        foreach (Mate mate in more) { mate.Session.Dispose(); mate.QueueFree(); }
        await Soon(() => host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == 2);
        await Frames(4);

        // ---- A round, given up ----

        await Hit("Fight");
        GetViewport().Disable3D = false;
        Check("the press of the host is enough: the round begins for both", await Soon(() => main.BattleTogether is { Now.Tick: > 5 } && friend.Session.Stage == Phase.Playing, 90));
        Battle battle = main.BattleTogether!;
        HideWorld(battle);
        Check("who stops in the first battle finds the war again", Wars.Newest is { War: { Round: 1, Fight: null } } kept && kept.Id == host.War!.Id);
        Wars.Drop(host.War!.Id);
        Check("and one that is dropped is gone", Wars.Newest == null);
        MatchSetup setup = battle.Match.Setup;
        Check("two against two, with the gifts of our regions", setup.Map == Coast.Regions[goal].Map && setup.Players.Length == 4 && setup.Players[0] is { Country: "germany", Colour: 7 } && setup.Players[1].Country == "france" && setup.Players.Take(2).Sum(p => p.Aids!.Length) >= war.Holds(0) && setup.Players.All(p => p.Start != null));
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("GiveUpRound");
        Check("the host can give up for all, and is asked first", Seen("Yes") != null && Inside());
        Rest();
        await Hit("Yes");
        Check("then all are on the map again, and the round is lost", await Soon(() => Page().OnCoast != null && host.Stage == Phase.Table && friend.Session.Stage == Phase.Table && host.War!.War is { Round: 2, Losses: 1, Fight: null }, 60), $"{host.Stage} {host.War!.War.Round}");
        Check("the war is written down", Wars.Newest?.War.Round == 2);
        await Soon(() => Coastal().Plays, 5);
        await Tap(Key.Space);
        await Frames(4);
        Check("a key goes to the end of the news", !Coastal().Plays);

        // ---- A round, won ----

        war = host.War!.War;
        goal = CoastSample.Best(war);
        Coastal().Choose(goal);
        await Frames(5);
        await Hit("Fight");
        GetViewport().Disable3D = false;
        await Soon(() => main.BattleTogether is { Now.Tick: > 5 } now && now != battle, 90);
        battle = main.BattleTogether!;
        HideWorld(battle);
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        host.SetPace(100, true);
        await Frames(12);
        World world = battle.Match.World;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] > 1) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
        host.SetPace(100, false);
        Check("the result says what each friend did", await Soon(() => FindButton(main, "To the map") != null, 90) && Find<GridContainer>(main).Any(g => g.Name == "Deeds" && g.IsVisibleInTree()) && FindButton(main, "Play again") == null && Fits() && Inside());
        await Frames(20);
        Shoot("alliance-won");
        Rest();
        await Press("To the map");
        Check("the map of all has changed", await Soon(() => Page().OnCoast != null && friend.Session.Stage == Phase.Table && host.War!.War is { Round: 3, Wins: 1 }, 60) && host.War!.Rounds.Count == 2 && friend.Session.War!.Print() == host.War.Print());
        await Tap(Key.Space);

        // ---- The next evening ----

        friend.Session.Dispose();
        friend.QueueFree();
        Check("who goes leaves his place free, and the war stays", await Soon(() => host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == 1) && host.War!.Known(sami.Print) != null);
        await Frames(4);
        Coastal().Choose(null);
        await Frames(4);
        await Press("Back");
        await Soon(() => Seen("OpenWar") != null);
        Check("the door knows the round", Seen("OpenWar")!.Text.Contains("ROUND 3") && Fits() && Inside(), Seen("OpenWar")!.Text);
        await Hit("OpenWar");
        await Soon(() => Page().OnCoast != null);
        host = Page().Session!;
        Check("one press goes on with it, without a start", host.War!.War.Round == 3 && Seen("Begin") == null && !Coastal().Plays);
        Coastal().Choose(CoastSample.Best(host.War.War));
        await Frames(5);
        Check("alone there is one enemy", Reads("Enemy") && Fits() && Inside());

        // ---- Two evenings later ----

        // The others have played on without me, and one of them brings it.
        Alliance on = Alliance.Read(host.War.Write())!;
        for (int n = 0; n < 4; n++) CoastSample.Round(on, n);
        int known = host.War.War.Round, seen = host.War.War.Story.Count;
        CoastScreen old = Coastal();
        host.SetWar(on);
        Check("who was away sees what he missed, and who fought there", await Soon(() => host.War!.War.Round == known + 4 && Coastal() != old && Coastal() is { Plays: true, Recalls: >= 2 }) && Wars.Seen(host.War!) == seen && seen < host.War!.War.Told, $"{known} {seen} {Wars.Seen(host.War!)} {Coastal().Recalls}");
        Shoot("alliance-missed");
        Check("and then the map as it is", await Soon(() => !Coastal().Plays, 60) && Coast.Regions.All(r => Coastal().View.OwnerOf(r.Number) == host.War!.War.Posts[r.Number].Owner), $"{Coastal().Plays} {string.Join(" ", Coast.Regions.Where(r => Coastal().View.OwnerOf(r.Number) != host.War!.War.Posts[r.Number].Owner).Select(r => $"{r.Number}: {Coastal().View.OwnerOf(r.Number)}, not {host.War!.War.Posts[r.Number].Owner}"))}");

        // ---- The end ----

        Alliance won = Alliance.Begin(7, "egypt", BotLevel.Medium);
        for (int n = 0; n < 80 && !won.War.Over; n++) CoastSample.Round(won, n);
        host.SetWar(won);
        await Soon(() => host.War!.War.Over && Coastal() is { Plays: true });
        await Frames(4);
        Coastal().Hurry();
        if (Coastal().Plays) Coastal().Hurry();
        await Frames(10);
        Check("the end tells what each friend did in the whole war", Seen("New") != null && Reads("The coast is ours".Caps()) && won.War.Powers.Skip(1).All(p => Reads(T(TidebreakWars.Commanders.Commander.Of(p.Country)!.Name).Caps())) && Reads("Lena") && Fits() && Inside());
        Shoot("alliance-end");
        await Hit("New");
        Check("and another one can begin", await Soon(() => Seen("Begin") != null && host.War!.War.Round == 1));

        // ---- As a guest ----

        main.ShowHome();
        await Frames(6);
        Alliance his = Alliance.Begin(9, "france", BotLevel.Medium);
        for (int n = 0; n < 4; n++) CoastSample.Round(his, n);
        var leader = new Mate(TogetherScreen.Ready(Session.Host(new UdpCarrier(), sami, TogetherScreen.WarTable(his), version: Main.Version)));
        AddChild(leader);
        Session guest = TogetherScreen.Ready(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, leader.Session.Port), Identity.Passport, version: Main.Version));
        await Soon(() => { guest.Look(); return guest.Stage == Phase.Table && guest.War != null; });
        main.ShowForPictures(guest);
        await Soon(() => Page().OnCoast is { Plays: true });
        await Tap(Key.Space);
        await Frames(4);
        Coastal().Choose(CoastSample.Best(guest.War!.War));
        await Frames(6);
        Check("a guest points and sees who starts, and has no key for it", Seen("Fight") == null && Reads("Sami starts the battle") && Fits() && Inside());
        Shoot("alliance-guest");
        leader.Session.Dispose();
        Check("when the host goes the guest is at the door, and is told", await Soon(() => Page().Session == null && Reads("The host has left")));
        leader.QueueFree();
        Wars.Clear();
        main.ShowHome();
        GetViewport().Disable3D = false;
        await Frames(3);
    }
}
