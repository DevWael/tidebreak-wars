using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What can be bought once for all units of a kind: data/game/upgrades.csv. Each gift, how it is bought, and how computers choose.</summary>
public class UpgradeTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Home = Today.Home(0, Mover.Land);
    private const int Second = Tide.TicksPerSecond;
    private static Upgrade Of(string id) => Types.Upgrades.First(u => u.Id == id);

    private readonly World _world = new(1, 80, WorldSettings.Match) { KeepEvents = true };
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private int Quiet(int unit) { _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldFire, -1, [_world.IdOf(unit)])); return unit; }
    private int Still(int unit) { _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldGround, -1, [_world.IdOf(unit)])); return unit; }
    private int Put(string id, byte player, int right, int down = 0) => _world.Add(Types.Find(id), player, Home + right + down * Grid.Width);
    private int Lost(int unit) => Types[_world.Type[unit]].Health * 100 - _world.Health[unit];
    private bool Heard(Gift gift) => _world.Events.Exists(e => e.Kind == EventKind.GiftWorks && e.Other == (int)gift);

    // ---- The table ----

    [Fact]
    public void Each_union_has_three_and_each_country_one()
    {
        Assert.Equal(3, Types.Upgrades.Count(u => u.Army == "nato"));
        Assert.Equal(3, Types.Upgrades.Count(u => u.Army == "soviet"));
        Assert.All(Country.All, c => Assert.Equal(1, Types.Upgrades.Count(u => u.Army == c.Id)));
        Assert.Equal(6 + Country.All.Count, Types.Upgrades.Count());
        // Every one of them is for somebody who can be built, and none is for buildings.
        Assert.All(Types.Upgrades, u => Assert.Contains(Types.All, t => u.Suits(t) && t.MadeBy.Length > 0));
        Assert.All(Types.Upgrades, u => Assert.DoesNotContain(Types.All, t => u.Suits(t) && t.IsBuilding));
        Assert.All(Types.Upgrades, u => Assert.Same(u, Types[u.Type.Index].Upgrade));
        Assert.All(Types.All, t => Assert.Null(t.Upgrade));
    }

    [Fact]
    public void Nobody_who_has_none_has_any()
    {
        int tank = Put("halberd", 0, 0);
        Assert.Equal(0, _world.GiftsOf(tank));
        Assert.Empty(_world.UpgradesOf(0, _world.Type[tank]));
        Assert.Equal(-1, _world.GuardOf(tank));
        _world.Grant(0, Of("arc-rounds"));
        Assert.NotEqual(0, _world.GiftsOf(tank));
        Assert.Equal(0, _world.GiftsOf(Put("bulwark", 1, 0, 10)));
        Assert.Equal(0, _world.GiftsOf(Put("riflemen", 0, 3)));       // it is for vehicles
        Assert.NotEqual(0, _world.GiftsOf(Put("halberd", 0, 6)));    // and for those that come later
    }

    // ---- What each one does ----

    [Fact]
    public void Arc_rounds_jump_to_one_more_enemy()
    {
        _world.Grant(0, Of("arc-rounds"));
        Still(Put("halberd", 0, 0));
        int near = Quiet(Put("bulwark", 1, 0, 12)), beside = Quiet(Put("bulwark", 1, 4, 13)), far = Quiet(Put("bulwark", 1, 22, 16));
        Until(() => Lost(near) + Lost(beside) > 0, 10 * Second);
        Run(1);
        Assert.True(Lost(near) > 0 && Lost(beside) > 0);
        Assert.Equal(0, Lost(far));
        Assert.True(Math.Min(Lost(near), Lost(beside)) < Math.Max(Lost(near), Lost(beside)));
        Assert.True(Heard(Gift.Arc));
    }

    [Fact]
    public void A_shield_pack_takes_the_first_harm_and_comes_back_in_peace()
    {
        int with = Quiet(Put("riflemen", 0, 0)), without = Quiet(Put("riflemen", 0, 30));
        int harm = Types[_world.Type[with]].Health * 10;
        _world.Strike(without, harm);
        int bare = Lost(without);
        _world.Grant(0, Of("shield-packs"));
        Assert.Equal(1000, _world.GuardOf(with));
        _world.Strike(with, harm);
        Assert.InRange(Lost(with), bare * (100 - Of("shield-packs").Percent) / 100 - 2, bare * (100 - Of("shield-packs").Percent) / 100 + 2);
        Assert.True(_world.GuardOf(with) < 1000);
        for (int n = 0; n < 6; n++) _world.Strike(with, harm);
        Assert.Equal(0, _world.GuardOf(with));
        Run(Of("shield-packs").Time + 2 * Second);
        Assert.Equal(1000, _world.GuardOf(with));
    }

    [Fact]
    public void Water_jets_make_ships_and_hovercraft_faster_and_nobody_else()
    {
        int ship = Types.Find("lamplighter"), hover = Types.Find("skiff-lancer"), tank = Types.Find("halberd");
        (int a, int b, int c) = (_world.SpeedOf(0, ship), _world.SpeedOf(0, hover), _world.SpeedOf(0, tank));
        _world.Grant(0, Of("water-jets"));
        Assert.InRange(_world.SpeedOf(0, ship) * 100 / a, Of("water-jets").Percent - 1, Of("water-jets").Percent + 1);
        Assert.InRange(_world.SpeedOf(0, hover) * 100 / b, Of("water-jets").Percent - 1, Of("water-jets").Percent + 1);
        Assert.Equal(c, _world.SpeedOf(0, tank));
        Assert.Equal(a, _world.SpeedOf(1, ship));
    }

    [Fact]
    public void Fire_shells_leave_burning_ground()
    {
        _world.Grant(0, Of("fire-shells"));
        Still(Put("bulwark", 0, 0));
        int enemy = Quiet(Put("halberd", 1, 0, 12));
        Until(() => Lost(enemy) > 0, 10 * Second);
        Run(2);
        Assert.NotEmpty(_world.Embers);
        Until(() => _world.Embers.Count == 0, 60 * Second);
    }

    [Fact]
    public void Blast_plates_take_the_first_hard_hits_only()
    {
        Upgrade plates = Of("blast-plates");
        _world.Grant(0, plates);
        int tank = Quiet(Put("bulwark", 0, 0)), whole = Types[_world.Type[tank]].Health * 100;
        _world.Strike(tank, whole / 100);                       // a scratch: the plates stay
        for (int n = 0; n < 4; n++) _world.Strike(tank, whole / 50);    // so do four of 2%
        Assert.Equal(1000, _world.GuardOf(tank));
        int before = Lost(tank);
        _world.Strike(tank, whole / 10);
        int first = Lost(tank) - before;
        for (int n = 1; n < plates.Amount; n++) _world.Strike(tank, whole / 10);
        Assert.Equal(0, _world.GuardOf(tank));
        before = Lost(tank);
        _world.Strike(tank, whole / 10);
        Assert.InRange(first * 100 / (Lost(tank) - before), 100 - plates.Percent - 2, 100 - plates.Percent + 2);
    }

    [Fact]
    public void Who_wears_a_swim_vest_floats()
    {
        int mine = Put("conscripts", 0, 0), other = Put("conscripts", 1, 0, 20);
        _world.Grant(0, Of("swim-vests"));
        Assert.True(_world.Floats(mine));
        Assert.False(_world.Floats(other));
    }

    [Fact]
    public void Repair_arms_mend_in_battle()
    {
        _world.Grant(0, Of("repair-arms"));
        int tank = Quiet(Put("halberd", 0, 0)), whole = Types[_world.Type[tank]].Health * 100;
        _world.Strike(tank, whole / 2);
        int hurt = Lost(tank);
        Run(3 * Second);
        int second = whole / 100 * Of("repair-arms").Amount / 100;  // Amount is in 1/10000 of its health
        Assert.InRange(hurt - Lost(tank), 2 * second, 4 * second);
    }

    [Theory]
    [InlineData("marker-shells")]
    [InlineData("salt-shells")]
    [InlineData("sun-dishes")]
    public void A_hit_puts_a_condition_on_the_enemy(string id)
    {
        Upgrade upgrade = Of(id);
        _world.Grant(0, upgrade);
        Still(Put("halberd", 0, 0));
        int enemy = Quiet(Put("bulwark", 1, 0, 12));
        Until(() => Lost(enemy) > 0, 10 * Second);
        Run(1);
        Assert.Contains(_world.Sufferings, s => s.Unit == _world.IdOf(enemy) && Types.Conditions[s.What] == upgrade.Puts);
    }

    [Fact]
    public void Shock_shells_hurt_all_who_stand_beside_the_target()
    {
        _world.Grant(0, Of("shock-shells"));
        Still(Put("bulwark", 0, 0));
        int[] group = [Quiet(Put("halberd", 1, 0, 12)), Quiet(Put("halberd", 1, 3, 13)), Quiet(Put("halberd", 1, -3, 13))];
        int friend = Quiet(Put("bulwark", 0, 0, 16));
        Until(() => group.Any(i => Lost(i) > 0), 10 * Second);
        Run(1);
        Assert.True(group.Count(i => Lost(i) > 0) >= 2);
        Assert.Equal(0, Lost(friend));
    }

    [Fact]
    public void While_flares_burn_no_shot_hits()
    {
        Upgrade flares = Of("sky-flares");
        _world.Grant(0, flares);
        int target = Quiet(Put("hammerhead", 0, 0)), other = Quiet(Put("hammerhead", 1, 40, 0));
        Still(Put("flak-tower", 1, 0, 14));
        int dodged = Until(() => Heard(Gift.Flares), 20 * Second);
        Assert.True(dodged < 20 * Second);
        Assert.Equal(0, Lost(target));                          // it was the first shot
        Run((flares.Amount - 1) * Second);
        Assert.Equal(0, Lost(target));
        Until(() => Lost(target) > 0 || !_world.Alive[target], 10 * Second);
        Assert.True(Lost(target) > 0 || !_world.Alive[target]);
        Assert.Equal(0, Lost(other));
    }

    [Fact]
    public void Leaf_nets_hide_who_stands_still()
    {
        _world.Grant(0, Of("leaf-nets"));
        int tank = Quiet(Put("bulwark", 0, 0)), enemy = Quiet(Put("halberd", 1, 0, 18));
        _world.OpenEyes(light: false);
        Run(8 * Second);
        Assert.Equal(Of("leaf-nets").Reach, _world.StillOf(tank));
        Assert.Equal(0, _world.StillOf(enemy));
        Assert.True(_world.IsLying(tank));
        Assert.False(_world.Views[1].CanSee(tank));
        Assert.True(_world.Views[0].CanSee(enemy));
    }

    [Fact]
    public void A_wing_drone_shoots_beside_its_vehicle()
    {
        _world.Grant(0, Of("wing-drones"));
        Still(Put("halberd", 0, 0));
        int enemy = Quiet(Put("bulwark", 1, 0, 10));
        Until(() => Heard(Gift.Wing), 10 * Second);
        Assert.True(Heard(Gift.Wing));
        Until(() => Lost(enemy) > 0, 5 * Second);
        Assert.True(Lost(enemy) > 0);
    }

    // ---- To buy one ----

    /// <summary>A match in which the player has everything that he needs for them, and the upgrade that he can buy.</summary>
    private static (Match Match, int Lab) Rich(string blue = "usa", string red = "russia", int money = 20_000)
    {
        var match = new Match(Today.Bases(3).With(blue, red));
        int lab = match.World.Add(match.Own(0, Role.Tech), 0, Today.Home(0, Mover.Land) + 14);
        for (int n = 0; n < 3; n++) match.World.Add(match.Own(0, Role.Power), 0, Today.Home(0, Mover.Land) - 14 - n * 6 * Grid.Width);
        match.Players[0].Money = money;
        match.Step();
        return (match, lab);
    }

    private static void Order(Match match, OrderKind kind, int lab, Upgrade upgrade) => match.Give(new Command(0, kind, -1, -1, [match.World.IdOf(lab)], Type: upgrade.Type.Index));

    [Fact]
    public void It_is_bought_once_and_then_all_have_it()
    {
        (Match match, int lab) = Rich();
        Upgrade arc = Of("arc-rounds");
        int tank = match.World.Add(Types.Find("halberd"), 0, Today.Home(0, Mover.Land));
        Assert.Equal(Lack.None, match.WhyNot(0, arc.Type.Index));
        int before = match.Players[0].Money;
        Order(match, OrderKind.Build, lab, arc);
        Order(match, OrderKind.Build, lab, arc);
        match.Step();
        Assert.Single(match.Players[0].Queue);
        Assert.Equal(Lack.OnlyOne, match.WhyNot(0, arc.Type.Index));
        for (int t = 0; t < arc.BuildTicks * 3 && !match.World.HasUpgrade(0, arc); t++) match.Step();
        Assert.True(match.World.HasUpgrade(0, arc));
        Assert.False(match.World.HasUpgrade(1, arc));
        Assert.NotEqual(0, match.World.GiftsOf(tank));
        Assert.Empty(match.Players[0].Queue);
        Assert.Equal(Lack.OnlyOne, match.WhyNot(0, arc.Type.Index));
        Assert.True(match.Players[0].Money <= before - match.PriceOf(0, arc.Type.Index) + 2000); // some came in meanwhile
        Order(match, OrderKind.Build, lab, arc);
        match.Step();
        Assert.Empty(match.Players[0].Queue);
    }

    [Fact]
    public void Who_cancels_gets_all_back()
    {
        (Match match, int lab) = Rich();
        Upgrade arc = Of("arc-rounds");
        Order(match, OrderKind.Build, lab, arc);
        for (int t = 0; t < 5 * Second; t++) match.Step();
        int paid = match.Players[0].Queue[0].Paid, money = match.Players[0].Money;
        Assert.True(paid > 0);
        Order(match, OrderKind.Cancel, lab, arc);
        match.Step();
        Assert.Empty(match.Players[0].Queue);
        Assert.InRange(match.Players[0].Money - money, paid, paid + 50);
        Assert.Equal(Lack.None, match.WhyNot(0, arc.Type.Index));
    }

    [Fact]
    public void Nobody_buys_what_belongs_to_others()
    {
        (Match match, _) = Rich("usa", "russia");
        Assert.Equal(["arc-rounds", "shield-packs", "water-jets", "sky-flares"], Types.Upgrades.Where(u => match.IsFor(0, u.Type.Index)).Select(u => u.Id));
        Assert.Equal(["fire-shells", "blast-plates", "swim-vests", "shock-shells"], Types.Upgrades.Where(u => match.IsFor(1, u.Type.Index)).Select(u => u.Id));
    }

    [Fact]
    public void A_lost_vehicle_with_spare_parts_brings_money()
    {
        (Match match, _) = Rich("china", "usa");
        Upgrade parts = Of("spare-parts");
        match.World.Grant(0, parts);
        int type = Types.Find("bulwark"), tank = match.World.Add(type, 0, Today.Home(0, Mover.Land));
        int before = match.Players[0].Money;
        match.World.Strike(tank, int.MaxValue / 4);
        for (int t = 0; t < 3; t++) match.Step();
        Assert.False(match.World.Alive[tank]);
        Assert.InRange(match.Players[0].Money - before, match.PriceOf(0, type) * parts.Percent / 100 - 1, match.PriceOf(0, type) * parts.Percent / 100 + 60);
    }

    // ---- Others in the match ----

    [Fact]
    public void An_ally_does_not_get_it_and_a_unit_that_changes_hands_changes_what_it_has()
    {
        var match = new Match(MatchSetup.Teams(3, Map.PracticeEight, "2v2"));
        World world = match.World;
        world.Grant(0, Of("arc-rounds"));
        int[] tanks = [.. Enumerable.Range(0, 4).Select(p => world.Add(Types.Find("halberd"), (byte)p, world.Map.Home(p, Mover.Land)))];
        Assert.Equal([true, false, false, false], tanks.Select(i => world.GiftsOf(i) != 0));
        world.Player[tanks[1]] = 0;
        Assert.NotEqual(0, world.GiftsOf(tanks[1]));
    }

    [Fact]
    public void In_survival_it_is_bought_and_works_as_everywhere()
    {
        var match = new Match(MatchSetup.Survive(4, Map.PracticeBases, BotLevel.Easy, BotLevel.Admiral));
        foreach (Upgrade upgrade in Types.Upgrades) if (match.IsFor(0, upgrade.Type.Index)) match.World.Grant(0, upgrade);
        for (int t = 0; t < 8 * 60 * Second && match.Winner < 0; t++) match.Step();
        Assert.NotEqual(0, match.World.Upgrades[0]);
        Assert.All(Enumerable.Range(1, match.Players.Length - 1).Where(p => match.World.SideOf(p) != match.World.SideOf(0)), p => Assert.Equal(0, match.World.Upgrades[p]));
    }

    [Fact]
    public void The_texts_say_the_numbers_of_the_table()
    {
        foreach (Upgrade u in Types.Upgrades.Where(u => u.Gift is Gift.Jets or Gift.Plates or Gift.Dust or Gift.Parts or Gift.Nets)) Assert.Contains($"{(u.Gift == Gift.Jets ? u.Percent - 100 : u.Percent)}%", u.Text);
        Assert.Contains($"{Of("blast-plates").Amount} hard hits", Of("blast-plates").Text);
        Assert.Contains($"for {Of("sky-flares").Amount} s", Of("sky-flares").Text);
        Assert.Contains($"after {Of("sky-flares").Time / Second} s", Of("sky-flares").Text);
        Assert.Contains($"{Of("shock-shells").Reach / 1000} m", Of("shock-shells").Text);
        Assert.Contains($"{Of("marker-shells").Puts!.Taken - 100}%", Of("marker-shells").Text);
        Assert.Contains($"{100 - Of("salt-shells").Puts!.Speed}%", Of("salt-shells").Text);
        Assert.Contains($"{Of("salt-shells").Puts!.Taken - 100}%", Of("salt-shells").Text);
        Assert.Contains($"{100 - 10_000 / Of("sun-dishes").Puts!.Reload - 1}%", Of("sun-dishes").Text);
    }

    // ---- Saves ----

    [Fact]
    public void A_saved_match_goes_on_the_same_with_what_was_bought_and_worn()
    {
        var match = new Match(Today.Bases(5, BotLevel.Hard, BotLevel.Hard).With("france", "russia"));
        ulong plain = match.Fingerprint();
        MatchState state = MatchState.Begin(match);
        foreach (Upgrade upgrade in Types.Upgrades) if (match.IsFor(0, upgrade.Type.Index)) match.World.Grant(0, upgrade); else if (match.IsFor(1, upgrade.Type.Index)) match.World.Grant(1, upgrade);
        Assert.NotEqual(plain, match.Fingerprint());
        for (int t = 0; t < 6000 && match.Winner < 0; t++) match.Step();
        Match other = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, other));
        Assert.Equal(match.World.Upgrades, other.World.Upgrades);
        for (int t = 0; t < 1500 && match.Winner < 0; t++) { match.Step(); other.Step(); }
        Assert.Equal(match.Fingerprint(), other.Fingerprint());
        Assert.Null(MatchState.Difference(match, other));
    }

    // ---- Computers ----

    [Theory]
    [InlineData(BotLevel.Easy)]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Hard)]
    [InlineData(BotLevel.Admiral)]
    public void Computers_of_every_level_buy_some(BotLevel level)
    {
        int bought = 0, minutes = level == BotLevel.Easy ? 45 : 25; // Easy comes to it late: in one or two of 24 matches within 25 minutes
        for (ulong seed = 1; seed <= 12 && bought == 0; seed++)
        {
            var match = new Match(MatchSetup.Bases(seed, level, level).With("ukraine", "china"));
            while (match.Winner < 0 && match.World.Tick < minutes * 60 * Second && (bought = match.World.Upgrades.Sum(u => System.Numerics.BitOperations.PopCount((uint)u))) == 0) match.Step();
        }
        Assert.True(bought > 0);
    }

    [Fact]
    public void A_computer_without_an_army_for_it_leaves_it()
    {
        (Match match, _) = Rich();
        var builder = new Builder(match, 0, BotLevel.Hard, 5);
        Assert.All(Types.Upgrades, u => Assert.Equal(0, builder.Adds(u)));
    }
}
