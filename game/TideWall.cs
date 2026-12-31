using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The last wave of the rising sea, as high as a house: it comes out of the deep towards the shore that the player looks at and falls down in the second in which
/// the sea is full. The sheet and its paint are those of the High Dam (WaveStrike.cs), so nothing new is made in a battle. Only for the eye: docs/great-moments.md.
/// </summary>
public sealed partial class TideWall : Node3D
{
    /// <summary>Seconds that it needs from the deep to the shore, and the way that it comes, in m.</summary>
    public const float Runs = 12;
    private const float Way = 125, Half = 200, High = 3.6f, Falls = 3.2f;
    private const int Columns = 56;
    private readonly Terrain _terrain;
    private readonly float[] _stops = new float[Columns];
    private readonly bool[] _broken = new bool[Columns];
    private readonly ShaderMaterial _water = new() { Shader = GD.Load<Shader>("res://wave.gdshader"), RenderPriority = 1 };
    private readonly Vector3 _from, _ahead, _side;
    private readonly double _full;
    private float _spray;

    /// <param name="shore">The edge of the water, where the player looks.</param>
    /// <param name="inland">From the sea to the land, 1 long.</param>
    /// <param name="full">The second of the match in which the sea is full, by the clock of the battle.</param>
    public TideWall(Terrain terrain, Vector3 shore, Vector3 inland, double full, float level)
    {
        (_terrain, _from, _ahead, _side, _full) = (terrain, shore - inland * Way, inland, new Vector3(-inland.Z, 0, inland.X), full);
        var picture = Image.CreateEmpty(Columns, 1, false, Image.Format.Rf);
        for (int c = 0; c < Columns; c++)
        {
            float across = ((c + 0.5f) * 2 / Columns - 1) * Half, stop = 0;
            // It begins where the water is deep enough, and ends where the land begins.
            for (; stop < Way + 45; stop += 2)
            {
                Vector3 place = _from + _ahead * stop + _side * across;
                if (terrain.Land.HeightAt(place.X, place.Z) > level + 0.15f) break;
            }
            _stops[c] = stop;
        }
        // Beside an island and at both of its ends it dies away in a slant, or it would end like a block that somebody has cut.
        for (int c = 0; c < Columns; c++)
        {
            float ends = 66 + 9 * Math.Min(c, Columns - 1 - c);
            for (int k = 0; k < Columns; k++) ends = Math.Min(ends, _stops[k] + 12 * Math.Abs(k - c));
            picture.SetPixel(c, 0, new Color(ends, 0, 0));
        }
        terrain.Teach(_water);
        _water.Tell("stops", Handed.Texture(picture));
        _water.Tell("foam_map", GD.Load<Texture2D>("res://assets/terrain/foam.webp"));
        _water.Tell("waves", WaveStrike.Waves);
        _water.Tell("start", _from);
        _water.Tell("ahead", new Vector2(_ahead.X, _ahead.Z));
        _water.Tell("half_wide", Half);
        _water.Tell("soft", 120f);
        _water.Tell("bow", 55f);
        AddChild(new MeshInstance3D { Mesh = WaveStrike.Sheet, MaterialOverride = _water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-100, -20, -100), new Vector3(terrain.Land.MapWide + 200, 60, terrain.Land.MapHigh + 200)) });
    }

    /// <summary>False when it is over.</summary>
    public bool Show(double clock, float level, Snapshot world, Effects effects, Plumes plumes, float delta)
    {
        float left = (float)(_full - clock);
        if (left < -Falls || left > Runs + 20) return false;
        float gone = Math.Clamp(1 - left / Runs, 0, 1.3f), run = Way * gone * (0.72f + 0.28f * gone); // it gets faster
        float high = High * Mathf.SmoothStep(0, 0.35f, gone) * (0.75f + 0.25f * gone) * Mathf.SmoothStep(-Falls, -0.4f, left);
        _water.Tell("run", run);
        _water.Tell("level", level);
        _water.Tell("height", Math.Max(0.01f, high));
        _water.Tell("thin", Mathf.SmoothStep(-1.2f, -Falls, left));
        Visible = high > 0.05f;
        for (_spray += delta * 75 * gone; _spray > 1; _spray--)
        {
            int c = GD.RandRange(3, Columns - 4);
            float aside = (c * 2f / Columns - 1) * (c * 2f / Columns - 1), here = run - 55 * aside;
            if (here > _stops[c] + 3 || high < 1 || GD.Randf() < aside) continue;
            Vector3 place = _from + _ahead * (here - 3) + _side * (((c + GD.Randf()) * 2 / Columns - 1) * Half);
            if (world.Knows(place)) effects.Foaming(place with { Y = level + high * 1.35f }, _ahead * 9 + Vector3.Up * 5, 1.9f);
        }
        for (int c = 1; c < Columns - 1; c++)
        {
            if (_broken[c] || run - 55 * (c * 2f / Columns - 1) * (c * 2f / Columns - 1) < _stops[c] - 1 || _stops[c] < 24) continue;
            _broken[c] = true;
            Vector3 place = (_from + _ahead * _stops[c] + _side * (((c + 0.5f) * 2 / Columns - 1) * Half)) with { Y = level };
            if (delta > 0 && world.Knows(place)) plumes.Surge(place, _ahead, 0.55f + 0.35f * GD.Randf());
        }
        return true;
    }
}
