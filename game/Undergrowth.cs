using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Grass, flowers, ferns and corn from near. From the usual height a blade is smaller than a point of the screen, so there is
/// nothing of it then and it costs nothing. Nothing is worked out for a map: undergrowth.gdshader looks at the ground itself.
/// </summary>
public partial class Undergrowth : Node3D
{
    private const float Square = 124; // m
    private const float Near = 95, Gone = 150; // zoom: all of it, and nothing any more
    private const float TurfSquare = 52, TurfNear = 34, TurfGone = 52; // the short grass, in m and zoom
    private const float EarsSquare = 37, EarsNear = 24, EarsGone = 36; // corn with stems and ears
    private int _turf = -1, _corn = -1, _ears = -1;
    private const int Most = 24, Numbers = 20; // things that press it down, and numbers of one plant: see Planting
    // How thick each of the sixteen materials of the ground carries it: sand, grass, rock, wet sand, mud, ripples, soil, meadow, snow, ice, forest, paving, desert, gravel, salt, jungle.
    private static readonly float[] Grass = [0, 0.95f, 0.04f, 0, 0, 0, 0.12f, 1.0f, 0, 0, 0.50f, 0, 0.03f, 0.05f, 0, 0.75f];
    private static readonly float[] Fern = [0, 0.05f, 0, 0, 0, 0, 0, 0.04f, 0, 0, 0.60f, 0, 0, 0, 0, 0.60f];
    private static readonly float[] Flower = [0, 0.75f, 0, 0, 0, 0, 0, 0.95f, 0, 0, 0.1f, 0, 0, 0, 0, 0.2f];

    public static readonly string[] Kinds = ["grass", "fern", "flowers"];

    private readonly List<(MultiMesh Group, ShaderMaterial Paint)> _layers = [];
    private readonly Vector4[] _things = new Vector4[Most];
    private readonly List<(float Far, Vector4 Thing)> _found = [];

    /// <summary>Whether anything of it can be seen now.</summary>
    public bool Shows => Visible;

