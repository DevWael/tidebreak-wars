using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What ships do besides sailing and shooting: the light that a gun ship sends over the shore.
public partial class Battle
{
    /// <summary>Lights in the air. Both sides see them: whoever stands below knows at once that somebody aims at this place.</summary>
    private readonly List<(Vector3 From, Vector3 Place, double Born, float Burns, float Radius, bool Ours, bool Drone)> _flares = [];
    internal int Flares => _flares.Count;
    private const float FlareRises = 1.1f, FlareHigh = 24;

    private void ReactToFleet(Event happened)
    {
        if (happened.Kind == EventKind.BrokeOff)
        {
            _effects.Splash(new Vector3(happened.X / 1000f, WaterLevel, happened.Y / 1000f), 3);
            _sounds.PlayAt("breaks", Now.Place[happened.Unit]);
            return;
        }
        if (happened.Kind == EventKind.Hatched)
        {
            if (IsGiant(Match.World.Types[Now.Type[happened.Unit]])) { _sounds.PlayAt("missile", Now.Place[happened.Unit]); return; }
            _effects.Splash(new Vector3(happened.X / 1000f, WaterLevel, happened.Y / 1000f), 2.4f);
            _sounds.PlayAt("boat_down", Now.Place[happened.Unit]);
            return;
        }
        World world = Match.World;
        int unit = happened.Unit;
        Vector3 place = new(happened.X / 1000f, 0, happened.Y / 1000f);
        place.Y = Math.Max(HeightAt(place.X, place.Z), WaterLevel);
        // A ship out of sight does not give itself away: then the light only appears.
        Vector3 from = Now.Alive[unit] ? Now.Place[unit] + Vector3.Up * 4 : place + Vector3.Up * FlareHigh;
        _flares.Add((from, place, _clock, (float)(happened.Other * TickLength), (world.TypeOf(unit).Ability?.Radius ?? 20_000) / 1000f, world.Team[unit] == Side, world.TypeOf(unit).Ability?.Id == "lead-drone"));
        if (Now.Alive[unit] && !WithoutTricks) _effects.ThrowsLight(from, ((place - from) with { Y = 0 } + Vector3.Up * 30).Normalized(), _flares[^1].Drone ? Effects.Turbine : new Color(1.9f, 1.75f, 1.35f));
        _sounds.PlayAt("flare", from);
    }

    // ---- The ships of the countries ----

    private readonly float[] _wings = new float[Snapshot.Capacity];         // how far a ship has risen on its wings, in m
    private readonly bool[] _wasSettled = new bool[Snapshot.Capacity];
    private static readonly Color Rime = new(0.72f, 0.95f, 1f), Hearth = new(1f, 0.72f, 0.25f);

    internal float WingsOf(int i) => _wings[i];

