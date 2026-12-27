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
    public const int Player = 0;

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
    public double Speed => Speeds[SpeedStep];
    public bool HudHidden { get; private set; }
    public bool ShowTide { get; private set; }
    public event Action? Finished;
    public event Action<string, Color>? Announced;

    private readonly bool _demo;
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
    public string EnemyName => EnemyNation is { } nation ? $"{(Sides.Many || Match.Players.Length > 2 ? Teams : nation.Name)} ({Levels})" : Match.Players.Length > 2 ? $"{Teams} ({Levels})" : Levels;

    /// <summary>How well the enemies play: "Hard", or "Easy to Admiral" when they differ. Level is that of the best one, as in the record.</summary>
    public string Levels { get; }
    /// <summary>At least one enemy could play better.</summary>
    public bool CanBeHarder { get; }

    /// <param name="setup">Player 0 is the person at the screen. With a computer level there the computer plays both sides: for development pictures.</param>
    /// <param name="open">Nothing is hidden. Also for development pictures.</param>
    public Battle(MatchSetup setup, bool open = false) : this(MatchState.Begin(new Match(setup)), open) { }

    /// <param name="state">A match before its first tick, or a loaded one.</param>
    /// <param name="saved">What the screen remembers of a loaded match: see Battle.Saving.cs.</param>
    public Battle(MatchState state, bool open = false, SavedBattle? saved = null)
    {
        MatchSetup setup = state.Match.Setup;
        (State, Match, Id, WentBack) = (state, state.Match, saved?.Head.Match ?? SaveShelf.NewMatch(), saved?.Head.WentBack ?? 0);
        BotLevel?[] levels = [.. setup.Players.Where(p => p.Side != setup.Players[Player].Side).Select(p => p.Computer).Where(l => l != null)];
        Level = levels.Max() ?? BotLevel.Easy;
        (Levels, CanBeHarder) = (levels.Length > 0 && levels.Min() != levels.Max() ? $"{levels.Min()} to {Level}" : $"{Level}", levels.Length == 0 || levels.Min() < BotLevel.Admiral);
        Seed = setup.Seed;
        _demo = setup.Players[Player].Computer != null;
        Course = saved?.Memory.Course ?? new Course(Match.World.Sides);
        Witness = saved?.Memory.Witness ?? new Record.Witness(Player);
        Paint.Choose(setup);
        _held = [.. Match.Owner];
        if (!open) Fog = new Fog(Map);
        (Now, _before, _spare, Book) = (new Snapshot(Match), new Snapshot(Match), new Snapshot(Match), new OrderBook(Map) { Kept = saved?.Memory.Book ?? [] });
        Landscape land = Landscape.Of(Map);
        (_domes, _vehicles, _units, _buildings, _effects, _missiles, _pontoons) = (new DomeModels(land), new VehicleModels(land), new UnitModels(land: land), new BuildingModels(land: land), new Effects(land), new MissileModels(land), new Pontoons(land));
        Now.Open = _before.Open = _spare.Open = open;
        Match.World.KeepEvents = true;
        if (Match.HasBases) { Base = new BaseView(Match); Base.Read(); }
        Routes = new Routes(this);
        Alerts = new Alerts(this) { Kept = saved?.Memory.Alerts ?? new AlertsMemory() };
        _memory = saved?.Memory;
        _narrator = new Narrator(_memory?.Narrator);
        _goalTold = Match.Survival is { Won: true };
        _talk = _memory?.Talk ?? new TidebreakWars.Commanders.Talk(Match, Player);
    }

    public override void _Ready()
    {
        AddChild(_terrain = new Terrain(Match.World.Map));
        AddChild(_bridges = new BridgeView(this, _terrain.Land));
        _sounds = new Sounds();
        _sounds.Voices.Use(_narrator, Nation?.Id ?? "");
        AddChild(_sounds);
        AddChild(Commanders);
        if (Fog != null) AddChild(Fog);
        AddChild(Camera);
        AddChild(_units);
        AddChild(_buildings);
        AddChild(_pontoons);
        AddChild(_missiles);
        AddChild(_domes);
        AddChild(_vehicles);
        AddChild(_flags);
        AddChild(_effects);
        AddChild(_ringDraw = new MultiMeshInstance3D
        {
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, InstanceCount = 1200, VisibleInstanceCount = 0,
                Mesh = new PlaneMesh { Size = new Vector2(2, 2), Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://ring.gdshader"), RenderPriority = 1 } },
            },
            CustomAabb = Landscape.Field(_terrain.Land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _vents = [.. Match.World.Map.Vents.Select((_, v) => new VentModel(VentPlace(v), _terrain.Land))];
        foreach (VentModel vent in _vents) AddChild(vent);
        SetUpPlaces();
        if (Match.HasBases)
        {
            AddChild(_salvage = new SalvageModels(Match.World.Map, _terrain.Land));
            _fieldSeen = new float[Match.World.Map.Salvage.Length];
            Array.Fill(_fieldSeen, 1);
        }
        SetUpGold();
        SetUpStrikes();
        ReadFirst();
        Fog?.Read(Now);
        _focus = StartView;
        _phase = Tides.Phase(Now.Tick);
        if (_memory != null) Recall(_memory);
    }

    public override void _ExitTree() { DropCapture(); Task.WaitAny(_step); Routes.Wait(); } // a step that has failed was told already

    /// <summary>Where the player looks at first: his base, and the ground in front of it towards the enemy.</summary>
    public Vector3 StartView { get { Vector3 home = GroundOf(Map.Home(Match.World.StartOf(Player), Mover.Land)); Vector3 way = GroundOf(EnemyHome) - home; return (home + (Map.Plan.Starts.Length > 2 ? 0.05f : 0.18f) * Math.Min(1, 700 / Math.Max(1, way.Length())) * way) with { Y = 0 }; } }

    public Vector3 VentPlace(int vent) => Snapshot.OnGround(Match.World.Map, Match.World.Map.Vents[vent].Cell);

    public Vector3 PlaceOf(int i)
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1);
        // Who walked through a tunnel is there at once: nobody drives 12 m in one tick.
        return i < _before.Count && _before.Alive[i] && _before.Place[i].DistanceSquaredTo(Now.Place[i]) < 144 ? _before.Place[i].Lerp(Now.Place[i], blend) : Now.Place[i];
    }

    public override void _Process(double delta)
    {
        if (!Paused) _time += delta;
        if (_takesUp >= 0 && !BuildMenu.IsHeld(OpenTab)) { StartPlacing(_takesUp); _takesUp = -1; }
        double played = Paused || Frozen ? 0 : delta * Speed;
        _clock += played;
        if (!_started) { _started = true; if (Base == null || !Settings.Has(Habit.Hints)) Announce(Now.Found.All(f => f) ? "Take the vents while the sea is out" : Now.Wave != null ? "Build your base, and be ready for the first wave" : "Send units out to find the vents and the enemy", new Color("f5b041")); Welcome(); _lastOrder = 0; }
        if (played > 0) AdvanceMatch(played); else SaveStandingStill();
        MoveCamera((float)delta);
        _sounds.Follow(Tides, _focus, _yaw, _zoom, Now, _done, Paused || Frozen, (float)delta);
        FollowCommanders((float)delta);
        ReadPointer();
        FindPlace();
        FindTarget();
        Alerts.Rest(_time);
        if (!Paused) Routes.Update(delta);
        ShowTide = Keys.Holds(Act.TidePreview);
        DrawGhost();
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
        while (Match.World.Tick < tick && Match.Winner < 0) { Match.World.Events.Clear(); Match.Step(); Witness.Note(Match); Course.Note(Match); }
        if (Fog == null) return;
        Now.Read(Match);
        Fog.Read(Now);
        Fog.Settle();
    }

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
            if (Match.Log[orders].Command is { Player: Player } click)
                switch (click.Kind)
                {
                    case OrderKind.Build when click.Type >= 0: _sounds.Voices.Announce(Match.World.Types[click.Type].IsBuilding ? "build_start" : "unit_order"); break;
                    case OrderKind.Sell: _sounds.Voices.Announce("sold"); break;
                    case OrderKind.Cancel: _sounds.Voices.Announce("job_cancelled"); break;
                }
        ShowTick();
        FollowCommanders((float)TickLength);
        _sounds.Voices.Follow(TickLength);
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
            if (!_step.IsCompleted)
            {
                TimeSpan rest = MostWork - Stopwatch.GetElapsedTime(start);
                if (delta < TickLength || rest <= TimeSpan.Zero || !_step.Wait(rest)) break;
            }
            NextTick();
            if (Stopwatch.GetElapsedTime(start) > MostWork) break;
        }
        _sinceTick = Math.Min(_sinceTick, 2 * TickLength); // what is missed by more than this is not caught up
    }

    /// <summary>Shows what the last tick has brought and starts the next one.</summary>
    private void NextTick()
    {
        if (!ShowTick()) return;
        GiveOrders();
        StartStep(true);
    }

    /// <summary>Shows what the last tick has brought. The same one again does no harm. Tells whether the match goes on.</summary>
    private bool ShowTick()
    {
        CheckStep();
        (_before, Now, _spare) = (Now, _spare, _before);
        Now.Events.Clear();
        Witness.Note(Match); // before the picture of the tick takes the events away
        Now.Read(Match, _before);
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
        Discover();
        LeaveTrails();
        WatchSky();
        for (int team = 0; team < Now.Score.Length; team++)
            if (_before.Score[team] < NearlyWon && Now.Score[team] >= NearlyWon)
            {
                _sounds.Voices.Announce(team == Side ? "winning" : "losing");
                if (team != Side) Alerts.Add(AlertKind.Score, StartView, side: team).Text = $"{Sides.Enemy(team)} needs only {Match.PointsToWin - Now.Score[team]} more points";
            }
        for (int v = 0; v < Now.Owner.Length; v++)
            if (Now.Contested[v] && !_before.Contested[v] && Now.Owner[v] == Side) { Alerts.Add(AlertKind.VentThreat, VentPlace(v), vent: v, side: Visitor(v)); _sounds.Voices.Announce("vent_threat"); }
        TellPlaces();
        TellStates();
        TellEndOfStrikes();
        Alerts.Update(_clock);
        WatchTide();
        if (_orders.Count == 0 && Now.Tick > 100) LongestWait = Math.Max(LongestWait, Now.Tick * TickLength - _lastOrder);
        foreach (Event e in Now.Events) if (e.Kind == EventKind.Arrived && e.Other == Player) Alerts.Add(Now.Kind[e.Unit] == Mover.Fixed ? AlertKind.Built : AlertKind.Arrived, Now.Place[e.Unit], e.Unit, Now.Type[e.Unit]);
        UnitType[] arrived = [.. Now.Events.Where(e => e.Kind == EventKind.Arrived && e.Other == Player).Select(e => Match.World.Types[Now.Type[e.Unit]])];
        if (arrived.Length > 0) _sounds.Play("arrive");
        if (Voices.ArrivalOf(arrived, Nation?.Id ?? "") is { } words) _sounds.Voices.Announce(words);
        if (arrived.Any(t => t.IsBuilding)) _sounds.Voices.Announce("built");
        HearCommanders();
        if (Now.Winner >= 0) { _done = true; _sounds.Voices.Announce(Now.Winner == Side ? "victory" : "defeat"); DropCapture(); Finished?.Invoke(); return false; }
        NoteTheFallen();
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
        if (!_follows || Now.PlayerOut) return;
        if (Base != null && Settings.AtOnce != _atOnce) Match.Give(new Command(Player, OrderKind.SetAtOnce, _atOnce = Settings.AtOnce, -1, []));
        int[] units = _greeted ? [.. Now.Events.Where(e => e.Kind == EventKind.Arrived && e.Other == Player).Select(e => e.Unit)] : [.. Enumerable.Range(0, Now.Count).Where(i => Now.Player[i] == Player)];
        _greeted = true;
        units = [.. units.Where(i => Now.Alive[i] && Now.Kind[i] != Mover.Fixed)];
        int[] able = Settings.Has(Habit.AllAbilities) ? [.. units.Where(i => Match.World.Types[Now.Type[i]].Ability != Ability.None && !Now.Auto[i])] : [];
        if (Settings.NewStance != Stance.Guard && units.Length > 0) Match.Give(Now.WithIds(new Command(Player, OrderKind.SetStance, (int)Settings.NewStance, -1, units)));
        if (Settings.Has(Habit.GoHome) && units.Length > 0) Match.Give(Now.WithIds(new Command(Player, OrderKind.SetCare, 1, -1, units)));
        if (able.Length > 0) Match.Give(Now.WithIds(new Command(Player, OrderKind.SetAuto, 1, -1, able)));
    }

    /// <summary>Stops the match so that the player can think and give orders, or lets it go on.</summary>
    public void Freeze()
    {
        if (_done) return;
        Frozen = !Frozen;
        if (!Frozen) Say("Go!");
        _sounds.Voices.Announce(Frozen ? "paused" : "go");
    }

    public void ChangeSpeed(int step)
    {
        int before = SpeedStep;
        SpeedStep = Math.Clamp(SpeedStep + step, 0, Speeds.Length - 1);
        if (SpeedStep != before) Say($"Game speed {Speed:0.##}x");
    }

    /// <summary>The first words, and what kind of match it is.</summary>
    private void Welcome()
    {
        _sounds.Voices.Announce("welcome");
        _sounds.Voices.Announce(Tides.Still ? "still_sea" : Now.Found.All(f => f) ? "start_vents" : "start_search");
    }

    private void Announce(string text, Color colour) => Announced?.Invoke(text, colour);
}
