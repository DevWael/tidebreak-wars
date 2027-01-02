using System.Diagnostics;
using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Runs one match against the computer, draws it and turns mouse and keys into orders. This file holds the match itself; the
/// others hold one job each: Input, Selection, Orders, Camera, Events and Drawing.
/// </summary>
public partial class Battle : Node3D
{
    private const double TickLength = 1.0 / Tide.TicksPerSecond;
    private static readonly TimeSpan MostWork = TimeSpan.FromMilliseconds(14); // for the ticks of one frame
    /// <summary>Development only: every picture waits for its tick, however long that takes, so that a film is the same on every computer.</summary>
    internal static bool WaitsForTicks { get; set; }
    /// <summary>The number in the match of the person at this screen. It is 0, but in a match together everybody has his own. Main sets it before anything of the match is made.</summary>
    public static byte Player { get; internal set; }

    public readonly Match Match;
    public Map Map => Match.World.Map;
    public readonly BotLevel Level;
    public readonly ulong Seed;
    public Snapshot Now { get; private set; }
    /// <summary>A menu lies over the battle: nothing moves and nothing can be ordered.</summary>
    public bool Paused { get => _paused; set { _paused = value; LetGo(); } }
    private bool _paused;
    /// <summary>The match stands still, but the player can look around and give orders. They start when it goes on.</summary>
    public bool Frozen { get; private set; }
    public static readonly double[] Speeds = [0.5, 0.75, 1, 1.5, 2, 4, 8, 16];
    /// <summary>Which of the <see cref="Speeds"/> the match runs at.</summary>
    public int SpeedStep { get; private set; } = 2;
    /// <summary>The last words of a mission are heard at the normal speed.</summary>
    public double Speed => Photo is { } photo ? photo.Pace : Filmed ? Replay!.Pace : Replay == null && Match.Mission is { Peace: true } ? Math.Min(1, Speeds[SpeedStep]) : Speeds[SpeedStep];
    public bool HudHidden { get; private set; }
    public bool ShowTide { get; private set; }
    public event Action? Finished;
    public event Action<string, Color>? Announced;

    private bool _demo;
    private bool _started, _done, _follows, _greeted;
    private int _atOnce = 1; // what the rules know of Settings.AtOnce
    private Snapshot _before, _spare;
    private Task _step = Task.CompletedTask;
    // The battle clock stands still with the match. The time of the player goes on while the match is frozen.
    private double _sinceTick, _clock, _time, _lastOrder, _markTime = -10;
    private Sounds _sounds = null!;
    public float Heat => _sounds.Heat;
    public Sounds Sounds => _sounds;
    /// <summary>The tide of this match.</summary>
    public SeaClock Tides => Match.World.Map.Clock;
    /// <summary>What covers the ground the player does not know. Nothing when all is open.</summary>
    public Fog? Fog { get; }

    /// <summary>The country of the player and of the enemy, or nothing in a development match.</summary>
    public Nation? Nation => Nation.Find(Match.Setup.Players[Player].Country);
    public Nation? EnemyNation => Nation.Find(Match.Setup.Players.First(p => p.Side != Side).Country);
    /// <summary>The enemy in words: "France (Medium)".</summary>
    public string EnemyName => Together != null ? string.Join(T(", ", "list"), Enumerable.Range(0, Match.Setup.Players.Length).Where(p => Match.Setup.Players[p].Side != Side).Select(Sides.PlayerName)) : EnemyNation is { } nation ? $"{(Sides.Many || Match.Players.Length > 2 ? Teams : T(nation.Name))} ({T(Levels)})" : Match.Players.Length > 2 ? $"{Teams} ({T(Levels)})" : T(Levels);

    /// <summary>How well the enemies play: "Hard", or "Easy to Admiral" when they differ. Level is that of the best one, as in the record.</summary>
    public string Levels { get; }
    private static readonly string[] LevelNames = [N("Easy"), N("Medium"), N("Hard"), N("Admiral")]; // in the order of BotLevel
    /// <summary>At least one enemy could play better.</summary>
    public bool CanBeHarder { get; }

