using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Corn and hay that burn: LandFire.cs.
public sealed partial class Battle
{
    private LandFire? _fieldFire;

    internal void LightField(Vector3 at) => (_fieldFire ??= new LandFire(_terrain.Land.Worked, _terrain.Land)).Light(at, _clock, RainNow);
    private float RainNow => _weather?.Now is { Kind: WeatherKind.Rain } now ? now.Strength : 0;

    private void DrawFieldFire(float delta)
    {
        if (_fieldFire is { Count: > 0 } fire) fire.Draw(_clock, delta, WaterLevel, RainNow, new Vector3(1, 0, 0.4f), _effects, Scars, _terrain.Trails);
    }
}
