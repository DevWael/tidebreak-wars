using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=cleanup: the clean-up of C# runs all the time while pages and matches come and go. What the game hands to the engine and does not hold is
// lost in the middle of a call then, and the program ends or prints "Handle is not initialized". Without this it happens once in many hours. See Handed.cs.
public partial class SelfTest
{
    private async Task CheckCleanUp()
    {
        int seconds = int.Parse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--seconds="))?[10..] ?? "60"), shown = 0, matches = 0;
        bool ends = false;
        Task[] sweepers = [.. Enumerable.Range(0, 2).Select(_ => Task.Run(() => { while (!Volatile.Read(ref ends)) { GC.KeepAlive(new byte[2000]); GC.Collect(0); Thread.Yield(); } }))];
        RenderingServer.RenderLoopEnabled = false;
        ulong stop = Time.GetTicksMsec() + (ulong)seconds * 1000;
        string map = MatchChoice.Plan.Title;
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
        Volatile.Write(ref ends, true);
        await Task.WhenAll(sweepers);
        RenderingServer.RenderLoopEnabled = true;
        MatchChoice.SetMap(map);
        Check($"{shown} pages and {matches} matches came and went under a clean-up without a pause", shown > 10);

        async Task Show(string page, int frames) { if (Time.GetTicksMsec() > stop) return; main.Preview(page); await Frames(frames); shown++; }
    }
}
