using Godot;
using TidebreakWars.Rules;
using Made = TidebreakWars.Game.Mason.Made;

namespace TidebreakWars.Game;

/// <summary>
/// What lies in the four corners that a gun leaves free on its own ground: rounds, boxes, sacks, a drum with its cable, and the empty cases, more of them the more it has fired.
/// Nothing lies outside that ground, so no tank drives through it and no neighbour stands in it. Two men stand there in peace; when an enemy comes they go inside. For the eye only. docs/strongholds.md
/// </summary>
public sealed partial class GunStores : Node3D
{
    private enum Item { Shells, Crates, Sacks, Drum, Missiles, Fuel, Cases }

    private sealed class Yard
    {
        public Vector3 Place;
        public string Model = "";
        public double Asked = -99;
        public List<(Item Item, Transform3D Where)> Lies = [];
        public Vector3? Stacks, Watches; // where the one stands who counts the rounds, and the one behind the sacks
    }

    private readonly Throng[] _lists;
    private readonly Dictionary<int, Yard> _yards = [];
    private readonly Landscape? _land;

    /// <summary>How many things lie beside guns now: for the self-test.</summary>
    internal int Count => _lists.Sum(l => l.Count);
    /// <summary>How far something sticks out of the ground of its gun, in m: for the self-test.</summary>
    internal float Furthest(int slot, UnitType type, Vector3 place) => _yards.TryGetValue(slot, out Yard? yard)
        ? yard.Lies.SelectMany(l => _lists[(int)l.Item].Draw.Mesh.GetFaces().Select(f => l.Where * f - place)).Select(p => Math.Max(Math.Abs(p.X) - type.Wide, Math.Abs(p.Z) - type.Deep)).DefaultIfEmpty(-1).Max() : -1;

    public GunStores(Landscape? land, Aabb field)
    {
        _land = land;
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://wall.gdshader") };
        paint.SetShaderParameter("walls_map", Ahead.Load<Texture2D>(BuildingModels.WallsFile));
        _lists = [.. Enum.GetValues<Item>().Select(i => Throng.Under(this, ShapeOf(i), paint, field, i == Item.Cases ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On))];
    }

