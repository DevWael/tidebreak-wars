using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=commanders: an enemy who speaks, with a voice, without one, and not at all.
public partial class SelfTest
{
    private async Task CheckCommanders()
    {
        // The voices in the game: whoever has one has it for every line, and it is as long as somebody needs to read the card.
        foreach (var lines in Commander.All.Select(c => (c.Country, Files: Commander.Lines.Where(l => l.Country == c.Country).Select(l => (l.File, Voice: CommanderVoice.Find(l.File))).ToArray())))
        {
            int spoken = lines.Files.Count(f => f.Voice != null);
            Check($"{lines.Country}: a voice for every line, or for none", spoken == 0 || spoken == lines.Files.Length, string.Join(" ", lines.Files.Where(f => f.Voice == null).Select(f => f.File)));
            Check($"{lines.Country}: each is 1.5 to 8 seconds long and does not repeat", lines.Files.All(f => f.Voice == null || f.Voice.GetLength() is > 1.5 and < 8 && f.Voice is AudioStreamOggVorbis { Loop: false }));
        }
        string[] strays = [.. ResourceLoader.ListDirectory("res://sounds").Where(f => f.StartsWith("e_") && f.EndsWith(".ogg")).Select(f => f[..^4]).Except(Commander.Lines.Select(l => l.File))];
        Check("no voice has a name that no line has", strays.Length == 0, string.Join(" ", strays));

        // One line has a voice, all others are only written. The file is one of the announcer's, taken in without an import, as if it had just been put there.
        const string voices = "user://voices/";
        DirAccess.MakeDirRecursiveAbsolute(voices);
        using (var file = Godot.FileAccess.Open(voices + "e_usa_greeting0.ogg", Godot.FileAccess.ModeFlags.Write)) file.StoreBuffer(Godot.FileAccess.GetFileAsBytes("res://sounds/a_welcome.ogg"));
        using (var broken = Godot.FileAccess.Open(voices + "e_usa_free1.ogg", Godot.FileAccess.ModeFlags.Write)) broken.StoreString("this is no sound");
        Check("a file that Godot has taken in is found by its name, and one that is missing is no error", CommanderVoice.Find("a_welcome") != null && CommanderVoice.Find("e_usa_nothing0") == null);
        CommanderVoice.Folder = voices;

        await PressRule("Vents only");
        await Press("Easy");
        MatchChoice.SetCountry("russia");
        MatchChoice.SetEnemy("usa");
        await Press("START");
        await Frames(2);
        Check("the loading screen names the commander", Find<Label>(main).Any(l => l.Text.Contains("Tarbrook", StringComparison.OrdinalIgnoreCase)) && Find<Label>(main).Any(l => l.Text == Commander.Of("usa")!.Plays));
        Shoot("commander-loading");
        await Until(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused), 900);
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        HideWorld(battle);
        CommanderCard card = main.Hud!.Part<CommanderCard>();
        bool tooEarly = false;
        await Until(() => { tooEarly |= battle.Spoken != null && battle.Sounds.Voices.IsAnnouncing; return battle.Spoken != null; }, 4000);
        await Frames(2);
        Check("the commander greets, with a voice, after the announcer", battle.Spoken is { Line.On: Occasion.Greeting, Commander.Name: "Loretta Tarbrook" } && battle.Commanders.Speaks == "e_usa_greeting0" && !tooEarly && battle.Now.Tick >= 9 * Tide.TicksPerSecond, $"{battle.Spoken} {battle.Commanders.Speaks} at {battle.Now.Tick}");
        await Until(() => battle.Seconds > (battle.Spoken?.From ?? 0) + 0.5, 60);
        Check("and the card is on the screen", card.Box is { } box && GetViewport().GetVisibleRect().Encloses(box));
        Shoot("commander");
        int orders = battle.OrdersGiven;
        await Tap(Key.Q);
        await Click(card.Box!.Value.GetCenter(), MouseButton.Left);
        await Frames(2);
        Check("a click takes the card away and does nothing else", battle.Spoken == null && card.Box == null && battle.OrdersGiven == orders && battle.Selected.Count > 0);
        await Until(() => battle.Commanders.Speaks == "", 120);
        Check("and the voice stops", battle.Commanders.Speaks == "");

        Say("usa", Occasion.Free, 0);
        await Frames(2);
        Check("a line without a file is only written", battle.Spoken != null && card.Box != null && battle.Commanders.Speaks == "");
        int errors = _errors.Seen.Length;
        Say("usa", Occasion.Free, 1);
        await Frames(2);
        Check("a broken file is only written too", battle.Spoken != null && battle.Commanders.Speaks == "");
        _errors.Forget(errors); // the engine complains about the broken file, and it should

