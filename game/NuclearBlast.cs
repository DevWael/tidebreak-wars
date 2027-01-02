using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The blast of the nuclear missile: a flash, a ball of fire that rises, a shock that runs over land and sea, and the
/// cloud. It follows the clock of the match, so it stands still when the match does.
/// </summary>
public sealed partial class NuclearBlast : Node3D
{
    private const int Cap = 170, Stem = 90, Surge = 90, All = Cap + Stem + Surge;
    public const float Lasts = 50;
    private readonly record struct Puff(float Angle, float Phase, float Far, float Size, float Seed);

    private readonly Puff[] _puffs = new Puff[All];
    private readonly MultiMesh _cloud;
    private readonly OmniLight3D _light = new() { OmniRange = 420, OmniAttenuation = 0.45f, LightColor = new Color("ffb070"), ShadowEnabled = false, LightSpecular = 0.2f, ShadowBias = 0.15f, ShadowNormalBias = 1.5f, ShadowBlur = 0.4f };
    private readonly NuclearSky _sky;
    private readonly Spot _shock;
    private Vector3 _place;
    private readonly float _size;
    private float _born;
    private bool _wet;
    private readonly bool _pale;
    /// <summary>The missile of the silo: its light is yellow-green and its cloud the colour of a bruise. The great bomb, as large as it is, is only fire and soot.</summary>
    public bool Sick { get; set; }
    private Color Tone(Color pale, Color sick, Color fire) => _pale ? pale : Sick ? sick : fire;
    private readonly MultiMeshInstance3D _body;
    private readonly Effects _effects;
    private readonly Terrain _terrain;
    private float _torn, _flung;
    private bool _sent;
    // Far puffs are drawn before near ones, or the cloud has no depth.
    private readonly List<(float Far, Transform3D Where, Color Colour, Color Kind)> _drawn = new(All);

