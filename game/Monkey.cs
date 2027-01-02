using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, for tools/monkey.py: hands that do nonsense. They click and press at random on every page and in matches, change the size of the window,
/// lose the focus while a key is held, wish to close the game, and let it stand still for a second.
///   --monkey=SEED [--actions=2000] [--from=home|match|teams|survival|isle|harbour|wild|gates|name|mission|start|settings|...]      a page is named as in --screens
/// With --break-play it is one of the persons of a match together: it never leaves and never closes the game there, but all else it does.
/// The same seed gives the same deeds. What they meet differs a little, because loading takes real time. Each deed is told, so what came before a fault can be read.
/// </summary>
internal sealed partial class Monkey(Main main, int seed) : Node
{
    /// <summary>Somebody who presses anything may not begin the speed test, which would take minutes.</summary>
    public static bool Runs { get; private set; }
    /// <summary>It plays with others and may not leave them.</summary>
    public static bool Stays { get; } = Option("break-play") != null && Option("monkey") != null; // no text
    private readonly Random _dice = new(seed);
    private static readonly Key[] Letters = [.. Enumerable.Range((int)Key.A, 26).Concat(Enumerable.Range((int)Key.Key0, 10)).Select(k => (Key)k), .. Enumerable.Range(0, 12).Select(n => Key.F1 + n), Key.Space, Key.Enter, Key.Tab, Key.Delete, Key.Backspace, Key.Up, Key.Down, Key.Left, Key.Right, Key.Home, Key.End, Key.Pageup, Key.Pagedown, Key.Comma, Key.Period, Key.Minus, Key.Equal, Key.Slash, Key.Quoteleft];
    private readonly List<Key> _held = [];
    private readonly Dictionary<string, int> _pages = [];
    private static readonly Vector2I[] Sizes = [new(1920, 1080), new(1280, 720), new(960, 540), new(640, 360), new(320, 200), new(3840, 2160), new(1024, 768), new(800, 1280), new(3440, 1440)];
    private int _wishes, _idle;
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private void Say(string what) => GD.Print($"MONKEY {_done} {what}"); // no text
    private int _done;

    public override async void _Ready()
    {
        Runs = true;
        // The program would be gone here. What it leaves on the screen for its last moment goes too.
        Main.InsteadOfQuit = () =>
        {
            _wishes++;
            if (!main.Loads) foreach (WaitScreen wait in main.FindChildren("*", "Control", true, false).OfType<WaitScreen>()) wait.QueueFree(); // no text
            if (main.Running is { } battle && !main.HasScreen) battle.Paused = false;
        };
        int most = int.Parse(Option("actions") ?? "2000");
        await Frames(10);
        if (Stays) { while (IsInsideTree()) { await Frames(2); if (main.BattleTogether != null) { _done++; Act(); } } return; }
        try
        {
            Begin(Option("from") ?? "home"); // no text
            ulong stands = Time.GetTicksMsec();
            while (_done < most)
            {
                await Frames(_dice.Next(4) == 0 ? _dice.Next(12) : 1);
                if (!main.Loads) stands = Time.GetTicksMsec();
                else if (Time.GetTicksMsec() - stands > 90_000) { Say("FAIL it loads for 90 seconds"); break; } // no text
                if (main.Loads) { OS.DelayMsec(5); if (_idle++ % 60 != 0) continue; } // the pictures fly by, and the work beside them does not
                _done++;
                // Without a graphics card a picture takes a second, so only one in fifteen is drawn. It needs --fixed-fps.
                if (DisplayServer.GetName() != "headless") RenderingServer.RenderLoopEnabled = _done % 15 == 0; // no text
                Act();
            }
            await GoHome();
        }
        catch (Exception problem) { Say($"FAIL {problem}"); } // no text
        Say($"END pages {string.Join(" ", _pages.OrderByDescending(p => p.Value).Select(p => $"{p.Key}:{p.Value}"))}, closed {_wishes} times, {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576} MB, C# {GC.GetTotalMemory(true) / 1048576} MB, {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)} nodes, {Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount)} orphans"); // no text
        Main.InsteadOfQuit = null;
        Beside.Quit(GetTree());
    }

