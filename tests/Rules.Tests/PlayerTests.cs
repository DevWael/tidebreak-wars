using System.Reflection;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Players, sides, and slots that are used again.</summary>
public class PlayerTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);

    /// <summary>A world in which the first tank fell while everybody was busy with it, and its slot is free again.</summary>
    private static (World World, int OldId, int Hunter) AfterALoss(int wait = World.SlotFree)
    {
        var world = new World(1, 10, WorldSettings.Match);
        int lost = world.Add(Mover.Land, 0, Home), hunter = world.Add(Mover.Land, 1, Home + 20);
        int id = world.IdOf(lost);
        world.Give(new Command(0, OrderKind.SetStance, (int)Stance.Aggressive, -1, [id]));
        world.Give(new Command(0, OrderKind.Move, Home - 20, -1, [id]));
        world.Give(new Command(0, OrderKind.Move, Home + 10, -1, [id], Queue: true));
        world.Give(new Command(1, OrderKind.Move, Home + 14, -1, [hunter]));
        world.Give(new Command(1, OrderKind.Attack, -1, id, [hunter], Queue: true));
        for (int t = 0; t < 30; t++) world.Step();
        world.Health[lost] = 1;
        while (world.Alive[lost]) { world.Step(); Assert.True(world.Tick < 1000); }
        for (int t = 0; t < wait; t++) world.Step();
        return (world, id, hunter);
    }

    [Fact]
    public void A_slot_is_used_again_only_after_a_rest()
    {
        (World early, int id, _) = AfterALoss(World.SlotFree - 2);
        Assert.Equal(2, early.Add(Mover.Hover, 0, Home));
        (World world, id, _) = AfterALoss();
        Assert.Equal(-1, world.SlotOf(id));
        int slot = world.Add(Mover.Hover, 1, Home - 30);
        Assert.Equal((0, 2), (slot, world.Count));
        Assert.NotEqual(id, world.IdOf(slot));
        Assert.Equal(slot, world.SlotOf(world.IdOf(slot)));
        Assert.Equal(-1, world.SlotOf(id));
    }

    [Fact]
    public void An_old_order_never_reaches_the_new_unit_in_the_slot()
    {
        (World world, int id, int hunter) = AfterALoss();
        int unit = world.Add(Mover.Land, 0, Home - 30);
        world.Stances[unit] = world.Stances[hunter] = Stance.HoldFire;
        world.Give(new Command(0, OrderKind.Move, Home, -1, [id]));
        world.Give(new Command(1, OrderKind.Attack, -1, id, [hunter]));
        world.Step();
        Assert.Equal((OrderKind.None, OrderKind.None), (world.Order[unit], world.Order[hunter]));
        world.Give(new Command(0, OrderKind.Move, Home, -1, [world.IdOf(unit)]));
        world.Step();
        Assert.Equal(OrderKind.Move, world.Order[unit]);
    }

    [Fact]
    public void A_new_unit_in_an_old_slot_is_like_any_new_unit()
    {
        (World world, _, _) = AfterALoss();
        int old = world.Add(Mover.Land, 0, Home - 30), fresh = world.Add(Mover.Land, 0, Home - 30);
        Assert.Equal((0, 2), (old, fresh));
        string[] differ = ["X", "Y", "_checkX", "_checkY", "_spot", "Nerve", "_character", "_beat", "Generation"]; // two units never stand in one place, and each has its own nerve and rhythm
        foreach (FieldInfo field in Lists())
            if (!differ.Contains(field.Name)) Assert.True(Equals(((Array)field.GetValue(world)!).GetValue(old), ((Array)field.GetValue(world)!).GetValue(fresh)), field.Name);
        Assert.Empty(world.PlanOf(old));
        Assert.False(world.IsMoving(old));
    }

    private static IEnumerable<FieldInfo> Lists() => typeof(World).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        .Where(f => !Saves.LeftOut.Fields.ContainsKey((typeof(World), f.Name))) // filled anew in each tick, before anybody asks
        .Where(f => f.FieldType is { IsArray: true } type && type.GetElementType()!.IsValueType && ((Array)f.GetValue(new World(1, 77, WorldSettings.Match))!).Length == 77);

    [Fact]
    public void The_fingerprint_covers_everything_that_is_kept_for_a_unit()
    {
        var world = new World(1, 77, WorldSettings.Match);
        world.Add(Mover.Land, 0, Home);
        ulong print = world.Fingerprint();
        int lists = 0;
        foreach (FieldInfo field in Lists())
        {
            var list = (Array)field.GetValue(world)!;
            object before = list.GetValue(0)!;
            Type type = list.GetType().GetElementType()!;
            object other = type == typeof(bool) ? !(bool)before : Enum.ToObject(type.IsEnum ? type : typeof(DayOfWeek), Convert.ToInt32(before) + 1);
            list.SetValue(type == typeof(bool) || type.IsEnum ? other : Convert.ChangeType(Convert.ToInt32(before) + 1, type), 0);
            Assert.True(print != world.Fingerprint(), field.Name);
            list.SetValue(before, 0);
            lists++;
        }
        Assert.Equal(print, world.Fingerprint());
        Assert.True(lists > 40, $"{lists} lists");
    }

    [Fact]
    public void The_fingerprint_of_a_match_covers_vents_and_points()
    {
        var match = new Match(Today.Duel(1));
        ulong print = match.Fingerprint();
        foreach (int[] numbers in new[] { match.Owner, match.Capture, match.Points, match.VentsTaken })
        {
            numbers[0]++;
            Assert.NotEqual(print, match.Fingerprint());
            numbers[0]--;
        }
        Assert.Equal(print, match.Fingerprint());
    }

    [Fact]
    public void Allies_share_a_side_and_command_only_their_own_units()
    {
        var match = new Match(new MatchSetup(3, [new(0), new(0), new(1)]));
        World world = match.World;
        int mine = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 0), ally = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 1), enemy = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 2);
        Assert.Equal((0, 0, 1), (world.Team[mine], world.Team[ally], world.Team[enemy]));
        Assert.Equal((21, 21, 21), (match.ArmySize(0), match.ArmySize(1), match.ArmySize(2)));
        match.Give(new Command(1, OrderKind.Retreat, -1, -1, [mine, ally, enemy]));
        match.Step();
        Assert.Equal((OrderKind.None, OrderKind.None), (world.Order[mine], world.Order[enemy]));
        for (int t = 0; t < 200; t++) match.Step();
        Assert.Equal(0, world.LostInBattle.Sum()); // their armies start in one place and do not fight
    }

    [Fact]
    public void Six_players_finish_a_match_and_it_can_be_played_again()
    {
        var setup = new MatchSetup(9, [new(0, BotLevel.Medium), new(1, BotLevel.Medium), new(0, BotLevel.Easy), new(1, BotLevel.Hard), new(0, BotLevel.Easy), new(1, BotLevel.Easy)], PointsToWin: 60);
        var first = new Match(setup);
        while (first.Winner < 0) { first.Step(); Assert.True(first.World.Tick < 10_000); }
        var replay = new Match(setup, replay: true);
        for (int next = 0; replay.Winner < 0;)
        {
            while (next < first.Log.Count && first.Log[next].Tick == replay.World.Tick) replay.Give(first.Log[next++].Command);
            replay.Step();
        }
        Assert.Equal(first.Fingerprint(), replay.Fingerprint());
        Assert.All(Enumerable.Range(0, 6), player => Assert.Contains(first.Log, l => l.Command.Player == player));
    }

    [Fact]
    public void A_long_match_uses_slots_again()
    {
        var match = new Match(Today.Duel(2, BotLevel.Medium, BotLevel.Medium) with { PointsToWin = 5000 });
        while (match.World.Tick < 9000) match.Step();
        World world = match.World;
        Assert.True(world.Generation.Sum() > 20, $"{world.Generation.Sum()} times");
        Assert.True(world.Count < 130, $"{world.Count} slots");
    }
}
