using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the powers of commanders look like on the battlefield. The light on the sea that is held is in Terrain and water.gdshader.</summary>
public sealed partial class BoonView(Terrain terrain, Effects effects, Sounds sounds) : Node3D
{
    private const float Height = 46, Fast = 78;     // m, and m in a second: the plane that brings something

    /// <summary>Everything that belongs to one use.</summary>
    private sealed class Scene
    {
        public PuffCloud? Cloud;
        public Spot? Field;         // the light on the ground while it works
        public MeshInstance3D? Plane, Crate;
        public readonly List<MeshInstance3D> Chutes = [];
        public bool Began;          // it works already
        public float Gone;          // seconds since it was over
        public UsedBoonView Last;
    }

    private static readonly SphereMesh _cloth = new() { Radius = 3.4f, Height = 4.2f, IsHemisphere = true, RadialSegments = 16, Rings = 6 };
    private static readonly StandardMaterial3D _white = new() { AlbedoColor = new Color("ece6d6"), Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }, _wood = new() { AlbedoColor = new Color("8f6331"), Roughness = 0.85f }, _dark = new() { AlbedoColor = new Color("2a2b26"), Roughness = 0.9f },
        _pale = new() { AlbedoColor = new Color("c9a066"), Roughness = 0.85f }, _sign = new() { AlbedoColor = BoonArt.ColourOf(BoonKind.Repair), Roughness = 0.6f, EmissionEnabled = true, Emission = BoonArt.ColourOf(BoonKind.Repair), EmissionEnergyMultiplier = 0.35f }; // it is seen at night too
    private readonly Dictionary<int, Scene> _scenes = [];

    /// <summary>What has begun to work in this picture.</summary>
    public List<UsedBoonView> Fresh { get; } = [];

    /// <param name="blend">Parts of a tick since the last one, from -1 to 0.</param>
    public void Draw(Snapshot now, float blend, float level, Camera3D camera, float delta)
    {
        Fresh.Clear();
        foreach (UsedBoonView used in now.UsedBoons)
        {
            if (!_scenes.TryGetValue(used.Number, out Scene? scene)) _scenes[used.Number] = scene = Begin(used);
            if (!scene.Began && used.Works >= 0)
            {
                scene.Began = true;
                // Whoever finds one that has worked for a while gets no bang.
                if (used.Works < Tide.TicksPerSecond) { Fresh.Add(used); Bang(now, used, level); }
            }
            scene.Last = used;
            Show(scene, (used.Works + blend) / Tide.TicksPerSecond, used.Left / (float)Tide.TicksPerSecond, level, camera, delta);
        }
        foreach ((int number, Scene scene) in _scenes.Where(s => !now.UsedBoons.Exists(u => u.Number == s.Key)).ToArray())
        {
            // The plane flies on and the last smoke drifts away.
            scene.Gone += delta;
            if (scene.Gone < 6) { Show(scene, scene.Last.Works / (float)Tide.TicksPerSecond + scene.Gone, -scene.Gone, level, camera, delta); continue; }
            foreach (Node3D? part in (Node3D?[])[scene.Cloud, scene.Field, scene.Plane, scene.Crate, .. scene.Chutes]) part?.QueueFree();
            _scenes.Remove(number);
        }
    }

    /// <summary>Nothing lies on the ground that only tells a player where it works.</summary>
    public bool Plain { get; set; }
    /// <summary>The photo mode comes and goes in the middle of a match.</summary>
    public void Undress(bool away) { Plain = away; foreach (Spot field in GetChildren().OfType<Spot>()) field.Visible = !away; }

    private Scene Begin(UsedBoonView used)
    {
        var scene = new Scene { Last = used };
        if (used.Kind == BoonKind.Smoke) AddChild(scene.Cloud = new PuffCloud(150, used.Number + 5, terrain.Land));
        else if (used.Radius > 0 && !Plain) AddChild(scene.Field = new Spot(terrain, Spot.Kind.Field, !used.Ours && used.Kind == BoonKind.Drop ? Look.Danger : BoonArt.ColourOf(used.Kind)));
        if (used.Kind is BoonKind.Repair or BoonKind.Drop or BoonKind.Photo)
        {
            AddChild(scene.Plane = BlastLook.Model("bomber"));
            sounds.PlayAt("passby", used.Place, Weight.Near);
        }
        if (used.Kind == BoonKind.Repair)
        {
            AddChild(scene.Crate = Supplies());
            Chute(scene, 1);
        }
        if (used.Kind == BoonKind.Drop) Chute(scene, 9);
        return scene;
    }

