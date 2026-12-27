namespace TidebreakWars.Rules;

// Powers of a commander, point 15 of docs/threads.md. Whoever destroys something earns points, and whoever loses something a
// few. Two times in a match he chooses one of three powers, and each use costs points. Boon.cs has the numbers, World.Boons.cs
// what the powers do to units, BoonMind.cs how computers use them. The rules are told in docs/rules.md.
public sealed partial class Match
{
    /// <summary>Brine-fire for one point.</summary>
    public const int WorthOfPoint = 200;
    private const int LossCounts = 33, BuildingCounts = 50; // percent of the price: for whoever loses it, and of a building
    /// <summary>After somebody has held the sea nobody can do it again for a while, or the tide would never come.</summary>
    public const int SeaRests = 90 * Tide.TicksPerSecond;
    private const int OffersOf = 3;

    private BoonState[] _boons = [];                // of each player, or none
    private readonly List<BoonMind> _boonMinds = [];
    private BoonKind[][] _offers = [];              // what can be chosen in each step: the same for everybody
    private int _boonsUsed, _seaRest;

    /// <summary>Powers that somebody has used and that are not over.</summary>
    public readonly List<UsedBoon> UsedBoons = [];

    /// <summary>Whether this match has powers.</summary>
    public bool HasBoons => _boons.Length > 0;

    private void StartBoons()
    {
        if (!Setup.Boons || !HasBases) return;
        _boons = [.. Players.Select(_ => new BoonState())];
        World.LossList = [];
        // The seed draws, but not with the dice of the match. To hold the sea can always be chosen where there is a tide.
        var dice = new Random64(Setup.Seed * 71 + 15);
        _offers = [.. Boon.Opens.Select((_, step) =>
        {
            List<BoonKind> all = [.. Boon.All.Where(b => b.Step == step && (b.Kind != BoonKind.Hold || !Map.Clock.Still)).Select(b => b.Kind)];
            while (all.Count > OffersOf) all.RemoveAt(all[0] == BoonKind.Hold ? 1 + dice.Next(all.Count - 1) : dice.Next(all.Count));
            return all.ToArray();
        })];
    }

    // ---- What the screen and the computer ask ----

    /// <summary>What a player has earned and chosen, or null when he has no powers: the match has none, or he only sends waves.</summary>
    public BoonState? BoonsOf(int player) => HasBoons && !IsRaider(player) ? _boons[player] : null;

    /// <summary>What a player can choose now, or nothing.</summary>
    public IReadOnlyList<BoonKind> OffersFor(int player) => BoonsOf(player) is { } own && own.Chosen.Count < own.Opened && !Players[player].Out ? _offers[own.Chosen.Count] : [];

    /// <summary>What everybody can choose in a step, from 0 on.</summary>
    public IReadOnlyList<BoonKind> OffersIn(int step) => _offers[step];

    /// <summary>Ticks until a player can use a power again, whatever it costs.</summary>
    public int BoonRest(int player, BoonKind kind) => BoonsOf(player) is not { } own ? 0 : Math.Max(0, Math.Max(own.ReadyAt[(int)kind], kind == BoonKind.Hold ? _seaRest : 0) - World.Tick);

    /// <summary>Why a player cannot use a power now.</summary>
    public BoonLack WhyNotBoon(int player, BoonKind kind)
    {
        if (BoonsOf(player) is not { } own || !own.Chosen.Contains(kind) || Players[player].Out) return BoonLack.NotChosen;
        if (kind == BoonKind.Hold && World.Tick < _seaRest) return BoonLack.SeaHeld;
        if (World.Tick < own.ReadyAt[(int)kind]) return BoonLack.Rests;
        if (own.Points < Boon.Of(kind).Price) return BoonLack.Points;
        return kind == BoonKind.Drop && World.FreeSlots < 20 ? BoonLack.Full : BoonLack.None;
    }

    /// <summary>The same for a place. It says nothing about enemies that the player does not see.</summary>
    public BoonLack WhyNotBoon(int player, BoonKind kind, int cell)
    {
        if (WhyNotBoon(player, kind) is var lack && lack != BoonLack.None || kind == BoonKind.Hold) return lack;
        if (!Map.InGrid(cell) || !Map.Has(cell)) return BoonLack.OffMap;
        // A plane takes a photo of anything. For the rest one has to know what is there.
        if (kind != BoonKind.Photo && !World.Views[Setup.Players[player].Side].Knows(cell)) return BoonLack.Unknown;
        return kind == BoonKind.Drop && !CanLand(cell) ? BoonLack.Wet : BoonLack.None;
    }

    private bool CanLand(int cell) => Map.CanPark(Mover.Foot, cell) && !Map.IsClosed(Mover.Land, cell, World.Tick) && !Map.IsClosed(Mover.Land, cell, World.Tick + Boon.Of(BoonKind.Drop).Delay);

    /// <summary>The soldiers that jump: two squads with rifles and two with rockets of the own army.</summary>
    public int[] Jumpers(int player)
    {
        int rifles = Own(player, Role.Rifles), rockets = Own(player, Role.Rockets);
        return [.. ((int[])[rifles, rockets, rifles, rockets]).Where(t => t >= 0)];
    }

