using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What stands together in the armoury.</summary>
public enum ArmouryKind { Soldiers, Vehicles, Ships, Aircraft, Defences, Buildings, Giants }

/// <summary>One piece of the armoury: where it stands, and what it does while somebody looks at it.</summary>
public sealed class ArmouryPiece(int slot, UnitType type, ArmouryKind kind, string bay, Vector3 home, float size, float high)
{
    /// <summary>Its number for the models: far behind those of the units that are tried.</summary>
    public readonly int Slot = slot;
    public readonly UnitType Type = type;
    public readonly ArmouryKind Kind = kind;
    /// <summary>The country it belongs to, or "nato" and "soviet" for what all of a union have.</summary>
    public readonly string Bay = bay;
    public readonly Vector3 Home = home;
    /// <summary>How long and how high it is, in m.</summary>
    public readonly float Size = size, High = high;
    public bool IsNato => Bay == "nato" || Country.Find(Bay)?.Union == Union.Nato;
    /// <summary>Whose paint it wears.</summary>
    public string Coat { get; set; } = bay switch { "nato" => "usa", "soviet" => "russia", _ => bay };

    // What it does now.
    public Vector3 Place = home;
    public float Heading, Speed;
    public float? Aim;
    /// <summary>How an aircraft lies in its turn, in radians.</summary>
    public float Bank;
    public bool Works;
    public int Rank;
    /// <summary>How much of it is broken, 0 to 1.</summary>
    public float Hurt;
    /// <summary>The middle of it, for the camera.</summary>
    public Vector3 Middle => Place + Vector3.Up * High * 0.5f;
}

/// <summary>
/// Where everything stands in the armoury. The two giants are in the middle; to the left of them NATO and its five countries, to the right the
/// Soviet Union and its five. In each bay from the water to the land: ships, soldiers, vehicles, defences, buildings, and aircraft above.
/// </summary>
public sealed class ArmouryPlan
{
    public const float Deck = 5, Stand = 0.45f, Edge = 226, Middle = 400;
    /// <summary>Half of the room between the unions, for the giants.</summary>
    private const float Gap = 46;
    /// <summary>In the order of the way outwards from the middle.</summary>
    public static readonly string[] Bays = ["nato", "usa", "france", "germany", "pakistan", "ukraine", "soviet", "russia", "china", "egypt", "north-korea", "iran"];

    public readonly List<ArmouryPiece> Pieces = [];
    /// <summary>From where to where a bay reaches.</summary>
    public readonly Dictionary<string, (float From, float To)> Reach = [];

