using System.Text;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the speed test measures: every picture of a battle that goes on, and what one is made of while it stands still.
public partial class SpeedTest
{
    /// <summary>What was measured of some pictures, in ms.</summary>
    private readonly record struct Reading(double Frame, double Slow, double Card, double Processor)
    {
        public double Rate => 1000 / Math.Max(Frame, 0.001);
    }

    // The times of the drawing and of the graphics card that Godot tells are those of so many pictures ago.
    private static readonly int Behind = ProjectSettings.GetSetting("rendering/rendering_device/vsync/frame_queue_size", 2).AsInt32();

    // ---- Every picture ----

    private struct Picture
    {
        public double At, Frame, Scripts, Setup, Drawing, Card, Pause; // At: seconds after the first one; the others ms
        public ulong Programs;
    }

    // Room is made before, so that the measuring itself asks for no memory.
    private readonly Picture[] _pictures = new Picture[12_000];
    private readonly double[] _shares = new double[12_000 * Spent.Names.Length], _one = new double[Spent.Names.Length];
    private int _count;
    private bool _records;
    private ulong _first, _last, _compiled;
    private double _paused;
    private long _asked;
    private (int Small, int Middle, int Large) _cleaned;
    private TimeSpan _translated; // see Rehearsal
    private long _pieces;

    private void Record()
    {
        (_count, _first, _last, _compiled) = (0, 0, 0, Graphics.Compiled());
        (_paused, _asked) = (GC.GetTotalPauseDuration().TotalMilliseconds, GC.GetTotalAllocatedBytes());
        (_translated, _pieces) = (System.Runtime.JitInfo.GetCompilationTime(true), System.Runtime.JitInfo.GetCompiledMethodCount(true));
        _stops = new CleanUps();
        _cleaned = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
        Spent.Switch(true);
        if (!_records) GetTree().ProcessFrame += Note;
        _records = true;
    }

    private CleanUps _stops = new();

    private void StopRecording()
    {
        if (_records) GetTree().ProcessFrame -= Note;
        _records = false;
    }

    // At the beginning of each picture: the one before it is over now.
    private void Note()
    {
        ulong now = _strain.Began;
        Spent.Take(_one);
        _stops.Look();
        if (_last == 0) { (_first, _last) = (now, now); return; }
        if (_count == _pictures.Length) return;
        double paused = GC.GetTotalPauseDuration().TotalMilliseconds;
        ulong compiled = Graphics.Compiled();
        _pictures[_count] = new Picture
        {
            At = (_last - _first) / 1e6, Frame = (now - _last) / 1000.0, Scripts = _strain.Scripts, Setup = Strain.Setup, Drawing = _strain.Drawing, Card = _strain.Card,
            Pause = paused - _paused, Programs = compiled - _compiled,
        };
        _one.CopyTo(_shares, _count++ * _one.Length);
        (_last, _paused, _compiled) = (now, paused, compiled);
    }

    /// <summary>A battle that goes on, as in a match, with everything that is told about it.</summary>
    /// <param name="longest">How many of the longest pictures are taken apart. 0: only the line with the result.</param>
    private async Task<Reading> Live(int choice, double seconds, int longest)
    {
        Use(choice);
        await Fight(1.2);
        bool alone = _proof.IsCompleted;
        World world = _battle!.Match.World;
        int Units() => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Kind[i] != Mover.Fixed);
        int units = Units();
        Record();
        double began = Now;
        while (_count < (_quick ? Behind + 4 : 40) || !_quick && Now - began < seconds) await Frames(1);
        StopRecording();
        _battle!.Paused = true;
        double paused = GC.GetTotalPauseDuration().TotalMilliseconds;
        long asked = GC.GetTotalAllocatedBytes() - _asked;
        (int small, int middle, int large) = (GC.CollectionCount(0) - _cleaned.Small, GC.CollectionCount(1) - _cleaned.Middle, GC.CollectionCount(2) - _cleaned.Large);
        (long ticks, double tick, double longestTick) = Spent.TakeRules();
        Spent.Switch(false);

