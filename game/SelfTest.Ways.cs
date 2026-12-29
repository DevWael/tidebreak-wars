using System.Text.RegularExpressions;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=ways: every way through the first screen and the set-up. On each page every key is pressed once, and the page behind it is looked at: with the mouse,
// and with a controller, whose ring has to stand somewhere good afterwards. --only=wander: somebody who presses whatever is there. --only=homeways: the first screen.
// Without an option each looks at a small part of it in less than two minutes. --all: everything, that takes an hour. Or --hand=mouse|pad, --tongues=de,ar, --sizes=2,4,
// --pages=duel,isle, and for the wanderer --walks=4 --walk=60 --from=1
public partial class SelfTest
{
    private readonly List<string> _wrongWays = [];
    private int _looks;

    private Button[] Seen() => [.. PadMenus.Find(GetViewport()).Select(p => p.On).OfType<Button>()];

    private static string IdOf(Button key) => Regex.Replace(key.Name.ToString(), "@[0-9]+|^@Button@$", "") is { Length: > 0 } name && !name.StartsWith('@') ? name : $"'{key.Text}'";

    /// <summary>What is wrong with the page that is seen now, whatever page it is.</summary>
    private string FaultsOf(bool pad)
    {
        var faults = new List<string>();
        Rect2 screen = GetViewport().GetVisibleRect();
        if (!Inside()) faults.Add("words are not inside");
        Button[] all = [.. Find<Button>(main).Where(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion())];
        bool Listed(Node of) { for (Node? n = of.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer) return true; return false; }
        if (all.FirstOrDefault(b => !Listed(b) && !screen.Encloses(b.GetGlobalRect())) is { } off) faults.Add($"{IdOf(off)} is not on the screen {off.GetGlobalRect()}");
        Button[] seen = Seen();
        foreach (Button one in seen)
            foreach (Button other in seen)
                if (one.GetInstanceId() < other.GetInstanceId() && !one.IsAncestorOf(other) && !other.IsAncestorOf(one) && Meet(one, other))
                    faults.Add($"{IdOf(one)} {one.GetGlobalRect()} lies on {IdOf(other)} {other.GetGlobalRect()}");
        string[] misses = PadMisses();
        if (misses.Length > 0) faults.Add($"the cross misses {string.Join(", ", misses.Take(4))}");
        if (pad && Hand.Ring is not { } ring) faults.Add("no ring");
        // A key whose words are cut at its edge.
        foreach (Button key in seen.Where(b => b.Text != "" && !b.ClipText))
        {
            float wide = key.GetThemeFont("font").GetStringSize(key.Text, HorizontalAlignment.Left, -1, key.GetThemeFontSize("font_size")).X;
            if (wide > key.Size.X - 6) faults.Add($"'{key.Text}' is {wide} wide in {key.Size.X}");
        }
        return string.Join("; ", faults);
    }

    /// <summary>Whether two keys lie on each other. A band with a slanted edge can only be pressed up to that edge, so its corners do not count.</summary>
    private static bool Meet(Button one, Button other)
    {
        Rect2 both = one.GetGlobalRect().Grow(-1).Intersection(other.GetGlobalRect().Grow(-1));
        if (both.Size.X <= 0 || both.Size.Y <= 0) return false;
        bool Takes(Button key, Vector2 at) => key is not SidesScreen.Band || key._HasPoint(at - key.GlobalPosition);
        for (int n = 0; n < 441; n++)
            if (both.Position + both.Size * new Vector2(n % 21 / 20f, n / 21 / 20f) is var at && Takes(one, at) && Takes(other, at)) return true;
        return false;
    }

    private void WayFault(string where, string what)
    {
        _looks++;
        if (what == "") return;
        _wrongWays.Add($"{where}: {what}");
        GD.Print($"     WAY {where}: {what}");
        if (_wrongWays.Count < 40) { RenderingServer.RenderLoopEnabled = true; RenderingServer.ForceDraw(); Shoot($"way-{_wrongWays.Count}"); RenderingServer.RenderLoopEnabled = false; }
    }

