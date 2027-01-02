using Godot;
using TidebreakWars.Rules;
using Made = TidebreakWars.Game.Mason.Made;

namespace TidebreakWars.Game;

/// <summary>
/// The parts of the walls of both unions, made here and not loaded: docs/strongholds.md. An arm goes from the middle of a piece to its edge, so
/// that one shape makes straight runs, corners and crossings. Each is built of what the coast gives: stone, sand or ice.
/// </summary>
public static class WallShapes
{
    /// <summary>Arm and Armed: x from 0 to 2 m, the second with sacks on top. Post: around the middle. Tower: at both ends of a gate. Leaf and Sill: a gate, x from -2 to 2 m. Stone: 1 m, for rubble.</summary>
    public enum Part { Arm, Armed, Post, Tower, Leaf, Sill, Stone }
    /// <summary>What the coast gives to build with.</summary>
    public enum Coast { Stone, Sand, Ice }

    private const float Deep = -2.2f; // m: so far they go down into uneven ground

    /// <summary>How far a leaf goes down until the ground hides it.</summary>
    public const float LeafHigh = 3.75f;
    /// <summary>Where a guard stands on the tower of a gate.</summary>
    public static float DeckOf(Union union) => union == Union.Nato ? 4.35f : 4.55f;

    public static ArrayMesh Of(Union union, Part part, Coast coast)
    {
        var mason = new Mason(7 + (int)part * 13 + (int)coast * 5);
        switch (part)
        {
            case Part.Arm or Part.Armed when union == Union.Nato: NatoArm(mason, coast, part == Part.Armed); break;
            case Part.Arm or Part.Armed: SovietArm(mason, coast, part == Part.Armed); break;
            case Part.Post when union == Union.Nato: NatoPost(mason, coast); break;
            case Part.Post: SovietPost(mason, coast); break;
            case Part.Tower when union == Union.Nato: NatoTower(mason, coast); break;
            case Part.Tower: SovietTower(mason, coast); break;
            case Part.Leaf when union == Union.Nato: NatoLeaf(mason); break;
            case Part.Leaf: SovietLeaf(mason); break;
            case Part.Sill:
                mason.Own(Vector3.Zero, 2).Block(new(0, -0.42f, 0), new(4, 1.1f, 4.0f), Made.Steel, 0.05f, 0, new(0, 0.25f));
                foreach (float z in (float[])[-1.55f, 1.55f]) mason.Block(new(0, -0.32f, z), new(4, 1, 0.55f), Made.Stripes, 0);
                foreach (float z in (float[])[-0.62f, 0.62f]) mason.Block(new(0, -0.34f, z), new(4, 1, 0.22f), Made.Red, 0.03f);
                break;
            default: mason.Own(Vector3.Zero, 2).Block(Vector3.Zero, new(0.92f, 0.78f, 0.92f), coast == Coast.Ice ? Made.Ice : Made.Cast, 0.12f, 0.16f, floor: true); break;
        }
        return mason.Done();
    }

    /// <summary>What is inside of a wall, and what one sees when its blocks are gone: rubble, and the bars that held it.</summary>
    private static void Core(Mason mason, float half, float top, bool bars, int columns = 5)
    {
        for (int n = 0; n < columns; n++)
        {
            float wide = 2f / columns, x = (n + 0.5f) * wide;
            mason.Own(new(x, top, 0), 3).Block(new(x, top / 2 - 0.3f, 0), new(wide, top + 0.6f, half * 2), Made.Core, 0.05f, 0.03f);
        }
        if (bars) for (int n = 0; n < 5; n++) foreach (int side in (int[])[-1, 1]) mason.Own(new(0.2f + n * 0.4f, top, 0), 2.5f).Bar(new(0.2f + n * 0.4f, 0.4f, side * half * 0.7f), new(0.24f + n * 0.4f + mason.Any(-0.1f, 0.1f), top - 0.1f - mason.Any(0, 0.3f), side * half * mason.Any(0.5f, 0.9f)), 0.03f, Made.Bars, sides: 3);
    }

    private static void Sacks(Mason mason, float y, float z, int rows, float from = 0.1f, float to = 1.9f, float gap = 0)
    {
        for (int row = 0; row < rows; row++)
            for (float x = from + (row % 2) * 0.3f + 0.3f; x < to; x += 0.60f)
            {
                if (gap > 0 && row == rows - 1 && Math.Abs(x - 1) < gap) continue;
                Vector3 at = new(x, y + 0.10f + row * 0.18f, z);
                mason.Own(at, 0.35f).Bag(at, 0);
            }
    }

