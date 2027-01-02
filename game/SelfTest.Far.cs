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
        await Type("ABCD-EFGH-JKL" + TableCode.Letters.First(c => TableCode.Read("ABCD-EFGH-JKL" + c) == null));
        await Hit("JoinTyped");
        Check("a code with a wrong letter is told at once", await Soon(() => Says("A letter of this code is wrong"), 2) && Fits());
        Shoot("far-wrong");
        await Type($"Come: {other.Text.ToLowerInvariant()}");
        await Hit("JoinTyped");
        Check("it says what happens now", await Soon(() => Says("Looking for the table"), 3) && Page().Session != null);
        Shoot("far-looks");
        ulong began = Time.GetTicksMsec();
        Check("a table that is not there is told within 20 seconds", await Soon(() => Says("Nobody is at this table"), 25) && Time.GetTicksMsec() - began < 24_000);
        Check("and what was typed still stands there", Field().Text != "" && !Seen("JoinTyped")!.Disabled);
        Shoot("far-nobody");

        // Somebody has a table only for those with the code.
        using (Session friend = Session.Host(new FarCarrier(new UdpCarrier(), other) { Near = false }, Passport.New("Lena"), TogetherScreen.FirstTable(), version: Main.Version))
        {
            using var door = new HouseDoor(friend);
            beside.Add(() => { friend.Look(); door.Look(); });
            await Soon(() => false, 3);
            Check("a table only with the code stands in no list", Page().Houses.All(h => h.Host != "Lena"));
            await Type(other.Text);
            Field().GrabFocus();
            await Tap(Key.Enter);
            Check("who types the code sits at it", await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: false } && Seen("Go") is { Text: "READY" }));
            Check("a guest sees the code too, and cannot change who may join", Seen("Copy") is { } shown && shown.Text.Contains(other.Text) && Seen("Who") == null);
            Shoot("far-guest");
            await Tap(Key.Escape);
            await Soon(() => Seen("OpenMatch") != null);
            Check("the code stays in the field for whoever comes back", Field().Text == other.Text);
            beside.Clear();
        }

        // With a controller: the letters in a window.
        await PadTap(JoyButton.DpadRight, 4);
        await Frames(4);
        Check("with a controller JOIN can be pressed without a letter", Pad.InUse && Seen("JoinTyped") is { Disabled: false });
        await PadTo(Seen("JoinTyped")!.GetGlobalRect().GetCenter());
        await PadTap(JoyButton.A, 12);
        Check("it opens the letters of a code", Seen("LetterA") != null && Seen("Letter9") != null && Fits() && Inside());
        for (int n = 0; n < 12 && PadHand.Goal?.Name.ToString().StartsWith("Letter") != true; n++) await PadTap(JoyButton.DpadUp, 4);
        await PadTap(JoyButton.DpadRight, 8);
        await PadTap(JoyButton.A, 4);
        Check("the cross walks over them, and A takes one", Read(Find<Label>(main).Single(l => l.Name == "Spelled").Text).Count(c => c == '_') == TableCode.Length - 1, Find<Label>(main).Single(l => l.Name == "Spelled").Text);
        Shoot("far-letters");
        Seen("Less")!.EmitSignal(BaseButton.SignalName.Pressed);
        string spelled = other.Text.Replace("-", "");
        foreach (char letter in spelled[..^1]) Seen($"Letter{letter}")!.EmitSignal(BaseButton.SignalName.Pressed);
        Seen($"Letter{TableCode.Letters.First(c => c != spelled[^1])}")!.EmitSignal(BaseButton.SignalName.Pressed);
        Check("a wrong last letter is taken back", Seen("LetterA") != null && Page().Session == null);
        Seen($"Letter{spelled[^1]}")!.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(4);
        Check("the right one goes to the table at once", Seen("LetterA") == null && Page().Session is { Stage: Phase.Knocking });
        await Tap(Key.Escape);
        await Soon(() => Seen("OpenMatch") is { Disabled: false });
        Input.ParseInputEvent(new InputEventMouseMotion { Position = new Vector2(400, 300), GlobalPosition = new Vector2(400, 300), Relative = new Vector2(30, 0) });
        await Frames(4);

        // My own.
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Copy") != null);
        Session host = Page().Session!;
        string code = host.Code!.Text;
        Check("a code stands at the table, and who may join", Seen("Copy")!.Text.Contains(code) && Seen("Who")!.Text == "EVERYBODY NEAR ME" && host.Near && Fits() && Inside());
        Shoot("far-table");
        await Hit("Copy");
        Check("one press copies it", Seen("Copy")!.Text == "COPIED" && (DisplayServer.ClipboardGet() == code || DisplayServer.GetName() == "headless"));
        Check("and it stands there again", await Soon(() => Seen("Copy")!.Text.Contains(code), 4));
        await Hit("Who");
        Check("one press, and only who has the code comes in", !host.Near && !FarDoor.Near && Seen("Who")!.Text == "ONLY WITH THE CODE" && Fits() && Inside());
        Shoot("far-closed");
        Seen("Who")!.GrabFocus();
        await Tap(Key.Enter);
        Check("Enter on the same key opens it again", await Soon(() => host.Near && FarDoor.Near, 2));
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
        Check("in Arabic the code reads from left to right", Seen("Copy")!.Text.Contains(code) && Seen("Copy")!.TextDirection == Control.TextDirection.Ltr && Fits() && Inside(), Seen("Copy")!.Text);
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
        Check("no way found says what helps", Says("No way to this table. Let another friend open it, or use a VPN") && Fits());
        Shoot("far-noway");
        await Hit("OpenMatch");
        await Soon(() => Page().Session is { Stage: Phase.Table, IsHost: true } && Seen("Who") != null);
        Check("the next table has another code and the same choice", Page().Session!.Code!.Text != code && !Page().Session!.Near);
        Check("what happened on the way is written down, without a code", Godot.FileAccess.GetFileAsString("user://together.txt") is { Length: > 50 } notes && !notes.Contains(code) && !System.Text.RegularExpressions.Regex.IsMatch(notes, @"\d+\.\d+\.\d+\.\d+:"), Godot.FileAccess.GetFileAsString("user://together.txt")); // no text
        await Tap(Key.Escape);
        await Frames(6);
        FarDoor.Near = true;
    }
}
