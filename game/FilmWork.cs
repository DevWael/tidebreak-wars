using System.IO.Compression;
using Godot;
using TidebreakWars.Film;
using Script = TidebreakWars.Film.Script;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>A part of a film that is played without a jump: one place, one time, some shots.</summary>
public sealed class FilmStage
{
    /// <summary>What it is about.</summary>
    public required Scene Scene { get; init; }
    /// <summary>When it begins on the screen, in seconds, and how long it is.</summary>
    public required double Begins { get; init; }
    public required double Lasts { get; init; }
    /// <summary>Of a strike: this is where it is launched, and the next stage is where it hits.</summary>
    public bool Leaves { get; init; }
    public FilmShot[] Shots = [];
    /// <summary>The match at its beginning, packed as in a save, and the number of the next order.</summary>
    private byte[]? _packed;
    private int _length;
    internal void Keep(byte[] state)
    {
        using var small = new MemoryStream();
        using (var zip = new DeflateStream(small, CompressionLevel.Fastest, true)) zip.Write(state);
        (_packed, _length) = (small.ToArray(), state.Length);
    }
    internal byte[] Whole()
    {
        var state = new byte[_length];
        using var zip = new DeflateStream(new MemoryStream(_packed!, false), CompressionMode.Decompress);
        zip.ReadExactly(state);
        return state;
    }
    internal int StateSize => _packed?.Length ?? 0;
    internal int Next;
    /// <summary>The shot of a moment, counted from the beginning of the stage.</summary>
    public (FilmShot Shot, double At, int Number) ShotAt(double seconds)
    {
        int n = 0;
        while (n < Shots.Length - 1 && seconds >= Shots[n].Seconds) seconds -= Shots[n++].Seconds;
        return (Shots[n], seconds, n);
    }
}

/// <summary>
/// Everything of a film that is worked out before it is seen, beside the drawing: it plays the whole tape once and looks for the great
/// moments, chooses them and the music, and then rehearses each scene and puts the cameras up. The film can begin as soon as its first
/// scenes are ready. It begins to work when it is made.
/// </summary>
public sealed class FilmWork : IDisposable
{
    public const double Opens = 7.6, Rings = 1.3;   // seconds: of the opening, and between the last chord and the music of the end
    internal const int RunIn = 32;                  // ticks that are played in the black before a scene
    private const int Ahead = 3;                    // so many scenes are ready before the film begins

    public readonly Showing Show;
    public readonly Scout Scout;
    public Script? Script { get; private set; }
    public Score? Score { get; private set; }
    public FilmStage[] Stages { get; private set; } = [];
    private volatile int _ready;
    private volatile bool _failed;
    private readonly CancellationTokenSource _end = new();
    private readonly double _sting;

    /// <summary>How many of the stages can be shown.</summary>
    public int Ready => _ready;
    public bool Failed => _failed;
    /// <summary>For measuring: when the tape was played through, and when each stage was ready, in seconds after the beginning.</summary>
    public readonly List<double> Times = [];
    /// <summary>And how much of it was playing the scenes and not looking for places for the camera.</summary>
    public double Takes { get; private set; }
    public string? Wrong { get; private set; }
    public bool CanBegin => Stages.Length > 0 && _ready >= Math.Min(Ahead, Stages.Length);
    /// <summary>How far the work is until the film can begin, from 0 to 1.</summary>
    public float Done => Stages.Length == 0 ? 0.75f * Math.Max(0, Show.Timeline.Reached) / Math.Max(1, Show.Tape.Ticks) : 0.75f + 0.25f * Math.Min(1, _ready / (float)Math.Min(Ahead, Stages.Length));

    /// <summary>When the music sets in and the name of the battle stands on the screen, when the first scene begins, when the last chord falls, and when all is over. In seconds of the film.</summary>
    public double MusicAt => Opens;
    public double TitleUntil => Opens + Score!.Title * Score.Piece.Unit;
    public double LastBlow => Opens + Score!.Length;
    public double Over { get; private set; }