        // The drawing and the graphics card of a picture were told some pictures later.
        int count = _count - Behind;
        for (int n = 0; n < count; n++) (_pictures[n].Drawing, _pictures[n].Card) = (_pictures[n + Behind].Drawing, _pictures[n + Behind].Card);
        Picture[] all = _pictures[..count];
        double[] frames = [.. all.Select(p => p.Frame).Order()];
        double usual = frames[count / 2];
        Picture worst = all.MaxBy(p => p.Frame);
        var r = new Reading(frames.Average(), frames[(int)(count * 0.99)], Middle(all.Select(p => p.Card)), Middle(all.Select(p => p.Scripts + p.Setup + p.Drawing)));
        Report("");
        Report($"{(Good(r) ? "PASS" : r.Rate >= 0.9 * Goal ? "CLOSE" : "FAIL")} · {_map} · {Named(Video.Preset)}, 3D {Size()} · average {r.Rate:F0} fps · slowest 1% {1000 / r.Slow:F0} fps · longest picture {worst.Frame:F0} ms at {worst.At:F1} s · {units} units at first, {Units()} at the end, and {_houses} buildings"); // no text
        Report($"  {count} pictures in {all[^1].At:F1} s, usual {usual:F1} ms, {frames.Count(f => f > 1.5 * usual)} over 1.5 times that, {frames.Count(f => f > 2 * usual)} over twice · graphics card {r.Card:F1} ms, processor {r.Processor:F1} ms: scripts {Middle(all.Select(p => p.Scripts)):F1}, setup {Middle(all.Select(p => p.Setup)):F1}, drawing {Middle(all.Select(p => p.Drawing)):F1}"); // no text
        if (longest == 0) return r;
        Report("  The longest, in ms:"); // no text
        foreach ((int n, Picture p) in Enumerable.Range(0, count).Select(n => (n, all[n])).OrderByDescending(p => p.Item2.Frame).Take(longest))
        {
            double rest = p.Frame - p.Scripts - p.Setup - p.Drawing;
            string inside = string.Join(", ", Enumerable.Range(0, Spent.Names.Length).Select(s => (Name: Spent.Names[s], Took: _shares[n * Spent.Names.Length + s])).OrderByDescending(s => s.Took).Take(2).Where(s => s.Took > 0.5).Select(s => $"{s.Name} {s.Took:F1}"));
            Report($"    {p.Frame,5:F1} at {p.At:F1} s = scripts {p.Scripts:F1}{(inside == "" ? "" : $" ({inside})")} + setup {p.Setup:F1} + drawing {p.Drawing:F1} + waiting {Math.Max(0, rest):F1} · graphics card {p.Card:F1}{(p.Pause > 0.05 ? $" · clean-up {p.Pause:F1}" : "")}{(p.Programs > 0 ? $" · {p.Programs} new programs" : "")}"); // no text
        }
        if (longest == 1) return r;
        // What the processor does for a picture. What the parts leave of the scripts is the engine that calls them.
        double[] mean = [.. Enumerable.Range(0, Spent.Names.Length).Select(s => Enumerable.Range(0, count).Average(n => _shares[n * Spent.Names.Length + s]))], most = [.. Enumerable.Range(0, Spent.Names.Length).Select(s => Enumerable.Range(0, count).Max(n => _shares[n * Spent.Names.Length + s]))];
        double scripts = all.Average(p => p.Scripts), drawing = all.Average(p => p.Setup + p.Drawing);
        _chores = [.. Enumerable.Range(0, mean.Length).Select(s => new Chore(Spent.Names[s], Shows[s], mean[s], most[s])), new Chore("engine: drawing", Things, drawing, all.Max(p => p.Setup + p.Drawing)), new Chore("engine: the rest of the scripts", Things, Math.Max(0, scripts - mean.Sum()), Math.Max(0, Enumerable.Range(0, count).Max(n => all[n].Scripts - _shares.AsSpan(n * mean.Length, mean.Length).ToArray().Sum())))]; // no text
        _chores = [.. _chores.OrderByDescending(c => c.Average)];
        Report($"  Processor, ms for a picture on average (most): {string.Join(", ", _chores.Select(c => $"{c.Name} {c.Average:F2} ({c.Most:F1})"))}"); // no text
        Report($"  The rules, beside it: {ticks} ticks, {tick:F2} ms on average, most {longestTick:F1}"); // no text
        Report($"  Clean-ups of C#: {small - middle} small, {middle - large} middle, {large} large, {all.Sum(p => p.Pause):F1} ms in all, most {all.Max(p => p.Pause):F1} · {asked / 1024.0 / _count:F0} KB asked for by a picture{(alone ? "" : ", with the check of the rules that ran beside")}"); // no text
        Report($"  Each of them: {_stops.Told}"); // no text
        Report($"  How it was started: {CleanUps.Started}"); // no text
        Report($"  Translated in the way of a picture: {System.Runtime.JitInfo.GetCompiledMethodCount(true) - _pieces} pieces of the program, {(System.Runtime.JitInfo.GetCompilationTime(true) - _translated).TotalMilliseconds:F0} ms in all; {(Rehearsal.Done.Methods > 0 ? $"{Rehearsal.Done.Methods} before in {Rehearsal.Done.Seconds:F0} s" : "the menu had no time for it")}"); // no text
        return r;
    }

    private string Size()
    {
        Vector2 drawn = (Vector2)GetWindow().Size * GetViewport().Scaling3DScale;
        return $"{drawn.X:F0} x {drawn.Y:F0} ({100 * GetViewport().Scaling3DScale:F0}%)";
    }

    private double Points => GetWindow().Size.X * (double)GetWindow().Size.Y * GetViewport().Scaling3DScale * GetViewport().Scaling3DScale / 1e6;

    // ---- One picture that stands still ----

    /// <summary>The middle of some pictures. The first ones after a change still tell of what was before it.</summary>
    private async Task<Reading> Look(int least, double seconds)
    {
        if (!_quick) await Frames(Behind + 1);
        List<double> frames = [], card = [], processor = [];
        double until = Now + (_quick ? 0 : seconds);
        for (ulong from = _strain.Began; frames.Count < least || Now < until; from = _strain.Began)
        {
            await Frames(1);
            frames.Add((_strain.Began - from) / 1000.0);
            card.Add(_strain.Card);
            processor.Add(_strain.Processor);
        }
        return new Reading(Middle(frames), frames.Max(), Middle(card), Middle(processor));
    }

    private sealed record Chore(string Name, string Shown, double Average, double Most);
    /// <summary>One thing that can be switched off. Shown: what it is called on the screen.</summary>
    /// <param name="Adds">It is not in the picture as it is: "Off" puts it in, so that one knows what it would cost.</param>
    private sealed record Thing(string Name, string Shown, Action Off, Action On, bool Adds = false)
    {
        public readonly List<double> Card = [], Processor = [], With = [], Without = [];
    }

    private static readonly string Things = N("The number of things in the picture");
    private static readonly string[] Shows = [N("Rules of the match"), N("Water"), N("Unit models"), N("Buildings"), N("Effects"), N("Scenery"), N("Panels"), N("Sound")]; // for the parts of Spent
    private Chore[] _chores = [];
    private string _dearest = "", _dearestThing = Things;

    /// <summary>
    /// The battle stands still, and one thing after another is switched off, in the order of what decides most. Each is compared with
    /// the picture before and after it, so it does not matter when the computer gets warmer or slower meanwhile. When there is time
    /// all of it is done again.
    /// </summary>
    private async Task Dissect(Reading live)
    {
        Battle battle = _battle!;
        battle.Paused = true;
        Viewport view = GetViewport();
        Node3D[] Of(params Type[] types) => [.. battle.GetChildren().OfType<Node3D>().Where(c => types.Contains(c.GetType()))];
        Thing Without(string name, string shown, Node3D[] parts)
        {
            Node3D[] seen = [.. parts.Where(p => p.Visible)];
            return new(name, shown, () => { foreach (Node3D part in seen) part.Visible = false; }, () => { foreach (Node3D part in seen) part.Visible = true; });
        }
        Shader ground = _terrain.GroundPaint.Shader, plain = new() { Code = "shader_type spatial;\nvoid fragment() { ALBEDO = vec3(0.24, 0.20, 0.13); ROUGHNESS = 1.0; }" }; // no text
        (float scale, Viewport.Msaa edges, Viewport.ScreenSpaceAAEnum soft) = (view.Scaling3DScale, view.Msaa3D, view.ScreenSpaceAA);
        double points = Points;
        var fewer = new Thing("half of the points", "", () => view.Scaling3DScale = scale * 0.7071f, () => view.Scaling3DScale = scale); // no text
        Godot.Environment air = _terrain.GetChildren().OfType<WorldEnvironment>().Single().Environment;
        bool shaded = air.SsaoEnabled, glows = air.GlowEnabled;
        // The rows of the table first: see SpeedTest.Table.cs.
        List<Thing> list =
        [
            new("ground", N("Look of the ground"), () => _terrain.GroundPaint.Shader = plain, () => _terrain.GroundPaint.Shader = ground),
            Without("sea", N("Water"), [_terrain.Sea]),
            Without("units", N("Unit models"), Of(typeof(UnitModels), typeof(GiantModels), typeof(VehicleModels), typeof(UpgradeModels), typeof(Flags))),
            Without("plants", N("Scenery"), [.. _terrain.GetChildren().OfType<Scenery>(), .. _terrain.GetChildren().OfType<Undergrowth>(), .. Of(typeof(LifeView))]),
            new("shadows", N("Shadows"), () => _terrain.Sun.ShadowEnabled = false, () => _terrain.Sun.ShadowEnabled = Video.Has(Setting.Shadows)),
            new("ambient shading", N("Ambient occlusion"), () => air.SsaoEnabled = !shaded, () => air.SsaoEnabled = shaded, Adds: !shaded),
            Without("smoke and shots", N("Effects"), Of(typeof(Effects), typeof(Plumes), typeof(Scars), typeof(WaterMarks), typeof(Breakage), typeof(MissileModels))),
            new("glow", N("Bloom"), () => air.GlowEnabled = !glows, () => air.GlowEnabled = glows, Adds: !glows),
            fewer,
            Without("buildings", N("Buildings"), Of(typeof(BuildingModels), typeof(WallModels), typeof(DomeModels))),
            new("smoothing of edges", N("Anti-aliasing"), () => (view.Msaa3D, view.ScreenSpaceAA) = (Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Disabled), () => (view.Msaa3D, view.ScreenSpaceAA) = (edges, soft)),
            new("panels", N("Panels"), () => _panels!.Visible = false, () => _panels!.Visible = true),
            // What is left out since 0.30. "Off" puts it in again, so the table says what that would cost.
            new("a sky nobody sees", N("Water"), () => Terrain.AlwaysSky = true, () => Terrain.AlwaysSky = false, Adds: true),
            new("the world behind panels", N("Panels"), () => BehindPanels.Off = true, () => BehindPanels.Off = false, Adds: true),
            new("units that can dissolve", N("Unit models"), () => UnitModels.AlwaysGrain = true, () => UnitModels.AlwaysGrain = false, Adds: true),
        ]; // no text
        // Each of them once before, so that the graphics card has all its programs.
        if (!_quick)
        {
            foreach (Thing thing in list)
            {
                if (Now > Parts - 6) break;
                thing.Off();
                await Quiet(1.5);
                thing.On();
            }
            await Quiet(1.5);
        }
        int least = _quick ? 1 : 8, rounds = 0;
        Reading start = await Look(least, 0.3), before = start;
        for (; rounds < (_quick ? 1 : 3); rounds++)
            foreach (Thing thing in list)
            {
                if (Now > Parts && !_quick) break;
                thing.Off();
                Reading off = await Look(least, 0.12);
                thing.On();
                Reading after = await Look(least, 0.12);
                double sign = thing.Adds ? -1 : 1;
                thing.Card.Add(sign * ((before.Card + after.Card) / 2 - off.Card));
                thing.Processor.Add(sign * ((before.Processor + after.Processor) / 2 - off.Processor));
                double Told(Reading r) => start.Card > 0 ? r.Card : r.Frame;
                double stays = (Told(before) + Told(after)) / 2, changed = Told(off);
                thing.With.Add(thing.Adds ? changed : stays);
                thing.Without.Add(thing.Adds ? stays : changed);
                before = after;
            }
        Report("");
        Report($"Standing still, {start.Frame:F1} ms: graphics card {start.Card:F1}, processor {start.Processor:F1}. At the end graphics card {before.Card:F1}"); // no text
        Thing[] done = [.. list.Where(t => t.Card.Count > 0).OrderByDescending(t => t.Card.Average())];
        TellTable(list, start);
        Report($"  Of the processor, ms: {string.Join(", ", done.OrderByDescending(t => t.Processor.Average()).Select(t => $"{t.Name} {t.Processor.Average():F2}"))}"); // no text
        _left.AddRange(list.Except(done).Select(t => t.Name));
        if (fewer.Card.Count > 0 && start.Card > 0)
        {
            double each = fewer.Card.Average() / (points / 2);
            Report($"  {each:F1} ms for each million points and {start.Card - each * points:F1} ms always ({points:F2} million points, {Named(Video.Preset)})"); // no text
        }
        await ByPart(battle);
        Counts();

        // Who is the slower one, and what he works at most.
        bool processor = live.Processor > live.Card || start.Card <= 0;
        Thing? thingMost = done.Where(t => t != fewer && !t.Adds).FirstOrDefault();
        Chore? choreMost = _chores.FirstOrDefault();
        if (!processor && thingMost != null) (_dearestThing, _dearest) = (thingMost.Shown, $"What costs most here: {thingMost.Name}, {thingMost.Card.Average():F1} of the {start.Card:F1} ms of the graphics card, which is slower than the processor ({live.Card:F1} and {live.Processor:F1} ms in the battle)."); // no text
        else if (choreMost != null) (_dearestThing, _dearest) = (choreMost.Shown, $"What costs most here: {choreMost.Name}, {choreMost.Average:F1} of the {live.Processor:F1} ms of the processor, which is slower than the graphics card ({live.Card:F1} ms)."); // no text
    }

    /// <summary>The work of the graphics card by its own order. Only here the stopwatch is there, because it may cost something itself.</summary>
    private async Task ByPart(Battle battle)
    {
        if (RenderingServer.GetRenderingDevice() == null || RenderingServer.GetCurrentRenderingMethod() == "mobile") return; // there all is one round, and a watch between its parts would cut it up
        battle.Camera.Compositor = new Compositor { CompositorEffects = [.. StopWatch.Places.Select((_, n) => new StopWatch(n))] };
        await Frames(_quick ? 1 : Behind + 2);
        var steps = new List<double[]>();
        double until = Now + (_quick ? 0 : 0.5);
        for (int n = 0; n < (_quick ? 2 : 10) || Now < until; n++)
        {
            await Frames(1);
            if (StopWatch.Read(new double[StopWatch.Parts.Length]) is { } step) steps.Add(step);
        }
        battle.Camera.Compositor = null;
        if (steps.Count > 0) Report($"  Graphics card by its order: {string.Join(", ", StopWatch.Parts.Select((p, n) => (Name: p, Took: Middle(steps.Select(s => s[n])))).OrderByDescending(p => p.Took).Select(p => $"{p.Name} {p.Took:F2}"))}"); // no text
    }

    private void Counts()
    {
        Rid view = GetViewport().GetViewportRid();
        string Of(RenderingServer.ViewportRenderInfoType type) => $"{RenderingServer.ViewportGetRenderInfo(view, type, RenderingServer.ViewportRenderInfo.PrimitivesInFrame) / 1e6:F2} million triangles in {RenderingServer.ViewportGetRenderInfo(view, type, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)} calls"; // no text
        Report($"  Drawn: picture {Of(RenderingServer.ViewportRenderInfoType.Visible)}, shadows {Of(RenderingServer.ViewportRenderInfoType.Shadow)}, panels {RenderingServer.ViewportGetRenderInfo(view, RenderingServer.ViewportRenderInfoType.Canvas, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)} calls"); // no text
        Report($"Memory: program {System.Environment.WorkingSet >> 20} MB, C# {GC.GetTotalMemory(false) >> 20} MB in use of {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}, engine {OS.GetStaticMemoryUsage() >> 20} MB, textures {Used(RenderingServer.RenderingInfo.TextureMemUsed)} MB, buffers {Used(RenderingServer.RenderingInfo.BufferMemUsed)} MB"); // no text
        static ulong Used(RenderingServer.RenderingInfo what) => RenderingServer.GetRenderingInfo(what) >> 20;
    }

    // ---- The computer ----

    private static string Details()
    {
        var text = new StringBuilder();
        for (Setting setting = Setting.Upscaling; setting <= Setting.KeepSmooth; setting++) text.Append(text.Length > 0 ? ", " : "").Append($"{setting} {Video.Of(setting).Values[Video.Get(setting)]}"); // no text
        return text.ToString();
    }

    private void Heading(string own, string details)
    {
        Vector2I window = GetWindow().Size, screen = DisplayServer.ScreenGetSize();
        float rate = DisplayServer.ScreenGetRefreshRate();
        long memory = OS.GetMemoryInfo()["physical"].AsInt64(); // no text
        Report($"Tidebreak Wars {Main.Version}, speed test 3 · {RenderingServer.GetVideoAdapterName()} · {OS.GetProcessorName()}, {OS.GetProcessorCount()} at once · {(memory > 0 ? $"{memory / 1e9:F0} GB" : "? GB")} · {OS.GetName()} {OS.GetVersion()} · {RenderingServer.GetCurrentRenderingMethod()} with {RenderingServer.GetCurrentRenderingDriverName()}"); // no text
        Report($"Window {window.X} x {window.Y} · screen {screen.X} x {screen.Y}, {(rate > 0 ? $"{rate:F0}" : "?")} Hz, scale {DisplayServer.ScreenGetScale():0.##} · set to {own}: {details}"); // no text
        Report(Budget.SlowCode() is { Length: > 0 } slow ? $"SLOW CODE, built as for a debugger: {string.Join(", ", slow)}" : "Quick code."); // no text
        if (DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled) Report("This computer cannot switch off waiting for the screen, so no frame rate can be above its rate."); // no text
    }

    /// <summary>Development only, --heavy: the battle goes on for 24 seconds of the game, two by two, with --giants with two of them. Use it with --fixed-fps 30.</summary>
    private async Task HeavyBattle()
    {
        Video.SetPreset((int)Quality.High, save: false);
        _battle!.Paused = false;
        for (int part = 0; part < 12; part++)
        {
            if (part == 6 && _giants[1] is >= 0 and var fallen && _battle.Match.World.Alive[fallen]) _battle.Match.World.Health[fallen] = 1;
            List<double> whole = [], scripts = [], drawing = [], calls = [], triangles = [];
            for (int n = 0; n < 60; n++)
            {
                ulong began = _strain.Began;
                await Frames(1);
                whole.Add((_strain.Began - began) / 1000.0);
                scripts.Add(_strain.Scripts);
                drawing.Add(_strain.Drawing + Strain.Setup);
                calls.Add(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
                triangles.Add(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame));
            }
            GD.Print($"HEAVY {part * 2,2} s: {_battle.Match.World.Alive.Count(a => a)} units, {_battle.Now.Giants.Count} giants, frame {Middle(whole):F2} ms, scripts {Middle(scripts):F2} ms (most {scripts.Max():F1}), drawing {Middle(drawing):F2} ms, {calls.Average():F0} calls (most {calls.Max():F0}), {triangles.Average() / 1e6:F2} million triangles (most {triangles.Max() / 1e6:F2}), {_battle.WorkOfShots}");
        }
    }
}
