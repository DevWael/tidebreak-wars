using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=together: the door to a match with others, the table, and a friend who sits down at it. The friend is a second session in this program.
public partial class SelfTest
{
    private async Task CheckTogether()
    {
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
        bool Why(string words) => Seen("Go") is { Disabled: true } go && Find<Label>(go).Any(l => Plain(l).Contains(words));
        bool Says(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Contains(words));
        TogetherScreen Page() => Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion());
        Session? friend = null;
        async Task<bool> Soon(Func<bool> done)
        {
            for (int n = 0; n < 600; n++) { friend?.Look(); if (done()) return true; await Frames(1); OS.DelayMsec(3); }
            return false;
        }
        // A coast takes seconds.
        async Task<bool> Later(Func<bool> done)
        {
            for (ulong last = Time.GetTicksMsec() + 90_000; Time.GetTicksMsec() < last;) { if (await Soon(done)) return true; }
            return false;
        }
        // Everything about the coast is behind its name.
        async Task Coast(string name) { await HitIn("Coast", name); await Press("Done"); await Frames(4); }
        async Task<bool> Named(string name) { await Hit("Coast"); bool there = Seen(name) != null; await Press("Done"); await Frames(4); return there; }
        async Task<string> Number() { await Hit("Coast"); string there = Field("CoastNumber").Text; await Press("Done"); await Frames(4); return there; }
        async Task TypeCoast(int number)
        {
            await Hit("Coast");
            LineEdit field = Field("CoastNumber");
            field.GrabFocus();
            field.Text = $"{number}"; // no text
            field.EmitSignal(LineEdit.SignalName.TextSubmitted, field.Text);
            await Press("Done");
            await Frames(4);
        }
        async Task Resize(int size) { Video.Set(Setting.InterfaceSize, size); await Frames(8); }

        // What was chosen for a match alone comes back afterwards.
        MatchChoice.SetSurvival(true);
        MatchChoice.SetMap("Great Delta");
        main.ShowHome();
        await Frames(4);
        await Press("PLAY TOGETHER");
        await Frames(6);
        Check("the first screen leads to the matches of the house", Find<TogetherScreen>(main).Any() && Seen("OpenMatch") != null);
        Check("without an address there is nowhere to go", Seen("JoinTyped")!.Disabled);
        LineEdit Field(string name) => Find<LineEdit>(main).Single(f => f.Name == name && !f.IsQueuedForDeletion());
        Field("NameField").Text = "Nour";
        Field("NameField").EmitSignal(LineEdit.SignalName.TextChanged, "Nour");
        Check("the name is kept, and the number behind it stays the same", Identity.Name == "Nour" && Identity.Passport.Key != 0 && Identity.Passport.Key == Identity.Passport.Key);
        Field("AddressField").Text = "300.1.1.1:x";
        Field("AddressField").EmitSignal(LineEdit.SignalName.TextChanged, "300.1.1.1:x");
        await Hit("JoinTyped");
        Check("a wrong address is told", await Soon(() => Says("No such address")));
        Shoot("together-door");

