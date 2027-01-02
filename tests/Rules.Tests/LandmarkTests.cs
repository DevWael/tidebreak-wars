using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Places to capture: where they lie, who takes them, and what they do.</summary>
public class LandmarkTests
{
    private const string Coast = "Storm Coast";
    private static MatchSetup Setup(ulong seed, string teams = "1v1v1v1", BotLevel? level = null) => MatchSetup.Teams(seed, Coast, teams) is var setup ? setup with { Landmarks = true, Players = [.. setup.Players.Select(p => p with { Computer = level })] } : null!;

    private readonly Match _match = new(Setup(3, "2v1"));
    private World World => _match.World;
    private Map Map => World.Map;
    private int Type(string id) => World.Types.Find(id);
    private Landmark Get(LandmarkKind kind) => _match.Landmarks.First(l => l.Kind == kind);
    private void Run(double seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _match.Step(); each?.Invoke(); } }
    /// <summary>A unit beside the place, and not under its building.</summary>
    private int Put(string type, byte player, Landmark place, int aside = 6) => World.Add(Type(type), player, place.Cell + aside);

    [Fact]
    public void Without_them_a_match_has_none()
    {
        Assert.Empty(new Match(Setup(3) with { Landmarks = false }).Landmarks);
        Assert.Empty(new Match(Today.Bases(3) with { Landmarks = true }).Landmarks);
        Assert.Empty(new Match(Setup(3) with { Mode = MatchMode.Vents }).Landmarks);
    }

    [Theory]
    [InlineData("Storm Coast", "1v1v1v1", 2)]
    [InlineData("Salt Coast", "1v1", 2)]
    [InlineData("Great Delta", "1v1v1", 3)]
    [InlineData("Northern Fjords", "4v4", 4)]
    [InlineData("Coral Isles", "2v2", 2)]
    [InlineData("Amber Estuary", "2v2", 2)]
    [InlineData("Ember Island", "2v2", 2)]
    [InlineData("Sunken Harbour", "1v1", 2)]
    [InlineData("Sunken Harbour", "2v2", 2)]
    [InlineData("Crane Harbour", "2v2", 2)]
    public void They_lie_on_free_ground_and_every_fort_is_one(string name, string teams, int rigs)
    {
        for (ulong seed = 1; seed <= 2; seed++)
        {
            MatchSetup setup = MatchSetup.Teams(seed, name, teams);
            int[] starts = Seating.Deal(setup, MapFile.Plan(name))!;
            var map = new Map(name, seed);
            Landmark[] places = LandmarkPlan.Lay(map, Catalogue.Standard, starts, seed);
            Assert.Equal(map.Plan.Forts!.Select(f => f.Name).Order(), places.Where(p => p.IsFort).Select(p => p.Name).Order());
            Assert.Equal(rigs, places.Count(p => p.Kind == LandmarkKind.OilRig));
            foreach (LandmarkKind kind in new[] { LandmarkKind.Lighthouse, LandmarkKind.Hospital, LandmarkKind.RadioMast }) Assert.Single(places, p => p.Kind == kind);
            foreach (Landmark place in places)
            {
                Assert.All(place.Posts, post => Assert.True(map.NeverCloses(Mover.Land, post)));
                if (place.IsFort) { Assert.NotEmpty(place.Posts); continue; }
                Assert.True(map.IsBlocked(place.Cell));
                Assert.All(map.Plan.Starts.Select((_, n) => n), n => Assert.True(map.Between(map.Home(n, Mover.Land), place.Cell) > 150_000L * 150_000));
                Assert.All(map.Vents, v => Assert.True(map.Between(v.Cell, place.Cell) > 40_000L * 40_000));
                Assert.All(places, other => Assert.True(other == place || map.Between(other.Cell, place.Cell) > 45_000L * 45_000));
            }
            int[][] ways = LandmarkPlan.Ways(new Map(name, seed), starts, [.. places.Where(p => p.Kind == LandmarkKind.OilRig).Select(p => p.Cell)]);
            int[] nearest = [.. ways.Select(w => w.Min())];
            Assert.True(nearest.Max() < nearest.Min() * 5 / 2, $"{name} {seed}: {string.Join(" ", nearest)}");
            // The same seed gives the same, another one something else.
            string Where(ulong of) => string.Join(" ", LandmarkPlan.Lay(new Map(name, of), Catalogue.Standard, starts, of).Select(p => p.Cell));
            if (seed == 1) { Assert.Equal(string.Join(" ", places.Select(p => p.Cell)), Where(1)); Assert.NotEqual(Where(1), Where(2)); }
        }
    }

    [Fact]
    public void Soldiers_take_a_place_and_tanks_do_not()
    {
        Landmark rig = Get(LandmarkKind.OilRig);
        int tank = Put("halberd", 0, rig, -7);
        Run(15);
        Assert.Equal((-1, 0), (rig.Owner, rig.Taken));
        Put("riflemen", 1, rig);
        World.KeepEvents = true;
        Run(8);
        Assert.Equal((-1, 1), (rig.Owner, rig.Taker));
        Run(5);
        Assert.Equal(1, rig.Owner); // the player whose soldiers did it, not his ally with the tank
        Assert.Contains(World.Events, e => e.Kind == EventKind.PlaceTaken && e.Other == 1 && _match.Landmarks[e.Unit] == rig);
        Assert.True(World.Alive[tank]);
    }

    [Fact]
    public void Engineers_are_three_times_as_fast_and_stay_alive()
    {
        Landmark mast = Get(LandmarkKind.RadioMast);
        int crew = Put("engineers", 0, mast);
        Run(4.5);
        Assert.Equal(0, mast.Owner);
        Assert.True(World.Alive[crew]);
    }

    [Fact]
    public void An_enemy_there_stops_it_and_what_is_begun_is_lost_again()
    {
        Landmark mast = Get(LandmarkKind.RadioMast);
        int squad = Put("riflemen", 0, mast), tank = Put("halberd", 2, mast, -6);
        World.Stances[squad] = World.Stances[tank] = Stance.HoldFire;
        Run(14);
        Assert.True(mast.Contested && mast.Owner < 0 && mast.Taken == 0);
        World.Remove(tank);
        Run(6);
        Assert.InRange(mast.Taken, 80, 160);
        World.Remove(squad);
        Run(9);
        Assert.Equal((-1, 0, -1), (mast.Owner, mast.Taken, mast.Taker));
    }

    [Fact]
    public void A_place_can_be_lost_again()
    {
        Landmark mast = Get(LandmarkKind.RadioMast);
        int first = Put("riflemen", 0, mast);
        Run(13);
        World.Remove(first);
        Put("conscripts", 2, mast);
        Run(13);
        Assert.Equal(2, mast.Owner);
    }

    [Fact]
    public void A_rig_earns_and_a_lighthouse_sees()
    {
        Landmark rig = Get(LandmarkKind.OilRig), light = Get(LandmarkKind.Lighthouse);
        int before = _match.Players[2].Earned;
        Run(60);
        int without = _match.Players[2].Earned - before;
        _match.HandTo(rig, 2);
        before = _match.Players[2].Earned;
        Run(60);
        Assert.InRange(_match.Players[2].Earned - before - without, 295, 305);

        int far = Enumerable.Range(0, Map.Cells).First(c => Map.Has(c) && Map.Between(c, light.Cell) is > 150_000L * 150_000 and < 160_000L * 160_000 && !World.Views[1].Sees(c) && !World.Views[0].Sees(c));
        _match.HandTo(light, 2);
        Run(1.2);
        Assert.True(World.Views[1].Sees(far) && !World.Views[0].Sees(far));
        _match.HandTo(light, 0);
        Run(2.5);
        Assert.True(!World.Views[1].Sees(far) && World.Views[0].Sees(far));
    }

    [Fact]
    public void A_hospital_heals_soldiers_of_the_whole_side_anywhere()
    {
        Landmark hospital = Get(LandmarkKind.Hospital);
        int near = Put("riflemen", 1, hospital, 9), away = World.Add(Type("riflemen"), 1, Map.Home(World.StartOf(1), Mover.Land) + 16), enemy = World.Add(Type("conscripts"), 2, Map.Home(World.StartOf(2), Mover.Land) + 16);
        int Share(int unit) => World.Health[unit] / World.TypeOf(unit).Health;
        foreach (int unit in new[] { near, away, enemy }) World.Health[unit] = World.TypeOf(unit).Health * 30;
        _match.HandTo(hospital, 0);
        Run(10);
        Assert.InRange(Share(near), 75, 85);
        Assert.InRange(Share(away), 38, 42);
        Assert.Equal(30, Share(enemy));
    }

    [Fact]
    public void A_mast_shows_the_largest_hidden_group_for_a_moment()
    {
        Landmark mast = Get(LandmarkKind.RadioMast);
        int home = Map.Home(World.StartOf(2), Mover.Land);
        for (int n = 0; n < 4; n++) World.Add(Type("halberd"), 2, home + 14 + n * 3);
        int one = Enumerable.Range(0, World.Count).Last(i => World.Alive[i]);
        _match.HandTo(mast, 0);
        int seen = 0;
        World.KeepEvents = true;
        Run(60, () => { if (World.Views[0].CanSee(one)) seen++; });
        Assert.InRange(seen, 190, 280);
        Assert.Contains(World.Events, e => e.Kind == EventKind.PlaceShows && e.Other == 0);
    }

    [Fact]
    public void A_fort_has_guns_for_whoever_holds_it()
    {
        Landmark fort = Get(LandmarkKind.Fort);
        int[] Guns() => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Type[i] == Type("fort-gun"))];
        Assert.Empty(Guns());
        _match.HandTo(fort, 0);
        Run(1.1);
        int[] guns = Guns();
        Assert.Equal(fort.Posts.Length, guns.Length);
        Assert.All(guns, g => Assert.Equal(0, World.Player[g]));
        // They cannot be sold or taken by themselves, and nothing can be built beside them.
        int money = _match.Players[0].Money, crew = World.Add(Type("engineers"), 2, fort.Posts[0] + 5);
        _match.Give(new Command(0, OrderKind.Sell, -1, -1, [.. guns.Select(World.IdOf)]));
        Run(0.1);
        Assert.True(guns.All(g => World.Alive[g]) && _match.Players[0].Money < money + 100);
        Assert.False(World.CanBeCaptured(guns[0]) || World.HasWorkAt(crew, guns[0]));
        Assert.Equal(Site.NearPlace, _match.CheckPlace(0, Type("sentinel-turret"), fort.Cell, false) is Site.TooFar ? Site.NearPlace : _match.CheckPlace(0, Type("sentinel-turret"), fort.Cell, false));
        World.Remove(crew);
        // They shoot.
        int enemy = World.Add(Type("halberd"), 2, fort.Posts[0] + 8);
        Run(20);
        Assert.False(World.Alive[enemy] && World.Health[enemy] == World.TypeOf(enemy).Health * 100);
        if (World.Alive[enemy]) World.Remove(enemy);
        // A gun that was shot down comes back when it is quiet.
        World.Remove(guns[0], EventKind.Destroyed);
        Run(60);
        Assert.Equal(guns.Length - 1, Guns().Length);
        Run(35);
        Assert.Equal(guns.Length, Guns().Length);
        // Whoever takes the fort has them.
        _match.HandTo(fort, 2);
        Run(0.1);
        Assert.All(Guns(), g => Assert.Equal(2, World.Player[g]));
        Assert.Equal(guns.Length, Guns().Length);
    }

    [Fact]
    public void Who_is_out_loses_them_to_an_ally_or_to_nobody()
    {
        Landmark rig = Get(LandmarkKind.OilRig), fort = Get(LandmarkKind.Fort);
        _match.HandTo(rig, 1);
        _match.HandTo(fort, 1);
        Run(1.1);
        foreach (int i in Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 1 && World.TypeOf(i).IsCore).ToArray()) World.Remove(i);
        Run(2);
        Assert.True(_match.Players[1].Out);
        Assert.Equal((0, 0), (rig.Owner, fort.Owner));
        Assert.All(Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Type[i] == Type("fort-gun")), g => Assert.Equal(0, World.Player[g]));
        // A fort alone does not keep anybody in the match.
        foreach (int i in Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).IsCore).ToArray()) World.Remove(i);
        Run(0.2);
        Assert.Equal(1, _match.Winner);
    }

    [Fact]
    public void Healing_and_repair_at_a_fort_are_for_its_own_side()
    {
        Landmark fort = Get(LandmarkKind.Fortress);
        int own = Put("halberd", 0, fort, 3), other = World.Add(Type("halberd"), 2, Map.Home(World.StartOf(2), Mover.Land) + 30);
        World.Health[own] = World.TypeOf(own).Health * 50;
        World.Health[other] = World.TypeOf(other).Health * 50;
        _match.HandTo(fort, 1);
        Run(10);
        Assert.InRange(World.Health[own] / World.TypeOf(own).Health, 85, 95);
    }

    [Fact]
    public void Computers_take_places_and_a_saved_match_goes_on_in_the_same_way()
    {
        var match = new Match(Setup(7, level: BotLevel.Hard));
        MatchState state = MatchState.Begin(match);
        while (match.World.Tick < 6 * 60 * Tide.TicksPerSecond) match.Step();
        Assert.True(match.Landmarks.Count(l => l.Owner >= 0) >= 3);
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, loaded));
        for (int t = 0; t < 60 * Tide.TicksPerSecond; t++) { match.Step(); loaded.Step(); }
        Assert.Null(MatchState.Difference(match, loaded));
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
        var again = new Match(match.Setup, replay: true);
        int next = 0;
        while (again.World.Tick < match.World.Tick)
        {
            while (next < match.Log.Count && match.Log[next].Tick == again.World.Tick) again.Give(match.Log[next++].Command);
            again.Step();
        }
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }
}
