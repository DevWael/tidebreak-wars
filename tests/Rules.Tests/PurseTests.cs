using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Who gets the money when much more is ordered than anybody can pay: Match.Purse.cs.</summary>
public class PurseTests
{
    private static readonly Catalogue Types = new(Catalogue.BuiltIn("units.csv").Replace(",120,150,ground", ",120,0,ground"), Catalogue.BuiltIn("damage.csv"));
    private static readonly int Command = Types.Find("harbour-command"), Plant = Types.Find("fusion-plant"), Hangar = Types.Find("war-hangar"), Barracks = Types.All.First(t => t.Role == Role.Barracks && t.MadeBy.SequenceEqual(Types[Types.Find("fusion-plant")].MadeBy)).Index,
        Tank = Types.Find("halberd"), Rifles = Types.Find("riflemen");
    private readonly Match _match = new(Today.Bases(1) with { MapKnown = true }, types: Types);
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];

    private int Add(int type, int cell) => World.Add(type, 0, cell);
    private void Build(int type) { _match.Give(new Command(0, OrderKind.Build, -1, -1, [World.IdOf(Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && Types[type].MadeBy.Contains(World.Type[i])))], Type: type)); _match.Step(); }

    /// <summary>He orders all of it with empty pockets, and so much comes in a second. What is ready, in which second?</summary>
    private List<(int Type, int At)> Order(int[] types, int income, int seconds, Action<int>? each = null)
    {
        int home = Today.Home(0, Mover.Land);
        Add(Hangar, home + 20); Add(Barracks, home + 26 * World.Map.Width); Add(Plant, home - 26 * World.Map.Width);
        for (int n = 2; _match.Missing(0, Tank) is >= 0 and var type && n < 6; n++) Add(type, home + 26 * n * World.Map.Width);
        Me.Money = 0;
        foreach (int type in types) Build(type);
        var ready = new List<(int, int)>();
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++)
        {
            if (t % Tide.TicksPerSecond == 0) Me.Money += income;
            Job[] was = [.. Me.Queue];
            each?.Invoke(t);
            _match.Step();
            foreach (int type in was.Select(j => j.Type).Distinct()) if (was.Count(j => j.Type == type && !j.Ready) > Me.Queue.Count(j => j.Type == type && !j.Ready)) ready.Add((type, t / Tide.TicksPerSecond));
        }
        return ready;
    }

    [Fact]
    public void The_base_comes_first_and_then_what_costs_least()
    {
        List<(int Type, int At)> ready = Order([Tank, Rifles, Plant], 15, 200);
        Assert.Equal([Plant, Rifles, Tank], ready.Select(r => r.Type));
        Assert.InRange(ready[0].At, Types[Plant].Cost / 15 - 3, Types[Plant].Cost / 15 + 8);
        Assert.InRange(ready[1].At, (Types[Rifles].Cost + Types[Plant].Cost) / 15 - 3, (Types[Rifles].Cost + Types[Plant].Cost) / 15 + 12);
    }

    [Fact]
    public void Many_cheap_squads_do_not_keep_a_tank_waiting_for_ever()
    {
        List<(int Type, int At)> ready = Order([.. Enumerable.Repeat(Rifles, 12), Tank], 15, 150);
        int tank = ready.FindIndex(r => r.Type == Tank);
        Assert.InRange(tank, 1, 6); // about when the squads have had as much as it costs
    }

    [Fact]
    public void Nobody_works_on_two_things_while_there_is_no_money()
    {
        int[] orders = [Tank, Rifles, Plant];
        int both = 0, all = 0;
        Order(orders, 6, 60, t => { if (t < 40) return; all++; if (Me.Queue.Count(j => j.State == JobState.Working) > 1) both++; });
        Assert.True(both * 20 < all, $"{both} of {all} ticks");
    }

    [Fact]
    public void With_money_all_work_at_once_as_before()
    {
        foreach (Purse purse in Enum.GetValues<Purse>())
        {
            var other = new PurseTests();
            other.Me.Purse = purse;
            List<(int Type, int At)> ready = other.Order([Tank, Rifles, Plant], 500, 60);
            Assert.All(ready.Zip([Rifles, Plant, Tank]), pair => Assert.True(pair.First.At <= Types[pair.First.Type].BuildTicks / Tide.TicksPerSecond + 2, $"{Types[pair.First.Type].Id} after {pair.First.At} s"));
        }
    }

    [Fact]
    public void Computers_go_on_as_before()
    {
        var match = new Match(MatchSetup.Bases(1, red: BotLevel.Hard));
        for (int p = 0; p < match.Players.Length; p++)
            Assert.Equal(match.Setup.Players[p].Computer == null, match.Players[p].Purse == Purse.Turns && (match.World.Wits[p] & Wit.Closes) != 0);
        Assert.Contains(match.Setup.Players, p => p.Computer == null);
        Assert.Contains(match.Setup.Players, p => p.Computer != null);
    }

    /// <summary>The set-up says who has these rules, not the screen: the army of a person who is lost keeps them under its computer, on every machine and in a save.</summary>
    [Fact]
    public void A_computer_that_stands_in_changes_no_rule()
    {
        MatchState one = MatchState.Begin(new Match(MatchSetup.Bases(3))), other = MatchState.Begin(new Match(MatchSetup.Bases(3)));
        void Go(int ticks) { for (int t = 0; t < ticks; t++) foreach (MatchState state in (MatchState[])[one, other]) state.Match.Step(); }
        Go(200);
        foreach (MatchState state in (MatchState[])[one, other]) { state.Match.StandIn(1, BotLevel.Hard); state.Match.Players[1].Money = 0; }
        Go(1200);
        other = MatchState.Load(other.Save());
        Go(2400);
        Assert.Equal(one.Match.Fingerprint(), other.Match.Fingerprint());
        Assert.True(other.Match.IsLed(1));
        Assert.Equal(Purse.Turns, other.Match.Players[1].Purse);
        Assert.Equal(Wit.All, other.Match.World.Wits[1]);
        other.Match.StandAside(1);
        Assert.Equal(Purse.Turns, other.Match.Players[1].Purse);
    }
}