    private static readonly (string Name, Action Set)[] _pages =
    [
        ("duel", () => { MatchChoice.SetUsualRules(); SampleSeats.Take(1); MatchChoice.SetMap(Map.WaddenSea); }),
        ("eight", () => SampleSeats.Take()),
        ("alone", () => SampleSeats.Take(1, 1, 1, 1, 1, 1, 1)),
        ("friends", () => SampleSeats.Take(0, 0, 0, 0, 0, 0, 1)),
        ("everybody", () => { SampleSeats.Take(1, 2, 3, 4, 5, 6, 7); MatchChoice.SetDay(DayChoice.Night); MatchChoice.SetWeapons(MassWeapons.None); MatchChoice.SetUnlimitedMoney(true); MatchChoice.SetGiants(false); }),
        ("survival", () => MatchChoice.SetSurvival(true)), ("harbour", MatchChoice.SetHarbour), ("isle", MatchChoice.SetIsle), ("vents", () => MatchChoice.SetBases(false)),
        ("coast", () => { MatchChoice.SetBases(true); MatchChoice.SetCoast(24); }),
    ];

    private async Task Calm(bool pad)
    {
        await Done(() => CoastWork.IsReady(MatchChoice.Map));
        if (pad) await Seconds(0.2);
        await Frames(6);
    }

