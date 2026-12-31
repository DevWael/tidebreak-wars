using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=race: a sharp battle for all, from the table into the battle and back, twice, with a friend who is a second session in this program.
// --only=signs: the little signs between friends in a match, by key, wheel and small map.
public partial class SelfTest
{
    private Button? SeenKey(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
    /// <summary>Opens a field, a window or the panel of a player, and presses something in it.</summary>
    private async Task HitIn(string opens, string name) { await HitKey(opens); await HitKey(name); }
    /// <summary>Another kind of match: the first row of the rules.</summary>
    private async Task HitKind(string name) { await HitKey("Rules"); await HitIn("RuleKindField", name); await Press("Done"); await Frames(4); }
    /// <summary>What the key of the rules says about the kind of match.</summary>
    private string KindNow => SeenKey("Rules")?.GetMeta(ChoiceScreen.Stands).AsString() ?? "";
    private async Task HitKey(string name) { await Click(SeenKey(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
    private async Task<bool> SoonIs(Func<bool> done, int seconds = 20)
    {
        for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
        return done();
    }

    private async Task<(Session Host, Mate Friend)> SitWithFriend(string name, string country)
    {
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowTogether();
        await Frames(4);
        await HitKey("OpenMatch");
        await SoonIs(() => SeenKey("Go") != null);
        Session host = Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion()).Session!;
        var friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New(name, country), version: Main.Version));
        friend.Session.Breathe(); // one picture can take ten seconds here
        AddChild(friend);
        await SoonIs(() => friend.Session.Stage == Phase.Table && !SeenKey("Go")!.Disabled);
        await Frames(6);
        return (host, friend);
    }

    private async Task CheckRace()
    {
        SampleRecord.Use();
        Campaign.PretendStars();
        Evenings.Clear();
        Battle? Now() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        bool Says(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Contains(words));
        (Session host, Mate friend) = await SitWithFriend("Sami", "germany");
        Session his = friend.Session;

        // ---- The table ----

        await HitKind("KindSharp");
        Check("one key makes it a sharp battle for all", await SoonIs(() => his.Table!.Race != null) && await SoonIs(() => KindNow == "Sharp battle"));
        MissionPlan plan = MissionPlan.Find("bridge")!;
        await HitKey("Coast");
        Check("its name opens all twelve, and every one can be read", Find<TogetherScreen.TaleKey>(main).Where(k => k.IsVisibleInTree()) is var pictures && pictures.Count() == 12 && pictures.All(k => k.Whole) && Fits() && Inside());
        await HitKey($"Sharp{plan.Number}");
        Check("and one of twelve pictures which one", await SoonIs(() => his.Table!.Race == plan.Id && Says(plan.Title.ToUpperInvariant())));
        await HitKey("Rules");
        Check("its rules are its own: only another kind of match can be chosen", SeenKey("RuleKindField") != null && !Find<PanelContainer>(main).Any(r => r.IsVisibleInTree() && r.Name == "RuleSea"));
        await Press("Done");
        await Frames(4);
        Check("nobody has to choose a team or a place", Find<SidesScreen.Band>(main).All(b => b.IsQueuedForDeletion() || !b.HasDisc) && SeenKey("AddComputer") == null && SeenKey("AddPerson") != null);
        foreach (int size in (int[])[4, 0, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            Check($"the table fits, size {size}", Fits() && Inside());
            await HitKey("Coast");
            Check($"every battle can be read, size {size}", Find<TogetherScreen.TaleKey>(main).Where(k => k.IsVisibleInTree()).All(k => k.Whole) && Fits() && Inside());
            await Tap(Key.Escape);
            await Frames(4);
            Shoot($"race-table-{size}");
        }
        await HitKind("KindBases");
        Check("another kind of match ends the choice", await SoonIs(() => his.Table!.Race == null && SeenKey("TeamForm") != null));
        await HitKind("KindSharp");
        Check("and it comes back as it was", await SoonIs(() => his.Table!.Race == plan.Id));
        his.Wish(his.Table!.Chairs[his.Chair] with { Ready = true });
        await SoonIs(() => !SeenKey("Go")!.Disabled);
        await Frames(6);

        // ---- The battle ----

        await HitKey("Go");
        Check("START brings all into it", await SoonIs(() => his.Races && host.Races && main.Racing == host));
        his.BeInRace(RacerState.Plays);
        Check("the clock runs when all stand in it", await SoonIs(() => Now() is { Paused: false } && !main.HasScreen, 60) && await SoonIs(() => host.Race is { Runs: true }), $"{host.Race?.Runs}");
        Battle battle = Now()!;
        Check("it is a battle of its own, without turns", battle.Together == null && battle.Race == host && battle.Mission!.Id == plan.Id && host.Stage == Phase.Table && !battle.CanSave);
        RacePanel panel = main.Hud!.Part<RacePanel>();
        his.Try(2, 187);
        Check("the list shows what the friend has", await SoonIs(() => host.Race!.Ranked.First() is { Name: "Sami", Stars: 2, Seconds: 187 }) && await SoonIs(() => panel.Panel != null));
        await Frames(20);
        Check("it lies below the goal and its stars", panel.Panel!.Value.Position.Y >= main.Hud.LeftBottom && Fits());
        Shoot("race-battle");
        await Tap(Key.Escape);
        await Frames(4);
        Check("the menu has no saves here", !Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Text == "SAVE") && Find<Button>(main).Any(b => b.IsVisibleInTree() && b.Text == "BACK TO THE TABLE"));
        Check("a race is not saved: the key says it and is red", Find<PauseScreen>(main).Single().Ends is { Says: "This match is not saved", Red: true } && Fits() && Inside(), $"{Find<PauseScreen>(main).Single().Ends}");
        Shoot("race-pause");
        await Tap(Key.Escape);
        await Tap(Key.R);
        Check("R begins anew, and he is still in the race", await SoonIs(() => Now() is { Paused: false } next && next != battle, 40) && Now()!.Race == host && host.Races);

        // ---- Won ----

        Battle again = Now()!;
        HideWorld(again);
        again.Paused = true;
        await Frames(3);
        typeof(Match).GetProperty("Winner")!.SetValue(again.Match, 0);
        again.Paused = false;
        if (again.Frozen) again.Freeze();
        Check("a victory is told to all at once", await SoonIs(() => his.Race!.List.First(r => r.Name != "Sami").Stars > 0, 40), $"{again.Match.Stars}");
        await SoonIs(() => SeenKey("Home") != null);
        await Frames(6);
        Check("the result has the list and leads back or anew, nowhere else", SeenKey("Again") != null && SeenKey("Onward") == null && SeenKey("Missions") == null && Fits() && Inside() && Find<RaceBoard>(main).Any());
        Shoot("race-result");
        Check("his stars are his own too", Campaign.StarsOf(plan) != 0);

        // ---- Back at the table, while the others play ----

        await HitKey("Home");
        Check("who is done sits at the table and sees the clock", await SoonIs(() => SeenKey("Go") is { Text: "JOIN" }) && main.Racing == null && host.Race is { Over: false } && !host.Races);
        await Frames(6);
        Shoot("race-waits");
        await HitKey("Go");
        Check("and can go in again", await SoonIs(() => host.Races && Now() is { Paused: false } && !main.HasScreen, 60));
        his.BeInRace(RacerState.Sits);
        await Frames(4);
        await Tap(Key.Escape);
        await Frames(4);
        await Press("BACK TO THE TABLE");
        Check("nobody plays any more, so it is over, and the first has a cup", await SoonIs(() => host.Race is { Over: true } && his.Evening is { Games.Length: 1 } evening && evening.Games[0].Won.Length == 1 && evening.Games[0].Way == Way.Sharp), $"{host.Race?.Over}, {his.Evening?.Games.Length}");
        await SoonIs(() => Find<SidesScreen.Band>(main).Any(k => !k.IsQueuedForDeletion() && k.Won?.Invoke().Number == 1));
        await Frames(50);
        Check("the evening is kept, and all are ready for the next match", Evenings.All.FirstOrDefault()?.Id == host.Evening!.Id && host.Table!.Missing == null && SeenKey("Go") is { Text: "START", Disabled: false } && Fits() && Inside());
        Shoot("race-over");

        // ---- The clock ends it ----

        await HitKey("Go");
        await SoonIs(() => Now() is { Paused: false } && !main.HasScreen, 60);
        his.BeInRace(RacerState.Plays);
        await SoonIs(() => host.Race is { Runs: true });
        object referee = typeof(Session).GetField("_referee", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(host)!;
        referee.GetType().GetField("_raceEnds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(referee, System.Environment.TickCount64 + 2500);
        Check("when the clock is over all sit at the table", await SoonIs(() => host.Race is { Over: true } && SeenKey("Go") is { Text: "START" } && Now() == null, 30));
        Check("and without a star there is no cup", host.Evening!.Games.Length == 1);
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        await Frames(4);
        Check("and out again", host.Stage == Phase.Ended);
        his.Dispose();
        Campaign.PretendStars();
        Evenings.Clear();
    }

    private async Task CheckSigns()
    {
        string[] forgotten = Battle.Forgotten();
        Check("the saves know of every field", forgotten.Length == 0, string.Join(", ", forgotten));
        main.Preview("orders"); // no text
        await Frames(5);
        await SoonIs(() => Find<SettingsScreen>(main).Any());
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(6);
            Find<SettingsScreen>(main).Last().OpenKeys(Act.Signs);
            await Frames(5);
            Check($"the key can be changed in the settings, and its name fits, size {size}", Fits() && Inside() && Keys.Find(new Combo(Key.Quoteleft, Shift: true)) == Act.Signs);
            Shoot($"signs-settings-{size}");
        }
        (Session host, Mate friend) = await SitWithFriend("Lena", "france");
        await HitKey("TeamForm");
        await HitKey("UsualSide");
        await SoonIs(() => friend.Session.Table!.Chairs[1].Team == 0 && friend.Session.Table.Chairs.Any(c => c.Kind == ChairKind.Computer));
        if (friend.Session.Table!.Chairs[1] is { Ready: false } chair) friend.Session.Wish(chair with { Ready = true });
        await SoonIs(() => !SeenKey("Go")!.Disabled);
        await Frames(6);
        await HitKey("Go");
        await SoonIs(() => main.BattleTogether is { Now.Tick: > 20 } && !main.HasScreen, 90);
        Battle battle = main.BattleTogether!;
        SignMarks marks = main.Hud!.Part<SignMarks>();
        SignWheel wheel = main.Hud.Part<SignWheel>();
        Minimap map = main.Hud.Part<Minimap>();
        List<FriendSign> heard = [];
        async Task<bool> Hears(SignKind kind) => await SoonIs(() => { while (friend.Session.NextSign() is { } sign) heard.Add(sign); return heard.Count > 0 && heard[^1].Kind == kind; }, 5);
        async Task Wait() { for (ulong until = Time.GetTicksMsec() + 1100; Time.GetTicksMsec() < until;) await Frames(1); }
        Vector2 middle = GetViewport().GetVisibleRect().Size * new Vector2(0.45f, 0.5f);
        int Logged() => battle.Match.Log.Count(l => l.Command.Player < 2);

        Check("a friend is there to see signs", battle.CanSign && host.HasFriend);
        await Point(middle);
        await Tap(Key.Quoteleft);
        Check("a quick press shows the place under the mouse", await Hears(SignKind.Look) && battle.FriendSigns.Count == 1);
        Vector3 wanted = battle.GroundUnder(middle)!.Value, shown = battle.FriendSigns[0].Place;
        Check("where the mouse is", new Vector2(wanted.X - shown.X, wanted.Z - shown.Z).Length() < 3, $"{wanted}, {shown}");
        await Tap(Key.Quoteleft);
        await Frames(3);
        Check("not twice in a second", !await Hears(SignKind.Help) && heard.Count == 1);
        await Wait();

        await Point(middle);
        Hold(Key.Shift, true); Hold(Key.Quoteleft, true, shift: true);
        await Frames(10);
        Check("held it opens a wheel", wheel.Wheel != null);
        await Point(middle + new Vector2(80, 0));
        await Frames(3);
        Shoot("signs-wheel");
        Hold(Key.Quoteleft, false, shift: true); Hold(Key.Shift, false);
        Check("and letting go gives what the mouse points at", await Hears(SignKind.Attack) && wheel.Wheel == null);
        await Frames(10);
        Check("it is on the ground and on the small map", marks.Shown == 1 && map.SignsShown == 1, $"{marks.Shown}, {map.SignsShown}");
        await Wait();
        await Point(middle);
        Hold(Key.Shift, true); Hold(Key.Quoteleft, true, shift: true);
        await Frames(10);
        Hold(Key.Quoteleft, false, shift: true); Hold(Key.Shift, false);
        await Frames(3);
        Check("in the middle it gives nothing", !await Hears(SignKind.Look));
        await Point(map.MapBox.GetCenter());
        await Tap(Key.Quoteleft);
        Vector3 centre = new(battle.Map.Wide, 0, battle.Map.High);
        Check("it works on the small map too", await Hears(SignKind.Look) && battle.FriendSigns[0].Place is var at && new Vector2(at.X - centre.X, at.Z - centre.Z).Length() < 12, $"{battle.FriendSigns.FirstOrDefault()?.Place}, {centre}");

        // Theirs, and the answer.
        Vector3 there = battle.GroundUnder(middle + new Vector2(-240, 60))!.Value;
        friend.Session.Show(SignKind.Help, (int)(there.X * 1000), (int)(there.Z * 1000));
        Check("the sign of a friend comes in his colour", await SoonIs(() => battle.FriendSigns.Any(s => s.Sign is { Player: 1, Kind: SignKind.Help })));
        await Wait();
        await Point(middle);
        Hold(Key.Shift, true); Hold(Key.Quoteleft, true, shift: true);
        await Frames(10);
        await Point(middle + new Vector2(0, 90));
        await Frames(2);
        Hold(Key.Quoteleft, false, shift: true); Hold(Key.Shift, false);
        Check("thanks goes to where he asked", await Hears(SignKind.Thanks) && heard[^1] is var thanks && Math.Abs(thanks.X / 1000f - there.X) < 2 && Math.Abs(thanks.Y / 1000f - there.Z) < 2, $"{heard[^1]}, {there}");
        await Frames(16);
        Shoot("signs-answer");
        friend.Session.Show(SignKind.Thanks, -1, -1);
        Check("without a place his flag says it", await SoonIs(() => wheel.CardsShown == 1));
        await Frames(6);
        Shoot("signs-thanks");
        Check("nothing of it is in the match", Logged() == 0, $"{Logged()}");
        Check("they go by themselves", await SoonIs(() => battle.FriendSigns.Count == 0, 15));
        friend.Session.Dispose();
        await SoonIs(() => battle.Match.IsLed(1));
        await Tap(Key.Quoteleft);
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        await Frames(3);
        main.ShowHome();
        await Frames(3);

        async Task Point(Vector2 place) { place = Window(place); Input.WarpMouse(place); Input.ParseInputEvent(new InputEventMouseMotion { Position = place, GlobalPosition = place }); await Frames(2); }
    }
}
