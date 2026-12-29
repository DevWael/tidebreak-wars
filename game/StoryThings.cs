using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The machines of the missions: they speak like commanders and have no country.</summary>
public static class Machines
{
    private static readonly Commander Nine = new("nine", N("Station Nine"), false, ""), Ten = new("ten", N("Station Ten"), false, ""), Eleven = new("eleven", N("Station Eleven"), false, ""); // no text
    /// <summary>The word that Station Eleven blinks, in the signs of the ships: short is 1, long is 3.</summary>
    private static readonly int[][] Letters = [[1, 1, 1, 1], [3, 3, 3], [3, 3], [1]];
    private const float Beat = 0.17f;
    /// <summary>The people of the village in the fourth campaign. They have faces like commanders, and no country either.</summary>
    private static readonly Commander[] People = [new("anisa", N("Teta Anisa"), true, ""), new("awadein", N("Rayes Awadein"), false, ""), new("simsim", N("Sesame"), false, ""), new("karima", N("Teta Karima"), true, "")]; // no text
    public static bool IsPerson(string? who) => People.Any(p => p.Country == who);
    public static Commander Of(string who) => People.FirstOrDefault(p => p.Country == who) ?? (who == Ten.Country ? Ten : who == Eleven.Country ? Eleven : Nine);
    public static bool IsYoung(Commander who) => who.Country == Ten.Country;
    public static bool IsLight(Commander who) => who.Country == Eleven.Country;

    /// <summary>Whether its light is on, so many seconds after it began to blink.</summary>
    public static bool Blinks(double since)
    {
        double at = since / Beat - 2;
        foreach (int[] letter in Letters)
        {
            foreach (int sign in letter)
            {
                if (at < 0) return false;
                if (at < sign) return true;
                at -= sign + 1;
            }
            at -= 2;
        }
        return at >= 2;
    }
}

/// <summary>A wooden crate from 1962 with two steel straps. It lies on the ground or on a truck, and when it is opened its lid leans against it.</summary>
public partial class ParcelModel : Node3D
{
    private static readonly Vector3 Size = new(4.2f, 2.8f, 3.2f);
    private readonly MeshInstance3D _lid;
    private float _open;
    private static readonly StandardMaterial3D Wood = new() { AlbedoColor = new Color(0.60f, 0.42f, 0.24f), Roughness = 0.85f }, Frame = new() { AlbedoColor = new Color(0.40f, 0.26f, 0.14f), Roughness = 0.85f },
        Steel = new() { AlbedoColor = new Color(0.16f, 0.17f, 0.18f), Metallic = 0.6f, Roughness = 0.45f }, Inside = new() { AlbedoColor = new Color(0.09f, 0.06f, 0.03f), Roughness = 1 }, Stamp = new() { AlbedoColor = new Color(0.86f, 0.16f, 0.12f), Roughness = 0.7f };

    public ParcelModel()
    {
        // Planks with a small gap between them, and a frame around every edge.
        for (int n = 0; n < 4; n++)
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            {
                float y = (n + 0.5f) * Size.Y / 4;
                Box(this, Wood, new(Size.X, Size.Y / 4 - 0.07f, 0.14f), new(0, y, side * (Size.Z / 2 - 0.07f)));
                Box(this, Wood, new(0.14f, Size.Y / 4 - 0.07f, Size.Z - 0.2f), new(side * (Size.X / 2 - 0.07f), y, 0));
            }
        Box(this, Inside, Size * new Vector3(0.94f, 0.92f, 0.92f), new(0, Size.Y * 0.46f, 0));
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
            foreach (int z in (ReadOnlySpan<int>)[-1, 1])
            {
                Box(this, Frame, new(0.34f, Size.Y, 0.34f), new(x * (Size.X / 2 - 0.1f), Size.Y / 2, z * (Size.Z / 2 - 0.1f)));
                Box(this, Frame, new(Size.X, 0.3f, 0.3f), new(0, x < 0 ? 0.15f : Size.Y - 0.15f, z * (Size.Z / 2 - 0.02f)));
                Box(this, Frame, new(0.3f, 0.3f, Size.Z), new(z * (Size.X / 2 - 0.02f), x < 0 ? 0.15f : Size.Y - 0.15f, 0));
                // The straps and a red stamp on each long side.
                Box(this, Steel, new(0.2f, Size.Y + 0.06f, 0.08f), new(x * Size.X * 0.24f, Size.Y / 2, z * (Size.Z / 2 + 0.05f)));
            }
        foreach (int z in (ReadOnlySpan<int>)[-1, 1])
        {
            Box(this, Stamp, new(0.8f, 0.6f, 0.05f), new(Size.X * 0.37f * z, Size.Y * 0.68f, z * (Size.Z / 2 + 0.03f)));
            AddChild(new Label3D { Text = "1962", FontSize = 96, PixelSize = 0.011f, Modulate = new Color(0.12f, 0.07f, 0.03f), OutlineSize = 0, Shaded = true, Position = new(0, Size.Y * 0.42f, z * (Size.Z / 2 + 0.04f)), Rotation = new(0, z > 0 ? 0 : Mathf.Pi, 0) }); // no text
        }
        AddChild(_lid = new MeshInstance3D { Mesh = new BoxMesh { Size = new(Size.X + 0.1f, 0.22f, Size.Z + 0.1f) }, MaterialOverride = Wood });
        foreach (int x in (ReadOnlySpan<int>)[-1, 1]) Box(_lid, Steel, new(0.2f, 0.06f, Size.Z + 0.2f), new(x * Size.X * 0.24f, 0.14f, 0));
        Lay(0);
    }

