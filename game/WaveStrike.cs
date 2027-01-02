using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The High Dam: its gates open, the sea swells up, and a wall of water runs over everything low in its way.</summary>
public sealed partial class WaveStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const int Columns = 56;
    private const float Swells = 4.5f, Drains = 3.5f, Lies = 14;  // seconds before the first hit and after the last

    private static readonly ArrayMesh _sheet = MakeSheet();
    private static readonly (Shader Shader, Texture2D Foam, CompressedTexture2DArray Waves) _look = (GD.Load<Shader>("res://wave.gdshader"), GD.Load<Texture2D>("res://assets/terrain/foam.webp"), GD.Load<CompressedTexture2DArray>("res://assets/terrain/waves.webp"));
    /// <summary>What all waves share, made while the match loads.</summary>
    public static void Warm() => _ = _sheet.GetSurfaceCount() + (_look.Waves == null ? 1 : 0);
    internal static ArrayMesh Sheet => _sheet;
    internal static CompressedTexture2DArray Waves => _look.Waves;
    private readonly float[] _stops = new float[Columns];
    private readonly bool[] _broken = new bool[Columns];
    private ShaderMaterial? _water;
    private MeshInstance3D? _wave;
    private WaveDrift? _drift;
    private float _spray;
    private bool _felt;

    /// <summary>Fine at the front and coarse behind it. x is along the way, z from -1 to 1 across.</summary>
    private static ArrayMesh MakeSheet()
    {
        var rows = new List<float>();
        for (float at = 13, step = 0.45f; at > -118; at -= step) { rows.Add(at); if (at < -8) step = Math.Min(step * 1.12f, 5); }
        const int across = 72;
        var points = new Vector3[rows.Count * (across + 1)];
        for (int r = 0; r < rows.Count; r++) for (int c = 0; c <= across; c++) points[r * (across + 1) + c] = new Vector3(rows[r], 0, c * 2f / across - 1);
        var corners = new List<int>();
        for (int r = 0; r < rows.Count - 1; r++)
            for (int c = 0; c < across; c++)
            {
                int a = r * (across + 1) + c, b = a + across + 1;
                corners.AddRange([a, a + 1, b, a + 1, b + 1, b]);
            }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = points;
        data[(int)Mesh.ArrayType.Normal] = points.Select(_ => Vector3.Up).ToArray();
        data[(int)Mesh.ArrayType.Index] = corners.ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        return mesh;
    }

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Power power = strike.Power;
        float hits = Seconds(strike.Start + power.Warning), since = at.Now - hits, lasts = Seconds(power.Lasts), length = power.Length / 1000f;
        Shake = 0;
        Opens = !over && at.Now - Seconds(strike.Start) > 0.8f;
        if (over && strike.Done == 0) return false; // called off
        if (Opens && strike.Source is { } dam && at.World.Alive[strike.From]) Pour(dam, BuildingModels.HeadingOf(strike.Turned), at.Delta);
        if (since < -Swells - 2) return true;
        Vector3 from = strike.Places[0], way = ((strike.Places[1] - from) with { Y = 0 }).Normalized(), side = new(-way.Z, 0, way.X);
        if (since < -Swells) { Prepare(strike, from, way, side, length); return true; } // before one sees anything of it, a little in each picture
        if (_wave == null) Begin(strike, from, way, side, length);
        float run = Math.Clamp(since * power.Speed * Tide.TicksPerSecond / 1000f, 0, length);
        float high = Match.HeightOfWave(power, (int)(run * 1000)) / 1000f;
        high *= Mathf.SmoothStep(-Swells, -0.2f, since) * Mathf.SmoothStep(lasts + Drains, lasts - 1.5f, since);
        _water!.Tell("run", run);
        _water.Tell("level", at.Level);
        _water.Tell("height", high);
        _water.Tell("thin", Mathf.SmoothStep(lasts + Drains * 0.4f, lasts + Drains, since));
        if (since > 0 && since < 1 && !over && !_felt) { _felt = true; Shock.Send(from, 0.4f, hot: false); }
        if (since > -1.5f && since < lasts) Break(from, way, side, power.Outer / 1000f, run, high, at);
        Vector3 front = from + way * run;
        if (since > 0 && !over) Soak(from, way, side, power.Outer / 1000f, run, at);
        Vector3 off = at.Focus - front;
        float near = Math.Max(0, 1 - new Vector2(Math.Max(0, Math.Abs(off.Dot(side)) - power.Outer / 1000f), off.Dot(way)).Length() / 130);
        if (since > 0 && since < lasts) Shake = 0.55f * near;
        _drift!.Show(from, way, side, power.Outer / 1000f, run, since > lasts ? 0 : high, at.Level, at.Now, Mathf.SmoothStep(lasts + Lies, lasts + Lies - 2.5f, since) * Mathf.SmoothStep(-1.5f, 0, since), at.World,
            across => _stops[Math.Clamp((int)((across * 1000 / power.Outer + 1) / 2 * Columns), 0, Columns - 1)]);
        _wave!.Visible = since < lasts + Drains;
        return since < lasts + Lies;
    }

    private int _measured; // so many strips are known
    private int[]? _tops;  // how high it stands, for each 2 m of its way

    /// <summary>High ground stops it. That is worked out once for each strip of the wave, in the same way as the rules do it.</summary>
    private void Measure(StrikeState strike, Vector3 from, Vector3 way, Vector3 side, float length, int until)
    {
        Power power = strike.Power;
        _tops ??= [.. Enumerable.Range(0, (int)(length / 2) + 1).Select(n => Match.TopOfWave(Terrain.Tides, power, strike.Start + power.Warning + n * 2000 / power.Speed, n * 2000))];
        for (; _measured < Math.Min(until, Columns); _measured++)
        {
            Vector3 strip = from + side * (((_measured + 0.5f) * 2 / Columns - 1) * power.Outer / 1000f);
            int n = 0;
            while (n < _tops.Length && strip + way * (n * 2) is var place && Terrain.Land.HeightAt(place.X, place.Z) * 1000 <= _tops[n] + 400) n++;
            _stops[_measured] = n < _tops.Length ? n * 2 : length + 40;
        }
    }

    /// <summary>One thing in each picture: the water, what it carries, and then the ground that stops it, strip by strip.</summary>
    private void Prepare(StrikeState strike, Vector3 from, Vector3 way, Vector3 side, float length)
    {
        if (_water == null) Paint();
        else if (_drift == null) Drift(strike, length);
        else Measure(strike, from, way, side, length, _measured + 2);
    }

    private void Paint()
    {
        if (_water != null) return;
        Terrain.Teach(_water = new ShaderMaterial { Shader = _look.Shader, RenderPriority = 1 });
    }

    private void Drift(StrikeState strike, float length)
    {
        if (_drift == null) AddChild(_drift = new WaveDrift(Terrain, strike.Start, length, strike.Power.Outer / 1000f));
    }

    private void Begin(StrikeState strike, Vector3 from, Vector3 way, Vector3 side, float length)
    {
        Power power = strike.Power;
        Measure(strike, from, way, side, length, Columns);
        var picture = Image.CreateEmpty(Columns, 1, false, Image.Format.Rf);
        for (int c = 0; c < Columns; c++) picture.SetPixel(c, 0, new Color(_stops[c], 0, 0));
        Paint();
        _water!.Tell("stops", Handed.Texture(picture));
        _water.Tell("foam_map", _look.Foam);
        _water.Tell("waves", _look.Waves);
        _water.Tell("start", from);
        _water.Tell("flood", 1.7f);
        _water.Tell("wall", 8.5f);
        _water.Tell("ahead", new Vector2(way.X, way.Z));
        _water.Tell("half_wide", power.Outer / 1000f);
        Drift(strike, length);
        AddChild(_wave = new MeshInstance3D { Mesh = _sheet, MaterialOverride = _water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-100, -20, -100), new Vector3(Terrain.Land.MapWide + 200, 60, Terrain.Land.MapHigh + 200)) });
    }

    /// <summary>Spray along the crest and at the foot, and fountains where it runs against a cliff.</summary>
    private void Break(Vector3 from, Vector3 way, Vector3 side, float half, float run, float high, in Moment at)
    {
        for (_spray += at.Delta * 95; _spray > 1; _spray--)
        {
            int c = GD.RandRange(2, Columns - 3);
            float across = ((c + GD.Randf()) * 2 / Columns - 1) * half;
            if (run > _stops[c] + 3) continue;
            Vector3 place = from + way * (run - 3) + side * across;
            float ground = Terrain.Land.HeightAt(place.X, place.Z);
            if (!at.World.Knows(place)) continue;
            if (GD.Randf() < 0.5f) Effects.Foaming(place with { Y = Math.Max(at.Level + high * 1.35f, ground + 4) }, way * 11 + Vector3.Up * 6, 2.3f);
            else Effects.Foaming((place + way * 4) with { Y = Math.Max(ground, at.Level) + 0.6f }, way * 10 + Vector3.Up * 8, 2.3f);
        }
        for (int c = 1; c < Columns - 1; c++)
        {
            if (_broken[c] || run < _stops[c] - 1) continue;
            _broken[c] = true;
            Vector3 place = from + way * _stops[c] + side * (((c + 0.5f) * 2 / Columns - 1) * half);
            if (at.World.Knows(place)) for (int n = 0; n < 5; n++) Effects.Foaming(place with { Y = at.Level + high * 0.7f }, way * 3 + Vector3.Up * (9 + 3 * n), 2.4f);
        }
    }

    /// <summary>Mist stands over the front, and all land that it runs over stays wet and brown for a long while.</summary>
    private void Soak(Vector3 from, Vector3 way, Vector3 side, float half, float run, in Moment at)
    {
        for (; _soaked < run - 4; _soaked += 11)
            for (float across = -half + 9; across < half; across += 15)
            {
                int c = Math.Clamp((int)((across / half + 1) / 2 * Columns), 0, Columns - 1);
                if (_soaked > _stops[c]) continue;
                Vector3 place = from + way * (_soaked + 6 * GD.Randf()) + side * (across + 9 * GD.Randf() - 5);
                float ground = Terrain.Land.HeightAt(place.X, place.Z);
                if (at.World.Knows(place)) Plumes.Puff(Plumes.Of.Spray, place with { Y = Math.Max(ground, at.Level) + 7 }, way * 9 + Vector3.Up * 5, 4.5f, 2.6f, 2.6f, Plumes.Foam with { A = 0.34f });
                // At its sides it reaches a little further here and there, or it would look like a carpet.
                bool rim = Math.Abs(across) > half - 16;
                if (rim && GD.Randf() < 0.4f) continue;
                if (ground > at.Level - 0.3f) Marks.Burn(StrikeMarks.Kind.Mud, rim ? place - side * Math.Sign(across) * 4 : place, rim ? 7 + 9 * GD.Randf() : 12 + 4 * GD.Randf(), at.Now, 95);
            }
    }

    /// <summary>Water shoots out under the gates of the dam.</summary>
    private void Pour(Vector3 dam, float heading, float delta)
    {
        var turn = new Basis(Vector3.Up, heading);
        for (_pour += delta * 60; _pour > 1; _pour--)
            Effects.Foaming(dam + turn * new Vector3((GD.RandRange(0, 3) - 1.5f) * 5.2f + GD.Randf() * 2 - 1, 2.2f, 2.6f), turn * new Vector3(0, 1.5f, 11), 1.1f);
    }

    private float _pour, _soaked;
}
