using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Shots, fire, smoke and spray. All puffs are soft pictures that face the camera, drawn in one go.</summary>
public partial class Effects : Node3D
{
    private enum Kind { Light, Fire, Smoke, Spray }
    private record struct Puff(Kind Kind, Vector3 Place, Vector3 Way, float Size, float Grow, double Born, float Life, Color Colour, float Seed);
    private const int Capacity = 900, Shots = 200;

    private static readonly Color Soot = new(0.035f, 0.032f, 0.03f, 0.75f), Dust = new(0.42f, 0.34f, 0.22f, 0.5f), Foam = new(0.75f, 0.85f, 0.88f, 0.8f), Steam = new(0.7f, 0.68f, 0.64f, 0.28f);
    private readonly List<Puff> _puffs = [];
    private readonly List<(Vector3 From, Vector3 To, double Born, Color Colour)> _shots = [];
    private readonly MultiMesh _puffDraw, _shotDraw;
    private readonly Random _random = new(7);
    private double _clock;

    public Effects()
    {
        var soft = new ShaderMaterial { Shader = GD.Load<Shader>("res://effect.gdshader") };
        var hot = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, AlbedoColor = new Color(3, 3, 3), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add };
        _shotDraw = Add(new BoxMesh { Size = Vector3.One, Material = hot }, Shots, false);
        _puffDraw = Add(new QuadMesh { Size = new Vector2(2, 2), Material = soft }, Capacity, true);
    }

    private MultiMesh Add(Mesh mesh, int capacity, bool custom)
    {
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = custom, Mesh = mesh, InstanceCount = capacity, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = group, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
        return group;
    }

    private float Any(float from, float to) => from + (to - from) * _random.NextSingle();
    private Vector3 Around(float reach) => new(Any(-reach, reach), Any(-reach * 0.3f, reach), Any(-reach, reach));

    private void Add(Kind kind, Vector3 place, Vector3 way, float size, float grow, float life, Color colour, float wait = 0)
    {
        if (_puffs.Count < Capacity) _puffs.Add(new Puff(kind, place, way, size, grow, _clock + wait, life, colour, _random.NextSingle()));
    }

    public void Shot(Mover kind, Vector3 from, Vector3 to, Color colour)
    {
        _shots.Add((from, to, _clock, colour));
        float size = kind == Mover.Hover ? 1.6f : 2.8f;
        Add(Kind.Light, from, Vector3.Zero, size * 2.2f, 0, 0.11f, colour);
        if (kind != Mover.Hover) Add(Kind.Smoke, from, (to - from).Normalized() * 4 + Vector3.Up, 0.8f, 2, 0.8f, Steam);
    }

    public void Hit(Vector3 place, bool hit, bool onWater)
    {
        if (onWater && !hit) { Splash(place, 1.6f); return; }
        Add(Kind.Light, place, Vector3.Zero, hit ? 5.5f : 3, 0, 0.16f, new Color("ffc36b"));
        if (hit) Add(Kind.Fire, place, Vector3.Up * 2, 1.1f, 1.6f, 0.35f, Colors.White);
        for (int n = 0; n < 3; n++) Add(Kind.Smoke, place + Around(0.6f), Around(2.4f) + Vector3.Up * 2, 0.7f, 1.6f, Any(0.6f, 1.1f), hit ? Soot with { A = 0.5f } : Dust);
    }

    public void Splash(Vector3 place, float size)
    {
        for (int n = 0; n < 7; n++) Add(Kind.Spray, place + Around(size * 0.4f), new Vector3(Any(-2, 2), Any(3, 8), Any(-2, 2)) * size * 0.6f, size * 0.55f, size, Any(0.5f, 0.9f), Foam);
    }

    /// <summary>A unit blows up.</summary>
    public void Explode(Vector3 place, float size)
    {
        Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 6 * size, 6, 0.4f, new Color("ffb050"));
        for (int n = 0; n < 9; n++) Add(Kind.Fire, place + Around(1.6f * size) + Vector3.Up, Around(4 * size) + Vector3.Up * 3, Any(1, 1.9f) * size, 2.2f, Any(0.5f, 1), Colors.White, Any(0, 0.18f));
        for (int n = 0; n < 12; n++) Add(Kind.Smoke, place + Around(1.8f * size) + Vector3.Up * 2, Around(2.4f * size) + Vector3.Up * 3.5f, Any(1.2f, 2) * size, 1.7f, Any(1.6f, 3.2f), Soot, Any(0.1f, 0.6f));
        for (int n = 0; n < 5; n++) Add(Kind.Smoke, place, new Vector3(Any(-9, 9), 1, Any(-9, 9)) * size, 1.2f * size, 3, Any(0.8f, 1.4f), Dust);
    }

    /// <summary>A little smoke from a damaged unit or a wreck. Call it every frame.</summary>
    public void Burn(Vector3 place, float amount, float delta)
    {
        if (_random.NextSingle() < delta * 7 * amount) Add(Kind.Smoke, place + Around(0.7f), new Vector3(0.9f, 3.2f, 0.4f) + Around(0.5f), 0.7f + 0.6f * amount, 1.1f, Any(1.4f, 2.4f), Soot with { A = 0.35f + 0.35f * amount });
        if (amount > 0.75f && _random.NextSingle() < delta * 6) Add(Kind.Fire, place + Around(0.8f), Vector3.Up * 2, 0.9f, 0.6f, 0.5f, Colors.White);
    }

    /// <summary>Steam over a vent.</summary>
    public void Smoulder(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 3.5f) Add(Kind.Smoke, place + Around(0.9f), new Vector3(0.9f, 3.4f, 0.4f), 1, 1.1f, Any(2.5f, 4), Steam);
    }

    public void Draw(float delta)
    {
        _clock += delta;
        _puffs.RemoveAll(p => _clock - p.Born > p.Life);
        int shown = 0;
        // Smoke first, so that fire and light shine through it.
        for (int pass = 0; pass < 2; pass++)
            foreach (Puff puff in _puffs)
            {
                if (puff.Kind is Kind.Light or Kind.Fire != (pass == 1)) continue;
                float age = (float)(_clock - puff.Born);
                if (age < 0) continue;
                float slow = (1 - Mathf.Exp(-1.6f * age)) / 1.6f, size = puff.Size + puff.Grow * slow;
                Vector3 place = puff.Place + puff.Way * slow + (puff.Kind == Kind.Spray ? Vector3.Down * 7 * age * age : Vector3.Zero);
                _puffDraw.SetInstanceTransform(shown, new Transform3D(Basis.FromScale(Vector3.One * size), place));
                _puffDraw.SetInstanceColor(shown, puff.Colour);
                _puffDraw.SetInstanceCustomData(shown++, new Color((int)puff.Kind, age / puff.Life, puff.Seed, puff.Seed * 6.28f + age * (puff.Seed - 0.5f)));
            }
        _puffDraw.VisibleInstanceCount = shown;

        _shots.RemoveAll(t => _clock - t.Born > 0.13);
        shown = 0;
        foreach ((Vector3 from, Vector3 to, double born, Color colour) in _shots)
        {
            Vector3 way = to - from;
            float length = Math.Min(way.Length(), 11), gone = (float)((_clock - born) / 0.13);
            if (length < 0.1f || shown == Shots) continue;
            Vector3 up = Math.Abs(way.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up;
            _shotDraw.SetInstanceTransform(shown, new Transform3D(Basis.LookingAt(way.Normalized(), up) * Basis.FromScale(new Vector3(0.26f, 0.26f, length)), from + way * Mathf.Clamp(gone, 0.05f, 0.95f)));
            _shotDraw.SetInstanceColor(shown++, colour);
        }
        _shotDraw.VisibleInstanceCount = shown;
    }
}
