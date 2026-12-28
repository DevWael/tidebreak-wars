namespace TidebreakWars.Rules;

// Aids: what the regions of the coast give to whoever holds them. He starts his match with it (PlayerSetup.Aids): a ship in the
// harbour, money, turrets and a wall, sight, an airfield with aircraft, or tanks. The second one of a kind adds less than the
// first, and from the fourth on each is a little money, so that a start place is never full. See docs/conquest.md.
public sealed partial class Match
{
    /// <summary>So many regions of one kind give things. Each further one gives AidLeft.</summary>
    public const int MostAids = 3;
    /// <summary>Brine-fire for a region of which he has enough already.</summary>
    public const int AidLeft = 500;
    private static readonly int[] _aidMoney = [2000, 1500, 1000]; // for the first, the second and the third region that gives money
    // One more tank than this at first, instead of the light one, and three quarters of all matches were won by it.
    private static readonly Role[][] _aidTanks = [[Role.Tank, Role.Raider], [Role.Tank], [Role.Tank]];
    // What may bomb a base that has just begun comes late: an airship alone would end the match.
    private static readonly Role[][] _aidAircraft = [[Role.Fighter], [Role.Bomber], [Role.Drone, Role.Drone]], _aidAirships = [[Role.Drone], [Role.Fighter], [Role.Bomber]];
    private const int AidRings = 22, AidStep = 2;   // how far around a place it looks for ground, and cells from one try to the next
    private const int AidHalfWall = 8;              // cells to each side of the middle of a wall
    private const int AidLight = 130_000;           // mm around the middle of the match that he always sees
    private const int AidLightAtFront = 80_000;     // and around the front of an enemy

    /// <summary>
    /// The buildings that came as an aid, by their id. They have a cable of their own: they neither need power nor count for it.
    /// Otherwise two turrets and an airfield would stop a base before its first plant stands. Only an airfield counts as usual as
    /// soon as he has a plant, because it is worth so much. Whoever takes one of them has to feed it.
    /// </summary>
    private readonly List<int> _supplied = [];

    /// <summary>Whether a building came as an aid of a region and works without the power of the base.</summary>
    public bool IsSupplied(int building) => _supplied.Count > 0 && _supplied.Contains(World.IdOf(building));

    // An airfield or a radar that a region gave does its own work from the start: aircraft land and load, and the radar sees. But it
    // opens nothing in the build menu before the base has what such a building needs otherwise. Or bombers would come before the first tank.

    /// <summary>What a player still needs when all he has of a kind of building came from regions, or -1.</summary>
    private int LacksBehind(int player, Role role)
    {
        if (_supplied.Count == 0) return -1;
        int gift = -1;
        for (int i = 0; i < World.Count; i++)
        {
            if (World.TypeOf(i).Role != role || !World.TypeOf(i).IsBuilding || !Owns(player, i)) continue;
            if (!IsSupplied(i)) return -1;
            gift = World.Type[i];
        }
        return gift < 0 ? -1 : Missing(player, gift);
    }

    /// <summary>The same for all buildings that could make a type.</summary>
    private int LacksForMaker(int player, int type)
    {
        if (_supplied.Count == 0 || World.Types[type].IsBuilding) return -1;
        int lacks = -1;
        for (int i = 0; i < World.Count; i++)
        {
            if (!Owns(player, i) || !World.Types[type].MadeBy.Contains(World.Type[i])) continue;
            if (!IsSupplied(i)) return -1;
            lacks = Missing(player, World.Type[i]);
            if (lacks < 0) return -1;
        }
        return lacks;
    }

