using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=hurry: somebody in a hurry. He begins a match, leaves it at any picture, begins another one at once, saves, loads and presses Esc, also while
// something loads. No error may come, there is never more than one battle, and at the end the first screen stands. --seconds=300 for longer, --from=7 for others.
public partial class SelfTest
{
    private async Task CheckHurry()
    {
        int Number(string name, int usual) => int.Parse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? $"{usual}");
        int seconds = Number("seconds", 60), begun = 0, saved = 0, loaded = 0, kinds = 0, weighed = 0;
        var dice = new Random(Number("from", 1));
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        List<string> told = [];
        string wrong = "";
        void Tell(string what) { told.Add($"{Time.GetTicksMsec() / 1000.0:F1} {what}"); if (told.Count > 40) told.RemoveAt(0); }
        Battle[] Battles() => [.. main.GetChildren().OfType<Battle>().Where(b => !b.IsQueuedForDeletion())];
        for (ulong until = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < until && wrong == "";)
        {
            string[] own = [.. Nation.All.Select(n => n.Id)];
            string mine = own[dice.Next(own.Length)], theirs = own[dice.Next(own.Length)];
            string map = MatchChoice.Maps[dice.Next(MatchChoice.Maps.Length)].Title;
            int kind = dice.Next(6);
            MatchSetup setup = kind switch
            {
                0 or 1 => MatchSetup.AgainstIsle((ulong)dice.Next(1, 9999), NewCoast.SkerryBay.Title, BotLevel.Hard, dice.Next(2) == 0 ? [null] : [null, BotLevel.Medium]),
                2 => MatchSetup.Bases((ulong)dice.Next(1, 9999)).With(mine, theirs) with { Map = map, Survival = true },
                3 => MissionPlan.All[dice.Next(MissionPlan.All.Count())].Setup(BotLevel.Easy),
                _ => MatchSetup.Bases((ulong)dice.Next(1, 9999)).With(mine, theirs) with { Map = map, Landmarks = true, Giants = true, Boons = true, Wild = true },
            };
            kinds |= 1 << kind;
            if (dice.Next(2) == 0) { main.ChooseForTest(map); await Frames(dice.Next(20)); } // the menu begins to prepare another one
            if (dice.Next(3) == 0) { main.ShowStart(); await Frames(dice.Next(6)); }
            Tell($"begins {(setup.Mission ?? (setup.Isle ? "the island" : setup.Survival ? "survival" : "a match"))} on {setup.Map}");
            main.LoadMatch(setup);
            begun++;
            for (int n = dice.Next(4); n > 0; n--) { await Frames(dice.Next(8)); await Tap(dice.Next(2) == 0 ? Key.Escape : Key.Enter); }
            if (!await Stands()) break;
            for (int n = dice.Next(5); n > 0 && Battles() is [{ } battle]; n--)
            {
                await Frames(dice.Next(12));
                switch (dice.Next(7))
                {
                    case 0: Tell("saves"); await Tap(Key.F5); saved++; break;
                    case 1: Tell("loads"); await Tap(Key.F9); loaded++; await Frames(dice.Next(30)); break;
                    case 2: Tell("goes on"); if (!main.HasScreen) battle.SkipTo(battle.Match.World.Tick + dice.Next(200, 5200)); await Frames(dice.Next(40)); break;
                    case 3: await Tap(Key.Escape); break;
                    case 4: Tell("a picture"); await Tap(Key.F12); break;
                    default: await Frames(dice.Next(60)); break;
                }
                if (!await Stands()) break;
            }
            if (dice.Next(4) == 0) continue; // the next one begins out of this one, as with "Play again"
            Tell("goes to the menu");
            await Until(() => !main.Loads, 3000);
            main.ShowHome();
            await Frames(dice.Next(10));
            if (begun / 10 > weighed) { weighed = begun / 10; await Weigh(); }
        }
        if (wrong == "") await Stands();
        main.ShowHome();
        await Replays.Written;
        await Frames(10);
        Check($"{begun} matches begun in a hurry, {saved} times saved and {loaded} times loaded, and all is well", wrong == "" && Battles().Length == 0 && Find<HomeScreen>(main).Any(), $"{wrong}\n     {string.Join("\n     ", told)}");
        if (_errors.Seen.Length > 0) GD.Print("     " + string.Join("\n     ", told));

        // What is still there in the menu, so that one sees when something grows with every match.
        async Task Weigh()
        {
            await Frames(20);
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long Of(Performance.Monitor what) => (long)Performance.GetMonitor(what);
            GD.Print($"     after {begun} matches: C# {GC.GetTotalMemory(false) >> 20} MB, engine {Of(Performance.Monitor.MemoryStatic) >> 20} MB, pictures and shapes {Of(Performance.Monitor.RenderVideoMemUsed) >> 20} MB, {Of(Performance.Monitor.ObjectCount)} objects, {Of(Performance.Monitor.ObjectNodeCount)} nodes, {Of(Performance.Monitor.ObjectOrphanNodeCount)} without a parent, {Of(Performance.Monitor.ObjectResourceCount)} resources, {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB in all");
        }

        async Task<bool> Stands()
        {
            for (ulong since = Time.GetTicksMsec(); main.Loads && Time.GetTicksMsec() - since < 90_000;) await Frames(1);
            if (main.Loads) wrong = "it loads for ever";
            else if (Battles().Length > 1) wrong = $"{Battles().Length} battles at once";
            else if (Find<LoadingScreen>(main).Any(s => !s.IsQueuedForDeletion())) wrong = "the loading screen stays";
            return wrong == "";
        }
    }
}
