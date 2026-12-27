using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What ships do besides sailing and shooting: the light that a gun ship sends over the shore.
public partial class Battle
{
    /// <summary>Lights in the air. Both sides see them: whoever stands below knows at once that somebody aims at this place.</summary>
    private readonly List<(Vector3 From, Vector3 Place, double Born, float Burns, float Radius, bool Ours)> _flares = [];
    internal int Flares => _flares.Count;
    private const float FlareRises = 1.1f, FlareHigh = 24;

    private void ReactToFleet(Event happened)
    {
        World world = Match.World;
        int unit = happened.Unit;
        Vector3 place = new(happened.X / 1000f, 0, happened.Y / 1000f);
        place.Y = Math.Max(HeightAt(place.X, place.Z), WaterLevel);
        // A ship out of sight does not give itself away: then the light only appears.
        Vector3 from = Now.Alive[unit] ? Now.Place[unit] + Vector3.Up * 4 : place + Vector3.Up * FlareHigh;
        _flares.Add((from, place, _clock, (float)(happened.Other * TickLength), (world.TypeOf(unit).Ability?.Radius ?? 20_000) / 1000f, world.Team[unit] == Side));
        _sounds.PlayAt("flare", from);
    }

    private void DrawFlares(float level, float delta)
    {
        for (int n = _flares.Count - 1; n >= 0; n--)
        {
            (Vector3 from, Vector3 place, double born, float burns, float radius, bool ours) = _flares[n];
            float age = (float)(_clock - born);
            if (age > burns || age < 0) { _flares.RemoveAt(n); continue; }
            Vector3 high = place + Vector3.Up * FlareHigh;
            if (age < FlareRises)
            {
                float part = age / FlareRises;
                _effects.FlareRises(from.Lerp(high, part) + Vector3.Up * 14 * part * (1 - part) * 4, delta);
                continue;
            }
            // It hangs on its parachute, comes down slowly, sways a little, and fades at its end.
            float down = (age - FlareRises) / Math.Max(0.1f, burns - FlareRises);
            Vector3 lamp = high + new Vector3(Mathf.Sin(age * 0.8f) * 1.6f, -down * 12, Mathf.Cos(age * 0.6f) * 1.2f);
            _effects.FlareBurns(lamp, place, Math.Min(1, (burns - age) / 1.5f), delta);
            Dots(place, level, radius, ours ? new Color(1f, 0.95f, 0.7f, 0.75f) : new Color(1f, 0.45f, 0.25f, 0.85f));
        }
    }
}
