using Godot;

namespace TidebreakWars.Game;

// --only=turns: one page after the other is opened. What stands on it stands there from its first picture on, and no picture between two pages is dark.
public sealed partial class SelfTest
{
    private async Task CheckTurns()
    {
        string[] pages = ["home", "start", "rules", "start", "start-coasts", "home", "rivals", "home", "missions", "sharp", "missions-xi", "daily", "coast-new", "home", "saves", "replays", "record", "medals", "saves", "graphics", "video", "sound", "gameplay", "view", "controls", "mouse", "match-keys", "orders", "fixed", "pad", "pad-buttons", "pad-actions", "help", "keys", "credits", "own", "own-all"];
        Language.Tongue before = Language.Now;
        foreach (string tongue in (string[])["en", "ar"])
        {
            Settings.SetLanguage(Language.Find(tongue)!);
            var moved = new List<string>();
            var dark = new List<string>();
            main.Preview(pages[^1]);
            await Frames(12);
            float last = Light();
            foreach (string page in pages)
            {
                main.Preview(page);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); // the first picture with it
                await Frames(1);
                var first = new Dictionary<Control, Rect2>();
                foreach (Control one in Seen()) first[one] = one.GetGlobalRect();
                float[] light = new float[4];
                for (int n = 0; n < light.Length; n++) { light[n] = Light(); await Frames(1); }
                await Frames(12);
                float rest = Light();
                foreach ((Control one, Rect2 then) in first)
                {
                    if (!IsInstanceValid(one) || !one.IsVisibleInTree()) { moved.Add($"{page}: something is gone at once"); continue; } // no text
                    Rect2 now = one.GetGlobalRect();
                    if (now.Position.DistanceTo(then.Position) > 3) moved.Add($"{page}: {Called(one)} from {then.Position.Round()} to {now.Position.Round()}"); // no text
                }
                if (light.Min() < Math.Min(last, rest) * 0.7f) dark.Add($"{page}: {last:F3}, {string.Join(" ", light.Select(l => $"{l:F3}"))}, {rest:F3}"); // no text
                last = rest;
            }
            foreach (string one in moved.Distinct().Take(40).Concat(dark)) GD.Print($"      {tongue} {one}");
            Check($"what stands on a page stands there from its first picture on, {tongue}", moved.Count == 0, $"{moved.Distinct().Count()} move");
            Check($"and nothing goes dark between two pages, {tongue}", dark.Count == 0, $"{dark.Count} of {pages.Length}");
        }
        Settings.SetLanguage(before);

        IEnumerable<Control> Seen() => Find<Control>(main).Where(c => c.IsVisibleInTree() && c is Label { Text: not "" } or BaseButton);
        static string Called(Control one) => one is Button { Text: not "" } key ? key.Text : one is Label words ? words.Text : $"{one.Name}"; // no text
        float Light()
        {
            RenderingServer.ForceDraw();
            using Image seen = GetViewport().GetTexture().GetImage();
            seen.Resize(32, 18, Image.Interpolation.Bilinear);
            float sum = 0;
            for (int y = 0; y < 18; y++) for (int x = 0; x < 32; x++) sum += seen.GetPixel(x, y).Luminance;
            return sum / (32 * 18);
        }
    }
}