    /// <summary>Development only, for tests and pictures: points as if they were earned, and a power as if it was chosen.</summary>
    public void GiveBoons(int player, int points, params BoonKind[] powers)
    {
        if (BoonsOf(player) is not { } own) return;
        own.Worth += (long)points * WorthOfPoint;
        own.Chosen.AddRange(powers.Where(p => !own.Chosen.Contains(p)));
    }

    // ---- Orders ----

    private static bool IsBoon(int type) => (uint)type < (uint)Boon.All.Length;

    private void ChooseBoon(Command order)
    {
        if (IsBoon(order.Type) && OffersFor(order.Player).Contains((BoonKind)order.Type)) _boons[order.Player].Chosen.Add((BoonKind)order.Type);
    }

    private void UseBoon(Command order)
    {
        if (!IsBoon(order.Type) || WhyNotBoon(order.Player, (BoonKind)order.Type, order.Cell) != BoonLack.None) return;
        Boon boon = Boon.Of((BoonKind)order.Type);
        BoonState own = _boons[order.Player];
        int tick = World.Tick, works = tick + Math.Max(1, boon.Delay); // powers run at the end of a tick
        own.Spent += boon.Price;
        own.ReadyAt[order.Type] = tick + boon.Rest;
        (int x, int y) = boon.Kind == BoonKind.Hold ? (0, 0) : (Map.CentreX(order.Cell), Map.CentreY(order.Cell));
        if (boon.Kind == BoonKind.Hold) _seaRest = works + boon.Lasts + SeaRests;
        UsedBoons.Add(new UsedBoon(_boonsUsed++, boon.Kind, order.Player, x, y, tick, works, works + boon.Lasts));
        Tell(EventKind.BoonUsed, order.Player, order.Type, x, y);
    }

    // ---- Every tick ----

    private void RunBoons()
    {
        if (!HasBoons) return;
        CountPoints(World.LossList!);
        int tick = World.Tick;
        foreach (UsedBoon used in UsedBoons)
        {
            if (tick < used.Works) continue;
            Boon boon = Boon.Of(used.Kind);
            byte side = Setup.Players[used.Player].Side;
            if (tick == used.Works)
            {
                Tell(EventKind.BoonWorks, used.Player, (int)used.Kind, used.X, used.Y);
                switch (used.Kind)
                {
                    case BoonKind.Smoke: World.LaySmoke(side, used.X, used.Y, boon.Radius, used.Until); break;
                    case BoonKind.Hold: World.HoldSea(boon.Lasts); break;
                    case BoonKind.Rush: World.Hasten(side, used.Player, used.X, used.Y, boon.Radius); break;
                    case BoonKind.Dark: World.Darken(side, used.Player, used.X, used.Y, boon.Radius); break;
                    case BoonKind.Drop: Land(used); break;
                }
            }
            if (used.Kind == BoonKind.Repair) World.RepairAround(side, used.X, used.Y, boon.Radius, boon.Lasts, tick - used.Works);
            else if (used.Kind == BoonKind.Photo) World.Photograph(side, used.Player, used.Number, used.X, used.Y, boon.Radius, used.Until);
        }
        UsedBoons.RemoveAll(u => tick >= u.Until);
    }

    private void CountPoints(List<(int Type, byte Owner, int By, bool Lost)> toll)
    {
        foreach ((int type, byte owner, int by, bool lost) in toll)
        {
            long worth = World.Types[type].Cost * (World.Types[type].IsBuilding ? BuildingCounts : 100L) / 100;
            if (by >= 0 && by < Players.Length && Setup.Players[by].Side != Setup.Players[owner].Side) _boons[by].Worth += worth;
            if (lost && by != owner) _boons[owner].Worth += worth * LossCounts / 100;
        }
        toll.Clear();
        for (int p = 0; p < Players.Length; p++)
            while (!IsRaider(p) && _boons[p].Opened < Boon.Opens.Length && _boons[p].Earned >= Boon.Opens[_boons[p].Opened])
            {
                _boons[p].Opened++;
                Tell(EventKind.BoonOpen, p, _boons[p].Opened - 1);
            }
    }

    /// <summary>The soldiers touch the ground. Where the sea has come meanwhile they swim.</summary>
    private void Land(UsedBoon used)
    {
        if (Players[used.Player].Out) return; // he has fallen meanwhile, and nobody would lead them
        int cell = Map.CellAt(used.X, used.Y);
        foreach (int type in Jumpers(used.Player)) World.Add(type, used.Player, cell);
    }

    private void AddBoons(ref Hash hash)
    {
        foreach (BoonState own in _boons)
        {
            hash.Add(own.Worth);
            hash.Add((long)own.Spent << 32 | (uint)own.Opened);
            foreach (BoonKind kind in own.Chosen) hash.Add((int)kind + 1);
            foreach (int ready in own.ReadyAt) hash.Add(ready);
        }
        if (HasBoons) hash.Add((long)_boonsUsed << 32 | (uint)_seaRest);
        foreach (UsedBoon used in UsedBoons) { hash.Add((long)used.Number << 32 | (uint)((int)used.Kind << 8 | used.Player)); hash.Add((long)used.X << 32 | (uint)used.Y); hash.Add((long)used.Works << 32 | (uint)used.Until); }
    }
}
