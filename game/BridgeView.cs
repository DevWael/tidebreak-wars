using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The bridges of a map, whole or broken, and the boats that float on its water.</summary>
public partial class BridgeView : Node3D
{
    private const float Span = 8, End = 6;      // m: the length of a piece and of the part on the bank
    private readonly Battle _battle;
    private readonly List<(Node3D Whole, BridgeFall? Fall)> _bridges = [];
    private readonly List<CraneView> _cranes = [];
    private readonly List<(MeshInstance3D Boat, float Bed, float Draft, float Luck)> _boats = []; // Draft: how deep it lies in the water
    private readonly bool[] _stood;

    public BridgeView(Battle battle, Landscape land)
    {
        _battle = battle;
        foreach (Bridge bridge in battle.Match.World.Map.Bridges)
        {
            BridgePlan plan = bridge.Plan;
            if (plan.Crane)
            {
                var crane = new CraneView(battle, _bridges.Count);
                AddChild(crane);
                _cranes.Add(crane);
                _bridges.Add((crane, null));
                continue;
            }
            Vector3 from = new(plan.From[0] / 1000f, plan.Deck / 1000f, plan.From[1] / 1000f), to = new(plan.To[0] / 1000f, plan.Deck / 1000f, plan.To[1] / 1000f), way = (to - from).Normalized();
            var frame = new Node3D { Transform = new Transform3D(new Basis(way, Vector3.Up, way.Cross(Vector3.Up)), from) };
            Node3D whole = new();
            float length = (to - from).Length();
            int spans = Mathf.RoundToInt((length - 2 * End) / Span), gap = spans >= 6 ? 4 : 3, first = (spans - gap) / 2;
            Put(frame, "bridge-end", 0, false);
            Put(frame, "bridge-end", length, true);
            for (int n = 0; n < spans; n++)
            {
                float middle = End + Span * (n + 0.5f);
                bool falls = n >= first && n < first + gap;
                Put(falls ? whole : frame, "bridge-span", middle, false);
                if (n > 0) Put(n > first && n < first + gap ? whole : frame, "bridge-pier", End + Span * n, false);
            }
            frame.AddChild(whole);
            var fall = new BridgeFall(land, End + Span * first, gap, _bridges.Count);
            frame.AddChild(fall);
            AddChild(frame);
            _bridges.Add((whole, fall));
        }
        _stood = [.. _bridges.Select(_ => true)];
        foreach (Landscape.Thing thing in land.Things.Where(t => Floats(t) && !LifeView.Lives(battle.Map))) // where people live, they sail them: see LifeView.Traffic.cs
        {
            MeshInstance3D boat = Piece(thing.Name);
            boat.Transform = new Transform3D(new Basis(Vector3.Up, thing.Turn).Scaled(Vector3.One * thing.Size), new Vector3(thing.X, 0, thing.Z));
            AddChild(boat);
            _boats.Add((boat, land.HeightAt(thing.X, thing.Z), thing.Name == "trawler" ? TrawlerDraft : 0, thing.X * 0.37f));
        }
    }

    /// <summary>How deep a trawler goes, in m. Its deck is 1.2 m above its keel: deeper, and the sea would show through it.</summary>
    public const float TrawlerDraft = 0.75f;

    /// <summary>Boats: they lie on the sand at Ebb and float at Flood.</summary>
    public static bool Floats(Landscape.Thing thing) => thing.Name is "felucca" or "trawler";

    private static MeshInstance3D Piece(string name) => new() { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[1], MaterialOverride = Scenery.Paint(name) };

    private static void Put(Node3D parent, string name, float along, bool turned)
    {
        MeshInstance3D piece = Piece(name);
        piece.Transform = new Transform3D(turned ? new Basis(Vector3.Up, Mathf.Pi) : Basis.Identity, new Vector3(along, 0, 0));
        parent.AddChild(piece);
    }

    private bool _seen;

    /// <summary>Called for every picture.</summary>
    public void Show(Snapshot now, float level, double clock, float delta, Effects effects)
    {
        for (int n = 0; n < _bridges.Count && n < now.BridgeStands.Length; n++)
        {
            bool stands = now.BridgeStands[n];
            if (_bridges[n].Fall is not { } fall) continue; // a crane
            Bridge bridge = _battle.Match.World.Map.Bridges[n];
            if (stands && fall.Fallen) fall.Stand();
            else if (!stands && !fall.Fallen) { if (_seen && _stood[n]) fall.Begin(); else fall.Lie(level); }
            fall.Show(level, delta, effects);
            _bridges[n].Whole.Visible = stands && !fall.Hurts(now.BridgeHealth[n] switch { < 0.25f => 2, < 0.5f => 1, _ => 0 });
            _stood[n] = stands;
            // The worse it is, the more it smokes, so that everybody sees how long it will hold.
            float hurt = 1 - now.BridgeHealth[n];
            if (hurt < 0.25f || !stands && hurt > 0.98f) continue;
            int burns = hurt < 0.5f ? 1 : hurt < 0.75f ? 2 : 4;
            for (int s = 0; s < burns; s++) effects.Burn(On(bridge, 0.5f + 0.13f * (s % 2 == 0 ? 1 : -1) * (1 + s / 2), 4.5f * (s % 3 - 1)), burns switch { 1 => 0.15f, 2 => 0.55f, _ => 0.9f }, delta, 1.5f);
        }
        foreach (CraneView crane in _cranes) crane.Show(now);
        _seen = true; // what lies already at the first picture fell long ago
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
}