    /// <summary>A ship on wings comes out of the water as it gets faster, and sinks back when it stops.</summary>
    private float RisesOnWings(int i, float delta)
    {
        if (!(i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i])) _wings[i] = 0;
        return _wings[i] = Mathf.MoveToward(_wings[i], Now.Winged[i] && Now.Place[i].Y < WaterLevel ? 1.35f : 0, delta * 1.6f);
    }

    /// <summary>What a ship shows besides sailing and shooting. Call it for each in sight, in every frame.</summary>
    private void DrawVessel(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        Vector3 water = new(place.X, Math.Max(place.Y, level), place.Z), ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        if (_wings[i] > 0.6f && type.Foils && _zoom < 220) foreach ((float side, float front, float much) in (ReadOnlySpan<(float, float, float)>)[(-4.2f, -1.5f, 1), (4.2f, -1.5f, 1), (-2.0f, 4.3f, 0.5f), (2.0f, 4.3f, 0.5f)]) // the large blades, and the small ones at the bow
            _effects.Foil(water with { Y = level } + new Vector3(ahead.Z, 0, -ahead.X) * side + ahead * front, ahead, new Vector3(ahead.Z, 0, -ahead.X) * Math.Sign(side), _sailing.PaceOf(i), delta * much, 0.6f + 0.4f * much);
        if (type.Dome > 0 && ShowsDome(i)) _domes.Dome(i, new Vector3(place.X, level - 1, place.Z), type.Dome / 1000f, Now.Store[i], Now.Dome[i], IsEnemy(i) ? Foreign : Shielded);
        if (type.Tends > 0) DrawTending(i, type, place, delta);
        if (type.Aura != null)
        {
            // How far the cold of an enemy goes everybody sees: whoever is in it must get out.
            if (IsEnemy(i) || Points(i)) Dots(place, level, type.AuraReach / 1000f, IsEnemy(i) ? new Color(1f, 0.45f, 0.35f, 0.8f) : Rime with { A = 0.6f });
            if (_zoom < 200) _effects.Freeze(place + Vector3.Up * 4, 0.7f, delta);
        }
        if (type.Settles > 0)
        {
            if (Now.Settled[i] && !_wasSettled[i] && i < _before.Count && _before.Alive[i]) { _effects.Stamp(place, false); _sounds.PlayAt("settles", place); }
            _wasSettled[i] = Now.Settled[i];
            if (Now.Settled[i] && Points(i)) Ring(water + Vector3.Up * 0.5f, Vector3.Up, type.Reach / 1000f + 1, 0.35f, (IsEnemy(i) ? Foreign : Shielded) with { A = 0.7f });
        }
        if (Now.Plugged[i] && Now.Team[i] == Side && NearestCore(i, type.Plugs / 1000f) is >= 0 and var core)
        {
            // The cable to the base, with light that runs along it.
            Vector3 from = place + Vector3.Up * 3.5f, to = Now.Place[core] + Vector3.Up * 3;
            _vehicles.Line(from, to, 0.07f, Hearth with { A = 0.55f });
            for (int n = 0; n < 4; n++) Ring(from.Lerp(to, (n + Mathf.PosMod((float)_clock * 0.6f, 1)) / 4), (to - from).Normalized(), 0.5f, 0.2f, Hearth with { A = 0.9f });
        }
        if (type.IsSnare)
        {
            if (Now.Team[i] == Side) Dots(place, level, 5.2f, new Color(0.45f, 1f, 0.8f, 0.6f));
            else Ring(water + Vector3.Up * 0.5f, Vector3.Up, 5 + 0.4f * Mathf.Sin((float)_clock * 6), 0.35f, Warned with { A = 0.9f });
        }
        if (Now.Suffers(i, ConditionLook.Cable)) Ring(water + Vector3.Up * 0.6f, Vector3.Up, Math.Clamp(type.Reach / 1000f, 3, 13) + 0.4f * Mathf.Sin((float)_clock * 8), 0.35f, Gold with { A = 0.9f });
        if (!Selected.Contains(i)) return;
        foreach (float radius in HelpsWithin(type)) Dots(place, level, radius, new Color(0.35f, 0.8f, 1f, 0.7f));
        if (type.Dome > 0) Dots(place, level, type.Dome / 1000f, new Color(0.35f, 0.8f, 1f, 0.7f));
        if (type.Plugs > 0) Dots(place, level, type.Plugs / 1000f, Hearth with { A = 0.6f });
    }

    /// <summary>The building to which a ship gives its power, or -1.</summary>
    private int NearestCore(int i, float reach)
    {
        int best = -1;
        for (int other = 0; other < Now.Count; other++)
            if (Now.Alive[other] && Now.Player[other] == Now.Player[i] && Now.Kind[other] == Mover.Fixed && Match.World.Types[Now.Type[other]].IsCore && Now.Place[other].DistanceTo(Now.Place[i]) is var far && far < reach) (best, reach) = (other, far);
        return best;
    }

    private void DrawFlares(float level, float delta)
    {
        for (int n = _flares.Count - 1; n >= 0; n--)
        {
            (Vector3 from, Vector3 place, double born, float burns, float radius, bool ours, bool drone) = _flares[n];
            float age = (float)(_clock - born);
            if (age > burns || age < 0) { _flares.RemoveAt(n); continue; }
            Vector3 high = place + Vector3.Up * FlareHigh;
            if (age < FlareRises)
            {
                float part = age / FlareRises;
                _effects.FlareRises(from.Lerp(high, part) + Vector3.Up * 14 * part * (1 - part) * 4, delta, drone);
                continue;
            }
            // It hangs on its parachute, comes down slowly, sways a little, and fades at its end.
            float down = (age - FlareRises) / Math.Max(0.1f, burns - FlareRises);
            Vector3 lamp = high + new Vector3(Mathf.Sin(age * 0.8f) * 1.6f, -down * 12, Mathf.Cos(age * 0.6f) * 1.2f);
            if (drone)
            {
                Vector3 spot = place + new Vector3(Mathf.Sin(age * 1.9f), 0, Mathf.Cos(age * 1.3f)) * radius * 0.55f;
                _effects.Searches(high + new Vector3(Mathf.Cos(age * 0.7f) * 5, 0, Mathf.Sin(age * 0.7f) * 5), spot with { Y = Math.Max(HeightAt(spot.X, spot.Z), level) }, Math.Min(1, (burns - age) / 0.6f), delta);
            }
            else _effects.FlareBurns(lamp, place, Math.Min(1, (burns - age) / 1.5f), delta);
            Dots(place, level, radius, ours ? new Color(1f, 0.95f, 0.7f, 0.75f) : new Color(1f, 0.45f, 0.25f, 0.85f));
        }
    }
}
