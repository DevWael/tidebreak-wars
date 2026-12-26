using TidebreakWars.Record;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The witness sees what really happens in a match. Together with the medal tool this shows that every medal can be won.</summary>
public class WitnessTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private static readonly int Middle = 100 * Grid.Width + 90; // on the flats, away from both bases
    private readonly Match _match;
    private readonly Witness _witness = new(0);
    private World World => _match.World;

    public WitnessTests()
    {
        _match = new Match(Today.Bases(5));
        World.KeepEvents = true;
    }

    private int Type(string id) => World.Types.Find(id);
    private int Full(int unit) => World.TypeOf(unit).Health * 100;
    private int Add(string id, byte player, int cell, Stance stance = Stance.HoldFire, bool legs = false)
    {
        int unit = World.Add(Type(id), player, cell, legs);
        World.Stances[unit] = stance;
        return unit;
    }

    private PlayedDeeds Run(int ticks, Func<bool>? until = null) => Run(_match, _witness, ticks, until);
    private static PlayedDeeds Run(Match match, Witness witness, int ticks, Func<bool>? until = null)
    {
        for (int t = 0; t < ticks && match.Winner < 0 && until?.Invoke() != true; t++) { match.World.Events.Clear(); match.Step(); witness.Note(match); }
        return witness.Deeds!;
    }
    private PlayedDeeds Until(int tick) => Run(tick - World.Tick);

    [Fact]
    public void It_changes_nothing_and_counts_for_each_side()
    {
        MatchSetup setup = Today.Duel(3, BotLevel.Hard, BotLevel.Medium);
        Match alone = new(setup), watched = new(setup);
        watched.World.KeepEvents = true;
        Witness[] both = [new(0), new(1)];
        while (alone.Winner < 0)
        {
            alone.Step();
            watched.World.Events.Clear();
            watched.Step();
            foreach (Witness witness in both) witness.Note(watched);
            foreach (Witness witness in both) witness.Note(watched); // the same tick twice counts once
        }
        Assert.Equal(alone.Fingerprint(), watched.Fingerprint());
        for (int me = 0; me < 2; me++)
        {
            PlayedDeeds deeds = both[me].Deeds!;
            Assert.InRange(deeds.EbbVents + deeds.FloodVents, 1, watched.VentsTaken[me]);
            Assert.InRange(deeds.EbbKills + deeds.FloodKills, 1, watched.World.LostInBattle[1 - me]);
            Assert.Equal((0, 0, 0, 0), (deeds.AtSea, deeds.BuildingsLost, deeds.FloodRaid, deeds.Captured));
        }
        Assert.True(both[1 - watched.Winner].Deeds!.Behind > 0);
    }

    [Fact]
    public void With_three_teams_only_what_the_own_team_destroyed_counts()
    {
        MatchSetup setup = MatchSetup.Teams(5, Map.PracticeEight, "1v1v1");
        var match = new Match(setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] });
        match.World.KeepEvents = true;
        var witness = new Witness(0);
        int tank = Type("halberd"), cell = match.World.Map.Home(match.World.StartOf(1), Mover.Land);
        int first = match.World.Add(tank, 1, cell), second = match.World.Add(tank, 1, cell);
        int kills = 0;
        foreach ((int victim, int by) in new[] { (first, 2), (second, 0) })
        {
            match.World.Events.Clear();
            match.World.Harm(victim, int.MaxValue, by);
            match.Step();
            witness.Note(match);
            Assert.Equal(by == 0 ? ++kills : kills, witness.Deeds!.EbbKills);
        }
    }

    /// <summary>Whole matches on every sea. The record works out from the time what the sea did, and that has to be what the match really had.</summary>
    [Theory]
    [InlineData(SeaSpeed.Normal), InlineData(SeaSpeed.Slow), InlineData(SeaSpeed.VerySlow), InlineData(SeaSpeed.LowWater), InlineData(SeaSpeed.HighWater)]
    public void The_record_of_a_match_knows_the_same_sea_as_the_match(SeaSpeed sea)
    {
        var match = new Match(Today.Duel(3, BotLevel.Hard, BotLevel.Admiral) with { Sea = sea, PointsToWin = sea == SeaSpeed.Slow ? 3000 : 1000 });
        match.World.KeepEvents = true;
        Witness[] both = [new(0), new(1)];
        int floods = 0;
        for (TidePhase before = TidePhase.Ebb; match.Winner < 0;)
        {
            match.World.Events.Clear();
            match.Step();
            foreach (Witness witness in both) witness.Note(match);
            TidePhase now = match.World.Map.Clock.Phase(match.World.Tick);
            if (before == TidePhase.Flood && now == TidePhase.Falling) floods++;
            before = now;
        }
        bool still = sea >= SeaSpeed.LowWater;
        Assert.True(sea != SeaSpeed.Slow || floods > 0, "This match has to be long enough for a whole Flood.");
        PlayedMatch played = PlayedMatch.Read(PlayedMatch.Of(match, match.Winner, [], DateTime.UtcNow, "", 0, both[match.Winner].Deeds).Line())!;
        Assert.Equal((sea.ToString(), still, still ? null : match.World.Map.Clock.Phase(match.World.Tick), floods), (played.Sea, played.Clock == null, played.LastPhase, played.Floods));
        PlayedDeeds deeds = played.Deeds!;
        Assert.True(sea != SeaSpeed.LowWater || (deeds.FloodVents, deeds.FloodKills, deeds.HeldFlood) == default);
        Assert.True(sea != SeaSpeed.HighWater || (deeds.EbbVents, deeds.EbbKills, deeds.HeldFlood) == default);
        // Even the greatest deeds win nothing about the tide where there is none.
        PlayedMatch great = played with { Deeds = deeds with { EbbVents = 9, FloodVents = 9, EbbKills = 99, FloodKills = 99, HeldFlood = 9, FloodRaid = 9, AtSea = 9 } };
        if (still) Assert.DoesNotContain(Medal.Count([great, great]), s => s.Medal.Tide && (s.Won != null || s.Progress > 0 || s.Closest != ""));
    }

    [Fact]
    public void Who_missed_a_part_of_the_match_says_nothing()
    {
        Assert.Null(_witness.Deeds);
        Run(20);
        Assert.NotNull(_witness.Deeds);
        _match.Step();
        _match.Step();
        _witness.Note(_match);
        Assert.Null(_witness.Deeds);
        var late = new Witness(0);
        late.Note(_match);
        Assert.Null(late.Deeds);
        var blind = new Witness(0);
        var quiet = new Match(Today.Bases(5)); // it keeps no events
        quiet.Step();
        blind.Note(quiet);
        Assert.Null(blind.Deeds);
    }

    [Fact]
    public void Engineers_who_take_a_building_are_seen_by_both_sides()
    {
        int hangar = Add("war-hangar", 1, Home - 22 * Grid.Width), crew = Add("engineers", 0, Home - 12 * Grid.Width);
        World.Health[hangar] = Full(hangar) / 3;
        for (int i = 0; i < World.Count; i++) World.Stances[i] = Stance.HoldFire; // nobody else has a part in this
        var enemy = new Witness(1);
        for (int t = 0; t < 4; t++) Step();
        _match.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(hangar), [World.IdOf(crew)]));
        for (int t = 0; t < 400; t++) Step();
        Assert.Equal((1, 0, 0), (_witness.Deeds!.Captured, _witness.Deeds.BuildingsLost, _witness.Deeds.FloodRaid));
        Assert.Equal((0, 1), (enemy.Deeds!.Captured, enemy.Deeds.BuildingsLost));

        void Step() { World.Events.Clear(); _match.Step(); _witness.Note(_match); enemy.Note(_match); }
    }

    [Fact]
    public void A_crew_that_keeps_winning_reaches_the_highest_level()
    {
        int tank = Add("halberd", 0, Middle, Stance.Guard); // far from the turret, which would do a part of the work
        for (int n = 0; n < 30 && World.Rank[tank] < World.Ranks; n++)
        {
            int prey = Add("mule", 1, Middle + 20);
            World.Health[tank] = Full(tank); // somebody repairs it between two fights
            Run(600, () => !World.Alive[prey]);
        }
        Assert.Equal((3, true), (_witness.Deeds!.TopRank, _witness.Deeds.EbbKills + _witness.Deeds.FloodKills >= 7));
    }

    [Fact]
    public void Five_buildings_on_legs_work_above_the_flood()
    {
        // Every place on the flats where a plant can stand on legs, far enough from each other.
        int plant = Type("fusion-plant"), built = 0;
        var used = new List<int>();
        for (int cell = 0; cell < World.Map.Cells && built < 6; cell += 7)
        {
            if (World.Map.IsClosed(Mover.Land, cell, 0) || !World.Map.IsClosed(Mover.Land, cell, Tide.FloodAt) || !World.CanPlace(plant, cell, true) || used.Any(u => World.DistanceTo(u, cell) < 60_000L * 60_000)) continue;
            Add("fusion-plant", 0, cell, legs: built < 5); // the sixth has no legs, so the sea stops it
            used.Add(cell);
            built++;
        }
        Assert.Equal(6, built);
        Assert.Equal(0, Until(Tide.FloodAt - 1).AtSea);
        Assert.Equal(5, Until(Tide.FloodAt + 100).AtSea);
    }

    [Fact]
    public void Only_what_falls_in_one_flood_is_a_raid()
    {
        int[] plants = [.. Enumerable.Range(0, 4).Select(n => Add("fusion-plant", 1, Middle + n * 14))];
        int own = Add("fusion-plant", 0, Home + 20 * Grid.Width);
        void Hit(int building)
        {
            byte by = World.Player[building] == 0 ? (byte)1 : (byte)0;
            int drone = Add("shrike", by, World.CellOf(building) + 8 * Grid.Width); // the sea does not matter to it
            World.Health[building] = 1;
            World.Views[1 - World.Team[building]].Light(-1, World.X[building], World.Y[building], TeamView.FromAbove, 60_000, World.Tick + 2000);
            Run(2);
            _match.Give(new Command(by, OrderKind.Attack, -1, World.IdOf(building), [World.IdOf(drone)]));
        }
        Hit(plants[0]);
        Assert.Equal(0, Run(1200, () => !World.Alive[plants[0]]).FloodRaid); // at Ebb
        Assert.False(World.Alive[plants[0]]);
        Until(Tide.FloodAt + 1);
        Hit(plants[1]);
        Hit(plants[2]);
        Hit(own);
        PlayedDeeds deeds = Run(1500, () => !World.Alive[plants[1]] && !World.Alive[plants[2]] && !World.Alive[own]);
        Assert.Equal((2, 1), (deeds.FloodRaid, deeds.BuildingsLost));
        Until(Tide.Cycle + Tide.FloodAt + 1);
        if (World.Alive[plants[3]]) { Hit(plants[3]); Run(1500, () => !World.Alive[plants[3]]); }
        Assert.Equal(2, _witness.Deeds!.FloodRaid); // the next Flood begins from nothing
    }

    [Fact]
    public void Wrecks_that_are_collected_count()
    {
        int tank = Add("halberd", 0, Home + 20 * Grid.Width);
        _match.Wrecks.Add(new Match.Wreck(World.X[tank], World.Y[tank], 100, 0));
        _match.Wrecks.Add(new Match.Wreck(World.X[tank] + 2000, World.Y[tank], 100, 0));
        Assert.Equal(2, Run(40).Wrecks);
    }

    [Theory]
    [InlineData(SeaSpeed.Normal, 1), InlineData(SeaSpeed.Slow, 2)]
    public void Vents_that_are_held_through_a_whole_flood(SeaSpeed sea, int slower)
    {
        var match = new Match(Today.Duel(5) with { Sea = sea, PointsToWin = 9000 });
        match.World.KeepEvents = true;
        var witness = new Witness(0);
        for (int v = 0; v < 2; v++) (match.Owner[v], match.Taker[v], match.Capture[v]) = (0, 0, Match.CaptureTime);
        Run(match, witness, Tide.FloodAt * slower + 10);
        Assert.Equal((2, 0, 0), (witness.Deeds!.EbbVents, witness.Deeds.FloodVents, witness.Deeds.HeldFlood));
        // One is lost for a moment. It counts as taken again, but not as held.
        match.Owner[1] = 1;
        Run(match, witness, 5);
        match.Owner[1] = 0;
        Run(match, witness, (Tide.FallingAt - Tide.FloodAt) * slower);
        Assert.Equal((2, 1, 1), (witness.Deeds.EbbVents, witness.Deeds.FloodVents, witness.Deeds.HeldFlood));
    }

    [Fact]
    public void How_far_one_was_behind_stays_known()
    {
        var match = new Match(Today.Duel(5));
        match.World.KeepEvents = true;
        var witness = new Witness(0);
        match.Points[1] = 150 * Tide.TicksPerSecond;
        Run(match, witness, 5);
        match.Points[0] = 400 * Tide.TicksPerSecond;
        Assert.Equal(150, Run(match, witness, 5).Behind);
    }
}