    private static void NatoArm(Mason mason, Coast coast, bool armed)
    {
        if (coast == Coast.Sand)
        {
            // Baskets of wire and cloth, filled with what lies there, two rows high.
            Core(mason, 0.45f, 2.5f, false);
            for (int n = 0; n < 2; n++)
            {
                float x = 0.5f + n;
                mason.Own(new(x, 0.5f, 0), 1).Block(new(x, -0.35f, 0), new(0.99f, 3.7f, 1.95f), Made.Basket, 0.07f, 0.03f, new(0, 0.06f), top: Made.Earth);
                mason.Own(new(x, 2.1f, 0), 1).Block(new(x, 2.13f, 0), new(0.97f, 1.25f, 1.42f), Made.Basket, 0.08f, 0.04f, new(0.01f, 0.06f), top: Made.Earth);
            }
            mason.Own(new(1, 2.9f, 0), 0.8f).Block(new(1, 2.86f, 0), new(2, 0.14f, 1.12f), Made.Team, 0.04f);
            foreach (int side in (int[])[-1, 1]) mason.Block(new(1, 2.52f, side * 0.72f), new(1.1f, 0.62f, 0.05f), Made.Team, 0.01f);
            Sacks(mason, 2.93f, 0.30f, armed ? 3 : 1); Sacks(mason, 2.93f, -0.30f, armed ? 2 : 1);
            if (armed) Sacks(mason, 0, 1.25f, 2, 0.2f, 1.7f);
            return;
        }
        if (coast == Coast.Ice)
        {
            // Blocks sawn out of the ice between posts of steel, snow against its foot.
            Core(mason, 0.35f, 2.4f, true);
            float y = Deep;
            for (int row = 0; row < 4; row++)
            {
                float high = row == 0 ? 2.75f : 0.76f, deep = 1.5f - row * 0.16f;
                for (int n = 0; n < 2; n++)
                {
                    float wide = row % 2 == 0 ? 1 : n == 0 ? 0.62f : 1.38f, x = row % 2 == 0 ? 0.5f + n : n == 0 ? 0.31f : 1.31f;
                    mason.Own(new(x, y + high - 0.4f, 0), mason.Any(0.8f, 1)).Block(new(x, y + high / 2, 0), new(wide - 0.03f, high - 0.02f, deep), Made.Ice, 0.07f, 0.035f);
                }
                y += high;
            }
            mason.Own(new(1, 2, 0), 1.2f).Block(new(1.94f, 1, 0), new(0.14f, 4.2f, 1.72f), Made.Steel, 0.03f);
            mason.Own(new(1, 2.95f, 0), 0.8f).Block(new(1, 2.97f, 0), new(2, 0.26f, 1.20f), Made.Steel, 0.04f).Block(new(1, 3.15f, 0), new(2, 0.12f, 0.86f), Made.Team, 0.03f);
            mason.Drift(new(0.55f, 3.2f, 0.12f), new(0.8f, 0.7f), 0.10f, Made.Snow).Drift(new(1.55f, 3.2f, -0.1f), new(0.6f, 0.75f), 0.09f, Made.Snow);
            for (int n = 0; n < 6; n++) foreach (int side in (int[])[-1, 1]) { float x = 0.18f + n * 0.33f; mason.Bar(new(x, 2.86f, side * 0.56f), new(x, 2.86f - mason.Any(0.15f, 0.55f), side * 0.55f), 0.05f, Made.Ice, 0, 4); }
            mason.Own(new(1, 0, 0), 2);
            foreach (int side in (int[])[-1, 1]) mason.Drift(new(1, 0.02f, side * 1.05f), new(2.2f, 1.1f), side > 0 ? 0.42f : 0.55f, Made.Snow, 3);
            if (armed) { Sacks(mason, 3.19f, 0.28f, 2); Sacks(mason, 3.19f, -0.28f, 1); }
            return;
        }
        // Panels of cast concrete that stand on a broad foot, with a rail of steel over them.
        Core(mason, 0.32f, 2.55f, true);
        mason.Own(new(1, 0, 0), 2).Block(new(1, -0.95f, 0), new(1.99f, 2.6f, 1.96f), Made.Cast, 0.06f, 0, new(0, 0.34f));
        for (int n = 0; n < 2; n++)
        {
            float x = 0.5f + n, y = 0.3f;
            float[] rows = n == 0 ? [0.95f, 0.75f, 0.85f] : [0.65f, 1.0f, 0.9f];
            for (int row = 0; row < 3; row++)
            {
                mason.Own(new(x, y + rows[row] / 2, 0), mason.Any(0.75f, 1)).Block(new(x, y + rows[row] / 2, 0), new(0.985f, rows[row], 1.04f - 0.05f * row), Made.Cast, 0.035f, 0, new(0, 0.025f), light: mason.Any(0.94f, 1.05f));
                y += rows[row];
            }
        }
        foreach (int side in (int[])[-1, 1])
        {
            mason.Own(new(1, 0.9f, side * 0.7f), 1.05f).Block(new(1, 0.75f, side * 0.68f), new(0.30f, 2.0f, 0.62f), Made.Cast, 0.04f, 0, new(0.03f, 0.22f));
            mason.Own(new(0.5f, 2.3f, side * 0.5f), 0.6f).Block(new(0.5f, 2.28f, side * 0.50f), new(0.62f, 0.40f, 0.07f), Made.Team, 0.02f);
        }
        mason.Own(new(1, 2.95f, 0), 0.8f).Block(new(1, 2.93f, 0), new(1.99f, 0.28f, 1.34f), Made.Steel, 0.06f).Block(new(1, 3.12f, 0), new(1.97f, 0.12f, 0.92f), Made.Team, 0.03f);
        foreach (float x in (float[])[0.25f, 1.75f]) foreach (int side in (int[])[-1, 1]) mason.Block(new(x, 3.12f, side * 0.56f), new(0.14f, 0.12f, 0.14f), Made.Steel, 0.03f);
        if (armed) { Sacks(mason, 3.16f, 0.26f, 2, gap: 0.3f); Sacks(mason, 3.16f, -0.26f, 1); Sacks(mason, 0.2f, 1.0f, 2, 0, 0.9f); }
    }

