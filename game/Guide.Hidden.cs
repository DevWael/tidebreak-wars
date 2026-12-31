using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Two friends looked for an Easy enemy for 24 minutes on a large coast: docs/fourth-stranger.md. The sign that leads a beginner to the enemy base leads there too.
public sealed partial class Guide
{
    private const int LooksFor = 6 * 60 * Tide.TicksPerSecond;      // so long everybody looks for himself
    private readonly HashSet<int> _found = [];                      // whose home somebody of the own side has seen
    private Vector3? _hides;
    private double _lookedAt;

    /// <summary>The nearest home of an enemy that nobody has seen, on a coast with many start places and only against Easy computers.</summary>
    private Vector3? Hidden(Snapshot now)
    {
        if (now.Tick < LooksFor || now.Winner >= 0 || now.PlayerOut || Battle.Replay != null || Battle.Watching || now.Wave != null || now.Isle != null || now.Harbour != null || Battle.Match.Setup.Players is not { } players || !IsEasy) return _hides = null;
        if (Clock - _lookedAt < 0.5) return _hides;
        _lookedAt = Clock;
        World world = Battle.Match.World;
        Vector3[] ours = [.. Enumerable.Range(0, players.Length).Where(p => players[p].Side == Battle.Side).Select(HomeOf)]; // of all friends, so that all are led to the same one
        int[] left = [.. Enumerable.Range(0, players.Length).Where(p => players[p].Side != Battle.Side && !Battle.Match.Players[p].Out)];
        foreach (int p in left) if (now.Sees(HomeOf(p))) _found.Add(p);
        return _hides = left.Any(_found.Contains) ? null : left.Select(p => (Vector3?)HomeOf(p)).MinBy(at => ours.Sum(o => at!.Value.DistanceTo(o)));

        Vector3 HomeOf(int player) => Battle.GroundOf(world.Map.Home(world.StartOf(player), Mover.Land));
    }

    private bool? _easy;
    private bool IsEasy => _easy ??= Battle.Match.HasBases && MapFile.PlacesOf(Battle.Match.Setup.Map) > 2 && Battle.Match.Setup.Players.Where(p => p.Side != Battle.Side).All(p => p.Computer == BotLevel.Easy);
}
