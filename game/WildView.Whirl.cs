using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A whirlwind over the reef: a turning hose of water, open at the top so that one looks into it, foam in arms around its foot,
// and all that it carries with it.
public sealed partial class WildView
{
    private const float HoseHigh = 88, Reaches = 58;

    private sealed class WhirlLook
    {
        public ShaderMaterial Hose = null!, Sea = null!;
        public MeshInstance3D Body = null!, Plate = null!;
        public Vector2 Lean;
    }

    private static Vector3 WayOf(Seen seen, float now)
    {
        float tick = now * Tide.TicksPerSecond;
        (int ax, int ay) = seen.One.At((int)tick);
        (int bx, int by) = seen.One.At((int)tick + 1);
        float part = tick - (int)tick;
        return new Vector3(Mathf.Lerp(ax, bx, part), 0, Mathf.Lerp(ay, by, part)) / 1000;
    }

    private void DrawWhirl(Seen seen, float now, float level)
    {
        WhirlLook look = seen.Whirl ??= MakeWhirl();
        float since = now - seen.From, lasts = seen.Rocks - seen.From;
        // Long before it stands there the sea turns at that place, first slowly.
        float turns = Mathf.SmoothStep(seen.Told + 2, seen.From, now) * Mathf.SmoothStep(lasts + 4, lasts - 5, since);
        float grown = Mathf.SmoothStep(-9, 3, since) * Mathf.SmoothStep(lasts + 3, lasts - 5, since);
        look.Body.Visible = grown > 0.01f;
        look.Plate.Visible = turns > 0.01f;
        if (turns <= 0.01f) return;
        Vector3 at = WayOf(seen, now), next = WayOf(seen, now + 2);
        float bed = _terrain.Land.HeightAt(at.X, at.Z), dry = Mathf.SmoothStep(level - 0.2f, level + 0.6f, bed);
        at.Y = Math.Max(bed, level);
        seen.Heart = at;
        var goes = new Vector2(next.X - at.X, next.Z - at.Z);
        look.Lean = look.Lean.Lerp(-goes * 1.3f, 0.05f);
        look.Hose.SetShaderParameter("foot", at);
        look.Hose.SetShaderParameter("lean", -goes * 1.6f);
        look.Hose.SetShaderParameter("grown", grown);
        look.Hose.SetShaderParameter("now", now);
        look.Plate.Position = at + Vector3.Up * 0.45f;
        look.Plate.Scale = Vector3.One * Mathf.Lerp(0.55f, 1, grown);
        look.Sea.SetShaderParameter("now", now * (0.45f + 0.55f * grown));
        look.Sea.SetShaderParameter("strong", turns);
        look.Sea.SetShaderParameter("dry", dry);
        Vector3 At(float round, float wide, float up) => at + new Vector3(Mathf.Cos(round) * wide, up, Mathf.Sin(round) * wide) - new Vector3(goes.X, 0, goes.Y) * 1.6f * up * up / HoseHigh / HoseHigh;
        // Spray, or sand where it goes over dry reef, is torn up around the foot.
        for (int n = 0, all = Some(230); n < all; n++)
        {
            float life = 1.6f + 1.5f * Luck(n, 0.4f), age = (now / life + Luck(n, 0.13f)) % 1, seed = Luck(n, 0.71f);
            float round = seed * Mathf.Tau + now * 2.6f + age * 3.2f, wide = Mathf.Lerp(24 + 16 * seed, 7 + 5 * seed, Mathf.Sqrt(age)), up = 2 + 30 * age * age * (0.5f + seed);
            Color white = new Color(0.80f, 0.86f, 0.88f).Lerp(new Color(0.50f, 0.42f, 0.30f), dry);
            _ash.Cloud(At(round, wide, up), 2.6f + 5.5f * age, white with { A = 0.66f * grown * Mathf.SmoothStep(0, 0.15f, age) * Mathf.SmoothStep(1, 0.35f, age) }, seed, round, 0, 0.55f);
        }
        // The hose itself: ropes of cloud that wind up, narrow and white at the foot, wide and dark at the top.
        for (int n = 0, all = Some(420); n < all; n++)
        {
            const float life = 7.5f;
            float seed = Luck(n, 0.37f), age = (now / life + Luck(n, 0.11f)) % 1, part = 0.02f + 0.98f * Mathf.Pow(age, 0.85f);
            int rope = n % 5;
            float round = rope * Mathf.Tau / 5 + part * 5.2f + now * 1.9f + 0.7f * (seed - 0.5f), wide = 3.2f + 27 * Mathf.Pow(part, 1.7f) + 2.4f * (Luck(n, 0.67f) - 0.5f) * (1 + 3 * part);
            float shade = 0.5f - 0.5f * Mathf.Cos(round + 2.3f);                              // the side to the sun is brighter
            Color cloud = new Color(0.74f, 0.79f, 0.81f).Lerp(new Color(0.27f, 0.315f, 0.345f), Mathf.Clamp(part * 1.15f - 0.05f, 0, 1)) * (0.62f + 0.55f * shade);
            _ash.Cloud(At(round, wide, part * HoseHigh * grown), 2.7f + 7.5f * part, cloud with { A = 0.90f * grown * Mathf.SmoothStep(0, 0.05f, age) * Mathf.SmoothStep(1, 0.55f, age) }, seed, round * 1.3f, 0, 0.8f);
        }
        // Planks, palms and fish: small dark pieces that go up and round.
        for (int n = 0, all = Some(70); n < all; n++)
        {
            float life = 5 + 4 * Luck(n, 0.9f), age = (now / life + Luck(n, 0.33f)) % 1, seed = Luck(n, 0.57f), round = seed * Mathf.Tau + now * (3.4f - 1.6f * age);
            float up = 3 + (HoseHigh - 12) * age * seed, wide = 7 + 26 * Mathf.Pow(up / HoseHigh, 1.6f) + 5 * seed;
            _ash.Cloud(At(round, wide, up), 0.45f + 0.6f * seed, new Color(0.07f, 0.05f, 0.035f, 0.95f * grown), seed, round * 3, 0, 1);
        }
    }

