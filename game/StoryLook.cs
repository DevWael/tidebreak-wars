using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: pictures of the living map of a tape. --saga=FOLDER --tape=FILE --story-at=2,6,10.5 (seconds of the story; "turn" is the
/// turning point), --alone (the map without its page). --table: the end of the match with its table as the player gets it, without the 3D picture, and with --story-at the page behind it.
/// See tools/story.sh.
/// </summary>
public sealed partial class StoryLook(Main main, string folder) : Node
{
    public override async void _Ready()
    {
        int code = 0;
        RenderingServer.RenderLoopEnabled = false; // needs --fixed-fps: only what is photographed is drawn
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); code = 1; }
        System.Environment.Exit(code); // it only takes pictures, so nothing has to be put away
    }

    /// <summary>Plays a tape through and gives what the map shows.</summary>
    internal static (Saga Saga, ReplayHead Head, Tape Tape) Read(string file, int eyes = -1)
    {
        byte[] bytes = File.ReadAllBytes(file);
        (_, ReplayHead? front) = ReplayFile.Front(new MemoryStream(bytes));
        (SaveTrouble trouble, ReplayHead? head, Tape? tape) = ReplayFile.Open(bytes, front?.Build ?? "");
        if (tape == null) throw new InvalidOperationException($"The tape cannot be opened: {trouble}");
        return Read(head!, tape, eyes);
    }

    internal static (Saga Saga, ReplayHead Head, Tape Tape) Read(ReplayHead head, Tape tape, int eyes = -1)
    {
        (MatchState state, Projector projector) = Projector.Begin(tape);
        Match match = state.Match;
        match.World.KeepEvents = true;
        var (story, chart) = (new Story(), new Chart(eyes));
        while (match.World.Tick < tape.Ticks)
        {
            int tick = match.World.Tick;
            projector.Step(match);
            if (match.World.Tick == tick) break;
            story.Note(match);
            chart.Note(match);
            match.World.Events.Clear();
        }
        return (Saga.Of(chart, story, [.. tape.Setup.Players.Select(p => p.Side)], match.Winner, tape.Setup.Players[head.Me].Side, match.World.Map), head, tape);
    }

    private async Task Run()
    {
        Directory.CreateDirectory(folder);
        if (OS.GetCmdlineUserArgs().Contains("--table")) { await Table(); return; }
        (Saga saga, ReplayHead head, Tape tape) = Read(Curtain.Option("tape")!, Curtain.Option("eyes")?.ToInt() ?? -1);
        Battle.Player = (byte)head.Me;
        Paint.Choose(tape.Setup);
        main.Close();
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        var back = new ColorRect { Color = new Color("0a141c") };
        back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(back);
        if (!OS.GetCmdlineUserArgs().Contains("--alone"))
        {
            var page = new StoryPage(new StoryWork(head, tape, false), saga, false);
            page.Film += () => { };
            layer.AddChild(page);
            if (OS.GetCmdlineUserArgs().Contains("--time")) await Measure(page);
            foreach (string wanted in (Curtain.Option("story-at") ?? "turn").Split(',')) { page.Hold(wanted == "turn" ? page.Map.Turned : wanted.ToFloat()); await Save($"page-{wanted.PadLeft(4, '0')}"); }
            return;
        }
        var map = new StoryMap(saga, tape.Setup.Map);
        layer.AddChild(map);
        map.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach (string wanted in (Curtain.Option("story-at") ?? "3,6,9,12,15,18,20").Split(','))
        {
            map.Seconds = wanted == "turn" ? saga.Clock.SecondsAt(saga.Turned?.Tick ?? 0) : wanted.ToFloat();
            await Save($"story-{wanted.PadLeft(4, '0')}");
            GD.Print($"{wanted}: tick {map.Tick:F0}");
        }
    }

    /// <summary>What the page costs the processor for a picture.</summary>
    private async Task Measure(StoryPage page)
    {
        for (int n = 0; n < 10; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var took = new List<double>();
        for (int n = 0; n < 400; n++)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            page.Hold(StoryClock.Lasts * n / 400);
            page.Map.Paint();
            took.Add(System.Diagnostics.Stopwatch.GetElapsedTime(now).TotalMilliseconds);
        }
        took.Sort();
        GD.Print($"{took[200]:F2} ms for a picture of the map without its drawing, {took[380]:F2} in the slowest twentieth");
    }

    private async Task Table()
    {
        string file = Curtain.Option("tape")!;
        byte[] bytes = File.ReadAllBytes(file);
        (_, ReplayHead? front) = ReplayFile.Front(new MemoryStream(bytes));
        (_, ReplayHead? head, Tape? tape) = ReplayFile.Open(bytes, front?.Build ?? "");
        (_, _, Tape? own) = ReplayFile.Open(bytes, front?.Build ?? ""); // the one that is played has a person in it
        int before = tape!.Ticks - 2 * Tide.TicksPerSecond;
        (MatchState state, Projector projector) = Projector.Begin(own!);
        string kept = $"{file}.{before}.state";
        if (File.Exists(kept)) { state = MatchState.Load(File.ReadAllBytes(kept), fresh: state); projector = new Projector(own!, state.OrdersBefore); }
        else
        {
            while (state.Match.World.Tick < before) projector.Step(state.Match);
            File.WriteAllBytes(kept, state.Save(orders: false));
        }
        GetViewport().Disable3D = true;
        main.StageEnd(head, tape, state, projector);
        while (!main.HasScreen || !main.KnowsStory) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        for (int n = 0; n < 240; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await Save("table");
        if (Curtain.Option("story-at") is not { } moments) return;
        main.FindChildren("Story", "Button", true, false).OfType<Button>().First().EmitSignal(BaseButton.SignalName.Pressed); // no text
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        StoryPage page = main.FindChildren("*", "", true, false).OfType<StoryPage>().First(); // no text
        foreach (string wanted in moments.Split(','))
        {
            page.Hold(wanted == "turn" ? page.Map.Turned : wanted.ToFloat());
            await Save($"page-{wanted.PadLeft(4, '0')}");
        }
    }

    private async Task Save(string name)
    {
        RenderingServer.RenderLoopEnabled = true;
        for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using Image picture = GetViewport().GetTexture().GetImage();
        picture.SaveWebp($"{folder}/{name}.webp", true, 0.92f);
        RenderingServer.RenderLoopEnabled = false;
        GD.Print($"{name} is there");
    }
}
