using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=cleanup: the clean-up of C# runs all the time while pages and matches come and go. What the game hands to the engine and does not hold is
// lost in the middle of a call then, and the program ends or prints "Handle is not initialized". src/Holder keeps it from happening: see docs/hunt.md.
public partial class SelfTest
{
    /// <summary>--hard: the clean-up never rests. Short tests of one kind of call find more so, and the game hardly gets on.</summary>
    private static readonly bool Hard = OS.GetCmdlineUserArgs().Contains("--hard");

    private static readonly Lock Broom = new();

    // The whole game stands still while the clean-up is at work. Two who sweep without a rest took turns, and left three hundredths of a processor to the
    // game: this part needed four minutes instead of one and a half, or did not end. So the game has as long afterwards as the clean-up took.
    private static void Sweep()
    {
        GC.KeepAlive(new byte[2000]);
        if (Hard) { GC.Collect(0); Thread.Yield(); return; }
        lock (Broom)
        {
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            GC.Collect(0);
            long until = 2 * System.Diagnostics.Stopwatch.GetTimestamp() - from;
            while (System.Diagnostics.Stopwatch.GetTimestamp() < until) Thread.SpinWait(20);
        }
    }

    private async Task CheckCleanUp()
    {
        if (OS.GetCmdlineUserArgs().FirstOrDefault(o => o.StartsWith("--whole=")) is { } whole) { await PlayWhole(int.Parse(whole[8..])); return; }
        int seconds = int.Parse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--seconds="))?[10..] ?? "60"), shown = 0, matches = 0;
        bool ends = false;
        CheckStillNames();
        Task[] sweepers = [.. Enumerable.Range(0, 2).Select(_ => Task.Run(() => { while (!Volatile.Read(ref ends)) Sweep(); }))];
        RenderingServer.RenderLoopEnabled = false;
        ulong stop = Time.GetTicksMsec() + (ulong)seconds * 1000;
        string map = MatchChoice.Plan.Title;
        // --again=rules,help: only these pages, again and again. A page that loads the same picture each time it opens, and lets it go in between, shows it so.
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--again=")) is { } again)
        {
            while (Time.GetTicksMsec() < stop) foreach (string page in again[8..].Split(',')) await Show(page, 2);
            Volatile.Write(ref ends, true);
            await Task.WhenAll(sweepers);
            RenderingServer.RenderLoopEnabled = true;
            Check($"{again[8..]} came and went {shown} times under a clean-up without a pause", shown > 10);
            return;
        }
        for (int round = 0; Time.GetTicksMsec() < stop; round++)
        {
            // The set-up paints its map again with each step of the sea.
            foreach (MapPlan plan in MatchChoice.Maps.Skip(round * 5 % MatchChoice.Maps.Length).Take(5)) { MatchChoice.SetMap(plan.Title); await Show("start", 40); }
            foreach (string page in Pages.Skip(round * 8 % Pages.Length).Take(8)) await Show(page, 4);
            if (Time.GetTicksMsec() > stop) break;
            Battle battle = main.StartMatch(MatchSetup.Teams(Seed + (ulong)round, MatchChoice.Maps[round % MatchChoice.Maps.Length].Title, "1v1", BotLevel.Hard, false));
            await Until(() => !Find<LoadingScreen>(main).Any() && Running() != null, 3000);
            battle.SkipTo(5 * 60 * Tide.TicksPerSecond);
            await Frames(120);
            matches++;
            main.ShowHome();
            await Frames(3);
        }
        // --lists: many small things of the engine come and go, and the clean-up moves them about. The engine on the disk of a developer dies of it; players
        // have its library with a repair: src/Holder/Library.cs and docs/hunt.md tell how to try it.
        if (OS.GetCmdlineUserArgs().Contains("--lists"))
        {
            long made = 0;
            var kept = new object[4096];
            for (ulong until = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < until; made++)
            {
                object one = (made % 3) switch { 0 => new Godot.Collections.Array(), 1 => new Godot.Collections.Dictionary(), _ => new StringName($"n{made % 50_000}") }; // no text
                if (made % 7 == 0) kept[made / 7 % kept.Length] = one; // some stay a while, so that there are holes to close
                if (made % 20_000 == 0) { GC.Collect(1, GCCollectionMode.Forced, true, true); await Frames(1); }
            }
            Check($"{made} lists, tables and names came and went", made > 10_000);
            GC.KeepAlive(kept);
        }
        // The library of the engine makes an empty list in this call when it gets none, and does not hold it. The armoury asks many times in each picture.
        int asked = 0;
        for (ulong until = Time.GetTicksMsec() + (ulong)Math.Min(10, seconds / 6) * 1000; Time.GetTicksMsec() < until; asked++)
        {
            ResourceLoader.LoadThreadedGetStatus("res://icon.svg");
            if (asked % 5000 == 0) await Frames(1);
        }
        Check($"{asked} times a file was asked for", asked > 1000);
        // The same soldiers go and come again, as when one match follows another. Nothing of them may be left to the clean-up: the engine stumbles over it.
        string[] men = [.. UnitModels.AllFiles.Where(f => f.EndsWith(".glb") && Cast.ModelIn(f) != null).Take(60)];
        int came = 0;
        for (ulong until = Time.GetTicksMsec() + (ulong)Math.Min(20, seconds / 3) * 1000; Time.GetTicksMsec() < until; came++)
        {
            UnitModels.LoadLevels(men[came % men.Length]);
            if (came % 3 == 2) Ahead.KeepOnly([]);
            if (came % 20 == 0) await Frames(1);
        }
        Check($"{came} times the shapes of a unit came and went", came > 20);
        Volatile.Write(ref ends, true);
        await Task.WhenAll(sweepers);
        RenderingServer.RenderLoopEnabled = true;
        MatchChoice.SetMap(map);
        Check($"{shown} pages and {matches} matches came and went under a clean-up without a pause", shown > 10);

        async Task Show(string page, int frames) { if (Time.GetTicksMsec() > stop) return; main.Preview(page); await Frames(frames); shown++; }
    }

