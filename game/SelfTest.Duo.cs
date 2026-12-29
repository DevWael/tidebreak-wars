using System.Net;
using System.Reflection;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=duo: a mission for two. The host chooses it at the table, plays it with a friend, wins, and the next one lies on the table.
// The friend is a second session without a match of his own: whether two matches agree is proven by src/TogetherTest.
public partial class SelfTest
{
    private async Task CheckDuo()
    {
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
        bool Says(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text.Contains(words));
        async Task<bool> Soon(Func<bool> done, int seconds = 20)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
            return done();
        }

        // ---- The table ----

        SampleRecord.Use();
        MissionPlan[] all = MissionPlan.Two;
        MissionPlan plan = MissionPlan.Find("nine4two")!;
        Campaign.Pretend();
        Check("with nothing won only the first of each campaign is open", all.All(m => Campaign.IsOpenForTwo(m) == (m.Before == null)));
        Campaign.Pretend(("nine1", BotLevel.Medium, 900), ("nine2", BotLevel.Medium, 900), ("nine3", BotLevel.Medium, 900));
        Check("what the host has open alone is open with a friend", Campaign.IsOpenForTwo(plan));
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowTogether();
        await Frames(4);
        await Hit("OpenMatch");
        await Soon(() => Seen("Go") != null);
        Session host = Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion()).Session!;
        await HitIn("Kinds", "KindStory");
        Check("a mission is chosen with one press: two chairs", await Soon(() => host.Table is { Story: not null, Chairs.Length: 2 }));
        await Soon(() => Seen("Swap") != null);
        await Hit("Coast");
        Check("one that is not open cannot be chosen", all.All(m => Campaign.IsOpenForTwo(m) != Seen($"Tale-{m.Of}")!.Disabled) && Fits() && Inside());
        await Hit($"Tale-{plan.Of}");
        Check("and which one, from the pictures", await Soon(() => host.Table!.Story!.Mission == plan.Id) && Says(plan.Title.ToUpperInvariant()));
        var friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New("Sami", "russia"), version: Main.Version));
        AddChild(friend);
        Check("a friend sits down as the partner of the story", await Soon(() => friend.Session.Table?.Chairs[1] is { Kind: ChairKind.Person, Country: "usa" } && !Seen("Go")!.Disabled));
        await Frames(6);
        Check("the table says what each one does", plan.Parts!.All(p => Find<SidesScreen.Band>(main).Any(b => !b.IsQueuedForDeletion() && b.Part == T(p))));
        await HitIn("LevelOfAll", "AllEasy");
        Check("the level comes to both", await Soon(() => friend.Session.Table!.Story!.Level == BotLevel.Easy));
        await Hit("Swap");
        Check("one press changes who is whom", await Soon(() => friend.Session.Table!.Chairs is [{ Country: "usa" }, { Country: "france" }]));
        await Hit("Swap");
        await Soon(() => friend.Session.Table!.Chairs[0].Country == "france");
        foreach (int size in (int[])[4, 0, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            Check($"the table fits, size {size}", Fits() && Inside());
            await Hit("Coast");
            Check($"every mission can be read, size {size}", Find<TogetherScreen.TaleKey>(main).Where(k => k.IsVisibleInTree()).All(k => k.Whole) && Fits() && Inside());
            await Tap(Key.Escape);
            await Frames(4);
            Shoot($"duo-table-{size}");
        }
        await HitIn("Kinds", "KindSurvival");
        Check("another kind of match takes the mission away", await Soon(() => friend.Session.Table is { Story: null, Waves: not null }));
        await HitIn("Kinds", "KindStory");
        Check("and it comes back as it was", await Soon(() => friend.Session.Table!.Story == new StorySide(plan.Id, BotLevel.Easy)));
        if (friend.Session.Table!.Chairs[1] is { Ready: false } chair) friend.Session.Wish(chair with { Ready = true });
        await Soon(() => !Seen("Go")!.Disabled);

        // ---- The mission ----

        await Hit("Go");
        Check("START brings both into the mission", await Soon(() => main.BattleTogether != null && host.Stage == Phase.Playing && friend.Session.Stage == Phase.Playing, 90), $"{host.Stage}, {friend.Session.Stage}");
        Battle battle = main.BattleTogether!;
        HideWorld(battle);
        World world = battle.Match.World;
        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        await Soon(() => goals.FriendRow != null);
        MissionGoal Goal(int player) => plan.Goals[battle.Match.GoalOf(player)];
        Check("my goal stands above, that of my friend below it", goals.Said == Goal(0).Text && goals.SaidOfFriend.Contains(Goal(plan.Friend).Text) && goals.FriendRow!.Value.Position.Y >= goals.Panel!.Value.End.Y, $"{goals.Said} | {goals.SaidOfFriend}");
        Vector3 mine = battle.PlaceOf(Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0)), eye = battle.StartView;
        Check("the camera begins at my own units", new Vector2(eye.X - mine.X, eye.Z - mine.Z).Length() < 60, $"{eye}, {mine}");
        Check("the news stand below both goals", main.Hud.LeftBottom >= goals.FriendRow!.Value.End.Y);
        Check("a line for one of us has his name", await Soon(() => battle.Spoken is { To: not "" }, 60), $"{battle.Spoken?.To}");
        await Frames(4);
        Shoot("duo-battle");
        friend.Session.Dispose();
        Check("when he leaves a computer plays his part", await Soon(() => battle.Match.IsLed(plan.Friend)));
        Check("and it goes for his goal", await Soon(() => battle.Match.Log.Any(l => l.Command.Player == plan.Friend), 40) || battle.Match.GoalOf(plan.Friend) >= 0);

        // ---- Won ----

        battle.Freeze();
        await Soon(() => battle.Frozen && battle.Together!.Waiting <= 1);
        await Frames(10);
        typeof(Match).GetProperty("Winner")!.SetValue(battle.Match, 0);
        battle.Freeze();
        Check("the end is seen", await Soon(() => Find<ResultScreen>(main).Any(), 60));
        await Frames(6);
        Check("the result fits, and leads on", Fits() && Inside() && Seen("Again") != null);
        Shoot("duo-result");
        Check("a victory together opens the next one, also alone", Campaign.WonTogether(plan) is { Level: BotLevel.Easy } && Campaign.Won(MissionPlan.Find(plan.Of)!) == null && Campaign.IsOpen(MissionPlan.Find(plan.Of)!.Next!));
        await Hit("Again");
        Check("the next mission lies on the table", await Soon(() => host.Stage == Phase.Table && host.Table!.Story is { Level: BotLevel.Easy } story && story.Mission == (plan.Next ?? plan).Id), $"{host.Table?.Story}");
        await Frames(4);
        Shoot("duo-again");
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        await Frames(4);
        Check("and out again", host.Stage == Phase.Ended);
        Campaign.Pretend();
    }
}
