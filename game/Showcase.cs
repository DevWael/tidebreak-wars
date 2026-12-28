using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: plays short scenes with real orders and saves a picture of each, panels included.
/// --showcase=FOLDER, with --only=NAME,NAME for some of them and --bare without the landscape, which is much quicker.
/// </summary>
public partial class Showcase(Main main, string folder) : Node
{
    private Map Map => _battle.Map;
    private Battle _battle = null!;
    private readonly string[]? _only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--only="))?[7..].Split(',');

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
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
        await Scene("queue", 60, Spot(170, 150), 230, async () =>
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
        await Scene("late", 2650, Spot(170, 170), 230, async () =>
        {
            _battle.SelectAll(null);
            Order(OrderKind.AttackMove, 224, 200);
            Hold(Key.Shift, true);
            await Mouse(1100, 700);
        });
        await Scene("alerts", 1720, Spot(150, 150), 205, async () =>
        {
            Pick(Mover.Land);
            await Keys(Key.Key1, true);
            _battle.Give(OrderKind.SetStance, (int)Stance.HoldGround, -1);
            Pick(Mover.Hover);
            await Keys(Key.Key2, true);
            Pick(Mover.Ship);
            await Keys(Key.Key3, true);
            _battle.Alerts.Add(AlertKind.Arrived, Spot3(110, 90), 1, 0);
            _battle.Alerts.Add(AlertKind.VentLost, _battle.VentPlace(2), vent: 2);
            for (int n = 0; n < 3; n++) _battle.Alerts.Add(AlertKind.Lost, Spot3(230, 200), type: 0);
            _battle.Alerts.Add(AlertKind.Drowned, Spot3(90, 200), type: 0);
            for (int n = 0; n < 4; n++) _battle.Alerts.Add(AlertKind.Attacked, new Vector3(320, 0, 260), n, n % 2);
            await Mouse(200, 300);
        });
        await Scene("close", 1150, Spot(224, 200), 58, async () => { _battle.SelectAll(null); await Mouse(1100, 700); });
        await Scene("one", 1150, Spot(224, 170), 130, async () =>
        {
            int tank = Enumerable.Range(0, _battle.Now.Count).First(i => _battle.Now.Alive[i] && _battle.Now.Team[i] == Sides.Own && _battle.Now.Kind[i] == Mover.Hover);
            _battle.SelectOnly(tank);
            await Frames(2);
            await Mouse(main.Hud!.Part<SelectionPanel>().Buttons[Act.Retreat].GetCenter().X, main.Hud!.Part<SelectionPanel>().Buttons[Act.Retreat].GetCenter().Y);
            await Frames(2);
        });
        await Scene("bases", 20, Spot(150, 125), 150, async () =>
        {
            Make("fusion-plant");
            await Frames(4);
            _battle.SkipTo(330);
            await Frames(4);
            _battle.StartPlacing(Type("fusion-plant"));
            Vector2 at = _battle.Camera.UnprojectPosition(_battle.GroundOf(Map.CellAt((int)(Spot(184, 138).X * 1000), (int)(Spot(184, 138).Y * 1000)))); // the flats beside the plateau
            await Mouse(at.X, at.Y);
            await Frames(4);
        }, bases: true);
        await Scene("hangar", 20, Spot(105, 100), 150, async () =>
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
        await Strike();
        await Scene("idle", 1400, Spot(200, 170), 205, async () => await Mouse(1100, 700));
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

    /// <summary>
    /// One strike from the order to the last trace of it, some seconds after the order. --only=strike, with --weapon=ID for
    /// another one than the missile, --ages=2.6,16 for other moments, --zoom=N, --source to look at the weapon all the time, and --tick=N for the tick of the order.
    /// </summary>
    private async Task Strike()
    {
        if (_only != null && !_only.Contains("strike")) return;
        string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        string weapon = Option("weapon") ?? "missile-silo";
        Power power = Power.All.First(p => p.Id == weapon);
        (float Age, float Zoom, bool AtSource)[] views = [(2.6f, 90, true), (9, 260, false), (15.2f, 260, false), (15.6f, 260, false), (16.5f, 260, false), (18.5f, 260, false), (22, 280, false), (30, 300, false), (50, 190, false)];
        float warning = power.Warning / (float)Tide.TicksPerSecond, lasts = power.Lasts / (float)Tide.TicksPerSecond;
        if (!power.Nuclear) views = [(3, 80, true), (warning - 4, 260, false), (warning - 0.5f, 200, false), .. new[] { 0.12f, 0.3f, 0.5f, 0.75f, 1f }.Select(part => (warning + lasts * part, 200f, false)), (warning + lasts + 4, 220, false)];
        if (Option("ages") is { } ages) views = [.. ages.Split(',').Select(a => a.ToFloat()).Select(a => (a, a < 4 ? 80f : 200f, a < 4))];
        if (Option("zoom") is { } zoomed) views = [.. views.Select(v => (v.Age, zoomed.ToFloat(), v.AtSource))];
        if (OS.GetCmdlineUserArgs().Contains("--source")) views = [.. views.Select(v => (v.Age, v.Zoom, true))];
        await Scene("strike", 20, Vector2.Zero, 200, async () =>
        {
            Match match = _battle.Match;
            Map map = match.World.Map;
            int source = -1;
            // Both bases stand there from the start, and nobody plays the other side: the computer would hunt the weapon.
            foreach ((byte player, string id) in new (byte, string)[] { (1, "war-hangar"), (1, "fusion-plant"), (1, "radar-uplink"), (1, "fusion-plant"), (1, "sentinel-turret"), (0, "war-hangar"), (0, "fusion-plant"), (0, "fusion-plant"), (0, weapon) })
                for (int ring = 10, placed = -1; ring < 60 && placed < 0; ring++)
                    for (int turn = 0; turn < 24 && placed < 0; turn++)
                    {
                        int cell = map.Home(player, Mover.Land) + (int)(ring * Mathf.Cos(turn * Mathf.Tau / 24)) + (int)(ring * Mathf.Sin(turn * Mathf.Tau / 24)) * Map.Width;
                        if (match.World.CanPlace(Type(id), cell)) source = placed = match.World.Add(Type(id), player, cell);
                    }
            // A wave is at its best at Flood.
            int start = Option("tick")?.ToInt() ?? (power.Works == Works.Wave ? Tide.Cycle + Tide.FloodAt + 200 : Power.FirstCharge + 100);
            _battle.SkipTo(start);
            int from = match.World.CellOf(source), to = map.Home(1, Mover.Land), side = Map.CellAt(Map.CentreX(to) - 60_000, Map.CentreY(to) + 25_000);
            match.Give(new Command(0, OrderKind.Strike, power.Aim == Aim.Way ? side : to, -1, power.Aim == Aim.Places ? [to, to - 24, side] : [], CellEnd: power.Aim == Aim.Way ? to : side, Type: Type(weapon)));
            foreach ((float age, float zoom, bool atSource) in views)
            {
                _battle.SkipTo(start + 1 + (int)(age * Tide.TicksPerSecond) - 4);
                // From the rules: without fog the snapshot is only read with the next picture.
                Vector3 place = match.Strikes.Count > 0 && power.Works is Works.Wave or Works.Storm or Works.Beam or Works.Shells ? new Vector3(match.Strikes[0].X / 1000f, 0, match.Strikes[0].Y / 1000f) : Spot3Of(to);
                if (atSource) place = Spot3Of(from);
                _battle.LookFrom(new Vector2(place.X, place.Z), zoom, 0);
                GetViewport().Disable3D = true;
                await Frames(OS.GetCmdlineUserArgs().Contains("--source") ? 25 : 3); // doors take their time
                GetViewport().Disable3D = false;
                await Frames(2);
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/strike-{age:00.0}.png");
            }
        }, bases: true, open: true, quiet: true, country: power.Country, last: false);
    }

    private Vector3 Spot3Of(int cell) => new(Map.CentreX(cell) / 1000f, 0, Map.CentreY(cell) / 1000f);

    private async Task Scene(string name, int tick, Vector2 place, float zoom, Func<Task> act, bool bases = false, bool open = false, bool quiet = false, string country = "", bool last = true)
    {
        if (_only != null && !_only.Contains(name)) return;
        _battle = main.StartMatch((bases ? MatchSetup.Bases(2, red: quiet ? null : BotLevel.Easy) : MatchSetup.Duel(2, red: BotLevel.Easy)).With(country == "" ? "egypt" : country, country == "germany" ? "egypt" : "germany"), open);
        if (OS.GetCmdlineUserArgs().Contains("--bare")) foreach (Terrain terrain in _battle.GetChildren().OfType<Terrain>()) terrain.Visible = false;
        _battle.SkipTo(tick);
        _battle.LookFrom(place, zoom, 0);
        await Frames(1);
        GetViewport().Disable3D = true; // the world is only drawn for the picture itself
        await Frames(2);
        await act();
        if (!last) return;
        ulong until = Time.GetTicksMsec() + 400; // the ways are worked out beside the drawing
        do await Frames(3); while (Time.GetTicksMsec() < until);
        GetViewport().Disable3D = false;
        await Frames(3);
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        Hold(Key.Shift, false);
        await Frames(1);
    }

    // The scenes were made for a base at (101, 91) with the enemy in the south-east. On Wadden Sea he sits in the north-east.
    private static readonly int[] _home = MapFile.Plan(Map.WaddenSea).Starts[0].Land; // mm
    private static Vector2 Spot(float x, float z) => new(_home[0] / 2000 * 2 + x - 100, _home[1] / 2000 * 2 - z + 92);
    private static Vector3 Spot3(float x, float z) => new(Spot(x, z).X, 0, Spot(x, z).Y);

    private int Type(string id) => _battle.Match.World.Types.Find(id);
    private void Make(string id) => _battle.Build(Type(id));
    /// <summary>A building that is simply there. Only for pictures: a match that did this could not be played again.</summary>
    private int Put(string id, int x, int y) { _battle.SkipTo(0); return _battle.Match.World.Add(Type(id), 0, Map.CellAt((int)(Spot(x * 2 + 1, y * 2 + 1).X * 1000), (int)(Spot(x * 2 + 1, y * 2 + 1).Y * 1000))); }
    private void Pick(Mover kind) => _battle.SelectAll(kind);
    private void Order(OrderKind kind, float x, float z, bool queue = false) => _battle.Give(kind, x < 0 ? -1 : Map.CellAt((int)(Spot(x, z).X * 1000), (int)(Spot(x, z).Y * 1000)), -1, queue);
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
