using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The walking island in a film: no camera stands in its rock or looks through it, and its great moments are seen whole and from low over the sea.
public sealed partial class Take
{
    private readonly List<(Vector3 Belly, Vector2 Ahead)?> _isleAt = [];

    private void NoteIsle(Snapshot now, Map map, int step)
    {
        if (now.Isle is not { } isle) return;
        while (_isleAt.Count < step) _isleAt.Add(_isleAt.Count > 0 ? _isleAt[^1] : null);
        float high = IsleView.FloorAt(Landscape.Of(map), isle.Place.X, isle.Place.Y) + (isle.FellAt > 0 ? 0 : IslePlan.Stands / 1000f * isle.LiftAt(now.Tick));
        _isleAt.Add((new Vector3(isle.Place.X, high, isle.Place.Y), isle.Face.Normalized()));
    }

    /// <summary>The middle of its belly at a tick, or null in every other match.</summary>
    public Vector3? IsleAt(double tick) => _isleAt.Count == 0 ? null : _isleAt[(int)Math.Clamp(StepOf(tick), 0, _isleAt.Count - 1)]?.Belly;

    /// <summary>Whether a place is in its rock, its village or under it.</summary>
    /// <param name="room">So far from it a camera has to be, in m.</param>
    public bool InIsle(Vector3 place, double tick, float room = 0)
    {
        if (_isleAt.Count == 0 || _isleAt[(int)Math.Clamp(StepOf(tick), 0, _isleAt.Count - 1)] is not { } isle) return false;
        float x = place.X - isle.Belly.X, z = place.Z - isle.Belly.Z, high = place.Y - isle.Belly.Y;
        float side = x * isle.Ahead.Y - z * isle.Ahead.X, ahead = x * isle.Ahead.X + z * isle.Ahead.Y;
        float Oval(float wide, float deep, float from) => new Vector2(side / (wide + room), (ahead - from) / (deep + room)).Length();
        if (high < IslePlan.Deck / 1000f + 1.5f + room * 0.3f) return Oval(IslePlan.Wide / 1000f, IslePlan.Long / 1000f, 0) < 1;
        return high < 70 && Oval(IslePlan.PeakWide / 1000f, IslePlan.PeakLong / 1000f, IslePlan.PeakAhead / 1000f) < 1 - high / 160;
    }

    /// <summary>Whether it stands between a camera and what it looks at.</summary>
    public bool IsBehindIsle(Vector3 eye, Vector3 place, double tick)
    {
        if (_isleAt.Count == 0) return false;
        for (int n = 1; n < 12; n++) if (InIsle(eye.Lerp(place, n / 12.5f), tick)) return true;
        return false;
    }
}

public sealed partial class FilmDirector
{
    private bool _isle; // the scene is about it

    private IEnumerable<Try> Isle(double from, bool falls)
    {
        Vector3 Look(double tick) => (take.IsleAt(tick) ?? take.IsleAt(from) ?? take.Middle) + Vector3.Up * 26;
        return Around(falls ? ShotKind.Away : ShotKind.Rise, Look, Look, 96, t => (Look(t), 62), [4, 7, 12], [250, 300, 360], 1, falls ? 1.12f : 0.94f, (46, 43), 9, 1.2f, null, rises: falls ? 3 : 0);
    }
}
