using Godot;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

// The best moment of a match is large: the new medals hang over the field, between the word and the table, with their names and nothing else.
// What each was given for stands on the page of the medals.
public sealed partial class ResultScreen
{
    /// <summary>The hardest first, at most five. They take the height that the table leaves.</summary>
    private void AddMedals(VBoxContainer into, bool tight)
    {
        const int gap = 24;
        Medal[] shown = [.. medals.OrderByDescending(m => m.Rank).Take(medals.Length > 5 ? 4 : 5)];
        int more = medals.Length - shown.Length;
        bool alone = shown.Length == 1;
        VBoxContainer all = Menu.Column(into, tight ? 0 : 4);
        all.SizeFlagsVertical = SizeFlags.ExpandFill;
        all.Draw += () => Shade(all);
        Heading(all, P(medals.Length, $"New\nmedal", $"{medals.Length} new\nmedals").Replace('\n', ' '), Kit.Title, Kit.Quiet);
        HBoxContainer row = Menu.Row(all, gap);
        (row.Name, row.SizeFlagsVertical, row.Alignment) = ("Medals", SizeFlags.ExpandFill, BoxContainer.AlignmentMode.Center); // no text
        float each = Math.Min(alone ? 700 : 300, (WideTable - (shown.Length + (more > 0 ? 1 : 0)) * gap) / (float)(shown.Length + (more > 0 ? 1 : 0)));
        for (int n = 0; n < shown.Length; n++)
        {
            VBoxContainer one = Menu.Column(row, tight ? 0 : 6);
            one.CustomMinimumSize = new Vector2(each, 0);
            var picture = new MedalPicture(shown[n], true) { CustomMinimumSize = new Vector2(Math.Min(each, alone ? 340 : 260), tight ? 84 : 110), SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            one.AddChild(picture);
            // One after the other, each with a small jump.
            picture.Resized += () => picture.PivotOffset = picture.Size / 2;
            picture.Scale = Vector2.One * 0.6f;
            picture.Modulate = new Color(1, 1, 1, 0);
            Tween comes = picture.CreateTween().SetParallel();
            comes.TweenProperty(picture, "scale", Vector2.One, 0.45).SetDelay(0.3 + 0.18 * n).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            comes.TweenProperty(picture, "modulate:a", 1f, 0.2).SetDelay(0.3 + 0.18 * n);
            Label name = Heading(one, shown[n].Name, alone ? Kit.Great : Kit.Title, Kit.Rest);
            (name.AutowrapMode, name.CustomMinimumSize) = (TextServer.AutowrapMode.WordSmart, new Vector2(each, 0));
            name.AddThemeConstantOverride("line_spacing", -4);
        }
        if (more == 0) return;
        Label others = Heading(row, P(more, $"and {more}\nmore", $"and {more}\nmore"), Kit.Page, Kit.Rest);
        others.CustomMinimumSize = new Vector2(each, 0);

        static Label Heading(Container into, string text, int size, Color ink)
        {
            Label label = Menu.Heading(into, text, size, ink);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.7f)); // no text
            label.AddThemeConstantOverride("shadow_offset_y", 3); // no text
            return label;
        }
    }

    /// <summary>A veil that has no edge, so that names can be read before snow and sand.</summary>
    private static void Shade(Control on)
    {
        const float reach = 60;
        Color dark = new(0.01f, 0.03f, 0.05f, 0.46f), none = new(dark, 0);
        float wide = on.GetViewportRect().Size.X, left = -on.GlobalPosition.X, high = on.Size.Y;
        on.DrawPolygon([new(left, -reach), new(left + wide, -reach), new(left + wide, high / 2), new(left, high / 2)], [none, none, dark, dark]);
        on.DrawPolygon([new(left, high / 2), new(left + wide, high / 2), new(left + wide, high + reach), new(left, high + reach)], [dark, dark, none, none]);
    }
}
