using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=narrator: each country has its own narrator, he answers, he gives way, and a loaded match does not repeat him.
public partial class SelfTest
{
    private async Task CheckNarrator()
    {
        string[] later = ["enemy_out", "ally_out", "place_taken", "place_lost", "wave_coming", "great_wave", "goal_reached"]; // nobody has recorded them yet, so nothing is said, or what stands in for them in the same voice: tools/sounds/Narrator-Voice-Prompt-2.md, -3.md and -4.md
        foreach (Country country in Country.All)
        {
            (string Name, string[] Files)[] lines = [.. Narrator.All.Select(a => (a.Name, Voices.FilesFor(country.Id, a)))];
            string[] strange = [.. lines.Where(l => !(later.Contains(l.Name) && (l.Files.Length == 0 || l.Files.All(f => f.StartsWith($"a_{country.Id}_{Narrator.Of(l.Name).Else}")))) && (l.Files.Length != Narrator.Of(l.Name).Count || l.Files.Any(f => !f.StartsWith($"a_{country.Id}_{(l.Name == "vehicles" ? "arrived" : l.Name)}")))).Select(l => l.Name)];
            Check($"{country.Id}: every line has the voice of the country", strange.Length == 0, string.Join(" ", strange));
            string[] odd = [.. lines.SelectMany(l => l.Files).Where(f => Sounds.Load(f) is not AudioStreamOggVorbis { Loop: false } sound || sound.GetLength() is < 0.2 or > 5.5)];
            Check($"{country.Id}: they are short and do not repeat", odd.Length == 0, string.Join(" ", odd));
        }
        string Fallback(string name) => string.Join(' ', Voices.FilesFor("atlantis", Narrator.Of(name)));
        Check("without a file of the country the old voice speaks", Fallback("welcome") == "a_welcome" && Fallback("vent_lost") == "a_vent_lost0 a_vent_lost1 a_vent_lost2" && Fallback("vehicles") == "a_arrived1" && Voices.FilesFor("", Narrator.Of("flood")) is ["a_flood"]);
        Check("where it has no such line it says what comes nearest, or nothing", Fallback("command_lost") == "a_building_lost" && Fallback("base_attacked") == "a_attacked0 a_attacked1 a_attacked2" && Fallback("bad_place") == "");

        SampleSaves.Use(0);
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("germany", "russia"));
        await Frames(4);
        HideWorld(battle);
        Voices voices = battle.Sounds.Voices;
        bool both = false;
        async Task Watch(Func<bool> ready, int frames) => await Until(() => { both |= voices.IsSpeaking && battle.Commanders.Speaks != "" && !battle.Paused; return ready(); }, frames);
        string Heard() => string.Join(' ', voices.Said.Select(s => s.File));
        await Watch(() => voices.Said.Count > 1 && !voices.IsAnnouncing, 1500);
        Check("the narrator of Germany greets", Heard().StartsWith("a_germany_welcome0 a_germany_start_"), Heard());

        // Answers to clicks.
        World world = battle.Match.World;
        BaseView own = battle.Base!;
        int locked = Enumerable.Range(0, world.Types.Count).First(t => own.Lack[t] == Lack.NeedsBuilding || own.Lack[t] == Lack.NoMaker && world.Types[t].MadeBy.Length > 0 && battle.Match.IsFor(Battle.Player, t));
        int said = voices.Said.Count;
        for (int n = 0; n < 8; n++) { battle.Build(locked); await Frames(2); }
        await Watch(() => voices.Said.Count > said && !voices.IsSpeaking, 400);
        Check("clicking again and again on what cannot be built gets one answer", voices.Said.Count(s => s.Name == "needs_building") == 1, Heard());
        // While the enemy commander greets, answers to clicks are dropped, and he may do so just now.
        await Watch(() => voices.Narrator.Memory.Clock - voices.Narrator.Memory.Answered > Narrator.BetweenAnswers && battle.Commanders.Speaks == "", 1500);
        battle.Freeze();
        await Frames(2);
        Check("the pause is told at once", voices.Said[^1].File == "a_germany_paused0", Heard());
        battle.Freeze();
        await Watch(() => !voices.IsAnnouncing, 400);

