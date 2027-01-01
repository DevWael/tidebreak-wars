using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=newplayer: what a first-time player stumbled over (docs/player.md): the base attacked out of sight, a building that does not fit by a few metres,
// an order by the small map, where the enemy may be, and who has to be brought to the goal.
public partial class SelfTest
{
    private async Task CheckNewPlayer()
    {
        SampleRecord.Use();
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed, red: BotLevel.Easy) with { Boons = false });
        await Frames(6);
        HideWorld(battle);
        Settings.Set(Habit.Hints, false);
        World world = battle.Match.World;
        Map map = world.Map;
        int home = map.Home(world.StartOf(0), Mover.Land);
        Vector3 base_ = battle.GroundOf(home);
        TideClock call = main.Hud!.Part<TideClock>();
        Minimap small = main.Hud.Part<Minimap>();
        Vector2 Small(Vector3 place) => small.MapBox.Position + new Vector2(place.X, place.Z) * 1000 / new Vector2(Map.CentreX(Map.Width - 1), Map.CentreY(Map.Height * Map.Width - 1)) * small.MapBox.Size;

        // ---- The first picture ----

        Vector2 seen = battle.Camera.UnprojectPosition(base_), size = GetViewport().GetVisibleRect().Size;
        Check("the own main building stands on open ground at first, under no panel", new Rect2(100, 130, size.X - SteelConsole.Wide - 200, size.Y - 340).HasPoint(seen), $"{seen} of {size}");

        // ---- Where the enemy may be ----

        int unseen = Enumerable.Range(0, map.Plan.Starts.Length).Count(s => !battle.Now.Knows(map.Home(s, Mover.Land)));
        Check("the small map marks every start place that was not seen yet, and not the own", unseen > 0 && small.StartsShown == unseen && battle.Now.Knows(home), $"{small.StartsShown} of {unseen}");
        Shoot("newplayer-starts");

        // ---- The base is attacked out of sight ----

        Vector3 far = battle.GroundOf(map.Home(world.StartOf(1), Mover.Land));
        battle.LookAt(new Vector2(far.X, far.Z));
        await Frames(10);
        Check("nothing calls while nobody shoots", call.Hit == null);
        void Hit() => battle.Alerts.Own(battle.Alerts.Add(AlertKind.BaseAttacked, base_, type: battle.Base!.Command), battle.Base!.Command, base_);
        Hit();
        await Frames(6);
        Check("the base is attacked elsewhere: what is hit stands in the clock", call.Hit is { } box && new Rect2(Vector2.Zero, main.Hud.Size).Encloses(box), $"{call.Hit}");
        Shoot("newplayer-base");
        if (call.Hit is { } there) await Click(there.GetCenter(), MouseButton.Left);
        await Frames(20);
        Check("a press on it goes there, and then it is gone", battle.OnScreen(base_) && call.Hit == null, $"{call.Hit}");

        battle.LookAt(new Vector2(far.X, far.Z));
        Hit();
        await Frames(10);
        await Tap(Key.Space);
        await Frames(20);
        Check("and so does the key of the last event", battle.OnScreen(base_));
        battle.LookAt(new Vector2(far.X, far.Z));
        await Frames(10);
        int lost = world.Types.Find("fusion-plant");
        await Until(() => battle.Alerts.BaseHit == null, 200);
        battle.Alerts.Add(AlertKind.BaseAttacked, far, type: lost);
        await Frames(10);
        Check("the building of an ally does not call as if it were the own", call.Hit == null && battle.Alerts.BaseHit == null);
        battle.Alerts.Own(battle.Alerts.Add(AlertKind.BuildingLost, base_, type: lost), lost, base_);
        await Frames(10);
        Check("what is lost stands there too", call.Hit != null);
        Shoot("newplayer-lost");

        // ---- An order by the small map ----

        int[] tanks = [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == 0 && battle.Now.Kind[i] == Mover.Land && world.Types[battle.Now.Type[i]].Role is Role.Tank or Role.Scout or Role.Raider)];
        battle.SelectOnly(tanks[0]);
        await Frames(3);
        await Tap(Key.A);
        Check("the key of the attack waits for a place", battle.Pending != null);
        Vector3 goal = battle.GroundOf(map.Home(world.StartOf(1), Mover.Land));
        Vector3 before = battle.Camera.Position;
        await Click(Small(goal), MouseButton.Left);
        await Frames(12);
        Check("a click on the small map gives it there and leaves the view", battle.Pending == null && battle.Now.Moving[tanks[0]] && battle.Camera.Position.DistanceTo(before) < 1, $"{battle.Pending} {battle.Now.Moving[tanks[0]]} {battle.Camera.Position.DistanceTo(before):0.0}");

        // ---- A building slips to where it fits ----

        battle.LookAt(new Vector2(base_.X, base_.Z));
        battle.Paused = true;
        await Frames(10);
        int type = world.Types.Find("fusion-plant");
        int maker = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).Role == Role.Command);
        battle.Rest().Wait();
        battle.Match.Players[0].Queue.Add(new Job(type, world.IdOf(maker), battle.Match.PriceOf(0, type), 0, JobState.Ready));
        battle.Paused = false;
        await Until(() => battle.Base!.Jobs.Any(j => j.State == JobState.Ready), 150);
        battle.StartPlacing(type);
        Vector2 on = battle.Camera.UnprojectPosition(base_);
        Input.WarpMouse(Window(on));
        await Frames(30);
        // The answer comes between two ticks of the rules. Beside other programs that can take longer than 30 pictures.
        await Until(() => battle.PlaceState == Site.Fine && battle.PlaceCell != home, 120);
        long gap = battle.PlaceCell < 0 ? -1 : map.Between(battle.PlaceCell, home);
        Check("on the main building it slips beside it and says yes", battle.PlaceState == Site.Fine && gap > 0, $"{battle.PlaceState} {gap}");
        Shoot("newplayer-slip");
        // A yard needs wide deep water: from the land before it, it slips further.
        int yard = world.Types.Find("naval-yard");
        await Tap(Key.Escape);
        battle.Rest().Wait();
        int sea = Enumerable.Range(0, Map.Cells).Where(c => battle.Now.Knows(c) && battle.Match.CheckPlace(0, yard, c, false) == Site.Fine).DefaultIfEmpty(-1).MinBy(c => c < 0 ? 0 : map.Between(c, home));
        if (sea >= 0)
        {
            battle.Match.Players[0].Queue.Add(new Job(yard, world.IdOf(maker), battle.Match.PriceOf(0, yard), 0, JobState.Ready));
            await Until(() => battle.Base!.Jobs.Any(j => j.Type == yard && j.State == JobState.Ready), 150);
            Vector3 water = battle.GroundOf(sea), before40 = water + (base_ - water).Normalized() * 40;
            battle.LookAt(new Vector2(before40.X, before40.Z));
            battle.StartPlacing(yard);
            await Frames(10);
            Input.WarpMouse(Window(battle.Camera.UnprojectPosition(before40)));
            await Until(() => battle.PlaceState == Site.Fine, 20);
            Check("a yard slips from the land to the water 40 m away", battle.PlaceState == Site.Fine, $"{battle.PlaceState} {battle.PlaceSought}, {Math.Sqrt(map.Between(sea, battle.PlaceCell)) / 1000:0} m");
            Shoot("newplayer-yard");
            await Tap(Key.Escape);
            battle.Rest().Wait();
            battle.Match.Players[0].Queue.RemoveAll(j => j.Type == yard);
            await Until(() => battle.Base!.Jobs.Count == 1, 100);
        }
        else Check("there is water for a yard near this base", false);
        battle.StartPlacing(type);
        int tower = world.Types.Find("war-hangar");
        battle.Rest().Wait();
        battle.Match.Players[0].Queue.Add(new Job(tower, world.IdOf(maker), battle.Match.PriceOf(0, tower), 0, JobState.Waiting));
        await Until(() => battle.Base!.Jobs.Count == 2, 100);
        await Frames(10);
        Check("what waits shows the building that has no place yet", main.Hud.Part<BuildMenu>().WaitsFor.GetValueOrDefault(tower, -1) == type && main.Hud.Part<BuildMenu>().WaitsFor.Count == 1, $"{main.Hud.Part<BuildMenu>().WaitsFor.Count}");
        Shoot("newplayer-waits");
        battle.LookAt(new Vector2(far.X, far.Z));
        await Frames(30);
        await Until(() => battle.PlaceState is Site.TooFar or Site.Unseen, 120);
        Check("far from the base it stays under the mouse and says why", battle.PlaceState is Site.TooFar or Site.Unseen && battle.PlaceCell >= 0, $"{battle.PlaceState}");
        await Tap(Key.Escape);

        // ---- A press a moment before it is ready ----

        Check("no page stands before the match", !battle.Paused);
        battle.Rest().Wait();
        battle.Match.Players[0].Queue.Clear();
        await Until(() => battle.Base!.Jobs.Count == 0, 100);
        battle.LookAt(new Vector2(base_.X, base_.Z));
        // On every page, and also when one more waits behind it.
        type = battle.Base!.Offers(Tab.Defences).First(t => world.Types[t].IsBuilding);
        for (int n = 0; n < 4 && battle.Base!.Missing[type] is >= 0 and var missing; n++) { world.Add(missing, 0, home); battle.SkipTo(battle.Now.Tick + 20); await Frames(2); }
        battle.OpenPage(Tab.Defences);
        await Until(() => main.Hud.Part<BuildMenu>().Pictures.ContainsKey(type), 60);
        battle.Build(type, 2);
        await Until(() => battle.Base!.Jobs.Count(j => j.Type == type) == 2, 100);
        while (battle.Base!.Jobs.FirstOrDefault(j => j.Type == type, new JobView(-1, -1, default, 0, 0)) is { Type: >= 0, State: not JobState.Ready, TicksLeft: > 35 }) { battle.SkipTo(battle.Now.Tick + 5); await Frames(1); }
        await Click(main.Hud.Part<BuildMenu>().Pictures[type].GetCenter(), MouseButton.Left);
        int ordered = battle.Base!.Jobs.Count(j => j.Type == type) + battle.Waiting(type);
        await Until(() => battle.Placing == type, 200);
        Check("a press just before it is ready takes it up and orders no more", ordered == 2 && battle.Placing == type && battle.Base!.Jobs.Count(j => j.Type == type) == 2, $"{ordered} {battle.Placing} {battle.Base!.Jobs.Count}");
        await Tap(Key.Escape);
        // So it is as well when the money has run out shortly before.
        battle.CancelJob(type, 2);
        await Until(() => battle.Base!.Jobs.All(j => j.Type != type), 200);
        battle.Build(type);
        for (int n = 0; n < 400 && !battle.Base!.Jobs.Any(j => j.Type == type && j.Share >= 0.8f); n++) { battle.SkipTo(battle.Now.Tick + 5); await Frames(1); }
        battle.Rest().Wait();
        int had = battle.Match.Players[0].Money;
        battle.Match.Players[0].Money = 0;
        await Until(() => battle.Match.Players[0].Turn?.Type == type, 100); // the card goes on with the time until it is paid for: docs/arrive-together.md
        bool broke = battle.Match.Players[0].Turn?.Type == type;
        await Click(main.Hud.Part<BuildMenu>().Pictures[type].GetCenter(), MouseButton.Left);
        await Click(main.Hud.Part<BuildMenu>().Pictures[type].GetCenter(), MouseButton.Left);
        Check("also when the money is gone, and as often as it is pressed", broke && battle.Comes == type && battle.Base!.Jobs.Count(j => j.Type == type) + battle.Waiting(type) == 1, $"{broke} {battle.Comes} {battle.Base!.Jobs.Count(j => j.Type == type)} {battle.Waiting(type)}");
        battle.Rest().Wait();
        battle.Match.Players[0].Money = had;
        await Until(() => battle.Placing == type, 300);
        Check("and it is in the hand once the money is there again", battle.Placing == type, $"{battle.Placing}");
        await Tap(Key.Escape);

        // ---- An extractor in the hand over a vent that nobody holds ----

        int free = Enumerable.Range(0, map.Vents.Length).Where(v => battle.Now.Found[v] && battle.Now.Owner[v] < 0).DefaultIfEmpty(-1).MinBy(v => v < 0 ? 0 : map.Between(map.Vents[v].Cell, home));
        int extractor = world.Types.Find("brine-extractor");
        Check("a free vent is known", free >= 0);
        if (free >= 0)
        {
            battle.Build(extractor);
            for (int n = 0; n < 60 && !battle.Base!.Jobs.Any(j => j.Type == extractor && j.State == JobState.Ready); n++) { battle.SkipTo(battle.Now.Tick + Tide.TicksPerSecond); await Frames(1); }
            battle.StartPlacing(extractor);
            Vector3 vent = battle.VentPlace(free);
            battle.LookAt(new Vector2(vent.X, vent.Z));
            await Frames(8);
            Vector2 over = Window(battle.Camera.UnprojectPosition(vent));
            Input.WarpMouse(over);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = over, GlobalPosition = over });
            await Frames(8);
            battle.OpenPage(Tab.Structures);
            await Frames(8);
            bool none = battle.FreeVent() == null;
            Check("its card says at once whether a vent is free for it", main.Hud!.Part<BuildMenu>().NoVent == (none ? extractor : -1), $"{none} {main.Hud!.Part<BuildMenu>().NoVent}");
            await Until(() => battle.PlaceState == Site.NeedsVent, 120);
            Check("it is refused there", battle.Placing == extractor && battle.PlaceState == Site.NeedsVent, $"{battle.Placing} {battle.PlaceState}");
            Shoot("newplayer-free-vent");
            await Tap(Key.Escape);
        }

        // ---- Tanks are sent to where they can never stand ----

        bool IsFar(int c) => Enumerable.Range(-9, 19).All(y => Enumerable.Range(-9, 19).All(x => { int o = c + y * Map.Width + x; return o < 0 || o >= Map.Cells || !map.EverOpen(Mover.Land, o); })); // 18 m to all sides
        int deep = Enumerable.Range(0, Map.Cells).Where(c => map.Has(c) && !map.EverOpen(Mover.Land, c)).OrderBy(c => map.Between(c, home)).FirstOrDefault(IsFar, -1);
        battle.Paused = true;
        await Frames(4);
        battle.Rest().Wait();
        int tank = world.Add(world.Types.Find("halberd"), 0, Enumerable.Range(0, Map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c)).MinBy(c => map.Between(c, deep)));
        battle.Paused = false;
        await Until(() => battle.Now.Knows(deep) && tank < battle.Now.Count && battle.Now.Alive[tank], 200);
        Check("there is deep water that he knows", deep >= 0 && battle.Now.Knows(deep));
        if (deep >= 0)
        {
            battle.Selected.Clear();
            battle.Selected.Add(tank);
            Vector3 water = battle.GroundOf(deep);
            battle.LookAt(new Vector2(water.X, water.Z));
            await Frames(10);
            PointerAdvice advice = main.Hud.Part<PointerAdvice>();
            Vector2 mouse = battle.Camera.UnprojectPosition(water);
            for (int n = 0; n < 40 && !advice.Said.Contains(T("no way there")); n++)
            {
                Vector2 at = Window(mouse + new Vector2(n % 2, 0));
                Input.WarpMouse(at);
                Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                await Frames(3);
            }
            Check("the pointer says that there is no way for them", advice.Said.Contains(T("no way there")), advice.Said);
            Shoot("newplayer-no-way");
        }

        // ---- Own soldiers fall where nobody looks ----

        battle.LookAt(new Vector2(base_.X, base_.Z));
        battle.Paused = true;
        await Frames(10);
        battle.Rest().Wait();
        int near = map.Home(world.StartOf(1), Mover.Land), spot = Enumerable.Range(0, Map.Cells).Where(c => map.CanPark(Mover.Land, c)).MinBy(c => map.Between(c, near)), men = -1;
        for (int n = 0; n < 3; n++) { men = world.Add(battle.Match.Own(0, Role.Rifles), 0, spot + n); world.Health[men] = 100; }
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == 0 && map.Between(world.CellOf(i), near) < 10_000_000_000L) world.Health[i] = 100;
        for (int n = 0; n < 3; n++) world.Add(world.Types.Find("halberd"), 1, Enumerable.Range(0, Map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.Between(c, spot) > 400_000_000L * (n + 1)).MinBy(c => map.Between(c, spot)));
        battle.Paused = false;
        Alert? Fallen() => battle.Alerts.Newest.FirstOrDefault(a => a.Kind == AlertKind.Lost && battle.Alerts.Clock - a.OwnAt < 2);
        await Until(() => Fallen() != null, 400);
        Check("the small map beats where they fell", !battle.OnScreen(base_ with { X = far.X, Z = far.Z }) && Fallen() is { } fell && new Vector2(fell.OwnPlace.X, fell.OwnPlace.Z).DistanceTo(new Vector2(far.X, far.Z)) < 120, $"{Fallen()?.OwnPlace} {far}");
        await Frames(3);
        Shoot("newplayer-fallen");

        // ---- The main building of the enemy falls before the eyes of the player ----

        var told = new List<string>();
        battle.Announced += (text, _) => told.Add(text);
        int theirs = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 1 && world.TypeOf(i).Role == Role.Command);
        battle.Paused = true;
        await Frames(4);
        battle.Rest().Wait();
        for (int n = 0; n < 3; n++) world.Add(world.Types.Find("halberd"), 0, Enumerable.Range(0, Map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.Between(c, near) > 900_000_000L + n * 300_000_000L).MinBy(c => map.Between(c, near)));
        world.Health[theirs] = 100;
        battle.Paused = false;
        await Until(() => told.Count > 0, 400);
        Check("that is written", told.Count > 0, string.Join(" / ", told));

        // ---- Who has to be brought there ----

        MissionPlan plan = MissionPlan.Find("xii1")!;
        battle = main.StartMatch(plan.Setup(BotLevel.Easy, plan.Players[0].Base ? BotLevel.Easy : null));
        await Done(() => !battle.Paused);
        HideWorld(battle);
        battle.Pilot = new MissionPilot(battle.Match).Think;
        bool Waits() => battle.Now.Duty is { Ward: >= 0 } duty && battle.Now.Alive[duty.Ward];
        while (!Waits() && battle.Match.Winner < 0) { battle.SkipTo(battle.Match.World.Tick + 40); await Frames(1); }
        battle.Pilot = null;
        Check("the goal knows who has to be brought", Waits());
        if (!Waits()) return;
        int ward = battle.Now.Duty!.Ward;
        battle.SelectAll(null);
        battle.Selected.Clear();
        await Until(() => !battle.Now.Moving[ward], 400);
        await Frames(4);
        Shoot("newplayer-ward");
        GoalPanel goals = main.Hud!.Part<GoalPanel>();
        await Click(goals.Panel!.Value.GetCenter(), MouseButton.Left);
        await Frames(12);
        Check("a press on the goal takes them and looks there", battle.Selected.Contains(ward) && battle.OnScreen(battle.Now.Place[ward]), $"{battle.Selected.Count}");
        Shoot("newplayer-ward-taken");
        await CheckBane();
    }

    /// <summary>A lost match says what destroyed most of the army and what answers it. A computer gives his orders.</summary>
    private async Task CheckBane()
    {
        SampleRecord.Use();
        Battle battle = main.StartMatch(MatchSetup.Bases(4, red: BotLevel.Hard));
        HideWorld(battle);
        battle.Pilot = new Builder(battle.Match, Battle.Player, BotLevel.Easy, 5).Think;
        battle.SkipTo(int.MaxValue);
        ResultScreen? Page() => main.ScreenNow as ResultScreen;
        await Until(() => Page() is { BaneShown.Killer: >= 0 }, 3000);
        Catalogue types = battle.Match.World.Types;
        (int killer, int answer) = Page()?.BaneShown ?? (-1, -1);
        Check("a lost match says what destroyed most of the army and what answers it", battle.Match.Winner == 1 && killer >= 0 && answer >= 0 && types.GunFor(answer, killer) != null, killer < 0 ? $"winner {battle.Match.Winner}" : $"{types[killer].Id} {(answer < 0 ? "-" : types[answer].Id)}");
        await Frames(90);
        Check("and the page still fits", Fits() && Inside());
        Shoot("newplayer-lost");
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(10);
        Check("also with the largest text", Fits() && Inside());
        Shoot("newplayer-lost-large");
        Video.Set(Setting.InterfaceSize, 2);
    }
}
