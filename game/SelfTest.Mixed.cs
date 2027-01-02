using System.Collections;
using System.Net;
using System.Reflection;
using System.Text.Json;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=kinds: the pages where a kind of match is chosen, alone and at the table with a friend: what was chosen before makes no difference.
// --only=mixed: an evening with matches of all kinds in one start of the game. A kind comes after different other ones, and has to be the same every time: its
// set-up, its first seconds, what is on the screen and takes the mouse, and all that the game remembers beside the match (static fields).
// Six kinds by chance, each twice. --from=7 for others and another order, --kinds=isle,vents for some of them, --all for each after
// each other one (half an hour), --rounds=3 for a longer evening.
// What leaked stands below the check as "after KIND: what: this and not that".
public partial class SelfTest
{
    /// <summary>What is different on purpose, or by chance: clocks, counters, and what is only kept so that it need not be made again.</summary>
    private static readonly string[] _mayDiffer =
    [
        "main: _matches", "main: _rate", "static: Ahead.", "static: Backdrop._clock", "static: BattleMusic.Pictures", "static: BattleMusic.Spent", "static: BattleMusic.Most", "static: Combo._until", "static: HomeFilm._drifts",
        "static: Landscape.Made", "static: LoadClock._start", "static: LoadingScreen._tip", "static: Map._made", "static: Sounds.Spent", "static: Sounds._asked", "static: Strain._waits",
        "main: _drawn", "main: _played", "main: _sinceSave", "main: _watched", "static: Main._kept", "static: Graphics.Fights", "static: Look._", "static: Terrain.LaidClouds",
        "static: Edges._last", // what the camera sees in this one picture: the number of the picture is part of it
        "static: CoatPictures._round", // counts the matches, so that what was begun for the last one stops
        "static: Pack._rules", "static: Identity._key", // reckoned once, at the first match with others
        "static: MatchChoice.", // what he has chosen for the next match: the page of it is looked at by itself
    ];

    private async Task CheckMixed()
    {
        string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        SampleRecord.Use();
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        await CheckEveningOfAllKinds(int.Parse(Option("from") ?? "1"), int.Parse(Option("rounds") ?? "1"), Option("kinds")?.Split(','));
    }

    // ---- The pages ----

    private async Task CheckKinds()
    {
        SampleRecord.Use();
        await CheckKindsAtTheStart();
        await CheckKindsAtTheTable();
    }

    private string[] Keys_() => [.. Find<Control>(main).Where(c => c is BaseButton or LineEdit or Slider && c.IsVisibleInTree() && !c.IsQueuedForDeletion()).Select(c =>
        $"{c.Name.ToString().Split('@')[0]} {(c as Button)?.Text} {(c is BaseButton { Disabled: true } ? "closed" : "")}{(c is BaseButton { ButtonPressed: true } ? "chosen" : "")} at {c.GetGlobalRect().Position.Round()}")];

    private async Task CheckKindsAtTheStart()
    {
        string[] kinds = ["KindBases", "KindHarbour", "Survival", "KindIsle", "KindVents"];
        async Task Hit(string name) => await HitKind(name);
        var known = new Dictionary<string, (string Setup, string[] Keys)>();
        var wrong = new List<string>();
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowStart();
        await Frames(4);
        foreach (string to in kinds)
            foreach (string from in kinds.Prepend(""))
            {
                await Hit("KindBases");
                if (from != "") await Hit(from);
                await Hit(to);
                (string setup, string[] keys) = (JsonSerializer.Serialize(MatchChoice.Setup(7)), Keys_());
                if (from == "") { known[to] = (setup, keys); continue; }
                if (setup != known[to].Setup) wrong.Add($"{to} after {from}: {Other(known[to].Setup, setup)}");
                foreach (string key in keys.Except(known[to].Keys).Take(4)) wrong.Add($"{to} after {from} has more: {key}");
                foreach (string key in known[to].Keys.Except(keys).Take(4)) wrong.Add($"{to} after {from} lacks: {key}");
            }
        await Hit("KindBases");
        Check("each kind of match is another one", known.Values.Select(k => k.Setup).Distinct().Count() == kinds.Length);
        Check("the page of a match is the same, whatever was chosen on it before", wrong.Count == 0, "\n     " + string.Join("\n     ", wrong.Take(30)));
    }

