using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class SelfTest
{
    /// <summary>The giants on the screen: the switch, one that grows, wakes, obeys, uses its might, falls and lies there. docs/giants.md.</summary>
    private async Task CheckGiants()
    {
        MatchChoice.SetBases(true);
        MatchChoice.SetGiants(false);
        Check("without the switch a match has no giants", !MatchChoice.Setup(3).Giants);
        MatchChoice.SetGiants(true);
        Check("with it a match with bases has them", MatchChoice.Setup(3).Giants);
        MatchChoice.SetBases(false);
        Check("a match for the vents never has them", !MatchChoice.Setup(3).Giants);
        MatchChoice.SetBases(true);
        MatchChoice.SetSurvival(true);
        Check("the long night has them too", MatchChoice.Setup(3).Giants);
        MatchChoice.SetSurvival(false);

        main.ShowStart();
        await Frames(4);
        await Press("Change rules");
        await Frames(3);
        Check("the rules fit with the switch for giants", Fits());
        Shoot("giants-rules");
        await Press("Done");
        await Frames(3);

        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Easy, person: true).With("france", "china") with { Giants = true, StartMoney = 60_000 });
        await Until(() => !battle.Paused, 900);
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots"))) HideWorld(battle);
        await Frames(4);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        int home = map.Home(world.StartOf(0), Mover.Land), dockType = match.Own(0, Role.GiantDock), giantType = match.Own(0, Role.Giant);
        async Task Skip(int ticks) { for (int n = 0; n < ticks && match.Winner < 0; n += 10) { battle.SkipTo(world.Tick + 10); await Frames(2); } }

        // The dock: everybody hears it, and the giant grows in the open.
        int cell = Enumerable.Range(0, map.Cells).Where(c => map.Between(c, home) < 90_000L * 90_000 && match.CheckPlace(0, dockType, c, false) == Site.Fine).MinBy(c => map.Between(c, home));
        match.Players[0].Queue.Add(new Job(dockType, world.IdOf(Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).Role == Role.Command)), State: JobState.Ready));
        while (world.Tick % 20 != 2) battle.SkipTo(world.Tick + 1);
        match.Give(new Command(0, OrderKind.Place, cell, -1, [], Type: dockType));
        battle.LookFrom(Flat(battle.GroundOf(cell)), 130, 0);
        await Until(() => match.GiantBegun(0), 200);
        await Frames(4);
        int dock = Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Type[i] == dockType, -1);
        Check("the dock stands and the giant grows in it", dock >= 0 && battle.Now.Grows[dock] is >= 0 and < 0.2f, $"{dock}");
        await Until(() => battle.Alerts.Newest.Any(a => a.Types.ContainsKey(giantType)), 90);
        Check("one ring on the small map tells of it", battle.Alerts.Newest.Count(a => a.Types.ContainsKey(giantType)) == 1);
        Shoot("giants-dock");

        // One that is awake.
        battle.SkipTo(world.Tick + 1);
        int giant = world.Add(giantType, 0, home), enemy = world.Add(world.Types.Find("domna"), 1, home + 60);
        battle.LookFrom(Flat(battle.GroundOf(home)), 150, 0);
        await Skip(20);
        Check("it wakes, and the screen shows both", battle.Now.Giants.Count == 2 && world.IsHelpless(giant));
        Shoot("giants-wake");
        await Skip(World.Wakes);
        battle.SelectOnly(giant);
        await Frames(4);
        Shoot("giants-chosen");
        Vector2 at = battle.Camera.UnprojectPosition(battle.PlaceOf(giant) + Vector3.Up * 20);
        battle.SelectOnly(-1);
        await Click(at, MouseButton.Left);
        await Frames(3);
        Check("a click on its body takes it", battle.Selected.Contains(giant), string.Join(' ', battle.Selected));
        (world.Auto[giant], world.AbilityReady[giant]) = (false, 0);
        int before = 0;
        battle.SelectOnly(giant);
        await Tap(Key.F);
        await Until(() => world.AbilityReady[giant] != before, 90);
        Check("one key uses its might", world.AbilityReady[giant] != before);
        Shoot("giants-might");

        // The fall.
        world.Health[enemy] = 1;
        match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(enemy), [world.IdOf(giant)]));
        for (int n = 0; n < 60 && !world.IsFalling(enemy); n++) await Skip(20);
        Check("it falls, and does not vanish", world.Alive[enemy] && world.IsFalling(enemy) && battle.Now.Giants.Any(g => g.FellAt > 0));
        await Skip(World.Topples + 20);
        Check("its wreck lies there", !world.Alive[enemy] && battle.Now.Lying.Count == 1);
        Shoot("giants-wreck");

        // A dock that is broken takes the unfinished giant with it.
        battle.LookFrom(Flat(battle.PlaceOf(dock)), 130, 0);
        await Frames(4);
        Check("the other one still grows", world.Alive[dock] && battle.Now.Grows[dock] > 0.02f, $"{battle.Now.Grows[dock]}");
        battle.Wreck(dock);
        await Until(() => battle.HalfGiants > 0, 90);
        Check("an unfinished giant falls with its dock", battle.HalfGiants == 1);
        await Skip(80);
        Shoot("giants-half");
        await Until(() => true, 10);
    }
}
