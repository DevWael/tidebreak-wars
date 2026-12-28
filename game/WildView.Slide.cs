using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The side of a mountain falls into the sound: stones that roll, dust and snow in the air, fountains, and a round wave.
public sealed partial class WildView
{
    private const int Boulders = 230;

    private sealed class SlideLook
    {
        public MultiMesh Stones = null!;
        public (Vector3 To, float When, float Size, float Seed)[] Rests = [];
        public MeshInstance3D Wave = null!;
        public ShaderMaterial Water = null!;
        public bool Fell;
    }

    private void DrawSlide(Seen seen, float now, float level)
    {
        SlideLook look = seen.Slide ??= MakeSlide(seen);
        float since = now - seen.From;
        Pebbles(seen, now);
        Roll(seen, look, since);
        Dust(seen, since, level);
        Surge(seen, look, now, level);
        // What grows in the way is gone before the stones are there.
        if (since > 0 && !look.Fell) { look.Fell = true; foreach ((Vector3 place, float _) in seen.Lava!.Field.Where((_, n) => n % 9 == 0)) _terrain.Scenery?.Fell(place, 7, true, 0.4f); }
        if (since < -1) look.Fell = false;
    }

    private SlideLook MakeSlide(Seen seen)
    {
        var look = new SlideLook();
        (Vector3 Place, float When)[] field = seen.Lava!.Field;
        look.Rests = [.. Enumerable.Range(0, Math.Min(Boulders, field.Length)).Select(n => (field[n].Place, field[n].When, 0.55f + 1.9f * Mathf.Pow(Luck(n, 0.31f), 3), Luck(n, 0.77f)))];
        look.Stones = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = UnitModels.LoadLevels("res://assets/scenery/boulder.glb")[1], InstanceCount = look.Rests.Length, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = look.Stones, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, MaterialOverride = Scenery.Paint("boulder"), CustomAabb = new Aabb(seen.Peak - new Vector3(300, 60, 300), new Vector3(600, 160, 600)) });
        look.Water = new ShaderMaterial { Shader = GD.Load<Shader>("res://surge.gdshader"), RenderPriority = 1 };
        _terrain.Teach(look.Water);
        look.Water.SetShaderParameter("foam_map", GD.Load<Texture2D>("res://assets/terrain/foam.webp"));
        // High ground stops it, as in the rules: worked out once for each way around.
        const int ways = 180;
        float sea = _terrain.Tides.Level(seen.One.From) / 1000f, reach = seen.One.Reach / 1000f;
        var stops = Image.CreateEmpty(ways, 1, false, Image.Format.Rf);
        for (int n = 0; n < ways; n++)
        {
            float angle = (n + 0.5f) / ways * Mathf.Tau, stop = reach + 200;
            for (float far = 34; far < reach + 60; far += 2)
            {
                if (_terrain.Land.HeightAt(seen.One.X / 1000f + Mathf.Cos(angle) * far, seen.One.Y / 1000f + Mathf.Sin(angle) * far) <= sea + Match.WaveHigh(seen.One, (int)(Math.Min(far, reach - 1) * 1000)) / 1000f + 0.4f) continue;
                stop = far + 3;
                break;
            }
            stops.SetPixel(n, 0, new Color(stop, 0, 0));
        }
        look.Water.SetShaderParameter("stops", Handed.Texture(stops));
        look.Water.SetShaderParameter("middle", new Vector3(seen.One.X / 1000f, 0, seen.One.Y / 1000f));
        AddChild(look.Wave = new MeshInstance3D { Mesh = RingSheet(), MaterialOverride = look.Water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-3000, -50, -3000), new Vector3(9000, 200, 9000)), Visible = false });
        return look;
    }

    private static ArrayMesh RingSheet()
    {
        const int around = 128;
        float[] rows = [7, 5, 3.6f, 2.4f, 1.4f, 0.5f, -0.6f, -2, -4, -7, -11, -17, -26, -40, -55, -70];
        var points = new Vector3[rows.Length * (around + 1)];
        var corners = new List<int>();
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c <= around; c++)
            {
                points[r * (around + 1) + c] = new Vector3(rows[r], 0, c / (float)around);
                if (r + 1 == rows.Length || c == around) continue;
                int a = r * (around + 1) + c, b = a + around + 1;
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

    /// <summary>The first signs: a little snow and dust runs down the side of the mountain, again and again, and each time more.</summary>
    private void Pebbles(Seen seen, float now)
    {
        if (now > seen.From + 1) return;
        float near = Mathf.SmoothStep(seen.Told, seen.From, now);
        for (int n = 0, all = Some(46); n < all; n++)
        {
            const float life = 7;
            float age = (now / life + Luck(n, 0.41f)) % 1, born = now - age * life;
            if (born < seen.Told || Luck((int)(born / life) * 13 + n, 0.63f) > 0.35f + 0.65f * near) continue;
            Vector3 at = AlongSlide(seen, age * 3.4f) + new Vector3((Luck(n, 0.2f) - 0.5f) * 26, 0, (Luck(n, 0.9f) - 0.5f) * 26);
            at.Y = _terrain.Land.HeightAt(at.X, at.Z) + 1.5f;
            _ash.Cloud(at, 2.0f + (3 + 4 * near) * age, new Color(0.60f, 0.61f, 0.62f, 0.60f * Mathf.SmoothStep(0, 0.1f, age) * Mathf.SmoothStep(1, 0.4f, age)), Luck(n, 0.5f), n, 0, 0.6f);
        }
    }

    /// <summary>Where the front of the main stream is, so many seconds after it broke off.</summary>
    private static Vector3 AlongSlide(Seen seen, float since)
    {
        Bend[] way = seen.Plan.Streams[0];
        int n = 0;
        while (n + 2 < way.Length && way[n + 1].Second < since) n++;
        float part = Mathf.Clamp((since - way[n].Second) / Math.Max(1, way[n + 1].Second - way[n].Second), 0, 1);
        return new Vector3(Mathf.Lerp(way[n].X, way[n + 1].X, part), Mathf.Lerp(way[n].Top, way[n + 1].Top, part) / 100f, Mathf.Lerp(way[n].Z, way[n + 1].Z, part));
    }

    /// <summary>Each stone rolls and jumps down to where it will lie.</summary>
    private static void Roll(Seen seen, SlideLook look, float since)
    {
        float lasts = seen.Until - seen.From;
        look.Stones.VisibleInstanceCount = since > 0 ? look.Rests.Length : 0;
        if (since <= 0) return;
        for (int n = 0; n < look.Rests.Length; n++)
        {
            (Vector3 to, float when, float size, float seed) = look.Rests[n];
            float whole = when + 0.4f + 2.2f * seed, part = Mathf.Clamp(since / whole, 0, 1);                    // it stops a little after the front
            Vector3 front = AlongSlide(seen, part * when), at = front.Lerp(to, Mathf.SmoothStep(0.35f, 1, part));
            float hop = Math.Abs(Mathf.Sin(part * (5 + 7 * seed) * Mathf.Pi)) * (3.5f + 5 * seed) * (1 - part);
            at.Y += hop + size * 0.25f;
            // Where tanks will drive the large ones sink in when the ground settles: nobody drives through a rock.
            if (to.Y < 9.5f) at.Y -= Mathf.SmoothStep(lasts - 12, lasts, since) * size * 4.5f;
            float turn = part * (14 + 20 * seed) + seed * 9;
            var basis = new Basis(new Vector3(Mathf.Sin(seed * 40), 0.3f, Mathf.Cos(seed * 40)).Normalized(), turn).Scaled(Vector3.One * size * (since <= 0 ? 0 : 1));
            look.Stones.SetInstanceTransform(n, new Transform3D(basis, at));
        }
    }

    /// <summary>Snow and dust stand over it like a cloud, and where it falls into the sea the water jumps up.</summary>
    private void Dust(Seen seen, float since, float level)
    {
        if (since is < 0 or > 34) return;
        (Vector3 Place, float When)[] field = seen.Lava!.Field;
        for (int n = 0, all = Math.Min(field.Length, Some(250)); n < all; n++)
        {
            (Vector3 place, float when) = field[n * 7 % field.Length];
            float age = (since - when) / (5.5f + 7 * Luck(n, 0.3f));
            if (age is <= 0 or >= 1) continue;
            bool dry = _terrain.Land.HeightAt(place.X, place.Z) > level;
            float grow = 1 - Mathf.Pow(1 - age, 2.6f);
            Vector3 at = place + new Vector3((Luck(n, 0.1f) - 0.5f) * 84 * grow, 2 + (5 + 13 * Luck(n, 0.7f)) * grow, (Luck(n, 0.5f) - 0.5f) * 62 * grow);
            Color colour = new Color(0.30f, 0.265f, 0.235f).Lerp(new Color(0.72f, 0.74f, 0.77f), Mathf.SmoothStep(0.35f, 0.9f, Luck(n, 0.83f)));
            _ash.Cloud(at, 3.5f + 12 * grow, colour with { A = 0.62f * Mathf.SmoothStep(0, 0.03f, age) * Mathf.SmoothStep(1, 0.12f, age) }, Luck(n, 0.2f), n + age, 0, 0.75f);
        }
        // Fountains.
        foreach (((Vector3 place, float when), int n) in seen.Lava.Shore.Select((s, n) => (s, n)))
        {
            float age = (since - when) / 3.4f;
            if (n % 3 != 0 || age is <= 0 or >= 1) continue;
            float up = (22 + 26 * Luck(n, 0.37f)) * 4 * age * (1 - age * 0.94f) * 0.62f;
            Vector3 aside = new Vector3(Luck(n, 0.61f) - 0.5f, 0, Luck(n, 0.23f) - 0.5f) * 34 * age;
            _ash.Cloud(new Vector3(place.X, level + up, place.Z) + aside, 3 + 8 * age, new Color(0.86f, 0.90f, 0.93f, 0.92f * Mathf.SmoothStep(1, 0.45f, age)), Luck(n, 0.9f), n * 2 + age * 2, 0, 0.9f);
        }
    }

    private void Surge(Seen seen, SlideLook look, float now, float level)
    {
        float tick = now * Tide.TicksPerSecond;
        int run = Match.WaveRun(seen.One, (int)tick);
        float runs = (tick - (int)tick) * (Match.WaveRun(seen.One, 1) - Match.WaveRun(seen.One, 0)) / 1000f + run / 1000f;
        look.Wave.Visible = run > 0 && runs < seen.One.Reach / 1000f + 60;
        if (!look.Wave.Visible) return;
        float high = run < seen.One.Reach ? Match.WaveHigh(seen.One, run) / 1000f : 1.2f * Mathf.SmoothStep(seen.One.Reach / 1000f + 60, seen.One.Reach / 1000f, runs);
        look.Water.SetShaderParameter("run", runs);
        look.Water.SetShaderParameter("height", high * 1.35f);
        look.Water.SetShaderParameter("level", level);
    }
}
