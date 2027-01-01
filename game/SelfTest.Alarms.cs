using System.Reflection;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=alarms: four causes at once and only the first has colour, then the next one; how much ground is free; the leaves of a long page.
public partial class SelfTest
{
    private async Task CheckAlarms()
    {
        SampleRecord.Use();
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed, red: BotLevel.Easy) with { Boons = true });
        await Frames(6);
        HideWorld(battle);
        Settings.Set(Habit.Hints, false);
        World world = battle.Match.World;
        Map map = world.Map;
        Alarms alarms = main.Hud!.Alarms;
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        int home = map.Home(0, Mover.Land), theirs = map.Home(1, Mover.Land);
        int Type(string id) => world.Types.Find(id);
        async Task Quietly(Action change)
        {
            battle.Paused = true;
            await Frames(3);
            battle.Rest().Wait(); // the last tick may still be on its way
            change();
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2, 60);
            await Frames(8);
        }
        int Build(string id, byte player, int near)
        {
            int type = Type(id), cell = Enumerable.Range(0, Map.Cells).Where(c => world.CanPlace(type, c)).MinBy(c => map.Between(c, near));
            return world.Add(type, player, cell);
        }
        // What the parts of the screen painted with colour in the last pictures, and what they painted at all.
        async Task<(Alarm[] Lit, Alarm[] Asked)> Seen()
        {
            await Frames(8);
            alarms.Lit.Clear();
            alarms.Asked.Clear();
            await Frames(10);
            return ([.. alarms.Lit], [.. alarms.Asked]);
        }

        // The weapon of the enemy will be ready 40 seconds after the sea has begun to come.
        int then = Tide.Cycle + Tide.RisingAt + 5 * Tide.TicksPerSecond;
        battle.SkipTo(Math.Max(battle.Now.Tick, then + 40 * Tide.TicksPerSecond - Power.FirstCharge));
        int silo = -1, tank = -1;
        await Quietly(() => { Build("fusion-plant", 1, theirs); Build("fusion-plant", 1, theirs); silo = Build("missile-silo", 1, theirs); });
        TideClock clock = main.Hud.Part<TideClock>();
        (Alarm[] early, _) = await Seen();
        Check("before its last minute the weapon is one grey sign with its time at the end of the clock", clock.Box.Size.X == clock.Main.Size.X + TideClock.Column && alarms.Weapon == null && early.All(l => l.Kind != AlarmKind.Weapon) && main.Hud.Part<PowerPanel>().TipAt(new Vector2(clock.Box.End.X - TideClock.Column / 2, 40)) != null, $"{clock.Box}, lit {string.Join(" ", early)}");
        battle.SkipTo(then);
        int[] works = [];
        await Quietly(() =>
        {
            int flat = Enumerable.Range(0, Map.Cells).Where(c => map.CanPark(Mover.Land, c) && !map.IsClosed(Mover.Land, c, world.Tick) && map.UntilClosed(Mover.Land, c, world.Tick) is > 300 and < 70 * Tide.TicksPerSecond).MinBy(c => map.Between(c, home));
            tank = world.Add(Type("halberd"), 0, flat);
            world.Stances[tank] = Stance.HoldGround; // it stays: others with nothing to do leave as soon as the water is there
            works = [Build("war-hangar", 0, home), Build("war-hangar", 0, home), Build("war-hangar", 0, home)];
        });
        void Attacked() => battle.Alerts.Add(AlertKind.Attacked, battle.GroundOf(home), tank, Type("halberd"));
        Attacked();
        await Frames(4);
        AlarmKind[] wanted = [AlarmKind.Weapon, AlarmKind.Sea, AlarmKind.Attack, AlarmKind.Power];
        Check("four causes call at once, the gravest first", alarms.Calls.Select(c => c.Kind).SequenceEqual(wanted), string.Join(" ", alarms.Calls));
        (Alarm[] lit, Alarm[] asked) = await Seen();
        Check("only the first has colour, and all others stand on the screen in grey", lit.Length == 1 && lit[0].Kind == AlarmKind.Weapon && wanted.All(w => asked.Any(a => a.Kind == w)), $"lit {string.Join(" ", lit)}, all {string.Join(" ", asked)}");
        string[] moves = await Moving(battle);
        Check("only the clock with its alarm moves, all other panels are still", moves is [nameof(TideClock)], string.Join(" ", moves));
        Shoot("alarms-four");
        Check("the weapon in its last minute stands in the clock, with no second sign beside it", clock.Box.Size.X == clock.Main.Size.X && alarms.Weapon != null, $"{clock.Box} {clock.Main}");
        Check("the grey one can be pressed", clock.TipAt(clock.Main.Position + new Vector2(420, 24)) != null);
        await CheckGround(battle);

        // What is hit where the player looks hides no weapon, and what is hit elsewhere no time.
        Vector3 hangar = battle.Now.Place[works[0]], enemy = battle.GroundOf(theirs);
        battle.LookAt(new Vector2(hangar.X, hangar.Z));
        await Frames(6);
        Alert struck = battle.Alerts.Add(AlertKind.BaseAttacked, hangar, type: Type("war-hangar"));
        battle.Alerts.Own(struck, Type("war-hangar"), hangar);
        (lit, _) = await Seen();
        Check("a building hit on the screen leaves the weapon its red", alarms.Weapon != null && lit.Length == 1 && lit[0].Kind == AlarmKind.Weapon, $"lit {string.Join(" ", lit)}, calls {string.Join(" ", alarms.Calls)}");
        battle.LookAt(new Vector2(enemy.X, enemy.Z));
        // The alarm is old, and still somebody shoots.
        await Until(() => battle.Alerts.Clock - struck.Born > Alarms.Fresh + 0.2, 400);
        battle.Alerts.Own(struck, Type("war-hangar"), hangar);
        await Frames(4);
        Check("beside a weapon the picture of what is hit and the sign of the sea do not cover its time", alarms.Weapon != null && clock.Hit is { } picture && picture.Position.Y >= clock.Main.End.Y && clock.SeaSign is { } sign && sign.End.X <= clock.TimeFrom, $"{clock.Hit} {clock.TimeFrom}");
        Shoot("alarms-weapon-hit");
        // A base that is overrun: one building after the other falls for longer than an attack is news, and then the main building is hit.
        Alert fallen = battle.Alerts.Add(AlertKind.BuildingLost, hangar, type: Type("war-hangar"));
        await Until(() => { battle.Alerts.Own(fallen, Type("war-hangar"), hangar); return battle.Alerts.Clock - fallen.Born > Alarms.Fresh + 0.2; }, 400);
        await Frames(4);
        Check("as long as buildings fall the base keeps its alarm", alarms.Calls.Any(c => c.Kind == AlarmKind.Base), string.Join(" ", alarms.Calls));
        battle.Alerts.Own(struck, battle.Base!.Command, hangar);
        battle.Alerts.Own(struck, Type("war-hangar"), hangar);
        battle.Alerts.Own(fallen, Type("war-hangar"), hangar);
        Check("the main building that is hit goes before what is lost or hit beside it", battle.Alerts.BaseHit is { Kind: AlertKind.BaseAttacked } main_ && main_.OwnType == battle.Base!.Command, $"{battle.Alerts.BaseHit?.Kind} {battle.Alerts.BaseHit?.OwnType}");
        battle.Alerts.Drop(fallen);
        battle.Alerts.Drop(struck);
        battle.LookAt(new Vector2(hangar.X, hangar.Z));
        foreach ((AlarmKind next, Action end) in new (AlarmKind, Action)[] { (AlarmKind.Sea, () => remove.Invoke(world, [silo, EventKind.Sold, -1])), (AlarmKind.Attack, () => { remove.Invoke(world, [tank, EventKind.Sold, -1]); foreach (Alert old in battle.Alerts.Newest.ToArray()) battle.Alerts.Drop(old); Attacked(); }), (AlarmKind.Power, () => { foreach (Alert old in battle.Alerts.Newest.ToArray()) battle.Alerts.Drop(old); }) })
        {
            await Quietly(end);
            (lit, _) = await Seen();
            Check($"when it is over the next one takes the colour: {next}", lit.Length == 1 && lit[0].Kind == next, $"lit {string.Join(" ", lit)}, calls {string.Join(" ", alarms.Calls)}");
            if (next != AlarmKind.Sea) continue;
            // A press on the warning of the sea brings home whom it warns of, and leaves the view where it is.
            Vector3 view = battle.Camera.Position;
            await Click(clock.SeaSign!.Value.GetCenter(), MouseButton.Left);
            await Until(() => battle.Match.Log.Any(l => l.Command.Kind == OrderKind.Retreat), 100);
            Command? called = battle.Match.Log.LastOrDefault(l => l.Command.Kind == OrderKind.Retreat).Command;
            Check("a press on the warning of the sea brings home whom it warns of", called != null && called.Units.Contains(world.IdOf(tank)) && battle.Camera.Position.DistanceTo(view) < 1, $"{called}");
        }
        await Quietly(() => { foreach (int work in works) remove.Invoke(world, [work, EventKind.Sold, -1]); });
        (lit, _) = await Seen();
        Check("and the power is the last of them", lit.All(l => l.Kind is AlarmKind.Turn or AlarmKind.Money), string.Join(" ", lit));

        var full = new List<string>();
        int most = 0;
        foreach (Nation nation in Nation.All)
        {
            var other = new Match(MatchSetup.Teams(5, "Storm Coast", "1v1", BotLevel.Easy).With(nation.Id, nation.Id == "germany" ? "egypt" : "germany") with { Giants = true }); // no text
            foreach (Tab tab in Enum.GetValues<Tab>())
            {
                int units = other.World.Types.Kinds.Count(t => t.Tab == tab && t.Upgrade == null && t.MadeBy.Length > 0 && other.IsFor(0, t.Index));
                most = Math.Max(most, units);
                if (units > BuildMenu.Most) full.Add($"{nation.Id} {tab} {units}");
            }
        }
        Check("in every country all units of a page are on its first leaf, and only upgrades behind them", most > 9 && full.Count == 0 && Enum.GetValues<Tab>().All(tab => battle.Base!.Offers(tab).Skip(BuildMenu.Most).All(t => world.Types[t].Upgrade != null)), $"at most {most}; {string.Join(", ", full)}");

        // A page that is longer than twelve cards.
        BuildMenu menu = main.Hud.Part<BuildMenu>();
        menu.Stuffed = [.. world.Types.All.Where(t => t.MadeBy.Length > 0).Take(14).Select(t => t.Index)];
        await Frames(4);
        int[] first = [.. menu.Pictures.Keys];
        Vector2 on = menu.Pictures[first[0]].GetCenter();
        float zoom = battle.Camera.Position.Y;
        await Click(on, MouseButton.WheelDown);
        await Frames(4);
        int[] second = [.. menu.Pictures.Keys];
        await Click(menu.LeafKey.GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("the wheel over the menu turns the leaf and leaves the view alone, and the key turns it back", first.Length == BuildMenu.Most && second.Length == 2 && !first.Intersect(second).Any() && menu.Pictures.Keys.ToHashSet().SetEquals(first) && Math.Abs(battle.Camera.Position.Y - zoom) < 0.5f, $"{first.Length} {second.Length} {menu.Pictures.Count}");
        // Few cards or many, with the tools or without: a card is as large everywhere, and the star stands still.
        var sizes = new HashSet<Vector2I>();
        var stars = new HashSet<Rect2>();
        foreach (Tab tab in (Tab[])[Tab.Structures, Tab.Vehicles])
            foreach (int count in (int[])[2, 8, 12])
            {
                battle.OpenPage(tab);
                menu.Stuffed = [.. world.Types.All.Where(t => t.MadeBy.Length > 0).Take(count).Select(t => t.Index)];
                await Frames(6);
                if (menu.Pictures.Count != count || menu.LeafKey.Size != Vector2.Zero) sizes.Add(default);
                sizes.UnionWith(menu.Pictures.Values.Select(p => new Vector2I(Mathf.RoundToInt(p.Size.X), Mathf.RoundToInt(p.Size.Y))));
                stars.Add(main.Hud.Part<BoonBar>().Star);
            }
        Check("all cards of all pages have one size, and the star of the powers never moves", sizes.Count == 1 && sizes.First().X > 100 && stars.Count == 1, $"{string.Join(" ", sizes)}; {string.Join(" ", stars)}");
        menu.Stuffed = null;
        // The names of a page are written in one size, whatever the longest of them is.
        var letters = new List<string>();
        Language.Watches = true;
        foreach (Tab tab in Enum.GetValues<Tab>().Where(t => t != Tab.None))
        {
            battle.OpenPage(tab);
            await Frames(6);
            Look.Written.Clear();
            await Frames(6);
            string[] names = [.. menu.Pictures.Keys.Select(t => T(world.Types[t].Name))];
            var lines = Look.Written.Where(w => w.On == menu && w.Text.Length > 2 && names.Any(n => n.StartsWith(w.Text) || n.EndsWith(w.Text))).ToArray();
            float[] heights = [.. lines.Select(w => MathF.Round(w.Box.Size.Y, 1)).Distinct()];
            if (names.Length > 0 && (!names.All(n => lines.Any(l => n.StartsWith(l.Text))) || heights.Length != 1 || heights[0] < Kit.Small * 0.7f - 0.1f)) letters.Add($"{tab}: {lines.Length} lines, {string.Join(" ", heights)}");
        }
        Language.Watches = false;
        Check("all names on one page of cards have one size, and none is small", letters.Count == 0, string.Join("; ", letters));
        // What opens a locked card stands large in its card at the mouse.
        battle.OpenPage(Tab.Structures);
        await Frames(6);
        BaseView own = battle.Base!;
        int[] locked = [.. menu.Pictures.Keys.Where(i => own.Wanted(i) >= 0)];
        Check("the card at the mouse shows the building that opens a locked one", locked.Length > 0 && locked.All(i => menu.TipAt(menu.Pictures[i].GetCenter())?.Tip.Card is { Opens: { } wanted } card && wanted.Index == own.Wanted(i) && card.State == own.Why(i)), string.Join(" ", locked.Select(i => world.Types[i].Id)));
        // A full queue takes no more for a while. That is no lock: nothing has to be built for it.
        int plant = own.Offers(Tab.Structures).First(i => own.Lack[i] == Lack.None && !world.Types[i].OnVent), maker = own.Maker[plant];
        var queue = battle.Match.Players[Battle.Player].Queue;
        await Quietly(() => { for (int n = 0; n < Match.LongestQueue; n++) queue.Add(new Job(plant, world.IdOf(maker))); });
        own = battle.Base!;
        int[] waits = [.. menu.Pictures.Keys.Where(i => own.Lack[i] == Lack.QueueFull && i != plant)];
        Check("a full queue locks no card, and a missing building does", waits.Length > 0 && !waits.Any(menu.Locks.Contains) && menu.Pictures.Keys.Where(i => own.Wanted(i) >= 0).All(menu.Locks.Contains), $"full {waits.Length}, locks {menu.Locks.Count}");
        await Quietly(() => queue.RemoveAll(j => j.Type == plant));
    }

    /// <summary>The panels in which something moves while the match stands still. The map counts not: it shows the match.</summary>
    private async Task<string[]> Moving(Battle battle)
    {
        Vector2 there = GetViewport().GetMousePosition();
        Input.WarpMouse(Window(new Vector2(900, 500)));
        battle.Do(Act.Freeze);
        await Frames(30);
        HudPart[] parts = [.. main.Hud!.GetChildren().OfType<HudPart>().Where(p => p is not Minimap && p.IsVisibleInTree())];
        var moved = new Dictionary<string, int>();
        // The bar of the power beats as long as there is too little, whatever else calls: docs/power-bar.md.
        Rect2 beats = main.Hud.Part<PowerBar>().Reach.Grow(2);
        bool barMoves = false, low = battle.Base?.LowPower == true;
        Image? last = null;
        for (int n = 0; n < 4; n++)
        {
            RenderingServer.ForceDraw();
            Image now = GetViewport().GetTexture().GetImage();
            float size = main.Hud.Size.X / now.GetWidth();
            if (last != null)
                for (int y = 0; y < now.GetHeight(); y++) for (int x = 0; x < now.GetWidth(); x++)
                {
                    Color a = last.GetPixel(x, y), b = now.GetPixel(x, y);
                    if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 0.1f) continue;
                    var at = new Vector2(x + 0.5f, y + 0.5f) * size;
                    if (beats.HasPoint(at)) { barMoves = true; continue; }
                    foreach (HudPart part in parts) if (part.Covers(at)) { moved[part.GetType().Name] = moved.GetValueOrDefault(part.GetType().Name) + 1; break; }
                }
            last?.Dispose();
            last = now;
            await Frames(7);
        }
        last?.Dispose();
        Check(low ? "the bar of the power beats: there is too little" : "the bar of the power is still", barMoves == low, $"{barMoves} {low}");
        battle.Do(Act.Freeze);
        Input.WarpMouse(Window(there));
        await Frames(4);
        return [.. moved.Where(m => m.Value > 20).Select(m => m.Key)];
    }

    /// <summary>The fullest screen: an army of six types with a group, twelve cards, the powers, and a weapon beside the clock. Three quarters of it are open ground.</summary>
    private async Task CheckGround(Battle battle)
    {
        World world = battle.Match.World;
        int home = world.Map.Home(0, Mover.Land);
        battle.Paused = true;
        await Frames(3);
        battle.Rest().Wait();
        int[] army = [.. world.Types.All.Where(t => !t.IsBuilding && t.Upgrade == null && t.Mover == Mover.Land && t.Ability.Name != "" && !t.IsGiant).Take(6).Select(t => t.Index)];
        foreach (int type in army) world.Add(type, 0, Enumerable.Range(0, Map.Cells).Where(c => world.Map.CanPark(Mover.Land, c)).MinBy(c => world.Map.Between(c, home)));
        battle.Paused = false;
        await Frames(8);
        battle.SelectAll(null);
        await Tap(Key.Key1, ctrl: true);
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        menu.Stuffed = [.. world.Types.All.Where(t => t.MadeBy.Length > 0).Take(12).Select(t => t.Index)];
        Input.WarpMouse(Window(new Vector2(900, 500)));
        await Frames(8);
        float covered = main.Hud.Covered;
        Check("three quarters of the screen are open ground", covered is > 0.15f and <= 0.25f && menu.Pictures.Count == 12 && main.Hud.Part<BoonBar>().Star.Size.X > 0 && main.Hud.Part<GroupBar>().Tabs.Count == 1, $"{covered:P1}, {menu.Pictures.Count} cards, {main.Hud.Part<SelectionPanel>().Card}");
        Shoot("ground");
        menu.Stuffed = null;
        // The small map: one mark for all of a side that stand near each other, and nobody is left out.
        var marks = main.Hud.Part<Minimap>().Marks.ToArray();
        int alive = Enumerable.Range(0, battle.Now.Count).Count(i => battle.Now.Alive[i] && battle.Now.Kind[i] != Mover.Fixed);
        Check("units of one side near each other are one mark on the small map, and all are counted", marks.Sum(m => m.Count) == alive && marks.Max(m => m.Count) >= army.Length && marks.All(a => marks.Count(b => b.Side == a.Side && b.At.DistanceTo(a.At) < 6) == 1), $"{alive} units: {string.Join(" ", marks)}");
        // The way back to an army out of sight: a press on its large picture, and one on its group twice.
        battle.SelectOnly(i => army.Contains(battle.Now.Type[i]));
        await Tap(Key.Key1, ctrl: true);
        int[] chosen = [.. battle.Selected];
        Vector3 away = battle.GroundOf(world.Map.Home(1, Mover.Land));
        bool There() => chosen.Any(i => new Vector2(battle.Focus.X - battle.PlaceOf(i).X, battle.Focus.Z - battle.PlaceOf(i).Z).Length() < 12);
        battle.LookAt(new Vector2(away.X, away.Z));
        await Frames(4);
        bool far = !There();
        await Click(main.Hud.Part<SelectionPanel>().PictureBox.GetCenter(), MouseButton.Left);
        await Frames(4);
        bool pressed = There() && battle.Selected.SetEquals(chosen);
        int led = battle.Subgroup;
        await Click(main.Hud.Part<SelectionPanel>().PictureBox.GetCenter(), MouseButton.Right);
        await Frames(4);
        bool next = battle.Subgroup != led && battle.Selected.SetEquals(chosen);
        battle.LookAt(new Vector2(away.X, away.Z));
        await Frames(4);
        await Tap(Key.Key1);
        await Tap(Key.Key1);
        await Frames(4);
        Check("a press on the picture of the chosen army leads back to it, and so does its group number twice", far && pressed && There(), $"{far} {pressed} {There()} {battle.Focus}");
        Check("the other button on the picture lets the next type lead", next, $"{led} {battle.Subgroup}");
        battle.Selected.Clear();
    }
}
