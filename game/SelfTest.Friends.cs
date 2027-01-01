using System.Net;
using System.Reflection;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=friends: from START at the table through a match together and back to the table. The friend is a second session in this
// program that takes all turns but plays no match of his own: whether two matches agree is proven by src/TogetherTest.
public partial class SelfTest
{
    private async Task CheckFriends()
    {
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
        async Task<bool> Soon(Func<bool> done, int seconds = 20)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
            return done();
        }

        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowTogether();
        await Frames(4);
        await Hit("OpenMatch");
        await Soon(() => Seen("Go") != null);
        Session host = Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion()).Session!;
        Passport sami = Passport.New("Sami", "france");
        var friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), sami, version: Main.Version));
        AddChild(friend);
        await Soon(() => friend.Session.Stage == Phase.Table);
        await Soon(() => !Seen("Go")!.Disabled);
        await Frames(6); // until his row stands
        await Hit("AddComputer");
        Check("a computer sits down too", await Soon(() => host.Table!.Chairs.Count(c => c.Kind == ChairKind.Computer) == 1 && !Seen("Go")!.Disabled));
        // The other one needs longer to load: meanwhile the way in is flown, and it is cut when he is there.
        Main.Curtains = friend.Builds = true;
        await Hit("Go");
        Check("the start is seen while another one still loads", await Soon(() => main.BattleTogether is { Opening: true, Match.World.Tick: 0 } && !main.HasScreen, 90), $"{main.BattleTogether?.Opening}, {host.Stage}");
        await Frames(8);
        Shoot("friends-start");
        Check("nobody plays before he is there", main.BattleTogether is { Match.World.Tick: 0 } && host.Waiting == 0);
        friend.Builds = false;
        Check("and it is cut when all are there", await Soon(() => main.BattleTogether is { Opening: false }, 30) && host.Waiting < 20, $"{host.Waiting} turns wait");
        Main.Curtains = false;
        Check("START brings all into the match", await Soon(() => main.BattleTogether != null && host.Stage == Phase.Playing && friend.Session.Stage == Phase.Playing, 90), $"{host.Stage}, {friend.Session.Stage}");
        Battle battle = main.BattleTogether!;
        HideWorld(battle);
        World world = battle.Match.World;
        int his = friend.Session.Player;
        FriendsPanel panel = main.Hud!.Part<FriendsPanel>();
        Check("the match runs", await Soon(() => battle.Now.Tick > 20));
        Check("everybody has his number and his name", Battle.Player == 0 && his == 1 && Sides.PersonOf(his) == "Sami" && battle.Match.Setup.Players[his].Computer == null && battle.Match.Setup.Players.Count(p => p.Computer != null) == 1, $"{Battle.Player}, {his}, {Sides.PersonOf(his)}, {string.Join(" ", battle.Match.Setup.Players.Select(p => $"{p.Side}:{p.Computer}"))}");

        // Orders.
        int mine = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.Kind[i] == Mover.Land), other = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == his && world.Kind[i] == Mover.Land);
        int Orders(int player, OrderKind kind) => battle.Match.Log.Count(l => l.Command.Player == player && l.Command.Kind == kind);
        battle.SelectOnly(mine);
        int goal = world.Map.Front(world.StartOf(0));
        battle.Give(OrderKind.Move, goal, -1);
        Check("an order is seen at once, before the others have it", battle.Book.Of(mine).Count == 1 && battle.SinceOrder < 0.1 && Orders(0, OrderKind.Move) == 0);
        Check("and is done a moment later, once", await Soon(() => Orders(0, OrderKind.Move) == 1 && battle.Now.Moving[mine]) && battle.Book.Of(mine).Count == 1, $"{Orders(0, OrderKind.Move)} orders, moving {battle.Now.Moving[mine]}, {battle.Book.Of(mine).Count} in the book, tick {battle.Now.Tick}, {host.PersonOf(0)?.Presence}, {string.Join(" | ", host.Log.TakeLast(5))}");
        friend.Session.Give(new Command(0, OrderKind.Move, goal, -1, [world.IdOf(mine), world.IdOf(other)]));
        Check("whoever writes another's name on his order still leads only his own", await Soon(() => Orders(his, OrderKind.Move) == 1) && Orders(0, OrderKind.Move) == 1);

        // Pause and speed.
        friend.Session.SetPace(100, true);
        Check("when he stops the match his flag says so", await Soon(() => battle.Frozen && panel.Shown is { Icon: "pause" } shown && shown.Player == his));
        await Soon(() => battle.Together!.Waiting <= 1);
        await Frames(5);
        int still = battle.Now.Tick;
        await Frames(20);
        Check("and it stands still", battle.Now.Tick <= still + 1, $"{still}, {battle.Now.Tick}");
        Shoot("friends-pause");
        battle.Freeze();
        Check("everybody may go on", await Soon(() => !battle.Frozen && battle.Now.Tick > still + 5));
        battle.ChangeSpeed(1);
        Check("the speed is that of all", await Soon(() => friend.Session.Percent == 150 && battle.Speed == 1.5));

        // A menu does not stop the others.
        await Tap(Key.Escape);
        await Frames(4);
        int menu = battle.Now.Tick;
        Check("the match goes on behind the menu, and it has no key that would end it for all", await Soon(() => battle.Now.Tick > menu + 20) && Find<PauseScreen>(main).Any() && FindButton(main, "Restart match") == null && FindButton(main, "Load") == null);
        Check("with friends the own save stays: the key says it and is not red", Find<PauseScreen>(main).Single().Ends is { Says: "Saved by itself", Red: false }, $"{Find<PauseScreen>(main).Single().Ends}");
        Shoot("friends-menu");
        // The page to save shows old matches too, and none of them may take him away from here.
        Saves.Shelf.Save(new SaveHead { Kind = SaveKind.Named, Name = "Old one", Match = "old", Map = "Storm Coast", Mode = nameof(MatchMode.Bases), Tick = 500, Players = [new(0, "egypt"), new(1, "russia", "Hard")] }, [], [], []);
        await Click(FindButton(main, "Save")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Soon(() => Find<SavesScreen>(main).Any());
        await Frames(6);
        SavesScreen page = Find<SavesScreen>(main).Single();
        Button row = Find<Button>(page).First(b => b.ToggleMode && b.IsVisibleInTree());
        await Click(row.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(row.GetGlobalRect().GetCenter(), MouseButton.Left, twice: true);
        await Frames(20);
        Check("no save can be loaded in the middle of a match with friends", FindButton(main, "Load") == null && main.BattleTogether == battle && host.Stage == Phase.Playing && !main.Loads);
        await Tap(Key.Escape);
        await Frames(4);
        await Tap(Key.Escape);
        await Frames(3);

        // He is silent for a moment, and then for longer.
        friend.Asleep = true;
        Check("when nothing is heard of him the match waits and shows his flag", await Soon(() => panel.Shown is { Icon: "wait" } shown && shown.Player == his));
        Shoot("friends-wait");
        int waits = battle.Now.Tick;
        friend.Asleep = false;
        Check("it goes on by itself when he is back", await Soon(() => battle.Now.Tick > waits + 40 && panel.Shown?.Icon != "wait") && !battle.Match.IsLed(his));

        // He leaves and comes back.
        friend.Session.Dispose();
        Check("when he leaves a computer takes his army", await Soon(() => battle.Match.IsLed(his) && panel.Shown is { Icon: "gear" }));
        Shoot("friends-computer");
        Check("and his row says it to whoever points there", await Soon(() => Enumerable.Range(0, 60).Any(n => panel.TipAt(new Vector2(60, n * 10)) is { } row && row.Tip.Text == host.PersonOf(his)!.Name), 20));
        await Soon(() => panel.Shown == null, 20);
        host.PretendReunion(new Reunion(new IPEndPoint(IPAddress.Loopback, 9), his, 2));
        Check("after a long break a card leads back to the friends", await Soon(() => panel.Shown is { Icon: "check" } shown && shown.Player == his && panel.WayBack is { } way && panel.TipAt(way.GetCenter()) != null, 4));
        Shoot("friends-reunion");
        Check("and it goes when they are away again", await Soon(() => panel.WayBack == null, 15));
        friend.QueueFree();
        await Soon(() => battle.Now.Tick > 11 * Tide.TicksPerSecond, 30); // before that he would get the few turns from the start
        friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), sami, version: Main.Version));
        AddChild(friend);
        Check("he comes back with the state of the match", await Soon(() => friend.CameWith != null, 40));
        Check("and gets his army again", await Soon(() => !battle.Match.IsLed(his) && host.PersonOf(his)!.Presence == Presence.Here));
        MatchState copy = await Task.Run(() => MatchState.Load(friend.CameWith!.State!));
        Check("the state is that of this match", copy.Match.World.Tick == friend.CameWith!.Tick && copy.Match.Setup.Seed == battle.Match.Setup.Seed);

        // A save of it is played on alone.
        Battle.LeaveToComputers(copy.Match, 0);
        Check("in a save the armies of the others belong to computers", copy.Match.IsLed(his) && !copy.Match.IsLed(0));

        // The end, and one more.
        battle.Freeze();
        await Soon(() => battle.Frozen && battle.Together!.Waiting <= 1);
        await Frames(10);
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] != battle.Side && world.TypeOf(i).IsCore) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
        int records = Records.Book.Matches.Count;
        Main.Curtains = true;
        battle.Freeze();
        Check("everybody sees the end of it", await Soon(() => battle.Ending != null, 40) && !Find<ResultScreen>(main).Any());
        await Frames(60);
        Shoot("friends-end");
        Check("the match ends", await Soon(() => Find<ResultScreen>(main).Any(), 40));
        await Frames(4);
        Shoot("friends-result");
        Main.Curtains = null;
        Check("it counts in no record", Records.Book.Matches.Count == records);
        Check("the match has its story on the table", await Soon(() => main.SagaNow() != null, 40));
        await Frames(4);
        await Click(Find<Button>(main).Single(b => b.Name == "Story" && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("a press opens it, and nobody can play on alone from there", Find<StoryPage>(main).SingleOrDefault(p => !p.IsQueuedForDeletion()) is { PlayKey: null } && Fits() && Inside());
        Shoot("friends-story");
        await Tap(Key.Escape);
        await Frames(4);
        Check("Esc leads back to the table, and all are still together", Find<ResultScreen>(main).Any(r => !r.IsQueuedForDeletion()) && !Find<StoryPage>(main).Any(p => !p.IsQueuedForDeletion()) && host.Stage != Phase.Ended);
        await Press("To the table");
        Check("one more match: all sit at the table again", await Soon(() => friend.Session.Stage == Phase.Table && Find<TogetherScreen>(main).Any(p => !p.IsQueuedForDeletion()) && Seen("Go") != null));
        await Frames(4);
        Shoot("friends-again");
        Check("with what they had chosen, and everybody is still ready", host.Table!.Chairs[1] is { Kind: ChairKind.Person, Name: "Sami", Ready: true } && host.Table.Chairs.Count(c => c.Kind == ChairKind.Computer) == 1 && Battle.Player == 0 && Sides.Persons.Count == 0);
        friend.Session.Dispose();
        await Tap(Key.Escape);
        Check("an evening ends with a goodbye", await Soon(() => Find<GoodbyeScreen>(main).Any()));
        await Tap(Key.Escape);
        await Frames(4);
        Check("and out again", host.Stage == Phase.Ended);

        // ---- Both stop, and go on another day ----
        main.ShowTogether();
        await Frames(4);
        await Hit("OpenMatch");
        await Soon(() => Seen("Go") != null);
        host = Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion()).Session!;
        friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), sami, version: Main.Version));
        AddChild(friend);
        await Soon(() => friend.Session.Stage == Phase.Table && !Seen("Go")!.Disabled);
        await Frames(6);
        await Hit("Go");
        await Soon(() => main.BattleTogether is { Now.Tick: > 210 } && friend.Session.Stage == Phase.Playing, 90);
        battle = main.BattleTogether!;
        HideWorld(battle);
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("Leave");
        friend.Session.Dispose();
        friend.QueueFree();
        Check("who leaves is on the first screen", await Soon(() => Find<HomeScreen>(main).Any(h => !h.IsQueuedForDeletion()), 60));
        await Press("Your matches");
        await Frames(6);
        SaveHead kept = Find<SavesScreen>(main).Single(s => !s.IsQueuedForDeletion()).Chosen!.Head!;
        Check("the save knows the friends, and its large key says so", kept.IsForFriends && kept.Friends!.Any(f => f.Name == "Sami" && f.Print == sami.Print) && FindButton(main, "PLAY TOGETHER") != null && Seen("Alone") != null && Says_("Sami") && Fits() && Inside());
        Shoot("friends-saved");
        await Press("PLAY TOGETHER");
        Check("it stands still at the same moment", await Soon(() => main.BattleTogether is { Frozen: true } there && there.Now.Tick >= kept.Tick && !main.HasScreen, 90) && main.BattleTogether!.Now.Tick <= kept.Tick + 2, $"{main.BattleTogether?.Now.Tick} {kept.Tick}");
        battle = main.BattleTogether!;
        HideWorld(battle);
        host = battle.Together!;
        Check("no computer touches his army before it goes on", !battle.Match.IsLed(1) && host.PersonOf(1) is { Name: "Sami", Presence: Presence.Led });
        friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), sami, version: Main.Version));
        AddChild(friend);
        Check("he comes back to his army", await Soon(() => friend.Session is { Stage: Phase.Playing, Player: 1, Watches: false } && host.PersonOf(1)!.Presence == Presence.Here, 60) && friend.CameWith != null);
        Shoot("friends-went-on");
        await Tap(Key.P);
        int from = battle.Now.Tick;
        Check("and it goes on for both", await Soon(() => battle.Now.Tick > from + 40, 30) && !battle.Match.IsLed(1));
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("Leave");
        await Soon(() => Find<HomeScreen>(main).Any(h => !h.IsQueuedForDeletion()), 60);
        friend.Session.Dispose();

        // The next day he looks for it where he found his friend.
        kept = Saves.Shelf.List().First(s => s.Head?.IsForFriends == true && !s.Ended).Head!;
        await Press("PLAY TOGETHER");
        await Frames(6);
        Check("the match that was left stands on the page for playing together", Seen("HouseLeft") is { Disabled: false } && Seen("OpenMatch") != null && Fits() && Inside());
        Shoot("friends-left");
        await Hit("HouseLeft");
        Check("and one press brings it back to the same moment", await Soon(() => main.BattleTogether is { Frozen: true } there && there.Now.Tick >= kept.Tick && !main.HasScreen, 90) && main.BattleTogether!.Now.Tick <= kept.Tick + 2, $"{main.BattleTogether?.Now.Tick} {kept.Tick}");
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("Leave");
        await Soon(() => Find<HomeScreen>(main).Any(h => !h.IsQueuedForDeletion()), 60);

        bool Says_(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l).Contains(words)); // no text
    }

    /// <summary>A person without a picture: he takes every turn when it is there.</summary>
    private sealed partial class Mate(Session session) : Node
    {
        public Session Session => session;
        public bool Asleep { get; set; }
        /// <summary>His computer is slow: he has the match, but his world does not stand yet.</summary>
        public bool Builds { get; set; }
        private bool _built = true;
        /// <summary>He stays at the result of the last match.</summary>
        public bool Reads { get; set; }
        public Arrival? CameWith { get; private set; }
        private int _tick;

        public override void _Process(double delta)
        {
            if (Asleep) return;
            session.Look();
            if (!Reads) session.SitsDown();
            if (session.TakeArrival() is { } arrival) { (_tick, CameWith) = (arrival.Tick, arrival.State == null ? null : arrival); _built = false; }
            if (!_built && !Builds) { _built = true; session.Loaded(); }
            if (session.Stage == Phase.Table && !_sat && !session.Mine.Ready) session.Wish(session.Mine with { Ready = true });
            if (session.Stage == Phase.Playing) { _sat = true; while (session.Has(_tick)) session.Took(_tick++); }
        }

        private bool _sat;
    }
}