    private static ArrayMesh ShapeOf(Item item)
    {
        var mason = new Mason(40 + (int)item);
        mason.Own(Vector3.Zero, 2);
        switch (item)
        {
            case Item.Shells:
                mason.Block(new(0, 0.08f, 0), new(1.5f, 0.14f, 0.95f), Made.Wood, 0.02f);
                for (int x = 0; x < 4; x++)
                    for (int z = 0; z < 2; z++)
                    {
                        if (x == 3 && z == 1) continue; // one is gone already
                        var at = new Vector3(-0.54f + x * 0.36f, 0.15f, -0.22f + z * 0.44f);
                        mason.Bar(at, at + Vector3.Up * 0.62f, 0.13f, Made.Brass, sides: 8).Bar(at + Vector3.Up * 0.62f, at + Vector3.Up * 0.74f, 0.13f, Made.Steel, 0.11f, 8).Bar(at + Vector3.Up * 0.74f, at + Vector3.Up * 1.04f, 0.115f, x % 2 == 0 ? Made.Khaki : Made.Red, 0.01f, 8);
                    }
                break;
            case Item.Crates:
                mason.Block(new(-0.35f, 0.21f, 0), new(1.0f, 0.42f, 0.55f), Made.Khaki, 0.03f).Block(new(-0.30f, 0.60f, 0.03f), new(0.98f, 0.36f, 0.52f), Made.Khaki, 0.03f, turned: new Basis(Vector3.Up, 0.12f));
                mason.Block(new(-0.30f, 0.60f, 0.30f), new(0.52f, 0.14f, 0.02f), Made.Team, 0).Block(new(-0.3f, 0.79f, 0.03f), new(0.56f, 0.03f, 0.26f), Made.Team, 0.01f, turned: new Basis(Vector3.Up, 0.12f));
                mason.Block(new(0.62f, 0.17f, 0.15f), new(0.62f, 0.34f, 0.9f), Made.Wood, 0.02f, turned: new Basis(Vector3.Up, -0.3f)).Block(new(0.68f, 0.35f, -0.42f), new(0.60f, 0.62f, 0.05f), Made.Wood, 0.01f, turned: new Basis(Vector3.Up, -0.3f) * new Basis(Vector3.Right, -0.35f));
                for (int n = 0; n < 4; n++) mason.Bar(new(0.42f + n * 0.13f, 0.38f, -0.10f + n * 0.04f), new(0.53f + n * 0.13f, 0.38f, 0.42f + n * 0.04f), 0.055f, Made.Brass, 0.03f, 6);
                break;
            case Item.Sacks:
                for (int row = 0; row < 4; row++)
                    for (int n = 0; n < 3 - row % 2; n++)
                    {
                        float a = (n - (2 - row % 2) / 2f) * 0.32f;
                        mason.Bag(new(2.1f * Mathf.Sin(a), 0.15f + row * 0.25f, 2.1f * Mathf.Cos(a) - 2.0f), a, 0.74f, Made.Bag, 0.46f, 0.30f);
                    }
                break;
            case Item.Drum:
                mason.Bar(new(-0.45f, 0.72f, 0), new(-0.37f, 0.72f, 0), 0.70f, Made.Wood, sides: 12).Bar(new(0.37f, 0.72f, 0), new(0.45f, 0.72f, 0), 0.70f, Made.Wood, sides: 12).Bar(new(-0.37f, 0.72f, 0), new(0.37f, 0.72f, 0), 0.50f, Made.Steel, sides: 10);
                mason.Block(new(0, 0.5f, 1.3f), new(0.75f, 1.0f, 0.5f), Made.Khaki, 0.04f).Block(new(0, 0.72f, 1.03f), new(0.5f, 0.22f, 0.04f), Made.Lamp, 0.01f).Block(new(0, 1.02f, 1.3f), new(0.6f, 0.05f, 0.36f), Made.Team, 0.01f);
                mason.Bar(new(0.1f, 0.06f, 0.1f), new(0.16f, 0.05f, 1.1f), 0.06f, Made.Steel, sides: 5);
                break;
            case Item.Missiles:
                foreach ((float y, float z) in ((float, float)[])[(0.46f, 0), (1.06f, 0.12f)]) // one box on the other
                {
                    mason.Block(new(0, y, z), new(0.54f, 0.52f, 2.0f), Made.Khaki, 0.06f, floor: true).Block(new(0, y, z + 1.02f), new(0.40f, 0.40f, 0.05f), Made.Red, 0.02f).Block(new(0, y + 0.27f, z + 0.2f), new(0.34f, 0.03f, 0.9f), Made.Team, 0.01f);
                    foreach (float at in (float[])[-0.65f, 0.65f]) mason.Block(new(0, y - 0.33f, at), new(0.62f, 0.14f, 0.16f), Made.Wood, 0.02f);
                }
                break;
            case Item.Fuel:
                foreach ((float x, float z, Made made) in ((float, float, Made)[])[(-0.38f, 0, Made.Red), (0.34f, 0.1f, Made.Red), (0, 0.68f, Made.Team)])
                {
                    mason.Bar(new(x, 0, z), new(x, 1.0f, z), 0.33f, made, sides: 10, cap: Made.Steel);
                    foreach (float y in (float[])[0.33f, 0.66f]) mason.Bar(new(x, y, z), new(x, y + 0.05f, z), 0.355f, Made.Steel, sides: 10);
                }
                break;
            default:
                for (int n = 0; n < 16; n++)
                {
                    float a = mason.Any(0, Mathf.Tau), far = Mathf.Sqrt(mason.Luck) * 0.85f, turn = mason.Any(0, Mathf.Tau), high = 0.09f + 0.26f * (1 - far) * mason.Luck;
                    var at = new Vector3(far * Mathf.Sin(a), high, far * Mathf.Cos(a));
                    mason.Bar(at, at + new Vector3(Mathf.Sin(turn) * 0.42f, mason.Any(-0.03f, 0.10f), Mathf.Cos(turn) * 0.42f), 0.085f, Made.Brass, sides: 6, cap: n % 3 == 0 ? Made.Core : Made.Brass);
                }
                break;
        }
        return mason.Done();
    }

    private static Item[] ItemsOf(UnitType type) => type.Guns.FirstOrDefault()?.Flight switch
    {
        Flight.Missile or Flight.Rocket or Flight.Drone or Flight.Torpedo => [Item.Missiles, Item.Crates],
        Flight.Flame => [Item.Fuel, Item.Crates],
        Flight.Beam or Flight.Lightning => [Item.Drum, Item.Crates],
        null => [Item.Drum],
        _ when type.Guns[0].DamageType == DamageType.Energy => [Item.Drum, Item.Crates],
        _ => [Item.Shells, Item.Crates],
    };

    private static bool Shoots(UnitType type) => type.Guns.FirstOrDefault() is { } gun && gun.Flight is Flight.Shell or Flight.Lob or Flight.Bolt && gun.DamageType != DamageType.Energy;

    /// <summary>How far the foot of a model reaches towards its corners, in m, where it leaves any room there.</summary>
    private static readonly Dictionary<string, float> Feet = new()
    {
        ["concord-sentinel"] = 2.9f, ["concord-skyguard"] = 3.3f, ["lens-tower"] = 2.9f, ["pulse-array"] = 4.2f, ["vanishing-gun"] = 5.7f, ["iron-watch"] = 3.9f, ["field-turret"] = 1.8f, ["fort-gun"] = 3.1f,
        ["ironward-pillbox"] = 5.2f, ["ironward-flak"] = 3.3f, ["siege-mortar"] = 5.8f, ["fire-gate"] = 3.8f, ["winter-tower"] = 4.6f, ["firework-battery"] = 5.1f, ["tunnel-gun"] = 6.2f, ["storm-coil"] = 4.4f, ["windmill-coil"] = 3.8f, ["falcon-loft"] = 3.9f,
    };
    /// <summary>How wide each thing is and how deep, in m: this is how near to a corner it can lie.</summary>
    private static readonly Vector2[] Sizes = [new(1.5f, 0.95f), new(1.9f, 1.0f), new(2.1f, 0.6f), new(2.3f, 1.0f), new(2.2f, 0.62f), new(1.4f, 1.3f), new(1.5f, 1.3f)];