    private void Begin(string from)
    {
        BotLevel level = BotLevel.Hard;
        MatchSetup teams = MatchSetup.Teams((ulong)seed, "Great Delta", "2v2", level, true, MatchMode.Bases).With("egypt", "france", "russia", "usa"); // no text
        switch (from)
        {
            case "home": break; // no text
            case "match": main.LoadMatch(MatchSetup.Bases((ulong)seed, null, level) with { Map = "Storm Coast", Landmarks = true, Boons = true, Giants = true, StartMoney = 50_000 }); break; // no text
            case "teams": main.LoadMatch(teams with { Landmarks = true, Boons = true, Giants = true }); break; // no text
            case "survival": main.LoadMatch(MatchSetup.Survive((ulong)seed, "Storm Coast", level, null, null).With("egypt", "russia")); break; // no text
            case "isle": main.LoadMatch(MatchSetup.AgainstIsle((ulong)seed, NewCoast.SkerryBay.Title, level, null, level).With("egypt", "france", "russia")); break; // no text
            case "harbour": main.LoadMatch(MatchSetup.Teams((ulong)seed, "Coral Isles", "2v2", level, true).With("japan", "usa", "china", "iran") with { Harbour = true, Hour = DayChoice.Night, Boons = true, Weather = WeatherChoice.Often }); break; // no text
            case "wild": main.LoadMatch(teams with { Wild = true, Giants = true, UnlimitedMoney = true, Hour = DayChoice.Changing, Weather = WeatherChoice.Often }); break; // no text
            // With walls, gates and the gate of the refinery: a computer builds the base beside his hands, and raiders come for the trucks.
            case "gates": _raids = true; main.LoadMatch(teams with { UnlimitedMoney = true, Boons = true, Landmarks = true }); break; // no text
            case "name": main.ShowHome(); NameWindow.Open(main.FindChildren("*", "HomeScreen", true, false).OfType<Control>().FirstOrDefault() ?? main.FindChildren("*", "Control", true, false).OfType<Control>().First(), () => { }); break; // no text
            case "mission": main.LoadMatch(MissionPlan.All[seed % MissionPlan.All.Count()].Setup(level)); break; // no text
            default: main.Preview(from); break;
        }
    }

    private bool _raids;
    private Battle? _raided;

