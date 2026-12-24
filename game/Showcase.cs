using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: plays short scenes with real orders and saves a picture of each, panels included.
/// --showcase=FOLDER, with --only=NAME,NAME for some of them and --bare without the landscape, which is much quicker.
/// </summary>
public partial class Showcase(Main main, string folder) : Node
{
    private Battle _battle = null!;
    private readonly string[]? _only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--only="))?[7..].Split(',');

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        GetTree().Quit();
    }

    private async Task Run()
    {
        if (_only == null || _only.Contains("signs")) SaveSigns();
        if (_only == null || _only.Contains("menu"))
        {
            main.ShowStart();
            await Frames(4);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/menu.png");
        }
        await Scene("queue", 60, new Vector2(170, 150), 230, async () =>
        {
            Pick(Mover.Land);
            Order(OrderKind.Move, 150, 215);
            Order(OrderKind.AttackMove, 224, 200, true);
            Tap(Key.V);
            Order(OrderKind.ForceFire, 262, 180, true);
            Order(OrderKind.Retreat, -1, -1, true);
            Hold(Key.Shift, true);
            await Mouse(1250, 620);
        });
        await Scene("late", 2650, new Vector2(170, 170), 230, async () =>
        {
            _battle.SelectAll(null);
            Order(OrderKind.AttackMove, 224, 200);
            Hold(Key.Shift, true);
            await Mouse(1100, 700);
        });
        await Scene("alerts", 1720, new Vector2(150, 150), 205, async () =>
        {
            Pick(Mover.Land);
            await Keys(Key.Key1, true);
            _battle.Give(OrderKind.SetStance, (int)Stance.HoldGround, -1);
            Pick(Mover.Hover);
            await Keys(Key.Key2, true);
            Pick(Mover.Ship);
            await Keys(Key.Key3, true);
            _battle.Alerts.Add(AlertKind.Arrived, new Vector3(110, 7, 90), 1, 0);
            _battle.Alerts.Add(AlertKind.VentLost, _battle.VentPlace(2), vent: 2);
            for (int n = 0; n < 3; n++) _battle.Alerts.Add(AlertKind.Lost, new Vector3(230, 0, 200), type: 0);
            _battle.Alerts.Add(AlertKind.Drowned, new Vector3(90, 0, 200), type: 0);
            for (int n = 0; n < 4; n++) _battle.Alerts.Add(AlertKind.Attacked, new Vector3(320, 0, 260), n, n % 2);
            await Mouse(200, 300);
        });
        await Scene("close", 1150, new Vector2(224, 200), 58, async () => { _battle.SelectAll(null); await Mouse(1100, 700); });
        await Scene("one", 1150, new Vector2(224, 170), 130, async () =>
        {
            int tank = Enumerable.Range(0, _battle.Now.Count).First(i => _battle.Now.Alive[i] && _battle.Now.Team[i] == Battle.Player && _battle.Now.Kind[i] == Mover.Hover);
            _battle.SelectOnly(tank);
            await Frames(2);
            await Mouse(main.Hud!.Part<SelectionPanel>().Buttons[Act.Retreat].GetCenter().X, main.Hud!.Part<SelectionPanel>().Buttons[Act.Retreat].GetCenter().Y);
            await Frames(2);
        });
        await Scene("bases", 20, new Vector2(150, 125), 150, async () =>
        {
            Make("fusion-plant");
            await Frames(4);
            _battle.SkipTo(330);
            await Frames(4);
            _battle.StartPlacing(Type("fusion-plant"));
            Vector2 at = _battle.Camera.UnprojectPosition(_battle.GroundOf(69 * Map.Width + 92)); // the flats beside the plateau
            await Mouse(at.X, at.Y);
            await Frames(4);
        }, bases: true);
        await Scene("hangar", 20, new Vector2(105, 100), 150, async () =>
        {
            int hangar = Put("war-hangar", 62, 60), plant = Put("fusion-plant", 40, 62);
            await Frames(4);
            _battle.SelectOnly(hangar);
            await Frames(2);
            _battle.Build(Type("skiff-lancer"), 5);
            Make("fusion-plant");
            for (int n = 0; n < 60; n++) await Frames(2);
            Rect2 picture = main.Hud!.Part<BuildMenu>().Pictures.GetValueOrDefault(Type("skiff-lancer"));
            await Mouse(picture.GetCenter().X, picture.GetCenter().Y);
        }, bases: true);
        await Scene("idle", 1400, new Vector2(200, 170), 205, async () => await Mouse(1100, 700));
    }

    /// <summary>All mouse pointers and all small pictures on one sheet. The pointer itself never shows in a picture of the screen.</summary>
    private void SaveSigns()
    {
        const int side = 96;
        Image[] pictures = [.. Enum.GetValues<Cursors.Shape>().Select(s => Icons.Drawn(Cursors.Drawing(s, false), 80)), Icons.Drawn(Cursors.Drawing(Cursors.Shape.Move, true), 80), .. Icons.Names.Select(n => Icons.Drawn(Icons.Shape(n), 64))];
        Image sheet = Image.CreateEmpty(side * 10, side * (pictures.Length / 10 + 1), false, Image.Format.Rgba8);
        sheet.Fill(new Color("7f9a86"));
        for (int n = 0; n < pictures.Length; n++) sheet.BlendRect(pictures[n], new Rect2I(Vector2I.Zero, pictures[n].GetSize()), new Vector2I(n % 10 * side + 8, n / 10 * side + 8));
        sheet.SavePng($"{folder}/signs.png");
    }

    private async Task Scene(string name, int tick, Vector2 place, float zoom, Func<Task> act, bool bases = false)
    {
        if (_only != null && !_only.Contains(name)) return;
        _battle = main.StartMatch((bases ? MatchSetup.Bases(2, red: BotLevel.Easy) : MatchSetup.Duel(2, red: BotLevel.Easy)).With("egypt", "germany"));
        if (OS.GetCmdlineUserArgs().Contains("--bare")) foreach (Terrain terrain in _battle.GetChildren().OfType<Terrain>()) terrain.Visible = false;
        _battle.SkipTo(tick);
        _battle.LookFrom(place, zoom, 0);
        await Frames(1);
        GetViewport().Disable3D = true; // the world is only drawn for the picture itself
        await Frames(2);
        await act();
        ulong until = Time.GetTicksMsec() + 400; // the ways are worked out beside the drawing
        do await Frames(3); while (Time.GetTicksMsec() < until);
        GetViewport().Disable3D = false;
        await Frames(3);
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        Hold(Key.Shift, false);
        await Frames(1);
    }

    private int Type(string id) => _battle.Match.World.Types.Find(id);
    private void Make(string id) => _battle.Build(Type(id));
    /// <summary>A building that is simply there. Only for pictures: a match that did this could not be played again.</summary>
    private int Put(string id, int x, int y) { _battle.SkipTo(0); return _battle.Match.World.Add(Type(id), 0, y * Map.Width + x); }
    private void Pick(Mover kind) => _battle.SelectAll(kind);
    private void Order(OrderKind kind, float x, float z, bool queue = false) => _battle.Give(kind, x < 0 ? -1 : Map.CellAt((int)(x * 1000), (int)(z * 1000)), -1, queue);
    private async Task Frames(int count) { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private static void Hold(Key key, bool down) => Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down });

    private static void Tap(Key key) => Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, ShiftPressed = true });

    private async Task Keys(Key key, bool ctrl)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, CtrlPressed = ctrl });
        await Frames(1);
    }

    private async Task Mouse(float x, float y)
    {
        Vector2 at = GetViewport().GetScreenTransform() * new Vector2(x, y);
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Frames(2);
    }
}