    /// <summary>The crate that hangs on the parachute and then stands in the middle: boards in a frame of light beams, two straps, and a lid in the colour of the power, so that one knows from above what it is.</summary>
    private static MeshInstance3D Supplies()
    {
        const float wide = 3, high = 2.4f, beam = 0.3f;
        var crate = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(wide, high, wide) }, MaterialOverride = _wood, Visible = false };
        foreach (float x in (ReadOnlySpan<float>)[-1, 1])
        {
            foreach (float z in (ReadOnlySpan<float>)[-1, 1]) Part(new(beam, high + 0.1f, beam), new(x * (wide - beam) / 2 * 1.04f, 0, z * (wide - beam) / 2 * 1.04f), _pale);
            foreach (float y in (ReadOnlySpan<float>)[-1, 1])
            {
                Part(new(wide + 0.1f, beam, beam), new(0, y * (high - beam) / 2 * 1.04f, x * (wide - beam) / 2 * 1.04f), _pale);
                Part(new(beam, beam, wide + 0.1f), new(x * (wide - beam) / 2 * 1.04f, y * (high - beam) / 2 * 1.04f, 0), _pale);
            }
            Part(new(0.24f, high + 0.22f, wide + 0.22f), new(x * 0.62f, 0, 0), _dark);
        }
        Part(new(1.0f, 0.12f, wide - 2 * beam), new(0, high / 2 + 0.04f, 0), _sign);
        Part(new(wide - 2 * beam, 0.12f, 0.9f), new(0, high / 2 + 0.02f, 0), _sign);
        return crate;

        void Part(Vector3 size, Vector3 at, Material paint) => crate.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = paint, Position = at });
    }

    private void Chute(Scene scene, int count)
    {
        for (int n = 0; n < count; n++)
        {
            var chute = new MeshInstance3D { Mesh = _cloth, MaterialOverride = _white, Visible = false };
            if (count > 1) chute.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.42f, Height = 2 }, MaterialOverride = _dark, Position = Vector3.Down * 4.6f });
            AddChild(chute);
            scene.Chutes.Add(chute);
        }
    }

    /// <summary>The moment in which it begins.</summary>
    private void Bang(Snapshot now, UsedBoonView used, float level)
    {
        Vector3 place = used.Place with { Y = Math.Max(used.Place.Y, level) };
        Color light = BoonArt.ColourOf(used.Kind).SrgbToLinear();
        switch (used.Kind)
        {
            case BoonKind.Smoke:
                for (int n = 0; n < 9; n++) effects.Gush(place + new Vector3(Mathf.Sin(n * 0.7f), 0, Mathf.Cos(n * 0.7f)) * used.Radius * 0.4f, 2, 0.2f);
                sounds.PlayAt("flare", place);
                break;
            case BoonKind.Photo:
                effects.Photo(place + Vector3.Up * 3, used.Radius);
                effects.Glow(place + Vector3.Up * 8, used.Radius * 0.7f, new Color(0.7f, 0.75f, 0.85f), 0.25f);
                sounds.PlayAt("click", place, Weight.Near);
                break;
            case BoonKind.Repair:
                effects.Stamp(place, false);
                effects.Ping(place + Vector3.Up, used.Radius, light);
                sounds.PlayAt("raise", place);
                break;
            case BoonKind.Rush:
                effects.Ping(place + Vector3.Up, used.Radius, light * 1.4f);
                effects.Glow(place + Vector3.Up * 2, used.Radius * 0.8f, light * 0.7f, 0.4f);
                sounds.PlayAt("leap", place, Weight.Near);
                break;
            case BoonKind.Dark:
                // A bolt into every building that stops.
                bool any = false;
                for (int i = 0; i < now.Count; i++)
                    if (now.Alive[i] && now.Kind[i] == Mover.Fixed && now.Team[i] == Sides.Own != used.Ours && now.Place[i].DistanceTo(used.Place) < used.Radius + 8) { effects.Lightning(now.Place[i] + new Vector3(4, 55, -6), now.Place[i] + Vector3.Up * 5, 1.2f); any = true; }
                if (!any) effects.Lightning(place + new Vector3(4, 55, -6), place, 1.2f);
                effects.Ping(place + Vector3.Up, used.Radius, light);
                sounds.PlayAt("power_down", place, Weight.Near);
                sounds.PlayAt("thunder", place, Weight.Near, 5);
                break;
        }
    }

    /// <param name="age">Seconds since it began to work, below 0 before.</param>
    /// <param name="left">Seconds until it is over, below 0 after.</param>
    private void Show(Scene scene, float age, float left, float level, Camera3D camera, float delta)
    {
        UsedBoonView used = scene.Last;
        Vector3 place = used.Place with { Y = Math.Max(used.Place.Y, level) };
        if (scene.Cloud is { } cloud)
        {
            // It wells up in a second, stands, and thins out at the end. The player sees his own units a little better in it.
            float grown = Mathf.SmoothStep(-0.4f, 1.4f, age), thin = Mathf.SmoothStep(-3.5f, 1.5f, left) * (used.Ours ? 0.24f : 0.34f), reach = used.Radius - 4;
            cloud.Visible = grown > 0;
            cloud.Show(camera.GlobalPosition, age * 0.5f, puff =>
            {
                float round = puff.A * Mathf.Tau + age * 0.05f * (puff.D - 0.5f), far = reach * Mathf.Pow(puff.B, 0.36f) * (0.35f + 0.65f * grown);
                Vector3 at = place + new Vector3(Mathf.Sin(round) * far + Math.Max(0, 1.5f - left) * 1.6f, 1 + puff.C * 8 * grown + Math.Max(0, 1.5f - left) * 0.8f, Mathf.Cos(round) * far);
                float light = 0.30f + 0.30f * puff.C + 0.1f * puff.D;
                return (at, (4.6f + 3.6f * puff.D) * (0.4f + 0.6f * grown), new Color(light, light * 1.02f, light * 1.04f, thin * grown * (0.38f + 0.52f * puff.B)));
            });
        }
        // It is there from the click on, pale until it works, and goes in half a second. Full speed goes with the units, so its circle does not stay. The own repairs and photo have crate and light, so theirs goes after a few seconds too.
        scene.Field?.Show(place, 2, used.Radius, level, age < 0 ? 0.55f + 0.25f * Mathf.Sin(age * 12) : used.Kind == BoonKind.Drop ? 1 - age * 2 : used.Kind == BoonKind.Rush ? Math.Clamp(2.5f - age, 0, 1) : used.Ours && used.Kind is BoonKind.Repair or BoonKind.Photo && age > 3 ? Math.Clamp(4 - age, 0, 1) : Math.Clamp(1 + left * 2, 0, 1) * (used.Kind == BoonKind.Photo ? 0.7f : 1), age * (used.Kind == BoonKind.Rush ? 1.6f : 0.7f));
        // The plane is over the place when it lets go of what it brings.
        float before = scene.Chutes.Count > 0 ? Boon.Of(used.Kind).Delay / (float)Tide.TicksPerSecond * 0.75f : 0, since = age + before;
        if (scene.Plane is { } plane)
        {
            float heading = used.Number * 1.7f + 0.6f;
            var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
            plane.Visible = since is > -4 and < 5;
            plane.Basis = new Basis(Vector3.Up, heading) * Basis.FromScale(Vector3.One * 0.42f);
            plane.Position = place + way * since * Fast + Vector3.Up * (Height + since * since * 0.8f);
        }
        for (int n = 0; n < scene.Chutes.Count; n++)
        {
            MeshInstance3D chute = scene.Chutes[n];
            bool one = scene.Chutes.Count == 1;
            float down = Math.Clamp((since - n * 0.05f) / before, 0, 1), sway = 0.13f * Mathf.Sin(since * 3 + n), open = Mathf.SmoothStep(0, 0.25f, down);
            chute.Visible = down is > 0 and < 1;
            float round = n * 2.4f, far = one ? 0 : 1.6f * Mathf.Sqrt(n) * 1.4f;
            Vector3 at = place + new Vector3(Mathf.Sin(round) * far, Mathf.Lerp(Height - 3, one ? 5 : 5.5f, down), Mathf.Cos(round) * far);
            chute.Transform = new Transform3D(new Basis(Vector3.Back, sway) * Basis.FromScale(new Vector3(open, 0.5f + 0.5f * open, open) * (one ? 1.3f : 0.75f)), at);
            if (one && scene.Crate is { } crate) { crate.Visible = down > 0 && left > -1; crate.Transform = new Transform3D(new Basis(Vector3.Back, down < 1 ? sway : 0), place + Vector3.Up * Mathf.Lerp(Height - 9, 1.2f, down)); }
        }
        if (age < 0 || left < 0) return;
        if (used.Kind == BoonKind.Repair) { effects.Supplies(place, used.Radius, delta); effects.Weld(place + Vector3.Up, used.Radius * 0.7f, delta); }
    }
}