        Say("usa", Occasion.Greeting, 0);
        await Frames(2);
        await Tap(Key.Escape);
        double until = battle.Spoken!.Until - battle.Seconds;
        await Frames(20);
        Check("in a pause he waits with his words", battle.Paused && Math.Abs(battle.Spoken!.Until - battle.Seconds - until) < 0.01);
        await Tap(Key.Escape);
        await Frames(2);
        Check("and goes on afterwards", !battle.Paused && battle.Spoken != null && card.Box != null);
        Settings.SetCommanderTalk(CommanderTalk.Text);
        Say("usa", Occasion.Greeting, 0);
        await Until(() => battle.Commanders.Speaks == "", 120);
        Check("text only: the card comes without the voice", battle.Spoken != null && battle.Commanders.Speaks == "");
        Settings.SetCommanderTalk(CommanderTalk.Off);
        await Frames(3);
        Check("off: the card is gone at once", battle.Spoken == null && card.Box == null);
        Settings.SetCommanderTalk(CommanderTalk.Voice);

        // The longest words of every commander, at each size of the letters, beside everything else that can be on the screen.
        await Tap(Key.Q);
        await Tap(Key.Key1, ctrl: true);
        for (int n = 0; n < 4; n++) battle.Alerts.Add(n % 2 == 0 ? AlertKind.BuildingLost : AlertKind.Lost, new Vector3(100 + 120 * n, 0, 100), type: n);
        foreach (int size in (int[])[0, 2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(3);
            foreach (Commander commander in Commander.All)
            {
                Line longest = Commander.Lines.Where(l => l.Country == commander.Country).MaxBy(l => l.Text.Length)!;
                battle.Speak(new Said(1, longest));
                await Frames(2);
                Rect2? at = card.Box;
                await Until(() => (at = card.Box) is { } b && b.Position.X >= 15.9f, 60); // it has slid in
                HudPart[] others = [main.Hud!.Part<SelectionPanel>(), main.Hud!.Part<GroupBar>(), main.Hud!.Part<AlertList>(), main.Hud!.Part<Minimap>(), main.Hud!.Part<TideClock>(), main.Hud!.Part<PowerPanel>(), main.Hud!.Part<ScorePanel>()];
                string[] touched = at is { } place ? [.. others.Where(o => o.Touches(place)).Select(o => o.GetType().Name)] : ["no card"];
                bool inside = at is { } b2 && GetViewport().GetVisibleRect().Encloses(b2);
                if (touched.Length > 0 || !inside || commander == Commander.All[^1]) Check($"the words of {(touched.Length == 0 && inside ? "all commanders" : commander.Name)} cover no other panel, size {size}", touched.Length == 0 && inside, string.Join(", ", touched));
            }
            Shoot($"commander-size-{size}");
        }
        Video.Set(Setting.InterfaceSize, 2);
        battle.DropSpeech();

        battle.SkipTo(int.MaxValue);
        await Until(() => main.HasScreen, 600);
        await Until(() => false, 70);
        bool won = battle.Now.Winner == Battle.Player;
        Check("after the end the commander has the last word on the result", battle.LastWord is { } last && last.Line.On == (won ? Occasion.Defeat : Occasion.Victory) && Find<LastWordCard>(main).Any() && battle.Said.Said[^1] == last.Line.File, $"{battle.LastWord}");
        Shoot("commander-result");
        CommanderVoice.Folder = "res://sounds/";

        // With bases, when the command structure is lost: its card, much news and the unit card at the same time, in the largest letters.
        battle = main.StartMatch(MatchSetup.Bases(Seed).With("russia", "usa"));
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        int hall = Enumerable.Range(0, world.Count).First(i => world.Player[i] == Battle.Player && world.TypeOf(i).Role == Role.Command), home = world.Map.Home(0, Mover.Land);
        world.Add(world.Types.Find("drill-hall"), 0, home + 22);
        world.Add(world.Types.Find("bulwark"), 0, home - 16);
        world.Health[hall] = 1;
        world.Add(world.Types.Find("halberd"), 1, home + 16);
        await Until(() => battle.Base!.LacksCommand, 900);
        for (int n = 0; n < 4; n++) battle.Alerts.Add(AlertKind.Lost, new Vector3(100 + 120 * n, 0, 100), type: n);
        await Tap(Key.Q);
        card = main.Hud!.Part<CommanderCard>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(3);
            Say("usa", Occasion.Greeting, 0);
            await Until(() => battle.Spoken is { } now && battle.Seconds > now.From + 0.4, 60);
            Guide guide = main.Hud!.Part<Guide>();
            HudPart[] others = [guide, main.Hud!.Part<ResourcePanel>(), main.Hud!.Part<AlertList>(), main.Hud!.Part<SelectionPanel>(), main.Hud!.Part<BuildMenu>(), main.Hud!.Part<Minimap>()];
            Check($"the card leaves the button for a new command structure free, size {size}", guide.Rebuild != null && card.Box is { } free && !others.Any(o => o.Touches(free)), $"{guide.Rebuild} {card.Box} {string.Join(", ", others.Where(o => card.Box is { } b && o.Touches(b)).Select(o => o.GetType().Name))}");
            Shoot($"commander-rebuild-{size}");
        }
        Video.Set(Setting.InterfaceSize, 2);

        void Say(string country, Occasion on, int number) => battle.Speak(new Said(1, Commander.Lines.First(l => l.Country == country && l.On == on && l.Number == number)));
    }
}
