using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// --only=plans: the plan is drawn with the key and the mouse on the ground, on the small map, before the match and with a controller, and the allies follow it.
// --only=planstogether: a friend sees the line grow, at the table and in the match.
public partial class SelfTest
{
    /// <summary>The mouse goes along a line, with a button held.</summary>
    private async Task Stroke(params Vector2[] line)
    {
        Vector2 at = Window(line[0]);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Frames(2);
        Button(at, MouseButton.Left, true);
        await Frames(1);
        for (int n = 1; n < line.Length; n++)
            for (int s = 1; s <= 4; s++)
            {
                at = Window(line[n - 1].Lerp(line[n], s / 4f));
                Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                await Frames(1);
            }
        Button(at, MouseButton.Left, false);
        await Frames(2);
    }

    private static Vector2[] Circle(Vector2 middle, float reach) => [.. Enumerable.Range(0, 17).Select(n => middle + Vector2.FromAngle(n * Mathf.Tau / 16) * reach)];

    private async Task CheckPlans()
    {
        // Before the match: on the picture of the coast.
        MatchChoice.SetBases(true);
        await CheckPlansOnTheSetUp();
        MatchSetup setup = (MatchSetup.Teams(Seed, "Great Delta", "3v3", BotLevel.Hard, true) with { StartMoney = 0, MapKnown = true, Sea = SeaSpeed.LowWater }).With("germany", "usa", "france", "russia", "china", "iran");
        var loading = new LoadingScreen(setup, plans: true);
        main.Show(loading);
        await Frames(6);
        ChalkBoard board = Find<ChalkBoard>(loading).Single();
        Vector2 On(float x, float y) => board.GetGlobalRect().Position + board.Size * new Vector2(x, y);
        await Stroke(On(0.2f, 0.2f), On(0.5f, 0.45f));
        await Stroke(Circle(On(0.7f, 0.3f), board.Size.X * 0.1f));
        await Until(() => EarlyPlan.Mine.Count == 2, 120);
        Check("a line and a ring can be drawn while the world is built", EarlyPlan.Mine is [{ Kind: PlanKind.Go }, { Kind: PlanKind.Hold }], string.Join(", ", EarlyPlan.Mine));
        Shoot("plans-loading");
        await Stroke(On(0.3f, 0.7f), On(0.4f, 0.8f));
        await Stroke(On(0.4f, 0.7f), On(0.3f, 0.8f));
        await Frames(3);
        Check("two strokes make a cross", EarlyPlan.Mine is [_, _, { Kind: PlanKind.Avoid }]);
        await Click(On(0.5f, 0.5f), MouseButton.Right);
        Check("and the right button takes the last one back", EarlyPlan.Mine.Count == 2);
        Vector2 tip = EarlyPlan.Mine[0].Points[^1];

        Battle battle = main.StartMatch(setup);
        await Frames(6);
        HideWorld(battle);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        Minimap small = main.Hud!.Part<Minimap>();
        EarlyPlan.Give(battle);
        await Until(() => match.Plans.Count == 2 && battle.Sketches.All(s => s.Number > 0), 120);
        Check("what was drawn before the match lies on its ground", match.Plans.Count == 2 && EarlyPlan.Mine.Count == 0 && new Vector2(map.CentreX(match.Plans[0].Middle), map.CentreY(match.Plans[0].Middle)).DistanceTo(tip * 1000) < 4000, $"{match.Plans.Count}");
        Check("and every drawing is one line on the screen", battle.Sketches.Count == 2 && battle.Sketches.All(s => s.Line != null && s.Number > 0), string.Join(", ", battle.Sketches.Select(s => s.Number)));
        foreach (WarPlan old in match.Plans.ToArray()) match.Give(Match.Wipe(0, old.Number));
        await Until(() => match.Plans.Count == 0 && battle.Sketches.Count == 0, 240);
        Check("when they are gone nothing is left of them", match.Plans.Count == 0 && battle.Sketches.Count == 0, $"{match.Plans.Count}, {battle.Sketches.Count}");

        // With the key and the mouse.
        int home = map.Home(world.StartOf(1), Mover.Land), at = home + 20 * map.Width;
        battle.Paused = true;
        await Frames(3);
        for (int n = 0; n < 9; n++) world.Add(match.Own(1, Role.Tank), 1, at + n % 3 * 5 + n / 3 * 5 * map.Width);
        battle.Paused = false;
        await Frames(4);
        int place = map.Vents.Select(v => v.Cell).Where(c => map.NeverCloses(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, map.Front(world.StartOf(1)))).MinBy(c => Math.Abs(Math.Sqrt(map.Between(c, home)) - 300_000));
        battle.LookFrom(new Vector2(map.CentreX(place), map.CentreY(place)) / 1000, 150, 0);
        await Frames(4);
        Vector2 middle = battle.SignAt(battle.GroundOf(place))!.Value;
        int Drawn() => match.Log.Count(l => l.Command.Kind == OrderKind.Draw && l.Command.Player == Battle.Player && l.Command.Units.Length > 0);
        int before = Drawn();
        await Stroke(middle + new Vector2(-300, 0), middle);
        Check("without the key the mouse draws nothing", Drawn() == before && battle.Sketches.Count == 0);
        Hold(Key.Quoteleft, true);
        await Frames(2);
        Check("while the key is held the pointer is a piece of chalk", battle.Draws && Cursors.Now == Cursors.Shape.Chalk, $"{battle.Draws}, {Cursors.Now}");
        await Stroke(middle + new Vector2(-380, -40), middle + new Vector2(-180, -90), middle);
        Hold(Key.Quoteleft, false);
        await Until(() => match.Plans.Count == 1, 120);
        Check("a line is an arrow to its end", match.Plans is [{ Kind: PlanKind.Go } go] && map.Between(go.Middle, place) < 12_000L * 12_000, $"{match.Plans.Count}, {(match.Plans.Count > 0 ? Math.Sqrt(map.Between(match.Plans[0].Middle, place)) : -1)}");
        PlanPen pen = main.Hud.Part<PlanPen>();
        await Until(() => pen.Friends > 0, 900);
        Check("the ally who comes along has his sign on it", battle.Now.Plans is [{ Coming: 2 or 4 or 6 }] && pen.Friends > 0, $"{battle.Now.Plans.FirstOrDefault()}, {pen.Friends}");
        Shoot("plans-arrow");
        Hold(Key.Quoteleft, true);
        await Frames(2);
        await Click(middle + new Vector2(-180, -80), MouseButton.Right);
        Hold(Key.Quoteleft, false);
        await Until(() => match.Plans.Count == 0, 120);
        Check("the right button takes it back", match.Plans.Count == 0);
        Check("and nobody was sent anywhere by that", match.Log.All(l => l.Command.Player != Battle.Player || l.Command.Kind == OrderKind.Draw), string.Join(", ", match.Log.Where(l => l.Command.Player == Battle.Player).Select(l => l.Command.Kind).Distinct()));

        Hold(Key.Quoteleft, true);
        await Frames(2);
        await Stroke(Circle(middle, 130));
        await Stroke(middle + new Vector2(200, -80), middle + new Vector2(300, 20));
        await Stroke(middle + new Vector2(300, -80), middle + new Vector2(200, 20));
        // On the small map too.
        Vector2 corner = small.MapBox.Position;
        await Stroke(corner + small.MapBox.Size * new Vector2(0.3f, 0.3f), corner + small.MapBox.Size * new Vector2(0.6f, 0.5f));
        Hold(Key.Quoteleft, false);
        await Until(() => match.Plans.Count == 3, 120);
        Check("a ring, a cross and an arrow on the small map", match.Plans.Select(p => p.Kind).SequenceEqual([PlanKind.Hold, PlanKind.Avoid, PlanKind.Go]), string.Join(", ", match.Plans.Select(p => p.Kind)));
        await Frames(20);
        Shoot("plans-all");

        // A line under the hand is made anew whenever the hand moves: the longest one, across the whole coast, in no time that anybody feels.
        ChalkLine line = battle.Sketches[0].Line!;
        Vector2[] longest = [.. Enumerable.Range(0, 900).Select(n => new Vector2(100 + n * (map.Wide * 2f - 200) / 900, map.High + 150 * Mathf.Sin(n * 0.02f)))];
        double[] took = [.. Enumerable.Range(0, 20).Select(_ => { long from = System.Diagnostics.Stopwatch.GetTimestamp(); line.Shape(longest, null); return System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds; }).Order()];
        GD.Print($"the longest line: {took[10]:F1} ms, slowest {took[^1]:F1} ms");
        Check("the longest line is made in less than 6 ms", took[10] < 6, $"{took[10]:F1} ms, slowest {took[^1]:F1} ms");

        // The button on the screen, and Esc.
        await Click(main.Hud.Part<AllyPanel>().Keys[AllyPanel.Chalk].GetCenter(), MouseButton.Left);
        Check("the button gives the chalk without the key", battle.Draws);
        await Tap(Key.Escape);
        Check("Esc puts it away", !battle.Draws && !battle.Paused);
        await Click(main.Hud.Part<AllyPanel>().Keys[AllyPanel.Chalk].GetCenter(), MouseButton.Left);
        await Stroke(middle + new Vector2(-300, 150), middle + new Vector2(-60, 200));
        await Until(() => match.Plans.Count == 4, 240);
        Check("one drawing, and it is a pointer again", match.Plans.Count == 4 && !battle.Draws);

        // Whoever watches the replay with the eyes of the other side sees nothing of it.
        var seen = new List<PlanView>();
        match.ReadPlans(1, seen);
        Check("the other side sees nothing of it", seen.Count == 0);
        string[] forgotten = Battle.Forgotten();
        Check("the saves know of every field", forgotten.Length == 0, string.Join(", ", forgotten));

        // While the match waits a drawing has no number yet, and can be taken back all the same.
        await Tap(Key.P);
        await Until(() => battle.Frozen, 60);
        int[] numbers = [.. match.Plans.Select(p => p.Number)];
        Hold(Key.Quoteleft, true);
        await Frames(2);
        await Stroke(middle + new Vector2(-300, -200), middle + new Vector2(-100, -180));
        await Frames(30);
        Check("in a pause a line can be drawn", battle.Sketches.Any(s => s.Number < 0 && s.Kind == PlanKind.Go));
        await Click(middle + new Vector2(-200, -190), MouseButton.Right);
        Hold(Key.Quoteleft, false);
        await Tap(Key.P);
        await Until(() => !battle.Frozen, 60);
        await Frames(60);
        Check("and the right button takes back that one and no other", match.Plans.Select(p => p.Number).SequenceEqual(numbers), $"{string.Join(", ", numbers)}; {string.Join(", ", match.Plans.Select(p => p.Number))}");
        await Click(main.Hud.Part<AllyPanel>().Keys[AllyPanel.Chalk].GetCenter(), MouseButton.Left);
        await Click(middle + new Vector2(-300, -250), MouseButton.Right);
        await Frames(20);
        Check("with the chalk of the button the right button on empty ground only puts it away", !battle.Draws && match.Plans.Count == numbers.Length, $"{battle.Draws}, {match.Plans.Count}");

        // Alone against one there is nobody to plan with.
        battle = main.StartMatch(MatchSetup.Bases(Seed));
        await Frames(6);
        Hold(Key.Quoteleft, true);
        await Frames(3);
        Check("without an ally there is no chalk", !battle.CanDraw && !battle.Draws && !main.Hud!.Part<AllyPanel>().Keys.ContainsKey(AllyPanel.Chalk));
        Hold(Key.Quoteleft, false);

        // Survival: the way of the wave lies there already.
        battle = main.StartMatch(MatchSetup.Survive(Seed, "Storm Coast", BotLevel.Medium, friend: BotLevel.Hard));
        await Frames(6);
        HideWorld(battle);
        await Until(() => battle.Threats.Count > 0, 1200);
        Check("where the wave comes from lies on the ground as a line", battle.Threats.Count == battle.Now.Wave!.Groups.Length && battle.Threats.All(t => t.Points.Length >= 2), $"{battle.Threats.Count} of {battle.Now.Wave?.Groups.Length}");
        Shoot("plans-wave");
    }