    /// <param name="born">The second of the match in which it hit.</param>
    /// <param name="size">1 for a blast of 64 m.</param>
    /// <param name="pale">Blue-white light and a white cloud, not fire and soot: so one sees which weapon it was.</param>
    public NuclearBlast(Terrain terrain, Effects effects, Vector3 place, float size, float born, bool wet, bool pale = false)
    {
        _pale = pale;
        (_place, _size, _born, _wet, _effects, _terrain) = (place, size, born, wet, effects, terrain);
        var random = new Random((int)(place.X * 31 + place.Z));
        for (int n = 0; n < All; n++) _puffs[n] = new Puff(random.NextSingle() * Mathf.Tau, random.NextSingle() * Mathf.Tau, Mathf.Sqrt(random.NextSingle()), 0.75f + 0.5f * random.NextSingle(), random.NextSingle());
        _cloud = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = Effects.PuffPaint() }, InstanceCount = All, VisibleInstanceCount = 0 };
        AddChild(_body = new MultiMeshInstance3D { Multimesh = _cloud, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(place - new Vector3(150, 20, 150), new Vector3(300, 220, 300)) });
        AddChild(_shock = new Spot(terrain, Spot.Kind.Shock, new Color(pale ? "d5e8ff" : "ffe9cf")));
        AddChild(_light);
        AddChild(_sky = new NuclearSky(size, random.Next(1000)));
    }

    /// <summary>Making one takes long, so it is made while its missile still flies: unseen, and once drawn, so that nothing is new when it hits.</summary>
    public static NuclearBlast Ahead(Terrain terrain, Effects effects, Vector3 place, float size, bool pale, float now)
    {
        var made = new NuclearBlast(terrain, effects, place, size, now, true, pale) { Visible = false, _sent = true };
        made.Show(now + 0.3f, -100, place + new Vector3(0, 90, 60), 0);
        made._sent = false;
        return made;
    }

    /// <summary>It hits.</summary>
    public void Strike(Vector3 place, float born, bool wet)
    {
        (_place, _born, _wet, Visible) = (place, born, wet, true);
        _body.CustomAabb = new Aabb(place - new Vector3(150, 20, 150), new Vector3(300, 220, 300));
    }

    private static float Grow(float from, float to, float age, float time) => to + (from - to) * Mathf.Exp(-age / time);

    /// <summary>How bright the flash is on the screen, 0 to 1.</summary>
    public static float FlashAt(float age) => age < 0 ? 0 : age < 0.12f ? 1 : Mathf.Exp(-(age - 0.12f) / 0.55f);

    /// <summary>How much everything else looks dark beside its light, 0 to 1: that makes its shadows hard.</summary>
    public static float DazzleAt(float age) => age < 0 ? 0 : Mathf.SmoothStep(0, 0.1f, age) * Mathf.SmoothStep(3, 0.9f, age);

    /// <summary>Returns false when nothing is left of it.</summary>
    public bool Show(float now, float level, Vector3 eye, float delta)
    {
        float age = now - _born;
        if (age > Lasts) return false;
        float s = _size, high = Grow(4, 88, age, 4.2f) * s, foot = Math.Max(_place.Y, level);
        float opens = _pale ? Mathf.Lerp(1, 0.07f, Mathf.SmoothStep(6, 14, age)) : Mathf.Lerp(1, 0.19f, Mathf.SmoothStep(8, 17, age)); // it has been seen, and under it the battle goes on
        Vector3 root = new(_place.X, foot, _place.Z), wind = new(1.5f * Math.Max(0, age - 4), 0, 0.55f * Math.Max(0, age - 4));
        float gone = Mathf.SmoothStep(24, Lasts, age), heat = Mathf.Exp(-age / 4.2f), glows = Mathf.Exp(-age / 14);

        // White at first, and so near the ground that everything throws a long hard shadow. The shadows cost a lot, so only for the first seconds.
        _light.Position = root + Vector3.Up * (19 + high * 0.5f);
        _light.LightEnergy = (Settings.Has(Habit.BrightFlashes) ? 95 : 25) * Mathf.Exp(-age / 1.0f) + 9 * Mathf.Exp(-age / 4);
        _light.LightColor = new Color(_pale ? "e6f1ff" : "fff3e2").Lerp(new Color(_pale ? "86b4ff" : Sick ? "e2f07a" : "ff9a52"), Mathf.SmoothStep(0.3f, 2.4f, age));
        _light.Visible = _light.LightEnergy > 0.05f;
        _light.ShadowEnabled = age < 3 && Video.Get(Setting.Shadows) >= 3;

        float run = Shock.Run(1, age);
        if (!_sent)
        {
            _sent = true;
            if (age < 1) Shock.Send(root, s);
            _terrain.Scenery?.Fell(_place, 88 * s, true, 88 * s / 110);
        }
        _sky.Position = root;
        _sky.Show(age, run * s, heat);
        _shock.Show(root, 0, 175 * s, level, age < 1.3f ? 0.95f * (1 - age / 1.3f) : 0, run * s);
        if (age < 1.1f)
            for (_torn += delta * 240; _torn > 1; _torn--)
            {
                float angle = GD.Randf() * Mathf.Tau;
                var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 at = root + way * run * s * (0.75f + 0.25f * GD.Randf());
                _effects.Tear(at, way, _terrain.Land.HeightAt(at.X, at.Z) < level - 0.2f);
            }
        if (age < 0.5f) for (_flung += delta * 90; _flung > 1; _flung--) _effects.Fling(root + Vector3.Up * 4, 70 * s);

        // Long after the cloud has gone up the ground under it still burns here and there.
        if (!_wet && age is > 2.5f and < 34)
            for (int n = 0; n < 9; n++)
            {
                float ends = 14 + 20 * _puffs[n].Seed, turn = _puffs[n].Angle, far = (9 + 44 * _puffs[n].Far) * s;
                if (age > ends) continue;
                Vector3 at = root + new Vector3(Mathf.Cos(turn) * far, 0, Mathf.Sin(turn) * far);
                at.Y = _terrain.Land.HeightAt(at.X, at.Z) + 1;
                if (at.Y > level + 0.8f) _effects.Burn(at, 0.95f * Mathf.SmoothStep(ends, ends - 8, age), delta);
            }

        _drawn.Clear();
        // The foot: dust that rolls outwards over the ground, and then the rising cloud pulls it back in.
        float pulled = Mathf.SmoothStep(3.4f, 11, age);
        for (int n = Cap + Stem; n < All; n++)
        {
            Puff p = _puffs[n];
            float reach = Mathf.Lerp(Grow(6, 62, age, 1.5f) * (0.55f + 0.45f * p.Far), 7 + 13 * p.Far, pulled) * s, size = Grow(3, 11, age, 2.2f) * s * p.Size * (1 - 0.35f * pulled), thin = Mathf.SmoothStep(8, 19, age + 4 * p.Seed);
            if (thin >= 1) break;
            float round = p.Angle + 0.5f * pulled;
            Vector3 at = root + new Vector3(Mathf.Cos(round) * reach, size * 0.5f + 9 * s * pulled * pulled * (1 - p.Far), Mathf.Sin(round) * reach);
            Color dust = (_wet ? new Color(0.62f, 0.66f, 0.68f) : Sick ? new Color(0.205f, 0.185f, 0.095f) : new Color(0.21f, 0.155f, 0.10f)).Lerp(Tone(new Color(0.7f, 0.95f, 1.35f), new Color(1.05f, 0.95f, 0.24f), new Color(1.3f, 0.48f, 0.13f)), heat * heat * (1 - p.Far * 0.8f));
            Put(2, at + wind * 0.3f * (1 - pulled), size, dust with { A = 0.72f * (1 - thin) }, 0.18f + 0.6f * thin, p, age * 0.25f);
        }
        // The stem draws air and dust up into the cloud.
        for (int n = Cap; n < Cap + Stem; n++)
        {
            Puff p = _puffs[n];
            float up = (p.Phase / Mathf.Tau + age * 0.075f) % 1, wide = (5.6f + 12 * Mathf.Pow(1 - up, 4) + 4 * up * up) * s * Mathf.Min(1, 0.4f + age * 0.5f), size = (4.4f + 3.2f * up) * s * p.Size * Grow(0.6f, 1.25f, age, 5);
            Vector3 at = root + new Vector3(Mathf.Cos(p.Angle + age * 0.25f) * wide * p.Far, up * high * 0.97f, Mathf.Sin(p.Angle + age * 0.25f) * wide * p.Far) + wind * up;
            Color smoke = Tone(new Color(0.40f, 0.43f, 0.47f), new Color(0.165f, 0.160f, 0.095f), new Color(0.17f, 0.135f, 0.110f)).Lerp(Tone(new Color(0.75f, 1.15f, 1.9f), new Color(1.35f, 1.20f, 0.28f), new Color(1.7f, 0.62f, 0.16f)), Math.Max(heat * (0.4f + 0.6f * up), 0.35f * glows * up * p.Seed));
            Put(2, at, size, smoke with { A = 0.95f * (1 - gone) * opens }, 0.16f + 0.7f * gone, p, age * 0.2f);
        }
        // The cap is a ring that rolls: out over the top, down, and back in below.
        for (int n = 0; n < Cap; n++)
        {
            Puff p = _puffs[n];
            float roll = p.Phase - age * 1.15f / (1 + age * 0.09f), ring = (Grow(1, 19, age, 4.2f) + 0.30f * Math.Max(0, age - 4)) * s, tube = Grow(9, 11.5f, age, 4) * s * (0.35f + 0.65f * p.Far);
            float reach = ring + tube * Mathf.Cos(roll), size = Grow(6.5f, 10.5f, age, 5) * s * p.Size;
            Vector3 at = root + new Vector3(Mathf.Cos(p.Angle) * reach, high + tube * 0.62f * Mathf.Sin(roll) + 5 * s * Mathf.Cos(Math.Min(1.5f, reach / (32 * s))), Mathf.Sin(p.Angle) * reach) + wind;
            // Below and inside it still glows when the top has cooled down.
            float inside = Mathf.Clamp(0.5f - 0.5f * Mathf.Sin(roll) + 0.35f * (1 - p.Far), 0, 1), hot = Mathf.Clamp(heat * (0.35f + 1.1f * inside), 0, 1);
            if (!_pale && age < 7 && p.Seed < 1.15f * heat - 0.16f) { Put(1, at, size * 1.05f, Sick ? new Color(0.90f, 1.0f, 0.62f) : Colors.White, Mathf.Clamp(age / 10, 0.02f, 0.9f), p, age * 0.3f); continue; }
            // Long after that some hollows still shine from inside, dark red.
            float hollow = glows * Mathf.SmoothStep(0.22f, 0.85f, inside) * Mathf.SmoothStep(0.45f, 0.80f, p.Seed) * (0.8f + 0.2f * Mathf.Sin(age * 0.8f + p.Seed * 30));
            float top = Mathf.SmoothStep(-0.5f, 0.95f, Mathf.Sin(roll)) * (0.75f + 0.5f * p.Seed); // the light of the sky lies on its top
            Color smoke = Tone(new Color(0.20f, 0.23f, 0.28f), new Color(0.066f, 0.062f, 0.038f), new Color(0.070f, 0.052f, 0.045f)).Lerp(Tone(new Color(0.78f, 0.80f, 0.82f), new Color(0.52f, 0.51f, 0.34f), new Color(0.47f, 0.41f, 0.36f)), top).Lerp(Tone(new Color(0.9f, 1.5f, 2.6f), new Color(1.9f, 1.55f, 0.26f), new Color(2.3f, 0.70f, 0.13f)), Math.Max(hot * hot * (0.6f + 0.4f * hot), 1.0f * hollow));
            Put(2, at, size, smoke with { A = 0.96f * (1 - gone) * opens }, 0.14f + 0.72f * gone, p, age * 0.2f);
        }
        _drawn.Sort((a, b) => b.Far.CompareTo(a.Far));
        for (int n = 0; n < _drawn.Count; n++)
        {
            _cloud.SetInstanceTransform(n, _drawn[n].Where);
            _cloud.SetInstanceColor(n, _drawn[n].Colour);
            _cloud.SetInstanceCustomData(n, _drawn[n].Kind);
        }
        _cloud.VisibleInstanceCount = _drawn.Count;
        return true;

        void Put(int kind, Vector3 at, float size, Color colour, float part, in Puff p, float turned) =>
            _drawn.Add((at.DistanceSquaredTo(eye), new Transform3D(new Basis(Vector3.Right * size, Vector3.Up, Vector3.Back), at), colour, new Color(kind, part, p.Seed, p.Seed * 6.28f + turned * (p.Seed - 0.5f))));
    }
}