    private static string Other(string one, string two)
    {
        string[] a = one.Split(','), b = two.Split(',');
        return a.Length != b.Length ? $"{two} and not {one}" : string.Join("; ", a.Zip(b).Select((p, n) => (p.First, p.Second, n)).Where(p => p.First != p.Second).Select(p => $"{p.n} {p.Second} and not {p.First}"));
    }

    private async Task CheckKindsAtTheTable()
    {
        string[] kinds = ["KindBases", "KindHarbour", "KindSurvival", "KindIsle", "KindVents", "KindStory", "KindSharp"];
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        Campaign.Pretend(("nine1", BotLevel.Medium, 900), ("nine2", BotLevel.Medium, 900), ("nine3", BotLevel.Medium, 900));
        MatchChoice.SetBases(true);
        main.ShowTogether();
        await Frames(4);
        await Click(Seen("OpenMatch")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await SoonIt(() => Seen("Go") != null);
        Session host = Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion()).Session!;
        var friend = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New("Sami", "russia"), version: Main.Version));
        AddChild(friend);
        friend.Session.Lands = CoastWork.PrintOf;
        await SoonIt(() => friend.Session.Stage == Phase.Table && Seen("Rules") != null);
        await Frames(10);
        string Lies() => $"{JsonSerializer.Serialize(host.Table!.Frame)},{JsonSerializer.Serialize(host.Table.Chairs.Select(c => c.Kind == ChairKind.Closed ? null : c with { Ready = false }))},{host.Table.Waves},{host.Table.Story},{host.Table.Race}";
        async Task Hit(string name)
        {
            await SoonIt(() => Seen("Rules") is { Disabled: false });
            await HitKind(name);
            await SoonIt(() => Seen(name) == null && Seen("Rules") != null && Seen("Go") != null);
            await Frames(8);
        }
        var known = new Dictionary<string, (string Table, string[] Keys)>();
        var wrong = new List<string>();
        foreach (string to in kinds)
            foreach (string from in kinds.Prepend(""))
            {
                await Hit("KindBases");
                if (from != "") await Hit(from);
                await Hit(to);
                await SoonIt(() => Seen("Go") is { Disabled: false });
                await SoonIt(() => JsonSerializer.Serialize(friend.Session.Table!.Frame) == JsonSerializer.Serialize(host.Table!.Frame));
                await Frames(6);
                (string table, string[] keys) = (Lies(), Keys_());
                if (OS.GetCmdlineUserArgs().Contains("--tell")) GD.Print($"     {Time.GetTicksMsec()} {from} {to} ");
                if (from == "") { known[to] = (table, keys); continue; }
                if (table != known[to].Table) wrong.Add($"{to} after {from}: {Other(known[to].Table, table)}");
                foreach (string key in keys.Except(known[to].Keys).Take(4)) wrong.Add($"{to} after {from} has more: {key}");
                foreach (string key in known[to].Keys.Except(keys).Take(4)) wrong.Add($"{to} after {from} lacks: {key}");
            }
        Check("each kind of match with friends is another one", known.Values.Select(k => k.Table).Distinct().Count() == kinds.Length);
        Check("the table of a match with friends is the same, whatever lay on it before", wrong.Count == 0, "\n     " + string.Join("\n     ", wrong.Take(40)));
        friend.Session.Dispose();
        friend.QueueFree();
        await Tap(Key.Escape);
        await Tap(Key.Escape);
        main.ShowHome();
        await Frames(4);
        Check("what somebody had chosen for himself is there again", !MatchChoice.Isle && !MatchChoice.Survival && !MatchChoice.Harbour && MatchChoice.Bases);
        Campaign.Pretend();
    }

    private async Task<bool> SoonIt(Func<bool> done, int seconds = 20)
    {
        for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
        return done();
    }

    // ---- The evening ----

    private async Task CheckEveningOfAllKinds(int from, int rounds, string[]? only)
    {
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        string? replay = null;
        War war = CoastSample.After(5);
        war.Choose(CoastSample.Best(war));
        MatchChoice.SetSea(SeaSpeed.Slow);
        MatchChoice.SetUsualRules();
        MatchChoice.SetMap("Storm Coast");
        (string Kind, Func<Task> Begin)[] all =
        [
            ("bases", async () => { main.ShowStart(); await Frames(2); MatchChoice.SetBases(true); main.LoadMatch(MatchChoice.Setup(7)); }),
            ("vents", async () => { main.ShowStart(); await Frames(2); MatchChoice.SetBases(false); main.LoadMatch(MatchChoice.Setup(7)); }),
            ("harbour", async () => { main.ShowStart(); await Frames(2); MatchChoice.SetHarbour(); main.LoadMatch(MatchChoice.Setup(7)); }),
            ("survival", async () => { main.ShowStart(); await Frames(2); MatchChoice.SetSurvival(true); main.LoadMatch(MatchChoice.Setup(7)); }),
            ("isle", async () => { main.ShowStart(); await Frames(2); MatchChoice.SetIsle(); main.LoadMatch(MatchChoice.Setup(7)); }),
            ("conquest", async () => { Conquests.Set(war); main.ShowCoast(); await Frames(3); main.LoadMatch(Main.SetupOf(war)); }),
            ("rival", async () => { main.ShowRivals(); await Frames(3); main.LoadMatch(MatchChoice.Rival(RivalMatch.Of("egypt")!, 7, "usa", BotLevel.Medium)); }),
            ("mission", async () => { main.Preview("missions"); await Frames(3); main.LoadMatch(MissionPlan.Find("nine2")!.Setup(BotLevel.Medium)); }),
            ("sharp", async () => { main.Preview("sharp"); await Frames(3); main.LoadMatch(MissionPlan.Sharp[0].Setup(BotLevel.Medium)); }),
            ("replay", async () => { main.ShowHome(); await Frames(2); main.WatchForPictures(replay!); }),
            ("friends", async () => await Together("KindIsle")),
            ("duo", async () => await Together("KindStory")),
        ];
        bool tour = OS.GetCmdlineUserArgs().Contains("--all");
        var dice = new Random(from);
        if (only != null) all = [.. all.Where(k => only.Contains(k.Kind))];
        else if (!tour) { dice.Shuffle(all); all = all[..6]; }
        Mate? mate = null;

        // One match that ends early gives the replay that is watched.
        main.LoadMatch(MatchSetup.Bases(3).With("usa", "russia") with { Map = "Storm Coast" });
        await SoonIt(() => Running() is { Paused: false } && !main.Loads && !main.HasScreen, 90);
        await Tap(Key.Space);
        Running()!.SkipTo(1300);
        await Until(() => Running()!.Now.Tick >= 1300, 3000);
        main.ShowHome();
        await Frames(4);
        await Replays.Written;
        replay = Replays.Shelf.List().FirstOrDefault()?.File;
        Check("there is a replay to watch", replay != null);

        var known = new Dictionary<string, List<(string After, Dictionary<string, string> Is)>>();
        var wrong = new List<string>();
        string before = "nothing";
        for (int round = 0; round < rounds; round++)
        {
            foreach (int n in tour ? Tour(all.Length, dice) : Twice(all.Length, dice))
            {
                (string kind, Func<Task> begin) = all[n];
                ulong at = Time.GetTicksMsec();
                await begin();
                bool stands = await SoonIt(() => Running() is { Paused: false } && !main.Loads && !main.HasScreen, 90);
                if (!stands || Running() is not { } battle) { wrong.Add($"{kind} after {before} does not begin"); break; }
                HideWorld(battle);
                await Until(() => battle.Now.Tick >= 4, 200);
                if (battle.Opening) await Tap(Key.Space);
                if (battle.Together == null) battle.SkipTo(60);
                await SoonIt(() => battle.Now.Tick >= 60, 60);
                if (battle.Together == null) battle.Paused = true;
                await Frames(4);
                Dictionary<string, string> now = await Portrait(battle);
                if (!known.TryGetValue(kind, out var was)) known[kind] = was = [];
                was.Add((before, now));
                if (OS.GetCmdlineUserArgs().Contains("--tell"))
                {
                    foreach (string what in now.Keys.Union(was[0].Is.Keys).Where(k => !_mayDiffer.Any(k.StartsWith) && now.GetValueOrDefault(k) != was[0].Is.GetValueOrDefault(k)))
                        GD.Print($"     {kind} after {before} and not {was[0].After}: {what}: {Short(now.GetValueOrDefault(what) ?? "nothing")} and not {Short(was[0].Is.GetValueOrDefault(what) ?? "nothing")}");
                    GD.Print($"     {Time.GetTicksMsec() - at} ms, {kind} after {before}: program {System.Environment.WorkingSet >> 20} MB, C# {GC.GetTotalMemory(false) >> 20}, engine {(long)Performance.GetMonitor(Performance.Monitor.MemoryStatic) >> 20}, pictures {(long)Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) >> 20}, {Performance.GetMonitor(Performance.Monitor.ObjectCount)} objects, C# holds {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}");
                }
                before = kind;
                switch (dice.Next(4)) // and what one does between two matches
                {
                    case 0: break; // the next one begins out of this one
                    case 1:
                        main.ShowArmoury();
                        await Frames(12);
                        for (int k = 0; k < 6 && main.Armoury != null; k++) { await Tap(Key.Escape); await Frames(4); }
                        break;
                    case 2:
                        await Tap(Key.P, ctrl: true); // the photo mode, where there is one
                        await Frames(12);
                        await Tap(Key.Escape);
                        await Frames(4);
                        main.ShowHome();
                        break;
                    default: main.ShowHome(); await Frames(3); break;
                }
                mate?.Session.Dispose();
                mate?.QueueFree();
                mate = null;
            }
            main.ShowHome();
            await Frames(20);
            Check("no battle leaves the shadows of its clouds to the map of the war", Terrain.LaidClouds == default, $"{Terrain.LaidClouds}");
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long Of(Performance.Monitor what) => (long)Performance.GetMonitor(what);
            GD.Print($"     after {known.Values.Sum(k => k.Count)} matches: C# {GC.GetTotalMemory(false) >> 20} MB, engine {Of(Performance.Monitor.MemoryStatic) >> 20} MB, pictures and shapes {Of(Performance.Monitor.RenderVideoMemUsed) >> 20} MB, {Of(Performance.Monitor.ObjectCount)} objects, {Of(Performance.Monitor.ObjectNodeCount)} nodes, {Of(Performance.Monitor.ObjectResourceCount)} resources");
        }

        // The value that most of them have is the right one.
        foreach ((string kind, var was) in known)
            foreach (string what in was.SelectMany(w => w.Is.Keys).Distinct().Order(StringComparer.Ordinal))
            {
                if (_mayDiffer.Any(what.StartsWith)) continue;
                string Of(Dictionary<string, string> of) => of.GetValueOrDefault(what, "nothing");
                string usual = was.GroupBy(w => Of(w.Is)).MaxBy(g => g.Count())!.Key;
                foreach (var others in was.Where(w => Of(w.Is) != usual).GroupBy(w => Of(w.Is))) wrong.Add($"{kind} after {string.Join(", ", others.Select(o => o.After))}: {what}: {Short(others.Key)} and not {Short(usual)}");
            }
        static string Short(string text) => text.Length < 160 ? text : text[..160];
        Check($"{known.Values.Sum(k => k.Count)} matches of {known.Count} kinds in one evening, and none leaves anything to the next", wrong.Count == 0, "\n     " + string.Join("\n     ", wrong.Take(400)));

        async Task Together(string kind)
        {
            Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
            Campaign.Pretend(("nine1", BotLevel.Medium, 900), ("nine2", BotLevel.Medium, 900), ("nine3", BotLevel.Medium, 900));
            main.ShowTogether();
            await Frames(4);
            await Click(Seen("OpenMatch")!.GetGlobalRect().GetCenter(), MouseButton.Left);
            await SoonIt(() => Seen("Go") != null);
            Session host = Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion()).Session!;
            mate = new Mate(Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New("Sami", "russia"), version: Main.Version));
            AddChild(mate);
            mate.Session.Lands = CoastWork.PrintOf;
            await SoonIt(() => mate.Session.Stage == Phase.Table && Seen("Rules") != null);
            await Frames(8);
            await HitKind(kind);
            await SoonIt(() => Seen(kind) == null && Seen("Go") is { Disabled: false });
            await Frames(8);
            await Click(Seen("Go")!.GetGlobalRect().GetCenter(), MouseButton.Left);
            await SoonIt(() => main.BattleTogether != null, 90);
        }
    }

    /// <summary>Each of them twice, after two others.</summary>
    private static List<int> Twice(int count, Random dice)
    {
        int[] one = [.. Enumerable.Range(0, count)];
        dice.Shuffle(one);
        int step = Enumerable.Range(2, count).First(n => n >= count || Enumerable.Range(1, count - 1).All(k => n * k % count != 0));
        return [.. one, .. Enumerable.Range(0, count).Select(k => one[(k * step + 1) % count])];
    }

    /// <summary>A way from each to each other one, and that only once.</summary>
    private static List<int> Tour(int count, Random dice)
    {
        List<int>[] ways = [.. Enumerable.Range(0, count).Select(n => { int[] to = [.. Enumerable.Range(0, count).Where(o => o != n || count == 1)]; dice.Shuffle(to); return to.ToList(); })];
        var stack = new Stack<int>([dice.Next(count)]);
        var tour = new List<int>();
        while (stack.Count > 0)
        {
            List<int> left = ways[stack.Peek()];
            if (left.Count == 0) tour.Add(stack.Pop()); else { int next = left[^1]; left.RemoveAt(left.Count - 1); stack.Push(next); }
        }
        return tour;
    }

    /// <summary>All that can be seen, pressed or remembered now, by name.</summary>
    private async Task<Dictionary<string, string>> Portrait(Battle battle)
    {
        bool rested = _rests;
        _rests = false;
        RenderingServer.RenderLoopEnabled = true;
        await Frames(4);
        _rests = rested;
        var told = new Dictionary<string, string>
        {
            ["match: set-up"] = JsonSerializer.Serialize(battle.Match.Setup with { Seed = 0, Players = battle.Together == null ? battle.Match.Setup.Players : [.. battle.Match.Setup.Players.Select(p => p with { Country = null })] }), // at a table chance picks the enemy
            ["match: world"] = battle.Together == null && battle.Match.World.Tick == 60 ? $"{battle.Match.Fingerprint():x}" : "",
            ["screen: keys"] = string.Join(" | ", Keys_()),
            ["engine: sound"] = string.Join(" ", Enumerable.Range(0, AudioServer.BusCount).Select(b => $"{AudioServer.GetBusName(b)} {AudioServer.GetBusVolumeDb(b):F1}{(AudioServer.IsBusMute(b) ? " silent" : "")}")),
            ["engine: rest"] = $"{Engine.MaxFps} {Engine.TimeScale} {Input.MouseMode} {GetTree().Paused} {GetViewport().Scaling3DScale} {GetViewport().Msaa3D}",
            ["tree: root"] = string.Join(" ", GetTree().Root.GetChildren().Select(NameOf).Order()),
            ["tree: main"] = string.Join(" ", main.GetChildren().Select(NameOf).Order()),
            ["tree: battle"] = string.Join(" ", battle.GetChildren().Select(NameOf).GroupBy(n => n).Select(g => $"{g.Key} {g.Count()}").Order()),
        };
        // Who takes the mouse, all over the screen.
        Vector2 size = GetViewport().GetVisibleRect().Size;
        HudPart[] panels = [.. Find<HudPart>(main).Where(p => p.IsVisibleInTree())];
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 14; x++)
            {
                var spot = new Vector2((x + 0.5f) / 14, (y + 0.5f) / 8) * size;
                string who = string.Join(" ", Find<Control>(main).Where(c => c.IsVisibleInTree() && c.MouseFilter == Control.MouseFilterEnum.Stop && c.GetGlobalRect().HasPoint(spot)).Select(NameOf).Concat(panels.Where(p => p.Covers(spot)).Select(NameOf)));
                told[$"mouse: {x} {y}"] = who == "" ? "the ground" : who;
            }
        foreach (Assembly code in AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name!.StartsWith("TidebreakWars")))
            foreach (Type type in code.GetTypes().Where(t => !t.ContainsGenericParameters && !t.Name.StartsWith('<') && t != typeof(SelfTest)))
                foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(f => !f.IsLiteral))
                    if (Told(field.GetValue(null), true) is { } text) told[$"static: {type.Name}.{field.Name.Trim('<').Replace(">k__BackingField", "")}"] = text;
        foreach (FieldInfo field in typeof(Main).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            if (field.DeclaringType == typeof(Main) && Told(field.GetValue(main), false) is { } text) told[$"main: {field.Name.Trim('<').Replace(">k__BackingField", "")}"] = text;
        return told;

        static string NameOf(Node node) => node.GetType().Name;
        static string? Told(object? value, bool still) => value switch
        {
            null => "nothing",
            string text => text,
            GodotObject thing when still && IsInstanceValid(thing) => "nothing", // made once and kept
            GodotObject thing => IsInstanceValid(thing) ? thing.GetType().Name : "something gone",
            Delegate call => $"{call.GetInvocationList().Length} calls",
            IDictionary or ICollection when still => null, // shelves for what was made once: they only grow
            IDictionary book => $"{book.Count} of them",
            ICollection list => $"{list.Count} of them",
            ValueType plain => plain.ToString(),
            _ => still ? "nothing" : value.GetType().Name,
        };
    }
}