        // A commander speaks. What is small is dropped, and for what is grave he stops.
        void Commander() => battle.Speak(new Said(1, TidebreakWars.Commanders.Commander.Lines.Where(l => l.Country == "russia" && CommanderVoice.Find(l.File) != null).MaxBy(l => CommanderVoice.Find(l.File)!.GetLength())!));
        Commander();
        await Frames(2);
        said = voices.Said.Count;
        voices.Announce("captured");
        voices.Announce("hack_over");
        ulong enough = Time.GetTicksMsec() + 1500; // on a busy computer forty frames can last longer than his words
        await Watch(() => Time.GetTicksMsec() > enough, 40);
        Check("news do not disturb a commander", battle.Commanders.Speaks != "" && voices.Said.Count == said, Heard());
        voices.Announce("hacked");
        await Watch(() => voices.Said.Count > said, 200);
        Check("for grave news he stops, and his words stay on the card", voices.Said[^1].Name == "hacked" && battle.Commanders.Speaks == "" && battle.Spoken != null, Heard());
        await Watch(() => !voices.IsAnnouncing, 400);
        Check("the two never spoke at the same time", !both);
        battle.DropSpeech();

        // How much he says.
        Settings.SetAnnouncerSaysAll(false);
        await Frames(2);
        said = voices.Said.Count;
        voices.Announce("bridge_down");
        await Watch(() => false, 20);
        bool quiet = voices.Said.Count == said;
        voices.Announce("strike_stopped");
        await Watch(() => voices.Said.Count > said, 60);
        var kept = new ConfigFile();
        kept.Load("user://settings.cfg");
        Check("few: only what is grave, and the choice is saved", quiet && voices.Said[^1].Name == "strike_stopped" && kept.GetValue("sound", "announcer_words").AsString() == "Few", Heard());
        Settings.SetAnnouncerSaysAll(true);
        Settings.Switch(1, false);
        await Watch(() => !voices.IsAnnouncing, 400);
        said = voices.Said.Count;
        voices.Announce("strike");
        await Watch(() => false, 20);
        Check("switched off he says nothing", voices.Said.Count == said, Heard());
        Settings.Switch(1, true);

        // An ally and an enemy are out: a voice when there is one, and otherwise the sound alone.
        Check("nobody has to have recorded a line", later.All(l => voices.HasVoice(l) == Voices.FilesFor("germany", Narrator.Of(l)).Length > 0));

        // A save in the middle.
        voices.Announce("vent_found");
        await Watch(() => battle.Now.Tick > 220, 1500);
        double clock = voices.Narrator.Memory.Clock;
        int told = voices.Narrator.Memory.Last.Count;
        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() is { Trouble: TidebreakWars.Saves.SaveTrouble.None }, 300);
        await Tap(Key.F9);
        await Until(() => main.GetChildren().OfType<Battle>().Any(b => b != battle && !b.IsQueuedForDeletion() && !b.Paused), 1500);
        battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        voices = battle.Sounds.Voices;
        await Frames(4);
        HideWorld(battle);
        NarratorMemory memory = voices.Narrator.Memory;
        Check("a loaded match has the same narrator, and he knows what he has said", voices.Country == "germany" && memory.Clock >= clock && memory.Last.Count >= told && memory.Last.ContainsKey("welcome"), $"{voices.Country} {memory.Clock:F1} {clock:F1} {memory.Last.Count} {told}");
        voices.Announce("hacked"); // told a moment before the save
        if (battle.Frozen) battle.Freeze();
        int tick = battle.Now.Tick;
        await Until(() => battle.Now.Tick > tick + 60, 600);
        Check("he does not repeat himself after loading", voices.Said.All(s => s.Name is not ("welcome" or "start_search" or "start_vents" or "hacked" or "vent_found")), string.Join(' ', voices.Said.Select(s => s.Name)));
    }
}