    /// <param name="setup">Player 0 is the person at the screen. With a computer level there the computer plays both sides: for development pictures.</param>
    /// <param name="open">Nothing is hidden. Also for development pictures.</param>
    public Battle(MatchSetup setup, bool open = false) : this(MatchState.Begin(new Match(setup)), open) { }

    /// <param name="state">A match before its first tick, or a loaded one.</param>
    /// <param name="saved">What the screen remembers of a loaded match: see Battle.Saving.cs.</param>
    /// <param name="replay">This battle only shows a recorded match, and the projector gives it its orders: see Battle.Replay.cs.</param>
    public Battle(MatchState state, bool open = false, SavedBattle? saved = null, Showing? replay = null, Projector? projector = null, Chronicle? chronicle = null)
    {
        MatchSetup setup = state.Match.Setup;
        (State, Match, Id, WentBack) = (state, state.Match, saved?.Head.Match ?? SaveShelf.NewMatch(), saved?.Head.WentBack ?? 0);
        BotLevel?[] levels = [.. setup.Players.Where(p => p.Side != setup.Players[Player].Side).Select(p => p.Computer).Where(l => l != null)];
        Level = levels.Max() ?? BotLevel.Easy;
        (Levels, CanBeHarder) = (levels.Length > 0 && levels.Min() != levels.Max() ? T($"{LevelNames[(int)levels.Min()!]} to {LevelNames[(int)Level]}", "levels") : $"{Level}", levels.Length == 0 || levels.Min() < BotLevel.Admiral);
        if (levels.Length == 0 && Sides.Persons.Count > 0) Levels = ""; // only persons play

        Seed = setup.Seed;
        _demo = setup.Players[Player].Computer != null;
        (Replay, _projector, Chronicle) = (replay, projector, saved?.Memory.Chronicle ?? chronicle ?? new Chronicle());
        if (Replay == null) Chronicle.Print(Match);
        Course = saved?.Memory.Course ?? new Course(Match.World.Sides);
        Witness = saved?.Memory.Witness ?? new Record.Witness(Player);
        Paint.Choose(setup);
        _held = [.. Match.Owner];
        if (!open) Fog = new Fog(Map, Match.World.Types);
        (Now, _before, _spare, Book) = (new Snapshot(Match), new Snapshot(Match), new Snapshot(Match), new OrderBook(Map) { Kept = saved?.Memory.Book ?? [] });
        Landscape land = Landscape.Of(Map);
        Look.Post = Match.MissionPlan?.HasPost == true;
        _sailing = new Sailing(land);
        (_upgrades, _domes, _vehicles) = LoadClock.Of("upgrades, domes and vehicles", () => (new UpgradeModels(land), new DomeModels(land), new VehicleModels(land)));
        HashSet<string> cast = Cast.Of(Match.Setup, Match.World.Types);
        Ahead.KeepOnly(cast);
        PlayerSetup me = Match.Setup.Players[Player];
        CoatPictures.Paint(Sides.CoatOf(Sides.Own, Player), Sides.IsBlue(Player), Match.World.Types.All.Where(t => t.Army == me.Country || t.Army == (me.Union == Union.Nato ? "nato" : "soviet") || t.Army == "all")); // no text
        _units = LoadClock.Of("models of units", () => new UnitModels(land, Look.Post, cast));
        _buildings = LoadClock.Of("models of buildings", () => new BuildingModels(land, cast));
        (_effects, _missiles, _pontoons) = LoadClock.Of("effects, missiles and pontoons", () => (new Effects(land) { Ground = Map }, new MissileModels(land), new Pontoons(land)));
        _effects.Felt = _units.Feel;
        _units.ManLost = GoesDown;
        _units.Full = IsFull;
        _units.Ground = HeightAt;
        SetUpRest();
        if (Fog != null) _units.Sight = place => Fog.IsOn ? Fog.SightAt(place) : 1;
        _units.Walled = (x, z) => Map.HouseAt(CellOf(new Vector3(x, 0, z))) >= 0;
        _nearWalls = new byte[Map.Cells];
        _units.NearWalls = (x, z) => IsNearWalls(CellOf(new Vector3(x, 0, z)));
        Now.Open = _before.Open = _spare.Open = open;
        Match.World.KeepEvents = true;
        if (Match.HasBases && !Baseless) { Base = new BaseView(Match); Base.Read(); }
        Routes = new Routes(this);
        Alerts = new Alerts(this) { Kept = saved?.Memory.Alerts ?? new AlertsMemory() };
        _memory = saved?.Memory;
        _narrator = new Narrator(_memory?.Narrator);
        _goalTold = Match.Survival is { Won: true };
        if (Replay != null) BeginReplay();
        _talk = _memory?.Talk ?? new TidebreakWars.Commanders.Talk(Match, Player);
    }

