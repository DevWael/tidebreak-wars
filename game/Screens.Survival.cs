using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Survival of several persons in one window: the break before a wave whose sides are shared out, a friend without a base, and what the others see of it.
public partial class Screens
{
    private async Task SharedWaves()
    {
        if (!Wants("shared")) return;
        Sides.Persons = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami", [2] = "Lena" }; // no text
        MatchSetup setup = MatchSetup.SurviveTogether(8, "Storm Coast", BotLevel.Medium, null, null, null).With("egypt", "france", "germany", "russia") with { Giants = true, Landmarks = true, Sea = SeaSpeed.Slow, MapKnown = true };
        int[] colours = [0, 2, 4, 1];
        _battle = main.StartMatch(setup with { Players = [.. setup.Players.Select((p, n) => p with { Colour = colours[n], Start = n < 3 ? n + 3 : null })] });
        Sides.Persons = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami", [2] = "Lena" }; // no text
        await Settle();
        Match match = _battle.Match;
        for (byte p = 0; p < 3; p++) match.StandIn(p, BotLevel.Hard);
        _battle.Paused = true;
        int wave = int.Parse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--wave="))?[7..] ?? "3"); // no text
        while (match.Winner < 0 && (match.Survival!.Wave < wave || match.Survival.Fights || match.Survival.Until - match.World.Tick > 40 * Tide.TicksPerSecond)) _battle.SkipTo(match.World.Tick + 20);
        for (byte p = 0; p < 3; p++) match.StandAside(p);
        Survival waves = match.Survival!;
        Array.Clear(waves.Taken);
        for (int g = 0; g < waves.Groups.Count - 1; g++) match.Give(new Command((byte)(g % 3), OrderKind.TakeSide, g, -1, [], Type: waves.Wave));
        if (waves.Groups.Count > 2) match.Give(new Command(2, OrderKind.TakeSide, 0, -1, [], Type: waves.Wave));
        match.Give(new Command(1, OrderKind.CallWave, 1, -1, []));
        await Shown();
        _battle.LookFrom(new Vector2(match.World.Map.CentreX(match.World.Map.Home(match.World.StartOf(0), Mover.Land)), match.World.Map.CentreY(match.World.Map.Home(match.World.StartOf(0), Mover.Land))) / 1000, 170, 0);
        await Mouse(960, 1060);
        await Save("shared-break");
        WaveGroup first = waves.Groups[0];
        _battle.LookFrom(new Vector2(match.World.Map.CentreX(first.From), match.World.Map.CentreY(first.From)) / 1000, 190, 0);
        await Save("shared-ground");
        match.Give(new Command(1, OrderKind.Sell, -1, -1, [.. Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && match.World.Player[i] == 1 && match.World.TypeOf(i).KeepsAlive).Select(match.World.IdOf)]));
        _battle.SkipTo(match.World.Tick + 5 * Tide.TicksPerSecond);
        await Shown();
        await Save("shared-down");

        async Task Shown() { _battle!.SkipTo(match.World.Tick + 2); _battle.Paused = false; await Frames(4); _battle.Paused = true; }
    }
}
