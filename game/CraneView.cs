using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A crane over deep water: two portals, the girders between them, and under these for each vehicle a trolley with ropes and a frame. What hangs there
/// follows from the snapshot alone, so a loaded match and a replay show the same. Lamps and bands have the colour of whoever holds it.
/// </summary>
public partial class CraneView : Node3D
{
    private const float Rail = 20.75f, Piece = 8, Aside = 3.6f, Hang = 3.6f;      // m: the rail over the quay, the length of a piece, each line from the middle, and the frame over a vehicle
    private const float Up = 9.5f;                                                // m: so high a vehicle hangs
    private const int Most = 8;
    private readonly Battle _battle;
    private readonly int _number;
    private readonly BridgePlan _plan;
    private readonly float _long;
    private readonly List<(Node3D Trolley, Node3D Hook, MeshInstance3D[] Ropes)> _sets = [];
    private readonly StandardMaterial3D _band = new() { EmissionEnabled = true, Roughness = 0.6f };
    private int _holder = -2;

    /// <summary>How high something hangs under a crane, in m over the quay. high: from 0 to 1000.</summary>
    public static float LiftOf(int high) => Up * Mathf.SmoothStep(0, 1, high / 1000f);

    public CraneView(Battle battle, int number)
    {
        (_battle, _number, _plan) = (battle, number, battle.Match.World.Map.Bridges[number].Plan);
        Vector3 from = new(_plan.From[0] / 1000f, _plan.Deck / 1000f, _plan.From[1] / 1000f), to = new(_plan.To[0] / 1000f, _plan.Deck / 1000f, _plan.To[1] / 1000f), way = (to - from).Normalized();
        _long = from.DistanceTo(to);
        Transform = new Transform3D(new Basis(way, Vector3.Up, way.Cross(Vector3.Up)), from);
        Put(this, "port-crane-end", new Vector3(-2, 0, 0), false);
        Put(this, "port-crane-end", new Vector3(_long + 2, 0, 0), true);
        Put(this, "port-crane-house", new Vector3(-6, 0, 0), false);
        float inner = _long - 4;
        int pieces = Mathf.CeilToInt(inner / Piece);
        for (int n = 0; n < pieces; n++) Put(this, "port-crane-beam", new Vector3(2 + inner * (n + 0.5f) / pieces, 0, 0), false).Scale = new Vector3(inner / pieces / Piece, 1, 1);
        foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(-2, 1), (-2, -1), (_long + 2, 1), (_long + 2, -1)])
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2.3f, 1.6f, 1.8f) }, MaterialOverride = _band, Position = new Vector3(x, 15.5f, z * 10.5f) });
        foreach (float z in (ReadOnlySpan<float>)[5.98f, -5.98f])
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(_long * 0.42f, 0.9f, 0.12f) }, MaterialOverride = _band, Position = new Vector3(_long / 2, 22.4f, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var rope = new StandardMaterial3D { AlbedoColor = new Color("2c2a28"), Roughness = 0.9f };
        for (int n = 0; n < Most; n++)
        {
            Node3D trolley = Put(this, "port-trolley", Vector3.Zero, false), hook = Put(this, "port-hook", Vector3.Zero, false);
            MeshInstance3D[] ropes = [.. Enumerable.Range(0, 4).Select(_ => new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.14f, 1, 0.14f) }, MaterialOverride = rope })];
            foreach (MeshInstance3D one in ropes) AddChild(one);
            _sets.Add((trolley, hook, ropes));
        }
    }

    private static MeshInstance3D Put(Node3D parent, string name, Vector3 at, bool turned)
    {
        var piece = new MeshInstance3D { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[1], MaterialOverride = Scenery.Paint(name), Transform = new Transform3D(turned ? new Basis(Vector3.Up, Mathf.Pi) : Basis.Identity, at) };
        parent.AddChild(piece);
        return piece;
    }

    public void Show(Snapshot now)
    {
        int holder = now.CraneHolders.Length > _number ? now.CraneHolders[_number] : -1;
        if (holder != _holder)
        {
            _holder = holder;
            Color colour = holder < 0 ? new Color("8d8878") : Sides.Colour(holder);
            (_band.AlbedoColor, _band.Emission, _band.EmissionEnergyMultiplier) = (colour, colour, holder < 0 ? 0 : 0.55f);
        }
        int used = 0;
        Transform3D inside = Transform.AffineInverse();
        for (int i = 0; i < now.Count && used < Most; i++)
        {
            if (!now.Alive[i] || now.OnCrane[i] != _number + 1) continue;
            Vector3 at = inside * now.Place[i];
            Lay(used++, at.X, at.Z, at.Y + Hang);
        }
        // The others wait at the two ends, each on its own line.
        for (int n = used; n < Most; n++)
        {
            bool first = n - used is 0, second = n - used is 1;
            Hide(n, !(first || second));
            if (first) Lay(n, 5, -Aside, 14); else if (second) Lay(n, _long - 5, Aside, 14);
        }
    }

    private void Hide(int n, bool hidden)
    {
        _sets[n].Trolley.Visible = _sets[n].Hook.Visible = !hidden;
        foreach (MeshInstance3D rope in _sets[n].Ropes) rope.Visible = !hidden;
    }

    private void Lay(int n, float x, float z, float hook)
    {
        Hide(n, false);
        float line = Mathf.Abs(z) > 0.5f ? Mathf.Sign(z) * Aside : Aside, along = Mathf.Clamp(x, -6, _long + 6);
        hook = Mathf.Min(hook, Rail - 2.5f);
        _sets[n].Trolley.Position = new Vector3(along, Rail, line);
        _sets[n].Hook.Position = new Vector3(x, hook, z);
        for (int k = 0; k < 4; k++)
        {
            Vector3 top = new(along + (k % 2 == 0 ? -2 : 2), Rail - 1, line + (k < 2 ? -1 : 1)), foot = new(x + (k % 2 == 0 ? -3 : 3), hook, z + (k < 2 ? -1.4f : 1.4f)), way = top - foot;
            float far = way.Length();
            Vector3 up = way / far, side = up.Cross(Vector3.Forward).Normalized();
            _sets[n].Ropes[k].Transform = new Transform3D(new Basis(side, up * far, side.Cross(up)), (top + foot) / 2);
        }
    }
}
