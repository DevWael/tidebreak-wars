using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=walls: walls and gates, built and used with mouse and keys.
public partial class SelfTest
{
    private async Task CheckWalls()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { StartMoney = 6000 }); // nobody else gives orders
        if (!OS.GetCmdlineUserArgs().Contains("--world")) HideWorld(battle);
        await Frames(6);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        PlacementView view = main.Hud!.Part<PlacementView>();
        int home = map.Home(0, Mover.Land), wide = map.Width;
        int Cell(int from, int x, int y) => from + y * wide + x;
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        IEnumerable<WallView> Mine() => battle.Now.Walls.Where(w => w.Player == Battle.Player);
        int Standing() => Mine().Count();

        // A free place of 32 x 24 m that is on the screen and under no panel.
        battle.LookFrom(Flat(battle.GroundOf(home)) + new Vector2(0, 6), 150, 0);
        await Frames(4);
        const int long_ = 16, deep = 12; // cells
        int a = await Field(home, 0);
        Check("there is room for a ring of walls", a >= 0);
        if (a < 0) return;
        int b = Cell(a, long_, 0), c = Cell(a, long_, deep), d = Cell(a, 0, deep);
        foreach (int i in Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == Battle.Player && !world.TypeOf(i).IsBuilding && Inside(i))) world.Give(new Command(Battle.Player, OrderKind.Move, Cell(a, 8, -8), -1, [world.IdOf(i)]));

        // ---- The tool ----

        await Click(menu.Buttons[Act.Wall].GetCenter(), MouseButton.Left);
        bool byButton = battle.Tool == Tool.Wall;
        await Tap(Key.W, alt: true);
        bool off = battle.Tool == Tool.None;
        await Tap(Key.W, alt: true);
        await Point(At(a));
        await Until(() => battle.WallLine is { Pieces: [var only] } && only.Cell == a, 60); // on a busy computer the line of an earlier place of the mouse stays a moment longer
        await Frames(2);
        Check("the button and the key take the tool for walls, and the pointer shows it", byButton && off && battle.Tool == Tool.Wall && Cursors.Now == Cursors.Shape.Wall, $"{byButton} {off} {battle.Tool} {Cursors.Now}");
        Check("one piece lies under the mouse before the button is pressed", battle.WallLine?.Pieces.Length == 1 && battle.Walls.GhostsShown.Arms == 2 && view.Said.Contains("25 · 4 m"), $"{battle.WallLine?.Pieces.Length} {battle.Walls.GhostsShown} {view.Said}");

        // ---- A line with a corner ----

        int money = battle.Base!.Money, pieces = long_ / 2 + deep / 2 + 1;
        await Pull(a, c, release: false);
        await Until(() => battle.WallLine?.Pieces.Length == pieces, 60);
        await Frames(2);
        Check("a line with a corner follows the mouse, with price and length", battle.DrawsLine && battle.WallLine is { Problem: Site.Fine } line && line.Pieces.Length == pieces && view.Said.Contains($"{pieces * Wall.Price} · {pieces * 4} m"), view.Said);
        Check("its ghost has all of its pieces", battle.Walls.GhostsShown is var ghosts && ghosts.Arms == pieces * 2 && ghosts.Leaves == 0, $"{battle.Walls.GhostsShown}");
        Shoot("walls-drag");
        Let(At(c));
        await Until(() => Standing() == pieces, 80);
        Check("letting go builds it, it is paid, and the tool stays", Standing() == pieces && battle.Base.Money <= money - pieces * Wall.Price + 60 && battle.Tool == Tool.Wall && !battle.DrawsLine, $"{Standing()} {money} {battle.Base.Money} {battle.Tool}");
        Check("it comes up bit by bit", Mine().Any(w => w.Health < 0.5f));

        // ---- The ring is closed, and has a gate ----

        await Pull(c, a, release: false);
        await Until(() => battle.WallLine is { } ring && ring.Pieces.Length == pieces && ring.Pieces.Any(p => p.Gate), 60);
        await Frames(2);
        int left = pieces - 2;
        Check("the line that closes the ring shows its gate before it is built", battle.WallLine!.Pieces.Count(p => p.Gate) == Wall.GateWide && battle.Walls.GhostsShown.Leaves == Wall.GateWide && view.Said.Contains($"{left * Wall.Price + Wall.GatePrice} · "), $"{battle.WallLine.Pieces.Count(p => p.Gate)} {battle.Walls.GhostsShown} {view.Said}");
        Shoot("walls-gate");
        Let(At(a));
        await Until(() => Standing() == pieces + left, 80);
        int[] gate = [.. Mine().Where(w => w.Gate).Select(w => w.Cell)];
        Check("the ring stands with a gate", Standing() == pieces + left && gate.Length == Wall.GateWide, $"{Standing()} {gate.Length}");
        await Tap(Key.Escape);

        // ---- A tank drives out ----

        await Until(() => Mine().All(w => w.Rises == 0) || match.Winner >= 0, 900);
        battle.Paused = true;
        await Frames(3);
        int tank = world.Add(match.Own(Battle.Player, Role.Tank), Battle.Player, Cell(a, long_ / 2 + 1, deep / 2 + 1));
        battle.Paused = false;
        await Until(() => battle.Now.Count > tank && battle.Now.Alive[tank], 60);
        bool closed = gate.All(g => battle.Walls.OpenAt(g) == 0);
        battle.SelectOnly(tank);
        int outside = gate[1] % wide <= a % wide ? Cell(gate[1], -12, 0) : gate[1] / wide >= c / wide ? Cell(gate[1], 0, 12) : Cell(gate[1], 0, -12);
        await Click(At(outside), MouseButton.Right);
        float open = 0;
        await Until(() => { open = Math.Max(open, battle.Walls.OpenAt(gate[1])); return !Inside(tank) && open == 1 || match.Winner >= 0; }, 1500);
        Shoot("walls-tank-in-gate");
        Check("the gate opens for a tank, and it drives out", closed && open == 1 && !Inside(tank), $"{closed} {open} {Inside(tank)}");
        await Until(() => !battle.Now.Moving[tank] && gate.All(g => battle.Walls.OpenAt(g) == 0) || match.Winner >= 0, 1500);
        Check("and it closes behind him", gate.All(g => battle.Walls.OpenAt(g) == 0));

        // ---- A click on a wall ----

        int plain = Cell(a, long_ / 2, 0);
        battle.SelectOnly(tank);
        await Click(OnWall(plain), MouseButton.Left);
        Check("a click on a wall leaves the selected units alone", battle.Selected.SetEquals([tank]), $"{battle.Selected.Count}");
        battle.Selected.Clear();
        await Tap(Key.W, alt: true);
        await Point(OnWall(plain));
        await Until(() => battle.GateHere is { Length: > 0 }, 60);
        await Frames(2);
        Check("over a wall the tool says what a gate costs", battle.GateHere?.Length == Wall.GateWide && view.Said.Contains($"Gate: {Wall.GatePrice}") && battle.HoverWall == plain, $"{battle.GateHere?.Length} {view.Said} {battle.HoverWall} {plain}");
        await Click(OnWall(plain), MouseButton.Left);
        await Until(() => battle.Now.WallAt(plain)?.Gate == true, 80);
        Check("a click makes it a gate", battle.Now.WallAt(plain)?.Gate == true && Mine().Count(w => w.Gate) == 2 * Wall.GateWide, $"{Mine().Count(w => w.Gate)}");
        await Click(OnWall(plain), MouseButton.Left);
        await Until(() => battle.Now.WallAt(plain)?.Gate == false, 80);
        Check("and a click makes it a wall again", battle.Now.WallAt(plain)?.Gate == false && Standing() == pieces + left);

        // ---- Esc and the right button ----

        await Pull(d, Cell(d, 0, 8), release: false);
        bool draws = battle.DrawsLine;
        await Tap(Key.Escape);
        bool dropped = !battle.DrawsLine && battle.Tool == Tool.Wall;
        Let(At(Cell(d, 0, 8)));
        await Frames(4);
        await Pull(d, Cell(d, 0, 8), release: false);
        await Click(At(Cell(d, 0, 8)), MouseButton.Right);
        bool right = !battle.DrawsLine && battle.Tool == Tool.Wall;
        Let(At(Cell(d, 0, 8)));
        await Frames(4);
        await Tap(Key.Escape);
        bool ended = battle.Tool == Tool.None && !main.HasScreen;
        Check("Esc and the right button drop the line first, and then the tool", draws && dropped && right && ended && Standing() == pieces + left, $"{draws} {dropped} {right} {ended} {Standing()}");

        // ---- Damage and repair ----

        world.Give(new Command(Battle.Player, OrderKind.ForceFire, plain, -1, [world.IdOf(tank)]));
        await Until(() => battle.Now.WallAt(plain) is not { Health: > 0.75f } || match.Winner >= 0, 1500);
        world.Give(new Command(Battle.Player, OrderKind.None, -1, -1, [world.IdOf(tank)]));
        await Frames(20);
        float hurt = battle.Now.WallAt(plain)?.Health ?? 0;
        await Tap(Key.C);
        await Point(OnWall(plain));
        await Until(() => battle.WallWorth is { Mends: < 0 } || match.Winner >= 0, 60);
        await Frames(2);
        string waits = view.Said; // nobody repairs under fire
        await Until(() => battle.WallWorth is { Mends: > 0 } || match.Winner >= 0, 600);
        await Frames(2);
        string says = view.Said;
        int lit = battle.Walls.GhostsShown.Arms;
        Shoot("walls-repair");
        await Click(OnWall(plain), MouseButton.Left);
        await Until(() => Mine().All(w => w.Health > 0.99f) || match.Winner >= 0, 900);
        Check("the tool to repair lights up the whole line, says the price and mends it", hurt is > 0 and < 0.9f && waits.Contains("Wait") && says.Contains("Repair: ") && lit > pieces && Mine().All(w => w.Health > 0.99f), $"{hurt} {waits} {says} {lit} {Mine().Min(w => w.Health)}");

        // ---- A save keeps them ----

        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() is { Trouble: TidebreakWars.Saves.SaveTrouble.None }, 600);
        Battle old = battle;
        string before = string.Join(" ", Mine().Select(w => (w.Cell, w.Gate, w.Line)).Order());
        await Tap(Key.O, ctrl: true);
        await Done(() => main.GetChildren().OfType<Battle>().Any(n => n != old && !n.IsQueuedForDeletion() && !n.Paused) && !main.HasScreen);
        battle = main.GetChildren().OfType<Battle>().Single(n => !n.IsQueuedForDeletion());
        (match, world, map, menu, view) = (battle.Match, battle.Match.World, battle.Match.World.Map, main.Hud!.Part<BuildMenu>(), main.Hud!.Part<PlacementView>());
        if (!OS.GetCmdlineUserArgs().Contains("--world")) HideWorld(battle);
        await Frames(8);
        Check("a loaded match has the same walls and gates", battle != old && string.Join(" ", Mine().Select(w => (w.Cell, w.Gate, w.Line)).Order()) == before && Battle.Forgotten() is { Length: 0 }, $"{Standing()} {string.Join("; ", Battle.Forgotten())}");

        // ---- Selling ----

        await Tap(Key.Z);
        await Point(OnWall(plain));
        await Until(() => battle.WallWorth != null, 60);
        await Frames(2);
        money = battle.Base!.Money;
        int brings = battle.WallWorth?.Sells ?? 0;
        says = view.Said;
        Shoot("walls-sell");
        await Click(OnWall(plain), MouseButton.Left);
        await Until(() => Standing() == 0, 80);
        await Frames(3);
        Check("one click sells the whole line for what it says", brings > 200 && says.Contains($"+{brings}") && Standing() == 0 && battle.Base.Money >= money + brings && battle.Tool == Tool.None, $"{brings} {says} {Standing()} {money} {battle.Base.Money}");

        // ---- The wall of an enemy ----

        int there = map.Home(1, Mover.Land);
        battle.LookFrom(Flat(battle.GroundOf(there)) + new Vector2(0, 6), 150, 0);
        await Frames(4);
        int theirs = await Field(there, 1);
        Check("there is room for a wall of the enemy", theirs >= 0);
        if (theirs < 0) return;
        battle.Paused = true;
        await Frames(3);
        match.Give(new Command(1, OrderKind.Wall, theirs, -1, [], CellEnd: Cell(theirs, long_, 0)));
        int[] tanks = [.. Enumerable.Range(0, 3).Select(n => world.Add(match.Own(Battle.Player, Role.Tank), Battle.Player, Cell(theirs, 3 + 5 * n, deep)))];
        foreach (int i in tanks) { world.Health[i] *= 40; world.Give(new Command(Battle.Player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(i)])); }
        battle.Paused = false;
        int aim = Cell(theirs, long_ / 2, 0);
        await Until(() => battle.Now.WallAt(aim) is { Rises: 0 } && tanks.All(i => battle.Now.Alive[i]) || match.Winner >= 0, 900);
        Check("a wall of the enemy that they see is on the screen", battle.Now.WallAt(aim) is { Player: 1 });
        battle.Selected.Clear();
        foreach (int i in tanks) battle.Selected.Add(i);
        await Point(OnWall(aim));
        await Frames(3);
        Cursors.Shape shape = Cursors.Now;
        int stood = battle.Now.Walls.Count;
        await Click(OnWall(aim), MouseButton.Right);
        Check("a right-click on it is an attack, and the pointer says so", shape == Cursors.Shape.Attack && battle.LastOrder is { Kind: OrderKind.ForceFire } order && battle.Now.WallAt(order.Cell)?.Cell == aim, $"{shape} {battle.LastOrder}");
        await Until(() => battle.Now.WallAt(aim) == null || match.Winner >= 0, 1800);
        await Frames(4);
        Shoot("walls-broken");
        Check("the piece falls to rubble, and the others stand", battle.Now.WallAt(aim) == null && battle.Now.Walls.Count >= stood - 3 && battle.Walls.Stones > 0, $"{battle.Now.Walls.Count} of {stood}, {battle.Walls.Stones} stones");

        bool Inside(int i) => world.CellOf(i) is var at && at % wide > a % wide + 1 && at % wide < b % wide && at / wide > a / wide + 1 && at / wide < c / wide;
        // On the side of a wall, not at its foot.
        Vector2 OnWall(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell) + new Vector3(1, 1.8f, 1));

        async Task Point(Vector2 place)
        {
            Input.WarpMouse(Window(place));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) });
            await Frames(3);
        }
        async Task Pull(int from, int to, bool release)
        {
            await Point(At(from));
            Button(Window(At(from)), MouseButton.Left, true);
            await Frames(2);
            foreach (float part in (float[])[0.4f, 0.8f, 1]) await Point(At(from).Lerp(At(to), part));
            if (release) Let(At(to));
        }
        void Let(Vector2 place) => Button(Window(place), MouseButton.Left, false);

        // Even cells, so that each piece of a line is where the test thinks. The match stands still while the rules are asked.
        async Task<int> Field(int around, int player)
        {
            battle.Freeze();
            await Frames(3);
            int found = -1, purse = match.Players[player].Money;
            match.Players[player].Money = 50_000;
            foreach (int cell in Enumerable.Range(0, map.Cells).Where(n => n % wide % 2 == 0 && n / wide % 2 == 0 && map.Between(n, around) < 60_000L * 60_000).OrderBy(n => map.Between(Cell(n, 8, 6), around)))
            {
                int[] corners = [cell, Cell(cell, long_, 0), Cell(cell, long_, deep), Cell(cell, 0, deep)];
                var room = new Rect2(440, 170, 1040, 640);
                if (!corners.All(n => room.HasPoint(At(n)))) continue;
                if (!Enumerable.Range(0, 4).All(n => match.PlanWall(player, corners[n], corners[(n + 1) % 4]) is { Problem: Site.Fine } plan && plan.Pieces.All(p => p.Site == Site.Fine && !p.Gate))) continue;
                found = cell;
                break;
            }
            match.Players[player].Money = purse;
            battle.Freeze();
            await Frames(2);
            return found;
        }
    }
}