    private WhirlLook MakeWhirl()
    {
        var look = new WhirlLook
        {
            Hose = new ShaderMaterial { Shader = GD.Load<Shader>("res://whirl.gdshader"), RenderPriority = 3 },
            Sea = new ShaderMaterial { Shader = GD.Load<Shader>("res://swirl.gdshader"), RenderPriority = 1 },
        };
        look.Hose.SetShaderParameter("lumps_map", Effects.LumpsMap);
        look.Hose.SetShaderParameter("high", HoseHigh);
        look.Sea.SetShaderParameter("lumps_map", Effects.LumpsMap);
        look.Sea.SetShaderParameter("foam_map", GD.Load<Texture2D>("res://assets/terrain/foam.webp"));
        AddChild(look.Body = new MeshInstance3D { Mesh = HoseSheet(), MaterialOverride = look.Hose, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-3000, -50, -3000), new Vector3(9000, 400, 9000)), Visible = false });
        AddChild(look.Plate = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(Reaches * 2, Reaches * 2) }, MaterialOverride = look.Sea, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        return look;
    }

    private static ArrayMesh HoseSheet()
    {
        const int around = 44, rows = 40;
        var points = new List<Vector3>();
        var corners = new List<int>();
        for (int layer = 0; layer < 2; layer++)
        {
            int first = points.Count;
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= around; c++)
                {
                    points.Add(new Vector3(c / (float)around, r / (float)rows, layer));
                    if (r == rows || c == around) continue;
                    int a = first + r * (around + 1) + c, b = a + around + 1;
                    corners.AddRange([a, a + 1, b, a + 1, b + 1, b]);
                }
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        data[(int)Mesh.ArrayType.Normal] = points.Select(_ => Vector3.Up).ToArray();
        data[(int)Mesh.ArrayType.Index] = corners.ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        return mesh;
    }
}
