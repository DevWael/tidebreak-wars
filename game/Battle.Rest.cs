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
        _units.WayOf = WayAhead;
    }

    /// <summary>How far a unit of the own side still has to go, in m. Nobody is told that of another side, so those seem to go far.</summary>
    private float WayAhead(int i) => Now.Goal[i] is >= 0 and var goal ? new Vector2(Map.CentreX(goal) / 1000f - Now.Place[i].X, Map.CentreY(goal) / 1000f - Now.Place[i].Z).Length() : 60;

    /// <summary>Once in each picture. Some squads look around in each of them, so that all have done it after a second.</summary>
    private void DrawRest(float delta)
    {
        _prints.Follow(_clock, _zoom);
        if (_zoom > SeesMen || delta <= 0 || Now.Count == 0) return;
        _units.Cold = _terrain.Land.Air.Snow > 0.2f || _weather.Now is { Kind: WeatherKind.Snow, Strength: > 0.2f };
        int most = Math.Max(4, (int)(Now.Count * delta * 1.4f) + 1);
        for (int k = 0; k < most; k++)
        {
            int i = _noticing = (_noticing + 1) % Now.Count;
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Foot || Now.Moving[i] || Now.Aim[i] >= 0 || Now.Within[i] >= 0 || _units.Notices(i) || !Camera.IsPositionInFrustum(Now.Place[i])) continue;
            Notice(i);
        }
    }

    /// <summary>What a special soldier has on his back lives while he waits: sparks, cold mist, smoke, lamps. Near the camera only.</summary>
    private void DrawOwnLife(int i, UnitType type, float delta)
    {
        if (_zoom > 260 || delta <= 0 || Now.Swims[i] || Now.Within[i] >= 0 || !HasOwnLife.Contains(type.Id)) return;
        bool Now_(float each) => Random.Shared.NextSingle() < delta / each; // on average once in so many seconds
        // The pilot flame of the Stoker and the cold breath of the Frost Walker's gun: one knows them by it from the usual height too.
        if (type.Id is "stoker" or "frost-walker" && Now_(type.Id == "stoker" ? 0.05f : 0.14f))
            for (int n = 0; n < Now.Figures[i]; n++)
                if (_units.EndOf(i, type, n) is { } end)
                {
                    float far = Mathf.SmoothStep(90, 200, _zoom);
                    if (type.Id == "stoker") _effects.Blink(end, new Color(2.4f, 1.15f, 0.25f), 0.32f + 0.45f * far, 0.10f); else _effects.Mist(end, 1 + 0.9f * far);
                }
        // Those who work with light and sand: from high above the sparks are larger. Effects.Conjure.cs
        float seen = 1 + 1.6f * Mathf.SmoothStep(90, 200, _zoom);
        if (type.Id == "illusionist") { if (Now_(0.05f)) _effects.Motes(Now.Place[i], (float)(_clock % 3600) + i, seen); if (Now_(1.1f)) _effects.Mirage(Now.Place[i] + new Vector3(Random.Shared.NextSingle() * 4 - 2, 1.5f, Random.Shared.NextSingle() * 4 - 2), Random.Shared.Next(3)); }
        else if (type.Id == "sand-conjurer" && Now_(0.045f)) _effects.Dervish(Now.Place[i], (float)(_clock % 3600) + i, seen);
        else if (type.Id == "mesmer" && Now_(2.4f)) _effects.Lull(Now.Place[i]);
        if (_zoom > 110) return;
        float scale = UnitModels.ScaleOf(type);
        foreach (Transform3D chest in _units.PosesOf(i, type, Now.Figures[i], null))
        {
            Vector3 On(float x, float y, float z) => chest * (new Vector3(x, y, z) * scale); // a place on the model, as in tools/soldiers
            switch (type.Id)
            {
                case "volt-trooper":
                    if (Now_(0.24f)) _effects.Coils(On(-0.135f, 2.095f, -0.29f), On(0.135f, 2.095f, -0.29f));
                    if (_units.DoesNow(i) == "check" && Now_(0.09f)) _effects.Coils(On(-0.19f, 1.22f, 0.50f), On(0.19f, 1.22f, 0.50f));
                    break;
                case "frost-walker":
                    if (Now_(0.16f)) _effects.Mist(On(Random.Shared.NextSingle() * 0.7f - 0.35f, 1.26f, -0.385f));
                    break;
                case "stoker": if (Now_(0.28f)) _effects.Chimney(On(0, 1.98f, -0.285f), 0.8f, 1); break;
                case "mole": if (Now_(0.34f)) _effects.Chimney(On(Random.Shared.Next(2) * 0.304f - 0.152f, 1.88f, -0.322f), 0.55f, 0.9f); break;
                case "sky-trooper": if (Now_(0.06f)) foreach (float side in (ReadOnlySpan<float>)[-0.17f, 0.17f]) _effects.Pilot(On(side, 0.92f, -0.34f)); break;
                case "hacker": if (Now_(0.09f)) _effects.Screen(On(0, 1.25f, 0.42f), new Color(0.35f, 1.2f, 1.9f)); if (Now_(0.7f)) _effects.Blink(On(-0.13f, 1.95f, -0.15f), new Color(0.3f, 0.9f, 1.8f), 0.24f, 0.16f); break;
                case "codebreaker": if (Now_(0.09f)) _effects.Screen(On(0, 1.25f, 0.42f), new Color(1.9f, 1.05f, 0.35f)); if (Now_(0.5f)) _effects.Blink(On(Random.Shared.Next(3) * 0.095f - 0.095f, 1.535f, -0.29f), new Color(1.8f, 0.9f, 0.25f), 0.3f, 0.2f); break;
            }
        }
    }
    /// <summary>What one man does now, for the pictures of tools/strips.sh.</summary>
    internal string DoesNow(int i, int man) => _units.DoesNow(i, man) ?? "-";
    private static readonly HashSet<string> HasOwnLife = ["volt-trooper", "frost-walker", "stoker", "mole", "hacker", "codebreaker", "illusionist", "sand-conjurer", "mesmer", "sky-trooper"];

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
        return (deep, kind switch { "mud" or "mangrove" or "field" or "farm" or "reeds" => 1, "snow" or "packed" or "ice" => 3, "sand" or "dune" or "desert" or "quicksand" => 2, _ when _terrain.Land.Air.Snow > 0.2f => 3, "grass" or "meadow" or "forest" or "jungle" => 4, _ => 5 });
    }

    private void ShowTrace(Vector3 place, float faces, Trace what, float size)
    {
        if (_zoom > SeesMen) return;
        Vector3 ahead = new(Mathf.Sin(faces), 0, Mathf.Cos(faces));
        switch (what)
        {
            case Trace.Step or Trace.Push or Trace.Skid:
                (float deep, int dirt) = FeltUnderfoot(place);
                if (deep > 0.02f) { if (_zoom < 110) _effects.StepsInWater(place with { Y = WaterLevel }, ahead, size * Math.Clamp(0.5f + deep, 0.5f, 1.2f)); return; }
                if (_zoom < 100 && dirt is > 0 and < 5)
                {
                    Vector3 on = place with { Y = _terrain.Land.HeightAt(place.X, place.Z) };
                    const float d = 0.4f;
                    float dx = _terrain.Land.HeightAt(on.X + d, on.Z) - _terrain.Land.HeightAt(on.X - d, on.Z), dz = _terrain.Land.HeightAt(on.X, on.Z + d) - _terrain.Land.HeightAt(on.X, on.Z - d);
                    _prints.Print(on, faces, new Vector3(-dx, 2 * d, -dz).Normalized(), 2.1f, _effects.GroundAt(on), dirt switch { 2 => 0.85f, 4 => 0.95f, _ => 1 }, _clock, dirt switch { 2 => 14, 4 => 9, _ => 30 });
                }
                _effects.StepOnLand(place, ahead, what switch { Trace.Push => -1, Trace.Skid => 1, _ => 0 }, dirt == 1 ? 0.35f : size > 1 ? 1 : 0.5f);
                return;
            case Trace.Breath: if (_zoom < 80 && IsCold) _effects.Breath(place, ahead, 1); return;
            case Trace.Smoke: if (_zoom < 80) _effects.Breath(place, ahead, 1.5f); return;
            case Trace.Ember: if (_zoom < 80) _effects.Glows(place, size * (_night is { Dark: > 0.3f } ? 1.6f : 1)); return;
        }
    }

    /// <summary>One sees the breath: on a coast with snow, while snow falls, and at night.</summary>
    private bool IsCold => _terrain.Land.Air.Snow > 0.2f || _weather.Now is { Kind: WeatherKind.Snow, Strength: > 0.2f } || _night is { Dark: > 0.6f };
}
