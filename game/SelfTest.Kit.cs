using Godot;

namespace TidebreakWars.Game;

// Every page is made of the steps of the design system: docs/design-system.md
public sealed partial class SelfTest
{
    private async Task CheckKit()
    {
        // A line is as tall as the tallest font behind it, also when none of its letters is used.
        foreach (Font font in (Font[])[Look.Letters, Look.Strong, Look.Title]) Check("letters for the names of others make no line taller", Math.Abs(font.GetHeight(100) - 120) < 1.5f, $"{font.GetHeight(100)}");
        int[] letters = [Kit.Small, Kit.Text, Kit.Title, Kit.Page, Kit.Great];
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            var wrong = new List<string>();
            int pages = 0;
            foreach (string name in Main.Previews.Where(n => !n.StartsWith("coast"))) // the war is a map and not a page of this kind
            {
                main.Preview(name);
                await Frames(6);
                pages++;
                foreach (Label label in Find<Label>(main).Where(l => l.IsVisibleInTree() && l.Text != "" && !l.HasMeta("fitted")))
                    if (label.GetThemeFontSize("font_size") is var had && had < 60 && !letters.Contains(had)) wrong.Add($"{name}: letters {had}: {label.Text}"); // no text
                foreach (Button key in Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Text != "" && !b.Flat))
                {
                    if (key.GetThemeFontSize("font_size") is var had && !letters.Contains(had) && !(had == Kit.Vast && key.HasMeta(PadMenus.Main))) wrong.Add($"{name}: letters {had}: {key.Text}"); // no text
                    if (key.CustomMinimumSize.Y is > 0 and < 80 and var high && high is not (Kit.Low or Kit.High or Kit.Tall)) wrong.Add($"{name}: a key {high} high: {key.Text}"); // no text
                }
                foreach (BoxContainer box in Find<BoxContainer>(main).Where(b => b.IsVisibleInTree()))
                    if (box.GetThemeConstant("separation") is > 0 and var gap && gap % Kit.Unit != 0) wrong.Add($"{name}: a gap of {gap}: {box.GetPath().GetConcatenatedNames().GetFile()}"); // no text
                int golden = Find<Button>(main).Count(b => b.IsVisibleInTree() && b.HasMeta(PadMenus.Main) && !b.Disabled);
                if (golden > (name == "parts" || name.EndsWith("-delete") || Find<Control>(main).Any(c => c.HasNode("Foot")) ? 9 : 1)) wrong.Add($"{name}: {golden} golden keys"); // no text
            }
            foreach (string one in wrong.Distinct().Take(60)) GD.Print($"      {one}");
            Check($"{pages} pages have only the sizes and gaps of the system, and one golden key, size {size}", wrong.Count == 0, $"{wrong.Distinct().Count()}");
        }
        Video.Set(Setting.InterfaceSize, 2);
        await CheckHomeOnBright();
        main.ShowHome();
        await Frames(3);
    }

    /// <summary>Behind the first screen lies here the lightest that each place of its film ever is, over all its pictures (tools/film_light.py makes it anew with the film). And the picture itself says how far each word stands out from what is around its letters.</summary>
    private async Task CheckHomeOnBright()
    {
        Language.Tongue before = Language.Now;
        var wrong = new List<string>();
        (float least, string which, int count) = (99, "", 0);
        using Image light = Image.LoadFromFile(ProjectSettings.GlobalizePath("res://").PathJoin("../tools/film_light.png"));
        Texture2D lightest = ImageTexture.CreateFromImage(light);
        foreach (string tongue in (string[])["en", "ar", "de"])
        foreach (string name in (string[])["home", "home-continue", "home-rivals", "home-new"])
        {
            Settings.SetLanguage(Language.Find(tongue)!);
            main.Preview(name);
            await Frames(4);
            HomeShade shade = Find<HomeShade>(main).Single();
            var cloud = new TextureRect { Texture = lightest, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, FlipH = Language.Rtl, MouseFilter = Control.MouseFilterEnum.Ignore };
            shade.GetParent().AddChild(cloud);
            shade.GetParent().MoveChild(cloud, shade.GetIndex());
            cloud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            await Frames(3);
            using Image with = Picture();
            Control[] words = [.. Find<Control>(main).Where(c => c.IsVisibleInTree() && c is Label { Text: not "" } or BaseButton && !Find<SlabFoot>(main).Single().IsAncestorOf(c))];
            Color[] inks = [.. words.Select(w => w.GetThemeColor("font_color"))];
            foreach (Control one in words) one.AddThemeColorOverride("font_color", Colors.Transparent); // what is around the letters stays
            await Frames(3);
            using Image without = Picture();
            for (int n = 0; n < words.Length; n++)
            {
                // Only the word of a way: the face beside it breathes and blinks between the two pictures.
                Rect2 box = GetViewport().GetScreenTransform() * (words[n] is HomeWay way ? way.GetGlobalTransform() * way.Word : words[n].GetGlobalRect());
                var ground = new List<float>();
                for (int y = Math.Max(1, (int)box.Position.Y); y < Math.Min(with.GetHeight() - 1, box.End.Y); y++)
                    for (int x = Math.Max(1, (int)box.Position.X); x < Math.Min(with.GetWidth() - 1, box.End.X); x++)
                        if (Letter(x, y) > 0.1f)
                            foreach ((int right, int down) in (ReadOnlySpan<(int, int)>)[(-1, 0), (1, 0), (0, -1), (0, 1)]) if (Letter(x + right, y + down) < 0.1f) ground.Add(Bright(without.GetPixel(x + right, y + down)));
                float Letter(int x, int y) => Math.Abs(with.GetPixel(x, y).Luminance - without.GetPixel(x, y).Luminance); // the inside of a wide letter is not around it
                string says = $"{tongue} {name}: {(words[n] as Button)?.Text}{(words[n] as Label)?.Text}"; // no text
                if (ground.Count < 20) { wrong.Add($"{says} is not to be seen"); continue; } // no text
                ground.Sort();
                float stands = (Bright(inks[n]) + 0.05f) / (ground[ground.Count * 95 / 100] + 0.05f); // the brightest places count, but not a single point
                count++;
                if (stands < least) (least, which) = (stands, says);
                // 4.5 is what small words need, 3 what large ones need.
                if (stands < (words[n].GetThemeFontSize("font_size") >= Kit.Great ? 3 : 4.5f)) wrong.Add($"{says} stands out only {stands:F1}"); // no text
            }
        }
        Settings.SetLanguage(before);
        foreach (string one in wrong) GD.Print($"      {one}");
        Check("every word of the first screen is easy to read on the lightest places of the film", wrong.Count == 0 && count > 80, $"{count} words, the least {least:F1}: {which}");

        Image Picture() { RenderingServer.ForceDraw(); return GetViewport().GetTexture().GetImage(); } // the drawing rests during a test
        static float Bright(Color c) => c.SrgbToLinear().Luminance;
    }
}
