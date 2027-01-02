using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// When the files of the models have come from the disk, there is still work with them: levels of detail, the parts of upgrades, the moves of soldiers, and what of
/// a model breaks. The last asks the graphics card for its lists, and it answers only when it has drawn everything before. All of that was done between START and
/// the first picture. Now the menu does it, a little with each picture, for those who will probably play. What it had no time for is done as before.
/// </summary>
public static partial class Ahead
{
    private const double MostOfAPicture = 3; // ms
    /// <summary>Everything that the menu makes between its pictures is there. Some of it takes longer than a picture, so what moves in the menu waits for this: see HomeFilm.</summary>
    public static bool Ready { get; private set; }
    /// <summary>Development only: what the menu made last. See Firsts.</summary>
    internal static string Doing { get; private set; } = "";
    private static Queue<(string File, Action Make, bool Long)>? _shapes; // the long ones, which ask the graphics card, last
    private static string _players = "";
    private static Texture2D? _picture; // held until the match begins

    /// <summary>For whom the models are asked. When he takes another country, its models come too.</summary>
    private static string PlayersNow() => $"{MatchChoice.Country} {string.Join(' ', MatchChoice.Seats.Where(s => s.Level != null).Select(s => s.Country))}";

    /// <returns>Whether there is more.</returns>
    private static bool MakeMore(bool rests)
    {
        _shapes ??= new Queue<(string, Action, bool)>(Work().OrderBy(w => w.Item3));
        for (long began = System.Diagnostics.Stopwatch.GetTimestamp(); _shapes.TryPeek(out var one) && System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds < MostOfAPicture;)
        {
            if (one.File != "" && !Has([one.File]) || one.Long && !rests) return true; // still on its way, or the player is at work
            _shapes.Dequeue();
            Doing = one.File != "" ? one.File : $"the last things, {_shapes.Count} left"; // no text
            try { one.Make(); }
            catch (Exception problem) { GD.PushWarning($"{one.File} could not be made ahead: {problem.Message}"); } // no text; the match will say what is wrong
        }
        return _shapes.Count > 0;

        static IEnumerable<(string, Action, bool)> Work()
        {
            HashSet<string> expected = Cast.Expected(Catalogue.Standard);
            foreach (UnitType type in Catalogue.Standard.All.Where(t => expected.Contains(t.Model)).DistinctBy(t => t.Model))
            {
                string file = $"res://assets/{(type.IsBuilding ? "buildings" : "units")}/{type.Model}.glb"; // no text
                if (!_asked.Contains(file) && !_kept.ContainsKey(file)) continue; // a giant, or it has no model of its own
                yield return (file, () => UnitModels.LoadLevels(file), false);
                if (Battle.Breaks(type)) yield return (file, () => Breakage.Read(type.Model, UnitModels.LoadLevels(file), Battle.MannerOf(type).Triangles), true);
                if (type.IsBuilding) yield return (file, () => RiseModel.Read(type.Model, UnitModels.LoadLevels(file)), true);
            }
            // The loading screen: it is the answer to START, so it comes at once.
            yield return ("", () => _picture = GD.Load<Texture2D>(LoadingScreen.Picture), false);
            foreach (string id in _players.Split(' ').Where(p => p != MatchChoice.Any).Distinct()) yield return ("", () => FaceArt.Of(id)?.Ask(), false);
            foreach (string loop in Sounds.LoopNames) yield return ("", () => Sounds.Load(loop), false);
            foreach ((string file, Action make) in Posts.Work) yield return (file, make, false);
            foreach (string style in UnitModels.Styles.Append("crew")) yield return ("", () => SoldierMoves.Of(style), false);
            yield return ("", UpgradeModels.Prepare, true);
            yield return ("", Companions.Prepare, true);
        }
    }
}
