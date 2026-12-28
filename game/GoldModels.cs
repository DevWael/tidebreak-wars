using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Gold on the ground: nuggets that stick out of the earth, many in a full field and few in one that is nearly empty. Each
/// is worth a part of the field and sinks away while that part is taken, the outer ones first.
/// </summary>
public partial class GoldModels : Node3D
{
    private readonly (Vector3 Place, float Radius, int Lumps)[] _fields;
    private readonly float[] _shown;
    private readonly int[] _hidden; // of each field: how many lumps lie where the player has never looked
    private readonly MultiMesh[] _lumps;
    private readonly Landscape _land;
    private readonly bool[] _crust; // of each field: the land has brought it up, so it is a crust with crystals and no nuggets

    public GoldModels(GoldField[] fields, Landscape land)
    {
        _land = land;
        _fields = [.. fields.Select(f => (new Vector3(f.X / 1000f, land.HeightAt(f.X / 1000f, f.Y / 1000f), f.Y / 1000f), f.Radius / 1000f, LumpsOf(f)))];
        _shown = new float[fields.Length];
        Array.Fill(_shown, -1);
        _hidden = new int[fields.Length];
        var paint = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0.55f, Roughness = 0.34f, EmissionEnabled = true, Emission = new Color("6b3f00"), EmissionEnergyMultiplier = 0.55f };
        ArrayMesh nugget = Nugget(), crust = fields.Any(f => f.Asleep || f.Fresh) ? Crust() : nugget;
        var vein = (StandardMaterial3D)paint.Duplicate();
        (vein.Metallic, vein.Roughness, vein.EmissionEnergyMultiplier) = (0.45f, 0.42f, 0.30f);
        vein.VertexColorIsSrgb = true;
        _crust = [.. fields.Select(f => f.Asleep || f.Fresh)];
        // A list for each field, so that only those in view are drawn.
        _lumps = [.. _fields.Select((f, n) => new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = _crust[n] ? crust : nugget, InstanceCount = f.Lumps })];
        for (int f = 0; f < _fields.Length; f++)
        {
            float reach = _fields[f].Radius + 6;
            AddChild(new MultiMeshInstance3D { Multimesh = _lumps[f], MaterialOverride = _crust[f] ? vein : paint, CustomAabb = new Aabb(_fields[f].Place - new Vector3(reach, 14, reach), new Vector3(2 * reach, 30, 2 * reach)) });
        }
    }

    private static int LumpsOf(GoldField field) => field.Size switch { GoldSize.Small => 26, GoldSize.Large => 46, _ => 74 };

    // Where a lump lies from the middle of its field, and how large it is.
    private static (float X, float Z, float Size) Lump(int field, int n, int lumps, float radius)
    {
        float angle = field * 1.7f + n * 2.39996f, far = radius * 0.94f * Mathf.Sqrt((n + 0.35f) / lumps);
        return (far * Mathf.Sin(angle), far * Mathf.Cos(angle), (0.95f + 0.22f * (n * 7 % 6)) * (1.25f - 0.35f * n / lumps));
    }

    /// <summary>The lumps that a field still has: the place on the flat map and the size, in m.</summary>
    public static IEnumerable<(float X, float Z, float Size)> Lumps(GoldField field, int number)
    {
        int lumps = LumpsOf(field);
        for (int n = 0; n < lumps * (float)field.Left / field.Full; n++)
        {
            (float x, float z, float size) = Lump(number, n, lumps, field.Radius / 1000f);
            yield return (field.X / 1000f + x, field.Y / 1000f + z, size);
        }
    }

    public Vector3 PlaceOf(int field) => _fields[field].Place;
    public float RadiusOf(int field) => _fields[field].Radius;
    /// <summary>Whether anything of a field is drawn.</summary>
    public bool IsDrawn(int field) => _hidden[field] < _fields[field].Lumps;

    /// <summary>The land has changed: the lumps lie on the new ground.</summary>
    public void Reground()
    {
        for (int f = 0; f < _fields.Length; f++) if (_land.HeightAt(_fields[f].Place.X, _fields[f].Place.Z) is var high && Math.Abs(high - _fields[f].Place.Y) > 0.01f) (_fields[f].Place.Y, _shown[f]) = (high, -1);
    }

    /// <summary>Somebody else looks now, who may not have seen everything: see Battle.SeeAs.</summary>
    public void LookAgain() => Array.Fill(_shown, -1);

    /// <param name="left">What is left in each field as far as the player knows, from 0 to 1.</param>
    /// <param name="known">Whether the player has seen a place. Gold shines, so it would show through the clouds.</param>
    public void Show(ReadOnlySpan<float> left, Func<Vector3, bool> known)
    {
        for (int f = 0; f < _fields.Length; f++)
        {
            (Vector3 middle, float radius, int lumps) = _fields[f];
            if (_hidden[f] > 0 || Math.Abs(left[f] - _shown[f]) > 0.002f)
            {
                _shown[f] = left[f];
                _hidden[f] = 0;
                for (int n = 0; n < lumps; n++)
                {
                    (float x, float z, float size) = Lump(f, n, lumps, radius);
                    (x, z) = (middle.X + x, middle.Z + z);
                    float whole = Math.Clamp(left[f] * lumps - n, 0, 1);
                    if (!known(new Vector3(x, 0, z)))
                    {
                        _hidden[f]++;
                        _lumps[f].SetInstanceTransform(n, new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.001f), new Vector3(x, middle.Y - 50, z)));
                        continue;
                    }
                    var stand = new Basis(new Vector3(Mathf.Sin(n * 4.1f), 0, Mathf.Cos(n * 4.1f)).Normalized(), 0.32f) * new Basis(Vector3.Up, n * 2.1f);
                    if (_crust[f])
                    {
                        float luck = n * 0.618034f % 1, other = n * 0.754878f % 1, wide = size * (0.95f + 1.25f * luck) * (0.55f + 0.45f * whole);
                        (x, z) = (x + 3.2f * (other - 0.5f), z + 3.2f * (luck - 0.5f));
                        var lies = new Basis(new Vector3(Mathf.Sin(n * 4.1f), 0, Mathf.Cos(n * 4.1f)).Normalized(), 0.12f) * new Basis(Vector3.Up, n * 2.1f);
                        _lumps[f].SetInstanceTransform(n, new Transform3D(lies.Scaled(new Vector3(wide, wide * (0.32f + 0.34f * other), wide)), new Vector3(x, _land.HeightAt(x, z) - (1 - whole) * size * 1.2f, z)));
                        _lumps[f].SetInstanceColor(n, new Color("e0a02c").Lerp(new Color("9a5f18"), n * 5 % 7 / 7f));
                        continue;
                    }
                    _lumps[f].SetInstanceTransform(n, new Transform3D(stand.Scaled(Vector3.One * Math.Max(0.001f, size * (0.55f + 0.45f * whole))), new Vector3(x, _land.HeightAt(x, z) - (1 - whole) * size * 1.7f, z)));
                    _lumps[f].SetInstanceColor(n, new Color("ffc53a").Lerp(new Color("d98a14"), n * 5 % 7 / 7f));
                }
            }
        }
    }

    /// <summary>A flat broken plate of ore with a few crystals that lean out of it, about 3 m wide.</summary>
    private static ArrayMesh Crust()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Face(Vector3 a, Vector3 b, Vector3 c, Color tone)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[a, b, c]) { tool.SetNormal(normal); tool.SetColor(tone); tool.AddVertex(corner); }
        }
        // The plate: seven corners, none as far out as the next, dark at its edge.
        float[] out_ = [1.5f, 1.05f, 1.65f, 1.2f, 0.95f, 1.6f, 1.1f];
        var dark = new Color(0.42f, 0.36f, 0.30f);
        Vector3 Corner(int n, float wide, float high) => new(Mathf.Sin(n % 7 * Mathf.Tau / 7) * out_[n % 7] * wide, high + 0.09f * (n % 7 * 3 % 4 - 1.5f), Mathf.Cos(n % 7 * Mathf.Tau / 7) * out_[n % 7] * wide);
        for (int n = 0; n < 7; n++)
        {
            Face(Corner(n, 1.1f, -0.5f), Corner(n, 0.8f, 0.22f), Corner(n + 1, 1.1f, -0.5f), dark);
            Face(Corner(n + 1, 1.1f, -0.5f), Corner(n, 0.8f, 0.22f), Corner(n + 1, 0.8f, 0.22f), dark);
            Face(Corner(n, 0.8f, 0.22f), new Vector3(0.1f, 0.42f, -0.1f), Corner(n + 1, 0.8f, 0.22f), new Color(0.74f, 0.70f, 0.62f));
        }
        // Crystals: thin, with five sides and a slanted tip.
        foreach ((float x, float z, float high, float wide, float leanX, float leanZ) in (ReadOnlySpan<(float, float, float, float, float, float)>)[(0.1f, 0, 1.75f, 0.30f, 0.25f, -0.15f), (-0.55f, 0.35f, 1.15f, 0.24f, -0.5f, 0.3f), (0.55f, 0.5f, 0.95f, 0.20f, 0.45f, 0.45f), (0.3f, -0.7f, 1.25f, 0.22f, 0.2f, -0.6f)])
        {
            Vector3 At(int n, float up, float thick) => new(x + leanX * up + Mathf.Sin(n * Mathf.Tau / 5) * wide * thick, 0.1f + up, z + leanZ * up + Mathf.Cos(n * Mathf.Tau / 5) * wide * thick);
            Vector3 tip = At(0, high, 0.2f);
            for (int n = 0; n < 5; n++)
            {
                Face(At(n, 0, 1), At(n, high * 0.72f, 0.85f), At(n + 1, 0, 1), Colors.White);
                Face(At(n + 1, 0, 1), At(n, high * 0.72f, 0.85f), At(n + 1, high * 0.72f, 0.85f), Colors.White);
                Face(At(n, high * 0.72f, 0.85f), tip, At(n + 1, high * 0.72f, 0.85f), Colors.White);
            }
        }
        return tool.Commit();
    }

    /// <summary>A rough lump with flat faces, about 2 m wide.</summary>
    private static ArrayMesh Nugget()
    {
        const int around = 7;
        (float High, float Wide)[] rings = [(-0.5f, 1.05f), (0.45f, 1.12f), (1.15f, 0.72f)];
        Vector3 At(int ring, int n)
        {
            n %= around;
            float bump = 0.84f + 0.16f * ((n * 5 + ring * 3) % 4) / 1.5f, angle = (n + ring * 0.5f) * Mathf.Tau / around;
            return new Vector3(Mathf.Sin(angle) * rings[ring].Wide * bump, rings[ring].High + 0.16f * ((n * 3 + ring) % 3 - 1), Mathf.Cos(angle) * rings[ring].Wide * bump);
        }
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[a, b, c]) { tool.SetNormal(normal); tool.SetColor(Colors.White); tool.AddVertex(corner); }
        }
        var top = new Vector3(0.12f, 1.55f, -0.08f);
        for (int n = 0; n < around; n++)
        {
            for (int ring = 0; ring < rings.Length - 1; ring++)
            {
                Face(At(ring, n), At(ring + 1, n), At(ring, n + 1));
                Face(At(ring, n + 1), At(ring + 1, n), At(ring + 1, n + 1));
            }
            Face(At(rings.Length - 1, n), top, At(rings.Length - 1, n + 1));
        }
        return tool.Commit();
    }
}