    private static void Box(Node3D on, Material paint, Vector3 size, Vector3 place) => on.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = paint, Position = place });

    /// <summary>Every frame.</summary>
    public void Show(Transform3D where, bool open, float delta)
    {
        Transform = where;
        float to = Mathf.MoveToward(_open, open ? 1 : 0, delta * 1.4f);
        if (to != _open) Lay(to);
    }

    // The lid flies up, turns, and leans against the long side.
    private void Lay(float open)
    {
        _open = open;
        float far = Mathf.SmoothStep(0, 1, open);
        _lid.Transform = new Transform3D(new Basis(Vector3.Right, far * 1.25f), new Vector3(0, Mathf.Lerp(Size.Y + 0.1f, Size.Z * 0.47f, far) + Mathf.Sin(far * Mathf.Pi) * 2.2f, far * (Size.Z / 2 + 0.75f)));
    }
}

/// <summary>A lever as high as a house. While somebody pulls it, it lies over to the other side, its wheel turns and its lamp is green.</summary>
public partial class LeverModel : Node3D
{
    private readonly Node3D _arm, _wheel;
    private readonly StandardMaterial3D _lamp = new() { AlbedoColor = new Color(0.9f, 0.2f, 0.1f), EmissionEnabled = true, EmissionEnergyMultiplier = 3 };
    private float _pulled;

    public LeverModel()
    {
        StandardMaterial3D concrete = Paint(0.52f, 0.51f, 0.48f, 0.95f), dark = Paint(0.15f, 0.16f, 0.18f, 0.5f), red = Paint(0.78f, 0.12f, 0.08f, 0.35f), brass = Paint(0.72f, 0.54f, 0.22f, 0.3f), yellow = Paint(0.92f, 0.68f, 0.10f, 0.6f);
        Part(this, new BoxMesh { Size = new(6.4f, 1.1f, 4.4f) }, concrete, new(0, 0.35f, 0));
        Part(this, new BoxMesh { Size = new(5.2f, 0.5f, 3.4f) }, concrete, new(0, 1.1f, 0));
        for (int n = 0; n < 7; n++) Part(this, new BoxMesh { Size = new(0.5f, 0.06f, 4.44f) }, n % 2 == 0 ? yellow : dark, new(-2.7f + n * 0.9f, 0.92f, 0));
        foreach (int z in (ReadOnlySpan<int>)[-1, 1])
        {
            Part(this, new CylinderMesh { TopRadius = 1.7f, BottomRadius = 1.7f, Height = 0.35f, RadialSegments = 32 }, dark, new(0, 1.9f, z * 1.0f), new(Mathf.Pi / 2, 0, 0));
            Part(this, new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.5f, RadialSegments = 20 }, brass, new(0, 1.9f, z * 1.1f), new(Mathf.Pi / 2, 0, 0));
        }
        AddChild(_arm = new Node3D { Position = new(0, 1.9f, 0) });
        Part(_arm, new BoxMesh { Size = new(0.55f, 6.6f, 0.55f) }, dark, new(0, 3.2f, 0));
        Part(_arm, new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.42f, Height = 2.2f, RadialSegments = 18 }, red, new(0, 6.6f, 0));
        Part(_arm, new SphereMesh { Radius = 0.75f, Height = 1.5f }, red, new(0, 8.0f, 0));
        AddChild(_wheel = new Node3D { Position = new(2.1f, 1.9f, 1.4f) });
        for (int n = 0; n < 8; n++) Part(_wheel, new BoxMesh { Size = new(0.3f, 0.55f, 0.3f) }, brass, new Vector3(Mathf.Sin(n * Mathf.Tau / 8), Mathf.Cos(n * Mathf.Tau / 8), 0) * 0.8f, new(0, 0, -n * Mathf.Tau / 8));
        Part(_wheel, new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 0.25f, RadialSegments = 24 }, brass, Vector3.Zero, new(Mathf.Pi / 2, 0, 0));
        Part(this, new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.12f, Height = 2.4f }, dark, new(-2.6f, 2.4f, -1.4f));
        Part(this, new SphereMesh { Radius = 0.42f, Height = 0.84f }, _lamp, new(-2.6f, 3.8f, -1.4f));
        Show(false, 0, 0);
    }

    private static StandardMaterial3D Paint(float r, float g, float b, float rough) => new() { AlbedoColor = new Color(r, g, b), Roughness = rough, Metallic = rough < 0.55f ? 0.4f : 0 };
    private static void Part(Node3D on, Mesh mesh, Material paint, Vector3 place, Vector3 turn = default) => on.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, Position = place, Rotation = turn });

    /// <summary>Every frame.</summary>
    public void Show(bool pulled, float delta, double clock)
    {
        _pulled = Mathf.MoveToward(_pulled, pulled ? 1 : 0, delta * 0.8f);
        _arm.Rotation = new Vector3(0, 0, Mathf.Lerp(0.62f, -0.62f, Mathf.SmoothStep(0, 1, _pulled)));
        _wheel.Rotation += new Vector3(0, 0, -delta * 1.6f * _pulled);
        _lamp.Emission = (pulled ? new Color(0.15f, 1f, 0.35f) : new Color(1f, 0.16f, 0.08f)) * (pulled || clock % 1.6 < 0.8 ? 1 : 0.25f);
        _lamp.AlbedoColor = pulled ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.9f, 0.2f, 0.1f);
    }
}
