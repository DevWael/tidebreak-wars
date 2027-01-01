using System.Collections.Concurrent;
using Godot;

namespace TidebreakWars.Game;

/// <summary>The small models of life in the world. None of them is a unit, and none carries the colour of a side.</summary>
public enum LifeKind
{
    // People.
    Man, Woman, Farmer, Fisher, Winter, Child, Worker, Cook, Pilot,
    // Animals.
    Sheep, Lamb, Dog, Cow, Buffalo, Donkey, Goat, Hen, Heron, Wader, Goose, HeronFlying, WaderFlying, Seal, Dolphin, Whale, Fluke,
    // What rolls.
    Car, Pickup, Van, Tractor, Trailer, Cart, Bicycle, Handcart, Moped, Forklift, Tug, Lorry, FuelCart,
    // Boats. The empty ones lie on the sand or at a quay.
    Dinghy, Sailboat, Longboat, Smack, WeddingBoat, Skiff, DinghyEmpty, SailboatEmpty, LongboatEmpty, SmackEmpty,
    // Rails and ropes.
    Engine, Wagon, Coach, CableCar, Pylon, Halt,
    // Things.
    Washing, Stall, Nets, FishRack, Woodpile, Hay, Baskets, CrabPots, Well, Bench, Hive, FieldKitchen, ToolCart, WeldSet, CrateStack,
    Easel, Campfire, LampPost, Fence, Scarecrow, Doorway, DoorLeaf, Lantern, Kite, KiteLine, Broom,
}

/// <summary>
/// Makes the models of <see cref="LifeKind"/> in code (LifeShape), each once near and once far. +Z is ahead, +Y is up, and y = 0 is
/// the ground, the waterline, or the rope of a cable car. life.gdshader moves them. The signs are:
/// legs: Left is ahead at phase 90 degrees. Arms: lift turns them forward and up. Neck: lift above 0 turns it down (<see cref="GrazeOf"/>).
/// Wings: lift above 0 turns them up. Wheels: a growing phase rolls ahead.
/// </summary>
public static partial class LifeModels
{
    private const float HipsUp = 0.95f, ShouldersUp = 1.42f;

    private sealed record Parts(Godot.Collections.Array Data, float Size, int Triangles);

    private static readonly ConcurrentDictionary<(LifeKind, bool), Lazy<Parts>> Ready = new();
    private static readonly Dictionary<(LifeKind, bool), ArrayMesh> Meshes = [];

    /// <summary>The model as one sees it from near.</summary>
    public static ArrayMesh Near(LifeKind kind) => MeshOf(kind, true);

    /// <summary>The same with fewer sides and without small parts.</summary>
    public static ArrayMesh Far(LifeKind kind) => MeshOf(kind, false);

    private static ArrayMesh MeshOf(LifeKind kind, bool near)
    {
        lock (Meshes)
        {
            if (Meshes.TryGetValue((kind, near), out ArrayMesh? mesh) && GodotObject.IsInstanceValid(mesh)) return mesh;
            return Meshes[(kind, near)] = LifeShape.Made(PartsOf(kind, near).Data);
        }
    }

    /// <summary>Works out both models of a kind without making a mesh: this can be done beside the game. After it, Near and Far are quick.</summary>
    public static void Prepare(LifeKind kind) { _ = PartsOf(kind, true); _ = PartsOf(kind, false); }

    /// <summary>All meshes, while a match loads, and not when the first one of a kind is seen. Later matches have them already.</summary>
    public static void MakeAll() { foreach (LifeKind kind in Enum.GetValues<LifeKind>()) { Near(kind); Far(kind); } }

