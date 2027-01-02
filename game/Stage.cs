using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: puts chosen units on the map, lets them fight and saves pictures of it, for looking at units and
/// weapons. --stage=FOLDER --units="TYPE,PLAYER,X,Z[,COUNT[,HEALTH%[,LEVEL[,FACE]]]];..." --at="SECONDS,X,Z,ZOOM,NAME[,TURN];..."
/// The clock starts when they are set up; --tide=SECONDS is the time of the match at which that is. Both sides attack
/// each other, unless --calm is given. --fog hides what player 0 does not see. --mines="PLAYER,X,Z,X2,Z2[,sea];..." lays lines of mines. --panels shows the screen as in a match, with the units of the player selected.
/// For the pictures of the menus a view can end with ,STEEP,FOV (in degrees): then ZOOM is the distance in m, and the camera
/// may stand low. One more, ,SETTING, takes the picture with every value of that graphics setting. --level=M holds the sea at a height,
/// --walls="PLAYER,X,Z,X,Z;..." builds lines of wall near the bases before the clock starts, --break="X,Z;..." and --go="X,Z;..." let the units of
/// player 0 shoot at walls or drive somewhere. --drag=X,Z,X,Z holds such a line with the mouse, and --home=yes says where the bases are, and with --places where these are. --mission=ID puts them into a mission, and --moved=TYPE,X,Z,FACE puts somebody of it elsewhere.
/// With --play a sharp battle is played up to --tide with its trick.
/// --aim=M is the height the camera looks at, --aim=+M that above the ground there. --aims="NAME:+M;..." gives single views another one. @isle for X is the walking island of --isle, and TURN counts from where it looks. @NUMBER for X follows that unit of --units, and then all heights count from where it is. --stand: nobody gets an order to attack, but who sees an enemy shoots. --countries=ID,ID gives both sides a country and its coat, and --map=NAME then their map. --sun=UP,ROUND,COLOUR,STRENGTH,TOP,HORIZON gives another hour of the day.
/// </summary>
public partial class Stage(Main main, string folder) : Node
{
    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        if (_eye != null) System.Environment.Exit(0); // it only takes a picture, so nothing has to be put away
        Beside.Quit(GetTree());
    }

    private async Task Run()
    {
        string[] countries = Option("countries", "").Split(',');
        // Who stands for a country wears its coat, as in the matches that people play. The pictures of the menus must be the same each time.
        Battle battle = Main.WantedMission(BotLevel.Medium, null) is { } mission ? main.StartMatch(mission, open: true) : countries.Length == 2 ? main.StartMatch(MatchSetup.Bases(3, null, BotLevel.Easy).With(countries[0], countries[1]) is var pair && Option("map", "") is { Length: > 0 } map ? pair with { Map = map } : pair, open: true)
            : Option("at", "").Split(';')[0].Split(',').Length > 7 && !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--isle")) ? main.StartMatch(MatchSetup.Bases(3), open: true) : main.StartMatch(BotLevel.Easy, open: !OS.GetCmdlineUserArgs().Contains("--fog"), bases: !OS.GetCmdlineUserArgs().Contains("--vents"));
        World world = battle.Match.World;
        int start = (int)(Option("tide", "0").ToFloat() * Tide.TicksPerSecond);
        if (OS.GetCmdlineUserArgs().Contains("--play") && battle.Mission?.IsSharp == true) battle.Pilot = new SharpPilot(battle.Match, SharpWay.Trick).Think;
        battle.SkipTo(start);
        if (Option("strip", "") is { Length: > 0 } strip) { await Strip(battle, strip); return; } // see Stage.Strips.cs
        if (Option("cranes", "") is { Length: > 0 } holder) foreach (Landmark crane in battle.Match.Landmarks.Where(l => l.Bridge >= 0)) battle.Match.HandTo(crane, holder.ToInt()); // --cranes=PLAYER
        var units = new List<int>();
        foreach (string[] wanted in Option("units", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Split(',')))
            for (int n = 0, count = wanted.Length > 4 ? wanted[4].ToInt() : 1; n < count; n++)
            {
                int type = world.Types.Find(wanted[0]);
                int unit = world.Add(type, (byte)wanted[1].ToInt(), world.Map.CellAt((int)(wanted[2].ToFloat() * 1000), (int)(wanted[3].ToFloat() * 1000)));
                if (wanted.Length > 5) world.Health[unit] = world.TypeOf(unit).Health * wanted[5].ToInt();
                if (wanted.Length > 6) world.Rank[unit] = wanted[6].ToInt();
                if (wanted.Length > 7 && Vector2.FromAngle(Mathf.DegToRad(wanted[7].ToFloat())) is var face) (world.FaceX[unit], world.FaceY[unit]) = ((int)(face.X * 1000), (int)(face.Y * 1000));
                world.Charge(unit);
                units.Add(unit);
            }
        if (Option("parts", "") is { Length: > 0 } parts) foreach (string[] part in parts.Split(';').Select(p => p.Split(','))) _parts.Add((start + (int)(part[0].ToFloat() * Tide.TicksPerSecond), part[1].ToInt()));
        // --grown=PERCENT: how far the giants in the docks are.
        foreach (int dock in units.Where(i => world.TypeOf(i).Role == Role.GiantDock))
        {
            UnitType giant = world.Types.All.First(t => t.IsGiant && t.MadeBy.Contains(world.Type[dock]));
            (battle.Match.Players[world.Player[dock]].Money, long work) = (90_000, giant.BuildTicks * (long)Option("grown", "50").ToInt());
            battle.Match.Players[world.Player[dock]].Queue.Insert(0, new Job(giant.Index, world.IdOf(dock)) { Work = (int)work, Paid = giant.Cost });
        }
        // --upgrades="PLAYER,ID,ID;..." gives a player these upgrades.
        foreach (string[] has in Option("upgrades", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Split(',')))
            foreach (Upgrade upgrade in world.Types.Upgrades.Where(u => has.Skip(1).Contains(u.Id))) world.Grant(has[0].ToInt(), upgrade);
        // --mines="PLAYER,X,Z,X2,Z2[,sea];..." lays a line of mines.
        foreach (string[] line in Option("mines", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(m => m.Split(',')))
        {
            int Cell(int n) => world.Map.CellAt((int)(line[n].ToFloat() * 1000), (int)(line[n + 1].ToFloat() * 1000));
            int layer = world.Add(world.Types.Find(line.Length > 5 ? "lamplighter" : "engineers"), (byte)line[0].ToInt(), Cell(1));
            foreach (int cell in MineField.Places(world.Map, line.Length > 5, Cell(1), Cell(3), false)) world.PutMine(layer, cell);
            world.Health[layer] = 1;
        }
        // --moved="TYPE,X,Z,FACE": somebody of the mission stands somewhere else.
        if (Option("moved", "").Split(',') is { Length: 4 } moved)
        {
            int who = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.TypeOf(i).Id == moved[0]);
            Vector2 look = Vector2.FromAngle(Mathf.DegToRad(moved[3].ToFloat())) * 1000;
            Giant? giant = world.TypeOf(who).IsGiant ? world.GiantOf(who) : null;
            for (int n = 0; n < giant?.FootX.Length; n++)
                foreach ((int[] all, float to, int from) in new[] { (giant.FootX, moved[1].ToFloat(), world.X[who]), (giant.FromX, moved[1].ToFloat(), world.X[who]), (giant.FootY, moved[2].ToFloat(), world.Y[who]), (giant.FromY, moved[2].ToFloat(), world.Y[who]) }) all[n] += (int)(to * 1000) - from;
            (world.X[who], world.Y[who], world.FaceX[who], world.FaceY[who]) = ((int)(moved[1].ToFloat() * 1000), (int)(moved[2].ToFloat() * 1000), (int)look.X, (int)look.Y);
        }
        if (OS.GetCmdlineUserArgs().Contains("--calm")) foreach (int unit in units) world.Give(new Command(world.Player[unit], OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(unit)]));
        else if (!OS.GetCmdlineUserArgs().Contains("--stand"))
            for (byte player = 0; player < 2; player++)
            {
                int[] own = [.. units.Where(i => world.Player[i] == player)], other = [.. units.Where(i => world.Player[i] != player)];
                if (own.Length == 0 || other.Length == 0) continue;
                int there = world.Map.CellAt((int)other.Average(i => world.X[i]), (int)other.Average(i => world.Y[i]));
                battle.Match.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. own.Select(world.IdOf)]));
            }
        // --parcel=X,Z,HEIGHT,TURN: a crate from the missions, for example on the back of somebody.
        if (Option("parcel", "").Split(',') is { Length: 4 } crate) { var parcel = new ParcelModel(); battle.AddChild(parcel); parcel.Show(new Transform3D(new Basis(Vector3.Up, crate[3].ToFloat()), Snapshot.OnGround(world.Map, world.Map.CellAt((int)(crate[0].ToFloat() * 1000), (int)(crate[1].ToFloat() * 1000))) + Vector3.Up * crate[2].ToFloat()), false, 0); }
        // --props=MODEL,X,Z,TURN[,SIZE[,HEIGHT]];...: things of the scenery. --tables=X,Z,PLAYER;...: a table of Station Twelve, as if somebody had just put it up. --door: the door in the rock stands open.
        foreach (string[] at in Option("props", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h => h.Split(',')))
            battle.AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{at[0]}.glb")[1], MaterialOverride = Scenery.Paint(at[0]), Position = Snapshot.OnGround(world.Map, world.Map.CellAt((int)(at[1].ToFloat() * 1000), (int)(at[2].ToFloat() * 1000))) + Vector3.Up * (at.Length > 5 ? at[5].ToFloat() : 0), Rotation = new Vector3(0, at[3].ToFloat(), 0), Scale = Vector3.One * (at.Length > 4 ? at[4].ToFloat() : 1) });
        foreach (string[] at in Option("tables", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h => h.Split(',')))
        {
            var table = new ChairModel(Snapshot.OnGround(world.Map, world.Map.CellAt((int)(at[0].ToFloat() * 1000), (int)(at[1].ToFloat() * 1000))), at[0].ToInt());
            battle.AddChild(table);
            for (int n = 0; n < 30; n++) table.Show(Sides.ColourOf(at[2].ToInt()), null, 0, 0.1f);
        }
        if (OS.GetCmdlineUserArgs().Contains("--door")) battle.OpenDoor();
        // --fallen=X,Z;X,Z: houses that have been shot down.
        foreach (string[] at in Option("fallen", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h => h.Split(',')))
            if (world.Map.HouseAt(world.Map.CellAt((int)(at[0].ToFloat() * 1000), (int)(at[1].ToFloat() * 1000))) is >= 0 and var house) world.HurtHouse(house, int.MaxValue);
        foreach (string[] line in Option("walls", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Split(',')))
        {
            int Cell(int n) => world.Map.CellAt((int)(line[n].ToFloat() * 1000), (int)(line[n + 1].ToFloat() * 1000));
            battle.Match.Players[line[0].ToInt()].Money += 5000;
            battle.Match.Give(new Command((byte)line[0].ToInt(), OrderKind.Wall, Cell(1), -1, [], CellEnd: Cell(3)));
            battle.SkipTo(world.Tick + 2);
            GD.Print($"wall {string.Join(',', line)}: {battle.Match.PlanWall(line[0].ToInt(), Cell(1), Cell(3)).Problem}, {world.Walls.Count} pieces, {world.Walls.Count(w => w.Gate)} of them gates {string.Join(' ', world.Walls.Where(w => w.Gate).Select(w => $"{w.Cell % world.Map.Width * 2},{w.Cell / world.Map.Width * 2}"))}");
        }
        // Orders for the units of player 0: shoot at walls, one place after another, or drive somewhere.
        foreach (string kind in new[] { "break", "go" })
            if (Option(kind, "") is { Length: > 0 } list)
                foreach ((int unit, int n) in units.Where(i => world.Player[i] == 0).Select((i, n) => (i, n)))
                {
                    string[] places = list.Split(';'), place = places[n % places.Length].Split(',');
                    battle.Match.Give(new Command(0, kind == "go" ? OrderKind.Move : OrderKind.ForceFire, world.Map.CellAt((int)(place[0].ToFloat() * 1000), (int)(place[1].ToFloat() * 1000)), -1, [world.IdOf(unit)]));
                }
        // --march="FIRST,COUNT,X,Z;...": so many of --units from this number on get one order together. --without=Queues: the crews without that habit, to compare.
        if (Option("without", "") is { Length: > 0 } habit) world.Unlearn(habit);
        foreach (string[] group in Option("march", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(g => g.Split(',')))
            battle.Match.Give(new Command(world.Player[units[group[0].ToInt()]], OrderKind.Move, world.Map.CellAt((int)(group[2].ToFloat() * 1000), (int)(group[3].ToFloat() * 1000)), -1, [.. units.Skip(group[0].ToInt()).Take(group[1].ToInt()).Select(world.IdOf)]));
        // --aimed="N,M;...": the unit with the number N in --units shoots at the one with the number M.
        void Aims()
        {
            foreach (string[] aim in Option("aimed", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(a => a.Split(',')))
                if ((units[aim[0].ToInt()], units[aim[1].ToInt()]) is var (who, at) && world.Alive[who] && world.Alive[at]) battle.Match.Give(new Command(world.Player[who], OrderKind.Attack, world.CellOf(at), world.IdOf(at), [world.IdOf(who)]));
        }
        Aims();
        if (Option("home", "") != "") GD.Print($"homes {world.Map.CentreX(world.Map.Home(0, Mover.Land)) / 1000},{world.Map.CentreY(world.Map.Home(0, Mover.Land)) / 1000} and {world.Map.CentreX(world.Map.Home(1, Mover.Land)) / 1000},{world.Map.CentreY(world.Map.Home(1, Mover.Land)) / 1000}");
        if (Option("home", "") != "") GD.Print($"houses {string.Join(' ', world.Map.Houses.Where(h => !h.IsWall).Select(h => $"{h.X / 1000},{h.Y / 1000}"))}");
        if (Option("home", "") != "") foreach (Landmark place in battle.Match.Landmarks) GD.Print($"place {place.Kind} {world.Map.CentreX(place.Cell) / 1000},{world.Map.CentreY(place.Cell) / 1000}{string.Concat(place.Posts.Select(c => $" gun {world.Map.CentreX(c) / 1000},{world.Map.CentreY(c) / 1000}"))}");
        if (Option("level", "") is { Length: > 0 } level) battle.FindChildren("*", "", true, false).OfType<Terrain>().First().HeldLevel = level.ToFloat();
        // --dark: the lamp of the lighthouse is out, as in the last mission.
        if (OS.GetCmdlineUserArgs().Contains("--dark")) typeof(Mission).GetProperty("Dark")!.SetValue(battle.Match.Mission, true);
        if (Option("sun", "").Split(',') is { Length: 6 } sun) { SetHour(battle, sun); _sun = (battle, sun); }
        if (OS.GetCmdlineUserArgs().Contains("--panels")) battle.SelectOnly(units.Contains); else if (Option("drag", "") == "") battle.HideHud();
        // --uses="KIND,PLAYER,X,Z,SECONDS;..." with --powers: powers of commanders that somebody uses, in the order of time.
        var uses = new Queue<string[]>(Option("uses", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Split(',')));
        if (Option("earned", "") is { Length: > 0 } earned) battle.Match.GiveBoons(0, earned.ToInt());
        // --clock=X,Z,ZOOM: no pictures, only how long one takes there, once everything stands. Without a window it is the time of the processor alone.
        if (Option("clock", "").Split(',') is { Length: 3 } clock)
        {
            battle.LookFrom(new Vector2(clock[0].ToFloat(), clock[1].ToFloat()), clock[2].ToFloat(), 0);
            for (int n = 0; n < 15 * (DisplayServer.GetName() == "headless" ? 8 : 5); n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var took = new List<double>();
            TimeSpan worked = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime; // all threads: with software graphics other programs disturb this less than the time
            int count = DisplayServer.GetName() == "headless" ? 900 : 24;
            for (int n = 0; n < count; n++) { long from = System.Diagnostics.Stopwatch.GetTimestamp(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); took.Add(System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds); }
            took.Sort();
            GD.Print($"CLOCK {took[count / 2]:F2} ms in the middle, {took.Average():F2} on average, {took[count * 9 / 10]:F2} for one in ten, {(System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime - worked).TotalMilliseconds / count:F2} ms of all processors");
            return;
        }
        foreach (string[] view in Option("at", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(',')))
        {
            Aims(); // or they choose somebody else
            // The last two seconds are played in real time without the 3D picture, so that smoke and wrecks are there.
            GetViewport().Disable3D = true;
            int tick = start + (int)(view[0].ToFloat() * Tide.TicksPerSecond);
            for (; uses.Count > 0 && start + (int)(uses.Peek()[4].ToFloat() * Tide.TicksPerSecond) is var when && when <= tick; uses.Dequeue())
            {
                battle.SkipTo(when);
                (string[] use, BoonKind kind) = (uses.Peek(), Enum.Parse<BoonKind>(uses.Peek()[0]));
                battle.Match.GiveBoons(use[1].ToInt(), 60, kind);
                battle.Match.Give(new Command((byte)use[1].ToInt(), OrderKind.UseBoon, world.Map.CellAt((int)(use[2].ToFloat() * 1000), (int)(use[3].ToFloat() * 1000)), -1, [], Type: (int)kind));
            }
            foreach ((int when, int part) in _parts.Where(p => p.When <= tick).OrderBy(p => p.When).ToArray()) { battle.SkipTo(when); battle.Match.LosePart(part); _parts.Remove((when, part)); }
            battle.SkipTo(tick - 40);
            _view = view[4];
            // @NUMBER in place of x: the camera follows that unit of --units, and TURN counts from where it looks.
            _after = view[1].StartsWith('@') && view[1] != "@isle" ? units[view[1][1..].ToInt()] : -1; // no text
            _isle = view[1] == "@isle"; // no text
            if (_isle && battle.Now.Isle is { } isle) (view[1], view[2]) = ($"{isle.Place.X}", $"{isle.Place.Y}");
            if (_after >= 0) (view[1], view[2]) = ($"{world.X[_after] / 1000}", $"{world.Y[_after] / 1000}");
            battle.LookFrom(new Vector2(view[1].ToFloat(), view[2].ToFloat()), view[3].ToFloat(), view.Length > 5 ? view[5].ToFloat() : 0);
            _eye = view.Length > 7 ? (battle, new Vector3(view[1].ToFloat(), 0, view[2].ToFloat()), view[3].ToFloat(), view[5].ToFloat(), Mathf.DegToRad(view[6].ToFloat()), view[7].ToFloat()) : null;
            battle.Cameraman = _eye == null ? null : Hold;
            while (world.Tick < tick) { Wreck(battle, units, start); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
            if (OS.GetCmdlineUserArgs().Contains("--open") && !battle.PowersOpen) battle.OpenPowers(); // with --powers: their column, as after a press on the star
            if (OS.GetCmdlineUserArgs().Contains("--nomines")) world.Mines.Clear(); // those of a mission, for its picture
            if (OS.GetCmdlineUserArgs().Contains("--panels") && battle.Selected.Count == 0 && units.FirstOrDefault(i => world.Player[i] == 0 && world.Alive[i], -1) is >= 0 and var first) battle.SelectOnly(first); // they were not on the screen before
            _faced = null;
            GetViewport().Disable3D = false;
            for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (Option("drag", "").Split(',') is { Length: 4 } drag) await DrawLine(battle, new Vector3(drag[0].ToFloat(), 0, drag[1].ToFloat()), new Vector3(drag[2].ToFloat(), 0, drag[3].ToFloat()));
            if (view.Length <= 8) { GetViewport().GetTexture().GetImage().SavePng($"{folder}/{view[4]}.png"); continue; }
            // The same moment with every value of a graphics setting, for the page that explains them.
            battle.Paused = true;
            var setting = Enum.Parse<Setting>(view[8]);
            int usual = Video.Get(setting);
            for (int value = 0; value < Video.Of(setting).Values.Length; value++)
            {
                Video.Set(setting, value, save: false);
                for (int n = 0; n < 4; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{setting}-{value}.png");
            }
            Video.Set(setting, usual, save: false);
            battle.Paused = false;
        }
    }

    /// <summary>--parts="SECONDS,NUMBER;...": parts of the walking island that are lost, with --isle. 14 is its heart.</summary>
    private readonly List<(int When, int Part)> _parts = [];

    private readonly Queue<string[]> _lost = new(Option("wreck", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Split(',')).OrderBy(w => w[0].ToFloat()));

    private int[]? _whole; // the houses before the first of them was hit

    /// <summary>--hurt="SECONDS,X,Z,PERCENT;..." takes so much from the house at a place, or else from the nearest bridge.</summary>
    private readonly Queue<string[]> _hurt = new(Option("hurt", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Split(',')).OrderBy(w => w[0].ToFloat()));

    /// <summary>--wreck="SECONDS,NUMBER;..." destroys the units of --units, by their number in that list, and with a third number they only lose so much of their health in percent.</summary>
    private void Wreck(Battle battle, List<int> units, int start)
    {
        for (; _lost.Count > 0 && battle.Match.World.Tick >= start + _lost.Peek()[0].ToFloat() * Tide.TicksPerSecond; _lost.Dequeue())
        {
            int unit = units[_lost.Peek()[1].ToInt()];
            if (_lost.Peek().Length > 2) battle.Match.World.Health[unit] = battle.Match.World.TypeOf(unit).Health * (100 - _lost.Peek()[2].ToInt());
            else if (battle.Match.World.Alive[unit]) battle.Wreck(unit);
        }
        World world = battle.Match.World;
        for (; _hurt.Count > 0 && world.Tick >= start + _hurt.Peek()[0].ToFloat() * Tide.TicksPerSecond; _hurt.Dequeue())
        {
            (int x, int y, long percent) = ((int)(_hurt.Peek()[1].ToFloat() * 1000), (int)(_hurt.Peek()[2].ToFloat() * 1000), _hurt.Peek()[3].ToInt());
            if (Array.FindIndex(world.Map.Houses, h => !h.IsWall && Math.Abs(h.X - x) + Math.Abs(h.Y - y) < 5000) is >= 0 and var house) world.HurtHouse(house, (_whole ??= [.. world.Houses])[house] * percent / 100);
            // The nearest piece of a wall within 5 m. No text in here.
            else if (Enumerable.Range(0, world.Walls.Count).Where(n => !world.Walls[n].Gone && world.Map.Between(world.Walls[n].Cell, world.Map.CellAt(x, y)) < 5000L * 5000).OrderBy(n => world.Map.Between(world.Walls[n].Cell, world.Map.CellAt(x, y))).FirstOrDefault(-1) is >= 0 and var wall)
                typeof(World).GetMethod("HurtWall", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(world, [wall, world.Walls[wall].Health * percent / 100]); // no text
            else if (world.Bridges.Length > 0) world.HurtBridge(Enumerable.Range(0, world.Bridges.Length).MinBy(n => world.Map.Bridges[n].FarFrom(x, y)), World.BridgeHealth * percent);
        }
    }

    /// <summary>Takes the tool for walls and holds a line with the mouse.</summary>
    private async Task DrawLine(Battle battle, Vector3 from, Vector3 to)
    {
        if (battle.Tool != Tool.Wall) battle.TakeTool(Tool.Wall);
        foreach ((Vector3 place, bool press) in new[] { (from, false), (from, true), (from.Lerp(to, 0.5f), false), (to, false) })
        {
            Vector2 at = GetViewport().GetScreenTransform() * battle.Camera.UnprojectPosition(battle.GroundOf(battle.CellOf(place)));
            Input.WarpMouse(at);
            Input.ParseInputEvent(press ? new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = true } : new InputEventMouseMotion { Position = at, GlobalPosition = at });
            for (int n = 0; n < 4; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private (Battle Battle, Vector3 At, float Far, float Yaw, float Steep, float Fov)? _eye;
    private string _view = "";
    private int _after = -1;
    private bool _isle;
    private float? _faced;

    // After the battle has drawn.
    public override void _Process(double delta)
    {
        ProcessPriority = 100;
        Follow();
        if (_sun is { } own) SetSun(own.Battle, own.Sun);
        if (_eye is not { } eye) return;
        eye.Battle.HideRings();
        foreach (VentModel vent in eye.Battle.GetChildren().OfType<VentModel>()) vent.Visible = false; // their rings are for players
        foreach (Node chalk in eye.Battle.FindChildren("*", "MeshInstance3D", true, false)) if (chalk is ChalkLine line) line.Visible = false; // and so are arrows on the ground
        Hold();
    }

    /// <summary>The battle asks for this before it draws too, so that it chooses for this camera what is in view: else a far building is left out and only its flag is there.</summary>
    private void Hold()
    {
        if (_eye is not { } eye) return;
        string aim = Option("aim", $"{3 + Option("level", "0").ToFloat()}");
        if (_view != "" && Option("aims", "").Split(';').FirstOrDefault(a => a.StartsWith(_view + ":")) is { } other) aim = other[(_view.Length + 1)..];
        World world = eye.Battle.Match.World;
        Map land = world.Map;
        if (_after >= 0 && world.Alive[_after]) 
        {
            Vector3 there = eye.Battle.Now.Place[_after];
            eye = eye with { At = there, Yaw = eye.Yaw + (_faced ??= Mathf.Atan2(world.FaceX[_after], world.FaceY[_after])) };
            aim = $"{there.Y + aim.TrimStart('=').ToFloat()}";
        }
        if (_isle && eye.Battle.Now.Isle is { } isle) eye = eye with { At = new Vector3(isle.Place.X, 0, isle.Place.Y), Yaw = eye.Yaw + (_faced ??= Mathf.Atan2(isle.Face.X, isle.Face.Y)) };
        Vector3 at = eye.At with { Y = aim.TrimStart('+').ToFloat() + (aim.StartsWith('+') ? Snapshot.OnGround(land, land.CellAt((int)(eye.At.X * 1000), (int)(eye.At.Z * 1000))).Y : 0) };
        eye.Battle.Camera.Fov = eye.Fov;
        eye.Battle.Camera.LookAtFromPosition(at + new Vector3(0, eye.Far * Mathf.Sin(eye.Steep), eye.Far * Mathf.Cos(eye.Steep)).Rotated(Vector3.Up, eye.Yaw), at);
    }

    private (Battle Battle, string[] Sun)? _sun;

    // A match at night has its own sun and sky in every picture, so this comes after it.
    private static ProceduralSkyMaterial SetSun(Battle battle, string[] sun)
    {
        var light = battle.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>().First();
        light.RotationDegrees = new Vector3(-sun[0].ToFloat(), sun[1].ToFloat(), 0);
        (light.LightColor, light.LightEnergy) = (new Color(sun[2]), sun[3].ToFloat());
        var sky = (ProceduralSkyMaterial)battle.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().First().Environment.Sky.SkyMaterial;
        (sky.SkyTopColor, sky.SkyHorizonColor, sky.GroundHorizonColor) = (new Color(sun[4]), new Color(sun[5]), new Color(sun[5]));
        return sky;
    }

    private static void SetHour(Battle battle, string[] sun)
    {
        ProceduralSkyMaterial sky = SetSun(battle, sun);
        battle.FindChildren("*", "", true, false).OfType<Terrain>().First().OwnLight = true;
        // Long thin clouds, brighter towards the horizon.
        const int wide = 2048, high = 1024;
        var noise = new FastNoiseLite { Seed = 5, Frequency = 0.0032f, FractalOctaves = 6, FractalGain = 0.55f };
        var clouds = Image.CreateEmpty(wide, high, false, Image.Format.Rgba8);
        for (int y = 0; y < high / 2; y++)
            for (int x = 0; x < wide; x++)
            {
                float up = 1 - y / (high / 2f), round = x * Mathf.Tau / wide;
                float thick = noise.GetNoise3D(Mathf.Cos(round) * 330, Mathf.Sin(round) * 330, y * 4.2f) * 0.5f + 0.5f;
                float there = Mathf.SmoothStep(0.44f, 0.74f, thick) * Mathf.SmoothStep(0, 0.05f, up) * (1 - Mathf.SmoothStep(0.34f, 0.75f, up));
                clouds.SetPixel(x, y, new Color(new Color("ffdcb4").Lerp(new Color("e39a86"), Mathf.Clamp(up * 3.2f, 0, 1)), there * 0.8f));
            }
        (sky.SkyCover, sky.SkyCoverModulate, sky.SkyCurve) = (Handed.Texture(clouds), new Color(1, 1, 1, 0.55f), 0.09f);
    }
}
