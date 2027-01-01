using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Where a storm begins or ends its clouds are torn, and light falls through: broad soft rays that stand on the ground, come and go within half a minute, each in its
/// own time. They are so thin that every unit is seen through them. In the middle of a storm, in calm weather and by night there are none, and they cost nothing. docs/sky-alive.md
/// </summary>
public partial class SunRays : Node3D
{
    private const float Apart = 74, Long = 105; // m between two places where one may stand, and how far it is seen upwards
    private readonly Throng _rays;
    private readonly Landscape _land;
    private double _clock;

    public SunRays(Landscape land)
    {
        _land = land;
        _rays = Throng.Under(this, new QuadMesh(), new ShaderMaterial { Shader = Ahead.Load<Shader>("res://night_beam.gdshader"), RenderPriority = 3 }, Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 300, 600)), GeometryInstance3D.ShadowCastingSetting.Off, more: false);
    }

    public int Count => _rays.Count;

    /// <param name="strength">Of the weather, 0 to 1.</param>
    /// <param name="sun">The way to the sun.</param>
    /// <param name="day">1 by day, 0 by night.</param>
    public void Show(Vector3 focus, float zoom, float level, float strength, Vector3 sun, float day, float delta)
    {
        _rays.Begin();
        _clock += delta;
        float torn = Mathf.SmoothStep(0.04f, 0.28f, strength) * Mathf.SmoothStep(0.78f, 0.42f, strength) * day;
        if (torn > 0.03f && Video.Get(Setting.Effects) > 0)
        {
            sun = (sun with { Y = Math.Max(sun.Y, 0.45f) }).Normalized();
            int reach = zoom > 150 ? 2 : 1, x0 = Mathf.RoundToInt(focus.X / Apart), z0 = Mathf.RoundToInt(focus.Z / Apart);
            for (int z = z0 - reach; z <= z0 + reach; z++)
                for (int x = x0 - reach; x <= x0 + reach; x++)
                {
                    float luck = Luck(x, z), other = Luck(z + 31, x - 7), breath = Mathf.Sin((float)(_clock / (4.2 + 3.1 * other)) + luck * Mathf.Tau);
                    float strong = torn * Mathf.SmoothStep(0.25f, 0.9f, breath);
                    if (strong < 0.02f) continue;
                    var foot = new Vector3((x + luck - 0.5f) * Apart, 0, (z + other - 0.5f) * Apart);
                    foot.Y = Math.Max(_land.HeightAt(foot.X, foot.Z), level);
                    float wide = 6 + 8 * other;
                    _rays.Put(new Transform3D(new Vector3(wide, 0, 0), new Vector3(0, wide * 0.55f, 0), sun * Long * (0.8f + 0.4f * luck), foot), new Color(1, 0.86f, 0.60f) * (0.17f * strong));
                }
        }
        _rays.End();
    }

    private static float Luck(int x, int z) { float s = Mathf.Sin(x * 127.1f + z * 311.7f) * 43758.547f; return s - MathF.Floor(s); }
}