    private static void SovietArm(Mason mason, Coast coast, bool armed)
    {
        Core(mason, 0.75f, 2.6f, coast != Coast.Ice);
        if (coast == Coast.Ice)
        {
            // A crib of logs, filled with snow that has become ice.
            float y = -1.95f;
            for (int row = 0; row < 9; row++, y += 0.54f)
                foreach (int side in (int[])[-1, 1])
                {
                    float z = side * (1.28f - Math.Max(0, y) * 0.17f);
                    mason.Own(new(1, y, z), mason.Any(0.7f, 1)).Bar(new(0.02f, y, z), new(1.98f, y, z), 0.28f, Made.Wood, sides: 7, light: mason.Any(0.85f, 1.1f));
                }
            for (int row = 0; row < 3; row++) foreach (float x in (float[])[0.42f, 1.55f]) { float h = 0.34f + row * 0.96f, half = 1.68f - h * 0.17f; mason.Own(new(x, h, 0), mason.Any(0.7f, 1)).Bar(new(x, h, -half), new(x, h, half), 0.24f, Made.Wood, sides: 7); }
            mason.Own(new(1, 2.7f, 0), 0.9f).Block(new(1, 2.45f, 0), new(1.99f, 0.95f, 1.5f), Made.Ice, 0.08f, 0.04f);
            mason.Own(new(1, 0, 0), 2);
            foreach (int side in (int[])[-1, 1]) mason.Drift(new(1, 0.02f, side * 1.5f), new(2.2f, 1.0f), 0.46f, Made.Snow);
        }
        else if (coast == Coast.Sand)
        {
            // Bricks of mud and straw, with beams of palm wood that stick out.
            float y = Deep;
            for (int row = 0; row < 5; row++)
            {
                float high = row == 0 ? 2.75f : 0.60f, deep = 2.75f - row * 0.24f;
                for (int n = 0; n < (row % 2 == 0 ? 2 : 3); n++)
                {
                    float wide = row % 2 == 0 ? 1 : n == 1 ? 1 : 0.5f, x = row % 2 == 0 ? 0.5f + n : n == 0 ? 0.25f : n == 1 ? 1 : 1.75f;
                    mason.Own(new(x, y + high - 0.3f, 0), mason.Any(0.75f, 1)).Block(new(x, y + high / 2, 0), new(wide - 0.02f, high, deep), Made.Mud, 0.09f, 0.035f, new(0, row == 0 ? 0.12f : 0.1f));
                }
                y += high;
            }
            foreach (float h in (float[])[1.35f, 2.35f]) foreach (float x in (float[])[0.5f, 1.5f]) { float half = 1.75f - 0.2f * h; mason.Own(new(x, h, 0), mason.Any(0.8f, 1)).Bar(new(x, h, -half), new(x, h, half), 0.10f, Made.Wood, sides: 6); }
        }
        else
        {
            // Rough stones below, bricks above.
            float[] wide = [0.72f, 0.58f, 0.70f];
            float x = 0;
            for (int n = 0; n < 3; n++)
            {
                mason.Own(new(x + wide[n] / 2, 0.45f, 0), mason.Any(0.9f, 1)).Block(new(x + wide[n] / 2, -0.7f, 0), new(wide[n] - 0.03f, 3.0f, 2.85f), Made.Stone, 0.10f, 0.05f, new(0, 0.20f));
                x += wide[n];
            }
            for (int n = 0; n < 2; n++) mason.Own(new(0.5f + n, 1.2f, 0), mason.Any(0.85f, 1)).Block(new(0.5f + n * 1f, 1.2f, 0), new(0.97f, 0.84f, 2.34f), Made.Stone, 0.10f, 0.05f, new(0, 0.12f));
            for (int row = 0; row < 2; row++)
                for (int n = 0; n < 3; n++)
                {
                    float w = row == 0 ? 2f / 3 : n == 1 ? 0.9f : 0.55f, at = row == 0 ? (n + 0.5f) * 2 / 3 : n == 0 ? 0.275f : n == 1 ? 1 : 1.725f;
                    mason.Own(new(at, 1.95f + row * 0.65f, 0), mason.Any(0.7f, 1)).Block(new(at, 1.94f + row * 0.65f, 0), new(w - 0.01f, 0.66f, 1.84f - row * 0.14f), Made.Brick, 0.03f, 0, new(0, 0.05f));
                }
        }
        // A beam of red steel with the stakes of a hedgehog to both sides, and the colour of the side on top.
        mason.Own(new(1, 3, 0), 0.75f).Block(new(1, 3.02f, 0), new(1.99f, 0.36f, 1.72f), Made.Red, 0.07f).Block(new(1, 3.26f, 0), new(1.97f, 0.14f, 1.22f), Made.Team, 0.04f);
        foreach (float s in (float[])[0.5f, 1.5f])
            foreach (int side in (int[])[-1, 1])
            {
                mason.Own(new(s, 3.1f, side), mason.Any(0.5f, 0.8f)).Bar(new(s, 2.92f, side * 0.70f), new(s, 3.86f, side * 1.52f), 0.13f, Made.Red, 0.02f, 4);
                mason.Block(new(s, 3.0f, side * 0.88f), new(0.34f, 0.42f, 0.08f), Made.Steel, 0.02f);
            }
        if (coast == Coast.Ice) mason.Own(new(1, 3.3f, 0), 0.7f).Drift(new(0.6f, 3.3f, 0.2f), new(0.9f, 0.7f), 0.12f, Made.Snow).Drift(new(1.6f, 3.3f, -0.2f), new(0.6f, 0.8f), 0.10f, Made.Snow);
        if (armed) { Sacks(mason, 3.32f, 0.36f, 2, gap: 0.3f); Sacks(mason, 3.32f, -0.36f, 1); if (coast != Coast.Ice) Sacks(mason, 0, 1.55f, 2, 0.1f, 1.3f); }
    }

