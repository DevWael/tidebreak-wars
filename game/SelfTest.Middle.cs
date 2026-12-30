using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// With --only=rebuild: the main building of a beaten computer takes its base with it, before the eyes of whoever brought it down.
public partial class SelfTest
{
    private async Task CheckCollapse()
    {
        // Where the sea stands at first: only in the usual match, and quick or standing seas begin as always.
        MatchChoice.SetBases(true);
        SeaSpeed was = MatchChoice.Sea;
        MatchChoice.SetSea(SeaSpeed.Slow);
        bool usual = MatchChoice.Setup(5).SeaFrom is UsualMatch.SeaAtFirst or UsualMatch.SeaAtFirstForTwo;
        MatchChoice.SetSea(SeaSpeed.Normal);
        Check("the usual sea is out as the armies are ready, and the others begin at low water", usual && MatchChoice.Setup(5).SeaFrom == 0);
        MatchChoice.SetSea(was);

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed, null, BotLevel.Medium).With("france", "russia") with { MapKnown = true });
        await Frames(6);
        battle.SkipTo(9 * 60 * Tide.TicksPerSecond);
        World world = battle.Match.World;
        var remove = typeof(World).GetMethod("Remove", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        int heart = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).Role == Role.Command);
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Team[i] == 1 && !world.TypeOf(i).IsBuilding) remove.Invoke(world, [i, EventKind.Sold, -1]);
        int home = world.Map.Home(1, Mover.Land), tank = battle.Match.Own(0, Role.Tank);
        for (int n = 0; n < 14; n++) world.Add(tank, 0, home + 34 + n % 7 * 5 + (24 + n / 7 * 6) * world.Map.Width);
        battle.LookAt(Flat(battle.PlaceOf(heart)));
        await Frames(30);
        int before = Left();
        remove.Invoke(world, [heart, EventKind.Destroyed, -1]);
        await Until(() => battle.Match.IsCollapsing(1), 200);
        for (int n = 1; n <= 5; n++) { await Frames(20); Shoot($"collapse-{n}"); }
        await Until(() => battle.Match.Winner >= 0, 400);
        Check("the last main building of a beaten computer takes its base with it, and the match is won", before > 5 && battle.Match.Winner == 0 && Left() <= 1, $"{before} {Left()} {battle.Match.Winner}");

        int Left() => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i) is { IsBuilding: true, IsOfPlace: false });
    }
}
