using System.Reflection;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=harbour: king of the harbour, chosen by mouse, held, contested, moved, saved and loaded, won and lost.
public partial class SelfTest
{
    private async Task CheckHarbour()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        void Force(Battle battle, string what, object value) => typeof(Harbour).GetProperty(what)!.SetValue(battle.Match.Harbour, value);
        async Task Quietly(Battle battle, Action change)
        {
            battle.Paused = true;
            await Frames(3);
            change();
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2 || main.HasScreen, 60);
        }
        MethodInfo add = typeof(World).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).First(m => m.Name == "Add" && m.GetParameters() is [{ ParameterType: var type }, ..] && type == typeof(int));
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        int Put(Battle battle, byte player, int aside)
        {
            World world = battle.Match.World;
            ParameterInfo[] all = add.GetParameters();
            var values = all.Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();
            (values[0], values[1], values[2]) = (world.Types.Find("halberd"), player, battle.Match.Harbour!.Cell);
            int unit = (int)add.Invoke(world, values)!;
            (world.X[unit], world.Y[unit], world.Stances[unit]) = (Map.CentreX(battle.Match.Harbour.Cell) + aside, Map.CentreY(battle.Match.Harbour.Cell) + 9000, Stance.HoldFire);
            return unit;
        }

        // ---- The choice ----

        MatchChoice.SetMap("Storm Coast");
        MatchChoice.SetBases(true);
        MatchSetup usual = MatchChoice.Setup(7);
        main.ShowStart();
        await Frames(4);
        await Press("Change rules");
        await Frames(3);
        await Press("King of the harbour");
        await Frames(4);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            if (FindButton(main, "Done") == null) await Press("Change rules");
            await Frames(3);
            Check($"the rules have room for four kinds of match, size {size}", FindButton(main, "King of the harbour") is { ButtonPressed: true } && Fits() && Inside());
            Shoot($"harbour-rules-{size}");
        }
        await Press("Done");
        await Frames(4);
        MatchSetup chosen = MatchChoice.Setup(7);
        Check("the next match is about the harbour", chosen is { Harbour: true, Mode: MatchMode.Bases, Survival: false } && Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text == "King of the harbour") && Fits() && Inside());
        MatchChoice.LoadAgain();
        Check("the choice is remembered", MatchChoice.Harbour && MatchChoice.Bases);
        MatchChoice.SetSurvival(true);
        Check("only one kind can be chosen", !MatchChoice.Harbour && !MatchChoice.Setup(7).Harbour);
        MatchChoice.SetHarbour();
        Check("and that puts an end to the other one", !MatchChoice.Survival && MatchChoice.Setup(7).Harbour);
        MatchChoice.SetBases(true);
        Check("a match with bases is what it was", MatchChoice.Setup(7) with { Players = usual.Players } == usual);
        MatchChoice.SetHarbour();
        main.ShowStart();
        await Frames(4);
        await Press("START");
        await Frames(2);
        Shoot("harbour-loading");
        await Until(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused), 900);
        Battle battle = Running()!;
        await Until(() => battle.Now.Harbour != null && battle.Now.Tick > 30, 120);
        await Frames(4);

        // ---- The harbour ----

        HarbourPanel panel = main.Hud!.Part<HarbourPanel>();
        Check("the strip has the time of both, the own one first", panel.Rows is [{ Side: 0, Time: "0:00" }, { Side: 1, Time: "0:00" }] && panel.Moves == "", string.Join(" ", panel.Rows));
        Check("one harbour counts, the other one is dark", battle.HarbourStates is ["counts", ""], string.Join(",", battle.HarbourStates));
        await Click(panel.Strip.GetCenter(), MouseButton.Left);
        await Frames(4);
        Vector3 place = battle.GroundOf(battle.Now.Harbour!.Cell);
        Vector2 seen = battle.Camera.UnprojectPosition(place);
        Check("a click on it shows the harbour", GetViewport().GetVisibleRect().HasPoint(seen) && battle.Now.Knows(battle.Now.Harbour.Cell + 5), $"{seen}");
        Vector2 spot = main.Hud.Part<Minimap>().HarbourSpot!.Value;
        Check("the small map has it too", main.Hud.MapBox.HasPoint(spot));
        Shoot("harbour-free");
        int own = -1, enemy = -1;
        await Quietly(battle, () => own = Put(battle, 0, 14_000));
        await Until(() => battle.Now.Harbour!.Holder == 0, 200);
        Check("a tank of mine takes it", battle.Now.Harbour!.Holder == 0 && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.Harbour && a.Text == "You hold the harbour"), string.Join(", ", battle.Alerts.Newest.Select(a => a.Text)));
        await Until(() => panel.Rows[0].Time != "0:00", 100);
        Check("my clock runs", panel.Rows[0].Time != "0:00" && panel.Rows[1].Time == "0:00");
        Shoot("harbour-mine");
        await Quietly(battle, () => enemy = Put(battle, 1, -14_000));
        await Until(() => battle.Now.Harbour!.Contested, 60);
        int held = battle.Now.Harbour!.Held[0], tick = battle.Now.Tick;
        await Until(() => battle.Now.Tick > tick + 20 || !battle.Now.Harbour!.Contested, 60);
        Check("an enemy there stops it", battle.Now.Harbour!.Held[0] - held < 10, $"{held} {battle.Now.Harbour.Held[0]}");
        Shoot("harbour-contested");
        await Quietly(battle, () => remove.Invoke(battle.Match.World, [enemy, EventKind.Destroyed, -1]));

        // ---- It moves ----

        await Quietly(battle, () => { Force(battle, "Holder", 0); battle.Match.Harbour!.Held[0] = Harbour.AnnouncedAt - 2; battle.Match.Harbour.Held[1] = 3 * 60 * Tide.TicksPerSecond; });
        await Until(() => battle.Now.Harbour!.Next >= 0 && panel.Moves != "", 60);
        await Frames(3);
        Check("the move is announced once, and the strip counts down", panel.Moves is "2:00" or "1:59" or "1:58" && main.Hud.Part<Messages>().Top != null && battle.HarbourStates is ["counts", "next"], $"{panel.Moves}, {string.Join(",", battle.HarbourStates)}");
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            Check($"nothing lies over the strip, size {size}", main.Hud.Part<Messages>().Top is not { } top || top >= panel.Strip.End.Y, $"{main.Hud.Part<Messages>().Top} {panel.Strip}");
            Shoot($"harbour-moves-{size}");
        }
        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() != null, 600);
        Check("the match can be saved, and nothing of it is forgotten", battle.CanSave && battle.Unfilled().Length == 0, string.Join(", ", battle.Unfilled()));
        await Tap(Key.O, ctrl: true);
        await Until(() => Running() is { } b && b != battle && !main.HasScreen, 1200);
        battle = Running()!;
        await Until(() => battle.Now.Harbour != null, 60);
        await Frames(4);
        panel = main.Hud!.Part<HarbourPanel>();
        Check("a loaded match has the same clocks", battle.Now.Harbour is { Next: >= 0 } now && now.Held[1] == 3 * 60 * Tide.TicksPerSecond && Saves.Shelf.QuickSave()!.Head!.Mode == PlayedMatch.Harbour, string.Join(" ", battle.Now.Harbour!.Held));
        await Quietly(battle, () => Force(battle, "MovesAt", battle.Match.World.Tick + 2));
        await Until(() => battle.HarbourStates is ["", "counts"], 60);
        Check("then the other one counts, and nobody holds it", battle.HarbourStates is ["", "counts"] && battle.Now.Harbour is { Next: -1, Holder: -1 } && panel.Moves == "", string.Join(",", battle.HarbourStates));
        await Tap(Key.Escape);
        await Frames(4);
        Check("the menu names the kind of match and the goal", Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text == "Hold the harbour for 10 minutes") && Fits() && Inside());
        Shoot("harbour-pause");
        await Tap(Key.Escape);
        await Frames(2);

        // ---- The end ----

        await Quietly(battle, () => { Force(battle, "Holder", 0); battle.Match.Harbour!.Held[0] = Harbour.Goal - 1; });
        await Until(() => main.HasScreen, 300);
        await Frames(4);
        Check("ten minutes win, and the record has the kind", battle.Now.Winner == 0 && Records.Book.Matches.SingleOrDefault() is { Won: true, Kind: PlayedMatch.Harbour }, $"{battle.Now.Winner}");
        Check("the result fits", Fits() && Inside() && Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text.Contains("10:00")));
        Shoot("harbour-won");
        battle = main.StartMatch(MatchSetup.Teams(Seed, "Great Delta", "1v1v1v1v1v1v1v1", BotLevel.Easy, person: true) with { Harbour = true, Sea = SeaSpeed.Slow });
        await Until(() => battle.Now.Harbour != null && battle.Now.Tick > 3, 300);
        await Quietly(battle, () => { for (int side = 0; side < 8; side++) battle.Match.Harbour!.Held[side] = side * 1700 + 900; Force(battle, "Holder", 3); });
        panel = main.Hud!.Part<HarbourPanel>();
        await Until(() => panel.Rows.Count == 8, 60);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            Rect2 clock = main.Hud.Part<TideClock>().Box;
            Check($"eight teams have room, size {size}", panel.Rows.Count == 8 && panel.Strip.Position.X >= clock.Position.X - 1 && panel.Strip.End.X <= clock.End.X + 1, $"{panel.Strip} {clock}");
            Shoot($"harbour-eight-{size}");
        }
        await Quietly(battle, () => { Force(battle, "Holder", 5); battle.Match.Harbour!.Held[5] = Harbour.Goal - 1; });
        await Until(() => main.HasScreen, 300);
        await Frames(4);
        Check("another king is a defeat, and the result fits", battle.Now.Winner == 5 && Fits() && Inside());
        Shoot("harbour-lost");
        main.ShowRecord();
        await Frames(4);
        Check("the page of the record has room for the new kind", Fits() && Inside());
        Shoot("harbour-record");
        MatchChoice.SetBases(true);
    }
}
