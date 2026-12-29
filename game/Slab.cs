using Godot;

namespace TidebreakWars.Game;

/// <summary>One cut piece of steel along an edge of the screen, on the first screen, the set-up and in the battle. Nothing stands in a box on it. docs/design-system.md</summary>
public static class Slab
{
    /// <summary>How deep a corner is cut.</summary>
    public const float Cut = 24;

    /// <summary>Paints it. What lies outside of the screen shows no edge.</summary>
    public static void Paint(CanvasItem on, Vector2[] outline, float strength = 1)
    {
        float top = outline.Min(p => p.Y), high = Math.Max(1, outline.Max(p => p.Y) - top);
        Color light = new Color("1b303c"), deep = new("0a161e");
        on.DrawPolygon(outline, [.. outline.Select(p => new Color(light.Lerp(deep, Math.Min(1, (p.Y - top) / high)), 0.97f * strength))]);
        Vector2[] round = [.. outline, outline[0]];
        on.DrawPolyline(round, new Color(0.01f, 0.03f, 0.04f, strength), 6, true);
        on.DrawPolyline(round, new Color(Kit.Corner, strength), 3, true);
    }

    /// <summary>A line between two parts that stand on it.</summary>
    public static void Line(CanvasItem on, Vector2 from, Vector2 to) => on.DrawLine(from, to, new Color(Kit.Corner, 0.45f), 1.5f);
}

/// <summary>The foot of a page: steel from edge to edge, low where the small keys stand, high around the one golden key at its end.</summary>
public sealed partial class SlabFoot : Control
{
    public const float Low = 104, High = 152, Wide = 460;

    /// <summary>The small keys, and the place of the golden one.</summary>
    public HBoxContainer Keys { get; private set; } = null!;
    public HBoxContainer Main { get; private set; } = null!;

    /// <summary>Puts it at the foot of a page.</summary>
    public static SlabFoot On(Control page)
    {
        var foot = new SlabFoot { MouseFilter = MouseFilterEnum.Ignore, Name = "SlabFoot" }; // no text
        page.AddChild(foot);
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (foot.OffsetTop, foot.OffsetBottom) = (-High, 0);
        foot.AddChild(foot.Keys = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        foot.AddChild(foot.Main = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        foot.Keys.AddThemeConstantOverride("separation", 8); // no text
        foot.Resized += foot.Arrange;
        foot.Arrange();
        return foot;
    }

    private void Arrange()
    {
        bool rtl = Game.Language.Rtl;
        float main = rtl ? 24 : Size.X - Wide - 24, keys = rtl ? Wide + 24 + 2 * Slab.Cut + 16 : 32;
        // The size first: from right to left a part grows to the other side.
        (Main.Size, Main.Position) = (new Vector2(Wide, High - 40), new Vector2(main, 20));
        (Keys.Size, Keys.Position) = (new Vector2(Size.X - Wide - 24 - 2 * Slab.Cut - 48, Low - 24), new Vector2(keys, High - Low + 12));
        QueueRedraw();
    }

    public override void _Draw()
    {
        float step = High - Low, turn = Size.X - Wide - 48;
        Vector2[] all = [new(-8, step), new(turn - step, step), new(turn, 0), new(Size.X + 8, 0), new(Size.X + 8, High + 8), new(-8, High + 8)];
        if (Game.Language.Rtl) for (int n = 0; n < all.Length; n++) all[n].X = Size.X - all[n].X;
        Slab.Paint(this, all);
    }

    /// <summary>The golden key. It has this one size and place on every page that has this foot.</summary>
    public Button Begin(string name, Action press)
    {
        Button key = Menu.Key(Main, name, press, Wide, High - 40, Menu.Kind.Main, Kit.Vast);
        key.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return key;
    }
}