    public Undergrowth(Terrain terrain)
    {
        Visible = false;
        // A quiet map has flowers of two colours, and not of all.
        int hue = terrain.Land.Id.Sum(c => c) % 3;
        Layer("grass", 0, Sizes[0], Grass, 0, 0.88f);
        Layer("grass", 1, Sizes[1], Grass, 0, 0.82f);
        Turf();
        Layer("fern", 0, Sizes[2], Fern, 0, 0.35f);
        Layer("flowers", hue, Sizes[3], Flower, 1, 0.85f);
        Layer("flowers", hue + 1, Sizes[4], Flower, 1, 0.85f);
        if (terrain.Land.Worked.Fields.Any(f => f.Crop is Game.Crop.Wheat or Game.Crop.Rape or Game.Crop.Rice or Game.Crop.RiceGold or Game.Crop.Young or Game.Crop.Stubble or Game.Crop.Greens or Game.Crop.Clover or Game.Crop.Cane || LandPlan.IsVines(f))) Corn();

        void Layer(string kind, int shape, (int Across, int Along, float Loose) size, float[] likes, float patches, float blend)
        {
            Vector4[] dunes = new Vector4[2];
            float[] here = [.. terrain.Land.Palette.Select(p => p == 255 ? 0 : likes[p])];
            if (likes == Grass) // sand carries it above the highest water only. Marram grass holds the dunes of the Wadden Sea
            {
                int n = Array.IndexOf(terrain.Land.Palette, (byte)0);
                if (n >= 0) dunes[n / 4][n % 4] = terrain.Land.Id == "wadden-sea" ? 1 : 0.08f;
            }
            float homely = likes == Grass ? HomeStyle.Of(terrain.Land.Id).Grass : 0; // in a base also where the ground carries none
            if (here.Max() < 0.02f && homely == 0) return; // nothing on this map carries it
            Plant(PlantShapes.Of(kind).Mesh(shape, 1), size, patches, blend, here, dunes).SetShaderParameter("homely", homely);
        }

        // Short grass that grows thick around the middle of the view when the camera is low: without it the tall tufts stood alone on a lawn.
        void Turf()
        {
            float[] here = [.. terrain.Land.Palette.Select(p => p == 255 ? 0 : Grass[p])];
            if (here.Max() < 0.02f && HomeStyle.Of(terrain.Land.Id).Grass < 0.1f) return;
            ShaderMaterial paint = Plant(PlantShapes.Of("grass").Mesh(0, 2), Sizes[6], 0, 0.95f, here, new Vector4[2]);
            paint.SetShaderParameter("homely", HomeStyle.Of(terrain.Land.Id).Grass);
            paint.SetShaderParameter("side", TurfSquare);
            paint.SetShaderParameter("turf", 1f);
            _turf = _layers.Count - 1;
        }

        // Corn stands thick, so a clump of it has few and simple stalks.
        void Corn()
        {
            Plant(Stalks(), Sizes[5], 0, 0, new float[8], new Vector4[2]).SetShaderParameter("sown", 1f);
            _corn = _layers.Count - 1;
            // While the camera is low each stalk has a stem and an ear, and stands where it did not pay before.
            ShaderMaterial paint = Plant(Ears(), Sizes[7], 0, 0, new float[8], new Vector4[2]);
            paint.SetShaderParameter("sown", 1f);
            paint.SetShaderParameter("side", EarsSquare);
            paint.SetShaderParameter("eared", 1f);
            _ears = _layers.Count - 1;
        }

        ShaderMaterial Plant(Mesh mesh, (int Across, int Along, float Loose) size, float patches, float blend, float[] here, Vector4[] dunes)
        {
            (int across, int along, float loose) = size;
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://undergrowth.gdshader") };
            terrain.TeachGround(paint);
            paint.SetShaderParameter("field_map", terrain.Land.FieldPicture());
            paint.SetShaderParameter("leaves", Scenery.LeafPictures);
            paint.SetShaderParameter("likes_0", new Vector4(here[0], here[1], here[2], here[3]));
            paint.SetShaderParameter("likes_1", new Vector4(here[4], here[5], here[6], here[7]));
            paint.SetShaderParameter("dunes_0", dunes[0]);
            paint.SetShaderParameter("dunes_1", dunes[1]);
            paint.SetShaderParameter("flood", Landscape.FloodLine);
            paint.SetShaderParameter("side", Square);
            paint.SetShaderParameter("patches", patches);
            paint.SetShaderParameter("blend", blend);
            if (patches == 0) paint.SetShaderParameter("straw", HomeStyle.Of(terrain.Land.Id).Straw);
            var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = across * along };
            group.Buffer = ListOf(across, along, loose);
            _layers.Add((group, paint));
            AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1000, -50, -1000), new Vector3(terrain.Land.Wide + 2000, 150, terrain.Land.High + 2000)) });
            return paint;
        }
    }

    /// <summary>A clump of eight stalks over a good metre. The colours say what those of the plants say: how bright, whose luck, how high up, and that it is a leaf.</summary>
    private static ArrayMesh Stalks()
    {
        var dice = new Random(7);
        var places = new List<Vector3>();
        var ways = new List<Vector3>();
        var spots = new List<Vector2>();
        var colours = new List<Color>();
        for (int n = 0; n < 8; n++)
        {
            float x = (dice.NextSingle() - 0.5f) * 1.35f, z = (dice.NextSingle() - 0.5f) * 1.35f, turn = dice.NextSingle() * Mathf.Tau, high = 0.78f + 0.3f * dice.NextSingle(), luck = dice.NextSingle();
            Vector3 side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * 0.125f, top = new((dice.NextSingle() - 0.5f) * 0.36f, high, (dice.NextSingle() - 0.5f) * 0.36f), foot = new(x, 0, z);
            foreach ((Vector3 at, float up) in (ReadOnlySpan<(Vector3, float)>)[(foot - side * 0.7f, 0), (foot + side * 0.7f, 0), (foot + top * 0.72f + side, 0.72f), (foot - side * 0.7f, 0), (foot + top * 0.72f + side, 0.72f), (foot + top - side * 0.4f, 1)])
            {
                places.Add(at);
                ways.Add(Vector3.Up);
                spots.Add(Vector2.Zero);
                colours.Add(new Color(1, luck, up, 1));
            }
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = places.ToArray();
        data[(int)Mesh.ArrayType.Normal] = ways.ToArray();
        data[(int)Mesh.ArrayType.TexUV] = spots.ToArray();
        data[(int)Mesh.ArrayType.Color] = colours.ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        return mesh;
    }

    /// <summary>A handful of corn from near: six stems, each with an ear that hangs over, and some with a leaf. The colours as in Stalks; what is no leaf has no green.</summary>
    private static ArrayMesh Ears()
    {
        var dice = new Random(11);
        var places = new List<Vector3>();
        var ways = new List<Vector3>();
        var spots = new List<Vector2>();
        var colours = new List<Color>();
        void Three(Vector3 a, float upA, Vector3 b, float upB, Vector3 c, float upC, Vector3 way, float luck)
        {
            foreach ((Vector3 at, float up) in (ReadOnlySpan<(Vector3, float)>)[(a, upA), (b, upB), (c, upC)]) { places.Add(at); ways.Add(way); spots.Add(Vector2.Zero); colours.Add(new Color(1, luck, up, 1)); }
        }
        for (int n = 0; n < 6; n++)
        {
            float turn = -1.217f + 0.9f * (dice.NextSingle() - 0.5f), high = 0.82f + 0.24f * dice.NextSingle(), luck = dice.NextSingle(), nods = 0.05f + 0.10f * dice.NextSingle();
            Vector3 foot = new((dice.NextSingle() - 0.5f) * 0.46f, 0, (dice.NextSingle() - 0.5f) * 0.46f), side = new(Mathf.Cos(turn), 0, Mathf.Sin(turn)), over = new(-side.Z, 0, side.X);
            // An ear is six times as long as wide, nods the way the wind has gone all summer, is dark at its foot, and ends in a beard of thin hairs.
            Vector3 neck = foot + over * 0.05f + Vector3.Up * high * 0.82f, belly = neck + over * nods * 0.55f + Vector3.Up * 0.085f, tip = neck + over * nods * 1.25f + Vector3.Up * 0.19f;
            Three(foot - side * 0.010f, 0, foot + side * 0.010f, 0, neck, 0.50f, Vector3.Up, luck);
            Three(neck, 0.40f, belly + side * 0.016f, 0.92f, tip, 0.98f, side * 0.6f + Vector3.Up, luck);
            Three(neck, 0.32f, tip, 0.90f, belly - side * 0.016f, 0.74f, Vector3.Up - side * 0.6f, luck);
            Three(belly, 0.95f, tip + over * nods * 0.8f + side * 0.028f + Vector3.Up * 0.10f, 1, tip + over * nods * 0.9f - side * 0.014f + Vector3.Up * 0.06f, 1, Vector3.Up, luck);
            if (n % 3 == 0) Three(foot + Vector3.Up * high * 0.28f, 0.16f, foot + Vector3.Up * high * 0.33f, 0.20f, foot - over * 0.22f + side * 0.05f + Vector3.Up * high * 0.50f, 0.42f, Vector3.Up, luck);
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = places.ToArray();
        data[(int)Mesh.ArrayType.Normal] = ways.ToArray();
        data[(int)Mesh.ArrayType.TexUV] = spots.ToArray();
        data[(int)Mesh.ArrayType.Color] = colours.ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        return mesh;
    }

    // Where the plants of one layer stand in the square. It is the same on every map, so it is worked out once, beside the menu.
    private static readonly Dictionary<(int, int, float), float[]> _lists = [];
    private static float[] ListOf(int across, int along, float loose)
    {
        bool turf = (across, along, loose) == Sizes[6], ears = (across, along, loose) == Sizes[7];
        lock (_lists)
        {
            if (_lists.TryGetValue((across, along, loose), out float[]? known)) return known;
            var dice = new Random(across * 1000 + along);
            float square = turf ? TurfSquare : ears ? EarsSquare : Square, wide = square / across, deep = square / along;
            var data = new float[across * along * Numbers];
            for (int n = 0; n < across * along; n++)
            {
                float turn = dice.NextSingle() * Mathf.Tau, size = (0.75f + 0.6f * dice.NextSingle()) * (turf ? 0.46f : (across, along, loose) == Sizes[0] || (across, along, loose) == Sizes[1] ? 0.95f : (across, along, loose) == Sizes[3] || (across, along, loose) == Sizes[4] ? 0.9f : 1);
                float x = (n % across + 0.5f + loose * (dice.NextSingle() - 0.5f)) * wide, z = (n / across + 0.5f + loose * (dice.NextSingle() - 0.5f)) * deep;
                (float sin, float cos) = (Mathf.Sin(turn) * size, Mathf.Cos(turn) * size);
                ReadOnlySpan<float> row = [cos, 0, sin, x, 0, size, 0, 0, -sin, 0, cos, z, 1, 1, 1, 1, dice.NextSingle() * 0.82f, 0, 0, 0];
                row.CopyTo(data.AsSpan(n * Numbers));
            }
            for (int n = across * along - 1; n > 0; n--) // in any order, so that leaving out the last ones thins it evenly
            {
                int other = dice.Next(n + 1);
                for (int k = 0; k < Numbers; k++) (data[n * Numbers + k], data[other * Numbers + k]) = (data[other * Numbers + k], data[n * Numbers + k]);
            }
            return _lists[(across, along, loose)] = data;
        }
    }

    public static void MakeReady() { foreach ((int across, int along, float loose) in Sizes) ListOf(across, along, loose); }
    private static readonly (int Across, int Along, float Loose)[] Sizes = [(84, 84, 1), (58, 58, 1), (24, 24, 1), (27, 27, 1), (21, 21, 1), (100, 100, 0.8f), (140, 140, 1), (92, 92, 0.9f)];

    /// <summary>Before the things of a picture are named.</summary>
    /// <param name="focus">Where the player looks.</param>
    public void Begin(Vector3 focus, float zoom)
    {
        int setting = Video.Get(Setting.Scenery);
        float amount = setting == 0 ? 0 : Mathf.SmoothStep(Gone, Near, zoom);
        Visible = amount > 0.02f;
        _found.Clear();
        if (!Visible) return;
        for (int n = 0; n < _layers.Count; n++)
        {
            (MultiMesh group, ShaderMaterial paint) = _layers[n];
            if (n == _turf && Mathf.SmoothStep(TurfGone, TurfNear, zoom) is var low)
            {
                group.VisibleInstanceCount = low > 0.02f ? setting == 1 ? group.InstanceCount / 2 : group.InstanceCount : 0;
                paint.Tell("centre", new Vector2(focus.X, focus.Z));
                paint.Tell("amount", low);
                continue;
            }
            // Corn has two layers: the stalks of the whole view, and from near the fine ones in their place.
            float much = n == _ears ? Mathf.SmoothStep(EarsGone, EarsNear, zoom) : amount;
            if (n == _corn) paint.Tell("gives_way", Mathf.SmoothStep(EarsGone - 4, EarsNear, zoom));
            group.VisibleInstanceCount = much <= 0.02f ? 0 : setting == 1 ? group.InstanceCount / 2 : group.InstanceCount;
            paint.Tell("centre", new Vector2(focus.X, focus.Z));
            paint.Tell("amount", much);
        }
        (_focus, _reach) = (focus, Square * 0.6f);
    }

    private Vector3 _focus;
    private float _reach;

    /// <summary>Something stands or drives here.</summary>
    public void Press(Vector3 place, float wide, bool building)
    {
        float far = new Vector2(place.X - _focus.X, place.Z - _focus.Z).Length() - wide;
        if (far < _reach) _found.Add((far, new Vector4(place.X, place.Z, wide, building ? 1 : 0.5f)));
    }

    public void End()
    {
        if (!Visible) return;
        Array.Clear(_things);
        if (_found.Count > Most) _found.Sort((a, b) => a.Thing.W != b.Thing.W ? b.Thing.W.CompareTo(a.Thing.W) : a.Far.CompareTo(b.Far)); // buildings first: grass inside one is worse than grass that stands upright
        for (int n = 0; n < Math.Min(Most, _found.Count); n++) _things[n] = _found[n].Thing;
        foreach ((_, ShaderMaterial paint) in _layers) paint.Tell("things", _things);
    }
}