    /// <summary>A part of --only=pad: the plan with a controller.</summary>
    private async Task CheckPadPlan()
    {
        Battle battle = main.StartMatch((MatchSetup.Teams(Seed, "Great Delta", "2v2", BotLevel.Easy, true) with { MapKnown = true, Sea = SeaSpeed.LowWater }).With("germany", "usa", "russia", "china"));
        HideWorld(battle);
        await Frames(6);
        Match match = battle.Match;
        Vector2 a = new(560, 380), b = new(860, 520);
        Vector2[] Around(Vector2 middle, float reach) => [.. Enumerable.Range(1, 12).Select(n => middle + Vector2.FromAngle(n * Mathf.Tau / 12) * reach)];
        async Task Chalk() { Check("the wheel has the chalk", await PadWheelTo(false, T("Draw a plan")) && battle.Draws, $"{battle.Draws}"); }
        async Task Line(Vector2 from, params Vector2[] places)
        {
            await PadTo(from);
            PadButton(JoyButton.A, true);
            await Frames(3);
            foreach (Vector2 place in places) await PadTo(place);
            PadButton(JoyButton.A, false);
            await Frames(3);
        }

        await Chalk();
        await Line(a, b);
        Check("after a line there is time for a second stroke", battle.Draws && match.Plans.Count == 0);
        await Until(() => match.Plans.Count == 1, 300);
        Vector3 tip = battle.GroundUnder(b)!.Value;
        Check("with the stick and the first button an arrow is drawn, and the chalk is put away", match.Plans is [{ Kind: PlanKind.Go } go] && !battle.Draws && match.World.Map.Between(go.Middle, battle.CellUnder(new Vector2(tip.X, tip.Z))) < 20_000L * 20_000, $"{string.Join(", ", match.Plans.Select(p => p.Kind))}, {battle.Draws}");
        await Chalk();
        await Line(a + new Vector2(110, 0), Around(a, 110));
        await Until(() => match.Plans.Count == 2, 300);
        Check("a ring too", match.Plans is [_, { Kind: PlanKind.Hold }], string.Join(", ", match.Plans.Select(p => p.Kind)));
        await Chalk();
        await Line(b + new Vector2(-70, -70), b + new Vector2(70, 70));
        await Line(b + new Vector2(70, -70), b + new Vector2(-70, 70));
        await Until(() => match.Plans.Count == 3, 300);
        Check("and a cross in two strokes", match.Plans is [_, _, { Kind: PlanKind.Avoid }], string.Join(", ", match.Plans.Select(p => p.Kind)));
        await PadShoot("pad-plan");
        await Chalk();
        await PadTap(JoyButton.B, 4);
        Check("B puts the chalk away", !battle.Draws && match.Plans.Any(p => p.Kind == PlanKind.Avoid)); // the arrow has done its work by now: the own units stand at its tip
        await Chalk();
        await PadTo(b);
        await PadTap(JoyButton.X, 4);
        await Until(() => match.Plans.All(p => p.Kind != PlanKind.Avoid), 120);
        Check("X takes back what is under the pointer and nothing else", match.Plans.Any(p => p.Kind == PlanKind.Hold) && match.Plans.All(p => p.Kind != PlanKind.Avoid), string.Join(", ", match.Plans.Select(p => p.Kind)));
        await PadTap(JoyButton.B, 4);
    }