    private async Task PressWay(Button key, bool pad)
    {
        if (!pad) { await Click(key.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(5); return; }
        if (!await PadToButton(b => b == key)) { WayFault(_at, $"the cross does not come to {IdOf(key)}, it stands at {PadPlace()?.Name}"); return; }
        await PadTap(JoyButton.A, 6);
        await Seconds(0.3);
    }

    private async Task Back(bool pad)
    {
        if (pad) { await PadTap(JoyButton.B, 6); await Seconds(0.3); }
        else { await Tap(Key.Escape); await Frames(5); }
    }

    private string _at = "";
    private static bool AllWays => OS.GetCmdlineUserArgs().Any(a => a == "--all" || a.StartsWith("--hand=") || a.StartsWith("--tongues=") || a.StartsWith("--sizes=") || a.StartsWith("--pages="));

    private async Task CheckWays()
    {
        PadQuick();
        string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        SampleRecord.Use();
        SampleSaves.Use(0);
        Language.Tongue english = Language.Now;
        string[] tongues = (Option("tongues") ?? "de,ar").Split(','), pages = (Option("pages") ?? string.Join(',', _pages.Select(p => p.Name))).Split(',');
        int[] sizes = [.. (Option("sizes") ?? "2,4").Split(',').Select(int.Parse)];
        string file = ProjectSettings.GlobalizePath("user://match.cfg");
        foreach (bool pad in (bool[])[false, true])
        {
            if (Option("hand") is { } hand && hand == "mouse" == pad) continue;
            if (pad) await PadTap(JoyButton.DpadDown); else await MouseTo(new Vector2(900, 500));
            foreach (string tongue in tongues)
                foreach (int size in sizes)
                {
                    if (!AllWays && (pad, tongue, size) is not ((false, "ar", 4) or (true, "de", 2))) continue; // no text
                    Language.Use(Language.Find(tongue)!);
                    Video.Set(Setting.InterfaceSize, size);
                    PadQuick();
                    foreach ((string name, Action set) in _pages.Where(p => AllWays ? pages.Contains(p.Name) : p.Name == (pad ? "isle" : "survival")))
                    {
                        set();
                        byte[] as_was = File.ReadAllBytes(file);
                        int before = _wrongWays.Count;
                        _at = $"{name} {tongue} {size} {(pad ? "pad" : "mouse")}";
                        main.ShowStart();
                        await Calm(pad);
                        WayFault(_at, FaultsOf(pad));
                        string[] keys = [.. Seen().Select(IdOf)];
                        int depth = PadMenus.Depth(GetViewport());
                        foreach (string id in keys.Distinct())
                        {
                            if (pad && Regex.IsMatch(id, "^(Start|Country|Colour|Level|TeamOf)[3-8]")) continue; // the same for everybody
                            if (id is "Go" || id == $"'{T("Back").Caps()}'") continue;
                            _at = $"{name} {tongue} {size} {(pad ? "pad" : "mouse")} > {id}";
                            async Task Again()
                            {
                                File.WriteAllBytes(file, as_was);
                                MatchChoice.LoadAgain();
                                main.ShowStart();
                                await Calm(pad);
                            }
                            await Again();
                            if (Seen().FirstOrDefault(b => IdOf(b) == id) is not { } key) { WayFault(_at, "is gone"); continue; }
                            await PressWay(key, pad);
                            await Calm(pad);
                            WayFault(_at, FaultsOf(pad));
                            int now = PadMenus.Depth(GetViewport());
                            if (now <= depth) continue; // it did something on the page itself
                            string[] lines = [.. Seen().Select(IdOf)];
                            // Back leads to the key that was pressed.
                            await Back(pad);
                            if (PadMenus.Depth(GetViewport()) != depth || !Find<SetupScreen>(main).Any()) WayFault(_at, $"back leads to {main.ScreenName}, {PadMenus.Depth(GetViewport())} for {depth}");
                            else if (pad && (PadPlace() as Button is not { } stands || IdOf(stands) != id)) WayFault(_at, $"after back the ring stands on {PadPlace()?.Name}");
                            if (id.StartsWith("Country") && id != "Country1" || id.StartsWith("Colour") && id is not ("Colour0" or "Colour1")) continue; // the same for everybody
                            foreach (string line in lines.Distinct().Where((_, n) => !pad || lines.Length < 9 || n % 3 == size % 3))
                            {
                                if (line == "NewCoast" && name != "coast") continue; // a coast is drawn anew: a gigabyte for a moment
                                _at = $"{name} {tongue} {size} {(pad ? "pad" : "mouse")} > {id} > {line}";
                                await Again();
                                if (Seen().FirstOrDefault(b => IdOf(b) == id) is not { } once) { WayFault(_at, "is gone"); break; }
                                await PressWay(once, pad);
                                await Calm(pad);
                                if (Seen().FirstOrDefault(b => IdOf(b) == line) is not { } wanted) { WayFault(_at, "is not there again"); continue; }
                                byte[] had = File.ReadAllBytes(file);
                                await PressWay(wanted, pad);
                                await Calm(pad);
                                WayFault(_at, FaultsOf(pad));
                                if (line == "OwnCoast" || !Find<SetupScreen>(main).Any()) { if (line != "OwnCoast") WayFault(_at, $"leads to {main.ScreenName}"); continue; }
                                int still = PadMenus.Depth(GetViewport());
                                if (still > depth)
                                {
                                    // A choice in a window opens its list: the first Back closes the list, the second one the window.
                                    await Back(pad);
                                    if (PadMenus.Depth(GetViewport()) != depth) await Back(pad);
                                    if (PadMenus.Depth(GetViewport()) != depth || !Find<SetupScreen>(main).Any()) WayFault(_at, "back does not leave the window");
                                }
                                await Calm(pad);
                                // What is chosen stays when the page is made anew, and in the file.
                                string[] says = Stand();
                                MatchChoice.LoadAgain();
                                main.ShowStart();
                                await Calm(pad);
                                string[] later = Stand();
                                if (!says.SequenceEqual(later)) WayFault(_at, $"another page later: {string.Join(" | ", says.Except(later))} -> {string.Join(" | ", later.Except(says))}");
                            }
                        }
                        Check($"every way through {name}, {tongue}, size {size}, {(pad ? "controller" : "mouse")}", _wrongWays.Count == before, $"{_wrongWays.Count - before}");
                        GD.Print($"     {_looks} looks");
                    }
                }
        }
        Language.Use(english);
        Video.Set(Setting.InterfaceSize, 2);

        string[] Stand() => [.. Seen().Select(b => $"{IdOf(b)} {b.Text} {(b.HasMeta(ChoiceScreen.Stands) ? b.GetMeta(ChoiceScreen.Stands) : "")} {b.ButtonPressed} {b.GetGlobalRect().Position.Round()}")];
    }

    /// <summary>--only=wander: somebody who presses whatever he sees on the set-up, changes the size of the letters in the middle of it, and what he has chosen has to be a match.</summary>
    private async Task CheckWander()
    {
        PadQuick();
        string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        SampleRecord.Use();
        SampleSaves.Use(0);
        Language.Tongue english = Language.Now;
        int from = int.Parse(Option("from") ?? "1"), walks = int.Parse(Option("walks") ?? "2"), steps = int.Parse(Option("walk") ?? "40");
        for (int walk = from; walk < from + walks; walk++)
        {
            var dice = new Random(walk);
            bool pad = walk % 3 == 0;
            if (pad) await PadTap(JoyButton.DpadDown); else await MouseTo(new Vector2(900, 500));
            int size = 2 + dice.Next(3), before = _wrongWays.Count, matches = 0;
            Language.Use(Language.Find(dice.Next(2) == 0 ? "de" : "ar")!); // no text
            Video.Set(Setting.InterfaceSize, size);
            PadQuick();
            _pages[dice.Next(_pages.Length)].Set();
            main.ShowStart();
            await Calm(pad);
            var trail = new List<string>();
            for (int n = 0; n < steps; n++)
            {
                if (!Find<SetupScreen>(main).Any()) { WayFault(_at, $"he is on {main.ScreenName}"); main.ShowStart(); await Calm(pad); }
                Button[] seen = [.. Seen().Where(b => IdOf(b) is not ("Go" or "OwnCoast") && b.Text != T("Back").Caps() && !IdOf(b).StartsWith("Own"))];
                // Fields and lists more often than the many places of the map.
                Button[] some = [.. seen.Where(b => !IdOf(b).StartsWith("Start") || dice.Next(4) == 0)];
                if (some.Length == 0) some = seen;
                int what = dice.Next(20);
                if (what == 0) { trail.Add("back"); if (PadMenus.Depth(GetViewport()) > 1) await Back(pad); }
                else if (what == 1 && PadMenus.Depth(GetViewport()) == 1) { size = 2 + (size - 1) % 3; trail.Add($"size {size}"); Video.Set(Setting.InterfaceSize, size); PadQuick(); await Frames(6); }
                else
                {
                    Button key = some[dice.Next(some.Length)];
                    trail.Add(IdOf(key));
                    _at = $"walk {walk} step {n} size {size} {Language.Now.Id} {(pad ? "pad" : "mouse")}: {string.Join(" > ", trail.TakeLast(7))}";
                    if (pad) await PressWay(key, true); else { await Click(key.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(5); }
                }
                _at = $"walk {walk} step {n} size {size} {Language.Now.Id} {(pad ? "pad" : "mouse")}: {string.Join(" > ", trail.TakeLast(7))}";
                await Calm(pad);
                WayFault(_at, FaultsOf(pad));
                if (n % 6 != 5) continue;
                MatchSetup setup = MatchChoice.Setup((ulong)(walk * 100 + n));
                int bands = Find<Button>(main).Count(b => Regex.IsMatch(b.Name.ToString(), "^(OwnCountry|Country[0-9])$") && !b.IsQueuedForDeletion()), waves = MatchChoice.Survival ? 1 + (MatchChoice.Friend != null ? 1 : 0) : 0;
                if (!MatchChoice.Isle && waves == 0 && bands != setup.Players.Length) WayFault(_at, $"{bands} are on the page and {setup.Players.Length} play");
                try
                {
                    var match = new Rules.Match(setup);
                    for (int t = 0; t < 30; t++) { match.World.Events.Clear(); match.Step(); }
                    matches++;
                    if (setup.Players.Select(p => p.Side).Distinct().Count() < 2) WayFault(_at, "nobody plays against him");
                    if (match.World.StartOf(0) is var place && MatchChoice.CanPlace && MatchChoice.Start is { } start && place != start) WayFault(_at, $"he starts at {place} and not at {start}");
                }
                catch (Exception wrong) { WayFault(_at, $"no match: {wrong.Message}"); }
                if (MatchChoice.CoastNumber % 7 == 3) GC.Collect();
            }
            Check($"walk {walk} finds nothing wrong", _wrongWays.Count == before, $"{_wrongWays.Count - before}");
            GD.Print($"     {matches} matches begun");
        }
        Language.Use(english);
        Video.Set(Setting.InterfaceSize, 2);
    }

    /// <summary>--only=homeways: every key of the first screen, there and back: with the controller the ring stands on it again.</summary>
    private async Task CheckHomeWays()
    {
        PadQuick();
        SampleRecord.Use(SampleRecord.SomeDays());
        SampleReplays.Use(3);
        Language.Tongue english = Language.Now;
        foreach (bool pad in (bool[])[false, true])
            foreach (string tongue in (string[])["en", "de", "ar"]) // no text
                foreach (int size in (int[])[2, 4])
                    foreach (int saves in (int[])[0, 3])
                    {
                        if (!AllWays && (pad, tongue, size, saves) is not ((false, "ar", 4, 3) or (true, "de", 2, 0))) continue; // no text
                        int before = _wrongWays.Count;
                        if (pad) await PadTap(JoyButton.DpadDown); else await MouseTo(new Vector2(900, 500));
                        SampleSaves.Use(saves);
                        Language.Use(Language.Find(tongue)!);
                        Video.Set(Setting.InterfaceSize, size);
                        PadQuick();
                        async Task Home() { main.ShowHome(); await Frames(6); if (pad) await Seconds(0.25); }
                        await Home();
                        _at = $"home {tongue} {size} {saves} saves {(pad ? "pad" : "mouse")}";
                        WayFault(_at, FaultsOf(pad));
                        string[] texts = [.. Seen().Select(b => b.Text)];
                        foreach (string text in texts)
                        {
                            if (text == T("QUIT").Caps() || text == T("QUICK MATCH").Caps() || text == T("CONTINUE").Caps()) continue; // these leave the menus
                            _at = $"home {tongue} {size} {saves} saves {(pad ? "pad" : "mouse")} > {text}";
                            await Home();
                            if (Seen().FirstOrDefault(b => b.Text == text) is not { } key) { WayFault(_at, "is gone"); continue; }
                            int depth = PadMenus.Depth(GetViewport());
                            await PressWay(key, pad);
                            await Done(() => Seen().Length > 0); // the armoury is built first
                            await Frames(8);
                            if (pad) await Seconds(0.3);
                            if (Find<HomeScreen>(main).Any() && PadMenus.Depth(GetViewport()) == depth) { WayFault(_at, "does nothing"); continue; }
                            WayFault(_at + $" ({main.ScreenName})", FaultsOf(pad));
                            for (int n = 0; n < 3 && !(Find<HomeScreen>(main).Any() && PadMenus.Depth(GetViewport()) == depth); n++) { await Back(pad); await Frames(4); }
                            if (!Find<HomeScreen>(main).Any() || PadMenus.Depth(GetViewport()) != depth) WayFault(_at, $"no way back from {main.ScreenName}");
                            else if (pad && (PadPlace() as Button)?.Text != text) WayFault(_at, $"after back the ring stands on '{(PadPlace() as Button)?.Text}'");
                        }
                        Check($"every way from the first screen, {tongue}, size {size}, {saves} saves, {(pad ? "controller" : "mouse")}", _wrongWays.Count == before, $"{_wrongWays.Count - before} of {texts.Length}");
                    }
        Language.Use(english);
        Video.Set(Setting.InterfaceSize, 2);
    }
}
