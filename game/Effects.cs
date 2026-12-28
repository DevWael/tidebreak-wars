using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Shots, fire, smoke and spray. All of them are flat pictures that face the camera, drawn in one go.</summary>
public partial class Effects : Node3D
{
    private static readonly float[] Share = [0.35f, 0.7f, 1];

    private static readonly Color Soot = new(0.030f, 0.027f, 0.025f, 0.85f), Dust = new(0.40f, 0.31f, 0.20f, 0.5f), Foam = new(0.80f, 0.88f, 0.90f, 0.9f), Steam = new(0.62f, 0.62f, 0.60f, 0.22f), Haze = new(0.34f, 0.33f, 0.32f, 0.45f);
    private static readonly Color Warm = new(1f, 0.46f, 0.12f), Ember = new(1f, 0.50f, 0.13f);
    private static readonly Vector3 Wind = new(1.9f, 0, 0.7f); // smoke drifts with it and rises: see shots.gdshader
    private readonly Random _random = new(7);
    private double _clock;

    public Effects(Landscape land) => SetUpEngine(land);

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

    private void Sparks(Vector3 place, int count, float speed, Color colour)
    {
        for (int n = 0, all = Some(count); n < all; n++) Add(Kind.Spark, place, new Vector3(Any(-1, 1), Any(0.3f, 1.3f), Any(-1, 1)) * speed, 0.09f, 0, Any(0.3f, 0.8f), colour);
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

    /// <summary>Hears of everything that goes up: where, and how large it is. Soldiers beside it are thrown away.</summary>
    public Action<Vector3, float>? Felt;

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
        if (_haze.Alive > MostHaze / 3) return; // in a battle the puffs belong to the weapons
        if (_random.NextSingle() < delta * (busy ? 3 : 1.4f))
            Add(Kind.Smoke, place + Around(0.2f), Vector3.Up * Any(1.6f, 2.6f), busy ? 1.0f : 0.8f, busy ? 1.3f : 1.0f, Any(2.6f, 3.8f), Haze with { A = busy ? 0.55f : 0.38f });
    }

    /// <summary>The thin smoke of a stove where people live. It gives way to everything else.</summary>
    /// <param name="size">Larger for who looks from far away.</param>
    public void Hearth(Vector3 place, float delta, float size = 1)
    {
        if (_haze.Alive > MostHaze / 5 || _random.NextSingle() > delta * 2.4f) return;
        Add(Kind.Smoke, place + Around(0.1f), Vector3.Up * Any(1.2f, 1.9f) * size, 0.55f * size, 1.05f * size, Any(3.6f, 5.2f), Steam with { A = 0.55f });
    }

    /// <summary>The breath of a whale: a high plume that the wind takes. Call it every frame while it blows.</summary>
    public void Spout(Vector3 place, float delta)
    {
        for (float left = delta * 34; left > 0; left--) if (_random.NextSingle() < left) Add(Kind.Smoke, place + Around(0.2f), Vector3.Up * Any(3.5f, 6.5f) + Around(0.5f) + Wind * 0.5f, 0.45f, 1.7f, Any(1.1f, 2.0f), new Color(0.93f, 0.96f, 0.97f, 0.5f));
    }

    /// <summary>A small fire where people sit, with few sparks.</summary>
    public void Campfire(Vector3 place, float amount, float delta)
    {
        if (_random.NextSingle() < delta * 9 * amount) Add(Kind.Fire, place + Around(0.18f), Vector3.Up * Any(0.8f, 1.5f), Any(0.32f, 0.5f), 0.2f, Any(0.35f, 0.6f), Colors.White);
        if (_random.NextSingle() < delta * 1.2f * amount) Add(Kind.Smoke, place + Vector3.Up * 0.9f, Vector3.Up * Any(1.2f, 1.8f) + Wind * 0.2f, 0.35f, 0.9f, Any(2, 3.2f), Steam with { A = 0.22f });
        if (_random.NextSingle() < delta * 2 * amount) Add(Kind.Spark, place + Vector3.Up * 0.4f, Around(0.5f) + Vector3.Up * 2.6f, 0.035f, 0, Any(0.6f, 1.1f), Ember);
    }

    /// <summary>White steam out of a pipe near the ground.</summary>
    public void Vapour(Vector3 place, float delta, float amount)
    {
        if (_haze.Alive > MostHaze / 4 || _random.NextSingle() > delta * 5 * amount) return;
        Add(Kind.Smoke, place + Around(0.15f), Vector3.Up * Any(1.4f, 2.4f) + Around(0.3f), 0.35f, 1.1f, Any(1.0f, 1.8f), new Color(0.86f, 0.89f, 0.90f, 0.42f));
    }

    /// <summary>The small sparks of somebody who welds.</summary>
    public void Seam(Vector3 place, float delta)
    {
        if (_haze.Alive > MostHaze / 3) return;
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
}