    /// <summary>--whole=3: whole matches of two computers, drawn, one after the other, and somebody who looks around in them. With --sweep, or with the clean-up as it comes: then it says how often a player would meet a fault.</summary>
    private async Task PlayWhole(int matches)
    {
        double minutes = 0;
        for (int n = 0; n < matches; n++)
        {
            string map = MatchChoice.Maps[n % MatchChoice.Maps.Length].Title;
            Battle battle = main.StartMatch(MatchSetup.Teams(Seed + (ulong)n, map, "1v1", BotLevel.Hard, false));
            await Until(() => !Find<LoadingScreen>(main).Any(), 3000);
            while (battle.Speed < 16) await Tap(Key.Period);
            for (int look = 0; battle.Match.Winner < 0 && battle.Match.World.Tick < 60 * 60 * Tide.TicksPerSecond; look++)
            {
                // To a unit somewhere, near and far.
                World world = battle.Match.World;
                int[] alive = [.. Enumerable.Range(0, Math.Min(world.Count, battle.Now.Count)).Where(i => battle.Now.Alive[i])];
                if (alive.Length > 0) battle.LookAt(Flat(battle.Now.Place[alive[look * 37 % alive.Length]]));
                await Frames(60);
            }
            minutes += battle.Match.World.Tick / 1200.0;
            GD.Print($"     match {n + 1} on {map}: {battle.Match.World.Tick / 1200.0:F1} minutes, side {battle.Match.Winner} wins, {minutes:F0} minutes in all, after {Time.GetTicksMsec() / 60_000.0:F0} minutes, {GC.CollectionCount(0)} clean-ups, {GC.CollectionCount(2)} of all");
            await Until(() => main.HasScreen, 600);
            await Frames(60);
            main.ShowHome();
            await Frames(10);
        }
        Check($"{matches} whole matches, {minutes:F0} minutes, were drawn to their end", minutes > 0);
    }

    /// <summary>With --sweep, for any part.</summary>
    private static void SweepAlways()
    {
        for (int n = 0; n < 2; n++) Beside.Slowly("sweeper", () => { while (!Beside.Ends) Sweep(); }); // no text
    }
}
