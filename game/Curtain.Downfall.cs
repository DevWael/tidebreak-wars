using System.Reflection;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --curtain=FOLDER --downfall=0.4,1.2,2.6 has pictures of the last battle of a war, so many seconds after the main building of whoever
// leads the enemies has fallen; then --end-at=1,3,6 after the last building. --seed=7 is the war, --minutes=5 what is played before.
public sealed partial class Curtain
{
    private async Task TakeDownfall(string[] moments, string[] ends)
    {
        War war = CoastSample.After(-1, seed: (ulong)(Option("seed")?.ToInt() ?? 7));
        war.Choose(CoastSample.Best(war));
        Conquests.Set(war);
        Battle battle = main.StartMatch(Main.SetupOf(war));
        Match match = battle.Match;
        World world = match.World;
        int leader = match.Setup.Leader;
        match.StandIn(0, BotLevel.Hard);
        battle.SkipTo((int)((Option("minutes")?.ToFloat() ?? 5) * 60 * Tide.TicksPerSecond));
        int main_ = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == leader && world.TypeOf(i).Role == Role.Command), cell = world.CellOf(main_);
        // Those who bring it down stand before it.
        int[] free = [.. Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.Has(c) && !world.Map.IsBlocked(c) && !world.Map.IsClosed(Mover.Tank, c, world.Tick)).Where(c => Away(c) is > 13 and < 24 && world.Map.CentreY(c) > world.Map.CentreY(cell)).OrderBy(c => c % 7).Take(10)];
        foreach (int at in free) world.Add(match.Own(0, Role.Tank), 0, at);
        battle.SkipTo(world.Tick + 60);
        GD.Print($"at tick {world.Tick} after {_watch.Elapsed.TotalSeconds:F0} s, {free.Length} tanks");
        battle.LookFrom(new Vector2(world.Map.CentreX(cell), world.Map.CentreY(cell)) / 1000, 130, 0.3f);
        for (int n = 0; n < 40; n++) await Frame();
        MethodInfo destroy = typeof(World).GetMethod("Destroy", BindingFlags.Instance | BindingFlags.NonPublic)!; // no text
        await Save("fall-0000");
        battle.SkipTo(world.Tick);
        destroy.Invoke(world, [main_, EventKind.Destroyed, -1]);
        while (battle.Fell == null && match.Winner < 0) await Frame();
        foreach (string wanted in moments)
        {
            while (battle.Fell is { } fell && fell.For < wanted.ToFloat() - 0.11) await Frame();
            await Save($"fall-{wanted.PadLeft(4, '0')}");
        }
        battle.SkipTo(world.Tick);
        int[] rest = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == leader && world.TypeOf(i).KeepsAlive).OrderBy(i => world.TypeOf(i).Cost)];
        foreach (int i in rest) destroy.Invoke(world, [i, EventKind.Destroyed, -1]);
        typeof(Match).GetMethod("FindWinner", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(match, []); // in the same tick, as when they fall by themselves
        while (battle.Ending == null) await Frame();
        foreach (string wanted in ends)
        {
            while (battle.EndedFor < wanted.ToFloat() - 0.11) await Frame();
            GD.Print($"{wanted}: {battle.Ending}, {battle.Finality}");
            await Save($"last-{wanted.PadLeft(4, '0')}");
        }
        RenderingServer.RenderLoopEnabled = true; // the picture for the last page of the war
        for (int n = 0; n < 200 && WarPicture.Of(war.Seed) == null; n++) await Frame();
        WarPicture.Of(war.Seed)?.GetImage().SavePng($"{folder}/triumph.png");

        double Away(int c) => new Vector2(world.Map.CentreX(c) - world.Map.CentreX(cell), world.Map.CentreY(c) - world.Map.CentreY(cell)).Length() / 1000;
    }
}
