namespace TidebreakWars.Rules;

// Battles 7 to 12.
public sealed partial class SharpPilot
{
    // Guns that stand in the sea do not shoot: wait for that, then fly.
    private void Airships()
    {
        int[] ships = All("airships"), main = All("main");
        if (main.Length == 0) return;
        if (Trick && !_once.ContainsKey("go") && All("flak").Any(i => !World.IsStopped(i))) return;
        // Without the sea: around the field, to where only the last guns reach.
        if (!Trick && Once("go"))
        {
            foreach ((int x, int y) in new[] { (205, 220), (250, 110), (370, 65), (490, 100), (530, 205) }) Queue(OrderKind.Move, Cell(x, y), ships);
            return;
        }
        _once.TryAdd("go", Now);
        At(main[0], [.. ships.Where(i => World.Order[i] == OrderKind.None)]);
    }

    private void Mine(int from, int to, bool area, bool then, params int[] crew) { if (crew.Length > 0) match.Give(new Command(0, OrderKind.LayMines, from, area ? 1 : -1, [.. crew.Select(World.IdOf)], CellEnd: to, Queue: then)); }

    // Row behind row across the dyke. After each wave the crews go out again and close the gaps.
    private void Twenty()
    {
        int[] crew = All("crew"), raiders = All("raiders");
        if (!Trick)
        {
            // Two rows, made new after each wave, and all tanks behind it.
            if (Once("front")) Give(OrderKind.AttackMove, Cell(1706, 296), All("tanks"));
            if (raiders.Length == 0 && Once("row", 30)) { Row(3, false, crew); Row(4, true, crew); Queue(OrderKind.Move, Place("tanks"), crew); }
            return;
        }
        bool quiet = !raiders.Any(i => World.X[i] > 1_690_000 && World.Y[i] < 460_000);
        if (!quiet) { if (Once("back", 5)) Give(OrderKind.Move, Place("tanks"), crew); _once.Remove("rows"); }
        else if (Once("rows"))
        {
            // Each crew has every second row, so both walk there and back once.
            for (int n = 0; n < crew.Length; n++)
            {
                for (int row = n; row < 7; row += crew.Length) Row(row, row > n, crew[n]);
                Queue(OrderKind.Move, Place("tanks"), crew[n]);
            }
        }

        void Row(int row, bool then, params int[] who) => Mine(Cell(1746 - row * 7, 342 - row * 5), Cell(1758 - row * 7, 324 - row * 5), false, then, who);
    }

    // The icebreaker drives out to the rock, and the tanks come home on the road behind it. Or they fight and wait for low water.
    private void Ice()
    {
        int[] tanks = All("tanks"), ice = All("ice");
        if (tanks.Length == 0) return;
        if (Trick && ice.Length > 0)
        {
            // Over the sand banks: the deep sea beside them never freezes.
            if (Once("out"))
            {
                Give(OrderKind.Move, Cell(346, 108), ice);
                Queue(OrderKind.Move, Cell(432, 104), ice);
            }
            if (Far(ice[0], Cell(432, 104)) < 8 && Once("back"))
            {
                Give(OrderKind.Move, Cell(346, 108), [.. ice, .. tanks]);
                Queue(OrderKind.Move, Place("home"), [.. ice, .. tanks]);
            }
        }
        else if (Map.Clock.Phase(World.Tick) == TidePhase.Ebb && Once("ebb", 20)) Give(OrderKind.Move, Place("home"), tanks);
        if (_once.ContainsKey("back") && Once("again", 4)) Give(OrderKind.Move, Place("home"), [.. tanks.Where(i => Far(i, Place("rock")) < 16 || World.Order[i] == OrderKind.None && Far(i, Place("home")) > 28)]);
    }

    // One team wakes the old lighthouse. Then it is giant against giant, and rockets for the legs.
    private void Soldiers()
    {
        int[] teams = All("teams"), light = All("light"), giant = All("giant");
        if (giant.Length == 0) return;
        bool awake = light.Length > 0 && World.Player[light[0]] == 0;
        if (Trick)
        {
            if (!awake) { if (Once("wake")) Give(OrderKind.Move, Place("light"), teams); return; }
            if (Once("light", 10)) Give(OrderKind.AttackMove, World.CellOf(giant[0]), light);
            // The teams stay where the slag does not fall, and come when the ladle is gone.
            if (!World.GiantOf(giant[0]).Has(GiantPart.Main) && Once("rockets", 5)) At(giant[0], [.. teams.Where(i => World.Aim[i] < 0)]);
            return;
        }
        // On the shore, while it walks through the water and its fire is out: rockets for a leg.
        (int, int)[] posts = [(553, 476), (554, 486), (555, 496), (555, 506), (555, 516), (554, 526)];
        if (Once("shore")) for (int n = 0; n < teams.Length; n++) Give(OrderKind.Move, Cell(posts[n].Item1, posts[n].Item2), teams[n]);
        if (World.X[giant[0]] < 650_000)
        {
            // The hammer still works: nobody stays near it.
            foreach (int i in teams)
                if (Apart(i, giant[0]) < 43) { if (Once("back" + i, 5)) Give(OrderKind.Move, Cell(World.X[i] / 1000 - 22, World.Y[i] / 1000), i); }
                else if (World.Aim[i] < 0 && World.Order[i] == OrderKind.None) At(giant[0], i);
        }
    }