    public ArmouryPlan(Catalogue types)
    {
        int slot = Snapshot.Capacity;
        foreach (bool nato in (ReadOnlySpan<bool>)[true, false])
        {
            float at = Gap;
            foreach (string bay in nato ? Bays[..6] : Bays[6..])
            {
                UnitType[] all = [.. types.All.Where(t => (t.Army == bay || t.Army == "all" && (bay is "nato" or "soviet")) && IsShown(t))];
                var rows = new List<(UnitType[] Row, float Z, float Up)>();
                Row(ArmouryKind.Ships, 1, 0, 0);
                Row(ArmouryKind.Soldiers, 1, 207, 0);
                Row(ArmouryKind.Vehicles, bay is "nato" or "soviet" ? 2 : 1, 184, -21);
                Row(ArmouryKind.Aircraft, bay is "nato" or "soviet" ? 2 : 1, 170, -34);
                Row(ArmouryKind.Defences, 1, 136, 0);
                Row(ArmouryKind.Buildings, bay is "nato" or "soviet" ? 3 : 1, 104, -29);
                float before = 0; // so wide are those of the first row that stand before the giant
                if (bay is "nato" or "soviet")
                {
                    int first = rows.FindIndex(r => KindOf(r.Row[0]) == ArmouryKind.Vehicles), many = 0;
                    UnitType[] tanks = rows[first].Row;
                    while (many < tanks.Length - 1 && before + WideOf(tanks[many]) < Gap - 4) before += WideOf(tanks[many++]);
                    float x = Middle + (nato ? -3 : 3), room = (Gap - 4 - before) / many;
                    foreach (UnitType type in tanks[..many])
                    {
                        float step = WideOf(type) + room;
                        Pieces.Add(new ArmouryPiece(--slot, type, ArmouryKind.Vehicles, bay, new Vector3(x + (nato ? -step : step) / 2, Deck + Stand, 206), SizeOf(type), HighOf(type)));
                        x += nato ? -step : step;
                    }
                    rows[first] = rows[first] with { Row = tanks[many..] };
                }
                float wide = Math.Max(26, rows.Max(r => r.Row.Sum(WideOf)));
                foreach ((UnitType[] row, float z, float up) in rows)
                {
                    float free = (wide - row.Sum(WideOf)) / row.Length, x = at;
                    foreach (UnitType type in row)
                    {
                        float half = WideOf(type) / 2 + free / 2;
                        x += half;
                        float size = SizeOf(type), high = HighOf(type), depth = KindOf(type) == ArmouryKind.Ships ? Edge + 5 + (type.IsBuilding ? type.Deep : size / 2) : z;
                        float over = up + (type.Mover == Mover.Air ? 4 + 5 * (rows.Count % 2) + 3 * Mathf.Sin(x * 1.3f) : 0);
                        Pieces.Add(new ArmouryPiece(--slot, type, KindOf(type), bay, new Vector3(Middle + (nato ? -x : x), KindOf(type) == ArmouryKind.Ships ? 0 : Deck + over + (type.IsBuilding || type.Mover == Mover.Air ? 0 : Stand), depth), size, high));
                        x += half;
                    }
                }
                Reach[bay] = nato ? (Middle - at - wide, Middle - at) : (Middle + at, Middle + at + wide);
                at += wide + 6;

                void Row(ArmouryKind kind, int count, float z, float step)
                {
                    UnitType[] those = [.. all.Where(t => KindOf(t) == kind).OrderBy(SizeOf)];
                    for (int n = 0; n < count; n++)
                        if (those.Where((_, k) => k % count == n).ToArray() is { Length: > 0 } row) rows.Add((row, z + n * step, kind == ArmouryKind.Aircraft ? 15 + 9 * n : 0));
                }
            }
            UnitType giant = types.All.First(t => t.IsGiant && t.Army == (nato ? "nato" : "soviet"));
            Pieces.Add(new ArmouryPiece(--slot, giant, ArmouryKind.Giants, giant.Army, new Vector3(Middle + (nato ? -27 : 27), Deck, 158), SizeOf(giant), HighOf(giant)));
        }
    }

    /// <summary>Everything that somebody can build. Not what stands on a map, and not what only comes out of something else.</summary>
    private static bool IsShown(UnitType type) => type.Role != Role.None && !type.IsGiant && type.Army != "none";

    public static ArmouryKind KindOf(UnitType type) => type.IsGiant ? ArmouryKind.Giants
        : type.IsBuilding ? type.OnWater ? ArmouryKind.Ships : type.Role is Role.Turret or Role.AntiAir or Role.Defence ? ArmouryKind.Defences : ArmouryKind.Buildings
        : type.Mover switch { Mover.Foot => ArmouryKind.Soldiers, Mover.Ship => ArmouryKind.Ships, Mover.Air => ArmouryKind.Aircraft, _ => ArmouryKind.Vehicles };

    private static float SizeOf(UnitType type) => type.IsBuilding ? Math.Max(type.Wide, type.Deep) * 2 : UnitModels.LengthOf(type);
    private static float HighOf(UnitType type) => type.IsBuilding ? Math.Max(5, SizeOf(type) * 0.45f) : UnitModels.HeightOf(type);
    private static float WideOf(UnitType type) => type.IsBuilding ? type.Wide * 2 + 4 : type.Mover switch
    {
        Mover.Foot => 7, Mover.Ship => 5 + SizeOf(type) * 0.27f, Mover.Air => 3 + SizeOf(type) * 0.95f, _ => 4 + SizeOf(type) * 0.6f,
    };
}
