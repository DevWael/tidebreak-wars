using System.Reflection;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=teams: a match of four teams on the largest map: who is who, one falls, then the player, and he watches to the end.
public partial class SelfTest
{
    private async Task CheckTeams()
    {
        Check("every team has a colour and a sign of its own, and a match of two is blue with a circle against red with a diamond", TeamsLook());
        Battle battle = main.StartMatch(MatchSetup.Teams(Seed, Map.PracticeEight, "1v1v1v1", BotLevel.Easy, true).With("egypt", "france", "usa", "france"));
        Records.Book.Delete();
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        ScorePanel panel = main.Hud!.Part<ScorePanel>();
        int Type(string id) => world.Types.Find(id);
        Vector2 At(int unit) => battle.Camera.UnprojectPosition(battle.PlaceOf(unit) + Vector3.Up * 1.5f);
        async Task Quietly(Action change)
        {
            battle.Paused = true;
            await Frames(3);
            change();
            for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire;
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2, 60);
        }
        int Put(string id, int player, int cell) => world.Add(Type(id), (byte)player, cell);
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        void Raze(int side) { for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] == side && world.TypeOf(i).IsCore) remove.Invoke(world, [i, EventKind.Destroyed, -1]); }

        Check("the panel has a row for each team, and the texts fit", panel.Rows.Count == 4 && panel.Rows[0].Side == battle.Side && panel.Rows.All(r => r.Wide <= r.Room), string.Join(", ", panel.Rows));
        Check("two teams of one country are told apart by their sign", panel.Rows.Select(r => r.Name).Distinct().Count() == 4, string.Join(", ", panel.Rows.Select(r => r.Name)));

        // Units of two teams stand in front of the own tank.
        int home = world.Map.Home(world.StartOf(Battle.Player), Mover.Land), tank = -1, first = -1, second = -1;
        int Dry(int from) => Enumerable.Range(0, 400).Select(n => from + n % 20 - 10 + (n / 20 - 10) * Map.Width).First(c => world.Map.NeverCloses(Mover.Land, c));
        await Quietly(() => (tank, first, second) = (Put("halberd", 0, Dry(home)), Put("halberd", 1, Dry(home + 24)), Put("halberd", 2, Dry(home + 14))));
        battle.LookFrom(new Vector2(Map.CentreX(home), Map.CentreY(home)) / 1000, 130, 0);
        await Frames(6);
        battle.SelectOnly(tank);
        foreach (int enemy in (int[])[first, second])
        {
            await Click(At(enemy), MouseButton.Right);
            Check($"a right-click attacks a unit of team {world.Team[enemy]}", battle.LastOrder is { Kind: OrderKind.Attack } order && order.Target == enemy, $"{battle.LastOrder}");
        }
        await Tap(Key.S);
        Shoot("teams-start");

        // Somebody else takes a vent while a scout of the player looks on. Not the one beside his base: that is his from the first second.
        int vent = Enumerable.Range(0, battle.Now.Owner.Length).Where(v => battle.Match.Owner[v] < 0).MinBy(v => battle.VentPlace(v).DistanceTo(battle.GroundOf(home))), at = world.Map.Vents[vent].Cell;
        VentLabels labels = main.Hud!.Part<VentLabels>();
        await Quietly(() =>
        {
            Put("halberd", 2, at);
            Put("gull", 0, at + 24);
            (battle.Match.Owner[vent], battle.Match.Taker[vent], battle.Match.Capture[vent]) = (-1, 2, 20);
        });
        battle.LookFrom(new Vector2(Map.CentreX(at), Map.CentreY(at)) / 1000, 150, 0);
        await Until(() => labels.Said.ContainsKey(vent), 60);
        string taking = labels.Said.GetValueOrDefault(vent, "");
        Shoot("teams-vent");
        await Quietly(() => battle.Match.Capture[vent] = Match.CaptureTime - 1);
        await Frames(3);
        Check("a vent says which team is taking it, and then whose it is", taking == "United States is taking it" && labels.Said.GetValueOrDefault(vent) == "United States", $"{taking}, {labels.Said.GetValueOrDefault(vent)}");
        // An enemy was there for a moment before the extractor stood: with an extractor nobody takes the vent, so the count stands still.
        await Quietly(() => { world.Add(battle.Match.Own(2, Role.Extractor), 2, at); battle.Match.Capture[vent] = Match.CaptureTime - 9; });
        await Until(() => battle.Match.Extractors[vent] >= 0, 200);
        await Frames(4);
        Check("a vent with an extractor on it belongs to its owner, and nobody is taking it", battle.Match.Capture[vent] < Match.CaptureTime && labels.Said.GetValueOrDefault(vent) == "United States", $"{battle.Match.Capture[vent]} {labels.Said.GetValueOrDefault(vent)}");
        Check("a vent that others take from nobody is no alarm", battle.Alerts.Newest.All(a => a.Kind != AlertKind.VentLost));

        await Quietly(() => Raze(3));
        await Frames(3);
        Check("when a team falls everybody hears which one", battle.Now.Out[3] && battle.Now.Winner < 0 && battle.Alerts.Newest.Any(a => a is { Kind: AlertKind.SideOut, Side: 3 } && a.Text == $"{Sides.FullName(3)} is defeated") && main.Hud!.Part<Messages>().Shown is { Defeat: { Ally: false, More: "2 enemies are left" } } && panel.Rows.Single(r => r.Side == 3).Out && !main.HasScreen, string.Join("; ", battle.Alerts.Newest.Select(a => a.Text)));
        Shoot("teams-one-out");

        await Quietly(() => Raze(battle.Side));
        await Until(() => main.HasScreen, 60);
        await Frames(3);
        Check("a player who has lost everything is asked what he wants", FindButton(main, "Watch") != null && FindButton(main, "Leave") != null && battle.Paused && battle.Now.Winner < 0);
        Check("and the match counts as lost for him, at once", Records.Book.Matches is [{ Lost: true, Sides: "1v1v1v1" }], $"{Records.Book.Matches.Count}");
        Shoot("teams-out");
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(4);
        Shoot("teams-out-large");
        Check("the largest text fits that screen", Fits() && Inside());
        await Press("Watch");
        await Frames(6);
        Check("who watches sees the whole map", battle.Watching && !main.HasScreen && battle.Now.InSight.All(row => row == ulong.MaxValue) && Enumerable.Range(0, battle.Now.Count).Any(i => battle.Now.Alive[i] && battle.Now.Team[i] == 1));
        Check("and no build menu and no hints: he has no base any more", battle.OnlyWatches && main.GetViewport().GetVisibleRect().Size is var whole && !main.Hud!.Part<BuildMenu>().Covers(new Vector2(whole.X - 100, whole.Y * 0.7f)) && main.Hud.Part<Guide>().Said == "");
        int given = battle.OrdersGiven, speed = battle.SpeedStep;
        await Tap(Key.Q);
        await Tap(Key.S);
        battle.Do(Act.Faster);
        Check("he gives no orders, but the speed still changes", battle.Selected.Count == 0 && battle.OrdersGiven == given && battle.SpeedStep == speed + 1);
        Check("the largest text fits the panel of the teams", panel.Rows.All(r => r.Wide <= r.Room) && panel.Bottom < GetViewport().GetVisibleRect().Size.Y);
        await Tap(Key.Escape);
        await Frames(3);
        Shoot("teams-pause-large");
        Check("the pause has all teams, also with the largest text", FindButton(main, "Resume") != null && Fits() && Inside());
        await Tap(Key.Escape);
        await Frames(2);

        await Quietly(() => Raze(1));
        await Until(() => main.HasScreen, 60);
        await Frames(4);
        GridContainer? ranks = Find<GridContainer>(main).FirstOrDefault(g => g.Name == "Ranks");
        string[] cells = ranks == null ? [] : [.. ranks.GetChildren().OfType<Label>().Select(l => l.Text)];
        string[] order4 = [.. battle.Course.Ranking(battle.Match).Select(Sides.Name)];
        Check("the result has the four teams in the order in which they fell", battle.Now.Winner == 2 && battle.Course.Ranking(battle.Match).SequenceEqual([2, 1, 0, 3]) && ranks?.GetChildCount() == 5 * 9 && cells.Where(c => order4.Contains(c)).SequenceEqual(order4), string.Join(" ", cells));
        Shoot("teams-result-large");
        Check("the largest text fits the result", Fits() && Inside());
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(4);
        Shoot("teams-result");
        Check("the match is not counted twice", Records.Book.Matches.Count == 1);

        // Two against two: each who falls is told, friend or enemy, though both teams go on.
        battle = main.StartMatch(MatchSetup.Teams(Seed, Map.PracticeEight, "2v3", BotLevel.Easy, true).With("egypt", "germany", "usa", "france", "france"));
        await Frames(6);
        HideWorld(battle);
        world = battle.Match.World;
        Messages told = main.Hud!.Part<Messages>();
        void Fell(int player) { for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == player && world.TypeOf(i).IsCore) remove.Invoke(world, [i, EventKind.Destroyed, -1]); }
        await Quietly(() => Fell(2));
        await Frames(20);
        Check("when an enemy falls and his team goes on, the player hears it", told.Shown is { Defeat: { Ally: false, Name: "United States", More: "2 enemies are left" } } && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.SideOut && a.Text == "United States is defeated") && battle.Now.Winner < 0, $"{told.Shown}");
        Shoot("defeat-enemy");
        await Quietly(() => Fell(1));
        await Until(() => told.Shown is { Defeat.Ally: true }, 600);
        await Frames(20);
        Check("and so he does when his ally falls", told.Shown is { Defeat: { Ally: true, Name: "Germany", More: "You get its units and money" } } && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.AllyOut && a.Text == "Your ally Germany is defeated") && !main.HasScreen, $"{told.Shown}");
        Shoot("defeat-ally");
        Video.Set(Setting.InterfaceSize, 4);
        await Quietly(() => Fell(3));
        await Until(() => told.Shown is { Defeat.Ally: false }, 600);
        await Frames(20);
        Check("two of one country are told apart, and the largest text fits", told.Shown is { Defeat: { Name: "France (player 4)", More: "One enemy is left" } } card && new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size).Encloses(card.Box), $"{told.Shown}");
        Shoot("defeat-large");
        Video.Set(Setting.InterfaceSize, 2);

        // Eight teams for the vents: the panel is at its longest, and there are more vents than there is room for flames.
        battle = main.StartMatch(MatchSetup.Teams(Seed, Map.PracticeEight, "1v1v1v1v1v1v1v1", BotLevel.Easy, true, MatchMode.Vents).With([.. Enumerable.Range(0, 8).Select(n => Nation.All[n].Id)]));
        await Frames(6);
        HideWorld(battle);
        panel = main.Hud!.Part<ScorePanel>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            Shoot($"teams-eight-{size}");
            Check($"eight teams have room, size {size}", panel.Rows.Count == 8 && panel.Rows.All(r => r.Wide <= r.Room) && panel.Bottom < GetViewport().GetVisibleRect().Size.Y * 0.6f, $"{panel.Bottom}");
        }
        Video.Set(Setting.InterfaceSize, 2);
        battle = main.StartMatch(MatchSetup.Duel(Seed));
        await Frames(4);
        Check("after it a match of two has its two colours again", !Sides.Many && Sides.Colour(0) == Look.TeamColour[0] && Sides.Colour(1) == Look.TeamColour[1]);
    }

    private static bool TeamsLook()
    {
        Sides.Choose(MatchSetup.Duel(1));
        bool two = Sides.Colour(0) == new Color("5aa9ee") && Sides.Colour(1) == new Color("ef6b57") && Sides.CoatOf(1, 1) == new Color("b02a1a") && Sides.SignOf(0) == Sign.Circle && Sides.SignOf(1) == Sign.Diamond;
        Sides.Choose(MatchSetup.Teams(1, Map.PracticeEight, "1v1v1v1v1v1v1v1"));
        int[] all = [.. Enumerable.Range(0, World.MostPlayers)];
        return two && all.Select(Sides.Colour).Distinct().Count() == 8 && all.Select(n => Sides.CoatOf(n, n)).Distinct().Count() == 8 && all.Select(Sides.SignOf).Distinct().Count() == 8;
    }
}
