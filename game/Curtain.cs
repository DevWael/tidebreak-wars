using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: pictures of the first and the last minute. --curtain=FOLDER with the options of Main.WantedTeams (--teams=1v1 --map=... --countries=...),
/// --start-at=1,3,5 (seconds of the flight; "end" is the first picture of the match), --brief. Or the end of a match on a tape:
/// --tape=FILE --end-at=1,3,6 (seconds after the last tick; "table" is the table when it knows the story). The state shortly before the end is kept beside the tape. --fleet=6 puts so many ships to a harbour.
/// Start it with --fixed-fps 20: what lies between two pictures is played and not drawn. See tools/curtain.sh.
/// </summary>
public sealed partial class Curtain(Main main, string folder) : Node
{
    internal static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private readonly System.Diagnostics.Stopwatch _watch = System.Diagnostics.Stopwatch.StartNew();

    public override async void _Ready()
    {
        ProcessPriority = -20;
        int code = 0;
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); code = 1; }
        System.Environment.Exit(code); // it only takes pictures, so nothing has to be put away
    }

    private async Task Run()
    {
        RenderingServer.RenderLoopEnabled = false; // needs --fixed-fps
        Main.Curtains = true;
        if (Option("start-at") is { } moments) await TakeStart(moments.Split(','));
        if (Option("downfall") is { } falls) await TakeDownfall(falls.Split(','), (Option("end-at") ?? "1,3,6,9").Split(','));
        if (Option("tape") is { } tape) await TakeEnd(tape, (Option("end-at") ?? "1,3,5,7,9,11,table").Split(','));
    }

    private async Task TakeStart(string[] moments)
    {
        MatchSetup setup = Main.WantedTeams((ulong)(Option("seed")?.ToInt() ?? 3), true)!;
        Battle battle = main.StartMatch(NightView.WantedDay is { } day ? setup with { Hour = day } : setup);
        GD.Print($"the match stands after {_watch.Elapsed.TotalSeconds:F0} s");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (!battle.PrepareOverture(OS.GetCmdlineUserArgs().Contains("--brief"))) throw new InvalidOperationException("There is no start");
        GD.Print($"the way took {clock.ElapsedMilliseconds} ms, past {battle.Flown!.Passes}, {battle.Flown.OverSea:P0} over the sea, {battle.Flown.Lasts} s");
        GD.Print($"convoy: {battle.Convoy}");
        for (double at = 0; at <= battle.Flown.Lasts + 0.01; at += 0.7) { Eye eye = battle.Flown.At(at); GD.Print($"{at,4:F1} s at {eye.Place.X:F0} {eye.Place.Y:F0} {eye.Place.Z:F0}, looks at {eye.Target.X:F0} {eye.Target.Y:F0} {eye.Target.Z:F0}, {(at > 0 ? battle.Flown.At(at - 0.05).Place.DistanceTo(eye.Place) / 0.05 : 0):F0} m/s"); }
        if (OS.GetCmdlineUserArgs().Contains("--plan")) return;
        main.OpenStart(battle);
        foreach (string wanted in moments)
        {
            if (wanted == "end") while (battle.Opening) await Frame();
            else while (battle.Opening && battle.Opened < wanted.ToFloat() - 0.21) await Frame();
            GD.Print($"{wanted} is there after {_watch.Elapsed.TotalSeconds:F0} s");
            await Save($"start-{wanted.PadLeft(4, '0')}");
        }
    }

    private async Task TakeEnd(string file, string[] moments)
    {
        byte[] bytes = File.ReadAllBytes(file);
        (_, ReplayHead? front) = ReplayFile.Front(new MemoryStream(bytes));
        (SaveTrouble trouble, ReplayHead? head, Tape? tape) = ReplayFile.Open(bytes, front?.Build ?? "");
        (_, _, Tape? own) = ReplayFile.Open(bytes, front?.Build ?? ""); // the one that is played has a person in it
        if (tape == null || own == null) throw new InvalidOperationException($"The tape cannot be opened: {trouble}");
        int before = tape.Ticks - 4 * Tide.TicksPerSecond;
        (MatchState state, Projector projector) = Projector.Begin(own);
        string kept = $"{file}.{before}.state";
        if (File.Exists(kept)) { state = MatchState.Load(File.ReadAllBytes(kept), fresh: state); projector = new Projector(own, state.OrdersBefore); }
        else
        {
            while (state.Match.World.Tick < before) projector.Step(state.Match);
            File.WriteAllBytes(kept, state.Save(orders: false));
        }
        GD.Print($"at tick {state.Match.World.Tick} after {_watch.Elapsed.TotalSeconds:F0} s");
        if (Option("fleet")?.ToInt() is > 0 and var fleet && state.Match is { Harbour: { } harbour } match)
        {
            // More ships near the harbour than the match had.
            int[] water = [.. Enumerable.Range(0, match.World.Map.Cells).Where(c => match.World.Map.Has(c) && !match.World.Map.IsBlocked(c) && !match.World.Map.IsBarred(Mover.Ship, c) && !match.World.Map.IsClosed(Mover.Ship, c, before)).OrderBy(c => Math.Pow(c % match.World.Map.Width - harbour.Cell % match.World.Map.Width, 2) + Math.Pow(c / match.World.Map.Width - harbour.Cell / match.World.Map.Width, 2)).Where((_, n) => n % 120 == 119).Take(fleet)];
            typeof(Harbour).GetProperty("Holder")!.SetValue(harbour, 0);
            harbour.Held[0] = Harbour.Goal - 1; // whatever ended this match, here it is the harbour
            foreach (int cell in water) match.World.Add(match.Own(0, cell % 2 == 0 ? Role.Warship : Role.Raider), 0, cell);
        }
        Battle battle = main.StageEnd(moments.Contains("table") ? head : null, tape, state, projector);
        while (battle.Ending == null) await Frame();
        GD.Print($"the match is over after {_watch.Elapsed.TotalSeconds:F0} s, won by {battle.Now.Winner}");
        foreach (string wanted in moments)
        {
            if (wanted == "table") { while (battle.Ending != Battle.LastPart.Field || !main.KnowsStory) await Frame(); for (int n = 0; n < 80; n++) await Frame(); }
            else while (battle.EndedFor < wanted.ToFloat() - 0.11) await Frame();
            GD.Print($"{wanted}: {battle.Ending}, {battle.Finality}");
            await Save($"end-{wanted.PadLeft(4, '0')}");
        }
    }

    /// <summary>Draws the next four pictures, for shadows and smoothing, and keeps the last.</summary>
    internal async Task Save(string name)
    {
        RenderingServer.RenderLoopEnabled = true;
        for (int n = 0; n < (OS.GetCmdlineUserArgs().Contains("--rough") ? 2 : 4); n++) await Frame();
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using Image picture = GetViewport().GetTexture().GetImage();
        picture.SaveWebp($"{folder}/{name}.webp", true, 0.92f);
        RenderingServer.RenderLoopEnabled = false;
        GD.Print($"{name} after {_watch.Elapsed.TotalSeconds:F0} s");
    }

    internal async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    public override void _Process(double delta) { if (SavePicture.AtWork) RenderingServer.RenderLoopEnabled = true; }
}