    private static (Made Low, Made High) Stuff(Union union, Coast coast) => union == Union.Nato
        ? coast switch { Coast.Sand => (Made.Basket, Made.Basket), Coast.Ice => (Made.Ice, Made.Ice), _ => (Made.Cast, Made.Cast) }
        : coast switch { Coast.Sand => (Made.Mud, Made.Mud), Coast.Ice => (Made.Boards, Made.Ice), _ => (Made.Stone, Made.Brick) };

    /// <summary>Four corner blocks in each course, so that a hit takes one out and not the whole tower.</summary>
    private static void Shaft(Mason mason, float half, float from, float to, int courses, Made made, float edge, float rough, float narrow)
    {
        float high = (to - from) / courses;
        for (int row = 0; row < courses; row++)
        {
            float h = half - narrow * row / courses, y = from + high * (row + 0.5f), split = row % 2 == 0 ? 0.18f : -0.18f;
            foreach (int z in (int[])[-1, 1])
                foreach (int x in (int[])[-1, 1])
                {
                    float wide = h + split * h * x * z;
                    Vector3 at = new(x * (h - wide / 2), y, z * h / 2);
                    mason.Own(at, mason.Any(0.8f, 1)).Block(at, new(wide, high - 0.01f, h), made, edge, rough);
                }
        }
    }

