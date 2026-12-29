using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=starts: START on every kind of page of the set-up leads into the match that stands there, with the mouse and with a controller. Then the plan of
// a match is drawn on the set-up with a controller: an arrow, a ring, a cross in two strokes, and it lies on the ground when the match begins.
public partial class SelfTest
{
    private async Task CheckStarts()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        Vector2 GoKey() => Find<Button>(main).Last(b => b.Name == "Go" && b.IsVisibleInTree() && !b.IsQueuedForDeletion()).GetGlobalRect().GetCenter(); // no text
        int turn = 0;
        foreach ((string name, Action set) in _pages)
        {
            bool pad = turn++ % 3 == 1;
            PadQuick();
            main.ShowHome();
            await Frames(4);
            if (pad) await PadTap(JoyButton.DpadDown); else await MouseTo(new Vector2(900, 500));
            set();
            main.ShowStart();
            await Calm(pad);
            MatchSetup wanted = MatchChoice.Setup(1);
            if (pad) { Check($"{name}: the ring begins on START", PadPlace() is Button { Name: var on } && on == "Go", $"{PadPlace()?.Name}"); await PadTap(JoyButton.A); } // no text
            else await Click(GoKey(), MouseButton.Left);
            bool began = await Begins();
            MatchSetup? got = Running()?.Match.Setup;
            string Said(MatchSetup? s) => s == null ? "nothing" : $"{s.Map} {s.Mode} {s.Survival} {s.Harbour} {s.Isle} {s.Weapons} {s.UnlimitedMoney} {s.Giants} {s.Hour} {string.Join(",", s.Players.Select(p => $"{p.Side}{p.Computer}"))}";
            Check($"START on the page {name} leads into its match, {(pad ? "controller" : "mouse")}", began && Said(got) == Said(wanted), $"{began} {main.ScreenName}: {Said(got)}; {Said(wanted)}");
        }

        // ---- The plan with a controller ----

        PadQuick();
        main.ShowHome();
        await Frames(4);
        MatchChoice.SetUsualRules();
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Great Delta"); // no text
        MatchChoice.Arrange(0, 1, 1);
        await PadTap(JoyButton.DpadDown);
        main.ShowStart();
        await Calm(true);
        ChalkBoard board = Find<ChalkBoard>(main).Single(b => b.IsVisibleInTree());
        Vector2 On(float x, float y) => board.GetGlobalRect().Position + board.Size * new Vector2(x, y);
        async Task Line(params Vector2[] places)
        {
            await PadTo(places[0]);
            PadButton(JoyButton.A, true);
            await Frames(3);
            foreach (Vector2 place in places[1..]) await PadTo(place);
            PadButton(JoyButton.A, false);
            await Frames(3);
        }
        string Kinds() => string.Join(" ", EarlyPlan.Mine.Select(p => p.Kind));
        await Line(On(0.42f, 0.42f), On(0.56f, 0.58f));
        await Seconds(2);
        Check("with the stick and the first button an arrow is drawn on the set-up", Kinds() == "Go", Kinds()); // no text
        await Line([.. Circle(On(0.5f, 0.5f), board.Size.X * 0.07f)]);
        await Seconds(2);
        Check("and a ring", Kinds() == "Go Hold", Kinds()); // no text
        await Line(On(0.44f, 0.6f), On(0.52f, 0.7f));
        await Line(On(0.52f, 0.6f), On(0.44f, 0.7f));
        await Seconds(2);
        Check("and a cross in two strokes: a stick is slower than a mouse", Kinds() == "Go Hold Avoid", Kinds()); // no text
        await PadShoot("starts-plan");
        await PadTap(JoyButton.X, 4);
        Check("X takes the last one back", Kinds() == "Go Hold", Kinds()); // no text
        await PadTo(GoKey());
        await PadTap(JoyButton.A);
        bool plays = await Begins();
        await Until(() => Running() is { } b && b.Match.Plans.Count == 2, 200);
        Check("and the match begins with both", plays && Running()!.Match.Plans.Select(p => p.Kind).SequenceEqual([PlanKind.Go, PlanKind.Hold]), $"{plays} {string.Join(" ", Running()?.Match.Plans.Select(p => p.Kind) ?? [])}");
        await MouseTo(new Vector2(900, 500));
        MatchChoice.SetUsualRules();

        // Into a match, or back to the first screen when nothing comes of it.
        async Task<bool> Begins()
        {
            await Done(() => Running() is { Paused: false } && !main.HasScreen || main.ScreenNow is HomeScreen);
            if (Running() is not { } battle || main.HasScreen) return false;
            HideWorld(battle);
            await Until(() => battle.Now.Tick > 5, 200);
            return battle.Now.Tick > 5;
        }
    }
}
