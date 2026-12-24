using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The bridges of a map, whole or broken, and the boats that float on its water.</summary>
public partial class BridgeView : Node3D
{
    private const float Span = 8, End = 6;      // m: the length of a piece and of the part on the bank
    private readonly Battle _battle;
    private readonly List<(Node3D Whole, Node3D Broken)> _bridges = [];
    private readonly List<(MeshInstance3D Boat, float Bed, float Draft, float Luck)> _boats = []; // Draft: how deep it lies in the water
    private readonly bool[] _stood;

    public BridgeView(Battle battle, Landscape land)
    {
        _battle = battle;
        foreach (Bridge bridge in battle.Match.World.Map.Bridges)
        {
            BridgePlan plan = bridge.Plan;
            Vector3 from = new(plan.From[0] / 1000f, plan.Deck / 1000f, plan.From[1] / 1000f), to = new(plan.To[0] / 1000f, plan.Deck / 1000f, plan.To[1] / 1000f), way = (to - from).Normalized();
            var frame = new Node3D { Transform = new Transform3D(new Basis(way, Vector3.Up, way.Cross(Vector3.Up)), from) };
            Node3D whole = new(), broken = new();
            float length = (to - from).Length();
            int spans = Mathf.RoundToInt((length - 2 * End) / Span), gap = spans >= 6 ? 4 : 3, first = (spans - gap) / 2;
            Put(frame, "bridge-end", 0, false);
            Put(frame, "bridge-end", length, true);
            for (int n = 0; n < spans; n++)
            {
                float middle = End + Span * (n + 0.5f);
                bool falls = n >= first && n < first + gap;
                Put(falls ? whole : frame, "bridge-span", middle, false);
                if (n == first) Put(broken, "bridge-broken", middle, false);
                if (n == first + gap - 1) Put(broken, "bridge-broken", middle, true);
                if (n > 0) Put(n > first && n < first + gap ? whole : frame, "bridge-pier", End + Span * n, false);
            }
            frame.AddChild(whole);
            frame.AddChild(broken);
            AddChild(frame);
            _bridges.Add((whole, broken));
        }
        _stood = [.. _bridges.Select(_ => true)];
        foreach (Landscape.Thing thing in land.Things.Where(Floats))
        {
            MeshInstance3D boat = Piece(thing.Name);
            boat.Transform = new Transform3D(new Basis(Vector3.Up, thing.Turn).Scaled(Vector3.One * thing.Size), new Vector3(thing.X, 0, thing.Z));
            AddChild(boat);
            _boats.Add((boat, land.HeightAt(thing.X, thing.Z), thing.Name == "trawler" ? 1.4f : 0, thing.X * 0.37f));
        }
    }

    /// <summary>Boats: they lie on the sand at Ebb and float at Flood.</summary>
    public static bool Floats(Landscape.Thing thing) => thing.Name is "felucca" or "trawler";

    private static MeshInstance3D Piece(string name) => new() { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[1], MaterialOverride = Scenery.Paint(name) };

    private static void Put(Node3D parent, string name, float along, bool turned)
    {
        MeshInstance3D piece = Piece(name);
        piece.Transform = new Transform3D(turned ? new Basis(Vector3.Up, Mathf.Pi) : Basis.Identity, new Vector3(along, 0, 0));
        parent.AddChild(piece);
    }

    /// <summary>Called for every picture.</summary>
    public void Show(Snapshot now, float level, double clock, float delta, Effects effects)
    {
        for (int n = 0; n < _bridges.Count && n < now.BridgeStands.Length; n++)
        {
            bool stands = now.BridgeStands[n];
            (_bridges[n].Whole.Visible, _bridges[n].Broken.Visible) = (stands, !stands);
            Bridge bridge = _battle.Match.World.Map.Bridges[n];
            if (_stood[n] && !stands && clock > 0) Fall(bridge, level, effects);
            _stood[n] = stands;
            // The worse it is, the more it smokes, so that everybody sees how long it will hold.
            float hurt = 1 - now.BridgeHealth[n];
            if (hurt < 0.35f || !stands && hurt > 0.98f) continue;
            for (int s = -1; s <= 1; s += 2) effects.Burn(On(bridge, 0.5f + 0.16f * s, 5 * s), Mathf.Min(0.8f, hurt * 0.8f), delta);
        }
        foreach ((MeshInstance3D boat, float bed, float draft, float luck) in _boats)
        {
            float swell = (float)clock * 0.9f + luck;
            boat.Position = boat.Position with { Y = Mathf.Max(level - draft + 0.05f * Mathf.Sin(swell), bed + (draft > 0 ? -0.1f : 0.4f)) };
            if (level - draft < bed) continue; // aground
            boat.Rotation = new Vector3(0.02f * Mathf.Sin(swell * 0.8f), boat.Rotation.Y, 0.05f * Mathf.Sin(swell));
        }
    }

    /// <summary>A place on the road: how far along it from 0 to 1, and metres to the side.</summary>
    private static Vector3 On(Bridge bridge, float along, float side)
    {
        Vector2 from = new(bridge.Plan.From[0] / 1000f, bridge.Plan.From[1] / 1000f), to = new(bridge.Plan.To[0] / 1000f, bridge.Plan.To[1] / 1000f), at = from.Lerp(to, along) + (to - from).Normalized().Orthogonal() * side;
        return new Vector3(at.X, bridge.Plan.Deck / 1000f + 0.5f, at.Y);
    }

    private static void Fall(Bridge bridge, float level, Effects effects)
    {
        for (int n = 0; n < 7; n++)
        {
            Vector3 at = On(bridge, 0.2f + 0.1f * n, 12 * (GD.Randf() - 0.5f));
            effects.Explode(at, 1.3f);
            effects.Splash(at with { Y = level }, 3.5f);
        }
    }
}