        // Two who have typed no name.
        Page().Pretend([.. new[] { (7ul, "Player"), (5ul, "Player"), (6ul, "Lena") }.Select(h => new Invitation(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 1), h.Item1, h.Item2, "Storm Coast", 1, 2, Pack.Rules, Main.Version, false, false))]);
        await Frames(3);
        Check("two hosts without a name are told apart in the list", Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("House")).Select(b => b.GetMeta(ChoiceScreen.Says).AsString()).SequenceEqual(["Player 2", "Player", "Lena"]));
        Page().Pretend(null);

        // Another match in the house is found, and is full of life.
        using (Session other = Session.Host(new UdpCarrier(), Passport.New("Lena"), TogetherScreen.FirstTable(), version: Main.Version))
        {
            using var door = new HouseDoor(other);
            // Others in the house may have a match open too, such as the test beside this one.
            Button? Lenas() => Page().Houses.FirstOrDefault(h => h.Host == "Lena") is { } lena ? Seen($"House{lena.Id}") : null;
            Check("a match in the house stands in the list by itself", await Soon(() => { other.Look(); door.Look(); return Lenas() != null; }));
            Shoot("together-found");
            await Hit(Lenas()!.Name);
            Check("a click sits down at its table", await Soon(() => { other.Look(); return Page().Session is { Stage: Phase.Table, IsHost: false } && Seen("Go") is { Text: "READY" }; }));
            await Soon(() => { other.Look(); return Page().Session!.Table!.Chairs[1].Colour >= 0; });
            Check("a guest cannot change the map, the rules or the place of the host", Seen("Rules")!.Disabled && KindNow == "With bases" && Seen("Coast")!.Disabled && Seen("Country0")!.Disabled && !Seen("Country1")!.Disabled);
            await Hit("Go");
            Check("READY arrives at the host, and the key says the way back", await Soon(() => { other.Look(); return other.Table!.Chairs[1].Ready && Seen("Go")!.Text == "WAIT FOR ME"; }));
            Shoot("together-guest");
            other.Lands = CoastWork.PrintOf;
            other.SetFrame(other.Table!.Frame with { Map = "New Coast 1.38" });
            Check("a guest sees the coast of the host, with its number", await Soon(() => { other.Look(); return Says(MapName.Full("New Coast 1.38").Caps()); }) && MapName.Full("New Coast 1.38").EndsWith("38"));
            Check("his computer draws the same one", await Later(() => { other.Look(); return other.Table!.Chairs.Where(c => c.Kind == ChairKind.Person).All(c => c.Land == LandState.Same) && Seen("Start4") != null; }));
            other.Dispose();
            Check("when the host leaves it is told, and the list is there again", await Soon(() => Says("The host has left") && Seen("OpenMatch") != null));
        }

        // An own match.
        await Hit("OpenMatch");
        Check("OPEN A MATCH leads to the table, with bases", await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Go") != null) && MatchChoice.Bases && !MatchChoice.Survival);
        Session host = Page().Session!;
        Check("alone nobody can start, and it says why", Seen("Go")!.Disabled && Why("Nobody else is here"));

        // Both have opened a match: one of them is asked to come to the other.
        using (Session other = Session.Host(new UdpCarrier(), Passport.New("Lena"), TogetherScreen.FirstTable(), version: Main.Version))
        {
            var door = new HouseDoor(other);
            while (door.Id > 1UL << 40) door = new HouseDoor(other); // the older number stays, whoever has it
            using HouseDoor open = door;
            TogetherScreen.Meets = true;
            Check("who is alone at his table is asked to come to the other one", await Soon(() => { other.Look(); open.Look(); return Seen("Go") is { Disabled: false, Text: "JOIN" }; }) && Says("Lena has a match open too") && Fits());
            Shoot("together-both");
            await Hit("Go");
            Check("one press, and he sits there", await Soon(() => { other.Look(); open.Look(); return Page().Session is { Stage: Phase.Table, IsHost: false } && Seen("Go") is { Text: "READY" }; }) && other.Table!.Chairs[1].Kind == ChairKind.Person);
            Check("apart, the second is red", await Soon(() => { other.Look(); return other.Table!.Chairs[1].Colour == 1; }));
            other.SetChair(1, other.Table!.Chairs[1] with { Team = 0 });
            Check("beside a friend nobody is red", await Soon(() => { other.Look(); return other.Table!.Chairs[1] is { Team: 0, Colour: 4 }; }));
            TogetherScreen.Meets = false;
        }
        await Soon(() => Seen("OpenMatch") != null);
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Go") != null);
        await Hit("AddComputer");
        Check("with a computer beside him START still waits for the friend", await Soon(() => Page().Session!.Table!.Chairs.Any(c => c.Kind == ChairKind.Computer) && Seen("Go")!.Disabled) && Why("Nobody else is here"));
        await Tap(Key.Escape);
        await Soon(() => Seen("OpenMatch") != null);

        // Friends who were side by side find their table so again.
        TableKept.Path = "user://together-table-test.cfg"; // no text
        Together.Table plain = TogetherScreen.FirstTable();
        Together.Table side = plain with { Chairs = [.. plain.Chairs.Select((c, n) => n < 2 ? new Chair(ChairKind.Person, 0, Name: $"{n}") : n < 4 ? new Chair(ChairKind.Computer, 1, Level: BotLevel.Hard) : new Chair(ChairKind.Closed, n))] }; // no text
        TableKept.Keep(side);
        Check("the next table is as the friends had it", TogetherScreen.FirstTable().Chairs is [{ Team: 0 }, { Kind: ChairKind.Open, Team: 0 }, { Kind: ChairKind.Computer, Team: 1, Level: BotLevel.Hard }, { Kind: ChairKind.Computer, Team: 1, Level: BotLevel.Hard }, ..] next && next.Count(c => c.Plays) == 2);
        TableKept.Keep(plain with { Chairs = [.. side.Chairs.Select((c, n) => c with { Team = n })] });
        Check("and against each other after a match like that", TogetherScreen.FirstTable().Chairs.All(c => c.Kind != ChairKind.Computer));
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(TableKept.Path));
        TableKept.Path = "";
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Go") != null);
        host = Page().Session!;
        friend = Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New("Sami", "france"), version: Main.Version);
        friend.Breathe(); // as in the game: on a busy machine a page takes longer than the ten seconds after which somebody silent loses his place
        var lives = new Friend(friend);
        AddChild(lives);
        Check("a friend comes and is seen", await Soon(() => friend.Stage == Phase.Table && host.Table!.Chairs[1].Name == "Sami" && Seen("Country1") != null));
        await Frames(4);
        Check("while he is not ready START rests, and his band says why", Seen("Go")!.Disabled && Find<SidesScreen.Band>(main).Count(m => !m.IsQueuedForDeletion() && m.Holds) == 1);
        friend.Wish(friend.Table!.Chairs[friend.Chair] with { Country = "germany", Colour = 3, Start = 4, Ready = true });
        Check("his wishes are seen, and START can be pressed", await Soon(() => host.Table!.Chairs[1] is { Country: "germany", Colour: 3, Start: 4, Ready: true } && !Seen("Go")!.Disabled));
        await Hit("Start5");
        Check("nobody takes the place of a person", host.Table!.Chairs[0].Start != 4 && host.Table.Chairs[1].Start == 4);
        await Hit("Start2");
        Check("a click on the map takes a free place", await Soon(() => host.Table!.Chairs[0].Start == 1 && friend.Table!.Chairs[0].Start == 1));
        await Hit("Country1");
        await Hit("Extra50");
        Check("the host gives the weaker friend more money, and all see it", await Soon(() => friend.Table!.Chairs[1] is { Extra: 50, Ready: true }) && Fits());
        Shoot("together-extra");
        await Hit("Extra0");
        await Soon(() => friend.Table!.Chairs[1].Extra == 0);
        await Tap(Key.Escape);
        await Frames(4);
        await Hit("AddComputer");
        Check("a computer comes to the table, to the friend on whose side it is shown", await Soon(() => friend.Table!.Chairs.Count(c => c.Kind == ChairKind.Computer) == 1) && friend.Table!.Chairs[2].Team == friend.Table.Chairs[1].Team);
        await Hit("Country2");
        await Hit("LevelAdmiral");
        Check("its level is chosen in its panel", await Soon(() => friend.Table!.Chairs[2] is { Kind: ChairKind.Computer, Level: BotLevel.Admiral }));
        Check("a colour that a person has cannot be taken", Seen("Pick3")!.Disabled && !Seen("Pick5")!.Disabled && Seen("Spot5")!.Disabled && !Seen("Spot6")!.Disabled && Fits());
        await Hit("Pick5");
        await Soon(() => friend.Table!.Chairs[2].Colour == 5);
        await Hit("Spot6");
        Check("the same panel has the start places", await Soon(() => friend.Table!.Chairs[2].Start == 5));
        await Hit("Team1");
        Check("colour and team are chosen there too", await Soon(() => friend.Table!.Chairs[2] is { Colour: 5, Team: 0 }));
        Shoot("together-panel");
        await Tap(Key.Escape);
        await Frames(4);
        Check("Esc closes the panel and not the table", Seen("Pick5") == null && Page().Session == host);
        await Hit("TeamForm");
        await Hit("UsualSide");
        Check("side by side against computers with one press", await Soon(() => friend.Table!.Chairs is var c && c[0].Team == c[1].Team && c.Count(x => x.Kind == ChairKind.Computer) == 2 && c.Where(x => x.Kind == ChairKind.Computer).All(x => x.Team != c[0].Team)));
        Shoot("together-table");
        await Hit("TeamForm");
        await Hit("UsualApart");
        Check("and against each other with another one", await Soon(() => friend.Table!.Chairs is var c && c[0].Team != c[1].Team && c.All(x => x.Kind != ChairKind.Computer)));
        await HitKind("KindSurvival");
        Check("survival with one press: all on one side, and room for four", await Soon(() => friend.Table! is { Waves: not null, Frame.Survival: true, Chairs.Length: 4 } t && t.Chairs.All(c => c.Team == 0)) && Seen("TeamForm") != null && Fits() && Inside());
        await HitIn("LevelOfAll", "AllHard");
        Check("the level of the waves comes to everybody", await Soon(() => friend.Table!.Waves!.Level == BotLevel.Hard) && Seen("LevelOfAll")!.GetMeta(ChoiceScreen.Stands).AsString() == "Hard");
        friend.Wish(friend.Table!.Chairs[friend.Chair] with { Ready = true });
        Check("two against the waves can start", await Soon(() => !Seen("Go")!.Disabled));
        MatchSetup dealt = host.Table!.Deal(5, out int[] numbers);
        Check("the waves are the last player and have a colour of their own", dealt is { Survival: true, Shared: true, Players.Length: 3 } && dealt.Players[2] is { Side: 1, Computer: BotLevel.Hard } && dealt.Players.Select(p => p.Colour).Distinct().Count() == 3 && numbers[0] == 0);
        while (host.Table!.Chairs.Any(c => c.Kind == ChairKind.Closed)) { await Hit("AddComputer"); await Soon(() => friend.Table!.Chairs.SequenceEqual(host.Table!.Chairs)); }
        Shoot("together-survival");
        await HitKind("KindBases");
        Check("and back to a match against each other", await Soon(() => friend.Table!.Waves == null && !friend.Table.Frame.Survival && friend.Table.Chairs is var c && c[0].Team != c[1].Team && c.All(x => x.Kind != ChairKind.Computer) && c.Length == 8) && !MatchChoice.Survival && Seen("TeamForm") != null, $"{friend.Table!.Chairs.Length}");
        foreach (string press in (string[])["TeamForm", "UsualSide"]) await Hit(press);
        await Soon(() => friend.Table!.Chairs.Count(c => c.Kind == ChairKind.Computer) == 2);
        await HitIn("LevelOfAll", "AllAdmiral");
        await Soon(() => friend.Table!.Chairs.Where(c => c.Kind == ChairKind.Computer).All(c => c.Level == BotLevel.Admiral));
        foreach (string press in (string[])["TeamForm", "UsualSurvival"]) await Hit(press);
        Check("the enemies make room for the waves, which are as strong as they were", await Soon(() => friend.Table! is { Waves.Level: BotLevel.Admiral } t && t.Chairs.All(c => c.Kind != ChairKind.Computer)), $"{friend.Table!.Waves?.Level}");
        foreach (string press in (string[])["TeamForm", "UsualSide"]) await Hit(press);
        Check("and back again the enemies are as strong as the waves", await Soon(() => friend.Table! is { Waves: null } t && t.Chairs.Where(c => c.Kind == ChairKind.Computer).ToArray() is { Length: 2 } all && all.All(c => c.Level == BotLevel.Admiral && c.Team != t.Chairs[0].Team)), string.Join(", ", friend.Table!.Chairs.Where(c => c.Kind == ChairKind.Computer).Select(c => c.Level)));
        foreach (string press in (string[])["TeamForm", "UsualApart"]) await Hit(press);
        await Soon(() => friend.Table!.Chairs is var c && c[0].Team != c[1].Team && c.All(x => x.Kind != ChairKind.Computer));
        await Coast("Coastsalt-coast");
        Check("another map comes to everybody, and nobody is ready any more", await Soon(() => friend.Table!.Frame.Map == "Salt Coast" && !friend.Table.Chairs[1].Ready && Seen("Go")!.Disabled), host.Table!.Frame.Map);
        await Hit("Rules");
        await Hit("RuleMoneySwitch");
        await Press("Done");
        Check("so do the rules", await Soon(() => friend.Table!.Frame.UnlimitedMoney && Says("Unlimited money")));
        MatchChoice.SetUnlimitedMoney(false);

        // A coast: everybody draws it, and nobody begins before all have the same.
        ulong? lands = null;
        friend.Lands = map => map == "New Coast 1.38" ? CoastWork.PrintOf(map) : lands;
        await Coast("NewCoast");
        Check("New coast stands among the maps of a match together", await Soon(() => friend.Table!.Frame.Map == NewCoast.Coast.TitleOf(MatchChoice.CoastNumber)) && await Named("AnotherCoast"));
        await TypeCoast(38);
        Check("a number brings its coast to everybody", await Soon(() => friend.Table!.Frame.Map == "New Coast 1.38" && host.Table!.Chairs.Length == 4) && await Number() == "38", $"{host.Table!.Frame.Map}");
        friend.Wish(friend.Table!.Chairs[friend.Chair] with { Ready = true });
        Check("when all have drawn it START can be pressed", await Later(() => host.Table!.Chairs[1] is { Ready: true, Land: LandState.Same } && !Seen("Go")!.Disabled && Seen("Start4") != null) && CoastWork.PrintOf("New Coast 1.38") == NewCoast.Coast.Of(38).Print());
        Shoot("together-coast");
        await TypeCoast(24);
        await Soon(() => friend.Table!.Frame.Map == "New Coast 1.24");
        friend.Wish(friend.Table!.Chairs[friend.Chair] with { Ready = true });
        Check("while a friend still draws START rests, and says why", await Later(() => host.Table!.Chairs[0].Land == LandState.Same && Why("Sami is still drawing the coast")) && Seen("Go")!.Disabled && !host.Start(5));
        lands = 12345;
        Check("another coast under the same number is found out", await Soon(() => host.Table!.Chairs[1].Land == LandState.Other && Why("Sami has another coast")) && Seen("Go")!.Disabled && !host.Start(5));
        await Coast("AnotherCoast");
        Check("another one with one press", friend.Table!.Frame.Map != "New Coast 1.24" && NewCoast.Coast.NumberOf(MatchChoice.Map) != null, MatchChoice.Map);
        await Coast("Coastsalt-coast");
        Check("and a map made by hand needs none of this", await Soon(() => friend.Table!.Frame.Map == "Salt Coast" && host.Table!.Chairs.All(c => c.Land == LandState.Same)) && !await Named("AnotherCoast"));

        // One that the host has drawn: the whole drawing goes to everybody.
        OwnShelf.Again(empty: true);
        await Coast("Coaststorm-coast");
        await Soon(() => friend.Table!.Frame.Map == "Storm Coast");
        friend.Wish(friend.Table!.Chairs[friend.Chair] with { Ready = true });
        await Soon(() => host.Table!.Chairs[1].Ready);
        await HitIn("Coast", "OwnCoast");
        Check("without a coast of his own the tile leads to an empty paper", Find<OwnScreen>(main).Any() && Seen("Go") == null && Seen("PlayHere") != null);
        for (int n = 0; n < 1200; n++) { friend.Look(); await Frames(1); OS.DelayMsec(10); } // longer than the ten seconds after which somebody silent loses his place
        Check("while the host draws his friend keeps his chair", Page().Session == host && friend.Stage == Together.Stage.Table && host.Table!.Chairs[1] is { Kind: ChairKind.Person, Ready: true });
        await Tap(Key.Escape);
        await Frames(4);
        Check("and Esc brings him back to the table", !Find<OwnScreen>(main).Any(p => !p.IsQueuedForDeletion()) && Page().Session == host && Seen("Coast") != null && friend.Stage == Together.Stage.Table);
        OwnShelf.Save("one", OwnSample.Ten, null);
        string own = NewCoast.OwnCoast.TitleOf(OwnSample.Ten);
        friend.Lands = CoastWork.PrintOf;
        await HitIn("Coast", "OwnCoast");
        await Tap(Key.Escape);
        Check("a coast that the host has drawn comes to everybody", await Soon(() => friend.Table!.Frame.Map == own && host.Table!.Chairs.Length == 4) && Says("HOOK ISLAND"), friend.Table!.Frame.Map);
        friend.Wish(friend.Table!.Chairs[friend.Chair] with { Ready = true });
        Check("and when all have made it of the strokes START can be pressed", await Later(() => host.Table!.Chairs[1] is { Ready: true, Land: LandState.Same } && !Seen("Go")!.Disabled && Seen("Start4") != null) && CoastWork.PrintOf(own) == new NewCoast.Coast(OwnSample.Ten).Print());
        Shoot("together-own");
        await Coast("Coastsalt-coast");
        OwnShelf.Again(empty: true);

        // With the keys.
        await Tap(Key.Down);
        await Frames(2);
        Check("an arrow finds a button to begin with", GetViewport().GuiGetFocusOwner() is Button);
        Seen("Country0")!.GrabFocus();
        await Tap(Key.Enter);
        await Frames(3);
        await Tap(Key.Escape);
        await Frames(3);
        Check("after Esc his band has the focus again", Page().Session == host && GetViewport().GuiGetFocusOwner()?.Name == "Country0", $"{GetViewport().GuiGetFocusOwner()?.Name}");

        foreach (int size in (int[])[4, 0]) await SizeOf(size);
        async Task SizeOf(int size)
        {
            await Resize(size);
            while (host.Table!.Chairs.Any(c => c.Kind == ChairKind.Closed)) await Hit("AddComputer");
            await Frames(4);
            Check($"eight at the table fit, size {size}", Fits() && Inside());
            Shoot($"together-size-{size}");
        }
        await Resize(2);

        await HitIn("Country1", "Away");
        Check("before somebody is sent away the game asks", Says("SEND SAMI AWAY?") && host.Table!.Chairs[1].Kind == ChairKind.Person);
        await Hit("SendAway");
        Check("then he has to go, and his place is free", await Soon(() => friend.Stage == Phase.Refused && friend.Refusal == Refusal.SentAway) && host.Table!.Chairs[1].Kind == ChairKind.Open);
        await Tap(Key.Escape);
        await Frames(6);
        Check("Esc leaves the table and closes the match", host.Stage == Phase.Ended && Seen("OpenMatch") != null && Page().Session == null);
        await Tap(Key.Escape);
        await Frames(4);
        Check("and then goes to the first screen", Find<HomeScreen>(main).Any());
        Check("the choice for a match alone is as it was", MatchChoice.Survival);
        main.ShowTogether(Refusal.Running);
        await Frames(4);
        Check("why a match came to nothing is told", Says("The match has begun without you"));
        MatchChoice.SetSurvival(false);
        lives.QueueFree();
        friend.Dispose();
    }

    /// <summary>He answers in every picture, or the host would think after ten seconds that he is gone.</summary>
    private sealed partial class Friend(Session session) : Node { public override void _Process(double delta) => session.Look(); }
}