    // What the newest things of a base need to be tried at all: somebody who builds walls and refineries, and somebody who chases the trucks.
    private void Raid()
    {
        if (!_raids || _done % 40 != 0 || main.Loads || main.Running is not { Replay: null } battle || battle.Match.Winner >= 0 || !battle.Match.Setup.UnlimitedMoney) return;
        battle.BetweenTicks(() =>
        {
            World world = battle.Match.World;
            if (_raided != battle) { _raided = battle; battle.Match.StandIn(Battle.Player, BotLevel.Hard); }
            int[] trucks = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == Battle.Player && world.TypeOf(i).Role == Role.GoldTruck)];
            if (trucks.Length == 0) return;
            int truck = trucks[_dice.Next(trucks.Length)], here = world.CellOf(truck), wide = world.Map.Width;
            int cell = Enumerable.Range(0, 900).Select(n => here + n % 30 - 15 + (n / 30 - 15) * wide).FirstOrDefault(c => c >= 0 && c < world.Map.Cells && world.Map.CanPark(Mover.Land, c) && world.Map.Between(c, here) > 20_000L * 20_000, -1);
            if (cell >= 0) world.Give(new Command((byte)(battle.Match.Setup.Players.Length - 1), OrderKind.Attack, here, world.IdOf(truck), [world.IdOf(world.Add(world.Types.Find("skiff-lancer"), (byte)(battle.Match.Setup.Players.Length - 1), cell))])); // no text
            // And a wall of his own across the place, now with and now without a gate.
            int from = here + _dice.Next(-12, 13) + wide * _dice.Next(-12, 13);
            battle.Match.Give(new Command(Battle.Player, _dice.Next(4) switch { 0 => OrderKind.Gate, 1 => OrderKind.SellWall, _ => OrderKind.Wall }, from, -1, [], CellEnd: from + _dice.Next(-8, 9) * (_dice.Next(2) == 0 ? 1 : wide), Legs: _dice.Next(2) == 0));
        });
    }

    private static readonly string[] Words = ["Nour", "نور الدين", "小龙", "👩🏽‍🚀👨‍👩‍👧", "a\u0301\u0301\u0301\u0301\u0301", "\u202Eabc", "\uEA00\uEA05", "../../etc", "[b]x[/b]", "%s{0}", "\t\n\0", "ÿ\uFFFF"]; // no text

    // Somebody who types, or whose clipboard holds anything at all.
    private bool Types()
    {
        if (GetViewport().GuiGetFocusOwner() is not LineEdit field || _dice.Next(3) != 0) return false;
        string word = Words[_dice.Next(Words.Length)];
        Say($"types a word into {field.Name}"); // no text
        if (_dice.Next(4) == 0) word = string.Concat(Enumerable.Repeat(word, 200));
        foreach (System.Text.Rune letter in word.EnumerateRunes().Take(400)) foreach (bool down in (bool[])[true, false]) GetViewport().PushInput(new InputEventKey { Pressed = down, Unicode = letter.Value });
        return true;
    }

    // Without a graphics card one drawn picture takes as long as twenty others. --seldom needs --fixed-fps, and the deeds are the same.
    private static readonly bool Seldom = OS.GetCmdlineUserArgs().Contains("--seldom"); // no text
    private long _passed;
    public override void _Process(double delta) { if (Seldom) RenderingServer.RenderLoopEnabled = ++_passed % 20 == 0; }

    private async Task Frames(int count) { for (int n = 0; n < count; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    private void Act()
    {
        string page = main.ScreenName == "" ? main.Running == null ? "nothing" : main.Running.Replay != null ? "replay" : "battle" : main.ScreenName; // no text
        _pages[page] = _pages.GetValueOrDefault(page) + 1;
        Raid();
        if (Types()) return;
        Vector2 size = GetViewport().GetVisibleRect().Size;
        int what = _dice.Next(1000);
        if (what < 330)
        {
            BaseButton[] all = [.. Buttons(GetTree().Root).Where(b => b.IsVisibleInTree() && !b.Disabled && !(Stays && (string)b.Name == "GiveUp"))]; // who gives up ends the match for both
            if (all.Length == 0) return;
            BaseButton one = all[_dice.Next(all.Length)];
            Click(one.GetGlobalRect().GetCenter(), MouseButton.Left, $"{page} {one.Name} '{(one as Button)?.Text}'", _dice.Next(5) == 0); // no text
        }
        else if (what < 560) Click(new Vector2(_dice.NextSingle() * size.X, _dice.NextSingle() * size.Y), _dice.Next(3) == 0 ? MouseButton.Right : MouseButton.Left, page, _dice.Next(5) == 0); // no text
        else if (what < 640) Drag(new Vector2(_dice.NextSingle() * size.X, _dice.NextSingle() * size.Y), new Vector2(_dice.NextSingle() * size.X, _dice.NextSingle() * size.Y), (MouseButton)_dice.Next(1, 4));
        else if (what < 660) Click(new Vector2(_dice.NextSingle() * size.X, _dice.NextSingle() * size.Y), _dice.Next(2) == 0 ? MouseButton.WheelDown : MouseButton.WheelUp, "wheel", false); // no text
        else if (what < 880) Tap(Letters[_dice.Next(Letters.Length)], _dice.Next(5) == 0, _dice.Next(5) == 0, _dice.Next(9) == 0);
        else if (what < 930) Tap(Key.Escape, false, false, false); // no text
        else if (what < 950) { Key held = Letters[_dice.Next(Letters.Length)]; if (held == Key.F12) return; Say($"holds {held}"); _held.Add(held); Send(held, true); } // no text
        else if (what < 960) { Say("lets all go"); foreach (Key key in _held) Send(key, false); _held.Clear(); } // no text
        else if (what < 975)
        {
            Say("loses the focus"); // no text
            GetTree().Root.PropagateNotification((int)NotificationApplicationFocusOut);
            if (_dice.Next(2) == 0) _held.Clear(); // it was let go while another window was in front
            GetTree().Root.PropagateNotification((int)NotificationApplicationFocusIn);
        }
        else if (what < 990) { Vector2I next = Sizes[_dice.Next(Sizes.Length)]; Say($"size {next}"); GetWindow().Size = next; } // no text
        else if (what < 994) { Say("sleeps"); OS.DelayMsec(1200); } // no text
        else if (Stays) return;
        else if (what < 998) { Say("wishes to close"); main.Notification((int)Node.NotificationWMCloseRequest); } // no text
        else { Say("jumps on"); if (main.Running is { Replay: null, Paused: false } battle && !main.Loads) battle.SkipTo(battle.Now.Tick + 1200); } // no text
    }

    private static IEnumerable<BaseButton> Buttons(Node from)
    {
        foreach (Node child in from.GetChildren())
        {
            if (child is BaseButton button) yield return button;
            foreach (BaseButton other in Buttons(child)) yield return other;
        }
    }

    private void Click(Vector2 place, MouseButton button, string what, bool twice)
    {
        Say($"{button} {place.X:F0},{place.Y:F0} {what}{(twice ? " twice" : "")}"); // no text
        place = GetViewport().GetScreenTransform() * place;
        Move(place);
        for (int n = 0; n < (twice ? 2 : 1); n++) foreach (bool down in (bool[])[true, false]) Push(place, button, down, n == 1);
    }

    private void Drag(Vector2 from, Vector2 to, MouseButton button)
    {
        Say($"drags {button} {from.X:F0},{from.Y:F0} to {to.X:F0},{to.Y:F0}"); // no text
        (from, to) = (GetViewport().GetScreenTransform() * from, GetViewport().GetScreenTransform() * to);
        Move(from);
        Push(from, button, true, false);
        for (int n = 1; n < 5; n++) Move(from.Lerp(to, n / 4f));
        if (_dice.Next(8) != 0) Push(to, button, false, false); // now and then the button stays down
    }

    private static void Move(Vector2 to) => Input.ParseInputEvent(new InputEventMouseMotion { Position = to, GlobalPosition = to });
    private void Push(Vector2 at, MouseButton button, bool down, bool twice) => Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = down, DoubleClick = twice && down, ShiftPressed = _dice.Next(8) == 0, CtrlPressed = _dice.Next(12) == 0 });
    private void Tap(Key key, bool ctrl, bool shift, bool alt)
    {
        if (key == Key.F12 && DisplayServer.GetName() == "headless") return; // no picture can be taken there
        Say($"{(ctrl ? "Ctrl " : "")}{(shift ? "Shift " : "")}{(alt ? "Alt " : "")}{key}"); // no text
        Send(key, true, ctrl, shift, alt);
        Send(key, false, ctrl, shift, alt);
    }
    private static void Send(Key key, bool down, bool ctrl = false, bool shift = false, bool alt = false) => Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Unicode = key is >= Key.A and <= Key.Z ? (long)key + 32 : 0, Pressed = down, CtrlPressed = ctrl, ShiftPressed = shift, AltPressed = alt });

    // Whatever has happened, a player with a patient hand has to come to the first screen: Escape, and the key that leaves.
    private async Task GoHome()
    {
        foreach (Key key in _held) Send(key, false);
        foreach (MouseButton button in (MouseButton[])[MouseButton.Left, MouseButton.Right, MouseButton.Middle]) Push(Vector2.Zero, button, false, false);
        GetWindow().Size = new Vector2I(1920, 1080);
        ulong end = Time.GetTicksMsec() + 90_000;
        while (Time.GetTicksMsec() < end)
        {
            await Frames(10);
            BaseButton? asks = Buttons(GetTree().Root).FirstOrDefault(b => b.IsVisibleInTree() && (string)b.Name == "Unsaved"); // no text; the question whether to go without a save lies over all else
            if (main.Loads && asks == null) continue;
            if (main.ScreenName == "HomeScreen" && main.Running == null) { Say("is at home"); return; } // no text
            BaseButton? leave = asks ?? Buttons(GetTree().Root).FirstOrDefault(b => b.IsVisibleInTree() && !b.Disabled && (b.Name.ToString().StartsWith("Leave") || (b as Button)?.Text is { } text && (text.Contains("LEAVE", StringComparison.OrdinalIgnoreCase) || text.Equals("Menu", StringComparison.OrdinalIgnoreCase) || text.Equals("Main menu", StringComparison.OrdinalIgnoreCase) || text.Equals("Skip", StringComparison.OrdinalIgnoreCase))));
            if (leave != null && (main.ScreenName != "HomeScreen")) Click(leave.GetGlobalRect().GetCenter(), MouseButton.Left, $"home {main.ScreenName} '{(leave as Button)?.Text}'", false); // no text
            else { Say($"home from {main.ScreenName}, paused {main.Running?.Paused}, photo {main.Photo != null}, won by {main.Running?.Now.Winner}, frozen {main.Running?.Frozen}"); Tap(Key.Escape, false, false, false); } // no text
        }
        Say($"FAIL no way home from {main.ScreenName}, paused {main.Running?.Paused}, photo {main.Photo != null}, won by {main.Running?.Now.Winner}, battle {main.Running != null}, keys {string.Join(", ", Buttons(GetTree().Root).Where(b => b.IsVisibleInTree()).Select(b => (b as Button)?.Text).Take(12))}"); // no text
    }
}
