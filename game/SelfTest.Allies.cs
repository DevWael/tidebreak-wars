using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=allies: the player asks an ally with the key, the button and the small map, takes it back, and sees a ring when an ally asks him.
public partial class SelfTest
{
    private async Task CheckAllies()
    {
        Battle battle = main.StartMatch((MatchSetup.Teams(Seed, "Great Delta", "3v3", BotLevel.Hard, true) with { StartMoney = 0, MapKnown = true, Sea = SeaSpeed.LowWater }).With("germany", "usa", "france", "russia", "china", "iran"));
        await Frames(6);
        HideWorld(battle);
        Match match = battle.Match;
        World world = match.World;
        Map map = world.Map;
        AllyPanel panel = main.Hud!.Part<AllyPanel>();
        AllyMarks marks = main.Hud!.Part<AllyMarks>();
        Minimap small = main.Hud!.Part<Minimap>();
        Check("beside the small map are the chalk, a button and the two allies", panel.Keys.Count == 4 && panel.Keys.ContainsKey(AllyPanel.Chalk) && panel.Keys.ContainsKey(1) && panel.Keys.ContainsKey(2), string.Join(", ", panel.Keys));
        Check("the panel lies on nothing else", main.Hud!.GetChildren().OfType<HudPart>().Where(p => p != panel).All(p => !panel.Keys.Values.Any(k => p.Touches(k))));
        PowerPanel weapons = main.Hud!.Part<PowerPanel>();
        string WeaponOf(int player) { Tip tip = weapons.TipOf(new PowerState(player, Sides.SideOf(player), [world.Types.Find("missile-silo")], 600, 1200, false), world.Types.Find("missile-silo")); return $"{tip}"; }
        int foe = Enumerable.Range(0, match.Setup.Players.Length).First(p => Sides.SideOf(p) != Sides.Own);
        Check("the weapon of an ally is not the enemy's, and nobody is told to destroy it", !WeaponOf(1).Contains("Destroy") && WeaponOf(1).Contains(Sides.NationOf(1)!.Name) && WeaponOf(foe).Contains("Destroy"), WeaponOf(1));

        int home = map.Home(world.StartOf(1), Mover.Land), at = home + 20 * map.Width;
        battle.Paused = true;
        await Frames(3);
        for (int n = 0; n < 9; n++) world.Add(match.Own(1, Role.Tank), 1, at + n % 3 * 5 + n / 3 * 5 * map.Width);
        battle.Paused = false;
        await Frames(4);
        int place = map.Vents.Select(v => v.Cell).Where(c => map.NeverCloses(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, map.Front(world.StartOf(1)))).MinBy(c => Math.Abs(Math.Sqrt(map.Between(c, home)) - 300_000));
        Vector2 there = new Vector2(map.CentreX(place), map.CentreY(place)) / 1000;
        battle.LookFrom(there, 150, 0);
        await Frames(4);
        Vector2 On(int cell) => battle.SignAt(battle.GroundOf(cell))!.Value;
        int Said() => match.Log.Count(l => l.Command.Kind == OrderKind.AskAllies && l.Command.Player == Battle.Player);

        await Tap(Key.Apostrophe);
        Check("the key waits for a click", battle.Asking == Battle.Everybody);
        await Tap(Key.Escape);
        Check("Esc ends it", battle.Asking == Battle.Nobody && Said() == 0);
        await Tap(Key.Apostrophe);
        await Click(On(place), MouseButton.Left);
        await Until(() => match.Calls.Count > 0, 120);
        Check("a click on the ground asks all allies to go there", match.Calls.Count == 2 && match.Calls.All(c => c.From == Battle.Player && c.Kind == CallKind.Hold) && battle.Asking == Battle.Nobody, string.Join(", ", match.Calls.Select(c => $"{c.To} {c.Kind} {c.Cell}")));
        await Until(() => battle.Now.Marks.Count > 0, 900);
        await Frames(3);
        Check("the ally who comes has a mark on the ground and on the small map", battle.Now.Marks is [{ Player: 1, Kind: MarkKind.Coming }] && marks.Shown == 1 && small.AllyMarksShown == 1, string.Join(", ", battle.Now.Marks));
        Shoot("allies-coming");

        await Tap(Key.Apostrophe);
        await Click(On(match.Calls.Count > 0 ? match.Calls[0].Cell : place) + new Vector2(6, 4), MouseButton.Left);
        await Until(() => match.Calls.Count == 0 && battle.Now.Marks.Count == 0, 300);
        Check("the same again takes it back, and the mark is gone", match.Calls.Count == 0 && battle.Now.Marks.Count == 0, $"{match.Calls.Count}, {battle.Now.Marks.Count}");

        await Click(panel.Keys[2].GetCenter(), MouseButton.Left);
        Check("a picture chooses one ally", battle.Asking == 2);
        await Click(small.MapBox.Position + there / new Vector2(map.Wide, map.High) / 2 * small.MapBox.Size, MouseButton.Left);
        await Until(() => match.Calls.Count > 0, 120);
        Check("a click on the small map asks only him", match.Calls is [{ To: 2 }] && map.Between(match.Calls[0].Cell, place) < 20_000L * 20_000, string.Join(", ", match.Calls.Select(c => $"{c.To} {c.Kind} {c.Cell} of {place}")));

        // An enemy hall is the target when it is clicked.
        battle.Paused = true;
        await Frames(3);
        int hall = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 3 && world.TypeOf(i).Role == Role.Command);
        world.Add(match.Own(0, Role.Scout), 0, world.CellOf(hall) + 30);
        battle.Paused = false;
        await Until(() => battle.Now.Alive[hall], 200);
        battle.LookFrom(new Vector2(battle.Now.Place[hall].X, battle.Now.Place[hall].Z), 150, 0);
        await Frames(4);
        await Click(panel.Keys[Battle.Everybody].GetCenter(), MouseButton.Left);
        await Click(battle.Camera.UnprojectPosition(battle.Now.Place[hall] + Vector3.Up * 2), MouseButton.Left);
        await Until(() => match.Calls.Any(c => c.Kind == CallKind.Attack), 120);
        Check("a click on an enemy asks to destroy it", match.Calls.Count(c => c.Kind == CallKind.Attack && c.Target == world.IdOf(hall)) == 2, string.Join(", ", match.Calls.Select(c => $"{c.To} {c.Kind} {c.Target}")));

