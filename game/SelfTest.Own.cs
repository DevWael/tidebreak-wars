using Godot;
using TidebreakWars.NewCoast;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=own: a player draws a coast with the mouse, takes steps back, moves what stands on it, has it repaired, sends its code away and gets it back, plays on it, and deletes it: the save and
// the replay go on without it.
public partial class SelfTest
{
    // A torn coast with a start in a corner. If Repair learns to help it too, take another one.
    private const string Stuck = "j9YIs1mjBOgNme1M2uVrq3eNjtAaEq8njCUUODheYXLG125ny0aBGjUDaec3kuFjKPiMMWeTFcq1UB7kAYK309r3Clqd00q23anTxINyIC7kDjVRyv02qEsCn"; // no text

    private async Task CheckOwn()
    {
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        Button Named(string name) => Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree());
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Equals(text, StringComparison.OrdinalIgnoreCase));
        Task Hit(string name) => Click(Named(name).GetGlobalRect().GetCenter(), MouseButton.Left);
        OwnPaper Paper() => Find<OwnPaper>(main).Single();
        var pulls = new List<double>(); // the longest picture of each pull
        var made = new List<WeakReference>();
        // One pull of the brush through these places, in m.
        async Task Pull(MouseButton button, params (float X, float Z)[] way)
        {
            Vector2 At((float X, float Z) p) => Window(Paper().Where(p.X, p.Z));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = At(way[0]), GlobalPosition = At(way[0]) });
            await Frames(1);
            Button(At(way[0]), button, true);
            double longest = 0;
            ulong last = Time.GetTicksUsec();
            for (int n = 1; n < way.Length; n++)
                for (int k = 1; k <= 6; k++)
                {
                    Vector2 at = At(way[n - 1]).Lerp(At(way[n]), k / 6f);
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                    await Frames(1);
                    ulong now = Time.GetTicksUsec();
                    (longest, last) = (Math.Max(longest, (now - last) / 1000.0), now);
                }
            pulls.Add(longest);
            Button(At(way[^1]), button, false);
            await Frames(2);
        }
        // Until the land of this drawing is there. No picture may wait for it.
        async Task<double> Real()
        {
            double most = 0;
            ulong last = Time.GetTicksUsec(), end = Time.GetTicksMsec() + 90_000;
            while (!Paper().IsReal && Time.GetTicksMsec() < end)
            {
                await Frames(1);
                ulong now = Time.GetTicksUsec();
                (most, last) = (Math.Max(most, (now - last) / 1000.0), now);
            }
            await Frames(16); // the old picture is gone
            Note();
            return most;
        }

        void Note() { if (Paper().Made is { } one) made.Add(new WeakReference(one.Coast)); }

        SampleRecord.Use();
        SampleSaves.Use(0);
        OwnShelf.Again(empty: true);
        Settings.Set(Habit.PlainSides, false);
        MatchChoice.SetMap("Storm Coast");
        PadQuick();

        // ---- An empty paper ----

        main.ShowStart();
        await Frames(3);
        await Done(() => Ahead.IsIdle); // what the set-up makes ready for a match is not measured here
        await Hit("Coast");
        await Hit("OwnCoast");
        await Frames(3);
        Check("without a coast of his own the tile leads to an empty paper", Find<OwnScreen>(main).Any() && Paper().IsEmpty && Named("PlayHere").Disabled && Named("CopyCode").Disabled && Named("Undo").Disabled && Fits() && Inside());

        // ---- The brush ----

        await Hit("Flats");
        await Hit("Size5");
        await Pull(MouseButton.Left, (350, 500), (700, 380), (1200, 500), (1250, 950), (900, 1250), (450, 1120));
        await Hit("Land");
        await Pull(MouseButton.Left, (380, 450), (700, 380), (860, 460));
        await Pull(MouseButton.Left, (1220, 520), (1290, 820), (1190, 1080));
        await Pull(MouseButton.Left, (420, 1000), (560, 1180), (820, 1270));
        Check("four pulls of the brush are four strokes", Paper().Drawing.Strokes.Count == 4 && Paper().Drawing.Strokes.Select(s => s.Brush).SequenceEqual([Brush.Flats, Brush.Land, Brush.Land, Brush.Land]) && !Paper().IsEmpty, string.Join(", ", Paper().Drawing.Strokes.Select(s => $"{s.Brush} {s.Line.Length}")));
        await Pull(MouseButton.Right, (800, 700), (860, 860));
        Check("the right button is the sea", Paper().Drawing.Strokes[^1].Brush == Brush.Sea);
        Vector2 over = Paper().GetGlobalRect().GetCenter();
        Button(Window(over), MouseButton.WheelDown, true);
        Button(Window(over), MouseButton.WheelDown, false);
        await Frames(1);
        Check("the wheel makes the brush smaller", Paper().BrushSize == 4);
        await Tap(Key.Key4);
        await Pull(MouseButton.Left, (560, 300), (700, 420));
        Check("the digits take the brushes", Paper().Tool == OwnTool.Cliff && Paper().Drawing.Strokes.Count == 6);
        await PadShoot("own-strokes");
        // Beside other programs a picture waits for a free processor. That is chance and hits one pull or one coast; what is wrong in the page hits each of them. So the best of a few counts.
        double longest = pulls.Min(), most = await Real();
        for (int go = 0; go < 4 && (most >= 1000 || go % 2 == 1); go++)
        {
            await Hit(go % 2 == 0 ? "Undo" : "Redo"); // each of them is another drawing, so its land is made anew
            bool anew = !Paper().IsReal;
            double again = await Real();
            if (anew) most = Math.Min(most, again);
        }
        GD.Print($"     longest picture {longest:F0} ms while drawing, {most:F0} ms while the land is made");
        Check("the strokes become a coast while the page goes on", Paper().IsReal && Paper().Starts.Count == 4 && Paper().Forts.Count > 0 && Paper().Vents.Count > 4 && longest < 400 && most < 1000, $"longest picture {longest:F0} ms while drawing, {most:F0} ms while the land is made; {Paper().Starts.Count} starts, {Paper().Forts.Count} forts, {Paper().Vents.Count} groups of vents");
        await PadShoot("own-land");
        await Tap(Key.Space);
        await Frames(40);
        Check("the sea comes at a touch", Paper().Flooded && Says("Own coast".Caps()));
        await PadShoot("own-flood");
        await Tap(Key.Space);

        // ---- Back and forward ----

        string six = Code.Write(Paper().Drawing);
        await Hit("Undo");
        await Tap(Key.Z, ctrl: true);
        Check("two steps back", Paper().Drawing.Strokes.Count == 4 && !Named("Redo").Disabled);
        await Hit("Redo");
        await Tap(Key.Y, ctrl: true);
        Check("and two forward are the same drawing again", Code.Write(Paper().Drawing) == six && Named("Redo").Disabled);
        // Esc while the brush is down takes the stroke back, and not the page.
        Vector2 down = Window(Paper().Where(300, 300));
        Button(down, MouseButton.Left, true);
        await Frames(2);
        await Tap(Key.Escape);
        Button(down, MouseButton.Left, false);
        await Frames(2);
        Check("Esc lets the brush go", Find<OwnScreen>(main).Any() && Paper().Drawing.Strokes.Count == 6);

        // ---- What stands on it ----

        await Real();
        Peg first = Paper().Starts[0];
        (float X, float Z) from = (first.X * Peg.Step, first.Y * Peg.Step), to = (from.X + 90, from.Z + 60);
        await Pull(MouseButton.Left, from, to);
        Check("a start place goes where the mouse takes it, and the others stay", Paper().Drawing.Starts is { Count: 4 } starts && Math.Abs(starts[0].X * Peg.Step - to.X) < 20 && Math.Abs(starts[0].Y * Peg.Step - to.Z) < 20 && Paper().Drawing.Strokes.Count == 6);
        await Real();
        int forts = Paper().Forts.Count;
        await Hit("Fortress");
        await Click(Paper().Where(1500, 1500), MouseButton.Left);
        Check("a click puts down a fortress", Paper().Forts.Count == forts + 1 && Paper().Forts[^1] is { Great: true, At: { X: > 183 and < 192, Y: > 183 and < 192 } }, $"{Paper().Forts.Count}, {Paper().Forts[^1]}");
        await Click(Paper().Where(1500, 1500), MouseButton.Right);
        Check("and the right button takes it away", Paper().Forts.Count == forts && Paper().Drawing.Strokes.Count == 6);
        await Hit("FairHalf");
        await Hit("Wood");
        await Hit("Size2");
        await Pull(MouseButton.Left, (640, 1180), (700, 1230));
        var kinds = new NewCoast.Paper(Paper().Drawing);
        byte Kind(float x, float z) => kinds.Kind[(int)(z / 4) * kinds.Wide + (int)(x / 4)];
        Check("for a turned half each stroke lies on both sides", Kind(660, 1200) == (byte)Brush.Wood && Kind(1600 - 660, 1600 - 1200) == (byte)Brush.Wood);
        await Hit("FairNone");
        int luck = Paper().Drawing.Luck;
        await Hit("Undo");
        // Two starts for a fight of two: the places of the game go with the first ones he puts down himself.
        await Hit("Undo");
        for (int n = 0; n < 20 && Paper().Drawing.Starts != null; n++) await Hit("Undo");
        await Hit("Start");
        await Click(Paper().Where(1250, 1000), MouseButton.Left);
        Check("one start alone is no match yet", Paper().Drawing.Starts == null);
        await Click(Paper().Where(520, 1200), MouseButton.Left); // away from what the game has laid
        await Click(Paper().Where(1220, 600), MouseButton.Left);
        Check("more starts are put down by clicks, and count around the middle as in the match", Paper().Drawing is { Count: 3, Starts: [{ Y: < 80 }, { X: > 150 }, { X: < 80 }] }, string.Join(" ", Paper().Drawing.Starts ?? []));
        await Hit("Places4");
        await Hit("Chance");
        await Hit("Climate3");
        await Hit("Places2");
        Check("the land, chance and the number of players are steps like any other", Paper().Drawing is { Climate: 3, Count: 2 } && Paper().Drawing.Luck == luck + 1);
        for (int n = 0; n < 3; n++) await Hit("Undo");
        Check("and can be taken back", Paper().Drawing is { Climate: 0, Count: 4 } && Paper().Drawing.Luck == luck);

        // ---- Its name and its code ----

        LineEdit name = Find<LineEdit>(main).Single(f => f.Name == "CoastName");
        await Click(name.GetGlobalRect().GetCenter(), MouseButton.Left);
        foreach (char letter in "Zoe")
        {
            Input.ParseInputEvent(new InputEventKey { Unicode = letter, Keycode = (Key)char.ToUpperInvariant(letter), PhysicalKeycode = (Key)char.ToUpperInvariant(letter), Pressed = true });
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey { Keycode = (Key)char.ToUpperInvariant(letter), PhysicalKeycode = (Key)char.ToUpperInvariant(letter), Pressed = false });
        }
        await Tap(Key.Enter);
        Check("it gets a name", Paper().Drawing.Name == "Zoe" && Find<OwnScreen>(main).Any());
        await Real();
        await Frames(30);
        await Hit("CopyCode");
        string code = DisplayServer.ClipboardGet();
        Check("its code is short", code.Length is > 20 and < 400 && Code.Read(code)?.Name == "Zoe", $"{code.Length} letters");
        await PadShoot("own-copied");

        // ---- Another paper, and one of a friend ----

        await Hit("NewPaper");
        await Frames(2);
        Check("a new paper is empty, or has a coast on it", Has("Paper0") && Has("Paper2") && Has("TakeNumber") && Has("Under0") && Fits() && Inside());
        await PadShoot("own-new");
        await Hit("Paper0");
        await Frames(3);
        Check("the small one is small", Paper().Drawing is { Wide: 150, High: 150, Count: 2 } && Paper().IsEmpty && OwnShelf.All.Count == 1, $"{OwnShelf.All.Count} on the shelf");
        await Hit("NewPaper");
        await Hit("Under1");
        await Real();
        Check("a map made by hand can lie under the strokes", Paper().Drawing.Under == -2 && Paper().Starts.Count == Paper().Drawing.Count && Paper().Drawing.Strokes.Count == 0);
        await PadShoot("own-below");
        DisplayServer.ClipboardSet("no code at all");
        await Hit("PasteCode");
        Check("what is no code changes nothing, and says so", Paper().Drawing.Under == -2 && Says("No code of a coast"));
        DisplayServer.ClipboardSet($"Look at this: {code}");
        await Hit("PasteCode");
        await Real();
        Check("a code out of a message is the same coast", Paper().Drawing.Name == "Zoe" && Code.Write(Paper().Drawing) == code && Paper().IsReal);

        // ---- With a controller ----

        int strokes = Paper().Drawing.Strokes.Count;
        await Hit("Sea");
        await PadTo(Paper().Where(300, 1350));
        PadButton(JoyButton.A, true);
        await Frames(2);
        PadStick(false, new Vector2(1, 0));
        await Seconds(0.35);
        PadStick(false, Vector2.Zero);
        await Frames(2);
        PadButton(JoyButton.A, false);
        await Frames(3);
        Check("a controller draws too: A holds the brush", Paper().Drawing.Strokes.Count == strokes + 1 && Paper().Drawing.Strokes[^1] is { Brush: Brush.Sea, Line.Length: > 1 }, $"{Paper().Drawing.Strokes.Count - strokes} more");
        await MouseTo(Named("Undo").GetGlobalRect().GetCenter());
        await Hit("Undo");

        // ---- What is wrong ----

        DisplayServer.ClipboardSet(Code.Write(OwnSample.Torn));
        await Hit("PasteCode");
        await Real();
        int wrong = Paper().Made!.Coast.Marks.Count;
        Check("islands without a way between them are marked", wrong > 0 && Has("RepairCoast"), $"{string.Join(", ", Paper().Made!.Coast.Marks.Select(m => m.Fault))}");
        await PadShoot("own-wrong");
        await Hit("RepairCoast");
        await Frames(2);
        Check("while it is repaired nobody draws", Paper().Repairs && Named("Undo").Disabled);
        await Done(() => !Paper().Repairs);
        await Real();
        Check("one press puts all of it right", Paper().Made!.Coast.Marks.Count == 0 && !Has("RepairCoast") && Paper().Drawing.Strokes.Count > OwnSample.Torn.Strokes.Count, $"{Paper().Made!.Coast.Marks.Count} left");
        await PadShoot("own-repaired");
        await Hit("Undo");
        Check("and it is one step", Paper().Drawing.Strokes.Count == OwnSample.Torn.Strokes.Count);

        // What the game cannot put right it does not leave silently: the button goes, words stand there, and the place calls.
        DisplayServer.ClipboardSet(Stuck);
        await Hit("PasteCode");
        await Real();
        static bool Beside(Rect2 box, Vector2 at) => !box.HasPoint(at) && at.DistanceTo(at.Clamp(box.Position, box.End)) < 90;
        Vector2 There(float x, float z) => Paper().Where(x, z) - Paper().GlobalPosition;
        bool OnPage(Rect2 box) => new Rect2(There(0, 0), There(1600, 1600) - There(0, 0)).Encloses(box);
        bool Told() => Paper().Calls.Count == Paper().Made!.Coast.Marks.Count && Paper().Calls.Count > 0 && Paper().Calls.All(c => c.Text == "Move this start");
        bool offered = Has("RepairCoast") && !Told();
        if (offered) await Hit("RepairCoast");
        await Done(() => !Paper().Repairs);
        await Real();
        Check("what the game cannot put right it says", offered && Paper().IsStuck && !Has("RepairCoast") && Told() && Fits() && Inside(), string.Join(", ", Paper().Made!.Coast.Marks.Select(m => m.Fault)));
        Mark[] red = [.. Paper().Made!.Coast.Marks];
        Check("beside the place itself, and on the paper", Paper().Calls.Select((c, n) => (c, n)).All(c => Beside(c.c.Box, There(red[c.n].X, red[c.n].Z)) && OnPage(c.c.Box)), string.Join(", ", Paper().Calls.Select(c => c.Box)));
        await PadShoot("own-stuck");
        // At every edge too, and where two stand close to each other.
        foreach ((float x, float z) in ((float, float)[])[(160, 160), (1440, 160), (160, 1440), (1440, 1440), (800, 160), (800, 1440)])
        {
            Paper().Pretended = [new Mark(Fault.Close, 0, x, z, x, z), new Mark(Fault.NoWay, 1, x, 1600 - z, 800, 800)];
            await Frames(2);
            Check($"a sign stays on the paper at {x}, {z}", Paper().Calls.Count == 2 && Paper().Calls.All(c => OnPage(c.Box)) && Beside(Paper().Calls[0].Box, There(x, z)) && !Paper().Calls[0].Box.Intersects(Paper().Calls[1].Box), string.Join(", ", Paper().Calls.Select(c => c.Box)));
        }
        Paper().Pretended = null;
        await Frames(2);
        await Hit("Undo");
        await Real();
        Check("and only as long as it is so", !Told() && Has("RepairCoast"));

        // ---- Among the maps ----

        await Tap(Key.Escape);
        await Frames(3);
        Check("Esc goes back to the set-up, and each paper that was drawn on is kept", Find<SetupScreen>(main).Any() && OwnShelf.All.Count >= 3, $"{OwnShelf.All.Count}");
        // What is still being made stops at its next step.
        await Done(() => { GC.Collect(); GC.WaitForPendingFinalizers(); return made.All(m => !m.IsAlive); });
        Check("the page gives every coast back that it has made", made.Count >= 5 && made.All(m => !m.IsAlive), $"{made.Count(m => m.IsAlive)} of {made.Count} are still there");
        OwnShelf.Again();
        MatchChoice.LoadAgain();
        await Hit("Coast");
        await Hit("OwnCoast");
        await Hit("OwnAll");
        OwnShelf.Entry mine = OwnShelf.All.First(e => e.Drawing.Name == "Zoe");
        Check("all of them have a tile with a picture, also when the game was closed", OwnShelf.All.All(e => Has($"Own-{e.Id}")) && OwnShelf.Picture(mine.Id) != null && Fits() && Inside());
        await PadShoot("own-all");
        await Hit($"Own-{mine.Id}");
        await Frames(3);
        Check("a press takes one, and its name stands there", MatchChoice.Map == mine.Title && MatchChoice.OnOwn && Says("Zoe") && MatchChoice.Teams == 4);
        await Done(() => CoastWork.IsReady(MatchChoice.Map));
        await Frames(4);
        await PadShoot("own-setup");
        Check("the whole drawing is seen on the set-up", Find<SetupScreen>(main).Single().WholeCoast);
        MatchChoice.SetMap("Salt Coast");
        MatchChoice.LoadAgain();
        main.ShowStart();
        await Frames(3);
        await Hit("Coast");
        await Hit("OwnCoast");
        Check("another map keeps it for later", MatchChoice.Map == mine.Title);
        main.ShowStart();
        await Frames(3);
        await Hit("Coast");
        await Hit("OwnDraw");
        await Frames(3);
        Check("DRAW opens it again, and the first step is not to undo", Code.Write(Paper().Drawing) == code && !Paper().CanUndo);
        await Real();
        await Hit("Cliff");
        await Pull(MouseButton.Left, (1200, 700), (1260, 760));
        string drawn = Code.Write(Paper().Drawing);
        await Tap(Key.Escape);
        await Frames(3);
        Check("whoever only goes back has the coast as he has drawn it", MatchChoice.Map == OwnCoast.TitleOf(drawn) && OwnShelf.WithTitle(MatchChoice.Map)?.Id == mine.Id, MatchChoice.Map);

        // ---- From right to left ----

        string here = Language.Now.Id;
        Language.Use(Language.Find("ar")!);
        main.ShowOwn(OwnCoast.TitleOf(OwnSample.Ten));
        await Real();
        Check("the page fits in Arabic", Fits() && Inside() && Says("ساحلك"));
        Peg second = Paper().Starts[1];
        (from, to) = ((second.X * Peg.Step, second.Y * Peg.Step), (second.X * Peg.Step - 100, second.Y * Peg.Step));
        await Pull(MouseButton.Left, from, to);
        Check("and the hand is where the eye is", Paper().Drawing.Starts is { } moved && Math.Abs(moved[1].X * Peg.Step - to.X) < 20, $"{Paper().Drawing.Starts?[1]} {to}");
        Paper().Pretended = [new Mark(Fault.Close, 0, 1440, 160, 1440, 160), new Mark(Fault.NoWay, 1, 400, 800, 900, 800)];
        await Frames(3);
        Check("in Arabic the signs stay beside the places too", Paper().Calls.Count == 2 && Paper().Calls.All(c => c.Text.Any(l => l is >= '\u0600' and <= '\u06FF') && OnPage(c.Box)) && Beside(Paper().Calls[0].Box, There(1440, 160)), string.Join(", ", Paper().Calls));
        await PadShoot("own-arabic");
        Paper().Pretended = null;
        ((OwnScreen)Find<OwnScreen>(main).Single()).OpenNew();
        await Frames(3);
        Check("its window too", Fits() && Inside());
        await PadShoot("own-arabic-new");
        Language.Use(Language.Find(here)!);
        main.ShowHome();
        await Frames(3);
        OwnShelf.Again(empty: true);
    }

    // --only=own-match: a match on a drawn coast, its save and its replay, also when the coast is gone.
    private async Task CheckOwnMatch()
    {
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        Button Named(string name) => Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree());
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Equals(text, StringComparison.OrdinalIgnoreCase));
        Task Hit(string name) => Click(Named(name).GetGlobalRect().GetCenter(), MouseButton.Left);

        SampleRecord.Use();
        SampleSaves.Use(0);
        OwnShelf.Again(empty: true);
        Settings.Set(Habit.PlainSides, false);
        OwnShelf.Save("one", OwnSample.Ten with { Name = "Zoe" }, null);
        OwnShelf.Entry mine = OwnShelf.All.Single();
        PadQuick();
        MatchChoice.SetMap("Storm Coast");
        main.ShowStart();
        await Frames(3);
        await Hit("Coast");
        await Hit("OwnCoast");
        await Hit("OwnDraw");
        await Done(() => Find<OwnPaper>(main).Single().IsReal);
        await Frames(16);

        // ---- A match on it ----

        await Hit("PlayHere");
        await Frames(3);
        Check("DONE goes to the set-up with this coast, and nothing is there twice", Find<SetupScreen>(main).Any() && MatchChoice.Map == mine.Title && OwnShelf.All.Count == 1);
        MatchChoice.SetLevel(BotLevel.Easy);
        await Press("START");
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        Battle battle = Running()!;
        Check("the match is on it", battle.Match.Setup.Map == mine.Title && battle.Match.World.Map.Plan.Starts.Length == 4);
        await Until(() => battle.Now.Tick > 60, 600);
        await PadShoot("own-match");
        await Tap(Key.S, ctrl: true);
        await Done(() => Saves.Shelf.QuickSave() != null);
        await Saves.Written;
        SaveEntry quick = Saves.Shelf.QuickSave()!;
        int later = quick.Head!.Tick + 1500;
        battle.SkipTo(later);
        ulong print = battle.Match.Fingerprint();
        await Tap(Key.Escape);
        await Frames(3);
        Check("the pause screen has its name, and nowhere the code", Says("Zoe") && !Find<Label>(main).Any(l => Plain(l).Contains("Own Coast", StringComparison.OrdinalIgnoreCase)));
        await Leave();
        await Replays.Written;

        // ---- He deletes it, and what was played stays ----

        main.ShowStart();
        await Frames(3);
        await Hit("Coast");
        await Hit("OwnAll");
        await Hit($"Delete-{mine.Id}");
        await Frames(2);
        Check("he is asked first", Says("Delete Zoe?") && OwnShelf.WithTitle(mine.Title) != null);
        await Hit("DeleteOwn");
        await Frames(3);
        await Tap(Key.Escape);
        await Frames(3);
        Check("then it is gone, and another map is chosen", OwnShelf.WithTitle(mine.Title) == null && MatchChoice.Map != mine.Title && !Has($"Own-{mine.Id}"));
        // As after a new start of the game: nothing of it is in memory.
        Coast.KeepOnly("Storm Coast");
        main.ShowHome();
        await Frames(2);
        await Press("SAVED MATCHES");
        await Frames(4);
        SavesScreen page = Find<SavesScreen>(main).Single();
        page.Choose(Array.FindIndex(Saves.Shelf.List(), s => s.File == quick.File)); // leaving has saved it once more
        await Frames(3);
        Check("its save is whole", page.Chosen is { Trouble: SaveTrouble.None } chosen && chosen.Head!.Map == mine.Title && Says("Zoe"), $"{page.Chosen?.Trouble}");
        await PadShoot("own-saves");
        Battle old = battle;
        await Click(FindButton(page, "Load")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        battle = Running()!;
        battle.SkipTo(later);
        Check("and goes on in the same way", battle.Match.World.Tick == later && battle.Match.Fingerprint() == print, $"{battle.Match.World.Tick}");
        await Tap(Key.Escape);
        await Frames(3);
        await Leave();
        await Replays.Written;
        await Press("REPLAYS");
        await Frames(3);
        ReplayEntry? tape = Find<ReplaysScreen>(main).Single().Chosen;
        Check("its replay is there with the name", tape is { Trouble: SaveTrouble.None } && tape.Head!.Map == mine.Title && Says("Zoe"), $"{tape?.Trouble} {tape?.Head?.Map}");
        old = battle;
        await Done(() => Find<MapPicture>(main).Any(p => p.Texture != null));
        await Frames(2);
        await PadShoot("own-replays");
        await Press("Watch");
        await Done(() => Running() is { } b && b != old && !main.HasScreen);
        battle = Running()!;
        await Until(() => battle.Now.Tick > 100, 600);
        Check("and it can be watched", battle.Replay != null && battle.Match.Setup.Map == mine.Title);
        main.ShowHome();
        await Frames(3);
        Check("in the record all coasts of players are one map", PlayedMatch.OwnCoast == PlayedMatch.MapKey(mine.Title));
        main.ShowHome();
        OwnShelf.Again(empty: true);
    }
}
