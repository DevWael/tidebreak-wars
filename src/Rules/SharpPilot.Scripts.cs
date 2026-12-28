namespace TidebreakWars.Rules;

public sealed partial class SharpPilot
{
    private void Play(string id)
    {
        switch (id)
        {
            case "bait": Bait(); break;
            case "airships": Airships(); break;
            case "wall": Wall(); break;
            case "quiet": Quiet(); break;
            case "soldiers": Soldiers(); break;
            case "ice": Ice(); break;
            case "twenty": Twenty(); break;
            case "mortars": Mortars(); break;
            case "reef": Reef(); break;
            case "bridge": Bridge(); break;
            case "wood": Wood(); break;
            case "lift": Lift(); break;
        }
    }

    // The hovercraft go out on the sea. The raiders follow as far as the last sand and wait there for them.
    private void Bait()
    {
        int[] trucks = All("trucks"), skiffs = All("skiffs"), raiders = All("raiders");
        if (!Trick)
        {
            if (Once("go")) { Give(OrderKind.Move, Place("home"), trucks); Give(OrderKind.AttackMove, Place("home"), Own("halberd", "skiff-lancer")); }
            Go(OrderKind.AttackMove, Place("home"), 30, Own("halberd", "skiff-lancer"));
            return;
        }
        if (Once("go")) { Give(OrderKind.Move, Place("home"), [.. trucks, .. Own("halberd")]); Hold(Stance.HoldFire, skiffs); }
        // First where the raiders see them, then out on the water, where nobody follows. The raiders wait on the last sand.
        if (Once("wave")) Give(OrderKind.Move, Cell(225, 85), skiffs);
        if (raiders.Length > 0 && skiffs.Length > 0 && skiffs.Min(i => raiders.Min(r => Apart(i, r))) < 95 && Now > 15 && Once("out")) Give(OrderKind.Move, Cell(50, 90), skiffs);
    }

    // Everybody goes behind the walls. The engineers go round the hill and take the mortars, which then fire for the fort.
    private void Mortars()
    {
        int[] crew = All("crew");
        if (!Trick && Now > 4 && All("mortars") is { Length: > 0 } left) foreach (int i in Own("missile-team")) if (World.Order[i] != OrderKind.Attack) At(left[0], i);
        if (Once("in"))
            foreach (int i in Trick ? Own("riflemen", "missile-team") : Own("riflemen"))
                if (Map.Houses.Where(h => World.RoomFor(0, h.Index) > 0 && h.Cells.Min(c => Map.Between(c, Place("fort"))) < 50_000L * 50_000).OrderBy(h => h.Cells.Min(c => Map.Between(c, World.CellOf(i)))).FirstOrDefault() is { } house)
                    Give(OrderKind.Enter, house.Cells[0], i);
        if (!Trick) return;
        int[] mortars = All("mortars");
        for (int n = 0; n < crew.Length; n++) if (mortars.Length > 0 && World.Order[crew[n]] != OrderKind.Attack) At(mortars[Math.Min(n, mortars.Length - 1)], crew[n]);
    }

    // The old ships wait on the reef until the water is gone. On the ground they are forts, and the frigates come to them.
    private void Reef()
    {
        int[] keeps = All("keeps"), fleet = All("fleet");
        if (Trick) { if (Once("up")) { Hold(Stance.HoldFire, keeps); Give(OrderKind.Move, Place("reef"), keeps); } if (Map.Clock.Phase(World.Tick) == TidePhase.Ebb && Once("fire")) Hold(Stance.HoldGround, keeps); return; }
        if (fleet.Length > 0) Go(OrderKind.AttackMove, World.CellOf(fleet[0]), 20, keeps);
    }

    private void Bridge()
    {
        int[] guns = Own("gun-truck");
        if (Once("up")) Give(OrderKind.Move, Cell(495, 332), guns);
        if (!Trick) return;
        if (Once("quiet")) Hold(Stance.HoldFire, guns);
        int on = All("tanks").Count(i => Map.BridgeAt(World.CellOf(i)) >= 0);
        if (on >= 1 && Once("fire")) Give(OrderKind.ForceFire, Cell(401, 343), guns);
        if (!Map.Bridges[1].Stands && Once("free")) { Give(OrderKind.None, -1, guns); Hold(Stance.Guard, guns); }
        // Whoever is over the river already is met in front of the houses.
        if (_once.ContainsKey("free") && All("tanks").Where(i => World.X[i] > 440_000).Cast<int?>().FirstOrDefault() is { } over) Go(OrderKind.AttackMove, World.CellOf(over), 20, Own());
    }

    private void Wood()
    {
        int[] tanks = Own("chameleon"), trucks = All("trucks");
        if (!Trick && Once("open")) Hold(Stance.Guard, tanks); // shoots at the first that comes
        if (trucks.Length > 0 && trucks.Min(t => Far(t, Place("wood"))) < (Trick ? 22 : 45) && Once("now")) Hold(Stance.Guard, tanks);
        if (!_once.ContainsKey("now")) return;
        for (int n = 0; n < tanks.Length; n++)
            if (trucks.Length > 0 && World.Order[tanks[n]] != OrderKind.Attack) At(trucks.MinBy(t => Apart(tanks[n], t)), tanks[n]);
    }

    private void Lift()
    {
        int[] birds = All("birds"), guns = All("guns"), tanks = Own("halberd");
        if (!Trick) { if (guns.Length > 0) Go(OrderKind.AttackMove, World.CellOf(guns.MinBy(g => Far(g, Place("camp")))), 10, tanks); return; }
        foreach (int i in birds)
        {
            int load = World.LoadOf(i);
            if (load >= 0 && World.HookedOf(i) >= 1000) { if (World.Order[i] != OrderKind.Move) Give(OrderKind.Move, Cell(1356, 1162), i); }
            else if (guns.Where(g => !World.IsLifted(g) && birds.All(b => b == i || World.LoadOf(b) != g)).OrderBy(g => Apart(i, g)).Cast<int?>().FirstOrDefault() is { } next && World.Order[i] != OrderKind.Attack) At(next, i);
        }
    }
}