    /// <summary>Development only: works everything out anew and tells how long it took, in ms.</summary>
    public static double Measure()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (LifeKind kind in Enum.GetValues<LifeKind>()) foreach (int round in (ReadOnlySpan<int>)[8, 4]) { var shape = new LifeShape(round); Build(shape, kind); shape.Data(); }
        return clock.Elapsed.TotalMilliseconds;
    }

    private static Parts PartsOf(LifeKind kind, bool near) => Ready.GetOrAdd((kind, near), static key => new Lazy<Parts>(() =>
    {
        var shape = new LifeShape(key.Item2 ? 8 : 4);
        Build(shape, key.Item1);
        return new Parts(shape.Data(), shape.Room().GetLongestAxisSize(), shape.Triangles);
    })).Value;

    /// <summary>Its longest side in m.</summary>
    public static float SizeOf(LifeKind kind) => PartsOf(kind, true).Size;

    public static int TrianglesOf(LifeKind kind, bool near) => PartsOf(kind, near).Triangles;

    /// <summary>A thing, which is remembered in the fog, and not a living one or one that moves.</summary>
    public static bool Stays(LifeKind kind) => kind is LifeKind.Pylon or LifeKind.Halt or LifeKind.Skiff or (>= LifeKind.DinghyEmpty and <= LifeKind.SmackEmpty) or (>= LifeKind.Washing and < LifeKind.Kite);

    /// <summary>Whether it is drawn a little larger from far away. Boats and what stands still have their size.</summary>
    public static bool Grows(LifeKind kind) => kind <= LifeKind.FuelCart;

    /// <summary>The radius of its wheels in m, or 0. The phase grows by the way divided by it.</summary>
    public static float WheelOf(LifeKind kind) => kind switch
    {
        LifeKind.Car => 0.30f, LifeKind.Pickup => 0.36f, LifeKind.Van => 0.33f, LifeKind.Tractor => 0.68f, LifeKind.Trailer => 0.38f, LifeKind.Cart => 0.55f,
        LifeKind.Bicycle => 0.34f, LifeKind.Handcart => 0.32f, LifeKind.Moped => 0.27f, LifeKind.Forklift => 0.30f, LifeKind.Tug => 0.34f, LifeKind.Lorry => 0.46f, LifeKind.FuelCart => 0.32f,
        LifeKind.Engine or LifeKind.Wagon or LifeKind.Coach => 0.32f, _ => 0,
    };

    /// <summary>How far the neck of an animal is lifted (here: turned down) until its mouth is at the ground, in radians, or 0.</summary>
    public static float GrazeOf(LifeKind kind) => kind switch
    {
        LifeKind.Sheep or LifeKind.Lamb => 1.25f, LifeKind.Goat => 1.35f, LifeKind.Cow => 1.15f, LifeKind.Buffalo => 0.95f, LifeKind.Donkey => 1.5f, LifeKind.Dog => 1.0f,
        LifeKind.Hen => 1.7f, LifeKind.Goose => 2.2f, LifeKind.Heron => 2.0f, LifeKind.Wader => 1.4f, _ => 0,
    };

    /// <summary>How far ahead of the origin of a cart the middle of the animal stands that pulls it, in m, or 0.</summary>
    public static float PullOf(LifeKind kind) => kind == LifeKind.Cart ? 2.0f : 0;

    private static void Build(LifeShape s, LifeKind kind)
    {
        switch (kind)
        {
            case <= LifeKind.Pilot: Person(s, kind); break;
            case <= LifeKind.Fluke: Animal(s, kind); break;
            case <= LifeKind.FuelCart: Vehicle(s, kind); break;
            case <= LifeKind.SmackEmpty: Boat(s, kind); break;
            case <= LifeKind.Halt: Rail(s, kind); break;
            default: Thing(s, kind); break;
        }
    }

    /// <summary>A body that stands up: rings with height, half width and half depth.</summary>
    private static LifeShape Up(this LifeShape s, float x, float z, (float Y, float Wide, float Deep)[] rings, int closed = 0, int sides = 0) =>
        s.Tube([.. rings.Select(r => (new Vector3(x, r.Y, z), r.Wide, r.Deep))], sides, closed);

    /// <summary>A cloth that lies around the front of a body, like an apron. The rings are those of the body, a little wider.</summary>
    /// <param name="spread">How far around it goes to each side, in radians.</param>
    private static void Apron(LifeShape s, float spread, params (float Y, float Wide, float Deep)[] rings)
    {
        int parts = s.Fine ? 4 : 2;
        for (int r = 0; r < rings.Length - 1; r++)
            for (int n = 0; n < parts; n++)
            {
                (float sa, float ca) = MathF.SinCos((n * 2f / parts - 1) * spread);
                (float sb, float cb) = MathF.SinCos(((n + 1) * 2f / parts - 1) * spread);
                ((float y, float w, float d), (float yl, float wl, float dl)) = (rings[r], rings[r + 1]);
                s.Quad(new(w * sa, y, d * ca), new(w * sb, y, d * cb), new(wl * sb, yl, dl * cb), new(wl * sa, yl, dl * ca));
            }
    }

    /// <summary>A straight board or beam between two places, square, with its lids only from near.</summary>
    private static LifeShape Beam(this LifeShape s, Vector3 from, Vector3 to, float thick) => s.Bar(from, to, thick, thick, 1, s.Fine ? 4 : 3, s.Fine ? 3 : 0);
}
