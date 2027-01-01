using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The people of the land, their boats and animals: LifeView.cs. Only for the eye.
public partial class Battle
{
    private LifeView? _life;
    /// <summary>Who lives on this map, or null on a practice map and in a bare picture.</summary>
    public LifeView? Life => _life;
    /// <summary>The marks on sand and sea, for the wakes of the boats.</summary>
    internal Trails Trails => _terrain.Trails;
    /// <summary>Where the lighthouses of this match stand.</summary>
    internal IEnumerable<Vector3> Lighthouses => Places.Where(p => p.Kind == TidebreakWars.Rules.LandmarkKind.Lighthouse).Select(p => GroundOf(p.Cell));

    private void SetUpLife()
    {
        if (!LifeView.Lives(Map)) return;
        AddChild(_life = new LifeView(this, _terrain.Land, _effects));
        _buildings.Gates = _life.NeedsGate;
        _life.Dimmed += (place, dark) => _terrain.Scenery?.Dim(place, dark);
        // A bell, once and softly, and only for who looks at the village: it is no message.
        _life.Alarmed += place => { if (!Filmed && new Vector2(place.X - _focus.X, place.Z - _focus.Z).Length() < _zoom) _sounds.PlayAt("bell", place, rest: 40); };
    }

    private void DrawLife(float tick, float level)
    {
        bool wet = _weather.Now is { Strength: > 0.45f, Kind: not (WeatherKind.Clear or WeatherKind.Fog) };
        _life?.Show(new LifeView.Moment(Now, tick / Tide.TicksPerSecond + _began, level, _night?.Dark ?? 0, wet, _zoom, _focus));
    }
}
