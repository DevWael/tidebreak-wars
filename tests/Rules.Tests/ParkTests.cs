using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>How units stand when they have come to rest: ships in a bay, a yard in front of a factory, a shoal when the sea comes. docs/drills.md</summary>
public class ParkTests(ITestOutputHelper output)
{
    [Fact]
    public void They_find_room()
    {
        List<ParkResult> all = ParkDrill.RunAll();
        output.WriteLine(ParkResult.Head);
        foreach (ParkResult one in all) output.WriteLine(one.ToString());
        // Thirty ships in a bay for half of them: water around each, all bows the same way, and the way out is free.
        Assert.All(all.Where(r => r.Count == 60), r => Assert.True(r.Inside <= 4 && r.Tight <= 8 && r.Along >= 90 && r.Lost == 0, r.ToString())); // from a played match: before, all sixty lay hull to hull
        Assert.All(all.Where(r => r.Who == "fleet" && r.Count < 60), r => Assert.True(r.Inside == 0 && r.Tight == 0 && (r.Along >= 95 || r.Drill == "attack") && r.Free >= 80 && r.Lost == 0, r.ToString()));
        // A yard: a few of each kind stand alone, the others beside their own, and everybody gets out.
        Assert.All(all.Where(r => r.Drill.StartsWith("yard")), r => Assert.True(r.Tight == 0 && r.Along >= 95 && r.Free == 100 && r.Lost == 0 && (r.Count < 30 || r.Kinds >= 90), r.ToString()));
        // The shoal has room for about thirty. Before, half of twelve drowned.
        Assert.All(all.Where(r => r.Drill == "shoal" && r.Count <= 30), r => Assert.True(r.Lost == 0 && (r.Count > 20 || r.Inside == 0), r.ToString()));
        Assert.All(all.Where(r => r.Drill == "field"), r => Assert.True(r.Tight == 0, r.ToString()));
    }

    /// <summary>What was wrong before, so that nobody makes a drill easier by mistake.</summary>
    [Theory]
    [InlineData("shoal", 12)]
    [InlineData("bay", 30)]
    [InlineData("dock", 30)]
    [InlineData("yard", 30)]
    public void It_was_wrong_before(string drill, int count)
    {
        ParkResult before = ParkDrill.Run(drill, count, Wit.Parks | Wit.Berths);
        Assert.True(before.Silly > 25, before.ToString());
    }

    /// <summary>A ground that is exactly the same from both sides, with a bay and a field for each: turned round, or with left and right exchanged.</summary>
    private static Map Mirrored(bool facing)
    {
        const int Wide = 320, High = 288, Land = 4500, Sea = -8000;
        string title = $"Mirrored ground {(facing ? "with left and right exchanged" : "turned round")}";
        var ground = new short[Wide * High];
        var kind = new byte[Wide * High];
        Array.Fill(kind, (byte)Array.FindIndex(GroundKind.All, g => g.Id == "grass"));
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                (int ox, int oy) = facing ? (Math.Min(x, Wide - 1 - x), y) : y < High / 2 ? (x, y) : (Wide - 1 - x, High - 1 - y);
                bool field = ox is >= 4 and < 130 && oy is >= 4 and < 60, coast = ox is >= 20 and < 84 && oy is >= 70 and < 130, bay = ox is >= 32 and < 70 && oy is >= 82 and < 118, mouth = ox is >= 70 and < 84 && oy is >= 94 and < 106;
                ground[y * Wide + x] = (short)(field || coast && !bay && !mouth ? Land : Sea);
            }
        int[] Mm(int x, int y, int side) => side == 0 ? [x * Map.CellSize + 1000, y * Map.CellSize + 1000] : [(Wide - 1 - x) * Map.CellSize + 1000, (facing ? y : High - 1 - y) * Map.CellSize + 1000];
        StartPlace Start(int side) => new(Mm(12, 12, side), Mm(100, 100, side), Mm(100, 100, side), Mm(13, 13, side), 4, 4);
        MapFile.Lay(new MapPlan(title, "", true, true, [Start(0), Start(1)], [], [], Facing: facing), Wide, High, ground, kind);
        return new Map(title);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Both_sides_get_mirrored_places(bool facing)
    {
        Map map = Mirrored(facing);
        var world = new World(5, 200, WorldSettings.WithBases, map: map);
        string[] ships = ["lamplighter", "groundswell", "coxswain", "moray", "oxcart", "splinter"], made = ["halberd", "gun-truck", "mule"];
        var units = new List<int>[2] { [], [] };
        int Own(int side, int x, int y) => y * map.Width + x is var cell && side == 0 ? cell : map.Opposite(cell);
        int Add(string id, int side, int cell) { int i = world.Add(world.Types.Find(id), (byte)side, cell, quietly: true); units[side].Add(i); return i; }
        void Send(int side, int cell, params int[] who) => world.Give(new Command((byte)side, OrderKind.Move, cell, -1, [.. who.Select(world.IdOf)]));
        int[] factory = [.. Enumerable.Range(0, 2).Select(side => world.Add(world.Types.Find("foundry"), (byte)side, Own(side, 60, 15), quietly: true))];
        world.Step();
        for (int n = 0; n < 24; n++) for (int side = 0; side < 2; side++) Add(ships[n % ships.Length], side, Own(side, 100 + n % 4 * 12, 80 + n / 4 * 8));
        // Six into the bay in one order, and the others there one after the other: there is no room for all.
        for (int side = 0; side < 2; side++) { Send(side, Own(side, 50, 100), [.. units[side].Take(6)]); foreach (int i in units[side].Skip(6)) Send(side, Own(side, 50, 100), i); }
        for (int n = 0; n < 12; n++)
            for (int side = 0; side < 2; side++)
            {
                int i = world.AddInside(world.Types.Find(made[n % made.Length]), factory[side]);
                units[side].Add(i);
                world.ComesOutOf(i, factory[side]);
                Send(side, world.CellOf(factory[side]) + map.South(side) * 14 * map.Width, i);
            }
        for (int tick = 0; tick < 3; tick++) world.Step();
        string[] Places(int side) => [.. units[side].Select(i => $"{world.TypeOf(i).Id} {(side == 0 ? world.GoalOf(i) : map.Opposite(world.GoalOf(i)))}")];
        Assert.Equal(Places(0), Places(1));
        Assert.Equal(36, Places(0).Distinct().Count());
        Assert.All(units[0], i => Assert.True(world.GoalOf(i) >= 0));
        Assert.Contains(units[0].Take(24), i => world.GoalOf(i) % map.Width > 84); // some wait outside
    }