    /// <summary>Only for the main thread. The land of the map must be there already, and the colours of the match chosen: see Main.Film.cs.</summary>
    /// <param name="onlyOwn">See <see cref="Showing.OnlyOwn"/>.</param>
    /// <param name="also">Who else wants to see the whole match go by, on the same thread.</param>
    public FilmWork(ReplayHead head, Tape tape, bool onlyOwn = false, Action<Match>? also = null)
    {
        FilmSet.Measure(Landscape.Of(tape.Setup.Map));
        Scout = new Scout(onlyOwn ? tape.Setup.Players[head.Me].Side : -1);
        Show = new Showing(head, tape, onlyOwn, also == null ? Scout.Note : match => { Scout.Note(match); also(match); }) { Filmed = true };
        _sting = head.Result == ReplayResult.Left ? 3.4 : Rings + Sounds.Load(head.Result == ReplayResult.Won ? "music_win" : "music_loss").GetLength();
        Beside.Run(Prepare);
    }

    /// <summary>For the film behind the first screen: only these places and times, in the order of the match, and not what the editor chooses. See FilmStrip.</summary>
    internal static Scene[]? Wanted { get; set; }

    private void Prepare()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            while (!Show.Timeline.Done) { if (_end.IsCancellationRequested || Beside.Ends) return; Thread.Sleep(15); }
            if (Show.Timeline.Wrong is { } wrong) throw new BrokenSaveException(wrong);
            Times.Add(clock.Elapsed.TotalSeconds);
            Script = Editor.Cut(Scout);
            if (Wanted is { } wanted) Script = Script with { Scenes = [Script.Scenes[0], .. wanted, Script.Scenes[^1]], Climax = wanted.Length + 1 };
            Score = Score.For(Script);
            Over = LastBlow + _sting;
            FilmStage[] stages = [.. Divide()];
            var kept = new List<FilmStage>();
            foreach (FilmStage stage in stages)
            {
                if (_end.IsCancellationRequested) return;
                Rehearse(stage);
                Times.Add(clock.Elapsed.TotalSeconds);
                kept.Add(stage);
                if (kept.Count == 1) Stages = stages;
                _ready = kept.Count;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception problem) { (Wrong, _failed) = ($"{problem.GetType().Name}: {problem.Message}\n{problem.StackTrace}", true); }
    }

    /// <summary>One stage for each scene, and two for a strike: where it leaves and where it hits.</summary>
    private IEnumerable<FilmStage> Divide()
    {
        double unit = Score!.Piece.Unit, at = TitleUntil;
        yield return new FilmStage { Scene = Script!.Scenes[0], Begins = 0, Lasts = Opens };
        for (int n = 1; n < Script.Scenes.Length; n++)
        {
            Scene scene = Script.Scenes[n];
            int units = Score.Units[n - 1];
            bool last = n == Script.Scenes.Length - 1;
            if (scene.Kind == SceneKind.Strike && units * unit > 6)
            {
                int first = Math.Max(1, (int)Math.Round(3.6 / unit));
                yield return new FilmStage { Scene = scene, Begins = at, Lasts = first * unit, Leaves = true };
                yield return new FilmStage { Scene = scene, Begins = at + first * unit, Lasts = (units - first) * unit };
            }
            else yield return new FilmStage { Scene = scene, Begins = at, Lasts = units * unit + (last ? _sting : 0) };
            at += units * unit;
        }
    }

    /// <summary>The largest fight that is not the great moment itself.</summary>
    private Scene? Above => Script!.Scenes.Where((s, n) => n != Script.Climax && s.Kind is SceneKind.Clash or SceneKind.BaseFalls or SceneKind.Landing or SceneKind.Hero).MaxBy(s => (s.Worth, -s.Tick));

    private void Rehearse(FilmStage stage)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Scene scene = stage.Scene;
        MatchSetup setup = Show.Tape.Setup;
        double unit = Score!.Piece.Unit;
        bool slow = Script!.Scenes[Script.Climax] == scene, strike = scene.Kind == SceneKind.Strike, leaves = stage.Leaves;
        int[] units = Score.Shots((int)Math.Round((stage.Lasts - (scene.Kind == SceneKind.End ? _sting : 0)) / unit));
        bool wanted = Wanted?.Contains(scene) == true;
        double begins = wanted || scene.Kind == SceneKind.Opening ? scene.Tick : leaves ? scene.From.Tick - 8 : strike ? scene.Tick - unit * 20 : scene.Tick - FilmDirector.Before(scene.Kind, units, unit, slow);
        int from = Math.Clamp((int)begins - RunIn, 0, Math.Max(0, Show.Ticks - 1));
        (MatchState state, Projector projector) = Show.Timeline.Reach(from, _end.Token).GetAwaiter().GetResult();
        Match match = state.Match;
        stage.Next = state.OrdersBefore + match.Log.Count;
        stage.Keep(state.Save(orders: false));
        Map map = match.World.Map;
        int home = map.Home(match.World.StartOf(Show.Head.Me), Mover.Land);
        (int x, int y) = leaves ? (scene.From.X, scene.From.Y) : scene.X >= 0 ? (scene.X, scene.Y) : (map.CentreX(home), map.CentreY(home));
        // A match that nobody won ends where most of the own army is.
        if (scene.X < 0 && scene.Kind == SceneKind.End) (x, y) = Crowd(match, scene.Side >= 0 ? scene.Side : match.World.SideOf(Show.Head.Me)) ?? (x, y);
        Scene placed = scene with { X = x, Y = y };
        var middle = new Vector3(x / 1000f, 0, y / 1000f);
        int until = (int)(begins + stage.Lasts * 20 * (scene.Kind is SceneKind.Opening or SceneKind.End ? 1.6 : 2.6)) + 40;
        var take = new Take(match, projector.Step, Math.Min(until, Show.Ticks), middle, Show.Eyes);
        Takes += clock.Elapsed.TotalSeconds;
        Landscape land = Landscape.Of(setup.Map);
        var set = new FilmSet(land, take);
        bool dark = setup.Hour == DayChoice.Night || setup.Hour == DayChoice.Changing && NightView.DarkAt(match.World.Day, from) > 0.7f;
        Vector3? sun = dark ? null : Basis.FromEuler(new Vector3(Mathf.DegToRad(-20), Mathf.DegToRad(land.Air.Sun?[1] ?? -92), 0)).Z;
        var director = new FilmDirector(take, set, sun, new Vector2(land.MapWide, land.MapHigh));
        if (wanted) director.LookAt(new Vector3(x / 1000f, Math.Max(Snapshot.GroundAt(map, x, y), take.Level), y / 1000f), begins, 8, scene.Kind != SceneKind.Opening);
        else if (scene.Kind == SceneKind.Opening) director.Open(begins, stage.Lasts, match.World.SideOf(Show.Head.Me));
        else if (leaves) director.Launch(new Vector3(x / 1000f, Snapshot.GroundAt(map, x, y), y / 1000f), scene.From.Tick, stage.Lasts, Power.Of(match.World.Types[scene.Weapon])!);
        else if (strike) director.Blast(placed, begins, stage.Lasts, unit, slow, Power.Of(match.World.Types[scene.Weapon])!);
        else director.Play(placed, units, unit, slow, scene.Kind == SceneKind.End ? _sting : 0, above: scene == Above);
        stage.Shots = [.. director.Shots];
    }

    /// <summary>Where a side has most of what it is worth.</summary>
    private static (int, int)? Crowd(Match match, int side)
    {
        World world = match.World;
        const int size = 60_000;
        var all = new Dictionary<(int, int), (long X, long Y, int Count, long Worth)>();
        for (int i = 0; i < world.Count; i++)
        {
            if (!world.Alive[i] || world.Team[i] != side || world.TypeOf(i).IsOfPlace) continue;
            var key = (world.X[i] / size, world.Y[i] / size);
            var so = all.GetValueOrDefault(key);
            all[key] = (so.X + world.X[i], so.Y + world.Y[i], so.Count + 1, so.Worth + world.TypeOf(i).Cost);
        }
        if (all.Count == 0) return null;
        var best = all.OrderByDescending(a => a.Value.Worth).ThenBy(a => a.Key).First().Value;
        return ((int)(best.X / best.Count), (int)(best.Y / best.Count));
    }

    /// <summary>The match at the beginning of a stage, ready to be drawn. It takes a moment, so it is asked for one stage ahead.</summary>
    public Task<(MatchState State, Projector Projector)> Load(FilmStage stage) => Beside.Run(() =>
        (MatchState.Load(stage.Whole(), fresh: MatchState.Begin(new Match(Show.Tape.Setup, replay: true), replay: true)), new Projector(Show.Tape, stage.Next)));

    public void Dispose()
    {
        _end.Cancel();
        Show.Dispose();
    }
}