    // Without power the coils are dead. One hacker for each power plant, one after the other, and the engineers walk while it is dark.
    private void Quiet()
    {
        int[] hackers = All("hackers"), crews = All("crews"), guns = All("guns"), plants = All("plants"), coils = All("coils");
        int[] left = [.. ((string[])["works", "foundry", "oil", "hall"]).SelectMany(All).Where(i => World.Team[i] == 1)];
        if (!Trick)
        {
            // Guns first, straight at the nearest coil, and the engineers behind them.
            if (Once("hold")) Hold(Stance.HoldFire, guns); // or they break what the engineers want
            foreach (int gun in guns)
            {
                if (coils.Length == 0) break;
                int coil = coils.MinBy(c => Apart(c, guns[0]));
                if (Apart(gun, coil) > 54) { if (Once("near" + gun, 3)) Give(OrderKind.Move, World.CellOf(coil), gun); }
                else if (World.Aim[gun] != coil) At(coil, gun);
            }
            if (coils.Length == 0) for (int n = 0; n < crews.Length && n < left.Length; n++) if (World.Order[crews[n]] == OrderKind.None) At(left[n], crews[n]);
            return;
        }
        if (Once("hold")) { Hold(Stance.HoldFire, [.. guns, .. hackers]); Give(OrderKind.Move, Cell(476, 702), crews); }
        (int, int)[] posts = [(430, 568), (414, 572), (398, 578)];
        if (Once("posts")) for (int n = 0; n < hackers.Length; n++) Give(OrderKind.Move, Cell(posts[n].Item1, posts[n].Item2), hackers[n]);
        if (hackers.Length < 3 || plants.Length < 3 || left.Length == 0) return;
        bool ready = hackers.All(h => World.X[h] < 480_000 && World.Order[h] == OrderKind.None);
        // The next one begins while the last one still holds.
        if ((ready || _once.ContainsKey("dark")) && Once("dark")) _once["turn"] = 0;
        if (_once.ContainsKey("dark") && plants.Max(World.HackLeft) < 9 * Second / 2 && !hackers.Any(h => World.BreakInOf(h) > 0))
            for (int n = 0; n < 3; n++)
                if (World.CanBeHacked(plants[n])) { At(plants[n], hackers[n]); break; }
        bool dark = plants.Any(World.IsHacked);
        if (dark && Once("walk", 2)) for (int n = 0; n < crews.Length && n < left.Length; n++) At(left.OrderByDescending(b => World.X[b]).ElementAt(n), crews[n]);
    }

    // They dig from outside the walls to a place beside the radar, blow it up, and dig home again. The guns are left alone.
    private void Wall()
    {
        int[] moles = All("moles"), radar = All("radar"), guns = All("guns");
        if (radar.Length == 0) { if (Once("home")) Give(OrderKind.Move, Place("home"), moles); Go(OrderKind.Move, Place("home"), 20, moles); return; }
        if (!Trick)
        {
            // On foot to the gate, the gun behind it first, and then the radar.
            if (Once("in")) Give(OrderKind.AttackMove, Cell(420, 1240), moles);
            if (!_once.ContainsKey("gun") && moles.Count(i => Far(i, Cell(420, 1240)) < 20) >= 2) Once("gun");
            if (_once.ContainsKey("gun")) At(guns.Length > 3 ? guns.MinBy(g => Apart(g, moles[0])) : radar[0], [.. moles.Where(i => World.Aim[i] < 0)]);
            return;
        }
        if (Once("dig")) Give(OrderKind.Move, Cell(400, 1192), moles);
        At(radar[0], [.. moles.Where(i => Far(i, World.CellOf(radar[0])) < 45 && !World.IsBelow(i) && World.Aim[i] != radar[0])]);
    }
}
