using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: somebody at the screen, from outside. --visit=FOLDER reads FOLDER/orders.txt while it is being written, line by line,
/// moves the mouse, presses keys and takes pictures, and writes down in FOLDER/log.txt at which second what was on the screen.
/// See tools/visit.sh and docs/first-hour.md. Places are those of the 1920 x 1080 screen.
/// </summary>
public partial class Visitor(Main main, string folder) : Node
{
    private readonly List<string> _log = [];
    private int _line, _clicks, _keys;
    private double _seconds;
    private Battle? _battle;
    private readonly HashSet<string> _firsts = [];
    private Dictionary<int, string> _mine = [];
    private TidePhase _phase;

    private string Orders => $"{folder}/orders.txt";

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Main.Curtains = true; // as in a game without options
        RenderingServer.RenderLoopEnabled = false; // only the pictures that are asked for are drawn
        try { await Follow(); }
        catch (Exception problem) { Tell("PROBLEM " + problem); }
        Beside.Quit(GetTree());
    }

    private async Task Follow()
    {
        Tell("the program is there");
        while (true)
        {
            string[] lines = File.Exists(Orders) ? File.ReadAllText(Orders) is var all && all.EndsWith('\n') ? all.Split('\n')[..^1] : all.Split('\n')[..^1] : [];
            if (_line >= lines.Length) { RenderingServer.RenderLoopEnabled = false; Thread.Sleep(20); continue; } // the time of the game stands still while nobody says what to do
            string line = lines[_line++].Trim();
            if (line is "" || line[0] == '#') continue;
            if (line == "end") return;
            await Do(line, line.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            Tell($"done {_line} {line}");
        }
    }

    private async Task Do(string line, string[] part)
    {
        float F(int n) => part[n].ToFloat();
        string rest = line.Contains(' ') ? line[(line.IndexOf(' ') + 1)..] : "";
        switch (part[0])
        {
            case "wait": await Frames((int)(F(1) * 20)); break;
            case "move": await Move(new(F(1), F(2))); break;
            case "click" or "right" or "twice":
                await Click(new(F(1), F(2)), part[0] == "right" ? MouseButton.Right : MouseButton.Left, part[0] == "twice", part.Contains("shift"), part.Contains("ctrl"));
                break;
            case "press":
                if (Buttons().FirstOrDefault(b => b.Text.Equals(rest, StringComparison.OrdinalIgnoreCase) || b.Name == rest) is not { } button) { Tell($"NOT THERE: {rest}"); break; }
                await Click(button.GetGlobalRect().GetCenter(), MouseButton.Left, false, false, false);
                break;
            case "sign": // what the guide points at, at the edge of the screen
                if (main.Hud?.Part<Guide>().Sign is { } sign) await Click(sign.GetCenter(), MouseButton.Right, false, false, false); else Tell("NOT THERE: the sign");
                break;
            case "picture": // of the build menu, by the id of the type
                if (main.Hud?.Part<BuildMenu>().Pictures.GetValueOrDefault(main.Hud.Battle.Match.World.Types.Find(part[1])) is { } box && box.Size != Vector2.Zero) await Click(box.GetCenter(), MouseButton.Left, false, false, false);
                else Tell($"NOT THERE: {part[1]}");
                break;
            case "drag":
                Press(new(F(1), F(2)), MouseButton.Left, true);
                for (int n = 1; n <= 6; n++) { await Move(new Vector2(F(1), F(2)).Lerp(new(F(3), F(4)), n / 6f)); }
                Press(new(F(3), F(4)), MouseButton.Left, false);
                _clicks++;
                await Frames(2);
                break;
            case "wheel":
                for (int n = 0; n < (int)Math.Abs(F(3)); n++) { Press(new(F(1), F(2)), F(3) > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, true); await Frames(1); }
                break;
            case "key": Key(part, true); await Frames(1); Key(part, false); await Frames(2); _keys++; break;
            case "hold": Key(part, true); await Frames((int)(F(2) * 20)); Key(part, false); await Frames(2); _keys++; break;
            case "pad": Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Enum.Parse<JoyButton>(part[1]), Pressed = true, Pressure = 1 }); await Frames(part.Length > 2 ? (int)(F(2) * 20) : 2); Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Enum.Parse<JoyButton>(part[1]) }); await Frames(2); _clicks++; break;
            case "stick": Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Enum.Parse<JoyAxis>(part[1]), AxisValue = F(2) }); await Frames((int)(F(3) * 20)); Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Enum.Parse<JoyAxis>(part[1]), AxisValue = 0 }); await Frames(2); break;
            case "match": // until the match has begun: the loading takes as long as this computer needs
                for (ulong until = Time.GetTicksMsec() + 240_000; Time.GetTicksMsec() < until && !(main.Hud is { Battle: { Paused: false } }); ) await Frames(1);
                break;
            case "until": // a second of the match
                for (int n = 0; n < 40_000 && _battle != null && _battle.Match.Winner < 0 && _battle.Now.Tick < F(1) * Tide.TicksPerSecond; n++) await Frames(1);
                break;
            case "skip": _battle?.SkipTo((int)(F(1) * Tide.TicksPerSecond)); await Frames(3); break; // the minutes that nobody looks at
            case "follow": // does what the hints say, with the pauses of somebody who reads, until a second of the match
                while (_battle is { } led && led.Match.Winner < 0 && led.Now.Tick < F(1) * Tide.TicksPerSecond && Settings.Has(Habit.Hints)) await FollowHint(led);
                break;
            case "over": for (int n = 0; n < 90_000 && _battle is { Match.Winner: < 0 }; n++) await Frames(1); break;
            case "helper": // a computer goes on in the place of the player
                _battle?.Match.StandIn(Battle.Player, Enum.Parse<BotLevel>(part[1]));
                break;
            case "pilot": // the one of the tests plays a mission on, until a second of the match
                if (_battle is { } mission) { mission.Pilot = new MissionPilot(mission.Match).Think; mission.SkipTo((int)(float.Parse(part[1]) * Tide.TicksPerSecond)); mission.Pilot = null; }
                break;
            case "look": await See(part[1], true); break;
            case "count": await See(part[1], false); break;
            case "where": Where(); break;
            default: Tell("UNKNOWN " + line); break;
        }
    }

    private string _hint = "";

    private async Task FollowHint(Battle battle)
    {
        Guide guide = main.Hud!.Part<Guide>();
        BuildMenu menu = main.Hud.Part<BuildMenu>();
        World world = battle.Match.World;
        string said = guide.Said.Split(':')[0];
        if (said != _hint) { Tell($"HINT {guide.Said}"); _hint = said; await Frames(50); return; } // reads
        if (battle.Placing >= 0)
        {
            Vector3 near = guide.Place ?? battle.HomePlace;
            int middle = battle.CellOf(near), wide = world.Map.Width;
            int[] sites = [.. from y in Enumerable.Range(-24, 49) from x in Enumerable.Range(-24, 49) let cell = middle + y * wide + x where x * x + y * y > 30 && battle.Match.CheckPlace(Battle.Player, battle.Placing, cell, false) == Site.Fine orderby x * x + y * y select cell];
            Vector2? at = world.Types[battle.Placing].OnVent && guide.Place is { } vent ? battle.Camera.UnprojectPosition(vent)
                : sites.Select(c => (Vector2?)battle.Camera.UnprojectPosition(battle.GroundOf(c))).FirstOrDefault(p => new Rect2(60, 160, 1400, 720).HasPoint(p!.Value));
            if (at is { } spot) await Click(spot, MouseButton.Left, false, false, false); else Tell("NO PLACE on the screen");
        }
        else if (guide.Picture >= 0)
        {
            Tab page = world.Types[guide.Picture].Tab;
            await Click((page == battle.OpenTab ? menu.Pictures.GetValueOrDefault(guide.Picture) : menu.PageBox(page)).GetCenter(), MouseButton.Left, false, false, false);
        }
        else if (guide.Sign is { } sign) { Tell("the place is out of sight"); await Click(sign.GetCenter(), MouseButton.Left, false, false, false); }
        else if (guide.Place is { } place)
        {
            Key(["key", "Q"], true); await Frames(1); Key(["key", "Q"], false); _keys++;
            await Click(battle.Camera.UnprojectPosition(place), MouseButton.Right, false, false, false);
            await Frames(200);
        }
        await Frames(16);
    }

    // ---- What is on the screen ----

    private IEnumerable<Button> Buttons() => Under<Button>(GetTree().Root).Where(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion());

    private static IEnumerable<T> Under<T>(Node node) where T : Node
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is T found) yield return found;
            foreach (T deeper in Under<T>(child)) yield return deeper;
        }
    }

    /// <summary>A picture, and every word on it.</summary>
    private async Task See(string name, bool picture)
    {
        // The words come without a picture: what is written is written before anything is drawn. A picture of the world takes this computer seconds.
        Language.Watches = true;
        await Frames(2);
        Look.Written.Clear();
        Look.Paragraphs.Clear();
        await Frames(1);
        if (picture)
        {
            RenderingServer.RenderLoopEnabled = true;
            await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SaveJpg($"{folder}/{name}.jpg", 0.88f);
        }
        (Language.Watches, RenderingServer.RenderLoopEnabled) = (false, false);
        var screen = GetViewport().GetVisibleRect();
        string[] painted = [.. Look.Written.Where(w => IsInstanceValid(w.On)).Select(w => w.Text).Concat(Look.Paragraphs).Distinct()];
        Look.Written.Clear();
        string[] said = [.. Under<Control>(GetTree().Root).Where(c => c.IsVisibleInTree() && screen.Intersects(c.GetGlobalRect())).Select(c => c switch { Label l => l.Text, Button b => b.Text, RichTextLabel r => r.GetParsedText(), _ => "" }).Where(t => t != "")];
        string[] texts = [.. said, .. painted.Except(said)];
        int words = texts.Sum(t => t.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetter)));
        Tell($"SEEN {name}: {words} words, {texts.Length} texts, {Buttons().Count()} buttons{(_battle != null ? $", match second {_battle.Now.Tick / (float)Tide.TicksPerSecond:F0}" : "")}\n    {string.Join(" | ", texts.Select(t => t.Replace('\n', ' ')))}");
    }

    /// <summary>The own units and what is known, with their place on the screen.</summary>
    private void Where()
    {
        if (_battle is not { } battle) { foreach (Button b in Buttons()) Tell($"  button '{b.Text}' {b.Name} {b.GetGlobalRect()}"); return; }
        Snapshot now = battle.Now;
        foreach (int i in Enumerable.Range(0, now.Count).Where(i => now.Alive[i]))
            Tell($"  {(now.Player[i] == Battle.Player ? "own" : "other")} {battle.Match.World.Types[now.Type[i]].Id} at {now.Place[i].X:F0},{now.Place[i].Z:F0} screen {battle.Camera.UnprojectPosition(now.Place[i] + Vector3.Up * 1.5f).Round()} health {now.Health[i]:F1}");
        for (int v = 0; v < now.Owner.Length; v++) if (now.Found[v]) Tell($"  vent {v} owner {now.Owner[v]} screen {battle.Camera.UnprojectPosition(battle.VentPlace(v)).Round()}");
        Tell($"  starts {string.Join(", ", battle.Match.Setup.Players.Select(p => $"{p.Country} {p.Start}"))} seed {battle.Match.Setup.Seed}");
        World world = battle.Match.World;
        Tell("  army " + string.Join("; ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == Battle.Player && world.Kind[i] != Mover.Fixed).Select(i => $"{world.TypeOf(i).Name} {world.X[i] / 1000},{world.Y[i] / 1000} {world.Order[i]}")));
        Tell($"  money {battle.Base?.Money} guide '{main.Hud?.Part<Guide>().Said}'");
    }

    // ---- What happens for the first time ----

    public override void _Process(double delta)
    {
        if (!main.Loads) _seconds += delta; // how long that takes depends on the computer
        Battle? battle = main.GetChildren().OfType<Battle>().FirstOrDefault(b => !b.IsQueuedForDeletion());
        if (battle != _battle) { _battle = battle; _firsts.Clear(); _mine = []; Tell(battle == null ? "no match" : "a match is there"); }
        if (battle == null) return;
        Snapshot now = battle.Now;
        if (battle.Opening) First("the way in");
        if (!battle.Paused && !battle.Opening && now.Tick > 0) First("the first tick");
        TidePhase phase = battle.Tides.Phase(now.Tick);
        if (phase != _phase) { _phase = phase; Tell($"EVENT the sea: {phase}"); }
        int own = 0;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i]) continue;
            if (now.Player[i] == Battle.Player) { own++; if (now.Aim[i] >= 0) First("an own unit shoots"); if (now.Health[i] < 0.999f && battle.Match.World.Health[i] > 0) First("something of mine is hurt"); }
            else if (now.Team[i] != Sides.Own) First("an enemy is seen");
        }
        World world = battle.Match.World;
        Dictionary<int, string> mine = Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == Battle.Player).ToDictionary(world.IdOf, i => $"{world.TypeOf(i).Name} at {world.X[i] / 1000}, {world.Y[i] / 1000}");
        if (_mine.Where(m => !mine.ContainsKey(m.Key)).Select(m => m.Value).ToArray() is { Length: > 0 } gone) Tell($"EVENT lost: {string.Join(", ", gone)}; {own} left, the sea took {world.LostToWater[Battle.Player]}; near the first: {Near(world, _mine.First(m => !mine.ContainsKey(m.Key)).Value)}");
        _mine = mine;
        if (battle.Match.Winner >= 0) First($"the end, won by {battle.Match.Winner}");
    }

    /// <summary>Who of the others stands within 90 m of a place that is written like "Mule at 760, 1509".</summary>
    private static string Near(World world, string place)
    {
        int[] at = [.. place[(place.LastIndexOf(" at ", StringComparison.Ordinal) + 4)..].Split(", ").Select(int.Parse)];
        return string.Join(", ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] != Battle.Player && Math.Abs(world.X[i] / 1000 - at[0]) < 90 && Math.Abs(world.Y[i] / 1000 - at[1]) < 90).GroupBy(i => (world.Player[i], world.TypeOf(i).Name)).Select(g => $"{g.Count()} {g.Key.Name} of {g.Key.Item1}"));
    }

    private void First(string what) { if (_firsts.Add(what)) Tell("EVENT first: " + what); }

    private void Tell(string text)
    {
        string line = $"{_seconds,7:F1} s | wall {Time.GetTicksMsec() / 1000f,6:F1} | match {(_battle == null ? "-" : $"{_battle.Now.Tick / (float)Tide.TicksPerSecond:F1}"),6} | {_clicks} clicks {_keys} keys | {text}";
        File.AppendAllText($"{folder}/log.txt", line + "\n");
    }

    // ---- The hands ----

    private async Task Frames(int count) { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private Vector2 Window(Vector2 place) => GetViewport().GetScreenTransform() * place;

    private async Task Move(Vector2 place)
    {
        Vector2 at = Window(place);
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Frames(1);
    }

    private void Press(Vector2 place, MouseButton button, bool down, bool twice = false, bool shift = false, bool ctrl = false)
    {
        Vector2 at = Window(place);
        Input.ParseInputEvent(new InputEventMouseButton { DoubleClick = twice && down, Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = down, ShiftPressed = shift, CtrlPressed = ctrl });
    }

    private async Task Click(Vector2 place, MouseButton button, bool twice, bool shift, bool ctrl)
    {
        await Move(place);
        Press(place, button, true, false, shift, ctrl);
        await Frames(1);
        Press(place, button, false, false, shift, ctrl);
        await Frames(1);
        if (twice) { Press(place, button, true, true, shift, ctrl); await Frames(1); Press(place, button, false, false, shift, ctrl); }
        await Frames(2);
        _clicks++;
    }

    private static void Key(string[] part, bool down)
    {
        Key key = Enum.Parse<Key>(part[1]);
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down, CtrlPressed = part.Contains("ctrl"), ShiftPressed = part.Contains("shift"), AltPressed = part.Contains("alt") });
    }
}