    public override void _Ready()
    {
        AddChild(_terrain = Replay?.TakeGround() ?? LoadClock.Of("the terrain", () => new Terrain(Match.World.Map)));
        _buildings.Around = _terrain.Around;
        AddChild(_weather = new WeatherView(_terrain, Match.World.Sky));
        SetUpNight(NightView.For(_terrain, Match.World.Day));
        AddChild(_bridges = new BridgeView(this, _terrain.Land));
        SetUpLife();
        SetUpUnder();
        _sounds = LoadClock.Of("sounds", () => new Sounds());
        _sounds.Voices.Use(_narrator, Nation?.Id ?? MatchChoice.Announcer);
        AddChild(_sounds);
        _sounds.Voices.Silent = Replay != null;
        AddChild(Commanders);
        if (Fog != null) AddChild(Fog);
        AddChild(Camera);
        AddChild(_units);
        AddChild(new BehindPanels());
        SetUpAlive();
        AddChild(_buildings);
        AddChild(_walls = new WallModels(this, _terrain.Land));
        AddChild(_pontoons);
        AddChild(_missiles);
        AddChild(_domes);
        AddChild(_sailing);
        AddChild(_seaLife = new SeaLife(_terrain));
        AddChild(_under = new UnderUnits(_terrain.Land));
        AddChild(_vehicles);
        AddChild(_upgrades);
        AddChild(_companions = new Companions(_terrain.Land));
        AddChild(_flags);
        _flags.Ready(Match.Setup.Players.Select((p, n) => (Nation.Find(p.Country), Persons.Of(n), Sides.CoatOf(p.Side, n))));
        AddChild(_effects);
        AddChild(_ringDraw = new MultiMeshInstance3D
        {
            Multimesh = (_rings = new Throng(Throng.Empty(new PlaneMesh { Size = new Vector2(2, 2), Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://ring.gdshader"), RenderPriority = 1 } }))).Draw,
            CustomAabb = Landscape.Field(_terrain.Land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _vents = [.. Match.World.Map.Vents.Select((_, v) => new VentModel(VentPlace(v), _terrain.Land))];
        foreach (VentModel vent in _vents) AddChild(vent);
        SetUpPlaces();
        SetUpHarbour();
        if (Match.HasBases)
        {
            AddChild(_salvage = new SalvageModels(Match.World.Map, _terrain.Land));
            _fieldSeen = new float[Match.World.Map.Salvage.Length];
            Array.Fill(_fieldSeen, 1);
        }
        SetUpGold();
        SetUpMines();
        SetUpBreaking();
        SetUpStrikes();
        SetUpGround();
        SetUpBoons();
        SetUpWild();
        ReadFirst();
        if (Replay != null || Match.World.Tick > 0) Fog?.ShowNow(Now); else Fog?.Read(Now); // whoever comes into a match that stands still sees his base at once
        if (Filmed) DressForFilm();
        _focus = StartView;
        if (Mission?.Look is { } first) (_focus, _zoom, _wantedZoom) = (new Vector3(first[0], 0, first[1]), first[2], first[2]);
        _phase = Tides.Phase(Now.Tick);
        if (_memory != null) Recall(_memory);
    }

    public override void _ExitTree() { DropCapture(); Task.WaitAny(_step); Routes.Wait(); LeaveFinale(); _effects.Living.Leave(); CoatPictures.Leave(); } // a step that has failed was told already

    /// <summary>The middle of the first units of the player in a mission that gives him no base: his start place on the map is empty land.</summary>
    private Vector3? FirstCamp
    {
        get
        {
            if (Mission == null || _firstCamp != null) return _firstCamp;
            int[] own = [.. Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Player[i] == Player)];
            if (own.Length == 0 || own.Any(i => Now.Kind[i] == Mover.Fixed)) return null;
            Vector3[] near = [.. own.Select(i => Now.Place[i]).Where(p => p.DistanceTo(Now.Place[own[0]]) < 60)];
            return _firstCamp = (near.Aggregate(Vector3.Zero, (sum, p) => sum + p) / near.Length) with { Y = 0 };
        }
    }
    private Vector3? _firstCamp;

    /// <summary>Where the player looks at first: his base, and the ground in front of it towards the enemy.</summary>
    public Vector3 StartView
    {
        get
        {
            if (FirstCamp is { } first) return first;
            Vector3 home = GroundOf(Map.Home(Match.World.StartOf(Player), Mover.Land)), way = GroundOf(EnemyHome) - home;
            return Clear((home + (Map.Plan.Starts.Length > 2 ? 0.05f : 0.18f) * Math.Min(1, 700 / Math.Max(1, way.Length())) * way) with { Y = 0 }, home);
        }
    }

    /// <summary>The same view, moved as far as it has to be so that the own main building stands on open ground: not under the build menu at the right, nor under the card of a unit below.</summary>
    private Vector3 Clear(Vector3 look, Vector3 home)
    {
        if (!_follows || Replay != null) return look; // nobody plays: pictures and measurements stay as they are
        Vector2 half = (IsInsideTree() ? GetViewport().GetVisibleRect().Size : new Vector2(1600, 900)) / 2;
        float metre = ChosenZoom / 900f, deep = metre * 1.3f * Mathf.Sin(Mathf.DegToRad(NormalTilt)) / Mathf.Sin(Mathf.DegToRad(ChosenTilt)); // as in Pan
        Vector3 at = (home - look).Rotated(Vector3.Up, -ChosenTurn);
        float x = Mathf.Clamp(at.X, (130 - half.X) * metre, (half.X - SteelConsole.Wide - 130) * metre), z = Mathf.Clamp(at.Z, (190 - half.Y) * deep, (half.Y - 240) * deep);
        return look + new Vector3(at.X - x, 0, at.Z - z).Rotated(Vector3.Up, ChosenTurn);
    }

    private readonly byte[] _nearWalls; // of each cell of the map: 0 nobody has asked, 1 no house within 7 m, 2 one is there. A house never comes, and a ruin keeps its place
    private bool IsNearWalls(int cell)
    {
        if ((uint)cell >= (uint)_nearWalls.Length) return true;
        if (_nearWalls[cell] != 0) return _nearWalls[cell] == 2;
        const int reach = 7000 / Map.CellSize + 1;
        int x = cell % Map.Width, y = cell / Map.Width;
        bool near = false;
        for (int v = Math.Max(0, y - reach); v <= Math.Min(Map.Height - 1, y + reach) && !near; v++)
            for (int u = Math.Max(0, x - reach); u <= Math.Min(Map.Width - 1, x + reach) && !near; u++) near = Map.HouseAt(v * Map.Width + u) >= 0;
        _nearWalls[cell] = (byte)(near ? 2 : 1);
        return near;
    }

    public Vector3 VentPlace(int vent) => Snapshot.OnGround(Match.World.Map, Match.World.Map.Vents[vent].Cell);

    public Vector3 PlaceOf(int i)
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1);
        // Who walked through a tunnel is there at once: nobody drives 12 m in one tick.
        return i < _before.Count && _before.Alive[i] && _before.Place[i].DistanceSquaredTo(Now.Place[i]) < 144 ? _before.Place[i].Lerp(Now.Place[i], blend) : Now.Place[i];
    }

    public override void _Process(double delta)
    {
        using Spent.Block _ = Spent.Of(Spent.Part.Rest);
        if (Perform(delta) || Conclude(delta)) return;
        if (!Paused) _time += delta;
        TakeUpWhatComes();
        if (_takesUp >= 0 && !BuildMenu.IsHeld(OpenTab)) { StartPlacing(_takesUp); _takesUp = -1; }
        PassJoy(delta);
        PassDownfall(delta);
        FollowTogether();
        bool settles = !Paused && Frozen && _settles > 0;
        double played = settles ? delta : Together != null ? PlayedTogether(delta) : Paused || Frozen ? 0 : delta * Speed * PaceOfDownfall;
        if (settles) _settles -= delta;
        if (_waits && OrdersGiven > 0) (Frozen, _waits) = (false, false);
        else if (_waits && !Frozen && Now.Tick >= ToldBy)
        {
            Frozen = true;
            Fog?.Read(Now);
            Fog?.Settle(); // the clouds would open only while the time runs
        }
        _clock += played;
        if (!_started) { _started = true; if (Replay == null) Welcome(); _lastOrder = 0; }
        if (settles) { } else if (played > 0) AdvanceMatch(played); else SaveStandingStill();
        MoveCamera((float)delta);
        (_sounds.Weather, _sounds.Dark) = (_weather.Now, _night?.Dark ?? 0);
        if (_weather.Thunders) _sounds.Rumble();
        _sounds.Follow(Tides, _focus, _yaw, _zoom, Now, _done, Paused || Frozen && !settles, (float)delta);
        FollowCommanders((float)delta);
        ReadPointer();
        FindPlace();
        FindLine();
        FindTarget();
        FindBoon();
        Alerts.Rest(_time);
        if (!Paused) Routes.Update(delta);
        ShowTide = Photo == null && (Keys.Holds(Act.TidePreview) || PadHand.ShowsTide);
        DrawGhost();
        DrawLineGhost();
        Draw((float)played);
    }

    /// <summary>How the match went so far, for the chart at its end.</summary>
    public Course Course { get; }
    /// <summary>What the player did that the end of the match no longer shows, for the medals.</summary>
    public Record.Witness Witness { get; }

    /// <summary>Development only: plays ahead without drawing.</summary>
    public void SkipTo(int tick)
    {
        _step.Wait();
        Witness.Note(Match);
        while (Match.World.Tick < tick && Match.Winner < 0) { Match.World.Events.Clear(); Pilot?.Invoke(); Play(); RememberWords(); Witness.Note(Match); Chronicle.Note(Match); Course.Note(Match); }
        if (Fog == null) return;
        Now.Read(Match);
        Fog.Read(Now);
        Fog.Settle();
    }

    /// <summary>Development only: something between two ticks, so that nobody else reads or writes the match meanwhile.</summary>
    internal void BetweenTicks(Action what) { _step.Wait(); what(); }

    /// <summary>Development only: one tick with everything that is told, but without a picture and without sound. See NarratorCheck.</summary>
    internal void Rehearse()
    {
        if (_done) return;
        if (!_started) { _started = true; Welcome(); }
        (_sounds.Voices.Rehearses, Commanders.Rehearses, _sinceTick) = (true, true, TickLength);
        _time += TickLength;
        _clock += TickLength;
        int orders = Match.Log.Count;
        Match.Step();
        // The clicks of a player who builds what this computer builds.
        for (; orders < Match.Log.Count; orders++)
            if (Match.Log[orders].Command is var click && click.Player == Player)
                switch (click.Kind)
                {
                    case OrderKind.Sell: _sounds.Voices.Announce("sold"); break;
                    case OrderKind.Cancel: _sounds.Voices.Announce("job_cancelled"); break;
                }
        ShowTick();
        FollowCommanders((float)TickLength);
        _sounds.Voices.Follow(TickLength);
    }

    /// <summary>For the self-test: one picture that comes so long after the last one, less than a tick, and the tick that belongs to it is played to its end, however busy the computer is.</summary>
    internal async Task PlayForTest(double delta)
    {
        await _step;
        _Process(delta);
        await _step;
    }

    // The rules run beside the drawing, so a slow tick never holds up a frame. Only when a frame has to show more than one
    // tick, at the high speeds, the drawing waits for the rules, and no longer than MostWork: a computer that cannot keep up
    // plays more slowly, but it still draws.
    private void AdvanceMatch(double delta)
    {
        _sinceTick += delta;
        long start = Stopwatch.GetTimestamp();
        while (_sinceTick >= TickLength && !_done)
        {
            if (WaitsForTicks) _step.Wait();
            if (!_step.IsCompleted)
            {
                TimeSpan rest = MostWork - Stopwatch.GetElapsedTime(start);
                if (delta < TickLength || rest <= TimeSpan.Zero || !Strain.Wait(_step, rest)) break;
            }
            if (!TurnIsThere()) { _sinceTick = TickLength; break; }
            NextTick();
            if (!WaitsForTicks && Stopwatch.GetElapsedTime(start) > MostWork) break;
        }
        _sinceTick = Math.Min(_sinceTick, 2 * TickLength); // what is missed by more than this is not caught up
    }

    /// <summary>Shows what the last tick has brought and starts the next one.</summary>
    private void NextTick()
    {
        if (!ShowTick()) return;
        GiveOrders();
        BeginTurn();
        StartStep(true);
    }

    /// <summary>Shows what the last tick has brought. The same one again does no harm. Tells whether the match goes on.</summary>
    private bool ShowTick()
    {
        using Spent.Block _ = Spent.Of(Spent.Part.World);
        CheckStep();
        EndTurn();
        (_before, Now, _spare) = (Now, _spare, _before);
        Now.Events.Clear();
        Witness.Note(Match); // before the picture of the tick takes the events away
        ListenForMusic();
        if (Replay == null) Chronicle.Note(Match);
        Now.Read(Match, _before);
        if (Replay != null) KeepToTheReplay();
        Course.Note(Match);
        _sinceTick -= TickLength;
        Base?.Read();
        Book.Follow(Now);
        Selected.RemoveWhere(i => !Now.Alive[i] || Now.Player[i] != Player); // also who is led by an enemy, or has gone back to one
        ForgetTheLost();
        FixSubgroup();
        Fog?.Read(Now);
        foreach (Event happened in Now.Events) React(happened);
        HearVolleys();
        ForgetLanded();
        StrikeHammers();
        FireIsle();
        Discover();
        LeaveTrails();
        MakeRoom();
        WatchSky();
        for (int team = 0; team < Now.Score.Length && Replay == null; team++)
            if (_before.Score[team] < NearlyWon && Now.Score[team] >= NearlyWon)
            {
                _sounds.Voices.Announce(team == Side ? "winning" : "losing");
                if (team != Side) Alerts.Add(AlertKind.Score, StartView, side: team).Text = P(Match.PointsToWin - Now.Score[team], $"{Sides.Enemy(team)} needs only {Match.PointsToWin - Now.Score[team]} more point", $"{Sides.Enemy(team)} needs only {Match.PointsToWin - Now.Score[team]} more points");
            }
        for (int v = 0; v < Now.Owner.Length && Replay == null; v++)
            if (Now.Contested[v] && !_before.Contested[v] && Now.Owner[v] == Side) { Alerts.Add(AlertKind.VentThreat, VentPlace(v), vent: v, side: Visitor(v)); _sounds.Voices.Announce("vent_threat"); }
        if (Replay == null)
        {
            TellPlaces();
            TellHarbour();
            TellStates();
            Alerts.Update(_clock);
        }
        else { ForgetGlimpses(); Alerts.Pass(_clock); }
        WatchTide();
        if (_orders.Count == 0 && Now.Tick > 100) LongestWait = Math.Max(LongestWait, Now.Tick * TickLength - _lastOrder);
        foreach (Event e in Now.Events) if (e.Kind == EventKind.Arrived && e.Other == Player) Alerts.Add(Now.Kind[e.Unit] == Mover.Fixed ? AlertKind.Built : AlertKind.Arrived, Now.Place[e.Unit], e.Unit, Now.Type[e.Unit]);
        LetOut();
        UnitType[] arrived = [.. Now.Events.Where(e => e.Kind == EventKind.Arrived && e.Other == Player).Select(e => Match.World.Types[Now.Type[e.Unit]])];
        // The first special unit of the country has a word in each match, all others a sound.
        bool special = Nation?.Id is { } country && arrived.Any(t => !t.IsBuilding && t.Army == country) && _sounds.Voices.Announce("special_ready");
        if (arrived.Length > 0 && !special) _sounds.Play("arrive", rest: 5);
        if (Replay == null) HearCommanders();
        if (Now.Winner >= 0) { _done = true; _sounds.Voices.Announce(Won ? "victory" : "defeat"); DropCapture(); Finished?.Invoke(); return false; }
        NoteTheFallen();
        WatchFriends();
        NoteTheGoal();
        if (Watching) _orders.Clear();
        Greet();
        return true;
    }

    private void GiveOrders()
    {
        foreach (Command order in _orders)
        {
            _notes.Remove(order, out Step? step);
            // A planned attack can be so old that another unit has the place of its target in the lists.
            if (order.Target >= 0 && step is { TargetId: >= 0 } && step.TargetId != Now.Id[order.Target]) { Book.Drop(step); continue; }
            if (order.Kind == OrderKind.Escort && !Now.Alive[order.Target]) { if (step != null) Book.Drop(step); continue; }
            if (Together != null) { SendOrder(order, step); continue; }
            Match.Give(Now.WithIds(order));
            step?.SentAt = Now.Tick;
        }
        _orders.Clear();
    }

    /// <summary>A match that the player starts from the menu begins as he wants it: see the page Gameplay of the settings.</summary>
    public void FollowSettings()
    {
        (_follows, SpeedStep) = (true, Array.IndexOf(Speeds, Settings.GameSpeed));
        _zoom = _wantedZoom = _chosenZoom = Settings.Zoom;
        _yaw = _chosenTurn = ChosenTurn;
    }

    /// <summary>Gives new units the stance and the freedom that the player has chosen. These are orders like all others, so the match can be played again.</summary>
    private void Greet()
    {
        if (!_follows || Now.PlayerOut || Replay != null) return;
        if (Base != null && Settings.AtOnce != _atOnce) Tell(new Command(Player, OrderKind.SetAtOnce, _atOnce = Settings.AtOnce, -1, []));
        int[] units = _greeted ? [.. Now.Events.Where(e => e.Kind == EventKind.Arrived && e.Other == Player).Select(e => e.Unit)] : [.. Enumerable.Range(0, Now.Count).Where(i => Now.Player[i] == Player)];
        _greeted = true;
        units = [.. units.Where(i => Now.Alive[i] && Now.Kind[i] != Mover.Fixed)];
        int[] able = Settings.Has(Habit.AllAbilities) ? [.. units.Where(i => Match.World.Types[Now.Type[i]].Ability != Ability.None && !Now.Auto[i])] : [];
        if (Settings.NewStance != Stance.Guard && units.Length > 0) Tell(Now.WithIds(new Command(Player, OrderKind.SetStance, (int)Settings.NewStance, -1, units)));
        if (Settings.Has(Habit.GoHome) && units.Length > 0) Tell(Now.WithIds(new Command(Player, OrderKind.SetCare, 1, -1, units)));
        if (able.Length > 0) Tell(Now.WithIds(new Command(Player, OrderKind.SetAuto, 1, -1, able)));
    }

    /// <summary>Stops the match so that the player can think and give orders, or lets it go on.</summary>
    public void Freeze()
    {
        if (_done) return;
        if (AtEnd) { Replay!.JumpTo(0); return; } // play it again
        if (Together != null) { Together.SetPace(Together.Percent, Together.PausedBy < 0); return; }
        Frozen = !Frozen;
        _waits = false;
    }

    private bool _waits;
    /// <summary>So many ticks go by first: then the goal and the stars are on the screen.</summary>
    private const int ToldBy = 2;
    /// <summary>It was played on from a moment of a match that is over: see Main.Story.cs. It counts nowhere and cannot be saved.</summary>
    public bool WhatIf { get; init; }

    /// <summary>A sharp battle, and a match that is played on from a moment, stands still until the first order: there is time to look, and none is lost.</summary>
    /// <param name="again">It was begun anew, so nobody has to be welcomed.</param>
    public void AwaitFirstOrder(bool again)
    {
        if (Mission?.IsSharp != true && !WhatIf || Replay != null) return;
        (_waits, _started) = (true, _started || again);
    }

    public void ChangeSpeed(int step)
    {
        if (Together != null) { Together.SetPace((int)(Speeds[Math.Clamp(SpeedStep + step, 0, Speeds.Length - 1)] * 100), Together.PausedBy >= 0); return; }
        int before = SpeedStep;
        SpeedStep = Math.Clamp(SpeedStep + step, 0, Speeds.Length - 1);
        if (SpeedStep != before) Say(T($"Game speed ×{Speed:0.##}"));
    }

    private void Welcome() => _sounds.Voices.Announce("welcome");

    private void Announce(string text, Color colour) => Announced?.Invoke(text, colour);
}
