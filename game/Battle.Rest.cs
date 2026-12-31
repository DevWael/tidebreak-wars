using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What soldiers near the camera notice, and what they leave behind: prints, dust, spray, breath and the smoke of a cigarette. The men themselves: UnitModels.Rest.cs.
public partial class Battle
{
    private const float SeesMen = 150; // m of zoom: from higher nobody would see it
    private Steps _prints = null!;
    private int _noticing;

    private void SetUpRest()
    {
        AddChild(_prints = new Steps());
        (_units.Traces, _units.Underfoot) = (ShowTrace, FeltUnderfoot);
    }

    /// <summary>Once in each picture. Some squads look around in each of them, so that all have done it after a second.</summary>
    private void DrawRest(float delta)
    {
        _prints.Follow(_clock, _zoom);
        if (_zoom > SeesMen || delta <= 0 || Now.Count == 0) return;
        int most = Math.Max(4, (int)(Now.Count * delta * 1.4f) + 1);
        for (int k = 0; k < most; k++)
        {
            int i = _noticing = (_noticing + 1) % Now.Count;
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Foot || Now.Moving[i] || Now.Aim[i] >= 0 || Now.Within[i] >= 0 || _units.Notices(i) || !Camera.IsPositionInFrustum(Now.Place[i])) continue;
            Notice(i);
        }
    }

    /// <summary>The most important thing around one squad: an enemy, something in the air, or a tank of its own that comes by.</summary>
    private void Notice(int i)
    {
        Vector3 here = Now.Place[i];
        (float foe, float air, float friend) = (62 * 62, 40 * 40, 20 * 20);
        (int foeIs, int airIs, int friendIs) = (-1, -1, -1);
        for (int n = 0; n < Now.Count; n++)
        {
            if (n == i || !Now.Alive[n] || Now.Within[n] >= 0) continue;
            Vector3 way = Now.Place[n] - here;
            float far = way.X * way.X + way.Z * way.Z;
            if (far > foe) continue;
            Mover kind = Now.Kind[n];
            if (Now.Team[n] != Now.Team[i]) { if (Now.Sees(Now.Place[n])) (foe, foeIs) = (far, n); }
            else if (kind == Mover.Air && far < air && !Now.Landed[n]) (air, airIs) = (far, n);
            else if (kind is Mover.Tank or Mover.Hover && far < friend && Now.Moving[n]) (friend, friendIs) = (far, n);
        }
        if (foeIs >= 0) _units.Notice(i, Mood.Danger, Now.Place[foeIs], 4 + 2 * Random.Shared.NextSingle());
        else if (airIs >= 0) _units.Notice(i, Mood.Aircraft, Now.Place[airIs], 2.4f);
        else if (friendIs >= 0 && Random.Shared.NextSingle() < 0.35f) _units.Notice(i, Mood.Friend, Now.Place[friendIs], 2.6f);
    }

    /// <summary>What lies on the ground at a place, and how deep the water is.</summary>
    private (float Deep, int Dirt) FeltUnderfoot(Vector3 place)
    {
        float ground = _terrain.Land.HeightAt(place.X, place.Z), deep = place.Y > ground + 0.8f ? -1 : WaterLevel - ground; // on a roof or a bridge it is dry
        if (deep > 0) return (deep, 0);
        if (ground < Tide.FloodLevel / 1000f - 0.1f) return (deep, 1); // what the sea has left is wet
        string kind = GroundKind.All[Map.Kind[CellAt(place)]].Id;
        return (deep, kind switch { "mud" or "mangrove" or "field" or "farm" or "reeds" => 1, "snow" or "packed" or "ice" => 3, "sand" or "dune" or "desert" or "quicksand" => 2, _ => 0 });
    }

    private void ShowTrace(Vector3 place, float faces, Trace what, float size)
    {
        if (_zoom > SeesMen) return;
        Vector3 ahead = new(Mathf.Sin(faces), 0, Mathf.Cos(faces));
        switch (what)
        {
            case Trace.Step:
                (float deep, int dirt) = FeltUnderfoot(place);
                if (deep > 0.02f) { if (_zoom < 110) _effects.StepsInWater(place with { Y = WaterLevel }, ahead, size * Math.Clamp(0.5f + deep, 0.5f, 1.2f)); return; }
                if (_zoom < 100 && dirt > 0)
                {
                    Vector3 on = place with { Y = _terrain.Land.HeightAt(place.X, place.Z) };
                    const float d = 0.4f;
                    float dx = _terrain.Land.HeightAt(on.X + d, on.Z) - _terrain.Land.HeightAt(on.X - d, on.Z), dz = _terrain.Land.HeightAt(on.X, on.Z + d) - _terrain.Land.HeightAt(on.X, on.Z - d);
                    _prints.Print(on, faces, new Vector3(-dx, 2 * d, -dz).Normalized(), 1.65f, _effects.GroundAt(on), dirt == 2 ? 0.75f : 1, _clock, dirt == 2 ? 14 : 30);
                }
                if (dirt != 1 && size > 1) _effects.StepOnLand(place, ahead);
                return;
            case Trace.Breath: if (_zoom < 80 && IsCold) _effects.Breath(place, ahead, 1); return;
            case Trace.Smoke: if (_zoom < 80) _effects.Breath(place, ahead, 1.5f); return;
            case Trace.Ember: if (_zoom < 80) _effects.Glows(place, size * (_night is { Dark: > 0.3f } ? 1.6f : 1)); return;
        }
    }

    /// <summary>One sees the breath: on a coast with snow, while snow falls, and at night.</summary>
    private bool IsCold => _terrain.Land.Air.Snow > 0.2f || _weather.Now is { Kind: WeatherKind.Snow, Strength: > 0.2f } || _night is { Dark: > 0.6f };
}
