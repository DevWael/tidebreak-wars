using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Shots, fire, smoke and spray. All of them are flat pictures that face the camera, drawn in one go.</summary>
public partial class Effects : Node3D
{
    private enum Kind { Light, Fire, Smoke, Spray, Flash, Spark, Tracer, Bolt }
    private record struct Puff(Kind Kind, Vector3 Place, Vector3 Way, float Size, float Grow, double Born, float Life, Color Colour, float Seed);
    private const int Capacity = 1400;
    private static readonly float[] Share = [0.35f, 0.7f, 1];
    private const float TracerLife = 0.16f;

    private static readonly Color Soot = new(0.030f, 0.027f, 0.025f, 0.85f), Dust = new(0.40f, 0.31f, 0.20f, 0.5f), Foam = new(0.80f, 0.88f, 0.90f, 0.9f), Steam = new(0.62f, 0.62f, 0.60f, 0.22f), Haze = new(0.34f, 0.33f, 0.32f, 0.45f);
    private static readonly Color Warm = new(1f, 0.46f, 0.12f), Ember = new(1f, 0.50f, 0.13f);
    private static readonly Vector3 Wind = new(1.9f, 0, 0.7f), Rise = new(1.9f, 2.1f, 0.7f); // smoke drifts with the wind and rises
    private readonly List<Puff> _puffs = [];
    private readonly MultiMesh _draw;
    private readonly Random _random = new(7);
    private double _clock;

