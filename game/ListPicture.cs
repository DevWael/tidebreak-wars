using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The coasts of a list of matches as small pictures. They are painted beside the drawing, and a row shows a chart until its picture is there.</summary>
internal static class ListPicture
{
    private static readonly Dictionary<string, Texture2D> _made = [];
    private static readonly Dictionary<string, Task<Image>> _painted = [];
    private static ulong _last;
    /// <summary>Some are still being painted.</summary>
    public static bool AtWork => _painted.Count > 0;

    /// <summary>Call it from the drawing. Nothing while it is being painted, and for a map that this version does not know.</summary>
    public static Texture2D? Of(string map)
    {
        if (_made.TryGetValue(map, out Texture2D? known)) return known;
        if (!_painted.TryGetValue(map, out Task<Image>? work))
        {
            if (MapFile.All.FirstOrDefault(m => m.Title == map) is { } plan) _painted[map] = Beside.Run(() => MapCard.Paint(plan.Id, 1.2f));
            return null;
        }
        // One in each picture of the game: many at once would be felt.
        if (!work.IsCompletedSuccessfully || _last == Engine.GetProcessFrames()) return null;
        _last = Engine.GetProcessFrames();
        _painted.Remove(map);
        return _made[map] = Handed.Texture(work.Result);
    }
}
