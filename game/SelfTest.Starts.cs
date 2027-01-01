using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=starts: START on every kind of page of the set-up leads into the match that stands there, with the mouse and with a controller. Then the plan of
// a match is drawn on the set-up with a controller: an arrow, a ring, a cross in two strokes, and it lies on the ground when the match begins.
public partial class SelfTest
{
    /// <summary>Matches begin and end quickly, each in another colour: what paints the pictures beside the game is stopped in the middle again and again, and the clean-up of C# comes in between.</summary>
    private async Task CheckCoats()
    {
        string[] blue = [.. TidebreakWars.Rules.Catalogue.Standard.All.Select(t => $"res://assets/portraits/{t.Model}.webp").Distinct().Where(f => ResourceLoader.Exists(f)).Where(f => { using Image? image = CoatPictures.Blue(f); return image?.GetWidth() is not > 300; })]; // no text
        Check("every picture of the build menu can take another colour", blue.Length == 0, string.Join(" ", blue.Take(5)));
        // --coats=400 goes on for a minute, each time with other dice: that is how the crash was found (docs/hunt.md).
        string? more = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--coats="))?[8..]; // no text
        int rounds = int.Parse(more ?? "60");
        var dice = new Random(more == null ? 5 : System.Environment.ProcessId);
        TidebreakWars.Rules.UnitType[] all = [.. TidebreakWars.Rules.Catalogue.Standard.All];
        for (int n = 0; n < rounds; n++)
        {
            CoatPictures.Paint(new Color(0.9f, n % 9 * 0.1f, 0.1f), false, all);
            for (int k = dice.Next(1, n % 4 == 0 ? 60 : 12); k > 0; k--)
            {
                await Frames(1);
                for (int look = 0; look < 6; look++) _ = Look.Portrait(all[dice.Next(all.Length)])?.GetWidth();
                GC.Collect(k % 3, GCCollectionMode.Forced, k % 2 == 0);
            }
            if (n % 3 == 0) CoatPictures.Leave();
        }
        await Until(() => Beside.Busy == 0, 600);
        CoatPictures.Leave();
        Check("the pictures take another colour again and again", Beside.Busy == 0);
    }

    private async Task CheckStarts()
    {
        await CheckCoats();
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--coats="))) return;
        SampleRecord.Use();
        SampleSaves.Use(0);
        CheckCounted();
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

    /// <summary>What the menu gives to somebody who changes nothing is the match in which the countries are counted: all rules, the sides, and start places out of the same list.</summary>
    private void CheckCounted()
    {
        MatchChoice.SetBases(true);
        MatchChoice.SetUsualRules();
        var wrong = new List<string>();
        int seen = 0;
        foreach (string map in UsualSeats.Pairs.Keys.Append("Wadden Sea").Append("Nile Delta").Append("White Sea")) // no text
        {
            MatchChoice.SetMap(map);
            foreach (string teams in new[] { "1v1", "2v2" }) // no text
            {
                if (teams == "1v1") MatchChoice.Arrange(1); else MatchChoice.Arrange(0, 1, 1); // no text
                foreach (BotLevel level in new[] { BotLevel.Easy, BotLevel.Medium, BotLevel.Hard, BotLevel.Admiral })
                {
                    MatchChoice.SetLevel(level);
                    MatchSetup[] game = [.. Enumerable.Range(1, 40).Select(n => MatchChoice.Setup((ulong)n))], tool = [.. Enumerable.Range(1, 40).Select(n => UsualMatch.Counted(MatchSetup.Teams((ulong)n, map, teams, level)))];
                    // The first beginner's match is easier on purpose, and only while nothing is won: Newcomer.Ease.
                    if (map == MatchChoice.FirstMap && level == BotLevel.Easy && teams == "1v1") game = [.. game.Where(m => !m.MapKnown)]; // no text
                    seen += game.Length;
                    // Which side has which end is a matter of dice in the game, and the tool changes the countries instead.
                    string Places(MatchSetup m) => string.Join(" - ", m.Players.GroupBy(p => p.Side).Select(side => string.Join(" ", side.Select(p => p.Start?.ToString() ?? "?").Order())).Order());
                    string[] played = [.. game.Select(UsualMatch.Said).Distinct()], counted = [.. tool.Select(UsualMatch.Said).Distinct()], from = [.. game.Select(Places).Distinct().Order()], to = [.. tool.Select(Places).Distinct().Order()];
                    if (game.Length == 0) continue;
                    if (!played.SequenceEqual(counted)) wrong.Add($"{map} {teams} {level}: {string.Join(" / ", played)} and not {string.Join(" / ", counted)}");
                    if (!from.SequenceEqual(to)) wrong.Add($"{map} {teams} {level}: places {string.Join(", ", from)} and not {string.Join(", ", to)}");
                    if (game.Any(m => m.Players.Skip(1).Any(p => p.Computer != level))) wrong.Add($"{map} {teams}: a computer is not {level}");
                }
            }
        }
        Check("the usual match of the menu is the one in which the countries are counted", seen > 3000 && wrong.Count == 0, $"{seen} {string.Join("\n", wrong.Take(4))}");
    }
}
