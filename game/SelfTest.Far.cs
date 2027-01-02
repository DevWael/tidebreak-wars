using Godot;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=far: a table with a code. Who may come, copying, typing, a wrong code, a table that is not there, and a friend who finds it. docs/far-friends.md
public partial class SelfTest
{
    private async Task CheckFar()
    {
        Button? Seen(string name) => Find<Button>(main).LastOrDefault(b => b.Name == name && b.IsVisibleInTree() && !b.IsQueuedForDeletion());
        async Task Hit(string name) { await Click(Seen(name)!.GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(4); }
        bool Says(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && Read(l.Text).Contains(words));
        TogetherScreen Page() => Find<TogetherScreen>(main).Single(p => !p.IsQueuedForDeletion());
        LineEdit Field() => Find<LineEdit>(main).Single(f => f.Name == "AddressField" && !f.IsQueuedForDeletion());
        List<Action> beside = [];
        async Task<bool> Soon(Func<bool> done, int seconds = 12)
        {
            for (ulong last = Time.GetTicksMsec() + (ulong)seconds * 1000; Time.GetTicksMsec() < last;) { foreach (Action one in beside) one(); if (done()) return true; await Frames(1); OS.DelayMsec(3); }
            return false;
        }
        async Task Type(string code) { Field().Text = code; Field().EmitSignal(LineEdit.SignalName.TextChanged, code); await Frames(2); }

        TogetherScreen.Meets = false;
        FarDoor.Near = true;
        main.ShowHome();
        await Frames(4);
        await Press("PLAY TOGETHER");
        await Frames(6);

        // What one types.
        TableCode other = TableCode.Draw();
        string digits = other.Text.Replace(" ", "");
        bool clip = DisplayServer.GetName() != "headless";
        async Task Ctrl(Key key)
        {
            foreach (bool down in (bool[])[true, false]) { Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down, CtrlPressed = true }); await Frames(2); }
        }
        await Type("135");
        Check("a group that no code has is told at once", Says("No code has these digits") && Page().Session == null && Fits());
        Shoot("far-wrong");
        await Type(digits[..5]);
        Check("the gap comes by itself", Field().Text == $"{digits[..3]} {digits[3..5]}" && !Says("No code has these digits") && Page().Session == null, Field().Text);
        await Type(digits);
        Check("the last digit goes to the table", Page().Session is { Stage: Phase.Knocking } && Field().Text == other.Text);
        Check("it says what happens now", await Soon(() => Says("Looking for the table"), 3));
        Shoot("far-looks");
        ulong began = Time.GetTicksMsec();
        Check("a table that is not there is told within 20 seconds", await Soon(() => Says("Nobody is at this table"), 25) && Time.GetTicksMsec() - began < 24_000);
        Check("and what was typed still stands there", Field().Text == other.Text && !Seen("JoinTyped")!.Disabled);
        Shoot("far-nobody");
        // What a friend has sent.
        if (clip)
        {
            DisplayServer.ClipboardSet("call me: +20 100 123 4567");
            await Hit("Paste");
            Check("a telephone number is no code", Says("There is no code in it") && Page().Session == null && Fits());
            DisplayServer.ClipboardSet($"تعالى نلعب \u200f{other.Text}\u200e بسرعة");
            await Hit("Paste");
            Check("paste finds the code in a message and goes there", Page().Session is { Stage: Phase.Knocking } && Field().Text == other.Text);
            await Tap(Key.Escape);
            await Soon(() => Seen("OpenMatch") is { Disabled: false });
            Seen("OpenMatch")!.GrabFocus();
            await Ctrl(Key.V);
            Check("Ctrl+V does the same anywhere on the page", await Soon(() => Page().Session is { Stage: Phase.Knocking }, 2));
            await Tap(Key.Escape);
            await Soon(() => Seen("OpenMatch") is { Disabled: false });
        }