    /// <summary>On the set-up with a friend: a line on the coast between the two sides, and a start place under it can still be pressed.</summary>
    private async Task CheckPlansOnTheSetUp()
    {
        MatchChoice.SetMap("Great Delta"); // no text
        MatchChoice.Arrange(0, 1, 1);
        main.ShowStart();
        await Done(() => CoastWork.IsReady(MatchChoice.Map));
        await Frames(6);
        ChalkBoard board = Find<ChalkBoard>(main).Single(b => b.IsVisibleInTree());
        Rect2 all = board.GetGlobalRect();
        using Image before = GetViewport().GetTexture().GetImage();
        await Stroke(all.Position + all.Size * new Vector2(0.4f, 0.45f), all.Position + all.Size * new Vector2(0.6f, 0.6f));
        await Until(() => EarlyPlan.Mine.Count == 1, 120);
        await Frames(4);
        Shoot("plans-setup");
        using Image after = GetViewport().GetTexture().GetImage();
        Vector2I middle = (Vector2I)Window(all.Position + all.Size * new Vector2(0.5f, 0.525f));
        bool seen = Enumerable.Range(-3, 7).Any(y => before.GetPixelv(middle + new Vector2I(0, y)) is var a && after.GetPixelv(middle + new Vector2I(0, y)) is var b && Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) > 0.25f);
        Check("on the set-up one draws on the coast and sees it", EarlyPlan.Mine is [{ Kind: PlanKind.Go }] && seen, $"{EarlyPlan.Mine.Count} {seen}");
        await Click(SeenKey("Start3")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(6);
        Check("a start place there can still be pressed, and the drawing stays", MatchChoice.Start == 2 && EarlyPlan.Mine.Count == 1, $"{MatchChoice.Start} {EarlyPlan.Mine.Count}");
        MatchChoice.SetStart(0, null);
        EarlyPlan.Forget();
    }

