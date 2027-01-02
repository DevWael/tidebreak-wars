using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>The own name and the own crest: one field and all crests, in one window. The first screen, the settings and PLAY TOGETHER open the same. docs/own-name.md</summary>
internal static partial class NameWindow
{
    private const int Across = 10;

    /// <summary>The key that leads to it: the own crest in the own colour, and the name.</summary>
    /// <param name="changed">After the window is closed.</param>
    public static Button Key(Container into, Control over, Action? changed = null, float high = Kit.Low)
    {
        Button key = Menu.Key(into, " ", () => { }, 0, high, size: Kit.Text);
        key.Name = "OwnName"; // no text
        key.AddThemeConstantOverride("icon_max_width", (int)(Kit.Text * 1.35f));
        key.AddThemeConstantOverride("h_separation", 10);
        key.Pressed += () => Open(over, () => { Show(); changed?.Invoke(); });
        Show();
        return key;

        void Show()
        {
            if (!GodotObject.IsInstanceValid(key)) return;
            key.Icon = Crest.Plate(Identity.Crest, Identity.Colour, 64);
            key.Text = Identity.IsNew ? T("Your name").Caps() : Identity.Name.Caps();
        }
    }

    /// <summary>The crest alone as a key, for PLAY TOGETHER, where the field for the name stands beside it.</summary>
    public static Button CrestKey(Control over, Action changed)
    {
        var key = new Button { Name = "OwnCrest", FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand }; // no text
        foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) key.AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
        var plate = new Live();
        plate.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        key.AddChild(plate);
        key.MouseEntered += () => { Main.Point(); plate.Modulate = new Color(1.25f, 1.25f, 1.25f); };
        key.MouseExited += () => plate.Modulate = Colors.White;
        key.Pressed += () => { Main.Click(); Open(over, changed); };
        return key;
    }

    public static Control Open(Control over, Action closed)
    {
        Control root = null!;
        VBoxContainer body;
        (root, body) = Menu.Window(over, T("Your name"), 820, Close);
        root.Name = "NameWindow"; // no text
        root.AddChild(new LanguageWindow.OnEsc(Close));

        HBoxContainer line = Menu.Row(body, 16);
        var plate = new Live { CustomMinimumSize = new Vector2(Kit.Tall, Kit.Tall) };
        line.AddChild(plate);
        LineEdit name = Field(line, Kit.Tall);
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        name.TextSubmitted += _ => Close();

        var grid = new GridContainer { Columns = Across, Name = "Crests", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; // no text
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) grid.AddThemeConstantOverride(gap, 8); // no text
        body.AddChild(grid);
        var group = new ButtonGroup();
        for (int n = 0; n < Crest.Count; n++)
        {
            int crest = n;
            Button key = Menu.Key(grid, "", () => { Identity.SetCrest(crest); plate.QueueRedraw(); }, 0, 68, option: true);
            (key.Name, key.ButtonGroup, key.SizeFlagsHorizontal) = ($"Crest{n}", group, Control.SizeFlags.ExpandFill); // no text
            key.AddChild(new Sign(n));
            key.SetPressedNoSignal(n == Identity.Crest);
        }
        if (!Pad.InUse) name.GrabFocus();
        return root;

        void Close()
        {
            if (root.IsQueuedForDeletion()) return;
            root.QueueFree();
            closed();
        }
    }

    /// <summary>The field for the name: the same here and on PLAY TOGETHER.</summary>
    public static LineEdit Field(Control into, float high)
    {
        LineEdit field = TogetherScreen.Letters(into, "NameField", Identity.IsNew ? "" : Identity.Name, Called.MostLetters, T("Your name"), Kit.Title); // no text
        field.CustomMinimumSize = new Vector2(230, high);
        field.TextChanged += Identity.SetName;
        return field;
    }

    private sealed partial class Live : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        public override void _Draw() => Crest.Draw(this, Identity.Crest, new Rect2(Vector2.Zero, Size), Identity.Colour);
    }

    private sealed partial class Sign(int crest) : Control
    {
        public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
        public override void _Draw() => DrawString(Crest.Font, Size / 2 + new Vector2(-46 * 0.462f, 46 * 0.34f), Called.Of("", crest), HorizontalAlignment.Left, -1, 46, Kit.Rest);
    }
}