    public Effects(Landscape land)
    {
        // Drawn after the water, which would otherwise cover what floats above it.
        ShaderMaterial paint = PuffPaint();
        _draw = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = paint }, InstanceCount = Capacity, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _draw, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
    }

    /// <summary>The material of all puffs, also for a cloud that moves in its own way.</summary>
    public static ShaderMaterial PuffPaint()
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://effect.gdshader"), RenderPriority = 3 };
        paint.SetShaderParameter("lumps_map", LumpsMap);
        return paint;
    }

    private static ImageTexture? _lumps;
    /// <summary>Also for what lies on ground and water.</summary>
    public static ImageTexture LumpsMap => _lumps ??= Lumps();

    /// <summary>One small texture gives every puff its shape: round lumps in red, fine noise in green.</summary>
    private static ImageTexture Lumps()
    {
        const int size = 128;
        using var round = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Frequency = 0.05f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 2, Seed = 3 };
        using var fine = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, Frequency = 0.07f, FractalOctaves = 3, Seed = 5 };
        byte[] lumps = round.GetSeamlessImage(size, size, true).GetData(), grains = fine.GetSeamlessImage(size, size).GetData();
        var both = new byte[size * size * 2];
        for (int at = 0; at < size * size; at++) (both[at * 2], both[at * 2 + 1]) = (lumps[at], grains[at]);
        Image picture = Image.CreateFromData(size, size, false, Image.Format.Rg8, both);
        picture.GenerateMipmaps();
        return ImageTexture.CreateFromImage(picture);
    }

    private float Any(float from, float to) => from + (to - from) * _random.NextSingle();
    private Vector3 Around(float reach) => new(Any(-reach, reach), Any(-reach * 0.3f, reach), Any(-reach, reach));

    private void Add(Kind kind, Vector3 place, Vector3 way, float size, float grow, float life, Color colour, float wait = 0)
    {
        // The Effects setting leaves out smoke, spray and sparks, but never the flashes and tracers that tell who shoots.
        if (kind is Kind.Smoke or Kind.Spray or Kind.Spark && _random.NextSingle() > Share[Video.Get(Setting.Effects)]) return;
        if (_puffs.Count < Capacity) _puffs.Add(new Puff(kind, place, way, size, grow, _clock + wait, life, colour, _random.NextSingle()));
    }

    private void Sparks(Vector3 place, int count, float speed, Color colour)
    {
        for (int n = 0; n < count; n++) Add(Kind.Spark, place, new Vector3(Any(-1, 1), Any(0.3f, 1.3f), Any(-1, 1)) * speed, 0.09f, 0, Any(0.3f, 0.8f), colour);
    }

    /// <summary>A volley leaves the barrel. Quick shots are a streak all the way; slow ones fly by themselves: see MissileModels.</summary>
    public void Shot(Weapon gun, Vector3 from, Vector3 to, Color colour)
    {
        colour = colour.SrgbToLinear();
        Vector3 way = to - from;
        float length = way.Length(), size = Math.Clamp(gun.Damage * gun.Volley / 120f, 0.5f, 1.3f);
        if (length < 0.1f) return;
        way /= length;
        if (ShotOfFleet(gun, from, way, length) || ShotOfArsenal(gun, from, way, length)) return;
        switch (gun.Flight)
        {
            case Flight.Instant:
                // A burst: three thin streaks, one after another, not all to the same spot.
                for (int n = 0; n < 3; n++)
                {
                    Vector3 end = way * length + Around(0.8f);
                    Add(Kind.Tracer, from, end, 0.045f, 0, TracerLife * 0.8f, new Color(1f, 0.72f, 0.30f), n * 0.07f);
                    Add(Kind.Flash, from, way * 1.1f, 0.28f, 0, 0.05f, Warm, n * 0.07f);
                }
                Add(Kind.Light, from + way * 0.5f, Vector3.Zero, 1.6f, 0, 0.12f, Warm * 0.4f);
                return;
            case Flight.Beam: Beam(from, to, colour); return;
            case Flight.Missile or Flight.Rocket or Flight.Drone:
                // The back blast.
                Add(Kind.Light, from, Vector3.Zero, 4, 0, 0.16f, Warm * 0.6f);
                Add(Kind.Flash, from, -way * 3, 0.8f, 0, 0.12f, Warm);
                for (int n = 0; n < 5; n++) Add(Kind.Smoke, from - way * (0.5f + n * 0.5f), -way * (2 + 3 * n) + Around(0.8f), 0.5f + 0.15f * n, 1.6f, Any(0.8f, 1.5f), Haze with { A = 0.4f });
                return;
        }
        bool light = gun.Id == "lance-guns";
        if (gun.Flight is Flight.Bolt or Flight.Shell) Add(Kind.Tracer, from, way * length, light ? 0.10f : 0.15f, 0, TracerLife, colour);
        Add(Kind.Flash, from, way * 4.2f * size, 1.1f * size, 0, 0.10f, Warm.Lerp(colour, 0.25f));
        Add(Kind.Light, from + way * size, Vector3.Zero, 4.5f * size, 0, 0.12f, Warm.Lerp(colour, 0.2f) * 0.45f);
        if (light) return;
        for (int n = 0; n < 3; n++) Add(Kind.Smoke, from + way * n * 0.7f, way * (3 + 4 * n), (0.55f + 0.25f * n) * size, 1.5f, Any(0.6f, 1.1f), Haze);
    }

    /// <summary>A laser: a thin straight line that is there at once, white hot inside, and a glow where it burns.</summary>
    /// <param name="strength">How wide it is: a beam that gets hotter grows.</param>
    public void Beam(Vector3 from, Vector3 to, Color colour, float strength = 1, float life = 0.22f)
    {
        Color glow = new Color(colour.R * 0.6f, colour.G * 0.9f, colour.B * 1.6f);
        Add(Kind.Tracer, from, to - from, 0.22f * strength, -1, life, glow);
        Add(Kind.Tracer, from, to - from, 0.08f * strength, -1, life * 1.2f, new Color(1.6f, 1.7f, 1.9f));
        Add(Kind.Light, from, Vector3.Zero, 2.2f, 0, 0.14f, glow * 0.6f);
        Add(Kind.Light, to, Vector3.Zero, 2.6f * strength, 0, life * 0.75f, glow);
        Sparks(to, 3, 6, new Color(1.2f, 1.1f, 0.8f));
    }

    /// <summary>A crew has reached a new level: golden sparks rise from it.</summary>
    public void Promote(Vector3 place, int level)
    {
        Add(Kind.Light, place, Vector3.Up * 2, 3.5f, 1, 0.7f, new Color(1.5f, 1.05f, 0.3f));
        for (int n = 0; n < 8 * level; n++) Add(Kind.Spark, place + Around(1.4f), new Vector3(Any(-1.5f, 1.5f), Any(7, 13), Any(-1.5f, 1.5f)), 0.09f, 0, Any(0.7f, 1.3f), new Color(1.6f, 1.2f, 0.4f), Any(0, 0.35f));
    }

    /// <summary>A wave of small lights that runs outwards over the water.</summary>
    public void Ping(Vector3 place, float radius, Color colour)
    {
        // They slow down on the way, so they start faster than a straight count would say.
        const float life = 1.8f;
        float speed = radius * 1.6f / (1 - Mathf.Exp(-1.6f * life));
        for (int n = 0; n < 40; n++) Add(Kind.Light, place, new Vector3(Mathf.Sin(n * Mathf.Tau / 40), 0, Mathf.Cos(n * Mathf.Tau / 40)) * speed, 0.7f, 0.9f, life, colour);
    }

    /// <summary>Nothing in a jammed drone does what it should. Call it every frame.</summary>
    public void Jammed(Vector3 place, float delta)
    {
        if (_random.NextSingle() > delta * 7) return;
        Add(Kind.Light, place + Around(0.6f), Vector3.Zero, 1.6f, 0, 0.09f, new Color(0.5f, 0.8f, 1.6f));
        Sparks(place, 3, 4, new Color(0.7f, 0.9f, 1.5f));
    }

    /// <summary>The smoke behind something that flies with an engine. Call it every frame.</summary>
    public void Trail(Flight flight, Vector3 place, Vector3 way, float delta)
    {
        if (flight == Flight.Torpedo && _random.NextSingle() < delta * 30) Add(Kind.Spray, place + Vector3.Up * 0.3f, -way * 2 + Vector3.Up * Any(0.5f, 1.5f), Any(0.5f, 0.9f), 0.7f, Any(0.5f, 0.9f), Foam);
        if (flight is Flight.Bomb or Flight.Torpedo or Flight.Drone) return;
        float often = delta * 42;
        for (int n = 0; n < 4 && _random.NextSingle() < often; n++, often -= 1)
            Add(Kind.Smoke, place - way * (0.8f + Any(0, 1.6f)), -way * 1.5f + Around(0.3f), 0.26f, 1.1f, Any(0.7f, 1.2f), Haze with { A = 0.5f });
        Add(Kind.Light, place - way * 0.9f, Vector3.Zero, 1.5f, 0, 0.05f, Warm * 0.7f);
    }

    /// <summary>Hears of everything that goes up: where, and how large it is. Soldiers beside it are thrown away.</summary>
    public Action<Vector3, float>? Felt;

    /// <summary>A shot lands.</summary>
    public void Impact(Weapon gun, Vector3 place, bool hit, bool onWater)
    {
        if (gun.Blast >= 1500) Felt?.Invoke(place, gun.Blast / 5000f);
        if (gun.Flight is Flight.Beam or Flight.Lightning or Flight.Flame) return; // it has shown already where it burns
        if (ImpactOfArsenal(gun, place, onWater) || ImpactOfFleet(gun, place, onWater)) return;
        if (gun.Id == "wreck-fire")
        {
            for (int n = 0; n < 9; n++)
            {
                Vector3 at = place + Around(gun.Blast / 1000f * 0.6f) with { Y = 0.4f };
                Add(Kind.Fire, at, Vector3.Up * Any(2, 5) + Around(0.6f), Any(0.8f, 1.7f), 0.8f, Any(0.5f, 1), Colors.White, Any(0, 0.4f));
                if (n % 2 == 0) Add(Kind.Smoke, at + Vector3.Up * 2, Vector3.Up * Any(4, 8) + Around(1), Any(1.2f, 2.2f), 2, Any(1.8f, 3.2f), Soot, Any(0, 0.4f));
            }
            Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 16, 0, 0.6f, Warm * 0.6f);
            return;
        }
        if (gun.Id == "airship-wreck")
        {
            if (onWater) Splash(place, 7); else Explode(place, 3);
            for (int n = 0; n < 4; n++) Explode(place + Around(8) with { Y = 1 }, 1.4f);
            return;
        }
        if (gun is { Flight: Flight.Bomb, Blast: >= 10_000 })
        {
            // The heavy bombs of an airship: a ball of fire as wide as what it destroys, and smoke that is seen from far.
            float heavy = gun.Blast / 6000f;
            if (onWater) Splash(place, 2.6f * heavy);
            if (!onWater || hit) Explode(place, heavy);
            for (int n = 0; n < 6; n++) Add(Kind.Smoke, place + Around(heavy) + Vector3.Up * 3, Around(1.5f) + Vector3.Up * Any(5, 11), Any(2.2f, 3.4f), 2.6f, Any(2.5f, 4.5f), Soot, Any(0.1f, 0.5f));
            return;
        }
        if (gun.Flight == Flight.Instant)
        {
            if (hit) { Sparks(place + Around(1), 2, 6, Ember); return; }
            if (onWater) Add(Kind.Spray, place, Vector3.Up * 3, 0.4f, 0.4f, 0.5f, Foam); else Add(Kind.Smoke, place + Around(1), Vector3.Up, 0.35f, 0.9f, 0.6f, Dust with { A = 0.5f });
            return;
        }
        if (gun.Blast <= 3000) { Hit(place, hit, onWater); return; }
        float size = Math.Clamp(gun.Blast / 6000f, 0.6f, 1.9f);
        if (onWater) { Splash(place, 1.5f * size); if (!hit) return; }
        Add(Kind.Light, place + Vector3.Up, Vector3.Zero, 8 * size, 0, 0.3f, Warm);
        for (int n = 0; n < 7; n++) Add(Kind.Fire, place + Around(0.9f * size) + Vector3.Up * 0.5f, Around(5 * size) + Vector3.Up * 4, Any(0.8f, 1.5f) * size, 2.1f * size, Any(0.35f, 0.7f), Colors.White, Any(0, 0.06f));
        Sparks(place + Vector3.Up, 9, 15 * size, Ember);
        for (int n = 0; n < 6; n++) Add(Kind.Smoke, place + Around(size) + Vector3.Up, new Vector3(Any(-4, 4), Any(4, 9), Any(-4, 4)) * size, Any(0.8f, 1.3f) * size, 1.9f * size, Any(1.2f, 2.3f), Soot.Lerp(Dust, 0.45f), Any(0, 0.12f));
    }

    public void Hit(Vector3 place, bool hit, bool onWater)
    {        if (!hit && onWater) { Splash(place, 1.3f); return; }
        Add(Kind.Light, place, Vector3.Zero, hit ? 5 : 2.5f, 0, 0.18f, Warm * 0.8f);
        if (hit)
        {
            for (int n = 0; n < 2; n++) Add(Kind.Fire, place + Around(0.4f), Vector3.Up * 2 + Around(1), Any(0.7f, 1.2f), 1.6f, Any(0.25f, 0.45f), Colors.White);
            Sparks(place, 5, 11, Ember);
            for (int n = 0; n < 2; n++) Add(Kind.Smoke, place + Around(0.5f), Around(1.5f) + Vector3.Up, 0.6f, 1.3f, Any(0.8f, 1.4f), Soot with { A = 0.6f });
            return;
        }
        for (int n = 0; n < 5; n++) Add(Kind.Smoke, place + Around(0.5f), new Vector3(Any(-3, 3), Any(2, 6), Any(-3, 3)), 0.6f, 1.5f, Any(0.6f, 1.2f), Dust with { A = 0.7f });
    }

    /// <summary>The engine of a jet: a short flame, and a thin trail when it is seen from far away. Call it every frame.</summary>
    public void Jet(Vector3 place, Vector3 way, bool burns, float zoom, float delta)
    {
        Add(Kind.Flash, place, -way * (burns ? 5.5f : 2.2f), burns ? 0.6f : 0.34f, 0, 0.05f, burns ? new Color(1.3f, 0.7f, 0.35f) : new Color(0.6f, 0.75f, 1.2f));
        if (_random.NextSingle() < delta * (burns ? 30 : 12)) Add(Kind.Smoke, place - way * 2, Vector3.Zero, 0.4f, 0.8f, Any(0.8f, 1.4f), Steam with { A = burns ? 0.32f : 0.16f });
    }

    /// <summary>Welders at work around a crew of engineers. Call it every frame.</summary>
    public void Weld(Vector3 place, float reach, float delta)
    {
        if (_random.NextSingle() > delta * 9) return;
        float angle = Any(0, Mathf.Tau), far = Any(1, reach);
        Vector3 at = place + new Vector3(Mathf.Cos(angle) * far, Any(0.6f, 2.2f), Mathf.Sin(angle) * far);
        Add(Kind.Light, at, Vector3.Zero, 2.4f, 0, 0.12f, new Color(0.45f, 0.75f, 1.4f));
        Sparks(at, 5, 5, new Color(0.7f, 0.85f, 1.3f));
    }

    /// <summary>What flies off a tool that works on steel.</summary>
    public void Spark(Vector3 at, float delta)
    {
        if (_random.NextSingle() > delta * 7) return;
        Add(Kind.Light, at, Vector3.Zero, 0.9f, 0, 0.10f, new Color(0.45f, 0.75f, 1.4f));
        Sparks(at, 3, 2.5f, new Color(1.2f, 0.9f, 0.5f));
    }

    public void Splash(Vector3 place, float size)
    {
        // A column of water in the middle, drops around it.
        for (int n = 0; n < 4; n++) Add(Kind.Spray, place + Vector3.Up * n * 0.7f * size, Vector3.Up * (4 + 2.5f * n) * size, (0.85f - 0.1f * n) * size, 0.5f * size, Any(0.7f, 0.95f), Foam);
        for (int n = 0; n < 5; n++) Add(Kind.Spray, place + Around(size * 0.4f), new Vector3(Any(-3, 3), Any(3, 7), Any(-3, 3)) * size, size * 0.7f, size * 0.9f, Any(0.5f, 0.9f), Foam);
    }

    /// <summary>A unit blows up.</summary>
    public void Explode(Vector3 place, float size)
    {
        Felt?.Invoke(place, size);
        Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 11 * size, 0, 0.45f, Warm);
        Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 6 * size, 0, 0.15f, new Color(1.6f, 1.1f, 0.6f));
        for (int n = 0; n < 11; n++) Add(Kind.Fire, place + Around(1.3f * size) + Vector3.Up, Around(4.5f * size) + Vector3.Up * 4, Any(1.1f, 2.1f) * size, 2.4f * size, Any(0.5f, 1.1f), Colors.White, Any(0, 0.16f));
        Sparks(place + Vector3.Up * 1.5f, 16, 17 * size, Ember);
        for (int n = 0; n < 12; n++) Add(Kind.Smoke, place + Around(1.6f * size) + Vector3.Up * 2, Around(2.6f * size) + Vector3.Up * 3.5f, Any(1.3f, 2.2f) * size, 1.9f * size, Any(1.8f, 3.8f), Soot, Any(0.12f, 0.7f));
        // A ring of dust runs over the ground.
        for (int n = 0; n < 10; n++)
        {
            float angle = n * Mathf.Tau / 10 + Any(-0.2f, 0.2f);
            Add(Kind.Smoke, place + Vector3.Up * 0.6f, new Vector3(Mathf.Cos(angle), 0.08f, Mathf.Sin(angle)) * Any(10, 14) * size, 1.1f * size, 2.2f, Any(0.7f, 1.2f), Dust);
        }
    }

    /// <summary>Thin smoke out of a chimney, more of it while the building makes something.</summary>
    public void Chimney(Vector3 place, bool busy, float delta)
    {
        if (_puffs.Count > Capacity / 3) return; // in a battle the puffs belong to the weapons
        if (_random.NextSingle() < delta * (busy ? 3 : 1.4f))
            Add(Kind.Smoke, place + Around(0.2f), Vector3.Up * Any(1.6f, 2.6f), busy ? 1.0f : 0.8f, busy ? 1.3f : 1.0f, Any(2.6f, 3.8f), Haze with { A = busy ? 0.55f : 0.38f });
    }

    /// <summary>The thin smoke of a stove where people live. It gives way to everything else.</summary>
    /// <param name="size">Larger for who looks from far away.</param>
    public void Hearth(Vector3 place, float delta, float size = 1)
    {
        if (_puffs.Count > Capacity / 5 || _random.NextSingle() > delta * 2.4f) return;
        Add(Kind.Smoke, place + Around(0.1f), Vector3.Up * Any(1.2f, 1.9f) * size, 0.55f * size, 1.05f * size, Any(3.6f, 5.2f), Steam with { A = 0.55f });
    }

    /// <summary>White steam out of a pipe near the ground.</summary>
    public void Vapour(Vector3 place, float delta, float amount)
    {
        if (_puffs.Count > Capacity / 4 || _random.NextSingle() > delta * 5 * amount) return;
        Add(Kind.Smoke, place + Around(0.15f), Vector3.Up * Any(1.4f, 2.4f) + Around(0.3f), 0.35f, 1.1f, Any(1.0f, 1.8f), new Color(0.86f, 0.89f, 0.90f, 0.42f));
    }

    /// <summary>The small sparks of somebody who welds.</summary>
    public void Seam(Vector3 place, float delta)
    {
        if (_puffs.Count > Capacity / 3) return;
        if (_random.NextSingle() < delta * 14) Add(Kind.Spark, place, Around(1.6f) + Vector3.Up * Any(0.5f, 2.2f), 0.10f, 0, Any(0.25f, 0.5f), Warm);
        if (_random.NextSingle() < delta * 9) Add(Kind.Light, place, Vector3.Zero, Any(0.7f, 1.3f), 0, 0.09f, new Color(0.75f, 0.85f, 1f));
    }

    /// <summary>Smoke from a damaged unit: the worse it is, the darker. A wreck (1) also burns. Call it every frame.</summary>
    public void Burn(Vector3 place, float amount, float delta)
    {
        if (_random.NextSingle() < delta * (3 + 6 * amount))
            Add(Kind.Smoke, place + Around(0.5f), Vector3.Up * Any(0.5f, 2) + Around(0.5f), 0.5f + 0.6f * amount, 0.9f + 0.7f * amount, Any(1.6f, 2.4f) + 2.2f * amount, Haze.Lerp(Soot, Mathf.Clamp(amount * 1.8f, 0, 1)));
        if (amount > 0.4f && _random.NextSingle() < delta * 22 * amount) Add(Kind.Fire, place + Around(1.1f * amount), Vector3.Up * Any(1.5f, 4) + Wind * 0.5f, Any(0.3f, 0.6f) + 0.45f * amount, 0.3f, Any(0.35f, 0.7f), Colors.White);
        if (amount > 0.75f && _random.NextSingle() < delta * 4) Add(Kind.Light, place, Vector3.Zero, Any(5, 7), 0, 0.5f, Warm * 0.5f);
    }

    /// <summary>Air that escapes from something that sinks. Call it every frame.</summary>
    public void Bubble(Vector3 place, float reach, float delta)
    {
        if (_random.NextSingle() < delta * 9) Add(Kind.Spray, place + new Vector3(Any(-reach, reach), 0, Any(-reach, reach)), Vector3.Up * Any(1, 3), Any(0.6f, 1.2f), 0.8f, Any(0.5f, 0.8f), Foam);
        if (_random.NextSingle() < delta * 3) Add(Kind.Smoke, place + Around(reach * 0.5f), Vector3.Zero, 1, 1.6f, Any(1.2f, 2), Steam with { A = 0.4f });
    }

    /// <summary>Sand that tracks throw up.</summary>
    public void Whirl(Vector3 place) => Add(Kind.Smoke, place + Around(0.6f), Around(0.8f), 0.7f, 1.5f, Any(0.8f, 1.4f), Dust with { A = 0.22f });

    /// <summary>Steam over a vent.</summary>
    public void Smoulder(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 3) Add(Kind.Smoke, place + Around(0.9f), Vector3.Up * 2, 1, 1.5f, Any(3, 5), Steam);
        if (_random.NextSingle() < delta * 2.5f) Add(Kind.Spark, place + Around(1.2f), Around(1.5f) + Vector3.Up * 7, 0.07f, 0, Any(0.6f, 1.2f), Ember);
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
                if (puff.Kind is Kind.Smoke or Kind.Spray != (pass == 0)) continue;
                float age = (float)(_clock - puff.Born), part = age / puff.Life;
                if (age < 0) continue;
                float slow = (1 - Mathf.Exp(-1.6f * age)) / 1.6f, size = puff.Size + puff.Grow * slow;
                Vector3 place = puff.Place, along = Vector3.Back;
                switch (puff.Kind)
                {
                    case Kind.Flash:
                        along = puff.Way / 2;
                        place += along;
                        break;
                    case Kind.Spark:
                        // The streak shows the way it flew in the last moment.
                        Vector3 speed = puff.Way * Mathf.Exp(-1.6f * age) + Vector3.Down * 14 * age;
                        place += puff.Way * slow + Vector3.Down * 7 * age * age;
                        along = speed * 0.035f;
                        break;
                    case Kind.Bolt or Kind.Tracer when puff.Grow < 0:
                        // A beam is there from end to end at once.
                        along = puff.Way / 2;
                        place += along;
                        size = puff.Size * (1 - part * 0.6f);
                        break;
                    case Kind.Tracer:
                        // It covers the whole way in its short life; a long tail makes it readable at any frame rate.
                        float length = puff.Way.Length(), half = Math.Min(length * 0.45f, 7);
                        along = puff.Way / length * half;
                        place += puff.Way / length * Mathf.Lerp(half, length - half, part);
                        break;
                    default:
                        place += puff.Way * slow + puff.Kind switch { Kind.Spray => Vector3.Down * 7 * age * age, Kind.Smoke => Rise * age, _ => Vector3.Zero };
                        break;
                }
                _draw.SetInstanceTransform(shown, new Transform3D(new Basis(Vector3.Right * size, Vector3.Up, along), place));
                _draw.SetInstanceColor(shown, puff.Colour);
                _draw.SetInstanceCustomData(shown++, new Color((int)puff.Kind, part, puff.Seed, puff.Seed * 6.28f + age * (puff.Seed - 0.5f)));
            }
        _draw.VisibleInstanceCount = shown;
    }
}
