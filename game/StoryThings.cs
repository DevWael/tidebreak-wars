using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The machines of the missions: they speak like commanders and have no country.</summary>
public static class Machines
{
    private static readonly Commander Nine = new("nine", N("Station Nine"), false, ""), Ten = new("ten", N("Station Ten"), false, ""); // no text
    public static Commander Of(string who) => who == Ten.Country ? Ten : Nine;
    public static bool IsYoung(Commander who) => who.Country == Ten.Country;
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