    private bool IsOnTheGrid(int building)
    {
        if (World.TypeOf(building).Pads == 0) return false;
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == World.Player[building] && World.TypeOf(i).Role == Role.Power) return true;
        return false;
    }

    /// <summary>How many regions give a player one kind of aid.</summary>
    public int AidsOf(int player, Aid aid) => Setup.Players[player].Aids?.Count(a => a == aid) ?? 0;

    // ---- What so many regions of one kind give together, for whoever shows it. More than MostAids: see AidLeft ----

    public static int AidMoney(int regions) => _aidMoney.Take(regions).Sum();
    /// <summary>The tanks alone. The first region also gives a light vehicle of his union or country, the kind of which every base has two.</summary>
    public static int AidTanks(int regions) => _aidTanks.Take(regions).Sum(more => more.Count(r => r == Role.Tank));
    public static int AidShips(int regions) => Math.Min(MostAids, regions);
    public static int AidAircraft(int regions, Union union) => AircraftFor(union).Take(regions).Sum(more => more.Length);
    private static Role[][] AircraftFor(Union union) => union == Union.Nato ? _aidAircraft : _aidAirships;

    /// <summary>Puts everything there that the regions give. Buildings come first, so that no unit has to make room.</summary>
    private void StartAids()
    {
        if (Setup.Players.All(p => p.Aids == null)) return;
        for (int n = 0; n < Players.Length; n++)
        {
            byte player = (byte)((_first + n) % Players.Length);
            if (IsRaider(player) || Setup.Players[player].Aids is not { Length: > 0 }) continue;
            int Counts(Aid aid) => Math.Min(MostAids, AidsOf(player, aid));
            foreach (Aid aid in Enum.GetValues<Aid>()) GiveMoney(player, (AidsOf(player, aid) - Counts(aid)) * AidLeft);
            for (int k = 0; k < Counts(Aid.Money); k++) GiveMoney(player, _aidMoney[k]);
            for (int k = 0; k < Counts(Aid.Walls); k++) GiveWalls(player, k);
            if (Counts(Aid.Sight) > 0) PutUp(player, Own(player, Role.Tech), Behind(player, 10));
            int field = -1;
            for (int k = 0; k < Counts(Aid.Aircraft); k++) GiveAircraft(player, k, ref field);
            for (int k = 0; k < Counts(Aid.Tanks); k++)
                foreach (Role role in _aidTanks[k]) World.Add(Own(player, role), player, World.CellOf(MainBase(player)) + (World.Map.IsTurned(World.StartOf(player)) ? -14 : 14));
            for (int k = 0; k < Counts(Aid.Ship); k++) GiveShip(player, k == 1 ? Own(player, Role.Vessel) : Warship(player));
        }
        CountPower();
    }

    /// <summary>What sight gives. It comes when every side has its view.</summary>
    private void OpenAidEyes()
    {
        for (int p = 0; p < Players.Length; p++)
        {
            int count = Math.Min(MostAids, AidsOf(p, Aid.Sight));
            if (count == 0 || IsRaider(p)) continue;
            TeamView view = World.Views[Setup.Players[p].Side];
            view.Vision.KnowAll();
            // The middle of the match: between two neighbours it is the ground on which they meet.
            long x = 0, y = 0;
            for (int q = 0; q < Players.Length; q++) (x, y) = (x + Map.CentreX(HomeOf(q)), y + Map.CentreY(HomeOf(q)));
            view.Light(-1, (int)(x / Players.Length), (int)(y / Players.Length), TeamView.Tower, AidLight, int.MaxValue);
            // Then the doors of the nearest enemies, one for each further region, and with only one enemy his base itself.
            int home = HomeOf(p);
            int[] enemies = [.. Enumerable.Range(0, Players.Length).Where(q => Setup.Players[q].Side != Setup.Players[p].Side && !IsRaider(q)).OrderBy(q => Map.Between(home, HomeOf(q))).ThenBy(q => q)];
            for (int k = 1; k < count && enemies.Length > 0; k++)
            {
                int at = k <= enemies.Length ? World.Map.Front(World.StartOf(enemies[k - 1])) : HomeOf(enemies[0]);
                view.Light(-1, Map.CentreX(at), Map.CentreY(at), TeamView.Tower, AidLightAtFront, int.MaxValue);
            }
            view.Look();
        }

        int HomeOf(int player) => World.Map.Home(World.StartOf(player), Mover.Land);
    }

    private void GiveMoney(int player, int amount) { if (!UnlimitedMoney) Players[player].Money += amount; }

    /// <summary>The command structure that he starts with.</summary>
    private int MainBase(byte player)
    {
        int command = Own(player, Role.Command);
        for (int i = 0; i < World.Count; i++) if (World.Type[i] == command && Owns(player, i)) return i;
        return -1;
    }

    /// <summary>The way from the middle of his base to its front, in cells.</summary>
    private (int X, int Y) WayOut(byte player)
    {
        int home = World.CellOf(MainBase(player)), front = World.Map.Front(World.StartOf(player));
        return (front % Map.Width - home % Map.Width, front / Map.Width - home / Map.Width);
    }

    /// <summary>A cell so far behind the middle of the base, seen from its front: there it stands safe, and out of the way of those who drive out.</summary>
    private int Behind(byte player, int cells)
    {
        int home = World.CellOf(MainBase(player));
        (int x, int y) = WayOut(player);
        int far = Math.Max(1, Numbers.Sqrt(x * x + y * y));
        return Math.Clamp(home / Map.Width - y * cells / far, 0, Map.Height - 1) * Map.Width + Math.Clamp(home % Map.Width - x * cells / far, 0, Map.Width - 1);
    }

    /// <summary>
    /// Puts a building on the nearest good ground around a cell: dry at every tide, with a street around it, away from ramps, as
    /// the computers build. So vents, gold and places stay free, and nobody is shut in. Where nothing fits he gets its price.
    /// </summary>
    private int PutUp(byte player, int type, int middle)
    {
        UnitType building = World.Types[type];
        int start = World.StartOf(player), side = World.Map.IsTurned(start) ? -1 : 1;
        for (int ring = 0; ring <= AidRings; ring++)
            for (int y = -ring; y <= ring; y++)
                for (int x = -ring, across = Math.Abs(y) == ring ? 1 : 2 * ring; x <= ring; x += across)
                {
                    int cx = middle % Map.Width + side * x * AidStep, cy = middle / Map.Width + World.Map.South(start) * y * AidStep, cell = cy * Map.Width + cx + World.Map.ShiftFor(building, start);
                    if ((uint)cx >= World.Map.Wide || (uint)cy >= World.Map.High || CheckPlace(player, type, cell, legs: false, tidy: true) != Site.Fine || World.Map.FootingOf(building, cell) != Footing.Dry || IsUnderUnits(building, cell)) continue;
                    int slot = World.Add(type, player, cell);
                    if (slot < 0) return -1;
                    _supplied.Add(World.IdOf(slot));
                    return slot;
                }
        GiveMoney(player, PriceOf(player, type));
        return -1;
    }

    private bool IsUnderUnits(UnitType building, int cell)
    {
        for (int i = 0; i < World.Count; i++)
            if (World.Alive[i] && World.Kind[i] is not (Mover.Fixed or Mover.Air) && Math.Abs(World.X[i] - Map.MiddleX(building, cell)) < (building.Wide + 2) * Map.CellSize / 2 && Math.Abs(World.Y[i] - Map.MiddleY(building, cell)) < (building.Deep + 2) * Map.CellSize / 2) return true;
        return false;
    }

    /// <summary>First two turrets beside the one at the front with a wall before them, then a gun against aircraft, then one more turret with a wall.</summary>
    private void GiveWalls(byte player, int which)
    {
        (int x, int y) = WayOut(player);
        bool across = Math.Abs(y) >= Math.Abs(x);   // the front looks north or south, so turrets and wall stand from west to east
        int front = World.Map.Front(World.StartOf(player)), aside = (World.Map.IsTurned(World.StartOf(player)) ? -15 : 15) * (across ? 1 : Map.Width);
        if (which == 1) { PutUp(player, Own(player, Role.AntiAir), Behind(player, -14)); return; }
        if (which == 2) aside *= 2;
        int one = PutUp(player, Own(player, Role.Turret), front + aside);
        if (which == 0) PutUp(player, Own(player, Role.Turret), front - aside);
        PutWall(player, which == 0 || one < 0 ? front : World.CellOf(one), across, Math.Sign(across ? y : x));
    }

    /// <summary>A line of wall with a gate, a little way before a place. It is whole at once, and stands neither on a ramp nor close to one. Without room for it he gets its price.</summary>
    private void PutWall(byte player, int place, bool across, int outward)
    {
        int turned = World.Map.IsTurned(World.StartOf(player)) ? -1 : 1;
        foreach (int half in (ReadOnlySpan<int>)[AidHalfWall, AidHalfWall - 3])
            foreach (int further in (ReadOnlySpan<int>)[12, 14, 10, 16, 8, 20, 24])
                foreach (int aside in (ReadOnlySpan<int>)[0, 4, -4, 8, -8, 14, -14, 20, -20])
                {
                    int x = place % Map.Width + (across ? aside * turned : outward * further), y = place / Map.Width + (across ? outward * further : aside * turned);
                    (int fx, int fy, int tx, int ty) = across ? (x - half, y, x + half, y) : (x, y - half, x, y + half);
                    if (fx < 0 || fy < 0 || tx >= World.Map.Wide || ty >= World.Map.High) continue;
                    WallPlan plan = PlanWall(player, Wall.Corner(Map.Width, fy * Map.Width + fx), Wall.Corner(Map.Width, ty * Map.Width + tx), gate: true, int.MaxValue / 2);
                    if (plan.Problem != Site.Fine || plan.Pieces.Any(p => p.There || p.Site != Site.Fine || IsNearRamp(p.Cell))) continue;
                    int line = World.NextLine();
                    foreach (WallPiece piece in plan.Pieces) World.RaiseWall(piece.Cell, player, line, piece.Gate, 0);
                    World.FinishWalls();
                    return;
                }
        GiveMoney(player, (AidHalfWall + 1) * Wall.Price + Wall.GatePrice);

        bool IsNearRamp(int cell)
        {
            for (int dy = -4; dy <= 5; dy++) for (int dx = -4; dx <= 5; dx++) if (cell + dy * Map.Width + dx is var near && Map.InGrid(near) && World.Map.IsRamp(near)) return true;
            return false;
        }
    }

    /// <summary>First an airfield with one aircraft on it, then more: see the table above. They stand on their pads, and drones hover over them.</summary>
    private void GiveAircraft(byte player, int which, ref int field)
    {
        if (which == 0) field = PutUp(player, Own(player, Role.Airfield), Behind(player, 26));
        foreach (Role role in AircraftFor(Setup.Players[player].Union)[which])
        {
            int at = World.CellOf(field >= 0 ? field : MainBase(player));
            int i = World.Add(Own(player, role), player, at);
            if (i >= 0) World.ParkAtHome(i);
        }
    }

    /// <summary>The ship that only his country has, when it is a warship, or that of his union.</summary>
    private int Warship(int player)
    {
        foreach (UnitType type in World.Types.All)
            if (type is { Role: Role.Vessel, Tab: Tab.Ships, Damage: > 0 } && type.Army == Setup.Players[player].Country && IsFor(player, type.Index)) return type.Index;
        return Own(player, Role.Warship);
    }

    /// <summary>A ship goes where water stays at every tide and all around it, in the same basin as the yard: also at low water and between ice it never lies dry.</summary>
    private void GiveShip(byte player, int type)
    {
        int start = World.StartOf(player), home = World.Map.Home(start, Mover.Ship), basin = Basins[World.Map.Harbour(start)], side = World.Map.IsTurned(start) ? -1 : 1;
        for (int ring = 0; ring <= 2 * AidRings; ring++)
            for (int y = -ring; y <= ring; y++)
                for (int x = -ring, across = Math.Abs(y) == ring ? 1 : 2 * ring; x <= ring; x += across)
                {
                    int cx = home % Map.Width + side * x * AidStep, cy = home / Map.Width + World.Map.South(start) * y * AidStep, cell = cy * Map.Width + cx;
                    if ((uint)cx >= World.Map.Wide || (uint)cy >= World.Map.High || Basins[cell] == 0 || basin > 0 && Basins[cell] != basin || !IsRoomy(cell) || !World.Map.CanPark(Mover.Ship, cell) || HasShipNear(cell)) continue;
                    World.Add(type, player, cell);
                    return;
                }
        GiveMoney(player, PriceOf(player, type));

        // Two beside each other would push the second one to the next free cell, and that can be a shallow one.
        bool HasShipNear(int cell)
        {
            for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Kind[i] == Mover.Ship && Map.Between(World.CellOf(i), cell) < 22_000L * 22_000) return true;
            return false;
        }
    }
}