    private async Task CheckPlansTogether()
    {
        (Session host, Mate friend) = await SitWithFriend("Lena", "france");
        await HitKey("TeamForm");
        await HitKey("UsualSide");
        await SoonIs(() => friend.Session.Table!.Chairs[1].Team == 0 && friend.Session.Table.Chairs.Any(c => c.Kind == ChairKind.Computer));
        List<HandNote> heard = [];
        void Listen() { while (friend.Session.NextHand() is { } note) heard.Add(note); }
        ChalkBoard board = Find<ChalkBoard>(main).Last(b => b.IsVisibleInTree());
        Vector2 On(float x, float y) => board.GetGlobalRect().Position + board.Size * new Vector2(x, y);
        await Stroke(On(0.35f, 0.42f), On(0.6f, 0.55f));
        Check("at the table a friend sees the line while it is drawn, and then the drawing", await SoonIs(() => { Listen(); return heard.Any(n => n is { Act: HandAct.Lay, AtTable: true, Who: 0 }); }, 10) && heard.Any(n => n.Act == HandAct.Begin), string.Join(", ", heard.Select(n => n.Act)));
        friend.Session.ShowHand(HandAct.Lay, PlanKind.Go, [(3000, 3000), (5000, 4000)]);
        Check("and I see hers", await SoonIs(() => EarlyPlan.Theirs.Count == 1, 10));
        Shoot("plans-table");
        // She goes to the other side: what was hers is gone here, and she hears no more of mine.
        Chair hers = friend.Session.Table!.Chairs[1];
        friend.Session.Wish(hers with { Team = 1, Ready = false });
        Check("when she changes sides her drawing goes", await SoonIs(() => EarlyPlan.Theirs.Count == 0, 10) && EarlyPlan.Mine.Count == 1, $"{EarlyPlan.Theirs.Count}, {EarlyPlan.Mine.Count}");
        Listen();
        heard.Clear();
        friend.Session.Wish(friend.Session.Mine with { Team = 0 });
        Check("when she comes back she gets mine again", await SoonIs(() => { Listen(); return heard.Any(n => n is { Act: HandAct.Lay, AtTable: true }); }, 10));
        if (friend.Session.Mine is { Ready: false } chair) friend.Session.Wish(chair with { Ready = true });
        await SoonIs(() => !SeenKey("Go")!.Disabled);
        await Frames(6);
        await HitKey("Go");
        await SoonIs(() => main.BattleTogether is { Now.Tick: > 20 } && !main.HasScreen, 90);
        Battle battle = main.BattleTogether!;
        Match match = battle.Match;
        Check("my drawing from the table is an order of the match", await SoonIs(() => match.Plans.Count == 1 && match.Log.Any(l => l.Command.Kind == OrderKind.Draw), 10), $"{match.Plans.Count}");
        Check("everything of the table is put away", EarlyPlan.Mine.Count == 0 && EarlyPlan.Theirs.Count == 0);
        heard.Clear();
        Vector2 middle = GetViewport().GetVisibleRect().Size * new Vector2(0.42f, 0.5f);
        Hold(Key.Quoteleft, true);
        await Frames(2);
        await Stroke(middle, middle + new Vector2(200, 60), middle + new Vector2(320, -40));
        Hold(Key.Quoteleft, false);
        Check("in the match she sees my line grow", await SoonIs(() => { Listen(); return heard.Any(n => n is { Act: HandAct.Begin, AtTable: false, Who: 0 }) && heard.Any(n => n.Act == HandAct.Lift); }, 10), string.Join(", ", heard.Select(n => n.Act)));
        Check("and it becomes an order", await SoonIs(() => match.Plans.Count == 2, 10));
        // Hers: first the hand, then the order.
        Vector3 a = battle.GroundUnder(middle + new Vector2(-300, 120))!.Value, b = battle.GroundUnder(middle + new Vector2(-60, 200))!.Value;
        (int, int) Dm(Vector3 p) => ((int)(p.X * 10), (int)(p.Z * 10));
        friend.Session.ShowHand(HandAct.Begin, PlanKind.Go, [Dm(a), Dm(a.Lerp(b, 0.5f))]);
        friend.Session.ShowHand(HandAct.More, PlanKind.Go, [Dm(b)]);
        Check("her line grows on my ground, in her colour", await SoonIs(() => battle.Sketches.Any(s => s is { Hand: true, Player: 1, Points.Length: 3 }), 10));
        await Frames(4);
        Shoot("plans-hers");
        friend.Session.Give(Match.Draw(1, PlanKind.Go, [battle.CellUnder(new Vector2(a.X, a.Z)), battle.CellUnder(new Vector2(b.X, b.Z))]));
        friend.Session.ShowHand(HandAct.Lift, PlanKind.Go, []);
        Check("and stays as her arrow", await SoonIs(() => match.Plans.Any(p => p.Player == 1) && !battle.Sketches.Any(s => s.Hand) && battle.Sketches.Count(s => s.Player == 1) == 1, 10), string.Join(", ", battle.Sketches.Select(s => $"{s.Player} {s.Number} {s.Hand}")));
        // Her computer hangs, and all wait for her. What I draw meanwhile stays on the ground until the match has it.
        friend.Asleep = true;
        HideWorld(battle);
        for (int last = -1, n = 0; n < 8 && last != battle.Now.Tick; n++) { last = battle.Now.Tick; await SoonIs(() => false, 0.7f); } // until the last turns that came are played; after ten seconds in all a computer leads her army
        int stood = battle.Now.Tick;
        int[] mine = [battle.CellUnder(new Vector2(a.X, a.Z)), battle.CellUnder(new Vector2(b.X, b.Z + 60))];
        battle.LayPlan(PlanKind.Go, mine);
        await Frames(135); // more than six seconds for the picture
        bool waited = !match.Plans.Any(p => p.Cells.SequenceEqual(mine));
        Check("while all wait for a friend my new line stays", waited && battle.Sketches.Any(s => s.Number < 0 && s.Gone == null && s.Cells == mine), $"waited {waited}: {stood} to {battle.Now.Tick}, {string.Join(", ", battle.Sketches.Select(s => $"{s.Player} {s.Number} {s.Gone}"))}");
        friend.Asleep = false;
        Check("and then it is a plan, once", await SoonIs(() => match.Plans.Any(p => p.Player == 0 && p.Cells.SequenceEqual(mine)) && battle.Sketches.Count(s => s.Cells.SequenceEqual(mine)) == 1 && battle.Sketches.All(s => s.Number > 0), 15), string.Join(", ", battle.Sketches.Select(s => $"{s.Player} {s.Number}")));
        friend.Session.Give(Match.Wipe(1, match.Plans.First(p => p.Player == 0).Number));
        await Frames(60);
        Check("nobody takes back what another has drawn", match.Plans.Count(p => p.Player == 0) == 3);
        friend.QueueFree();
    }
}
