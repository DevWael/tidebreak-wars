using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Dragon Rain: a battery empties all its tubes into the sky, and the rockets come down one after the other over a wide area.</summary>
public sealed partial class RocketStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float First = 0.8f, Between = 0.13f, Falls = 3.0f, Speed = 105; // seconds, m in a second
    private MultiMesh? _rockets;
    private int _landed;

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        float age = at.Now - Seconds(strike.Start);
        Opens = !over && age < 11;
        if (_rockets == null)
        {
            var paint = new StandardMaterial3D { AlbedoColor = new Color("b9bcae"), Roughness = 0.5f, Metallic = 0.3f };
            _rockets = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.62f, Height = 8.5f, RadialSegments = 7, Rings = 0, Material = paint }, InstanceCount = strike.Power.Shots * 2, VisibleInstanceCount = 0 };
            AddChild(new MultiMeshInstance3D { Multimesh = _rockets, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(Terrain.Land, new Vector3(-300, -50, -300), new Vector3(1400, 700, 1400)) });
        }
        int shown = 0;
        float falling = 0;
        Vector3 middle = strike.Places[0];
        if (strike.Source is { } home)
        {
            Vector3 aim = ((middle - home) with { Y = 0 }).Normalized();
            for (int n = 0; n < strike.Power.Shots; n++)
            {
                float up = age - First - n * Between;
                if (up is < 0 or > 4) continue;
                // From the back of the dragon, one row of three spines after the other. Where they stand: tools/blender/models/soviet_weapons.py.
                float around = Mathf.DegToRad(84 + n / 3 % 20 * 280 / 19f), across = 6.85f + (n % 3 - 1) * 0.68f;
                var tube = new Vector3(across * Mathf.Sin(around), 7, across * Mathf.Cos(around));
                Vector3 way = (aim * 0.42f + Vector3.Up + new Vector3(Mathf.Sin(n * 2.4f), 0, Mathf.Cos(n * 1.7f)) * 0.07f).Normalized();
                Vector3 place = home + new Basis(Vector3.Up, BuildingModels.HeadingOf(strike.Turned)) * tube + way * (22 * up + 34 * up * up);
                Put(place, way);
                Effects.Trace(place, way, 22 + 68 * up, 1.2f, at.Delta);
                if (up < 0.15f) { Effects.Glow(home + Vector3.Up * 6, 9, new Color(1.3f, 0.7f, 0.3f), 0.08f); Shake = 0.35f * Nearness(home, at.Focus, 140); }
            }
            // They fall in the direction in which they flew.
            foreach (Hit hit in strike.Coming)
            {
                float left = Seconds(hit.Tick) - at.Now;
                if (left is < 0 or > Falls) continue;
                Vector3 way = (aim * 0.5f + Vector3.Down).Normalized(), place = Ground(hit, at.Level) - way * left * Speed;
                Put(place, way);
                Effects.Trace(place, way, Speed, 2.5f, at.Delta);
                falling = Math.Max(falling, Mathf.SmoothStep(Falls, 1, left));
            }
        }
        _rockets.VisibleInstanceCount = shown;
        ShowStopped(strike, Vector3.Down * 60, 0.7f, at);
        for (; _landed < strike.Landed.Length; _landed++)
        {
            Hit hit = strike.Landed[_landed];
            if (at.Now - Seconds(hit.Tick) > 0.6f) continue;
            Vector3 place = Ground(hit, at.Level);
            bool wet = place.Y <= at.Level + 0.01f;
            Effects.Glow(place + Vector3.Up * 3, 24, new Color(1.5f, 0.75f, 0.3f), 0.22f);
            Shock.Send(place, _landed == 0 ? 0.30f : 0.05f);
            if (wet) { Plumes.Column(place, 2.8f); continue; }
            Effects.Explode(place, 2.6f);
            // Every fifth one tears the ground up: a tree of fire that stands over the roofs.
            if (_landed % 5 == 0) { Fountain(place, 12, 0.9f, fire: true); Marks.Burn(StrikeMarks.Kind.Rift, place, 24, at.Now - 3, 80); }
            Terrain.Trails.Stain(place, 7, false, 240);
            Marks.Burn(StrikeMarks.Kind.Heat, place, 6.5f, at.Now, 20);
            Terrain.Scenery?.Fell(place, 10, true, 0.25f);
            if (_landed % 2 == 0) Plumes.Fire(place, 2.6f, 42);
        }
        if (strike.Landed.Length > 0)
        {
            Hit last = strike.Landed[^1];
            float since = at.Now - Seconds(last.Tick), near = Nearness(Ground(last, at.Level), at.Focus, 220);
            Shake = Math.Max(Shake, 0.9f * near * Mathf.Exp(-since / 0.25f));
            falling = Math.Max(falling, since < 1.5f ? 1 : 0);
            Flash = 0.06f * near * Mathf.Exp(-since / 0.08f);
        }
        Dazzle = 0.42f * falling * Nearness(middle, at.Focus, 260); // its fire is brighter than the day
        return !over;

        void Put(Vector3 place, Vector3 way) => _rockets!.SetInstanceTransform(shown++, new Transform3D(new Basis(new Quaternion(Vector3.Up, way)), place));
    }

    private Vector3 Ground(Hit hit, float level) => new(hit.X / 1000f, Math.Max(Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f), level), hit.Y / 1000f);
}
