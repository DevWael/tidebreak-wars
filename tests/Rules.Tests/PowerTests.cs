using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Weapons of mass destruction: the countdown, the warning, the blast and what is left behind.</summary>
public class PowerTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Silo = Types.Find("missile-silo"), Plant = Types.Find("fusion-plant"), Command = Types.Find("harbour-command"), Tank = Types.Find("halberd");
    private static readonly int Home = new Map(Map.PracticeBases).Home(0, Mover.Land), Theirs = new Map(Map.PracticeBases).Home(1, Mover.Land);
    private static readonly Power Nuke = Power.All.First(p => p.Nuclear);

    /// <summary>A match in which player 0 has a silo with enough power, far from his command building.</summary>
    private static (Match Match, int Silo) Armed(MassWeapons weapons = MassWeapons.All, ulong seed = 1)
    {
        var match = new Match(MatchSetup.Bases(seed) with { Map = Map.PracticeBases, Weapons = weapons });
        for (int n = 0; n < 2; n++) match.World.Add(Plant, 0, Home - 20 + (n * 14 - 7) * Grid.Width);
        return (match, match.World.Add(Silo, 0, Home + 24 * Grid.Width - 4));
    }

    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }

    private static void Fire(Match match, int cell) => match.Give(new Command(0, OrderKind.Strike, cell, -1, [], Type: Silo));

    private static int CommandOf(Match match, int player) => Enumerable.Range(0, match.World.Count).First(i => match.World.Type[i] == Command && match.World.Player[i] == player);

    [Fact]
    public void The_first_strike_takes_five_minutes_and_the_next_six()
    {
        (Match match, _) = Armed();
        Assert.Equal(Power.FirstCharge, match.Countdown(0));
        Assert.Equal(-1, match.Countdown(1));
        Run(match, Power.FirstCharge - 1);
        Assert.False(match.CanStrike(0, Silo));
        Fire(match, Theirs);
        Run(match, 1);
        Assert.Empty(match.Strikes); // too early
        Assert.True(match.CanStrike(0, Silo));
        Fire(match, Theirs);
        Run(match, 1);
        Assert.Single(match.Strikes);
        Assert.Equal(Power.NextCharge, match.Countdown(0) + 1);
    }

    [Fact]
    public void In_the_usual_match_the_first_strike_waits_until_the_high_water_is_over()
    {
        var match = new Match(MatchSetup.Bases(1) with { Map = Map.PracticeBases, Sea = SeaSpeed.Slow, SeaFrom = UsualMatch.SeaAtFirst });
        for (int n = 0; n < 2; n++) match.World.Add(Plant, 0, Home - 20 + (n * 14 - 7) * Grid.Width);
        match.World.Add(Silo, 0, Home + 24 * Grid.Width - 4);
        int first = match.FirstStrikeAt;
        Assert.Equal(19 * 60 * Tide.TicksPerSecond, first); // the high water that begins at minute 14
        Assert.Equal(first, match.Countdown(0)); // the clock on the screen tells the truth from the start
        Run(match, first - 1);
        Assert.Equal(1, match.Countdown(0));
        Fire(match, Theirs);
        Run(match, 1);
        Assert.Empty(match.Strikes);
        Assert.True(match.CanStrike(0, Silo));
        Fire(match, Theirs);
        Run(match, 1);
        Assert.Single(match.Strikes);
        Assert.Equal(Power.NextCharge, match.Countdown(0) + 1); // the next one as always
    }

    [Fact]
    public void Too_little_power_holds_the_countdown()
    {
        (Match match, _) = Armed();
        Run(match, 100);
        int left = match.Countdown(0);
        foreach (int plant in Enumerable.Range(0, match.World.Count).Where(i => match.World.Type[i] == Plant)) match.World.Remove(plant);
        Run(match, 200);
        Assert.True(match.IsHeld(0));
        Assert.InRange(match.Countdown(0), left - 1, left);
    }

    [Fact]
    public void Without_the_silo_everything_begins_again()
    {
        (Match match, int silo) = Armed();
        Run(match, 300);
        match.World.Remove(silo);
        Run(match, 1);
        Assert.Equal((-1, 0), (match.Countdown(0), match.Players[0].Charge));
    }

    [Fact]
    public void Everybody_sees_where_the_silo_stands()
    {
        (Match match, int silo) = Armed();
        Run(match, 40);
        Assert.True(match.World.Views[1].CanSee(silo));
        Assert.False(match.World.Views[1].CanSee(CommandOf(match, 0)));
    }

    [Theory]
    [InlineData(MassWeapons.All, true)]
    [InlineData(MassWeapons.National, false)]
    [InlineData(MassWeapons.None, false)]
    public void The_player_decides_before_the_match_whether_there_are_nuclear_missiles(MassWeapons weapons, bool allowed)
    {
        var match = new Match(MatchSetup.Bases(1) with { Map = Map.PracticeBases, Weapons = weapons });
        Assert.Equal(allowed, match.IsFor(0, Silo));
        Assert.Equal(allowed, match.WhyNot(0, Silo) != Lack.Forbidden);
    }

    [Fact]
    public void Nobody_has_two_silos()
    {
        (Match match, int silo) = Armed();
        match.World.Add(Types.Find("war-hangar"), 0, Home - 22 * Grid.Width);
        match.World.Add(Types.Find("radar-uplink"), 0, Home + 22);
        Run(match, 1);
        if (Types[Silo].MadeBy.Length == 0) return; // it cannot be ordered yet
        Assert.Equal(Lack.OnlyOne, match.WhyNot(0, Silo));
        match.World.Remove(silo);
        Run(match, 1);
        Assert.Equal(Lack.None, match.WhyNot(0, Silo));
        for (int n = 0; n < 2; n++) match.Give(new Command(0, OrderKind.Build, -1, -1, [match.MakerFor(0, Silo)], Type: Silo));
        Run(match, 1);
        Assert.Single(match.Players[0].Queue);
    }

    /// <summary>Fires at a place and returns the match right after the blast.</summary>
    private static Match Struck(int cell, Action<Match>? before = null)
    {
        (Match match, _) = Armed();
        Run(match, Power.FirstCharge);
        before?.Invoke(match);
        Fire(match, cell);
        Run(match, Nuke.Warning);
        Assert.Equal(0, match.Strikes[0].Done); // everybody had the time of the warning
        Run(match, 1);
        Assert.Equal(1, match.Strikes[0].Done);
        return match;
    }

    [Fact]
    public void A_healthy_command_building_outlives_a_direct_hit_and_the_rest_does_not()
    {
        int plant = -1, tank = -1;
        Match match = Struck(Theirs, m => { plant = m.World.Add(Plant, 1, Theirs + 20); tank = m.World.Add(Tank, 1, Theirs + 9 * Grid.Width + 15); m.World.Stances[tank] = Stance.HoldGround; }); // everybody else drives out
        int command = CommandOf(match, 1);
        Assert.True(match.World.Alive[command]);
        Assert.InRange(match.World.Health[command], 1, Types[Command].Health * 25);
        Assert.False(match.World.Alive[plant]);
        Assert.False(match.World.Alive[tank]);
        Assert.Equal(-1, match.Winner);
    }

    [Fact]
    public void The_blast_grows_weaker_towards_its_edge()
    {
        Assert.Equal((Nuke.Units, Nuke.Structures), (Nuke.HarmAt(0, false), Nuke.HarmAt(Nuke.Inner, true)));
        Assert.Equal((Nuke.Units * Nuke.Edge / 100, 0), (Nuke.HarmAt(Nuke.Outer - 1, false), Nuke.HarmAt(Nuke.Outer, false)));
        int[] harm = [.. Enumerable.Range(0, 70).Select(m => Nuke.HarmAt(m * 1000, true))];
        Assert.Equal(harm.OrderDescending(), harm);
    }

    [Fact]
    public void It_spares_nobody_not_even_its_owner()
    {
        int own = -1;
        Match match = Struck(Theirs, m => own = m.World.Add(Tank, 0, Theirs + 9 * Grid.Width - 15));
        Assert.False(match.World.Alive[own]);
        Assert.True(match.World.LostInBattle[0] > 0);
    }

    [Fact]
    public void The_sea_washes_fallout_away()
    {
        // High ground stays poisoned for a minute, the flats only until the sea comes. The strike lands at the end of Ebb.
        (Match match, _) = Armed();
        int flats = Enumerable.Range(0, Grid.Cells).First(c => match.World.Map.Ground[c] is > 300 and < 600 && c / Grid.Width is > 90 and < 110);
        Run(match, Tide.Cycle + Tide.RisingAt - Nuke.Warning - 60);
        Fire(match, flats);
        Run(match, Nuke.Warning + 20);
        (int x, int y) = (Grid.CentreX(flats), Grid.CentreY(flats));
        Strike strike = match.Strikes[0];
        Assert.True(match.IsPoisoned(strike, x, y));
        Run(match, 20 * Tide.TicksPerSecond);
        Assert.True(Tide.Level(match.World.Tick) > match.World.Map.Ground[flats]);
        Assert.False(match.IsPoisoned(strike, x, y));
        Assert.NotEmpty(match.Strikes);
        Run(match, Nuke.FalloutLasts);
        Assert.Empty(match.Strikes);
    }

    [Fact]
    public void Fallout_hurts_who_comes_too_soon()
    {
        Match match = Struck(Theirs);
        int late = match.World.Add(Tank, 0, Theirs + 16 * Grid.Width), far = match.World.Add(Tank, 0, Home);
        match.World.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, [match.World.IdOf(late)]));
        int before = match.World.Health[late];
        Run(match, 40);
        Assert.InRange(before - match.World.Health[late], Types[Tank].Health, Types[Tank].Health * 5);
        Assert.Equal(Types[Tank].Health * 100, match.World.Health[far]);
    }

    [Fact]
    public void Destroying_the_silo_before_the_missile_has_left_it_stops_the_strike()
    {
        foreach ((int wait, bool stopped) in new[] { (Nuke.Leaves - 5, true), (Nuke.Leaves + 5, false) })
        {
            (Match match, int silo) = Armed();
            Run(match, Power.FirstCharge);
            Fire(match, Theirs);
            Run(match, wait);
            match.World.Harm(silo, int.MaxValue);
            Run(match, 5);
            Assert.Equal(stopped, match.Strikes.Count == 0);
        }
    }

    [Fact]
    public void A_match_with_a_strike_can_be_played_again()
    {
        Match Play()
        {
            (Match match, _) = Armed(seed: 7);
            Run(match, Power.FirstCharge);
            Fire(match, Theirs + 5);
            Run(match, Nuke.Warning + 400);
            return match;
        }
        Assert.Equal(Play().Fingerprint(), Play().Fingerprint());
    }
}