    private Yard Lay(int slot, UnitType type, Vector3 place, float heading)
    {
        var yard = new Yard { Place = place, Model = type.Model };
        float half = type.Wide, deep = type.Deep, root = Mathf.Sqrt(2), corner = (half + deep) / root; // the half of its ground, in m: a cell has 2
        float free = corner - Feet.GetValueOrDefault(type.Model, 99);
        if (free < 0.4f) return yard; // it fills its ground
        int side = slot % 2 == 0 ? 1 : -1; // not all the same way round
        var turn = new Basis(Vector3.Up, heading);
        Item[] items = ItemsOf(type);
        bool has = Put(items[0], side, -1), covers = Put(Item.Sacks, side, 1);
        if (items.Length > 1) Put(items[1], -side, 1);
        if (Shoots(type)) Put(Item.Cases, -side, -1);
        // Between the foot and what lies there is room for a man.
        if (free < 1.1f) return yard;
        if (has) yard.Stacks = On(side, -1, free - 0.35f, Math.Min(0.9f, free - 0.5f));
        if (covers) yard.Watches = On(side, 1, free - 0.35f, 0);
        return yard;

        // How far from the corner towards the middle, and how far to the side. It faces outwards.
        Vector3 On(int x, int z, float inwards, float aside)
        {
            Vector3 at = place + turn * new Vector3(x * (half - (inwards + aside) / root), 0, z * (deep - (inwards - aside) / root));
            if (_land != null) at.Y = _land.HeightAt(at.X, at.Z);
            return at;
        }
        bool Put(Item item, int x, int z)
        {
            Vector2 size = Sizes[(int)item];
            float scale = Math.Clamp((free + 0.35f) / (size.X / 2 + size.Y), 0.6f, 1);
            Vector3 at = On(x, z, scale * (size.X + size.Y) / 2, 0);
            if (Math.Abs(at.Y - place.Y) > 0.9f) return false;
            bool along = item is Item.Drum or Item.Missiles; // their long side is z
            yard.Lies.Add((item, new Transform3D(turn * new Basis(Vector3.Up, Mathf.Atan2(x, z) + (along ? Mathf.Pi / 2 : 0)) * Basis.FromScale(Vector3.One * scale), at).TranslatedLocal(item == Item.Drum ? new Vector3(0, 0, -0.45f) : Vector3.Zero)));
            return true;
        }
    }

    public void Begin() { foreach (Throng list in _lists) list.Begin(); }
    public void End() { foreach (Throng list in _lists) list.End(); }

    /// <param name="mans">How many are at their posts, 0 to 1.</param>
    /// <param name="near">Points of the picture for a metre.</param>
    public void Draw(int slot, UnitType type, Vector3 place, float heading, Color colour, float mans, int shots, double clock, float near, Dressing dress)
    {
        if (!_yards.TryGetValue(slot, out Yard? yard) || yard.Model != type.Model || yard.Place.DistanceSquaredTo(place) > 0.04f) _yards[slot] = yard = Lay(slot, type, place, heading);
        var look = new Color(0, 0, 0.3f, 0);
        foreach ((Item item, Transform3D where) in yard.Lies)
        {
            if (item == Item.Cases) { if (shots > 0) _lists[(int)item].Put(where.ScaledLocal(new Vector3(1, 1, 1) * Math.Min(1, 0.35f + shots * 0.03f)), colour, look); }
            else _lists[(int)item].Put(where, colour, look);
        }
        if (near * 1.9f < 8 || mans > 0.9f) return;
        CrewKind kind = Posts.Under(type.Army == "soviet" ? CrewKind.Kanonier : CrewKind.Gunner, colour); // no text
        if (yard.Stacks is { } stacks) Stand(13, stacks, 0, (int)((clock + slot * 7) / 17) % 3 == 0 ? "rubs" : "stand"); // no text
        if (yard.Watches is { } watches) Stand(14, watches, 0.35f * Mathf.Sin((float)clock * 0.13f + slot), (int)((clock + slot * 5) / 14) % 4 == 0 ? "stand" : "watch"); // no text

        // In peace he looks outwards. When somebody comes he goes inside, and after the fight he comes out again.
        void Stand(int who, Vector3 at, float turn, string move)
        {
            Vector3 inwards = (place - at) with { Y = 0 };
            float far = mans * 2.2f;
            if (mans > 0.02f) dress.Man(kind, slot * 16 + who, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(inwards.X, inwards.Z)), at + inwards.Normalized() * far), "walk", far / dress.StrideOf(kind, "walk") % 1, colour); // no text
            else dress.Man(kind, slot * 16 + who, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-inwards.X, -inwards.Z) + turn), at), move, null, colour);
        }
    }
}