    private static void NatoPost(Mason mason, Coast coast)
    {
        (Made low, Made high) = Stuff(Union.Nato, coast);
        float rough = coast == Coast.Stone ? 0 : 0.03f;
        mason.Own(Vector3.Zero, 2).Block(new(0, -0.8f, 0), new(2.3f, 2.8f, 2.3f), low, 0.08f, rough, new(0.06f, 0.06f));
        Shaft(mason, 0.92f, 0.55f, 3.3f, 3, high, coast == Coast.Stone ? 0.05f : 0.08f, rough, 0.06f);
        mason.Own(new(0, 2.9f, 0), 1).Block(new(0, 2.95f, 0), new(2.0f, 0.30f, 2.0f), Made.Steel, 0.06f);
        mason.Own(new(0, 3.5f, 0), 0.9f).Block(new(0, 3.42f, 0), new(2.1f, 0.24f, 2.1f), coast == Coast.Stone ? Made.Cast : Made.Steel, 0.06f).Block(new(0, 3.72f, 0), new(1.84f, 0.40f, 1.84f), Made.Team, 0.05f, 0, new(0.42f, 0.42f)).Block(new(0, 4.05f, 0), new(0.30f, 0.34f, 0.30f), Made.Lamp, 0.05f);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) mason.Bar(new(x * 0.9f, 3.5f, z * 0.9f), new(x * 0.9f, 3.66f, z * 0.9f), 0.07f, Made.Steel, sides: 5);
        if (coast == Coast.Ice) mason.Own(Vector3.Zero, 2).Drift(new(0, 0.5f, 1.2f), new(2.2f, 0.8f), 0.3f, Made.Snow).Drift(new(0.3f, 0.5f, -1.2f), new(2.0f, 0.8f), 0.3f, Made.Snow);
    }

    private static void SovietPost(Mason mason, Coast coast)
    {
        (Made low, Made high) = Stuff(Union.Soviet, coast);
        mason.Own(Vector3.Zero, 2).Block(new(0, -0.9f, 0), new(3.2f, 2.9f, 3.2f), low, 0.12f, 0.05f, new(0.10f, 0.10f));
        Shaft(mason, 1.38f, 0.5f, 3.35f, 3, high, high == Made.Brick ? 0.04f : 0.10f, high == Made.Brick ? 0 : 0.04f, 0.18f);
        mason.Own(new(0, 3, 0), 1).Block(new(0, 3.05f, 0), new(2.66f, 0.36f, 2.66f), Made.Red, 0.07f);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) mason.Block(new(x * 1.1f, 2.2f, z * 1.1f), new(0.34f, 2.4f, 0.34f), Made.Red, 0.05f);
        mason.Own(new(0, 3.6f, 0), 0.9f).Block(new(0, 3.50f, 0), new(2.9f, 0.26f, 2.9f), Made.Steel, 0.07f).Block(new(0, 3.92f, 0), new(2.5f, 0.62f, 2.5f), Made.Team, 0.06f, 0, new(0.72f, 0.72f)).Block(new(0, 4.38f, 0), new(0.36f, 0.40f, 0.36f), Made.Lamp, 0.05f);
        if (coast == Coast.Ice) mason.Own(Vector3.Zero, 2).Drift(new(0, 0.5f, 1.65f), new(2.8f, 0.9f), 0.35f, Made.Snow).Drift(new(0.3f, 0.5f, -1.65f), new(2.6f, 0.9f), 0.35f, Made.Snow);
    }

    // The gate runs along x. Its tower stands beside it with a deck on which somebody keeps watch, and below it is what moves the leaves.
    private static void NatoTower(Mason mason, Coast coast)
    {
        (Made low, Made high) = Stuff(Union.Nato, coast);
        float rough = coast == Coast.Stone ? 0 : 0.03f, deck = DeckOf(Union.Nato);
        mason.Own(Vector3.Zero, 2).Block(new(0, -0.7f, 0), new(3.2f, 3.0f, 3.5f), low, 0.10f, rough, new(0.08f, 0.10f));
        Shaft(mason, 1.34f, 0.8f, deck - 0.3f, 4, high, coast == Coast.Stone ? 0.05f : 0.08f, rough, 0.05f);
        mason.Own(new(0, deck, 0), 2).Block(new(0, deck - 0.16f, 0), new(3.1f, 0.30f, 3.1f), Made.Steel, 0.07f);
        foreach (int s in (int[])[-1, 1])
        {
            mason.Own(new(s, deck, 0), 1.1f).Block(new(s * 1.42f, deck + 0.42f, 0), new(0.16f, 0.9f, 3.0f), Made.Team, 0.03f).Block(new(0, deck + 0.42f, s * 1.42f), new(3.0f, 0.9f, 0.16f), Made.Team, 0.03f);
            mason.Block(new(s * 1.42f, deck + 0.90f, 0), new(0.26f, 0.10f, 3.1f), Made.Steel, 0.03f).Block(new(0, deck + 0.90f, s * 1.42f), new(3.1f, 0.10f, 0.26f), Made.Steel, 0.03f);
            mason.Own(new(0, 1.6f, s * 1.5f), 2).Bar(new(0.5f, 0.4f, s * 1.56f), new(0.5f, 2.9f, s * 1.46f), 0.12f, Made.Steel).Bar(new(-0.5f, 0.4f, s * 1.56f), new(-0.5f, 2.9f, s * 1.46f), 0.12f, Made.Steel); // what presses the leaves up
            mason.Block(new(0, 1.05f, s * 1.62f), new(1.5f, 0.9f, 0.30f), Made.Stripes, 0.05f);
        }
        mason.Own(new(0, deck, 0), 2).Bar(new(1.25f, deck, 1.25f), new(1.25f, deck + 1.9f, 1.25f), 0.07f, Made.Steel).Block(new(1.25f, deck + 2.0f, 1.25f), new(0.34f, 0.30f, 0.34f), Made.Lamp, 0.05f);
        foreach (int s in (int[])[-1, 1]) for (int n = 0; n < 4; n++) { Vector3 at = new(-1.0f + n * 0.6f, deck + 1.03f, s * 1.38f); mason.Own(at, 0.4f).Bag(at, 0); }
        if (coast == Coast.Ice) mason.Own(Vector3.Zero, 2).Drift(new(0, 0.7f, 1.8f), new(3.0f, 0.9f), 0.35f, Made.Snow).Drift(new(0, 0.7f, -1.8f), new(3.0f, 0.9f), 0.35f, Made.Snow);
    }

    private static void SovietTower(Mason mason, Coast coast)
    {
        (Made low, Made high) = Stuff(Union.Soviet, coast);
        float deck = DeckOf(Union.Soviet);
        mason.Own(Vector3.Zero, 2).Block(new(0, -0.7f, 0), new(3.9f, 3.3f, 4.1f), low, 0.13f, 0.05f, new(0.14f, 0.14f));
        Shaft(mason, 1.62f, 0.9f, deck - 0.3f, 4, high, high == Made.Brick ? 0.04f : 0.10f, high == Made.Brick ? 0 : 0.04f, 0.14f);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) mason.Own(new(x, 2, z), 2).Block(new(x * 1.38f, 2.5f, z * 1.38f), new(0.42f, 3.8f, 0.42f), Made.Red, 0.06f);
        mason.Own(new(0, deck, 0), 2).Block(new(0, deck - 0.20f, 0), new(3.7f, 0.40f, 3.7f), Made.Red, 0.08f);
        foreach (int s in (int[])[-1, 1])
        {
            mason.Own(new(s, deck, 0), 1.1f).Block(new(s * 1.66f, deck + 0.50f, 0), new(0.26f, 1.05f, 3.5f), Made.Team, 0.04f).Block(new(0, deck + 0.50f, s * 1.66f), new(3.5f, 1.05f, 0.26f), Made.Team, 0.04f);
            foreach (int c in (int[])[-1, 1]) mason.Block(new(s * 1.60f, deck + 0.70f, c * 1.60f), new(0.56f, 1.55f, 0.56f), high, 0.06f, 0.02f);
            // The great wheel with its chain.
            mason.Own(new(0, 2.0f, s * 1.7f), 2).Bar(new(0, 2.35f, s * 1.55f), new(0, 2.35f, s * 2.02f), 0.72f, Made.Steel, sides: 10).Bar(new(0, 2.35f, s * 2.0f), new(0, 2.35f, s * 2.12f), 0.28f, Made.Red, sides: 8);
            for (int n = 0; n < 5; n++) mason.Block(new(0.60f, 0.45f + n * 0.40f, s * 1.90f), new(0.12f, 0.32f, 0.20f), Made.Steel, 0.03f);
        }
        mason.Own(new(0, deck, 0), 2).Bar(new(1.35f, deck, -1.35f), new(1.35f, deck + 2.2f, -1.35f), 0.09f, Made.Red).Block(new(1.35f, deck + 2.3f, -1.35f), new(0.40f, 0.34f, 0.40f), Made.Lamp, 0.05f);
        if (coast == Coast.Ice) mason.Own(Vector3.Zero, 2).Drift(new(0, 0.8f, 2.1f), new(3.4f, 1.0f), 0.4f, Made.Snow).Drift(new(0, 0.8f, -2.1f), new(3.4f, 1.0f), 0.4f, Made.Snow);
    }

    private static void NatoLeaf(Mason mason)
    {
        // Two frames of steel with plates behind, a band of stripes, and teeth of rubber on top.
        mason.Own(new(0, 1.6f, 0), 2).Block(new(0, 1.2f, 0), new(3.98f, 3.2f, 0.34f), Made.Steel, 0.04f);
        foreach (int side in (int[])[-1, 1])
        {
            mason.Block(new(0, 1.55f, side * 0.20f), new(3.9f, 0.62f, 0.10f), Made.Stripes, 0.02f);
            for (int n = 0; n < 5; n++) mason.Block(new(-1.8f + n * 0.9f, 1.1f, side * 0.24f), new(0.20f, 3.3f, 0.20f), Made.Steel, 0.04f);
            mason.Block(new(0, 2.38f, side * 0.20f), new(3.9f, 0.34f, 0.08f), Made.Team, 0.02f);
        }
        mason.Block(new(0, 2.92f, 0), new(3.98f, 0.34f, 0.84f), Made.Stripes, 0.06f);
        for (int n = 0; n < 4; n++) mason.Block(new(-1.5f + n, 3.12f, 0), new(0.5f, 0.14f, 0.5f), Made.Steel, 0.04f);
    }

    private static void SovietLeaf(Mason mason)
    {
        // Thick beams bolted across, a red frame, and spikes.
        mason.Own(new(0, 1.6f, 0), 2);
        for (int row = 0; row < 5; row++) mason.Block(new(0, 0.05f + row * 0.58f, 0), new(3.98f, 0.55f, 0.56f), row == 2 ? Made.Stripes : Made.Wood, 0.06f, 0.015f);
        foreach (int side in (int[])[-1, 1])
        {
            foreach (float x in (float[])[-1.55f, 0, 1.55f]) mason.Block(new(x, 1.1f, side * 0.32f), new(0.34f, 3.4f, 0.14f), Made.Red, 0.03f);
            mason.Block(new(0, 2.56f, side * 0.34f), new(3.94f, 0.32f, 0.16f), Made.Red, 0.04f);
            foreach (float x in (float[])[-1.55f, 0, 1.55f]) foreach (float y in (float[])[0.3f, 1.0f, 2.0f]) mason.Bar(new(x, y, side * 0.36f), new(x, y, side * 0.50f), 0.08f, Made.Steel, 0.04f, 5);
        }
        mason.Block(new(0, 2.84f, 0), new(3.98f, 0.28f, 1.0f), Made.Stripes, 0.06f);
        for (int n = 0; n < 5; n++) mason.Bar(new(-1.6f + n * 0.8f, 2.9f, 0), new(-1.6f + n * 0.8f, 3.62f, 0), 0.15f, Made.Red, 0.01f, 4);
    }
}
