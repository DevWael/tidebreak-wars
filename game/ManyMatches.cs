using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: many matches one after another in one program, and how much memory is left after each. docs/breaker.md
///   --many-matches=20 [--ticks=2400] [--maps=2]      each is loaded as by START, played for so many ticks at once, looked at for some pictures, and left as from the pause
/// </summary>
internal sealed partial class ManyMatches(Main main, int count) : Node
{
    private static int Number(string name, int usual) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..].ToInt() ?? usual;

    public override async void _Ready()
    {
        Main.InsteadOfQuit = () => { };
        int ticks = Number("ticks", 2400), maps = Number("maps", 2);
        string[] all = ["Storm Coast", "Great Delta", "Coral Isles"]; // no text
        await Frames(20);
        Tell(0);
        for (int n = 1; n <= count; n++)
        {
            main.LoadMatch(MatchSetup.Teams((ulong)n, all[n % maps], "2v2", BotLevel.Hard, true, MatchMode.Bases).With("egypt", "france", "russia", "usa") with { Boons = true, Giants = true, Landmarks = true });
            await Until(() => !main.Loads && main.Running != null);
            main.Running!.SkipTo(ticks);
            await Frames(60);
            main.ShowHome();
            await Frames(30);
            Tell(n);
        }
        GD.Print("MANY MATCHES END"); // no text
        Main.InsteadOfQuit = null;
        Beside.Quit(GetTree());
    }

    private static void Tell(int match)
    {
        for (int n = 0; n < 3; n++) { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); }
        double Of(Performance.Monitor what) => Performance.GetMonitor(what);
        using var own = System.Diagnostics.Process.GetCurrentProcess();
        GD.Print($"after {match}: {GC.GetTotalMemory(true) / 1048576.0:F0} MB of C#, {Of(Performance.Monitor.MemoryStatic) / 1048576:F0} MB of the engine, {own.WorkingSet64 / 1048576} MB in all, {Of(Performance.Monitor.ObjectCount)} objects, {Of(Performance.Monitor.ObjectResourceCount)} resources, {Of(Performance.Monitor.ObjectNodeCount)} nodes, {Of(Performance.Monitor.ObjectOrphanNodeCount)} orphans"); // no text
    }

    private async Task Until(Func<bool> true_) { while (!true_()) { OS.DelayMsec(3); await Frames(1); } }
    private async Task Frames(int count) { for (int n = 0; n < count; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
}
