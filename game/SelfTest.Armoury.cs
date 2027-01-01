using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=armoury: from the first screen into the armoury, through the hall, to a piece, on the range, and back, with mouse, wheel, keys and controller.
public partial class SelfTest
{
    private async Task CheckArmoury()
    {
        SampleSaves.Use(0);
        SampleReplays.Use(0);
        RenderingServer.RenderLoopEnabled = false; // it is about hands and rules; the pictures come from tools/armoury.sh
        main.ShowHome();
        await Until(() => Ahead.IsIdle, 600);
        await Frames(4);
        // Nobody has to wait for it.
        if (FindButton(main, "ARMOURY") is { } door)
        {
            door.EmitSignal(BaseButton.SignalName.Pressed);
            bool waits = Find<WaitScreen>(main).Any();
            foreach (WaitScreen wait in Find<WaitScreen>(main)) wait._Input(new InputEventAction { Action = "ui_cancel", Pressed = true });
            await Frames(60);
            Check("Esc while it is prepared leads back to the first screen", waits && main.Armoury == null && Find<HomeScreen>(main).Any() && !Find<WaitScreen>(main).Any());
            await Until(() => Beside.Busy == 0, 600);
        }
        // Once in and out, so that what every battle loads is there. After that nothing more may stay.
        await Enter();
        while (main.Armoury != null) await Tap(Key.Escape);
        await Frames(40);
        long before = (long)OS.GetStaticMemoryUsage();
        if (!OS.GetCmdlineUserArgs().Contains("--short")) await Visit(); // apart, or this test itself would hold the hall in the memory
        for (int n = 0; n < 4 && main.Armoury != null; n++) await Tap(Key.Escape);
        await Frames(6);
        Check("Esc goes back step by step to the first screen", main.Armoury == null && Find<HomeScreen>(main).Any() && !Find<Battle>(main).Any());
        Check("nothing was saved, and no replay was kept", Saves.Shelf.List().Length == 0 && Replays.Shelf.List().Length == 0);
        Check("the stand-ins are given back", !Standins.On);
        await Frames(30);
        long left = (long)OS.GetStaticMemoryUsage() - before;
        Check("the memory comes back", left < 90_000_000, $"{left / 1_000_000} MB more than before");
        GD.Print($"     {left / 1_000_000} MB more than before it");
        Check("it opens again", await Enter() != null);
        await Frames(4);
        await CheckArmouryLanguages();
        while (main.Armoury != null) await Tap(Key.Escape);
        Battle battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Easy).With("usa", "russia"));
        await Frames(10);
        Check("a match after it is a match: with panels, and it can be saved", main.Hud != null && battle.CanSave && battle.Photo == null && !battle.Match.Trial && NightView.Held == null, $"{main.Hud != null} {battle.CanSave} {battle.Photo == null} {NightView.Held}");
        RenderingServer.RenderLoopEnabled = true;

        async Task Visit()
        {
            ulong from = Time.GetTicksMsec();
            ArmouryScreen? screen = await Enter();
            Check("a key on the first screen opens the armoury", screen != null);
            if (screen == null) return;
            ulong took = Time.GetTicksMsec() - from;
            Check("it does not take long", took < 9000, $"{took} ms");
            GD.Print($"     the armoury opened in {took} ms");
            ArmouryView view = screen.View;
            await Frames(10);
            await CheckHall(screen, view);
            await CheckNear(screen, view);
            await CheckRange(screen, view);
            await CheckEveryFoe(view);
            await CheckArmouryPad(screen, view);
        }
        async Task<ArmouryScreen?> Enter() { await Press("ARMOURY"); await Done(() => main.Armoury != null); return main.Armoury; }
    }

    private async Task CheckHall(ArmouryScreen screen, ArmouryView view)
    {
        Catalogue types = view.Battle.Match.World.Types;
        UnitType[] built = [.. types.All.Where(t => t.Role != Role.None && t.Army != "none")], missing = [.. built.Where(t => !view.Plan.Pieces.Any(p => p.Type == t))];
        string[] twice = [.. view.Plan.Pieces.GroupBy(p => (p.Type, p.Bay)).Where(g => g.Count() > 1).Select(g => g.Key.Type.Id)]; // what both unions build stands in both halves
        Check("everything that can be built stands in the hall, once", missing.Length == 0 && twice.Length == 0, string.Join(", ", missing.Select(t => t.Id).Concat(twice)));
        Check("both giants are there", view.Plan.Pieces.Count(p => p.Kind == ArmouryKind.Giants) == 2);
        // Nobody stands in somebody else, except high above him.
        var close = new List<string>();
        foreach (ArmouryPiece a in view.Plan.Pieces)
            foreach (ArmouryPiece b in view.Plan.Pieces)
                if (a.Slot < b.Slot && a.Kind == b.Kind && a.Kind != ArmouryKind.Aircraft && (a.Type.IsBuilding ? Math.Abs(a.Home.X - b.Home.X) < a.Type.Wide + b.Type.Wide && Math.Abs(a.Home.Z - b.Home.Z) < a.Type.Deep + b.Type.Deep : a.Home.DistanceTo(b.Home) < 3)) close.Add($"{a.Type.Id} {b.Type.Id}");
        Check("nobody stands in somebody else", close.Count == 0, string.Join(", ", close));
        Check("the models that are far away are stand-ins", view.Plan.Pieces.Count(p => Standins.IsOwn(p.Type.Model)) is < 60 and var own, $"{view.Plan.Pieces.Count(p => Standins.IsOwn(p.Type.Model))}");
        Vector3 at = view.WantedAt;
        Hold(Key.D, true); await Frames(20); Hold(Key.D, false); await Frames(2);
        Check("a key walks along the hall", view.WantedAt.DistanceTo(at) > 5, $"{view.WantedAt.DistanceTo(at):F1} m");
        float far = view.WantedFar, yaw = view.WantedYaw;
        await Click(new Vector2(960, 500), MouseButton.WheelUp);
        Check("the wheel goes nearer", view.WantedFar < far);
        await Drag(new Vector2(960, 500), new Vector2(1160, 520), MouseButton.Left);
        Check("the mouse turns the view, and chooses nobody meanwhile", Math.Abs(view.WantedYaw - yaw) > 0.3f && view.Chosen == null, $"{view.WantedYaw - yaw:F2}");
        foreach (string bay in ArmouryPlan.Bays)
        {
            Button key = Find<Button>(screen).First(b => SaidBy(b) == (Nation.Find(bay)?.Name ?? "?") || b.Text == (bay == "nato" ? "NATO" : bay == "soviet" ? "Soviet Union" : "?"));
            await Click(key.GetGlobalRect().GetCenter(), MouseButton.Left);
            if (view.BayNow != bay) Check($"a key leads to {bay}", false, view.BayNow);
        }
        Check("each country has a key", true);
        foreach (string kind in (string[])["Soldiers", "Vehicles", "Aircraft", "Ships", "Defences", "Buildings", "Giants"])
        {
            await Click(Named(screen, kind).GetGlobalRect().GetCenter(), MouseButton.Left);
            view.Jump();
            await Frames(2);
            int seen = view.Plan.Pieces.Count(p => $"{p.Kind}" == kind && !view.Battle.Camera.IsPositionBehind(p.Middle) && GetViewport().GetVisibleRect().HasPoint(view.Battle.Camera.UnprojectPosition(p.Middle)));
            Check($"a key leads to the {kind.ToLowerInvariant()}", seen > 0);
        }
    }

    private static string SaidBy(Button key) => key.HasMeta(ArmouryScreen.Said) ? key.GetMeta(ArmouryScreen.Said).AsString() : "";
    private static Button Named(Node screen, string name) => Find<Button>(screen).First(b => SaidBy(b) == name && !b.IsQueuedForDeletion());

    private async Task CheckNear(ArmouryScreen screen, ArmouryView view)
    {
        view.GoTo(ArmouryKind.Vehicles);
        view.Jump();
        await Frames(3);
        ArmouryPiece tank = view.Plan.Pieces.First(p => p.Type.Id == "halberd");
        view.WantedAt = tank.Middle;
        view.WantedFar = 30;
        view.Jump();
        await Frames(3);
        await Click(view.Battle.Camera.UnprojectPosition(tank.Middle), MouseButton.Left);
        Check("a click goes to the piece", view.Chosen == tank, $"{view.Chosen?.Type.Id}");
        for (int n = 0; n < 200 && !Standins.IsOwn(tank.Type.Model); n++) await Frames(1);
        Check("what is near gets its own shapes and paint", Standins.IsOwn(tank.Type.Model));
        float most = 0;
        for (int n = 0; n < 320 && (n < 60 || tank.Place != tank.Home); n++) { await Frames(1); most = Math.Max(most, tank.Place.DistanceTo(tank.Home)); }
        Check("it drives out of its row and comes back", most > 5 && tank.Place == tank.Home, $"{most:F1} m");
        int splashes = 0;
        await Tap(Key.Space);
        for (int n = 0; n < 130; n++) { await Frames(1); if (tank.Aim is { } aim && Math.Abs(aim) > 0.5f) splashes++; }
        Check("it turns its turret and shoots", splashes > 5 && tank.Aim == null, $"{splashes}");
        await Click(Find<Button>(screen).First(b => SaidBy(b) == "Germany").GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("a flag gives it the paint of the country", tank.Coat == "germany");
        await Click(Named(screen, "Stars").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Click(Named(screen, "Damage").GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("it gets a star and damage", tank.Rank == 1 && tank.Hurt > 0);
        await Click(Named(screen, "Night").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        Check("it becomes night", view.Battle.Night is { Dark: > 0.5f });
        await Click(Named(screen, "Numbers").GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the numbers come for who asks", Find<Label>(screen).Any(l => Plain(l).Contains("m/s")));
        await Click(Named(screen, "Day").GetGlobalRect().GetCenter(), MouseButton.Left);
        ArmouryPiece now = view.Chosen!;
        await Tap(Key.Right);
        Check("a key goes to the next one", view.Chosen != now && view.Chosen!.Kind == now.Kind);
        await Tap(Key.Left);
        Check("and back", view.Chosen == now);
        // One after the other, quickly: nothing may break, whoever it is.
        foreach (ArmouryPiece piece in view.Plan.Pieces.Where((_, n) => n % 3 == 0)) { screen.Choose(piece); view.Shoot(); view.Hurt(); await Frames(2); }
        foreach (ArmouryPiece piece in view.Plan.Pieces) (piece.Hurt, piece.Rank) = (0, 0);
        Check("one can go from piece to piece as quickly as one wants", view.Chosen != null);
    }

    private async Task CheckRange(ArmouryScreen screen, ArmouryView view)
    {
        World world = view.Battle.Match.World;
        screen.Choose(view.Plan.Pieces.First(p => p.Type.Id == "halberd"));
        await Frames(2);
        ulong from = Time.GetTicksMsec();
        await Press("TRY IT");
        await Frames(2);
        GD.Print($"     the range stood after {Time.GetTicksMsec() - from} ms");
        Check("one key puts it on the range, with targets", view.OnRange && view.Own.Count() == 1 && view.Everybody.Count() > 1);
        int own = view.Own.First();
        int[] targets = [.. view.Everybody.Where(u => world.Player[u] == 1)];
        int health = targets.Sum(u => world.Health[u]), whole = world.Health[own];
        await Frames(140);
        Check("it shoots with its own weapon at once", targets.Sum(u => world.Alive[u] ? world.Health[u] : 0) < health);
        Check("targets do not shoot back", world.Health[own] == whole, $"{world.Health[own]}");
        Vector3 stood = view.Battle.PlaceOf(own);
        await Click(new Vector2(1050, 760), MouseButton.Left);
        await Frames(60);
        Check("a click sends it somewhere", view.Battle.PlaceOf(own).DistanceTo(stood) > 3, $"{view.Battle.PlaceOf(own).DistanceTo(stood):F1} m");
        // The keys and clicks of a match mean nothing here.
        await Tap(Key.P);
        await Tap(Key.Z);
        await Tap(Key.G);
        await Frames(6);
        Check("the keys of a match do nothing here", !view.Battle.Frozen && !view.Battle.Paused && view.Battle.Selected.Count == 0 && view.OnRange && world.Alive[own]);
        Wall[] wall = [.. world.Walls.Where(w => !w.Gone)];
        int firm = wall.Sum(w => w.Health);
        view.WantedAt = view.Battle.PlaceOf(own).Lerp(new Vector3(world.MiddleOf(wall[2]).X, 0, world.MiddleOf(wall[2]).Y) / 1000f, 0.8f);
        view.Jump();
        await Frames(3);
        Vector3 there = new Vector3(world.MiddleOf(wall[2]).X, 0, world.MiddleOf(wall[2]).Y) / 1000f;
        await Click(view.Battle.Camera.UnprojectPosition(there with { Y = view.Battle.GroundBelow(there) + 1.5f }), MouseButton.Left);
        await Frames(140);
        Check("a click on the wall breaks it", wall.Length >= 4 && wall.Sum(w => w.Gone ? 0 : w.Health) < firm, $"{wall.Length} {firm} {wall.Sum(w => w.Health)}");
        await Click(Named(screen, "High water").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(90);
        Check("the sea comes in some seconds", world.Map.Clock.Phase(world.Tick) == TidePhase.Flood && !view.SeaMoves, $"{world.Map.Clock.Phase(world.Tick)}");
        await Frames(60);
        Check("and it stays", world.Map.Clock.Phase(world.Tick) == TidePhase.Flood);
        await Click(Named(screen, "Low water").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(110);
        Check("it goes again", world.Map.Clock.Phase(world.Tick) == TidePhase.Ebb, $"{world.Map.Clock.Phase(world.Tick)}");
        await Tap(Key.Key2);
        await Frames(3);
        Check("a number brings two of them", view.Own.Count() == 2);
        ArmouryFoe foe = view.FoesOf(view.TriedType!, true)[0];
        screen.Try(foe);
        await Frames(4);
        Check("two against one of the others", view.Foe == foe && view.Own.Count() == 2 && view.Everybody.Count() == 2 + foe.Count);
        bool over = false;
        for (int n = 0; n < 900 && !over; n++) { await Frames(1); over = !view.Everybody.Any(u => world.Player[u] == 1); }
        Check("two that are strong against it win", over && view.Own.Any());
        Check("nobody has won the match, and it goes on", view.Battle.Match.Winner < 0);
        for (int n = 0; n < 200 && view.Everybody.Count() < 2 + foe.Count; n++) await Frames(1);
        Check("then it begins again", view.Everybody.Count() == 2 + foe.Count);
        await Tap(Key.Escape);
        Check("Esc leads from the range back to the piece", !view.OnRange && view.Chosen != null && !world.Alive.Take(world.Count).Any(a => a));
    }

    /// <summary>Everybody can be tried: at low and at high water, and against whom the cards name.</summary>
    private async Task CheckEveryFoe(ArmouryView view)
    {
        World world = view.Battle.Match.World;
        var lost = new List<string>();
        var strange = new List<string>();
        var idle = new List<string>();
        foreach (ArmouryPiece piece in view.Plan.Pieces)
        {
            foreach (bool strong in (bool[])[true, false])
            {
                string words = strong ? piece.Type.Strong : piece.Type.Weak;
                if (words != "" && view.FoesOf(piece.Type, strong).Count == 0) strange.Add($"{piece.Type.Id}: {words}");
            }
            view.Try(piece.Type, piece.Coat, null, 1);
            if (!view.Own.Any()) { lost.Add(piece.Type.Id); continue; }
            int own = view.Own.First(), health = Sum();
            bool uses = piece.Type.Damage == 0;
            for (int n = 0; n < 240 && (n < 24 || !uses); n++) { await Frames(1); uses |= Sum() < health || world.Shots.Count > 0; }
            if (!uses) idle.Add($"{piece.Type.Id} {string.Join(" ", view.Everybody.Select(u => $"{world.TypeOf(u).Id} {world.X[u] / 1000},{world.Y[u] / 1000} aims {world.Aim[u]}"))}");
            int Sum() => view.Everybody.Where(u => world.Player[u] == 1).Sum(u => world.Health[u]);
        }
        view.LeaveRange();
        // The first attack of a submarine is seen from below, and the sea is high for it. Whoever comes next finds it as it was.
        ArmouryPiece boat = view.Plan.Pieces.First(p => p.Type.Id == "pike"); // no text
        view.Seen("pike", false);
        bool high = view.High;
        view.Try(boat.Type, boat.Coat, null, 1);
        bool directed = view.Directed, below = false, fired = false;
        for (int n = 0; n < 900 && view.Directed; n++) { await Frames(1); below |= view.Battle.Diving is { Under: true }; fired |= world.Shots.Count > 0; }
        Check("the first attack of a submarine is seen from under the sea", directed && below && fired && view.Below && !view.Directed, $"{directed} {below} {fired}");
        view.SetBelow(false);
        Check("and then the sea is as the player left it", !view.Below && view.High == high && view.Eye.Pace == 1);
        view.LeaveRange();
        Check("everybody finds a place on the range", lost.Count == 0, string.Join(", ", lost));
        Check("whoever has a weapon uses it there", idle.Count == 0, string.Join(", ", idle));
        Check("every word of the cards has a picture", strange.Count == 0, "\n     " + string.Join("\n     ", strange));
    }

    private async Task CheckArmouryPad(ArmouryScreen screen, ArmouryView view)
    {
        while (view.Chosen != null || view.OnRange) screen.Back();
        view.GoTo("nato");
        view.Jump();
        Vector3 at = view.WantedAt;
        await PadTap(JoyButton.DpadDown, 4); // it wakes up
        PadStick(false, Vector2.Right); await Seconds(0.6); PadStick(false, Vector2.Zero); await Frames(2);
        Check("a stick walks through the hall", Pad.InUse && view.WantedAt.DistanceTo(at) > 4, $"{view.WantedAt.DistanceTo(at):F1} m, {Pad.InUse}, {PadMenus.Depth(GetViewport())}");
        float yaw = view.WantedYaw, far = view.WantedFar;
        PadStick(true, Vector2.Right); await Seconds(0.4); PadStick(true, Vector2.Zero);
        PadAxis(JoyAxis.TriggerRight, 1); await Seconds(0.4); PadAxis(JoyAxis.TriggerRight, 0); await Frames(2);
        Check("the other one turns, and a trigger goes near", Math.Abs(view.WantedYaw - yaw) > 0.2f && view.WantedFar < far * 0.9f);
        view.GoTo(ArmouryKind.Vehicles);
        view.Jump();
        await Frames(3);
        await PadTap(JoyButton.A);
        Check("A takes what is in the middle", view.Chosen != null);
        ArmouryPiece? one = view.Chosen;
        await PadTap(JoyButton.RightShoulder);
        Check("a shoulder goes to the next one", view.Chosen != one);
        await PadTap(JoyButton.Y, 4);
        Check("Y tries it", view.OnRange);
        await PadTap(JoyButton.B, 4);
        await PadTap(JoyButton.DpadDown, 3);
        Check("the cross goes over the keys", PadMenus.Under(PadMenus.Find(GetViewport()), Hand.At) != null);
        await PadTap(JoyButton.B, 4);
        Check("B goes back into the hall", view.Chosen == null && main.Armoury != null);
        await MouseTo(new Vector2(900, 500));
    }

    private async Task CheckArmouryLanguages()
    {
        foreach (string tongue in Language.All.Where(Language.HasTexts).Select(t => t.Id))
            foreach (int size in (int[])[2, 4])
            {
                Settings.SetLanguage(Language.Find(tongue)!);
                Video.Set(Setting.InterfaceSize, size);
                main.Preview("armoury");
                await Frames(3);
                ArmouryScreen screen = main.Armoury!;
                await Fit("hall");
                // The longest names and the most words.
                foreach (ArmouryPiece piece in screen.View.Plan.Pieces.OrderByDescending(p => T(p.Type.Name).Length).Take(3).Append(screen.View.Plan.Pieces.MaxBy(p => screen.View.FoesOf(p.Type, true).Count)!))
                {
                    screen.Choose(piece);
                    await Click(Named(screen, T("Numbers")).GetGlobalRect().GetCenter(), MouseButton.Left);
                    await Fit(piece.Type.Id);
                    await Click(Named(screen, T("Numbers")).GetGlobalRect().GetCenter(), MouseButton.Left);
                    screen.Try();
                    await Fit(piece.Type.Id + " on the range");
                    screen.Back();
                }
                async Task Fit(string what)
                {
                    await Frames(3);
                    string[] wrong = [.. Outside().Distinct().Take(12)];
                    if (wrong.Length > 0 || !Fits()) Check($"{tongue}, letters {size}: every text fits: {what}", false, "\n     " + string.Join("\n     ", wrong));
                }
            }
        Check("every text fits, in every language, also with the largest letters", true);
        Video.Set(Setting.InterfaceSize, 2);
        Settings.SetLanguage(Language.All[0]);
        main.Preview("armoury");
        await Frames(2);
    }
}
