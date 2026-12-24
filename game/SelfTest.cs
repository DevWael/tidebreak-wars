using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: uses the mouse and keys like a player and checks that the game reacts.</summary>
public partial class SelfTest(Main main) : Node
{
    private int _failed;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { _failed++; GD.Print("FAIL " + problem); }
        GD.Print(_failed == 0 ? "SELFTEST PASS" : $"SELFTEST FAIL {_failed}");
        GetTree().Quit(_failed);
    }

    private async Task Run()
    {
        await Frames(5);
        main.ShowStart();
        await Frames(3);
        Check("menu is open", main.HasScreen);
        await Click(FindButton(main, "Start: Easy")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        await Frames(10);
        Check("menu closes and the match starts", !main.HasScreen && battle.Now.Count == 42);

        await Tap(Key.Key1);
        Check("1 selects all tanks", battle.Selected.Count == 10 && battle.Selected.All(i => battle.Now.Kind[i] == Mover.Tank));
        await Tap(Key.Key3);
        Check("3 selects all ships", battle.Selected.Count == 5);
        await Tap(Key.Key4);
        Check("4 selects everything", battle.Selected.Count == 21);

        // Drag a box around the whole base.
        battle.LookAt(new Vector2(100, 90));
        await Frames(4);
        Vector2 from = battle.Camera.UnprojectPosition(new Vector3(40, 7, 30)), to = battle.Camera.UnprojectPosition(new Vector3(165, 7, 150));
        from = from.Clamp(new Vector2(10, 180), new Vector2(1500, 780));
        to = to.Clamp(new Vector2(10, 180), new Vector2(1250, 780));
        await Drag(from, to);
        Check("a dragged box selects units", battle.Selected.Count > 3, $"{battle.Selected.Count} units");

        await Tap(Key.Key1);
        int tank = battle.Selected.First();
        await Click(battle.Camera.UnprojectPosition(battle.PlaceOf(tank) + Vector3.Up * 1.5f), MouseButton.Left);
        Check("a click selects one unit", battle.Selected.Count == 1, $"{battle.Selected.Count} units");

        await Tap(Key.Key1);
        battle.LookAt(new Vector2(200, 170));
        await Frames(4);
        await Click(battle.Camera.UnprojectPosition(battle.VentPlace(1)), MouseButton.Right);
        Check("right-click gives an order", battle.OrdersGiven == 1);
        await Until(() => battle.Selected.Count(i => battle.Now.Moving[i]) > 5, 100);
        Check("the tanks set off", battle.Selected.Count(i => battle.Now.Moving[i]) > 5);
        Check("they go to the vent", battle.Selected.Any(i => battle.Now.Destination[i] >= 0 && Close(battle.Now.Destination[i], Match.VentCell[1])));

        await Tap(Key.S);
        await Until(() => battle.Selected.All(i => !battle.Now.Moving[i]), 100);
        Check("S stops them", battle.Selected.All(i => !battle.Now.Moving[i]));

        await Tap(Key.A);
        Check("A waits for a click", battle.AimingAttack);
        await Click(battle.Camera.UnprojectPosition(battle.VentPlace(1) + new Vector3(30, 0, 5)), MouseButton.Left);
        Check("A and a click give an order", battle.OrdersGiven == 3 && !battle.AimingAttack && battle.Selected.Count == 10, $"orders {battle.OrdersGiven}");
        await Tap(Key.H);
        Check("H gives an order", battle.OrdersGiven == 4);

        Hold(Key.Alt, true);
        await Frames(3);
        Check("Alt shows the tide preview", battle.ShowTide);
        Hold(Key.Alt, false);

        Rect2 map = main.Hud!.MapBox;
        await Click(map.Position + map.Size * new Vector2(0.8f, 0.8f), MouseButton.Left);
        Check("the minimap moves the view", battle.Focus.X > 300 && battle.Focus.Z > 250, battle.Focus.ToString());
        Check("a minimap click keeps the selection", battle.Selected.Count == 10);
        float zoom = battle.WantedZoom;
        await Click(new Vector2(700, 450), MouseButton.WheelUp);
        Check("the wheel zooms", battle.WantedZoom < zoom);

        await Tap(Key.Escape);
        int tick = battle.Now.Tick;
        await Frames(20);
        Check("Esc pauses", battle.Paused && main.HasScreen && battle.Now.Tick - tick <= 1);
        await Tap(Key.Escape);
        await Frames(20);
        Check("Esc resumes", !battle.Paused && !main.HasScreen && battle.Now.Tick > tick + 1);

        battle.SkipTo(int.MaxValue);
        await Until(() => main.HasScreen, 60);
        Check("the results appear", battle.Now.Winner >= 0 && FindButton(main, "Copy for Claude") != null);
        await Click(FindButton(main, "5 great")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(FindButton(main, "Copy for Claude")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the answers are copied", FindButton(main, "Copied") != null);
        await Click(FindButton(main, "Play again")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(10);
        Check("play again starts a new match", !main.HasScreen && main.GetChildren().OfType<Battle>().Any(b => b.Now.Tick < 200 && !b.IsQueuedForDeletion()));
    }

    private static bool Close(int a, int b) => Math.Abs(a % Map.Width - b % Map.Width) < 14 && Math.Abs(a / Map.Width - b / Map.Width) < 14;

    private void Check(string what, bool good, string detail = "")
    {
        if (!good) _failed++;
        GD.Print($"{(good ? "ok  " : "FAIL")} {what} {(good ? "" : detail)}");
    }

    private async Task Frames(int count) { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task Until(Func<bool> ready, int frames) { for (int i = 0; i < frames && !ready(); i++) await Frames(1); }

    private static void Hold(Key key, bool down) => Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down });

    private async Task Tap(Key key)
    {
        Hold(key, true);
        await Frames(2);
        Hold(key, false);
        await Frames(2);
    }

    // Input events use window pixels; the game works in its own 1920 x 1080 space.
    private Vector2 Window(Vector2 place) => GetViewport().GetScreenTransform() * place;

    private async Task Click(Vector2 place, MouseButton button)
    {
        place = Window(place);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = place, GlobalPosition = place });
        await Frames(1);
        Input.ParseInputEvent(new InputEventMouseButton { Position = place, GlobalPosition = place, ButtonIndex = button, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventMouseButton { Position = place, GlobalPosition = place, ButtonIndex = button, Pressed = false });
        await Frames(2);
    }

    private async Task Drag(Vector2 from, Vector2 to)
    {
        from = Window(from);
        to = Window(to);
        Input.ParseInputEvent(new InputEventMouseButton { Position = from, GlobalPosition = from, ButtonIndex = MouseButton.Left, Pressed = true });
        for (int i = 1; i <= 5; i++)
        {
            Vector2 at = from.Lerp(to, i / 5f);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = (to - from) / 5, ButtonMask = MouseButtonMask.Left });
            await Frames(1);
        }
        Input.ParseInputEvent(new InputEventMouseButton { Position = to, GlobalPosition = to, ButtonIndex = MouseButton.Left, Pressed = false });
        await Frames(2);
    }

    private static Button? FindButton(Node node, string text)
    {
        if (node is Button button && button.Text == text && !button.IsQueuedForDeletion()) return button;
        return node.GetChildren().Where(c => !c.IsQueuedForDeletion()).Select(child => FindButton(child, text)).FirstOrDefault(found => found != null);
    }
}
