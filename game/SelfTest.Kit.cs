using Godot;

namespace TidebreakWars.Game;

// Every page is made of the steps of the design system: docs/design-system.md
public sealed partial class SelfTest
{
    private async Task CheckKit()
    {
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
                foreach (Label label in Find<Label>(main).Where(l => l.IsVisibleInTree() && l.Text != "" && !l.HasMeta("fitted") && l is not StepValue))
                    if (label.GetThemeFontSize("font_size") is var had && had < 60 && !letters.Contains(had)) wrong.Add($"{name}: letters {had}: {label.Text}"); // no text
                foreach (Button key in Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Text != "" && !b.Flat))
                {
                    if (key.GetThemeFontSize("font_size") is var had && !letters.Contains(had) && !(had == Kit.Vast && key.HasMeta(PadMenus.Main))) wrong.Add($"{name}: letters {had}: {key.Text}"); // no text
                    if (key.CustomMinimumSize.Y is > 0 and < 80 and var high && high is not (Kit.Low or Kit.High or Kit.Tall)) wrong.Add($"{name}: a key {high} high: {key.Text}"); // no text
                }
                foreach (BoxContainer box in Find<BoxContainer>(main).Where(b => b.IsVisibleInTree()))
                    if (box.GetThemeConstant("separation") is > 0 and var gap && gap % Kit.Unit != 0) wrong.Add($"{name}: a gap of {gap}: {box.GetPath().GetConcatenatedNames().GetFile()}"); // no text
                if (Find<HomeShade>(main).FirstOrDefault() is { } shade)
                    foreach (Control words in Find<Control>(main).Where(c => c.IsVisibleInTree() && c is Label { Text: not "" } or BaseButton).Where(c => !Find<SlabFoot>(main).Single().IsAncestorOf(c)))
                    {
                        // Whatever runs behind it, a word stands on a dark ground.
                        Rect2 box = words.GetGlobalRect();
                        if (words is HomeWay way) box.Size = new Vector2(way.Reach, box.Size.Y);
                        if (new[] { box.Position, box.End, box.GetCenter() }.Any(p => shade.At(p) < 0.85f)) wrong.Add($"{name}: no dark ground behind {words.GetClass()} {(words as Button)?.Text}{(words as Label)?.Text}"); // no text
                    }
                int golden = Find<Button>(main).Count(b => b.IsVisibleInTree() && b.HasMeta(PadMenus.Main) && !b.Disabled);
                if (golden > (name == "parts" || name.EndsWith("-delete") || Find<Control>(main).Any(c => c.HasNode("Foot")) ? 9 : 1)) wrong.Add($"{name}: {golden} golden keys"); // no text
            }
            foreach (string one in wrong.Distinct().Take(60)) GD.Print($"      {one}");
            Check($"{pages} pages have only the sizes and gaps of the system, and one golden key, size {size}", wrong.Count == 0, $"{wrong.Distinct().Count()}");
        }
        Video.Set(Setting.InterfaceSize, 2);
        main.ShowHome();
        await Frames(3);
    }
}
