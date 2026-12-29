using Godot;

namespace TidebreakWars.Game;

// The parts that more than one page has. Each is made here once, with all its states. docs/design-system.md
public static partial class Menu
{
    /// <summary>A value between two arrows. A press on the value itself goes on to the next one.</summary>
    /// <param name="step">Minus one or one.</param>
    public static StepValue Stepper(Container into, string id, float wide, Action<int> step, out Button[] keys)
    {
        HBoxContainer place = Row(into, 4);
        place.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        Button less = Arrow("Less", "left", -1); // no text
        var value = new StepValue { VerticalAlignment = VerticalAlignment.Center };
        value.AddThemeFontSizeOverride("font_size", Kit.Text); // no text
        value.AddThemeColorOverride("font_color", Kit.Rest); // no text
        value.AddThemeFontOverride("font", Look.Strong); // no text
        place.AddChild(value);
        (value.HorizontalAlignment, value.CustomMinimumSize, value.MouseFilter) = (HorizontalAlignment.Center, new Vector2(wide, Kit.Low), Control.MouseFilterEnum.Pass);
        value.GuiInput += input => { if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && !less.Disabled) { Main.Click(); step(1); } };
        keys = [less, Arrow("More", "right", 1)]; // no text
        return value;

        Button Arrow(string name, string icon, int way)
        {
            Button key = Key(place, "", () => step(way), Kit.Low, Kit.Low, icon: icon);
            (key.SizeFlagsVertical, key.Name) = (Control.SizeFlags.ShrinkCenter, id + name);
            return key;
        }
    }

    /// <summary>One rule: a picture that shows what is chosen, its name, and a switch or a stepper. What is not as usual has a dot before its name.</summary>
    /// <param name="values">What can be chosen. Two empty ones are off and on.</param>
    /// <param name="locked">Why it cannot be chosen now, or nothing.</param>
    public static void Rule(Container into, string id, string name, string[] values, int now, int usual, Func<int, Texture2D?> picture, Action<int> choose, string locked = "")
    {
        PanelContainer card = Field(into, 0, 0);
        card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        card.Name = id;
        HBoxContainer row = Row(card, 16);
        row.CustomMinimumSize = new Vector2(0, Tight ? 72 : 84);
        TextureRect view = Picture(row, null, Tight ? 116 : 136, 0, cut: true);
        view.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        bool open = locked == "", changed = false, flips = values.All(v => v == "");
        HBoxContainer names = Row(row, 6);
        names.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        names.AddChild(new ChangedDot(() => changed));
        Label called = Words(names, name, Kit.Text, open ? Kit.Rest : Kit.Quiet, Look.Strong);
        (called.SizeFlagsHorizontal, called.AutowrapMode, called.CustomMinimumSize) = (Control.SizeFlags.ExpandFill, TextServer.AutowrapMode.WordSmart, new Vector2(120, 0));
        StepValue? value = null;
        CheckButton? turn = null;
        if (!open)
        {
            Label why = Words(row, locked, Kit.Small, Kit.Quiet);
            (why.AutowrapMode, why.CustomMinimumSize, why.HorizontalAlignment) = (TextServer.AutowrapMode.WordSmart, new Vector2(200, 0), HorizontalAlignment.Right);
        }
        else if (flips)
        {
            turn = Switch(row, now == 1, on => Take(on ? 1 : 0));
            (turn.SizeFlagsVertical, turn.Name) = (Control.SizeFlags.ShrinkCenter, id + "Switch"); // no text
        }
        else value = Stepper(row, id, Tight ? 200 : 216, step => Take((now + step + values.Length) % values.Length), out _);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(flips || !open ? 4 : 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        Show();

        void Take(int which) { now = which; choose(which); Show(); }

        void Show()
        {
            changed = open && now != usual;
            view.Texture = picture(now);
            // What is off is still to be seen, only without its colours.
            view.Material = !open || changed && now == values.Length - 1 && id == "RuleWeapons" || flips && now == 0 && id != "RuleMap" ? Grey : null; // no text
            view.Modulate = open ? Colors.White : new Color(1, 1, 1, 0.45f);
            if (value == null) return;
            (value.Text, value.Steps) = (Shown(values[now]), (now, values.Length));
            value.AddThemeFontSizeOverride("font_size", Letters(values[now], Kit.Text, value.CustomMinimumSize.X, Look.Strong, true));
        }
    }

    private static ShaderMaterial? _grey;
    private static ShaderMaterial Grey => _grey ??= new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; void fragment() { COLOR = texture(TEXTURE, UV) * COLOR; COLOR.rgb = vec3(dot(COLOR.rgb, vec3(0.3, 0.55, 0.15))) * 0.72; }" } }; // no text

    /// <summary>The pages of a screen, in its head: one height and one size of letters everywhere.</summary>
    /// <param name="wide">Of each key, or 0 when each is as wide as its name.</param>
    public static Button[] Tabs(VBoxContainer body, string[] names, int now, Action<int> open, float wide = 0)
    {
        Button[] keys = Choice(Head(body), names, now, open, wide, Kit.Low, Kit.Text);
        keys[0].GetParent().SetMeta(PadMenus.Tabs, true);
        return keys;
    }

    /// <summary>A fact in a flat field, with a small sign of what a press does with it. It does not look like something that begins.</summary>
    public static Button Quietly(Container into, string text, Action press, string icon)
    {
        Button field = Key(into, text, press, 0, Kit.Low, size: Kit.Small, icon: icon, option: true);
        (field.ToggleMode, field.IconAlignment) = (false, HorizontalAlignment.Right);
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) // no text
        {
            var ground = new StyleBoxFlat { BgColor = new Color(Kit.Ground, state is "hover" ? 0.85f : 0.6f), BorderColor = state is "hover" ? Colors.White : Kit.Corner, ContentMarginLeft = 14, ContentMarginRight = 14 }; // no text
            ground.SetBorderWidthAll(1);
            ground.SetCornerRadiusAll(4);
            field.AddThemeStyleboxOverride(state, ground);
        }
        foreach (string colour in (ReadOnlySpan<string>)["font_color", "icon_normal_color", "font_disabled_color", "icon_disabled_color"]) field.AddThemeColorOverride(colour, Kit.Quiet); // no text
        return field;
    }

    /// <summary>Steel angles at the corners of a picture, so that it belongs to the panels.</summary>
    public static void Corners(CanvasItem on, Rect2 box)
    {
        const float reach = 16;
        foreach ((Vector2 at, Vector2 way) in (ReadOnlySpan<(Vector2, Vector2)>)[(box.Position, new(1, 1)), (new(box.End.X, box.Position.Y), new(-1, 1)), (new(box.Position.X, box.End.Y), new(1, -1)), (box.End, new(-1, -1))])
            on.DrawPolyline([at + new Vector2(0, way.Y * reach), at, at + new Vector2(way.X * reach, 0)], Kit.Corner, 2.2f);
    }

    /// <summary>What a press would take now: a white line around it, for the controller. The mouse gets the same line as the edge of the key.</summary>
    public static void Outline(CanvasItem on, Rect2 box, float strength = 1)
    {
        on.DrawRect(box.Grow(4), new Color(Kit.Ground, 0.7f), false, 7);
        on.DrawRect(box.Grow(4), new Color(Colors.White, strength), false, 3);
    }

    /// <summary>Its letters get smaller before anything is cut, also in English.</summary>
    public static Label Fitted(Label label, int size, Font? font = null)
    {
        (label.SizeFlagsHorizontal, label.ClipText) = (Control.SizeFlags.ExpandFill, true);
        label.SetMeta("fitted", true); // no text
        label.Resized += () => label.AddThemeFontSizeOverride("font_size", Letters(label.Text, size, label.Size.X, font ?? label.GetThemeFont("font"), true)); // no text
        return label;
    }

    /// <summary>A press on this turns what is not as usual back.</summary>
    public static void BackToNormal(Container foot, Action back) => Key(foot, T("Back to normal"), back, 0, Kit.High, size: Kit.Text, icon: "again").Name = "Normal"; // no text

    /// <summary>The foot of a window: its keys, and at the end the golden one.</summary>
    public static HBoxContainer Foot(VBoxContainer body) => body.GetParent().GetNode<HBoxContainer>("Foot"); // no text
}

