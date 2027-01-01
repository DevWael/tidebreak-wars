using Godot;
using TidebreakWars.Rules;
using Made = TidebreakWars.Game.Mason.Made;

namespace TidebreakWars.Game;

/// <summary>
/// What lies and who works on the ground around a gun: rounds, boxes, sacks, a drum with its cable, and the empty cases, more of them the more it has fired. One man
/// fetches what it shoots, another one stands at the sacks, looks out and points at what comes. For the eye only: they block nothing and are no targets. docs/strongholds.md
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
        public Vector3 Stack, Foot, Post; // where the rounds lie, where they are handed in, where the one who looks out stands
        public bool Serves, Posted;
    }

    private readonly Throng[] _lists;
    private readonly Dictionary<int, Yard> _yards = [];
    private readonly Landscape? _land;

    /// <summary>Whether a place is free of other buildings and of walls.</summary>
    public Func<int, Vector3, bool>? Free { get; set; }
    /// <summary>How many things lie beside guns now: for the self-test.</summary>
    internal int Count => _lists.Sum(l => l.Count);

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
                for (int row = 0; row < 5; row++)
                    for (int n = 0; n < 5 - row / 2; n++)
                    {
                        float a = (n - (5 - row / 2 - 1) / 2f) * 0.29f + (row % 2) * 0.10f;
                        mason.Bag(new(2.1f * Mathf.Sin(a), 0.10f + row * 0.18f, 2.1f * Mathf.Cos(a) - 2.1f), a);
                        if (row < 2) mason.Bag(new(1.75f * Mathf.Sin(a + 0.1f), 0.10f + row * 0.18f, 1.75f * Mathf.Cos(a + 0.1f) - 2.1f), a);
                    }
                break;
            case Item.Drum:
                mason.Bar(new(-0.45f, 0.72f, 0), new(-0.37f, 0.72f, 0), 0.70f, Made.Wood, sides: 12).Bar(new(0.37f, 0.72f, 0), new(0.45f, 0.72f, 0), 0.70f, Made.Wood, sides: 12).Bar(new(-0.37f, 0.72f, 0), new(0.37f, 0.72f, 0), 0.50f, Made.Steel, sides: 10);
                mason.Block(new(0, 0.5f, 1.3f), new(0.75f, 1.0f, 0.5f), Made.Khaki, 0.04f).Block(new(0, 0.72f, 1.03f), new(0.5f, 0.22f, 0.04f), Made.Lamp, 0.01f).Block(new(0, 1.02f, 1.3f), new(0.6f, 0.05f, 0.36f), Made.Team, 0.01f);
                mason.Bar(new(0.1f, 0.06f, 0.1f), new(0.16f, 0.05f, 1.1f), 0.06f, Made.Steel, sides: 5).Bar(new(0, 0.06f, 0.3f), new(-1.6f, 0.05f, 0.9f), 0.06f, Made.Steel, sides: 5);
                break;
            case Item.Missiles:
                foreach (float x in (float[])[-0.42f, 0.42f])
                {
                    mason.Block(new(x, 0.62f, 0), new(0.52f, 0.52f, 2.3f), Made.Khaki, 0.06f, floor: true).Block(new(x, 0.62f, 1.17f), new(0.40f, 0.40f, 0.05f), Made.Red, 0.02f).Block(new(x, 0.89f, 0.2f), new(0.34f, 0.03f, 0.9f), Made.Team, 0.01f);
                    foreach (float z in (float[])[-0.75f, 0.75f]) mason.Block(new(x, 0.17f, z), new(0.62f, 0.36f, 0.16f), Made.Wood, 0.02f);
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

    private Yard Lay(int slot, UnitType type, Vector3 place, float heading)
    {
        float half = type.Wide, deep = type.Deep; // the half of its ground, in m: a cell has 2
        var yard = new Yard { Place = place, Model = type.Model };
        int side = slot % 2 == 0 ? 1 : -1; // not all the same way round
        var turn = new Basis(Vector3.Up, heading);
        bool Put(Item item, float x, float z, float turned, out Vector3 at)
        {
            at = place + turn * new Vector3(x, 0, z);
            if (_land != null) at.Y = _land.HeightAt(at.X, at.Z);
            if (Math.Abs(at.Y - place.Y) > 0.9f || Free?.Invoke(slot, at) == false) return false;
            yard.Lies.Add((item, new Transform3D(turn * new Basis(Vector3.Up, turned), at)));
            return true;
        }
        Item[] items = ItemsOf(type);
        bool has = Put(items[0], side * (half + 0.95f), -deep * 0.35f, Mathf.Pi / 2 + 0.06f * (slot % 5 - 2), out yard.Stack);
        if (items.Length > 1) Put(items[1], -side * (half + 0.80f), -deep * 0.45f, Mathf.Pi / 2 * side + 0.2f, out _);
        yard.Posted = Put(Item.Sacks, side * (half + 0.55f), deep + 0.45f, side * 0.62f, out Vector3 sacks);
        Put(Item.Sacks, -side * (half + 0.55f), deep + 0.45f, -side * 0.62f, out _);
        if (Shoots(type)) Put(Item.Cases, -side * (half + 0.60f), deep * 0.28f, slot * 0.7f, out _);
        yard.Serves = has && type.Guns.Length > 0;
        yard.Foot = yard.Stack + turn * new Vector3(-side * 0.75f, 0, deep * 0.55f);
        yard.Stack += turn * new Vector3(-side * 0.1f, 0, 0.95f);
        yard.Post = sacks - turn * new Vector3(side * 0.45f, 0, 0.75f);
        return yard;
    }

    public void Begin() { foreach (Throng list in _lists) list.Begin(); }
    public void End() { foreach (Throng list in _lists) list.End(); }

    /// <param name="mans">How many are at their posts, 0 to 1.</param>
    /// <param name="looks">Where the gun looks, in the world.</param>
    /// <param name="near">Points of the picture for a metre.</param>
    public void Draw(int slot, UnitType type, Vector3 place, float heading, Color colour, float mans, float looks, int shots, double since, double clock, float near, Dressing dress, bool calls)
    {
        if (!_yards.TryGetValue(slot, out Yard? yard) || yard.Model != type.Model || yard.Place.DistanceSquaredTo(place) > 0.04f || clock - yard.Asked > 2.5 || clock < yard.Asked)
        {
            _yards[slot] = yard = Lay(slot, type, place, heading);
            yard.Asked = clock + slot % 9 * 0.1;
        }
        var look = new Color(0, 0, 0.3f, 0);
        foreach ((Item item, Transform3D where) in yard.Lies)
        {
            if (item == Item.Cases) { if (shots > 0) _lists[(int)item].Put(where.ScaledLocal(new Vector3(1, 1, 1) * Math.Min(1.15f, 0.35f + shots * 0.035f)), colour, look); }
            else _lists[(int)item].Put(where, colour, look);
        }
        if (near * 1.9f < 8) return;
        CrewKind kind = Posts.Under(type.Army == "soviet" ? CrewKind.Kanonier : CrewKind.Gunner, colour); // no text
        if (yard.Serves)
        {
            // In the fight he runs to and fro with a box, and else he stands beside what he has to carry.
            if (mans < 0.05f) Stand(0, yard.Stack, heading + Mathf.Pi * 0.6f, (int)((clock + slot * 7) / 17) % 3 == 0 ? "rubs" : "stand"); // no text
            else
            {
                float far = yard.Stack.DistanceTo(yard.Foot), goes = far / 1.5f, waits = 0.9f, at = (float)((clock + slot) % (2 * (goes + waits)));
                bool back = at > goes + waits;
                float into = back ? at - goes - waits : at, share = Math.Min(1, into / goes);
                Vector3 from = back ? yard.Foot : yard.Stack, to = back ? yard.Stack : yard.Foot, way = to - from;
                float turn = Mathf.Atan2(way.X, way.Z);
                string move = back ? share < 1 ? "walk" : "stand" : "carry"; // no text
                if (share >= 1 && !back) move = "serve"; // no text
                dress.Man(kind, slot * 16 + 13, new Transform3D(new Basis(Vector3.Up, share >= 1 && !back ? Mathf.Atan2(place.X - to.X, place.Z - to.Z) : turn), from.Lerp(to, share)), move, share < 1 ? share * far / dress.StrideOf(kind, move) : null, colour);
            }
        }
        if (yard.Posted)
        {
            string move = since < 1.1 ? "duck" : calls ? "points" : mans > 0.3f ? "watch" : (int)((clock + slot * 5) / 14) % 4 == 0 ? "stand" : "watch"; // no text
            dress.Man(kind, slot * 16 + 14, new Transform3D(new Basis(Vector3.Up, looks), yard.Post), move, since < 1.1 ? (float)since / 1.1f : null, colour);
        }

        void Stand(int who, Vector3 at, float turn, string move) => dress.Man(kind, slot * 16 + 13 + who, new Transform3D(new Basis(Vector3.Up, turn), at), move, null, colour);
    }
}
