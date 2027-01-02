using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// A save in the worst moment: both giants walk and throw, and a strike is on its way.
public partial class SelfTest
{
    private async Task CheckSaveAmongGiants()
    {
        SampleSaves.Use(0);
        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Easy, person: true).With("russia", "france") with { Giants = true, StartMoney = 60_000 });
        await Done(() => !battle.Paused);
        HideWorld(battle);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        int home = map.Home(world.StartOf(0), Mover.Land);
        int own = world.Add(match.Own(0, Role.Giant), 0, home + 14), foe = world.Add(match.Own(1, Role.Giant), 1, home + 44);
        int weapon = world.Add(world.Types.Find("missile-silo"), 0, home - 16 * Map.Width);
        world.Charge(weapon);
        for (int n = 0; n < 4; n++) world.Add(match.Own(0, Role.Power), 0, home - (24 + 6 * n) * Map.Width);
        battle.LookFrom(battle.MiddleOf(own), 180, 0);
        battle.SkipTo(world.Tick + World.Wakes + 20);
        typeof(PlayerState).GetProperty("Charge")!.SetValue(match.Players[0], match.ChargeNeeded(0)); // no text
        match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(foe), [world.IdOf(own)]));
        match.Give(new Command(0, OrderKind.Strike, world.CellOf(foe), -1, [], Type: world.Types.Find("missile-silo")));
        bool Throws() => battle.Now.Strikes.Any(s => s.Done == 0) && battle.Now.Shots.Any(s => world.Types.Weapons[s.Gun].Id is "ladle-slag" or "lantern-ray");
        for (int n = 0; n < 280 && !Throws(); n++) { battle.SkipTo(world.Tick + 1); await Frames(1); }
        Check("giants fight while a strike is on its way", Throws() && battle.Now.Giants.Count == 2, $"{battle.Now.Strikes.Count} strikes, {battle.Now.Shots.Count} shots");
        await Tap(Key.P);
        await Tap(Key.F5);
        await Done(() => Saves.Shelf.QuickSave()?.Head?.Tick == world.Tick);
        Shoot("giants-saved");
        Battle old = battle;
        await Tap(Key.F9);
        await Done(() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion()) is { } b && b != old && !main.HasScreen);
        battle = main.GetChildren().OfType<Battle>().Last();
        HideWorld(battle);
        await Frames(4);
        Shoot("giants-loaded");
        Check("after loading the strike and both giants are there", battle.Now.Strikes.Count == old.Now.Strikes.Count && battle.Now.Giants.Count == 2, $"{battle.Now.Strikes.Count} of {old.Now.Strikes.Count} strikes, {battle.Now.Giants.Count} giants, tick {battle.Match.World.Tick} of {match.World.Tick}, another one {battle != old}");
        Match loaded = battle.Match;
        int until = loaded.World.Tick + 500;
        while (loaded.World.Tick < until && loaded.Winner < 0) { battle.SkipTo(loaded.World.Tick + 5); await Frames(1); } // it is drawn all the way, until the smoke stands over the place
        battle.Paused = true;
        await Frames(3);
        while (match.World.Tick < loaded.World.Tick) { match.Step(); match.World.Events.Clear(); } // the loaded one has run on by itself
        Check("and both matches go on alike", loaded.World.Tick == match.World.Tick && loaded.Fingerprint() == match.Fingerprint(), $"tick {loaded.World.Tick} of {match.World.Tick}, winner {loaded.Winner} {match.Winner}");
        Shoot("giants-later");
    }
}
