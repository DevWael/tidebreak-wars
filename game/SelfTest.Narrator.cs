using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=narrator: each country has its own narrator, he answers, he gives way, and a loaded match does not repeat him.
public partial class SelfTest
{
    private async Task CheckNarrator()
    {
        foreach (Country country in Country.All)
        {
            (string Name, string[] Files)[] lines = [.. Narrator.All.Select(a => (a.Name, Voices.FilesFor(country.Id, a)))];
            string[] strange = [.. lines.SelectMany(l => l.Files).Where(f => !f.StartsWith($"a_{country.Id}_"))];
            Check($"{country.Id}: every line has the voice of the country", strange.Length == 0, string.Join(" ", strange));
            // Some lines are not recorded yet: tools/sounds/voices/later/missing.md. Then he is silent, but he must not lose more of them unseen.
            string[] silent = [.. lines.Where(l => l.Files.Length == 0).Select(l => l.Name)];
            Check($"{country.Id}: he has a voice for nearly everything", silent.Length <= 7, string.Join(" ", silent));
            string[] odd = [.. lines.SelectMany(l => l.Files).Where(f => Sounds.Load(f) is not AudioStreamOggVorbis { Loop: false } sound || sound.GetLength() is < 0.2 or > 5.5)];
            Check($"{country.Id}: they are short and do not repeat", odd.Length == 0, string.Join(" ", odd));
            double[] heard = [.. lines.SelectMany(l => l.Files).Select(f => Sounds.Load(f).GetLength())];
            Check($"{country.Id}: they take less than two seconds on average", heard.Average() < 2, $"{heard.Average():F2} s, the longest {heard.Max():F1} s");
        }
        Check("a country without a voice is silent", Voices.FilesFor("atlantis", Narrator.Of("welcome")).Length == 0);

        SampleSaves.Use(0);
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("germany", "russia"));
        await Frames(4);
        HideWorld(battle);
        Voices voices = battle.Sounds.Voices;
        bool both = false;
        async Task Watch(Func<bool> ready, int frames) => await Until(() => { both |= voices.IsSpeaking && battle.Commanders.Speaks != "" && !battle.Paused; return ready(); }, frames);
        string Heard() => string.Join(' ', voices.Said.Select(s => s.File));
        await Watch(() => voices.Said.Count > 0 && !voices.IsAnnouncing, 1500);
        Check("the narrator of Germany greets, with two words", Heard() == "a_germany_welcome0" && Sounds.Load("a_germany_welcome0").GetLength() < 2.5, Heard());

        // Answers to clicks.
        World world = battle.Match.World;
        BaseView own = battle.Base!;
        int locked = Enumerable.Range(0, world.Types.Count).First(t => own.Lack[t] == Lack.NeedsBuilding || own.Lack[t] == Lack.NoMaker && world.Types[t].MadeBy.Length > 0 && battle.Match.IsFor(Battle.Player, t));
        int said = voices.Said.Count;
        var written = new List<string>();
        battle.Announced += (text, _) => written.Add(text);
        for (int n = 0; n < 8; n++) { battle.Build(locked); await Frames(2); }
        await Watch(() => false, 20);
        Check("why something cannot be built is written and not said", voices.Said.Count == said && written.Count == 8 && written[0] == own.Why(locked), $"{Heard()} / {string.Join("; ", written.Distinct())}");
        // While the enemy commander greets, answers to clicks are dropped, and he may do so just now.
        await Watch(() => voices.Narrator.Memory.Clock - voices.Narrator.Memory.Answered > Narrator.BetweenAnswers && battle.Commanders.Speaks == "", 1500);
        voices.Announce("repair_start");
        await Frames(2);
        Check("an answer to a click comes at once", voices.Said[^1].File == "a_germany_repair_start0", Heard());
        await Watch(() => !voices.IsAnnouncing, 400);
        written.Clear();
        said = voices.Said.Count;
        battle.Freeze();
        await Frames(4);
        battle.Freeze();
        await Frames(4);
        Check("a pause is seen, and nobody says or writes it", voices.Said.Count == said && written.Count == 0, $"{Heard()} / {string.Join("; ", written)}");