    /// <summary>On a map with left and right exchanged the second player looks at his base from the same side as the first. His vehicles once left the factory through the back.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void New_vehicles_leave_by_the_front_on_both_sides(bool facing)
    {
        Map map = Mirrored(facing);
        var match = new Match(Today.Bases(1) with { Map = map.Title });
        World world = match.World;
        int[] unit = [-1, -1], factory = [-1, -1];
        for (int side = 0; side < 2; side++)
        {
            int cell = 30 * map.Width + 60;
            factory[side] = world.Add(world.Types.Find("war-hangar"), (byte)side, side == 0 ? cell : map.Opposite(cell), quietly: true);
            match.Players[side].Money = 50_000;
            match.Give(new Command((byte)side, OrderKind.Build, -1, -1, [world.IdOf(factory[side])], Type: world.Types.Find("skiff-lancer")));
        }
        for (int tick = 0; tick < 120 * Tide.TicksPerSecond && unit.Any(u => u < 0); tick++)
        {
            match.Step();
            for (int side = 0; side < 2; side++)
                if (unit[side] < 0) unit[side] = Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Player[i] == side && world.TypeOf(i).Id == "skiff-lancer" && world.GoalOf(i) >= 0, -1);
        }
        Assert.All(unit, u => Assert.True(u >= 0));
        for (int side = 0; side < 2; side++) Assert.True((world.GoalOf(unit[side]) / map.Width - world.CellOf(factory[side]) / map.Width) * map.South(side) > 0, $"side {side}");
    }

    /// <summary>What somebody saw in a played match: a queue in a river bed with the sea coming, four outside the fort they were sent into, a yard mixed up after a fight.</summary>
    [Fact]
    public void What_was_seen_in_a_match_does_not_happen_any_more()
    {
        List<SeenResult> now = SeenDrill.RunAll(), before = SeenDrill.RunAll(without: Wit.Parks | Wit.Berths);
        foreach (SeenResult one in now) output.WriteLine($"{one}, before {before.First(b => b.Drill == one.Drill).Bad:F1}");
        double Bad(List<SeenResult> all, string drill) => all.First(r => r.Drill == drill).Bad;
        Assert.All(now.Where(r => r.Drill.StartsWith("river") || r.Drill == "wet-feet"), r => Assert.Equal(0, r.Lost));
        Assert.All(now.Where(r => r.Drill.StartsWith("river") && r.Drill != "river-twice"), r => Assert.True(r.Bad < 0.6, r.ToString()));
        Assert.True(Bad(before, "river") > 2 && Bad(before, "wet-feet") > 10 && Bad(before, "fort-near") >= 4, "the drills are easier than they were");
        Assert.True(Bad(now, "wet-feet") < 3 && Bad(now, "fort") == 0 && Bad(now, "fort-near") == 0 && Bad(now, "door") == 0 && Bad(now, "yard-fight") <= 2 && Bad(now, "yard-chase") <= 1, string.Join("\n", now));
        Assert.True(Bad(before, "mouth") >= 6 && Bad(now, "mouth") <= 2 && Bad(before, "home") >= 6 && Bad(now, "home") <= 2 && Bad(before, "hides") >= 2 && Bad(now, "hides") == 0 && Bad(before, "bay") >= 8 && Bad(now, "bay") <= 4, string.Join("\n", now.Concat(before)));
    }

    /// <summary>They stop on the bank, and the player gives the same order again: he means it. Computers repeat their orders all the time, and do not have that.</summary>
    [Fact]
    public void Whoever_says_it_twice_means_it()
    {
        SeenResult now = SeenDrill.Run("river-twice"), before = SeenDrill.Run("river-twice", Wit.Insists);
        Assert.True(now.Done >= before.Done + 10 && now.Lost == 0, $"{now}\n{before}");
        var match = new Match(MatchSetup.Bases(1, null, BotLevel.Easy));
        Assert.Equal((true, false), ((match.World.Wits[0] & Wit.Insists) != 0, (match.World.Wits[1] & Wit.Insists) != 0));
    }

    [Fact]
    public void The_same_yard_fills_the_same_way_every_time()
    {
        ulong Print(int count)
        {
            ulong print = 0;
            ParkDrill.Run("yard", count, watch: w => print = print * 31 + w.Fingerprint());
            return print;
        }
        Assert.Equal(Print(12), Print(12));
    }
}
