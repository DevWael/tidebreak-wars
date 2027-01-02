using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What units do to plants: the wind under helicopters, and bushes and grass under wheels. For the eye only. See docs/nature.md.
public partial class Battle
{
    private readonly List<(float Far, Vector4 Rotor)> _rotors = [];
    private bool _washed = true; // the wind of the last battle has to go

    private int _asks;

    private void DrawNature()
    {
        _rotors.Clear();
        Vector3 eye = Camera.GlobalPosition;
        Undergrowth? grass = _terrain.Undergrowth;
        grass?.Begin(_focus, _zoom);
        bool near = grass is { Shows: true };
        // Nobody drives farther than half of his own width in three quick pictures, so each asks every third one what stands in his way.
        int turns = Speed <= 1 && GetProcessDeltaTime() < 0.02 ? 3 : 1;
        _asks++;
        for (int i = 0; i < Now.Count; i++)
        {
            UnitType type = Match.World.Types[Now.Type[i]];
            if (Now.Kind[i] == Mover.Fixed) { if (near && (Now.Alive[i] || Now.Remembered[i])) grass!.Press(Now.Place[i], 0.72f * Math.Max(type.Wide, type.Deep) * Map.CellSize / 1000f, true); continue; }
            if (!Now.Alive[i]) continue;
            if (Now.Kind[i] == Mover.Air)
            {
                if (type.Jet || Now.Sits[i] > 0.6f) continue;
                Vector3 place = PlaceOf(i);
                float above = place.Y - Math.Max(_terrain.Land.HeightAt(place.X, place.Z), WaterLevel), size = UnitModels.CircleOf(type);
                float force = Mathf.Clamp(size / 7, 0.12f, 1) * Mathf.Clamp(1.5f - above / 45, 0, 1);
                if (force > 0.05f) _rotors.Add((eye.DistanceSquaredTo(place) / (force * force), new Vector4(place.X, place.Z, force, 7 + 2.4f * size)));
                continue;
            }
            if (Now.Kind[i] is Mover.Ship || Now.Within[i] >= 0 || Now.IsInside(i)) continue;
            if (Hovers(type)) { Vector3 place = PlaceOf(i); float air = 0.30f + 0.45f * _units.SkirtOf(i); _rotors.Add((eye.DistanceSquaredTo(place) / (air * air), new Vector4(place.X, place.Z, air, 4 + 1.3f * UnitModels.CircleOf(type)))); }
            if (near) grass!.Press(PlaceOf(i), Now.Kind[i] == Mover.Foot ? 1.8f : UnitModels.CircleOf(type) * 0.8f, false);
            if ((i + _asks) % turns == 0 && Now.Moving[i] && Now.Kind[i] != Mover.Foot && Now.Crosses[i] != Crossing.Leap) _terrain.Scenery?.DriveOver(PlaceOf(i), UnitModels.CircleOf(type) * 0.45f);
        }
        grass?.End();
        bool storm = _weather.Now.Kind is not (WeatherKind.Clear or WeatherKind.Fog) && _weather.Now.Strength > 0.3f;
        _terrain.Scenery?.Blow(_focus, _zoom, storm ? _weather.Now.Strength : 0, storm ? _weather.Way : Effects.Wind.Normalized(), (float)(GetProcessDeltaTime() * Math.Min(Speed, 1)), _effects);
        if (_rotors.Count == 0 && !_washed) return;
        _rotors.Sort((a, b) => a.Far.CompareTo(b.Far));
        Vector4 At(int n) => n < _rotors.Count ? _rotors[n].Rotor : Vector4.Zero;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("rotors"), new Projection(At(0), At(1), At(2), At(3)));
        _washed = _rotors.Count > 0;
    }
}