/// <summary>Stands before the name of a setting or a rule, and shows a dot while it is not as usual. Its room is always kept, so that no name moves.</summary>
public sealed partial class ChangedDot(Func<bool> changed) : Control
{
    private bool _shows;
    public override void _Ready() { (MouseFilter, CustomMinimumSize) = (MouseFilterEnum.Ignore, new Vector2(12, 12)); }
    public override void _Process(double delta) { if (_shows != changed()) { _shows = !_shows; QueueRedraw(); } }
    public override void _Draw() { if (_shows) DrawCircle(Size / 2, 4.5f, Kit.Rest, true, -1, true); }
}

/// <summary>The value of a stepper. Dots below it say how many there are, and which one this is.</summary>
public sealed partial class StepValue : Label
{
    private (int Now, int Count) _steps;
    public (int Now, int Count) Steps { get => _steps; set { _steps = value; QueueRedraw(); } }

    public override void _Draw()
    {
        float apart = Math.Min(12, Size.X / Math.Max(1, Steps.Count));
        for (int n = 0; n < Steps.Count; n++)
        {
            int place = Game.Language.Rtl ? Steps.Count - 1 - n : n;
            DrawCircle(new Vector2(Size.X / 2 + (place - (Steps.Count - 1) / 2f) * apart, Size.Y - 3), n == Steps.Now ? 3.2f : 2.2f, n == Steps.Now ? Kit.Chosen : new Color(Kit.Quiet, 0.45f), true, -1, true);
        }
    }
}