        // Units: one answer in ten seconds, and never into the words of somebody else. That is asked with real time.
        await Watch(() => !voices.IsAnnouncing && battle.Commanders.Speaks == "", 1500);
        UnitType tank = world.Types[world.Types.Find("halberd")];
        voices.Follow(Voices.BetweenCrews); // whoever has just spoken had his time
        int crews = voices.CrewLines;
        for (int n = 0; n < 30; n++) { voices.Answer(tank, n % 2 == 0 ? "select" : "move"); voices.Follow(0.3); }
        Check("thirty clicks in nine seconds get one answer of a unit", voices.CrewLines == crews + 1, $"{voices.CrewLines - crews}");
        voices.Follow(1.5);
        voices.Answer(tank, "attack");
        Check("after ten seconds the next one", voices.CrewLines == crews + 2 && voices.CrewSpeaks, $"{voices.CrewLines - crews}");
        voices.Announce("our_strike_stopped");
        await Watch(() => voices.IsSpeaking, 60);
        Check("a unit stops for the announcer", voices.IsSpeaking && !voices.CrewSpeaks, Heard());
        crews = voices.CrewLines;
        bool over = false;
        await Watch(() => { if (voices.IsAnnouncing) voices.Answer(tank, "select"); over |= voices.IsSpeaking && voices.CrewSpeaks; return !voices.IsAnnouncing; }, 400);
        Check("and says nothing over him", !over && voices.CrewLines == crews, $"{voices.CrewLines - crews}");

        // A commander speaks. What is small is dropped, and for what is grave he stops.
        void Commander() => battle.Speak(new Said(1, TidebreakWars.Commanders.Commander.Lines.Where(l => l.Country == "russia" && CommanderVoice.Find(l.File) != null).MaxBy(l => CommanderVoice.Find(l.File)!.GetLength())!));
        Commander();
        await Frames(2);
        said = voices.Said.Count;
        voices.Announce("captured");
        voices.Announce("vent_taken");
        voices.Follow(Voices.BetweenCrews);
        voices.Answer(tank, "select");
        // Two seconds of the match, but no more than one and a half on the clock: his voice goes by the clock and his card by the match. A slow computer must not outlast the one, nor a quick one the other.
        ulong enough = Time.GetTicksMsec() + 1500;
        for (int n = 0; n < 40 && Time.GetTicksMsec() < enough; n++) { await Frames(1); both |= voices.IsSpeaking && battle.Commanders.Speaks != "" && !battle.Paused; }
        Check("news and units do not disturb a commander", battle.Commanders.Speaks != "" && voices.Said.Count == said && !voices.CrewSpeaks, $"{battle.Commanders.Speaks}|{voices.Said.Count - said}|{voices.CrewSpeaks}|{Heard()}");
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

        // The tide has one voice and no text: the siren, his words, and the clock at the top.
        await Watch(() => !voices.IsAnnouncing && battle.Commanders.Speaks == "", 1500);
        written.Clear();
        battle.SkipTo(battle.Now.Tick + battle.Tides.TicksToNextPhase(battle.Now.Tick) - 11 * Tide.TicksPerSecond);
        await Watch(() => voices.Said.Any(s => s.Name == "flood_soon"), 1500);
        int turn = battle.Now.Tick + battle.Tides.TicksToNextPhase(battle.Now.Tick);
        await Watch(() => battle.Now.Tick > turn + 20, 1500);
        Check("the sea is told by the voice alone, without a text", voices.Said.Count(s => s.Name == "flood_soon") == 1 && !written.Any(w => w.Contains("sea", StringComparison.OrdinalIgnoreCase) || w.Contains("water")), $"{Heard()} / {string.Join("; ", written)}");

        // A save in the middle.
        int hacked = voices.Said.Count(s => s.Name == "hacked");
        await Watch(() => { voices.Announce("hacked"); return voices.Said.Count(s => s.Name == "hacked") > hacked; }, 2000); // he says it again after a pause of 30 s
        await Watch(() => !voices.IsAnnouncing, 400);
        voices.Announce("hq_danger");
        await Watch(() => battle.Now.Tick > 220, 1500);
        double clock = voices.Narrator.Memory.Clock;
        int told = voices.Narrator.Memory.Last.Count;
        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() is { Trouble: TidebreakWars.Saves.SaveTrouble.None }, 300);
        await Tap(Key.F9);
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => b != battle && !b.IsQueuedForDeletion() && !b.Paused));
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
        Check("he does not repeat himself after loading", voices.Said.All(s => s.Name is not ("welcome" or "hacked" or "hq_danger")), string.Join(' ', voices.Said.Select(s => s.Name)));
    }
}
