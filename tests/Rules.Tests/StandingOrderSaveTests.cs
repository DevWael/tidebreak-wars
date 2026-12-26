using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A patrol and an escort go on after loading as if nothing had happened.</summary>
public class StandingOrderSaveTests
{
    [Theory]
    [InlineData(SeaSpeed.Normal)]
    [InlineData(SeaSpeed.HighWater)]
    public void Patrols_and_escorts_go_on_after_loading(SeaSpeed sea)
    {
        (Match match, MatchState state) = StateTests.Play(Today.Bases(9, null, BotLevel.Medium) with { StartMoney = 20_000, Sea = sea }, 20);
        World world = match.World;
        int home = Today.Home(0, Mover.Land), harbour = Today.Home(0, Mover.Ship);
        int Id(string type, int cell) => world.IdOf(world.Add(world.Types.Find(type), 0, cell));
        int[] group = [Id("halberd", home), Id("skiff-lancer", home + 4), Id("riflemen", home - 4)];
        int gun = Id("lightkeeper", home + 12), guard = Id("halberd", home + 20), wing = Id("gull", home), boat = Id("pike", harbour), ship = Id("lamplighter", harbour + 20);
        void Give(OrderKind kind, int cell, int target, bool queue, params int[] units) => match.Give(new Command(0, kind, cell, target, units, Queue: queue));
        Give(OrderKind.Patrol, Today.Vent(1), -1, false, group);
        Give(OrderKind.Patrol, home + 24, -1, true, group);
        match.Give(new Command(0, OrderKind.Patrol, home, -1, group, CellEnd: home, Queue: true));
        Give(OrderKind.Move, home + 30, -1, true, group[1]);
        Give(OrderKind.Escort, -1, gun, false, guard, wing);
        Give(OrderKind.Patrol, home + 40, -1, false, gun);
        Give(OrderKind.Escort, -1, ship, false, boat);
        Give(OrderKind.Patrol, harbour + 30, -1, false, ship);
        var copies = new List<Match>();
        for (int t = 1; t <= 2400; t++)
        {
            if (t % 700 == 3) copies.Add(MatchState.Load(state.Save()).Match);
            match.Step();
            foreach (Match copy in copies) copy.Step();
        }
        Assert.Equal(4, copies.Count);
        Assert.Contains(group, id => world.SlotOf(id) is >= 0 and var i && world.OrderOf(i) == OrderKind.Patrol);
        foreach (Match copy in copies) StateTests.Same(match, copy, "with patrols and escorts");
    }
}
