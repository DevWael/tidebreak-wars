using System.Reflection;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=conquest: the war for the coast by mouse and keys: begun, a region chosen on the map, its match left and gone on with, lost, another one won, and the end.
public partial class SelfTest
{
    private async Task CheckConquest()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Conquests.Set(null);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        CoastScreen Coastal() => Find<CoastScreen>(main).Last(s => !s.IsQueuedForDeletion());
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        async Task Hit(string name) { await Click(Find<Button>(main).Last(b => b.Name == name && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(5); }
        async Task<Battle> Begun(Battle? before = null)
        {
            await Until(() => Running() is { } b && b != before && !main.HasScreen, 3600); // a busy machine may need more than 20 s
            HideWorld(Running()!);
            return Running()!;
        }
        // The one without a base has lost.
        async Task End(Battle battle, int loser)
        {
            battle.Paused = true;
            await Frames(3);
            MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
            World world = battle.Match.World;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == loser) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
            battle.Paused = false;
            await Until(() => battle.Match.Winner >= 0 && FindButton(main, "To the map") != null, 900);
            await Frames(10);
        }
        // Without a graphics card the world of the map takes long, and here only what lies on it counts.
        void Rest() => GetViewport().Disable3D = true;

        // ---- How it begins ----

        main.ShowHome();
        await Frames(4);
        Check("the first screen has the conquest, and it fits", FindButton(main, "CONQUEST") != null && Fits() && Inside());
        Rest();
        await Press("CONQUEST");
        await Frames(4);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowCoast();
            await Frames(5);
            Check($"its first page fits, size {size}", Has("Begin") && Fits() && Inside());
            Shoot($"conquest-new-{size}");
        }
        // Another country draws the enemies anew, and there can be more or fewer of them.
        var levels = new Dictionary<int, float>();
        for (CoastScreen.SeedOfTests = 8; CoastScreen.SeedOfTests < 24 && levels.Count < 3; CoastScreen.SeedOfTests++)
        {
            main.ShowCoast();
            await Frames(3);
            levels[Find<CommanderFace>(main).Count()] = Find<Button>(main).First(b => b.Name == "Level0").GlobalPosition.Y;
        }
        CoastScreen.SeedOfTests = 7;
        main.ShowCoast();
        await Frames(4);
        Check("the levels keep their place, however many enemies there are", levels.Count == 3 && levels.Values.Distinct().Count() == 1, string.Join(" ", levels));
        await Hit("Country-germany");
        await Hit("Level0");
        Check("country and level are remembered", MatchChoice.Country == "germany" && MatchChoice.Level == BotLevel.Easy);
        Check("nothing has begun yet", Conquests.Current == null);
        await Hit("Begin");
        War war = Conquests.Current!;
        Check("the war begins with two or three regions, and it is written down", war is { Round: 1, FirstSkill: 0 } && war.Powers[0].Country == "germany" && war.Holds(0) is >= 1 and <= 3);
        Check("where to begin is open already", Coastal().Chosen is { } offered && war.FightFor(offered) != null && Has("Fight"));
        await Tap(Key.Escape);
        await Frames(4);
        Check("Escape leads back, and the first screen tells how far it is", Find<HomeScreen>(main).Any() && Find<Label>(main).Any(l => Plain(l).Contains($"{war.Holds(0)} of {Coast.Regions.Length} regions")));
        Conquests.Forget();
        await Press("CONQUEST");
        await Frames(40);
        Check("the war comes back from its file", Conquests.Current!.Write() == war.Write() && Conquests.Current != war);
        war = Conquests.Current!;

        // ---- A region ----

