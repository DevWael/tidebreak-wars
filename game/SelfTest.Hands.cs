using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Hands that click wildly: a player who does random but possible things with mouse, keys and controller, in all menus and
// in real matches. Nothing may be printed as an error, no screen may be without a way out, and no text may leave its place.
//   PARTS=hands tools/selftest.sh 960x540                        a short round, as in tools/test_all.sh
//   ... -- --selftest --only=hands --hands=17 --seconds=600       another one, and longer. The same number does the same things
public partial class SelfTest
{
    private readonly List<string> _did = [];
    private Random _hand = new(1);
    private int _round;

    private void Did(string what) { _did.Add($"{Time.GetTicksMsec() / 1000.0:F1} {what}"); if (_did.Count > 14) _did.RemoveAt(0); }

    private async Task CheckHands()
    {
        string? Said(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        int number = int.Parse(Said("hands") ?? "1"), seconds = int.Parse(Said("seconds") ?? "60");
        (_hand, _round) = (new Random(number), number);
        SampleRecord.Use();
        SampleSaves.Use(0);
        ulong end = Time.GetTicksMsec() + (ulong)seconds * 1000;
        int seen = _errors.Seen.Length, steps = 0, lost = 0, cut = 0, matches = 0;
        HashSet<string> screens = [], told = [];
        Battle? last = null;
        // Drawing takes nearly all of the time on a computer without a graphics card, so only a few frames are drawn. That needs --fixed-fps.
        bool blind = OS.GetCmdlineArgs().Contains("--fixed-fps");
        while (Time.GetTicksMsec() < end && lost < 5)
        {
            if (blind) { RenderingServer.RenderLoopEnabled = steps % 30 == 0; if (steps % 30 == 0) await Frames(3); RenderingServer.RenderLoopEnabled = false; }
            // Nearly half of the time in a match, on another map each time.
            await Settle();
            Battle? battle = Running();
            if (battle != null && battle != last) { last = battle; matches++; HideWorld(battle); }
            if (battle == null && _hand.Next(25) == 0)
            {
                Did("a new match");
                main.StartMatch(SomeMatch());
                await Settle();
                continue;
            }
            screens.Add(main.HasScreen ? main.ScreenName : "the match");
            try { if (main.HasScreen) await InMenu(); else if (battle != null) await InMatch(battle); else await Tap(Key.Escape); }
            catch (Exception problem) { Check("the hands themselves stumble", false, $"{problem}\n       after {string.Join(" | ", _did)}"); return; }
            steps++;
            if (Said("trace") != null) GD.Print($"       {_did.LastOrDefault()}");
            if (_errors.Seen.Length > seen)
            {
                foreach (string error in _errors.Seen.Skip(seen).Distinct().Where(told.Add)) GD.Print($"     ERROR {error}\n       on {main.ScreenName} after {string.Join(" | ", _did)}");
                seen = _errors.Seen.Length;
            }
            if (steps % 9 == 0 && main.HasScreen && !Inside() && told.Add("cut " + main.ScreenName)) { cut++; GD.Print($"     CUT on {main.ScreenName}, size {Video.Get(Setting.InterfaceSize)}, {Language.Now.Id}, after {string.Join(" | ", _did)}"); }
            if (steps % 60 == 0 && !await GetsOut()) { lost++; GD.Print($"     NO WAY OUT of {main.ScreenName} after {string.Join(" | ", _did)}"); main.ShowHome(); await Frames(3); }
        }
        RenderingServer.RenderLoopEnabled = true;
        Video.Set(Setting.InterfaceSize, 2);
        Check($"wild hands, round {number}: {steps} things done in {matches} matches and on {screens.Count} screens, and there was always a way out", lost == 0 && steps > 30, string.Join(" ", screens));
        Check("no text left its place meanwhile", cut == 0);
    }

    private Battle? Running() => main.GetChildren().OfType<Battle>().FirstOrDefault(b => !b.IsQueuedForDeletion());

    /// <summary>Waits while a match is being made.</summary>
    private async Task Settle()
    {
        await Frames(1);
        await Until(() => !Find<LoadingScreen>(main).Any() && (main.HasScreen || Running() != null), 3000);
    }

    private MatchSetup SomeMatch()
    {
        MapPlan map = MatchChoice.Open[_round % MatchChoice.Open.Length]; // one map for each round: the first match on a map takes the longest
        int kind = _hand.Next(6);
        string Land() => Country.All[_hand.Next(Country.All.Count)].Id;
        MatchSetup match = kind == 0 ? MatchSetup.Survive((ulong)_hand.Next(), map.Title, (BotLevel)_hand.Next(4))
            : MatchSetup.Teams((ulong)_hand.Next(), map.Title, ((string[])["1v1", "1v1v1", "2v2", "1v3"])[_hand.Next(4)], (BotLevel)_hand.Next(4), person: true);
        return match with { Players = [.. match.Players.Select(p => p with { Country = Land() })], Landmarks = _hand.Next(2) == 0, Boons = _hand.Next(2) == 0, UnlimitedMoney = _hand.Next(2) == 0, Harbour = kind == 1,
            Weather = (WeatherChoice)_hand.Next(3), Hour = (DayChoice)_hand.Next(4), Sea = (SeaSpeed)_hand.Next(5), StartMoney = 20_000 };
    }

    /// <summary>Esc and the keys that go back lead to the first screen or into the match, wherever one is.</summary>
    private async Task<bool> GetsOut()
    {
        for (int n = 0; n < 12; n++)
        {
            await Settle();
            if (!main.HasScreen || Find<HomeScreen>(main).Any()) return true;
            await Tap(Key.Escape);
            await Frames(2);
            if (n < 6) continue;
            // Results have no Esc, but a key.
            if (Find<Button>(main).FirstOrDefault(b => b.IsVisibleInTree() && !b.Disabled && b.Text is "Back" or "Main menu" or "Leave" or "Home" or "Done" or "Cancel") is { } way) await Click(way.GetGlobalRect().GetCenter(), MouseButton.Left);
        }
        return !main.HasScreen || Find<HomeScreen>(main).Any() || Find<Button>(main).Any(b => b.IsVisibleInTree() && !b.Disabled);
    }

    private async Task InMenu()
    {
        Rect2 view = GetViewport().GetVisibleRect();
        switch (_hand.Next(12))
        {
            case 0: Did("Esc"); await Tap(Key.Escape); return;
            case 1:
                Key[] keys = [Key.Tab, Key.Enter, Key.Up, Key.Down, Key.Left, Key.Right, Key.Space, Key.A, Key.F5, Key.F9, Key.Delete, Key.End];
                Key key = keys[_hand.Next(keys.Length)];
                Did($"key {key}");
                await Tap(key);
                return;
            case 2:
                if (Find<Godot.Range>(main).Where(r => r is Slider && r.IsVisibleInTree()).ToArray() is not { Length: > 0 } sliders) goto default;
                Godot.Range slider = sliders[_hand.Next(sliders.Length)];
                Rect2 bar = slider.GetGlobalRect();
                Did($"slider {slider.Name}");
                await Drag(bar.GetCenter(), bar.Position + new Vector2(bar.Size.X * _hand.NextSingle(), bar.Size.Y / 2), MouseButton.Left);
                return;
            case 3:
                JoyButton[] pad = [JoyButton.A, JoyButton.B, JoyButton.X, JoyButton.Y, JoyButton.DpadDown, JoyButton.DpadUp, JoyButton.DpadLeft, JoyButton.DpadRight, JoyButton.LeftShoulder, JoyButton.RightShoulder, JoyButton.Start, JoyButton.Back];
                JoyButton button = pad[_hand.Next(pad.Length)];
                if (button == JoyButton.A && Find<HomeScreen>(main).Any()) return; // it could stand on QUIT
                Did($"controller {button}");
                PadButton(button, true); await Frames(2); PadButton(button, false); await Frames(2);
                return;
            case 4:
                Did("wheel");
                Vector2 at = Window(new Vector2(_hand.Next((int)view.Size.X), _hand.Next((int)view.Size.Y)));
                Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                MouseButton wheel = _hand.Next(2) == 0 ? MouseButton.WheelDown : MouseButton.WheelUp;
                for (int n = 0; n < 3; n++) { Button(at, wheel, true); Button(at, wheel, false); await Frames(1); }
                return;
            default:
                Button[] all = [.. Find<Button>(main).Where(b => b.IsVisibleInTree() && !b.Disabled && b.Text != T("QUIT") && view.HasPoint(b.GetGlobalRect().GetCenter()) && b.Text != T("Speed test") && b.Text != T("Find the best for me"))];
                if (all.Length == 0) { await Tap(Key.Escape); return; }
                Button one = all[_hand.Next(all.Length)];
                Did($"button '{(one.Text == "" ? one.Name : one.Text)}' on {main.ScreenName}");
                await Click(one.GetGlobalRect().GetCenter(), MouseButton.Left);
                if (_hand.Next(8) == 0 && IsInstanceValid(one) && one.IsVisibleInTree()) await Click(one.GetGlobalRect().GetCenter(), MouseButton.Left, twice: true);
                return;
        }
    }

    private async Task InMatch(Battle battle)
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        Vector2 Anywhere() => new(_hand.Next((int)size.X), _hand.Next((int)size.Y));
        bool ctrl = _hand.Next(8) == 0, alt = _hand.Next(8) == 0, shift = _hand.Next(6) == 0;
        switch (_hand.Next(14))
        {
            case 0: Did("Esc"); await Tap(Key.Escape); return;
            case 1 or 2 or 3:
                Act[] acts = [.. Enum.GetValues<Act>().Where(a => a is not Act.Picture)];
                Act act = acts[_hand.Next(acts.Length)];
                Combo keys = Keys.Get(act, _hand.Next(4) == 0 ? 1 : 0);
                if (keys.Code == Key.None) return;
                Did($"key {act}");
                await Tap(keys.Code, keys.Ctrl, keys.Alt, keys.Shift);
                return;
            case 4:
                Did("a number");
                await Tap(Key.Key0 + _hand.Next(10), ctrl, alt, shift);
                return;
            case 5:
                Did("a box");
                await Drag(Anywhere(), Anywhere(), _hand.Next(4) == 0 ? MouseButton.Right : MouseButton.Left);
                return;
            case 6 or 7:
                Did("right click");
                await Click(Anywhere(), MouseButton.Right, ctrl, alt, shift);
                return;
            case 8:
                Did("left click");
                await Click(Anywhere(), MouseButton.Left, ctrl, alt, shift, _hand.Next(5) == 0);
                return;
            case 9:
                Did("wheel in the match");
                Vector2 at = Window(Anywhere());
                Button(at, _hand.Next(2) == 0 ? MouseButton.WheelDown : MouseButton.WheelUp, true);
                await Frames(1);
                return;
            case 10:
                JoyButton button = (JoyButton)_hand.Next(15);
                Did($"controller {button} in the match");
                PadAxis((JoyAxis)_hand.Next(6), _hand.NextSingle() * 2 - 1);
                PadButton(button, true); await Frames(_hand.Next(1, 20)); PadButton(button, false);
                for (int axis = 0; axis < 6; axis++) PadAxis((JoyAxis)axis, 0);
                await Frames(2);
                return;
            case 11:
                Did("look elsewhere");
                World world = battle.Match.World;
                int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == Battle.Player)];
                if (own.Length > 0) battle.LookAt(Flat(battle.PlaceOf(own[_hand.Next(own.Length)])));
                await Frames(2);
                return;
            default:
                Button[] all = [.. Find<Button>(main).Where(b => b.IsVisibleInTree() && !b.Disabled)];
                if (all.Length == 0) return;
                Button one = all[_hand.Next(all.Length)];
                Did($"button '{(one.Text == "" ? one.Name : one.Text)}' in the match");
                await Click(one.GetGlobalRect().GetCenter(), _hand.Next(5) == 0 ? MouseButton.Right : MouseButton.Left, ctrl, alt, shift);
                return;
        }
    }
}
