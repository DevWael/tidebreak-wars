using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=open: matches with people whom nobody knows. The question before the first time, the list, going in by one press, and what the host and a guest can do. docs/open-matches.md
public partial class SelfTest
{
    private static OpenMatch Pretended(int n, string host, string map, int people, int computers, int minutes, WayKind way) => new(new System.Net.IPEndPoint(0x0A000001 + n, 47816), new OpenCard([.. BitConverter.GetBytes(n + 1L), .. new byte[24]], host, map, people, computers, computers, minutes, false), way);

    private async Task CheckOpen()
    {
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
        bool Says(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Contains(words, StringComparison.OrdinalIgnoreCase));
        TogetherScreen Page() => Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion());
        Button[] Rows() => [.. Find<Button>(main).Where(b => b.Name.ToString().StartsWith("Open") && b.Name != "OpenMatch" && b.Name != "OpenWar" && b.IsVisibleInTree() && !b.IsQueuedForDeletion())];
        // In a list that is scrolled a key may be above or below what is seen.
        bool Listed() { Rect2 page = GetViewport().GetVisibleRect(); return Inside() && Find<Button>(main).Where(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion()).All(b => { for (Node? up = b.GetParent(); up != null; up = up.GetParent()) if (up is ScrollContainer) return b.GetGlobalRect() is var r && r.Position.X >= page.Position.X - 1 && r.End.X <= page.End.X + 1; return page.Grow(1).Encloses(b.GetGlobalRect()); }); }
        List<Action> beside = [];
        async Task<bool> Soon(Func<bool> done, int seconds = 12)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { foreach (Action one in beside) one(); if (done()) return true; await Frames(1); OS.DelayMsec(3); }
            return false;
        }

        TogetherScreen.Meets = false;
        (FarDoor.Near, FarDoor.Everybody, FarDoor.Agreed, FarDoor.MayWatch) = (true, false, false, false);
        // A phone book of which nobody answers: this test asks nobody outside.
        FarSettings usual = FarSettings.Usual;
        FarSettings.Usual = usual with { Roots = ["127.0.0.1:9"], Everywhere = true };
        main.ShowHome();
        await Frames(4);
        await Press("PLAY TOGETHER");
        await Frames(6);

        // The question before the first time.
        Check("open matches stand below those of the house, and nobody is looked for yet", Seen("ShowOpen") != null && Page().Search == null && Fits() && Inside());
        Shoot("open-first");
        await Hit("ShowOpen");
        Check("the question: what strangers see, and two keys", Says("Strangers will see your internet address") && Seen("Agreed") != null && Seen("NotAgreed") != null && Fits() && Inside());
        Shoot("open-question");
        await Tap(Key.Escape);
        await Frames(4);
        Check("Esc is a no, and the page stays", Seen("Agreed") == null && !FarDoor.Agreed && Page().Search == null && Seen("ShowOpen") != null);
        Seen("ShowOpen")!.GrabFocus();
        await Tap(Key.Enter);
        await Frames(4);
        await Tap(Key.Enter);
        Check("by keyboard: Enter, Enter, and it looks", await Soon(() => FarDoor.Agreed && Page().Search != null && Seen("ShowOpen") == null && Seen("Agreed") == null, 3) && Fits());
        await Soon(() => false, 1);
        Shoot("open-looks");
        Check("without the internet it says so", await Soon(() => Page().Search!.IsSilent, 12) && Rows().Length == 0 && Seen("OpenMatch") is { Disabled: false });
        await Frames(4);
        Shoot("open-silent");

        // A stranger has a match that runs.
        FarSettings Another() => FarSettings.Usual with { Self = null, Guests = null, Roots = ["127.0.0.1:9"] };
        Table table = TogetherScreen.FirstTable();
        table = table with { Frame = table.Frame with { Map = "Great Delta" }, Chairs = [new Chair(ChairKind.Open, 0), .. Enumerable.Range(1, 3).Select(n => new Chair(ChairKind.Computer, n % 2, new[] { "france", "egypt", "iran" }[n - 1]))] }; // no text
        TableCode code = TableCode.Draw();
        using (var stranger = Session.Host(new FarCarrier(new UdpCarrier(), code, settings: Another()), Passport.New("Nour", "germany"), table, version: Main.Version))
        {
            stranger.SetOpen(true);
            var mate = new Mate(stranger);
            stranger.Breathe();
            AddChild(mate);
            await Soon(() => stranger.Stage == Phase.Table && stranger.IsCodeReady, 5);
            Check("a stranger begins alone with computers", stranger.Start(7) && await Soon(() => stranger.Stage == Phase.Playing, 30));
            await Soon(() => false, 2);
            stranger.SetPace(100, true);                            // he has no state to give away, so I get the match from its first turn on
            Page().Search!.Hint(stranger.Port);
            Check("it stands in the list", await Soon(() => Rows().Length == 1) && Fits() && Inside());
            Shoot("open-list");
            Rows()[0].GrabFocus();
            await Tap(Key.Enter);
            Check("one press, and there are the armies", await Soon(() => Find<ArmyChoice>(main).Count() == 1 && Find<Button>(main).Count(b => b.Name.ToString().StartsWith("Army") && !b.Disabled) == 3, 60) && Fits() && Inside(), $"{main.Friends?.Stage} {main.Friends?.Refusal} {string.Join(" | ", stranger.Log.TakeLast(6))}"); // no text
            Check("nobody only looks on here", Seen("OnlyWatch") == null && Seen("GoAway") != null);
            await Frames(10);
            Shoot("open-armies");
            await Hit("Army2");
            Check("one press, and the army is mine", await Soon(() => main.Friends is { Watches: false, Player: 2 } && main.Running is { LooksOn: false } && Find<ArmyChoice>(main).Count() == 0, 20), string.Join(" | ", stranger.Log.TakeLast(6))); // no text
            Battle battle = main.Running!;
            Check("nobody draws among strangers", !battle.CanDraw && !battle.CanGiveUp);
            await Tap(Key.P);
            await Soon(() => false, 1);
            Check("pause belongs to the host", stranger.PausedBy == 0 && main.Friends!.PausedBy == 0);
            stranger.SetPace(100, false);
            await Soon(() => main.Friends!.PausedBy < 0);
            await Tap(Key.P);
            await Soon(() => false, 1);
            Check("and nobody else stops him", stranger.PausedBy < 0);
            Shoot("open-mine");
            await Tap(Key.Escape);
            await Frames(6);
            Check("the menu has no pause, no code and no giving up", Seen("Code") == null && Seen("GiveUp") == null && Fits() && Inside());
            Shoot("open-menu");
            await Tap(Key.Escape);
            await Frames(4);
            stranger.SendAway(2);
            Check("whoever is sent away reads it on the page", await Soon(() => Find<TogetherScreen>(main).Any() && Says("The host has sent you away")) && Fits() && stranger.FreeArmies.Contains(2));
            Shoot("open-away");
            mate.QueueFree();
        }

        // My own.
        await Soon(() => Seen("OpenMatch") is { Disabled: false });
        FarDoor.Agreed = false;
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Who") != null);
        Session own = Page().Session!;
        Check("with an open chair START waits for a friend", Seen("Go") is { Disabled: true });
        await Hit("Who");
        await Hit("Who");
        Check("the third choice asks the host too", Seen("Agreed") != null && !own.Open && Fits());
        await Hit("Agreed");
        Check("everybody", await Soon(() => own.Open && own.Near && FarDoor.Everybody && Seen("Who")!.Text == "EVERYBODY", 3) && Fits() && Inside(), Seen("Who")?.Text ?? "");
        Shoot("open-table");
        Check("START waits for nobody", Seen("Go") is { Disabled: false });
        await Hit("MayWatch");
        Check("others may watch, or not", own.MayWatch && FarDoor.MayWatch);
        await Hit("MayWatch");
        Check("one press takes it back", !own.MayWatch && !FarDoor.MayWatch);
        foreach (int size in (int[])[4, 0]) { Video.Set(Setting.InterfaceSize, size); await Frames(8); Check($"the foot fits, size {size}", Fits() && Inside()); Shoot($"open-size-{size}"); }
        Video.Set(Setting.InterfaceSize, 2);
        await Frames(8);
        await Hit("Go");
        Check("alone with computers, at once", await Soon(() => main.Running != null && own.Stage == Phase.Playing, 60) && own.Persons.Count == 1 && own.Setup!.Players.Count(p => p.Computer != null) >= 1);
        // A stranger comes in.
        var looks = new OpenSearch(new UdpCarrier(), Pack.Rules, settings: Another());
        looks.Hint(own.Port);
        beside.Add(() => looks.Look());
        Check("a stranger sees it", await Soon(() => looks.Found.Count == 1));
        beside.Clear();
        using (Session guest = Session.Join(looks, looks.Found[0], Passport.New("Sami"), version: Main.Version))
        {
            var visitor = new Mate(guest);
            AddChild(visitor);
            Check("and comes in without a knock", await Soon(() => guest is { Stage: Phase.Playing, Watches: true }, 40) && Seen("LetIn") == null, $"{guest.Stage} {guest.Refusal}");
            guest.Ask(guest.FreeArmies.First());
            Check("he leads an army", await Soon(() => guest.Player >= 0 && own.Persons.Count == 2));
            FriendsPanel panel = main.Hud!.Part<FriendsPanel>();
            Check("the host has a key for him", await Soon(() => panel.Outs.ContainsKey(guest.Player)) && !panel.Outs.ContainsKey(own.Player));
            Shoot("open-guest");
            int his = guest.Player;
            await Click(panel.Outs[his].GetCenter(), MouseButton.Left);
            await Frames(6);
            Check("the first press only asks", guest.Stage == Phase.Playing);
            Shoot("open-asks");
            await Click(panel.Outs[his].GetCenter(), MouseButton.Left);
            Check("the second one sends him away", await Soon(() => guest is { Stage: Phase.Refused, Refusal: Refusal.SentAway }));
            visitor.QueueFree();
        }
        main.ShowHome();
        await Frames(6);

        // Many, and every size, and Arabic.
        (string Name, string Map, int People, int Computers, int Minutes, WayKind Way)[] some = [("Nour", "Storm Coast", 1, 3, 4, WayKind.Good), ("عمر", "Great Delta", 2, 6, 17, WayKind.Good), ("Katharina-Magdalena", "Coral Isles", 3, 1, 42, WayKind.Fair), ("李明", "Amber Estuary", 1, 7, -1, WayKind.Fair), ("Sven", "", 1, 1, 65, WayKind.Slow)]; // no text
        OpenMatch[] few = [.. some.Select((s, n) => Pretended(n, Called.Of(s.Name, n * 5), s.Map, s.People, s.Computers, s.Minutes, s.Way))], many = [.. Enumerable.Range(0, 24).Select(n => few[n % few.Length] is var one ? Pretended(100 + n, one.Card.Host, one.Card.Map, one.Card.People, one.Card.Computers, n, (WayKind)(n / 8)) : one)];
        var shown = new TogetherScreen();
        shown.PretendOpen(few);
        shown.Pretend(new Invitation(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 9), 1, Called.Of("Lena", 3), "Storm Coast", 1, 2, Pack.Rules, Main.Version, false, false)); // no text
        main.ShowForPictures(shown); // no text
        await Soon(() => Rows().Length == 5 && !ListPicture.AtWork);
        await Frames(20);
        Check("matches of the house first, then the open ones", Rows().Length == 5 && Listed());
        Shoot("open-some");
        await PadTap(JoyButton.DpadUp, 10);                       // it wakes up
        for (int n = 0; n < 8 && !(Hand.Ring is { } at && Rows()[1].GetGlobalRect().Grow(4).Encloses(at)); n++) await PadTap(JoyButton.DpadUp, 8);
        Check("a controller walks through them", Pad.InUse && Hand.Ring is { } ring && Rows()[1].GetGlobalRect().Grow(4).Encloses(ring), $"{Pad.InUse} {Hand.Ring} {Rows()[1].GetGlobalRect()} {PadHand.Goal?.Name}"); // no text
        Shoot("open-pad");
        Input.ParseInputEvent(new InputEventMouseMotion { Position = new Vector2(400, 300), GlobalPosition = new Vector2(400, 300), Relative = new Vector2(30, 0) });
        foreach (int size in (int[])[4, 0]) { Video.Set(Setting.InterfaceSize, size); await Frames(12); Check($"the list fits, size {size}", Listed()); Shoot($"open-list-{size}"); }
        Video.Set(Setting.InterfaceSize, 2);
        string here = Language.Now.Id;
        Language.Use(Language.Find("ar")!);
        shown = new TogetherScreen();
        shown.PretendOpen(few);
        main.ShowForPictures(shown);
        await Frames(20);
        Check("the list in Arabic", Rows().Length == 5 && Listed());
        Shoot("open-arabic");
        shown.PretendOpen();
        await Frames(6);
        Shoot("open-none-arabic");
        shown = new TogetherScreen();
        main.ShowForPictures(shown);
        Language.Use(Language.Find(here)!);
        ulong began = Time.GetTicksUsec();
        shown.PretendOpen(many);
        double took = (Time.GetTicksUsec() - began) / 1000.0;
        await Frames(6);
        Check("as many as the page shows, and it stays quick", Rows().Length == 24 && Listed() && took < 60, $"{took:F1} ms");
        GD.Print($"     a full list takes {took:F1} ms"); // no text
        began = Time.GetTicksUsec();
        shown.PretendOpen([.. many.Skip(1).Select(m => m with { Card = m.Card with { Minutes = m.Card.Minutes + 1 } })]);
        took = (Time.GetTicksUsec() - began) / 1000.0;
        Check("new cards cost nearly nothing", Rows().Length == 23 && took < 10, $"{took:F1} ms"); // no text
        GD.Print($"     new cards for all of them take {took:F1} ms"); // no text
        await Frames(6);
        Shoot("open-many");
        main.ShowHome();
        await Frames(4);
        (FarDoor.Everybody, FarDoor.Near, FarSettings.Usual) = (false, true, usual);
    }
}
