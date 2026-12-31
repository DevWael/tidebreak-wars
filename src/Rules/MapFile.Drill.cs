namespace TidebreakWars.Rules;

// Ground that a tool or a test has made for itself, such as that of the drills (docs/drills.md). No player can choose it, and in the game there is none.
public static partial class MapFile
{
    private static readonly Dictionary<string, (MapPlan Plan, int Wide, int High, short[] Ground, byte[] Kind)> _laid = [];

    /// <summary>From now on there is a map with the title of this plan.</summary>
    internal static void Lay(MapPlan plan, int wide, int high, short[] ground, byte[] kind) { lock (_door) _laid[plan.Title] = (Checked(plan with { Id = plan.Title }), wide, high, ground, kind); }

    private static (MapPlan Plan, int Wide, int High, short[] Ground, byte[] Kind)? Laid(string title) { lock (_door) return _laid.TryGetValue(title, out var land) ? land : null; }
}