        int goal = CoastSample.Best(war), own = Array.FindIndex(war.Posts, p => p.Owner == 0);
        async Task Point(int region) { await Click(Coastal().View.Camera.UnprojectPosition(Coastal().View.PlaceOf(region)), MouseButton.Left); await Frames(40); }
        Coastal().Choose(null);
        await Frames(40);
        await Point(own);
        await Click(new Vector2(960, 300), MouseButton.WheelDown);
        Check("a click on a region of his own shows what it gives, and no match", Coastal().Chosen == own && !Has("Fight") && Fits() && Inside());
        await Tap(Key.Escape);
        Check("Escape closes that first", Coastal().Chosen == null);
        await Frames(40);
        await Point(goal);
        Check("a click on a neighbour shows the fight", Coastal().Chosen == goal && Has("Fight") && Fits() && Inside(), $"{Coastal().Chosen} {goal}");
        Shoot("conquest-region");
        foreach ((string what, Vector3 off, Vector2 down) in ((string, Vector3, Vector2)[])[("sign", CoastSigns.Above, new(20, 16)), ("name", CoastSigns.Above, new(0, 40))])
        {
            Coastal().Choose(null);
            await Frames(60);
            await Click(Coastal().View.Camera.UnprojectPosition(Coastal().View.PlaceOf(goal) + off) + down, MouseButton.Left);
            await Frames(5);
            Check($"its {what} takes the click too", Coastal().Chosen == goal, $"{Coastal().Chosen} {goal}");
        }
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowCoast();
            await Frames(4);
            Coastal().Choose(goal);
            await Frames(5);
            Check($"that fits, size {size}", Has("Fight") && Fits() && Inside());
        }

        // ---- By controller ----

        main.ShowCoast();
        Coastal().Choose(null);
        await Frames(60);
        await PadTap(JoyButton.DpadRight, 10);
        Check("the cross finds the regions that can be chosen", PadPlace()?.Name.ToString().StartsWith("Region") == true, $"{PadPlace()?.Name}");
        bool there = await PadToButton(b => b.Name == $"Region{goal}");
        await PadTap(JoyButton.A, 14);
        Check("A opens one, and the ring goes to the fight", there && Coastal().Chosen == goal && PadPlace()?.Name == "Fight", $"{there} {PadPlace()?.Name}");
        Shoot("conquest-pad");
        await PadTap(JoyButton.B, 50);
        Check("B closes it, and the ring is on the region again", Coastal().Chosen == null && PadPlace()?.Name == $"Region{goal}", $"{PadPlace()?.Name}");
        await Point(goal);

        // ---- Its match, left and gone on with ----

        await Hit("Fight");
        GetViewport().Disable3D = false;
        Battle battle = await Begun();
        MatchSetup setup = battle.Match.Setup;
        Check("it is the match of the region", setup.War == war.Mark && setup.Map == war.GroundOf(goal) && setup.Players[0].Aids!.SequenceEqual(war.AidsOf(0, goal)) && setup.Players[0].Country == "germany" && war.Fight?.Region == goal);
        await Frames(6);
        GiftSigns gifts = main.Hud!.Part<GiftSigns>();
        Shoot("conquest-gifts");
        Check("over what his regions gave stands which region it was", gifts.Said.Count > 0 && gifts.Said.All(g => setup.Players[0].Aids!.Contains(g.Key) && Coast.Regions.Any(r => r.Aid == g.Key && war.Posts[r.Number].Owner == War.Player && g.Value.Contains(r.Name))), string.Join(" | ", gifts.Said.Values));
        battle.SkipTo(100 * Tide.TicksPerSecond);
        await Frames(10);
        Check("and only in the first seconds", gifts.Said.Count == 0);
        await Tap(Key.Escape);
        await Frames(3);
        await Leave();
        await Until(() => Conquests.SaveOf(war) != null, 600);
        Rest();
        main.ShowCoast();
        await Frames(6);
        Check("a match that was left waits on the map", Coastal().Chosen == goal && FindButton(main, "Continue") != null && Has("GiveUp") && Fits() && Inside());
        await Click(new Vector2(200, 400), MouseButton.Left);
        Check("until it is over nothing else can be chosen", Coastal().Chosen == goal);
        await Hit("Fight");
        GetViewport().Disable3D = false;
        battle = await Begun(battle);
        Check("it goes on where it was left", battle.Now.Tick >= 100 * Tide.TicksPerSecond && battle.Match.Setup.War == war.Mark, $"{battle.Now.Tick}");

        // ---- Lost, given up, won ----

        await End(battle, 0);
        Shoot("conquest-lost");
        Check("the page says how much of the coast is his", Find<VBoxContainer>(main).Any(b => b.Name == "Ground" && b.IsVisibleInTree()));
        Check("after a defeat the way leads to the map, and the war goes on", war is { Round: 2, Losses: 1, Fight: null } && FindButton(main, "Play again") == null && Fits() && Inside());
        Rest();
        await Press("To the map");
        await Until(() => Coastal().Plays, 30);
        Check("what has happened is played", Coastal().Plays && war.News.Count > 0);
        await Tap(Key.Space);
        await Frames(4);
        Check("a key goes to its end", !Coastal().Plays && war.News.Count == 0 && Coast.Regions.All(r => Coastal().View.OwnerOf(r.Number) == war.Posts[r.Number].Owner));

        war.Choose(CoastSample.Best(war));
        Saves.Shelf.Save(new TidebreakWars.Saves.SaveHead { Kind = TidebreakWars.Saves.SaveKind.Auto, Match = "left", War = war.Mark, Map = "Storm Coast", Mode = "Bases", Tick = 9000, Players = [new(0, "germany"), new(1, "russia", "Easy")] }, [], [1, 2, 3], [1]);
        bool waits = Conquests.SaveOf(war) != null;
        main.ShowCoast();
        await Frames(5);
        await Hit("GiveUp");
        Shoot("conquest-question");
        Check("giving up asks first", Has("Yes") && Has("No") && Inside(), $"{Has("Yes")} {Has("No")} {Inside()}");
        await Hit("No");
        Check("and can be taken back", war.Fight != null && !Has("Yes"));
        await Hit("GiveUp");
        await Hit("Yes");
        await Saves.Written;
        Check("no save leads back into it", waits && Saves.Shelf.List().All(s => s.Ended || s.Head?.War == 0));
        Check("a battle that is given up is lost", war is { Round: 3, Losses: 2, Fight: null });
        await PadTap(JoyButton.DpadDown, 10);
        await PadToButton(b => b.Name == "Skip");
        await PadTap(JoyButton.A, 8);
        Check("a button of the controller goes to the end of the news too", !Coastal().Plays);

        goal = CoastSample.Best(war);
        int[] along = war.FallAlong(goal);
        bool attack = war.CanAttack(goal);
        Coastal().Choose(goal);
        await Frames(5);
        await Hit("Fight");
        GetViewport().Disable3D = false;
        battle = await Begun(battle);
        int records = Records.Book.Matches.Count;
        await End(battle, 1);
        Shoot("conquest-won");
        // As much as a good round and a bad one can bring at once: the longest names.
        List<Move> news = war.News;
        int[] far = [.. Coast.Regions.Select((r, n) => (r.Name.Length, n)).OrderByDescending(r => r.Length).Select(r => r.n).Take(6)];
        war.News = [.. far.Select((region, n) => new Move(MoveKind.Took, n < 4 ? War.Player : 1, region, -1, n < 4 ? 1 : War.Player))];
        await InTongues("conquest-ground", async () => { main.PreviewResult([], []); await Frames(30); });
        war.News = news;
        main.PreviewResult([], []);
        await Frames(5);
        Check("a victory changes the map", war is { Round: 4, Wins: 1 } && war.Story.Count(c => c.To == 0 && c.Round == 3) == along.Length + (attack ? 1 : 0), $"{war.Story.Count(c => c.To == 0 && c.Round == 3)} {along.Length}");
        Check("it stands in the record, but not among the best times", Records.Book.Matches.Count == records + 1 && Records.Book.Matches[^1].War);
        Rest();
        await Press("To the map");
        for (int n = 0; n < 1500 && Coastal().Plays; n++) await Frames(1);
        Check("the news come to an end by themselves", !Coastal().Plays && war.News.Count == 0);
        Shoot("conquest-map");

        // ---- Another war, and the end ----

        await Hit("Other");
        Check("another war asks first", Has("Yes") && Inside());
        await Tap(Key.Escape);
        await Frames(3);
        Check("Escape closes the question", Conquests.Current == war && !Has("Yes") && Find<CoastScreen>(main).Any());
        Conquests.Set(CoastSample.After(80));
        main.ShowCoast();
        await Frames(5);
        Coastal().Hurry();
        if (Coastal().Plays) Coastal().Hurry();
        await Frames(10);
        Check("the end tells the story of the war", Conquests.Current!.Over && Has("New") && Find<Label>(main).Any(l => war.Powers.Length > 0 && Conquests.Current.Powers.Skip(1).Any(p => Plain(l) == T(TidebreakWars.Commanders.Commander.Of(p.Country)!.Name).Caps())) && Fits() && Inside());
        Shoot("conquest-end");
        await Hit("New");
        Check("and a new one can begin", Conquests.Current == null && Has("Begin"));
        main.ShowHome();
        GetViewport().Disable3D = false;
        await Frames(3);
    }
}