        // An ally asks the player: a ring, and nothing else.
        double asked = battle.Alerts.Clock;
        match.Give(new Command(1, OrderKind.AskAllies, place, -1, [], Type: 0));
        await Until(() => battle.Now.Marks.Any(m => m.Kind == MarkKind.Asks), 120);
        battle.LookFrom(there, 150, 0);
        await Frames(4);
        Check("an ally who asks has a ring in his colour", battle.Now.Marks.Any(m => m is { Kind: MarkKind.Asks, Player: 1 }) && marks.Shown >= 1);
        Check("and there is no alert with it", battle.Alerts.Newest.All(a => a.Born < asked || a.Place.DistanceTo(battle.GroundOf(place)) > 60));
        Shoot("allies-asks");

        // The silo of an ally and that of an enemy: each sign beside the clock of the sea has the flag of its owner.
        battle.Paused = true;
        await Frames(3);
        int silo = world.Types.Find("missile-silo");
        foreach (int player in (int[])[1, foe]) world.Add(silo, (byte)player, map.Home(world.StartOf(player), Mover.Land) + 24);
        battle.Paused = false;
        await Until(() => weapons.Flags.Count == 2, 300);
        TideClock clock = main.Hud!.Part<TideClock>();
        Check("each weapon shows the flag of its owner, on the steel of the clock", weapons.Flags.ContainsKey(1) && weapons.Flags.ContainsKey(foe) && weapons.Flags.Values.All(clock.Box.Encloses), $"{string.Join(", ", weapons.Flags)} in {clock.Box}");
        Shoot("allies-weapons");

        // The numbers of the result are those of all three. It says so, and not only the name of the first.
        battle.Paused = true;
        await Frames(3);
        for (int i = 0; i < world.Count; i++) if (world.Player[i] >= 3) world.Alive[i] = false;
        battle.Paused = false;
        await Until(() => Find<ResultScreen>(main).Any(), 1500);
        await Frames(6);
        string[] said = [.. Find<ResultScreen>(main).SelectMany(r => Find<Label>(r)).Where(l => l.IsVisibleInTree()).Select(l => l.Text)];
        Check("the result speaks of two teams", said.Contains(T("Your team").Caps()) && said.Contains(T("The enemy").Caps()) && !said.Contains("RUSSIA"), string.Join(" | ", said));
        Shoot("allies-result");
    }
}