        // Somebody has a table only for those with the code.
        FarSettings Another() => FarSettings.Usual with { Self = null, Guests = null };
        using (Session friend = Session.Host(new FarCarrier(new UdpCarrier(), other, settings: Another()) { Near = false }, Passport.New("Lena"), TogetherScreen.FirstTable(), version: Main.Version))
        {
            using var door = new HouseDoor(friend);
            beside.Add(() => { friend.Look(); door.Look(); });
            await Soon(() => false, 3);
            Check("a table only with the code stands in no list", Page().Houses.All(h => h.Host != "Lena"));
            await Type("");
            await Type(other.Text);
            Check("who types the code stands at the door", await Soon(() => Says("Lena is asked to let you in")) && friend.Knocks.Length == 1 && Fits());
            Shoot("far-door");
            friend.Answer(friend.Knocks[0], true);
            Check("and sits at the table when the host says yes", await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: false } && Seen("Go") is { Text: "READY" }));
            Check("a guest sees the code too, and cannot change who may join", await Soon(() => Seen("Copy") is { } shown && shown.Text == other.Text, 3) && Seen("Who") == null);
            Shoot("far-guest");
            await Tap(Key.Escape);
            await Soon(() => Seen("OpenMatch") != null);
            Check("the code stays in the field for whoever comes back", Field().Text == other.Text);
            beside.Clear();
        }

        // Two tables with one code.
        using (Session one = Session.Host(new FarCarrier(new UdpCarrier(), other, settings: Another()) { Near = false }, Passport.New("Nour"), TogetherScreen.FirstTable(), version: Main.Version))
        using (Session two = Session.Host(new FarCarrier(new UdpCarrier(), other, settings: Another()) { Near = false }, Passport.New("Mei"), TogetherScreen.FirstTable(), version: Main.Version))
        {
            beside.Add(() => { one.Look(); two.Look(); });
            await Soon(() => false, 1);
            await Hit("JoinTyped");
            Page().Session!.KnockAt(one.Port);
            Page().Session!.KnockAt(two.Port);
            Check("two tables with one code: both hosts are named", await Soon(() => Says("Two tables have this code") && Find<Button>(main).Count(b => b.Name.ToString().StartsWith("Table") && b.IsVisibleInTree()) == 2) && Fits());
            Shoot("far-two");
            Seen($"Table{Page().Session!.Choices.Single(c => c.Host == "Mei").Id}")!.EmitSignal(BaseButton.SignalName.Pressed);
            Check("only the chosen one hears of me", await Soon(() => two.Knocks.Length == 1) && one.Knocks.Length == 0);
            two.Answer(two.Knocks[0], false);
            Check("a no is told", await Soon(() => Says("The host did not let you in")) && Fits());
            Shoot("far-no");
            beside.Clear();
        }

        // A friend's match runs already, and I come late.
        Table late = TogetherScreen.FirstTable();
        late = late with { Frame = late.Frame with { Map = "Great Delta" }, Chairs = [new Chair(ChairKind.Open, 0), .. Enumerable.Range(1, 3).Select(n => new Chair(ChairKind.Computer, n % 2, new[] { "france", "egypt", "iran" }[n - 1]))] }; // no text
        using (var friend = Session.Host(new FarCarrier(new UdpCarrier(), other, settings: Another()) { Near = false }, Passport.New("Nour", "germany"), late, version: Main.Version))
        {
            var mate = new Mate(friend);
            friend.Breathe();                                       // my world is built on the same thread as hers
            AddChild(mate);
            await Soon(() => friend.Stage == Phase.Table, 3);
            Check("her match begins without me", friend.Start(7) && await Soon(() => friend.Stage == Phase.Playing, 30));
            await Soon(() => false, 2);
            friend.SetPace(100, true);                              // she has no state to give away, so I get the match from its first turn on
            await Hit("JoinTyped");
            Page().Session!.KnockAt(friend.Port);
            await Soon(() => friend.Knocks.Length == 1);
            friend.Answer(friend.Knocks[0], true);
            Check("whoever comes late sees the armies and nothing of the battle", await Soon(() => Find<ArmyChoice>(main).Count() == 1 && Find<Button>(main).Count(b => b.Name.ToString().StartsWith("Army") && !b.Disabled) == 3, 60) && Fits() && Inside());
            await Frames(10);
            Shoot("far-armies");
            await Hit("Army2");
            Check("one press, and the army is mine", await Soon(() => main.Friends is { Watches: false, Player: 2 } && main.Running is { LooksOn: false } && Find<ArmyChoice>(main).Count() == 0, 20) && friend.PersonOf(2) != null, $"{string.Join(" | ", friend.Log.TakeLast(12))} || {Godot.FileAccess.GetFileAsString("user://together.txt").Replace("\n", " | ")}"); // no text
            Shoot("far-mine");
            // Somebody knocks at the match of the friend: that is not my door.
            Check("only the host hears a knock", Seen("LetIn") == null);
            main.ShowHome();
            Check("and when I leave a computer has it again", await Soon(() => friend.FreeArmies.Contains(2)));
            mate.QueueFree();
            await Press("PLAY TOGETHER");
            await Frames(6);
        }

        // With a controller: the digits in a window.
        await PadTap(JoyButton.DpadRight, 4);
        await Frames(4);
        Check("with a controller JOIN can be pressed without a digit", Pad.InUse && Seen("JoinTyped") is { Disabled: false });
        await PadTo(Seen("JoinTyped")!.GetGlobalRect().GetCenter());
        await PadTap(JoyButton.A, 12);
        Check("it opens the digits of a code", Seen("Digit1") != null && Seen("Digit0") != null && Fits() && Inside());
        for (int n = 0; n < 12 && PadHand.Goal?.Name.ToString().StartsWith("Digit") != true; n++) await PadTap(JoyButton.DpadUp, 4);
        await PadTap(JoyButton.DpadRight, 8);
        await PadTap(JoyButton.A, 4);
        string Spelled() => Read(Find<Label>(main).Single(l => l.Name == "Spelled").Text);
        Check("the cross walks over them, and A takes one", Spelled().Count(c => c == '_') == TableCode.Length - 1, Spelled());
        Shoot("far-digits");
        Seen("Less")!.EmitSignal(BaseButton.SignalName.Pressed);
        foreach (char digit in digits[..2]) Seen($"Digit{digit}")!.EmitSignal(BaseButton.SignalName.Pressed);
        char bad = "0123456789".First(d => !TableCode.HasRhythm(digits[..2] + d) || digits[0] == digits[1]);
        if (digits[0] != digits[1]) Seen($"Digit{bad}")!.EmitSignal(BaseButton.SignalName.Pressed);
        Check("a digit that no code has there is not taken", Spelled().Count(c => c == '_') == TableCode.Length - 2, Spelled());
        foreach (char digit in digits[2..]) Seen($"Digit{digit}")!.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(4);
        Check("the last digit goes to the table at once", Seen("Digit1") == null && Page().Session is { Stage: Phase.Knocking });
        await Tap(Key.Escape);
        await Soon(() => Seen("OpenMatch") is { Disabled: false });
        Input.ParseInputEvent(new InputEventMouseMotion { Position = new Vector2(400, 300), GlobalPosition = new Vector2(400, 300), Relative = new Vector2(30, 0) });
        await Frames(4);

        // My own.
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Copy") is { Disabled: false });
        Session host = Page().Session!;
        string code = host.Code!.Text;
        string Small() => Seen("Copy")!.GetChildren().OfType<Label>().Single().Text;
        Check("a code stands large at the table, and who may join", Seen("Copy")!.Text == code && Small() == "COPY" && Seen("Who")!.Text == "EVERYBODY NEAR ME" && host.Near && Fits() && Inside(), $"{Seen("Copy")!.Text} {Small()} {Seen("Who")!.Text} {Fits()} {Inside()}");
        Shoot("far-table");
        if (clip) DisplayServer.ClipboardSet("");
        await Hit("Copy");
        Check("one press copies it", Small() == "COPIED" && (!clip || DisplayServer.ClipboardGet() == code));
        Shoot("far-copied");
        Check("and the key says COPY again", await Soon(() => Small() == "COPY", 4));
        if (clip) DisplayServer.ClipboardSet("");
        await Ctrl(Key.C);
        Check("Ctrl+C at the table does the same", Small() == "COPIED" && (!clip || DisplayServer.ClipboardGet() == code));
        await Soon(() => Small() == "COPY", 4);
        await Hit("NewCode");
        Check("another code is drawn", await Soon(() => Seen("Copy") is { Disabled: false } now && now.Text != code), Seen("Copy")?.Text ?? "");
        code = host.Code!.Text;
        await Hit("KeepCode");
        Check("it can be kept for the next evenings", FarDoor.Keeps && Seen("KeepCode")!.ButtonPressed);
        await Hit("KeepCode");
        Check("and not", !FarDoor.Keeps && !Seen("KeepCode")!.ButtonPressed);
        await Hit("Who");
        Check("one press, and only who has the code comes in", !host.Near && !FarDoor.Near && Seen("Who")!.Text == "ONLY WITH THE CODE" && Fits() && Inside());
        Shoot("far-closed");
        // A friend comes, and somebody whom I do not want.
        Session Comes(string name) => Session.Join(new FarCarrier(new UdpCarrier(), host.Code!, settings: Another(), knocks: [new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, host.Port)]), Passport.New(name), version: Main.Version);
        using (Session friend = Comes("Sami"))
        {
            beside.Add(friend.Look);
            Check("a knock: his name, and yes or no", await Soon(() => Seen("LetIn") != null && Seen("NotIn") != null && (Says("SAMI") || Says("Sami")) && Says("wants to join")) && Fits() && Inside() && host.Table!.Chairs.All(c => c.Name != "Sami"));
            Shoot("far-knock");
            string mine = Language.Now.Id;
            Language.Use(Language.Find("ar")!);
            await Soon(() => false, 1);
            Check("a knock in Arabic", Seen("LetIn") is { Text: "أدخله" });
            Shoot("far-knock-arabic");
            Language.Use(Language.Find(mine)!);
            await Soon(() => false, 1);
            await Hit("LetIn");
            Check("LET IN, and he sits at the table", await Soon(() => friend.Stage == Phase.Table && Seen("LetIn") == null));
            Shoot("far-in");
            beside.Clear();
        }
        for (int n = 0; n < 5; n++)
        {
            using Session friend = Comes($"Guest {n}");
            beside.Add(friend.Look);
            // All of them have the address of this computer, and one no is enough for all.
            bool asked = await Soon(() => Seen("NotIn") != null || friend.Stage == Phase.Refused);
            if (n == 0) { Check("the next one is asked for too", asked && Seen("NotIn") != null); await Hit("NotIn"); }
            Check($"guest {n} is not let in", await Soon(() => friend.Refusal == Refusal.NotLetIn) && Seen("NotIn") == null);
            beside.Clear();
        }
        Seen("Who")!.GrabFocus();
        FarDoor.Agreed = true;
        await Tap(Key.Enter);
        Check("Enter on the same key opens it for everybody", await Soon(() => host.Open && Seen("Who")!.Text == "EVERYBODY", 2) && Fits() && Inside(), Seen("Who")?.Text ?? "");
        await Frames(6);
        await Tap(Key.Enter);
        Check("and once more for those near me", await Soon(() => host.Near && !host.Open && FarDoor.Near && !FarDoor.Everybody, 2));
        await Frames(6);
        await Tap(Key.Enter);
        foreach (int size in (int[])[4, 0])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            Check($"the foot fits, size {size}", Fits() && Inside());
            Shoot($"far-size-{size}");
        }
        Video.Set(Setting.InterfaceSize, 2);
        string here = Language.Now.Id;
        Language.Use(Language.Find("ar")!);
        await Frames(10);
        Check("in Arabic the code reads from left to right", Seen("Copy")!.Text == code && Seen("Copy")!.TextDirection == Control.TextDirection.Ltr && Fits() && Inside(), Seen("Copy")!.Text);
        Shoot("far-arabic");
        await Tap(Key.Escape);
        await Soon(() => Seen("OpenMatch") != null);
        main.ShowTogether(Refusal.NoWay);
        await Frames(6);
        Check("no way found: the line fits in Arabic", Fits() && Inside());
        Shoot("far-noway-arabic");
        Language.Use(Language.Find(here)!);
        main.ShowTogether(Refusal.NoWay);
        await Frames(6);
        Check("no way found says what helps", Says("No answer. If the table is open, try a phone as the network, or UPnP in the router") && Fits());
        Shoot("far-noway");
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Who") != null);
        Check("the next table of the evening has the same code and the same choice", Page().Session!.Code!.Text == code && !Page().Session!.Near, $"{Page().Session!.Code!.Text} {code} {Page().Session!.Near}");
        Check("what happened on the way is written down, without a code", Godot.FileAccess.GetFileAsString("user://together.txt") is { Length: > 50 } notes && !notes.Contains(code) && !System.Text.RegularExpressions.Regex.IsMatch(notes, @"\d+\.\d+\.\d+\.\d+:"), Godot.FileAccess.GetFileAsString("user://together.txt")); // no text
        await Tap(Key.Escape);
        await Frames(6);
        FarDoor.Near = true;
    }
}
