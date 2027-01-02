using System.Reflection;
using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The self-test reads every page in every language that has a table: nothing is missing, and every text fits its place.</summary>
public partial class SelfTest
{
    private static readonly string[] Pages = ["home", "home-rivals", "rivals", "loading-rival", "loading-rivals", "missions", "missions-won", "home-continue", "home-daily", "daily", "start", "start-eight", "opponent", "rules", "help", "keys", "orders", "match-keys", "fixed", "credits", "record", "record-empty", "record-delete", "medals", "medals-empty", "medals-all",
        "saves", "saves-other", "saves-damaged", "saves-delete", "saves-empty", "replays", "replays-other", "replays-delete", "replays-empty", "graphics", "video", "sound", "gameplay", "view", "controls", "language", "loading", "loading-teams", "loading-eight"];

    private async Task CheckLanguages(int quarter)
    {
        main.ShowHome();
        await Frames(2);
        // Under LANG=tr_TR.UTF-8 or de_DE.UTF-8 one sees it: the settings of the computer have no say in what the game writes.
        Check("numbers and capitals do not follow the computer", "missions".ToUpper() == "MISSIONS" && $"{1234.5:N1}" == "1,234.5" && System.Globalization.CultureInfo.DefaultThreadCurrentCulture?.Name == "", $"{"missions".ToUpper()} {1234.5:N1}");
        Check("the game speaks English at first", Language.IsEnglish && FindButton(main, "PLAY") != null);
        // Somebody who reads no English finds the globe and his own language behind it.
        await Click(Find<Button>(main).Single(b => b.Name == "LanguageKey").GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the first screen leads to the languages", Find<Button>(main).Any(b => b.Name == "Texts-ar" && b.Text == "العربية" && b.IsVisibleInTree()));
        await Click(Find<Button>(main).First(b => b.Name == "Texts-ar").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        var kept = new ConfigFile();
        kept.Load("user://settings.cfg");
        Button play = Find<Button>(main).First(b => b.Text == T("PLAY").Caps());
        Check("one click changes the language, and it is saved", Language.Now.Id == "ar" && kept.GetValue("language", "texts").AsString() == "ar" && play.Text != "PLAY");
        Check("the menu stands at the right", Find<HomeWay>(main).First().Text != "MISSIONS" && Find<HomeWay>(main).All(w => w.GetGlobalRect().GetCenter().X > GetViewport().GetVisibleRect().Size.X / 2));
        CheckForms();
        await CheckBothSettings();
        Daily.Pretended = new DateOnly(2027, 1, 2); // four flags and two rules. The test must not depend on the day on which it runs
        string[]? only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--tongues="))?[10..].Split(','); // while one works on them: --tongues=ru,ko
        foreach (Language.Tongue tongue in Language.All.Where(t => t.Id != "en" && Language.HasTexts(t)).Where((_, n) => n % 4 == quarter).Where(t => only == null || only.Contains(t.Id)))
        {
            Settings.SetLanguage(tongue);
            Language.Watches = true;
            Texts.Missing.Clear(); Language.Around.Clear(); Language.Cut.Clear();
            Video.Set(Setting.Hdr, 1, save: false); // the line with its longest text: "Not on this screen"
            foreach (int size in (int[])[2, 4])
            {
                Video.Set(Setting.InterfaceSize, size);
                foreach (string page in Pages)
                {
                    string[] before = [.. Language.Around];
                    main.Preview(page);
                    await Frames(3);
                    Look.Written.Clear();
                    await Frames(1);
                    string[] wrong = [.. Outside().Distinct().Take(12)];
                    Check($"{tongue.English}: every text fits on the page {page}{(size == 4 ? " with the largest letters" : "")}", wrong.Length == 0 && Fits(), "\n     " + string.Join("\n     ", wrong));
                    // The names of keys have a mark in front in these languages, so nobody may compare them with English words.
                    if (page == "keys") Check($"{tongue.English}: the arrow keys are called arrows, not Left", Find<Control>(main).FirstOrDefault(c => c.Name == $"KeyOf{Act.ScrollLeft}") is { } arrows && Find<Label>(arrows).Any(l => l.Text == T("Arrow keys") || l.Text == T("Arrows")));
                    if (page == "daily" && tongue.RightToLeft) Check($"{tongue.English}: the arrow to the month before points outwards, to the right", Find<Button>(main).Single(b => b.Name == "Before").Icon == Icons.Get("right", 48));
                    if (page == "credits") Language.Around.IntersectWith(before); // names of works, people and licences
                    Shoot($"{tongue.Id}-{page}{(size == 4 ? "-large" : "")}");
                }
            }
            Video.Set(Setting.Hdr, 0, save: false);
            Video.Set(Setting.InterfaceSize, 2);
            await CheckLanguageInBattle(tongue);
            await CheckLanguageOfHarbourAndBoons(tongue);
            await CheckLanguageOfMissions(tongue);
            await CheckLanguageOfMouse(tongue);
            await CheckLanguageOfPad(tongue);
            await CheckLanguageOfMaps(tongue);
            await CheckLanguageOfFilm(tongue);
            await CheckLanguageOfCommanders(tongue);
            await CheckLanguageOfCoast(tongue);
            await CheckLanguageOfTogether(tongue);
            await CheckLanguageOfSharp(tongue);
            await CheckLanguageOfOwn(tongue);
            await CheckLanguageOfShared(tongue);
            await CheckLanguageOfPairs(tongue);
            await CheckLanguageOfWarTogether(tongue);
            HashSet<string> names = [.. KeyNamesOf()]; // once for a language: the system is slow to tell the names of the keys
            // A card asks for the words of its parts, and some come to it already in the language.
            Told("has every text that was asked for", Texts.Missing.Except(Language.Table.Values.SelectMany(e => e.Text is { } text ? [text] : e.Forms!.Values.ToArray())));
            Told("has a text for everything that was shown", Language.Around.Where(text => IsWord(text, names)).Where(IsStrange).Except(Language.All.SelectMany(t => (string[])[t.Name, t.English]))); // a language keeps its own name
            Told("cuts no text", Language.Cut);
            Told("has a sign in its fonts for every letter", new[] { Look.Letters, Look.Strong, Look.Title }.SelectMany(font => Language.Table.Values.SelectMany(e => e.Text is { } text ? [text] : e.Forms!.Values.ToArray()).SelectMany(t => t).Distinct()
                .Where(c => c > ' ' && !char.IsControl(c) && c is not (>= '\u200B' and <= '\u200F') && c is not (>= '\u2066' and <= '\u2069') && !Has(font, c)).Select(c => $"{c}")).Distinct());
            static bool Has(Font font, char c) => font.HasChar(c) || font.Fallbacks.Any(f => f.HasChar(c));
            void Told(string what, IEnumerable<string> texts) => Check($"{tongue.English} {what}", !texts.Any(), "\n     " + string.Join("\n     ", texts.Take(40)));
        }
        Language.Watches = false;
        Daily.Pretended = null;
        Settings.SetLanguage(Language.All[0]);
        main.ShowHome();
        await Frames(2);
        Check("and back to English", FindButton(main, "MISSIONS") is HomeWay english && english.GetGlobalRect().GetCenter().X < GetViewport().GetVisibleRect().Size.X / 2);
    }

    /// <summary>Names of works and people, keys, units and versions stay as they are.</summary>
    /// <summary>Whether a text has a word that stands nowhere in the table. In languages with Latin letters a text looks no different from an English one.</summary>
    private static bool IsStrange(string text)
    {
        if (Language.Now.RightToLeft) return true;
        if (_known.Language != Language.Now.Id) _known = (Language.Now.Id, [.. Language.Table.Values.SelectMany(e => e.Text is { } one ? [one] : e.Forms!.Values.ToArray()).Concat(Language.All.SelectMany(t => (string[])[t.Name, t.English])).Concat(Language.SaidLines).Concat(OwnNames).SelectMany(WordsOf)]);
        return WordsOf(text).Any(w => !_known.Words.Contains(w));
    }

    private static (string Language, HashSet<string> Words) _known = ("", []);

    private static IEnumerable<string> WordsOf(string text) => System.Text.RegularExpressions.Regex.Matches(text, @"[\p{IsBasicLatin}\p{IsLatin-1Supplement}\p{IsLatinExtended-A}-[\P{L}]]{3,}").Select(m => m.Value.ToLowerInvariant()); // no text

    private static bool IsWord(string text, HashSet<string> names) => text.Any(char.IsLower) && !text.Contains("http") && text != "English" && !System.Text.RegularExpressions.Regex.IsMatch(text, @"^x?\d[\d. x]*[xp]?$") && !text.EndsWith(".tidesave") && !OwnNames.Contains(text) && !text.Contains(".org") && !text.Contains("github") && !names.Contains(text);

    /// <summary>What a player calls his saves in the pictures.</summary>
    private static readonly string[] OwnNames = ["First landing", "All on one card", "Harbour taken", "Second try", "Before the landing at the old lighthouse", "Nour", "Sami", "Lena", "Mei", "Karim", "Alexandra", "Jo", "Hamza"];

    private static IEnumerable<string> KeyNamesOf() => Enum.GetValues<Act>().SelectMany(a => (string[])[Keys.Get(a).ToString(), Keys.Get(a, 1).ToString(), Keys.Get(a).Short, Keys.Get(a, 1).Short]);

    /// <summary>The language of the game and that of the voices: every mix of two, the click that sets it, what is heard, and the same after the settings were read again.</summary>
    private async Task CheckBothSettings()
    {
        // Nobody has to have recorded anything: a folder with one Arabic line stands in for the real one.
        const string folder = "user://voices-test/";
        DirAccess.MakeDirRecursiveAbsolute(folder + "ar");
        string[] lines = Voices.FilesFor("egypt", Commanders.Narrator.Of("vent_taken"));
        using (var file = Godot.FileAccess.Open($"{folder}ar/{lines[0]}.ogg", Godot.FileAccess.ModeFlags.Write)) file.StoreBuffer(Tone);
        Language.VoiceFolder = folder;
        Settings.SetVoiceLanguage("");
        Settings.SetLanguage(Language.Find("en")!);
        bool english = Language.Voice.Id == "en";
        Settings.SetLanguage(Language.Find("ar")!);
        Check("the voices follow the language of the game until the player chooses them himself", english && Language.Voice.Id == "ar");
        foreach (string texts in (string[])["en", "ar"])
            foreach (string voice in (string[])["en", "ar"])
            {
                main.Preview("language");
                await Frames(3);
                await Click(Find<Button>(main).First(b => b.Name == "Texts-" + texts && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
                await Frames(3);
                await Click(Find<Button>(main).First(b => b.Name == "Voice-" + voice && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
                bool sounds = Find<AudioStreamPlayer>(main).Any(p => p.Name == "VoiceSample" && p.Playing);
                bool now = Language.Now.Id == texts && Language.Voice.Id == voice && Language.VoiceFile(lines[0]) == (voice == "ar" ? $"{folder}ar/{lines[0]}.ogg" : $"res://sounds/{lines[0]}.ogg");
                Settings.Reread();
                Check($"texts {texts} with voices {voice}: at once, heard, and the same after reading the settings again", now && sounds && Language.Now.Id == texts && Language.Voice.Id == voice && Language.WritesVoices == (texts != voice), $"{Language.Now.Id} {Language.Voice.Id} {now} {sounds}");
            }
        Settings.SetVoiceLanguage("ar");
        CheckGaps(folder + "ar/");
        Settings.SetVoiceLanguage("en");
        Settings.SetLanguage(Language.Find("en")!);
        Settings.SetLanguage(Language.Find("ar")!);
        Check("after his own choice the voices never change by themselves", Language.Voice.Id == "en");
        Language.VoiceFolder = "res://sounds/";
        CheckRealVoices();
        Settings.SetVoiceLanguage("");
        DirAccess.RemoveAbsolute($"{folder}ar/{lines[0]}.ogg");
        DirAccess.RemoveAbsolute(folder + "ar");
        DirAccess.RemoveAbsolute(folder);
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>The voices that are in the game: in each language every country greets, answers and has its commander, and what somebody says is written down.</summary>
    private void CheckRealVoices()
    {
        foreach (Language.Tongue tongue in Language.All.Where(Language.HasVoices))
        {
            Settings.SetVoiceLanguage(tongue.Id);
            string[] wrong = [.. Rules.Country.All.Select(c => c.Id).SelectMany(c => (string[])[Voices.FilesFor(c, Commanders.Narrator.Of("welcome")).Length == 0 ? c + " welcome" : "", Voices.FilesFor(c, "move").Length == 0 ? c + " move" : "", .. ((string[])["greeting", "victory", "defeat"]).Select(l => CommanderVoice.Find($"e_{c}_{l}0") == null ? $"{c} {l}" : "")]).Where(w => w != "")];
            Check($"{tongue.English}: every country greets, answers and has its commander", wrong.Length == 0, string.Join(", ", wrong));
            int silent = Rules.Country.All.Sum(c => Commanders.Narrator.All.Count(a => Voices.FilesFor(c.Id, a).Length == 0));
            Check($"{tongue.English}: the announcers have nearly every line", silent <= 25, $"{silent} without a voice"); // tools/sounds/voices/later/missing.md
        }
    }

    /// <summary>What is said when a file is missing: the same speaker in the same language, or nobody.</summary>
    private void CheckGaps(string folder)
    {
        string[] there = ["v_infantry_move2", "v_hover_attack0", "v_hover_attack3", "a_egypt_vent_lost0", "a_egypt_building_lost0"];
        byte[] sound = Godot.FileAccess.GetFileAsBytes("res://sounds/v_tank_move0.ogg");
        foreach (string name in there) using (var file = Godot.FileAccess.Open($"{folder}{name}.ogg", Godot.FileAccess.ModeFlags.Write)) file.StoreBuffer(sound);
        string Crew(string crew, string action) => string.Join(" ", Voices.FilesFor(crew, action));
        Check("a missing line of a crew: another number, else its nearest action", Crew("hover", "attack") == "v_hover_attack0 v_hover_attack3" && Crew("infantry", "attack") == "v_infantry_move2" && Crew("infantry", "select") == "v_infantry_move2" && Crew("infantry", "retreat") == "v_infantry_move2" && Crew("ship", "select") == "");
        Check("a missing line of the announcer: another number, else silence", Voices.FilesFor("egypt", Commanders.Narrator.Of("vent_lost")) is ["a_egypt_vent_lost0"] && Voices.FilesFor("usa", Commanders.Narrator.Of("vent_lost")).Length == 0);
        Check("or what comes nearest", Voices.FilesFor("egypt", Commanders.Narrator.Of("command_lost")) is ["a_egypt_building_lost0"]);
        Check("a commander without a file is silent", CommanderVoice.Find("e_usa_greeting0") == null);
        foreach (string name in there) DirAccess.RemoveAbsolute($"{folder}{name}.ogg");
    }

    private void CheckForms() => Check("Arabic has its six forms, and numbers in a line keep their order",
        string.Join(' ', new[] { 0, 1, 2, 3, 10, 11, 99, 100, 102, 103, 111 }.Select(Plural.Arabic)) == "zero one two few few many many other other few many" && Language.Begin("Shift + ا")[0] == '\u200F');

    /// <summary>What runs out of its place in what is on the screen: labels, buttons, and what was drawn since the list was emptied.</summary>
    private IEnumerable<string> Outside()
    {
        Rect2 screen = GetViewport().GetVisibleRect().Grow(1);
        foreach (Label label in Find<Label>(main).Where(l => l.IsVisibleInTree() && l.Text != "" && l.GetParent() is not CanvasLayer))
        {
            Rect2 box = label.GetGlobalRect();
            float wide = label.AutowrapMode == TextServer.AutowrapMode.Off ? label.Text.Split('\n').Max(line => label.GetThemeFont("font").GetStringSize(line, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X) : 0;
            // With the largest letters a line may end in dots where it was made to, when most of it is read.
            if (label.TextOverrunBehavior == TextServer.OverrunBehavior.TrimEllipsis && Video.Get(Setting.InterfaceSize) == 4 && wide * 0.75f < box.Size.X) continue;
            if (wide > box.Size.X + 2) yield return $"'{label.Text}' needs {wide:F0} and has {box.Size.X:F0}";
            else if (label.GetVisibleLineCount() < label.GetLineCount()) yield return $"'{label.Text}' has room for {label.GetVisibleLineCount()} of {label.GetLineCount()} lines";
            for (Node? node = label.GetParent(); node is Control room; node = node.GetParent())
            {
                if (room is ScrollContainer) break;
                if (room is PanelContainer or BaseButton && !room.GetGlobalRect().Grow(2).Encloses(box)) { yield return $"'{label.Text}' leaves its {room.GetType().Name}"; break; }
            }
        }
        foreach (Button button in Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Text != ""))
        {
            float wide = button.GetThemeFont("font").GetStringSize(button.Text, HorizontalAlignment.Left, -1, button.GetThemeFontSize("font_size")).X;
            if (wide > button.Size.X - 6) yield return $"the button '{button.Text}' needs {wide:F0} and has {button.Size.X:F0}";
        }
        foreach ((CanvasItem on, string text, Rect2 box) in Look.Written.ToArray())
        {
            if (!IsInstanceValid(on) || on is not Control control || !control.IsVisibleInTree() || OnTheLand(on)) continue;
            Rect2 room = on is HudPart part ? part.AreaAt(box.GetCenter()) ?? screen : new Rect2(Vector2.Zero, control.Size);
            if (box.Position.X < room.Position.X - 2 || box.End.X > room.End.X + 2) yield return $"'{text}' of {on.GetType().Name} from {box.Position.X:F0} to {box.End.X:F0} is not between {room.Position.X:F0} and {room.End.X:F0}";
        }
        // Two texts over each other.
        foreach (var lines in Look.Written.Where(w => IsInstanceValid(w.On) && !OnTheLand(w.On) && w.On is Control { } c && c.IsVisibleInTree()).Distinct().GroupBy(w => w.On))
        {
            var all = lines.ToArray();
            for (int a = 0; a < all.Length; a++)
                for (int b = a + 1; b < all.Length; b++)
                    if (all[a].Text != all[b].Text && all[a].Box.Grow(-2).Intersects(all[b].Box.Grow(-2))) yield return $"'{all[a].Text}' and '{all[b].Text}' of {lines.Key.GetType().Name} lie over each other";
        }
    }

    /// <summary>What stands beside units and places moves with the view, over the edge of the screen too.</summary>
    private static bool OnTheLand(CanvasItem on) => on is UnitBars or GoalMarks or VentLabels or OrderLines or PlacementView or PlacementWords or PlaceLabels;

    /// <summary>A match with bases: every page of the build menu, units and buildings selected, the tooltips, and keys on an Arabic keyboard.</summary>
    private async Task CheckLanguageInBattle(Language.Tongue tongue)
    {
        MatchSetup setup = MatchSetup.Bases(5, BotLevel.Hard, BotLevel.Easy).With("egypt", "germany");
        Battle battle = main.StartMatch(setup, true);
        HideWorld(battle);
        battle.SkipTo(8400);
        await Frames(10);
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        var wrong = new List<string>();
        float tile = 999;
        async Task Read(string what)
        {
            Look.Written.Clear();
            await Frames(1);
            wrong.AddRange(Outside().Select(w => $"{what}: {w}"));
        }
        foreach (Tab tab in Enum.GetValues<Tab>().Where(t => battle.Base!.Offers(t).Length > 0))
        {
            battle.OpenPage(tab);
            await Frames(2);
            await Read($"page {tab}");
            foreach (Rect2 picture in menu.Pictures.Values.ToArray())
            {
                tile = Math.Min(tile, picture.Size.X - 4);
                Vector2 at = Window(picture.GetCenter());
                if (!await Opens(at)) wrong.Add($"no tooltip on {tab}");
                await Read($"tooltip on {tab}");
            }
        }
        wrong.AddRange(battle.Match.World.Types.All.Where(t => !t.IsBuilding && t.Name != "" && Look.Wide(T(t.Name), 11, Look.Title) > tile).Select(t => $"the name '{T(t.Name)}' ({t.Name}) needs {Look.Wide(T(t.Name), 11, Look.Title):F0} and has {tile:F0} in the build menu"));
        wrong.AddRange(battle.Match.World.Types.All.Where(t => t.Ability.Name != "").Select(t => T(t.Ability.Text) + ".").Distinct().Where(about => !SelectionPanel.FitsAbility(about)).Select(about => $"the ability '{about}' has more than two lines"));
        Shoot($"{tongue.Id}-battle");
        string[] lost = [.. Find<AudioStreamPlayer>(main).Where(p => AudioServer.GetBusIndex(p.Bus) < 0).Select(p => $"{p.GetParent().Name}: {p.Bus}")];
        Check($"{tongue.English}: every sound has its channel, so its volume can be set", lost.Length == 0, string.Join("; ", lost));
        foreach (int unit in Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player).GroupBy(i => battle.Now.Type[i]).Select(g => g.First()).ToArray())
        {
            battle.SelectOnly(unit);
            await Frames(2);
            await Read(battle.Match.World.Types[battle.Now.Type[unit]].Id + " selected");
        }
        battle.SelectAll(null);
        await Frames(2);
        await Read("everything selected");
        Shoot($"{tongue.Id}-selected");
        // The key A of an Arabic keyboard writes ش, and it stands in the same place.
        battle = main.StartMatch(MatchSetup.Duel(Seed, null, BotLevel.Easy), true);
        HideWorld(battle);
        await Frames(4);
        battle.SelectAll(Mover.Land);
        foreach (bool down in (bool[])[true, false]) Input.ParseInputEvent(new InputEventKey { Keycode = (Key)'ش', KeyLabel = (Key)'ش', Unicode = 'ش', PhysicalKeycode = Key.A, Pressed = down });
        await Frames(2);
        Check($"{tongue.English}: the keys work by their place on an Arabic keyboard", battle.Pending != null);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text fits in a match", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.Preview("pause");
        await Frames(3);
        await Read("pause");
        // In the middle of a match, to English and back: the same match goes on.
        int tick = battle.Now.Tick;
        var seen = new List<string>();
        foreach (Language.Tongue next in (Language.Tongue[])[Language.All[0], tongue])
        {
            main.Preview("language");
            await Frames(3);
            await Click(Find<Button>(main).First(b => b.Name == "Texts-" + next.Id && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(3);
            main.Preview("pause");
            await Frames(3);
            bool pause = FindButton(main, T("Resume").Caps()) is { } on && on.IsVisibleInTree();
            if (pause) await Click(FindButton(main, T("Resume").Caps())!.GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(3);
            Look.Written.Clear();
            await Frames(2);
            string[] clock = [.. Look.Written.Where(w => IsInstanceValid(w.On) && w.On is TideClock).Select(w => w.Text)];
            seen.Add($"{Language.Now.Id} {pause} {clock.Any(t => t == TideClock.NameOf(battle.Tides.Phase(battle.Now.Tick)).Caps())}");
            if (!seen[^1].EndsWith("True")) seen.Add(string.Join("/", clock));
        }
        Check($"{tongue.English}: the language changes in the middle of a match", seen.SequenceEqual(["en True True", $"{tongue.Id} True True"]) && IsInstanceValid(battle) && battle.Now.Tick >= tick, string.Join(", ", seen));
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>Puts the mouse there and waits for the card. The one before it has to go first, or its words would be read again.</summary>
    private async Task<bool> Opens(Vector2 at)
    {
        Tooltip card = main.Hud!.Part<Tooltip>();
        Vector2 aside = Window(new Vector2(700, 600)); // the battlefield, where nothing has a card
        foreach (Vector2 place in (Vector2[])[aside, at])
        {
            Input.WarpMouse(place);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = place, GlobalPosition = place });
            await Until(() => card.Said == "" == (place == aside), 120);
        }
        await Frames(2);
        return card.Said != "";
    }

    /// <summary>A match for the harbour with powers of a commander: the choice, the card of every power, the strip, what is announced, and the end.</summary>
    private async Task CheckLanguageOfHarbourAndBoons(Language.Tongue tongue)
    {
        Battle battle = main.StartMatch(MatchSetup.Teams(4, "Storm Coast", "1v1", BotLevel.Easy, person: true).With("egypt", "germany") with { Boons = true, Harbour = true, Hour = DayChoice.Night });
        HideWorld(battle);
        await Done(() => !battle.Paused && battle.Now.Harbour != null);
        Match match = battle.Match;
        BoonBar bar = main.Hud!.Part<BoonBar>();
        var wrong = new List<string>();
        async Task Read(string what)
        {
            Look.Written.Clear();
            await Frames(1);
            wrong.AddRange(Outside().Select(w => $"{what}: {w}"));
        }
        async Task Point(Rect2 at, string what)
        {
            Vector2 place = Window(at.GetCenter());
            if (!await Opens(place)) wrong.Add($"no card: {what}");
            await Read(what);
        }
        match.GiveBoons(0, Boon.Opens[0]);
        battle.SkipTo(battle.Now.Tick + 10);
        await Frames(3);
        await Read("the star of the powers");
        battle.OpenPowers();
        await Until(() => bar.Offers.Count == 3, 60);
        foreach ((BoonKind kind, Rect2 at) in bar.Offers.ToArray()) await Point(at, $"the choice of {kind}");
        Shoot($"{tongue.Id}-powers-choice");
        // At the start nearly everything is locked and says what it needs.
        foreach (Tab tab in Enum.GetValues<Tab>().Where(t => battle.Base!.Offers(t).Length > 0))
        {
            battle.OpenPage(tab);
            await Frames(2);
            await Read($"the locked page {tab}");
            if (battle.Base!.Offers(tab) is { Length: > 1 } offers && main.Hud!.Part<BuildMenu>().Pictures is var shown && shown.TryGetValue(offers[0], out Rect2 one) && shown.TryGetValue(offers[1], out Rect2 two) && one.Position.X > two.Position.X != tongue.RightToLeft) wrong.Add($"the page {tab} begins at the wrong side");
            wrong.AddRange(Look.Written.Where(w => IsInstanceValid(w.On) && w.On is BuildMenu && w.Text.EndsWith('…')).Select(w => $"cut on the page {tab}: {w.Text}"));
        }
        // Every power in turn, in a bar that is never fuller than in a real match.
        BoonState mine = match.BoonsOf(0)!;
        foreach (BoonKind[] some in Boon.All.Select(b => b.Kind).Chunk(3))
        {
            mine.Chosen.Clear();
            match.GiveBoons(0, 0, some);
            battle.SkipTo(battle.Now.Tick + 10);
            await Until(() => some.All(bar.Pictures.ContainsKey), 60);
            foreach (BoonKind kind in some) await Point(bar.Pictures[kind], $"the power {kind}");
            Shoot($"{tongue.Id}-powers-{some[0]}".ToLowerInvariant());
        }
        foreach (BoonLack lack in Enum.GetValues<BoonLack>()) _ = Battle.WordsFor(lack);
        HarbourPanel panel = main.Hud!.Part<HarbourPanel>();
        async Task Set(Action change)
        {
            battle.Paused = true;
            await Frames(3);
            change();
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2 || main.HasScreen, 60);
        }
        void Holder(int side) => typeof(Harbour).GetProperty("Holder")!.SetValue(match.Harbour, side);
        await Point(panel.Strip, "the strip of the harbour");
        await Point(main.Hud!.Part<DaySign>().Box, "the card of the night");
        Shoot($"{tongue.Id}-night");
        await Set(() => { Holder(0); match.Harbour!.Held[0] = Harbour.AnnouncedAt - 2; });
        await Until(() => panel.Moves != "", 60);
        await Frames(3);
        await Read("the harbour moves");
        Shoot($"{tongue.Id}-harbour");
        await Set(() => { Holder(0); match.Harbour!.Held[0] = Harbour.Goal - 1; });
        await Until(() => main.HasScreen, 300);
        await Frames(4);
        await Read("king of the harbour");
        if (!Fits()) wrong.Add("the result of a match for the harbour does not fit");
        Shoot($"{tongue.Id}-harbour-won");
        int least = Language.Rtl ? 10 : 11;
        wrong.AddRange(match.World.Types.All.Concat(match.World.Types.Upgrades.Select(u => u.Type)).Where(t => t.IsBuilding && t.Name != "" && Look.Wide(T(t.Name), least, Look.Title) > 76).Select(t => $"the name '{T(t.Name)}' ({t.Name}) needs {Look.Wide(T(t.Name), least, Look.Title):F0} and has 76"));
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text fits with a harbour and with powers", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);
        GC.Collect(); // the large ground of this map stays behind, and three parts of the test run side by side
        GC.WaitForPendingFinalizers();
        GD.Print($"     memory after {tongue.English}: {GC.GetTotalMemory(false) >> 20} MB of the program, {OS.GetStaticMemoryUsage() >> 20} MB of the engine, {(long)Godot.Performance.GetMonitor(Godot.Performance.Monitor.RenderVideoMemUsed) >> 20} MB of pictures, {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20} MB held by the program, {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB in all, {Godot.Performance.GetMonitor(Godot.Performance.Monitor.ObjectNodeCount)} nodes, {Godot.Performance.GetMonitor(Godot.Performance.Monitor.ObjectOrphanNodeCount)} orphans, {Godot.Performance.GetMonitor(Godot.Performance.Monitor.ObjectResourceCount)} resources");
    }

    /// <summary>The missions: the goal at the upper left, the card of who speaks, and every goal and word of the others measured.</summary>
    private async Task CheckLanguageOfMissions(Language.Tongue tongue)
    {
        var wrong = new List<string>();
        foreach (MissionPlan plan in MissionPlan.All)
        {
            // Beside a clock the letters of a goal become smaller. Below 16 nobody reads them in a battle.
            float room = 430 - 74 - Look.Wide("10:00", 26, Look.Title) - 14;
            wrong.AddRange(plan.Goals.Where(g => Look.Wide(T(g.Text), 16, Look.Title) > room).Select(g => $"the goal '{T(g.Text)}' needs {Look.Wide(T(g.Text), 16, Look.Title):F0} and has {room:F0}"));
            // Three lines are read at a glance.
            wrong.AddRange(plan.Events.SelectMany(e => e.Do).Where(d => d.Say != null && CommanderCard.LinesOf(T(d.Text!)) > 3).Select(d => $"too long to say: '{T(d.Text!)}'"));
        }
        async Task Read(string what)
        {
            await Frames(4);
            Look.Written.Clear();
            await Frames(1);
            wrong.AddRange(Outside().Select(w => $"{what}: {w}"));
        }
        Campaign.Pretend([.. MissionPlan.All.Select(m => (m.Id, BotLevel.Admiral, 900))]);
        foreach (MissionPlan plan in MissionPlan.All)
        {
            Video.Set(Setting.InterfaceSize, 4);
            main.ShowMissions(plan.Id);
            await Read($"the page of {plan.Id}");
            if (!Fits()) wrong.Add($"the page of {plan.Id} does not fit");
            // The title of a mission and its best time stand on one key.
            foreach (Button key in Find<Button>(main).Where(b => b.IsVisibleInTree() && MissionPlan.All.Any(m => b.Text.EndsWith("   " + T(m.Title)))))
            {
                if (key.GetChildren().OfType<Label>().FirstOrDefault() is not { } best) { wrong.Add($"no time beside '{key.Text}'"); continue; }
                float needs = Look.Wide(key.Text, key.GetThemeFontSize("font_size"), Look.Strong) + Look.Wide(best.Text, best.GetThemeFontSize("font_size"), Look.Strong) + 32 + 6;
                if (needs > key.Size.X) wrong.Add($"'{key.Text}' runs into '{best.Text}': needs {needs:F0} and has {key.Size.X:F0}");
            }
            Shoot($"{tongue.Id}-page-{plan.Id}");
        }
        Video.Set(Setting.InterfaceSize, 2);
        Campaign.Pretend();
        Battle battle = main.StartMatch(MissionPlan.Find("nine1")!.Setup(BotLevel.Easy));
        HideWorld(battle);
        await Done(() => !battle.Paused);
        battle.SkipTo(6 * Tide.TicksPerSecond);
        await Until(() => battle.Spoken != null, 200);
        await Read("the start of a mission");
        Shoot($"{tongue.Id}-mission");
        battle.Pilot = new MissionPilot(battle.Match).Think;
        battle.SkipTo(3 * 1200);
        // Station Nine wakes a little later: go on in small steps until somebody has just begun to speak.
        for (int tick = 3 * 1200 + 20; tick < 7 * 1200 && battle.Match.Winner < 0; tick += 20)
        {
            battle.DropSpeech(); // the words last as long as they take to read, however fast the match goes on
            battle.SkipTo(tick);
            await Frames(2);
            if (battle.Spoken?.Commander.Name == "Station Nine") break;
        }
        if (battle.Spoken?.Commander.Name != "Station Nine") wrong.Add("Station Nine did not speak");
        await Read("in the middle of a mission");
        Shoot($"{tongue.Id}-mission-later");
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text of the missions fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>The page of the mouse with each choice, the sets of keys with own keys among them, and the question before they go.</summary>
    private async Task CheckLanguageOfMouse(Language.Tongue tongue)
    {
        var wrong = new List<string>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            for (int n = 0; n < 3; n++)
            {
                MouseWays.SetOrders(n == 1);
                MouseWays.SetWheel(MouseWays.Wheels[n].Use);
                MouseWays.SetTwice(MouseWays.Twices[n].Use);
                MouseWays.SetSwipe(MouseWays.Swipes[n % 2].Use);
                main.Preview("mouse");
                await See($"mouse-{n}");
            }
            Keys.Set(Act.Stop, 0, Key.J);
            main.Preview("orders");
            await Frames(2);
            Find<SettingsScreen>(main).Single(s => !s.IsQueuedForDeletion()).OpenKeys(Act.AttackMove);
            await See("own-keys");
            await Click(Find<Button>(main).First(b => b.Name == "KeySetManual").GetGlobalRect().GetCenter(), MouseButton.Left);
            await See("own-keys-ask");
            if (!Find<Button>(main).Any(b => b.Name == "Yes" && b.IsVisibleInTree())) wrong.Add("nobody asks before own keys go");
            Keys.Use(KeySet.Standard);
        }
        MouseWays.SetOrders(false);
        MouseWays.SetWheel(MouseWays.Wheels[0].Use);
        MouseWays.SetTwice(MouseWays.Twices[0].Use);
        MouseWays.SetSwipe(MouseWays.Swipes[0].Use);
        Video.Set(Setting.InterfaceSize, 2);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text about the mouse and own keys fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);

        async Task See(string what)
        {
            await Frames(4);
            Look.Written.Clear();
            await Frames(1);
            string where = $"{what}, size {Video.Get(Setting.InterfaceSize)}";
            wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
            if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
            Shoot($"{tongue.Id}-{what}{(Video.Get(Setting.InterfaceSize) == 4 ? "-large" : "")}");
        }
    }

    /// <summary>The pages about the controller while it is in use, so the signs of its buttons stand in the texts.</summary>
    private async Task CheckLanguageOfPad(Language.Tongue tongue)
    {
        var wrong = new List<string>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (string page in (string[])["help", "keys", "pad", "pad-buttons", "pad-actions", "pad-place"])
            {
                main.Preview(page);
                await Frames(3);
                await PadTap(JoyButton.DpadDown);
                await Frames(4);
                Look.Written.Clear();
                await Frames(1);
                string where = $"{page}, size {size}";
                if (!Pad.InUse) wrong.Add($"the controller is not in use: {where}");
                wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
                Shoot($"{tongue.Id}-with-{page}{(size == 4 ? "-large" : "")}");
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        await Click(new Vector2(4, 4), MouseButton.Left); // the mouse takes over again
        if (Pad.InUse) wrong.Add("the mouse does not take over again");
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text about the controller fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>The set-up of a match with each map and its name.</summary>
    private async Task CheckLanguageOfMaps(Language.Tongue tongue)
    {
        string before = MatchChoice.Plan.Title;
        var wrong = new List<string>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (MapPlan map in MatchChoice.Maps)
            {
                MatchChoice.SetMap(map.Title);
                main.Preview("start");
                await Frames(4);
                string where = $"{map.Title}, size {size}";
                if (!Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text == Shown(map.Title).Caps()) && !Find<SetupScreen.ShoreKey>(main).Any(k => k.IsVisibleInTree() && k.Told == Shown(map.Title))) wrong.Add($"does not say its name: {where}");
                wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
                if (map.Title == MatchChoice.Maps[^1].Title || map.Title is "Amber Estuary" or "Ember Island") Shoot($"{tongue.Id}-map-{map.Title.Replace(' ', '-')}{(size == 4 ? "-large" : "")}");
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        MatchChoice.SetMap(before);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every map fits the page of the set-up", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>The commanders on the loading screen: both have their names, and all fits.</summary>
    private async Task CheckLanguageOfCommanders(Language.Tongue tongue)
    {
        string country = MatchChoice.Country, enemy = MatchChoice.Enemy;
        var wrong = new List<string>();
        foreach ((string own, string other) in ((string, string)[])[("egypt", "france"), ("france", "egypt")])
        {
            MatchChoice.SetCountry(own);
            MatchChoice.SetEnemy(other);
            main.Preview("loading");
            await Frames(30);
            foreach (string country2 in (string[])[own, other])
                if (!Find<LoadingFace>(main).Any(p => p.IsVisibleInTree() && p.Shown.Contains(T(Commander.Of(country2)!.Name)))) wrong.Add($"no name: {country2}");
            if (!Fits() || !Inside()) wrong.Add($"does not fit: {own}, {other}");
            Shoot($"{tongue.Id}-commander-{other}");
        }
        MatchChoice.SetCountry(country);
        MatchChoice.SetEnemy(enemy);
        Check($"{tongue.English}: the loading screen names both commanders, and all fits", wrong.Count == 0, string.Join("; ", wrong));
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>The war for the coast: its pages, the panel of every region, what each commander says there, and the end. The land itself is not drawn, it has no words.</summary>
    private async Task CheckLanguageOfCoast(Language.Tongue tongue)
    {
        War? before = Conquests.Current;
        GetViewport().Disable3D = true;
        var wrong = new List<string>();
        CoastScreen Coastal() => Find<CoastScreen>(main).Last(s => !s.IsQueuedForDeletion());
        void Judge(string where)
        {
            wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
            if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
        }
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            string large = size == 4 ? "-large" : "";
            foreach (string page in (string[])["coast-new", "coast", "coast-attack", "coast-left", "coast-defend", "coast-continue", "coast-fallen", "coast-end"])
            {
                main.Preview(page);
                await Frames(page == "coast-fallen" ? 12 : 5);
                Judge($"{page}{large}");
                if (page == "coast-new") wrong.AddRange(Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("Country-") && !b.GetGlobalRect().Encloses(b.GetChild<Control>(0).GetGlobalRect())).Select(b => $"the flag of {b.Name} is not inside its key"));
                Shoot($"{tongue.Id}-{page}{large}");
            }
            main.Preview("coast");
            await Frames(3);
            foreach (Region region in Coast.Regions)
            {
                Coastal().Choose(region.Number);
                await Frames(3);
                Judge($"{region.Name}{large}");
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        // The longest line has four rows beside the face.
        foreach (Country country in Country.All)
            foreach (Memory memory in Enum.GetValues<Memory>())
            {
                string line = T(Words.Of(country.Id, memory));
                float high = Game.Look.Letters.GetMultilineStringSize(line, HorizontalAlignment.Left, 316, 20).Y, row = Game.Look.Letters.GetHeight(20);
                if (high > row * 4.5f) wrong.Add($"{high / row:F0} rows: {line}");
            }
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: the war for the coast fits its pages", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        Conquests.Set(before);
        main.ShowHome();
        GetViewport().Disable3D = false;
        await Frames(2);
    }

    /// <summary>Matches together: the door with matches of the house, the table of a host and that of a guest.</summary>
    private async Task CheckLanguageOfTogether(Language.Tongue tongue)
    {
        string country = MatchChoice.Country, map = MatchChoice.Plan.Title;
        bool bases = MatchChoice.Bases;
        var wrong = new List<string>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (string page in (string[])["together", "together-host", "together-guest", "together-coast", "together-list", "together-evening", "together-guest-evening", "together-evening-eight", "together-plan", "together-goodbye"])
            {
                main.Preview(page);
                await Frames(6);
                Look.Written.Clear();
                await Frames(1);
                string where = $"{page}, size {size}";
                wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
                Shoot($"{tongue.Id}-{page}{(size == 4 ? "-large" : "")}");
                MatchChoice.SetMap(map); // the first screen shows it, and the made-up name of a coast is no word
                main.ShowHome();
                foreach (SampleTable table in Find<SampleTable>(main)) table.QueueFree();
                await Frames(2);
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        MatchChoice.SetBases(bases);
        MatchChoice.SetMap(map);
        MatchChoice.SetCountry(country);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text of matches together fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
    }

    /// <summary>The page of the sharp battles, each of the twelve: its name in the list, what is said, and what the stars are for.</summary>
    private async Task CheckLanguageOfSharp(Language.Tongue tongue)
    {
        const int readable = 16;
        var wrong = new List<string>();
        void Small(string text, int size, float room, Font font, string where)
        {
            int letters = Menu.Letters(text, size, room, font);
            if (letters < readable) wrong.Add($"{where}: '{text}' has letters of {letters}: needs {Look.Wide(text, readable, font):F0} and has {room:F0}");
        }
        float beside = 430 - 74 - Look.Wide("10:00", 26, Look.Title) - 14; // as for the goals of the missions
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            string large = size == 4 ? "-large" : "";
            foreach (MissionPlan battle in MissionPlan.Sharp)
            {
                main.ShowMissions(battle.Id);
                await Frames(5);
                Look.Written.Clear();
                await Frames(1);
                string where = battle.Id + large;
                wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
                MissionScreen.StarPlate[] plates = [.. Find<MissionScreen.StarPlate>(main).Where(p => p.IsVisibleInTree())];
                string number = battle.Aim!.Time ? Look.Minutes(battle.Aim.Number * Tide.TicksPerSecond) : battle.Aim.Number > 0 ? $"{battle.Aim.Number}" : "";
                Small(T(battle.Aim.Text), 23, SharpStars.RoomOf(plates[0], number), Look.Strong, where);
                for (int n = 1; n < plates.Length; n++) Small(T(battle.Stars![n - 1].Text), 23, SharpStars.RoomOf(plates[n], ""), Look.Strong, where);
                foreach (Label name in Find<Label>(Find<Button>(main).First(b => b.Name == $"Sharp{battle.Number}")).Where(l => l.Text == T(battle.Title))) Small(name.Text, Kit.Text, name.Size.X, Look.Strong, where);
                foreach (MissionStar star in battle.Stars!)
                {
                    float room = GoalPanel.RoomOfStar(star.Count == MissionCount.Seconds ? "0:00" : star.Count == MissionCount.Wounds ? $"10 / {star.Wants}%" : star.Wants == 0 ? "0" : Texts.Of(star.Wants, star.Wants)), needs = GoalPanel.LinesOfStar(T(star.Text), room).Max(l => Look.Wide(l, Look.Least, Look.Strong));
                    if (needs > room) wrong.Add($"beside the star in the battle, in two lines: '{T(star.Text)}' needs {needs:F0} and has {room:F0}");
                }
                foreach (MissionGoal goal in battle.Goals) if (Look.Wide(T(goal.Text), 16, Look.Title) > beside) wrong.Add($"the goal '{T(goal.Text)}' needs {Look.Wide(T(goal.Text), 16, Look.Title):F0} and has {beside:F0}");
                foreach (MissionScreen.Speaks line in Find<MissionScreen.Speaks>(main).Where(l => l.IsVisibleInTree() && l.Above)) Small(T(battle.Briefing[0].Text), Kit.Title, line.Size.X - 77, Look.Strong, where);
                if (battle.Number is 1 or 3 or 6 or 9) Shoot($"{tongue.Id}-sharp-{battle.Id}{large}");
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text of the sharp battles fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);
    }

    /// <summary>The page on which one draws a coast, with every key and every message on it, and the coasts in the set-up.</summary>
    private async Task CheckLanguageOfOwn(Language.Tongue tongue)
    {
        string map = MatchChoice.Plan.Title;
        GetViewport().Disable3D = true;
        var wrong = new List<string>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (string page in (string[])["own", "own-stuck", "own-stuck-far", "own-new", "own-start", "own-all", "own-delete"])
            {
                main.Preview(page == "own-delete" ? "own-all" : page.StartsWith("own-stuck") ? "own" : page);
                await Frames(4);
                if (page == "own")
                {
                    var screen = Find<OwnScreen>(main).Last(s => !s.IsQueuedForDeletion());
                    Find<Button>(screen).First(b => b.Name == "RepairCoast").Visible = true;
                    Find<Button>(screen).First(b => b.Name == "CopyCode").Text = T($"Copied: {4085:N0} letters").Caps();
                    typeof(OwnScreen).GetMethod("Say", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(screen, [size == 2 ? T("The paper is full") : T("No code of a coast")]);
                }
                if (page.StartsWith("own-stuck")) // it stands beside the place, here in a corner
                {
                    OwnPaper paper = Find<OwnPaper>(main).Last();
                    paper.Pretended = [new NewCoast.Mark(page == "own-stuck" ? NewCoast.Fault.Close : NewCoast.Fault.NoWay, 0, 160, 160, 160, 160)];
                    await Frames(3);
                    if (paper.Calls is not [{ Box: var box }] || !new Rect2(Vector2.Zero, paper.Size).Encloses(box)) wrong.Add($"{page}, size {size}: the sign leaves the page");
                }
                if (page == "own-delete") await Click(Find<Button>(main).First(b => $"{b.Name}".StartsWith("Delete-") && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
                await Frames(3);
                Look.Written.Clear();
                await Frames(1);
                string where = $"{page}, size {size}";
                wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
                Shoot($"{tongue.Id}-{page}{(size == 4 ? "-large" : "")}");
                MatchChoice.SetMap(map);
                main.ShowHome();
                await Frames(2);
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        GetViewport().Disable3D = false;
        foreach (string name in (string[])[OwnSample.Ten.Name, OwnSample.Torn.Name]) if (name != "") Language.Around.RemoveWhere(text => text.Contains(name, StringComparison.OrdinalIgnoreCase)); // the player gives it, so it is no word of ours
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text of the drawn coasts fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
    }

    /// <summary>Survival with friends: the table, the panel of the waves with every trial, a friend without a base, and the result.</summary>
    private async Task CheckLanguageOfShared(Language.Tongue tongue)
    {
        const int readable = 14;
        string country = MatchChoice.Country, map = MatchChoice.Plan.Title;
        BotLevel level = MatchChoice.Level;
        bool bases = MatchChoice.Bases;
        var wrong = new List<string>();
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (string page in (string[])["together-survival", "together-guest-survival"])
            {
                main.Preview(page);
                await Frames(6);
                await Judge($"{page}, size {size}");
                Shoot($"{tongue.Id}-{page}{(size == 4 ? "-large" : "")}");
                main.ShowHome();
                foreach (SampleTable table in Find<SampleTable>(main)) table.QueueFree();
                await Frames(2);
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        MatchChoice.SetSurvival(false);
        MatchChoice.SetBases(bases);
        MatchChoice.SetMap(map);
        MatchChoice.SetLevel(level);
        MatchChoice.SetCountry(country);

        var names = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami", [2] = "Lena" };
        Sides.Persons = names;
        MatchSetup setup = MatchSetup.SurviveTogether(8, "Storm Coast", BotLevel.Medium, null, null, null).With("egypt", "france", "germany", "russia") with { Giants = true, Sea = SeaSpeed.Slow };
        Battle battle = main.StartMatch(setup with { Players = [.. setup.Players.Select((p, n) => p with { Colour = n, Start = n < 3 ? n + 3 : null })] });
        Sides.Persons = names;
        HideWorld(battle);
        await Until(() => battle.Now.Wave is { Shared: not null, Groups.Length: > 0 }, 200);
        await Frames(6);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(6);
            await Judge($"the plan, size {size}");
            Shoot($"{tongue.Id}-shared{(size == 4 ? "-large" : "")}");
        }
        // The panel is as wide in every size. Its second line is beside the clock, and its key has the dots of all and the money.
        foreach (WaveTrial trial in Enum.GetValues<WaveTrial>().Where(t => t != WaveTrial.None))
            foreach (int focus in (int[])[-1, 0, 2]) Small(SharedView.NameOf(trial, focus), 17, 430 - 38 - 110, Look.Strong);
        float key = 430 - 38 - 10 - 34 - 66 - Look.Wide(T($"+{1351:N0} money"), 17, Look.Strong) - 58;
        Small(T("AT HIGH WATER"), 19, key, Look.Title);
        Small(T("START NOW"), 19, key, Look.Title);
        Match match = battle.Match;
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Raze(2);
        await Frames(30);
        await Judge("a friend without a base");
        Shoot($"{tongue.Id}-shared-down");
        await Raze(0);
        await Raze(1);
        for (int n = 0; n < 60 && !Find<ResultScreen>(main).Any(); n++) { await Tap(Key.Escape); await Frames(10); }
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            await Judge($"the result, size {size}");
            if (!Find<GridContainer>(main).Any(g => g.Name == "Shares" && g.IsVisibleInTree())) wrong.Add("no table of what each one did");
            if (!Fits() || !Inside()) wrong.Add($"does not fit: the result, size {size}");
            Shoot($"{tongue.Id}-shared-end{(size == 4 ? "-large" : "")}");
        }
        Sides.Persons = new Dictionary<int, string>();
        foreach (string name in names.Values) { Language.Around.RemoveWhere(text => text.Contains(name, StringComparison.OrdinalIgnoreCase)); Texts.Missing.Remove(name); } // nobody translates a person
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text of survival with friends fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.ShowHome();
        await Frames(2);

        async Task Judge(string where)
        {
            Look.Written.Clear();
            await Frames(1);
            wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
        }
        void Small(string text, int size, float room, Font font)
        {
            while (size > 10 && Look.Wide(text, size, font) > room) size--;
            if (size < readable) wrong.Add($"'{text}' has letters of {size}: needs {Look.Wide(text, readable, font):F0} and has {room:F0}");
        }
        async Task Raze(int player)
        {
            battle.Paused = true;
            await Frames(3);
            for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Player[i] == player && match.World.TypeOf(i).KeepsAlive) remove.Invoke(match.World, [i, EventKind.Destroyed, -1]);
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2 || main.HasScreen, 60);
            await Frames(3);
        }
    }

    /// <summary>The words of a film in its own wide letters, without a film: measured, and all of them on one picture.</summary>
    private async Task CheckLanguageOfFilm(Language.Tongue tongue)
    {
        var wrong = new List<string>();
        Vector2 screen = GetViewport().GetVisibleRect().Size;
        var over = new CanvasLayer { Layer = 100 }; // over the first screen
        var sheet = new ColorRect { Color = Colors.Black, Size = screen };
        over.AddChild(sheet);
        main.AddChild(over);
        void Line(string text, int size, Vector2 at, float room, int least)
        {
            size = Menu.Letters(text, size, room, FilmPage.Wide);
            if (size < least || Look.Wide(text, size, FilmPage.Wide) > room) wrong.Add($"'{text}' is {Look.Wide(text, size, FilmPage.Wide):F0} wide at {size} and has {room:F0}");
            var label = new Label { Text = text, Position = at };
            label.AddThemeFontOverride("font", FilmPage.Wide);
            label.AddThemeFontSizeOverride("font_size", size);
            sheet.AddChild(label);
        }
        TidebreakWars.Film.BattleName[] names = Enum.GetValues<TidebreakWars.Film.BattleName>();
        for (int n = 0; n < names.Length; n++) Line(FilmPage.NameOf(names[n]).Caps(), 34, new Vector2(30, 20 + n * 48), screen.X * 0.84f, 34);
        for (int n = 0; n < MatchChoice.Maps.Length; n++) Line(T(MatchChoice.Maps[n].Title).Caps(), 60, new Vector2(screen.X * 0.5f, 20 + n * 72), screen.X * 0.4f, 34);
        foreach (string word in (string[])[T("Victory"), T("Defeat")]) if (Look.Wide(word.Caps(), 148, FilmPage.Wide) > screen.X * 0.96f) wrong.Add($"'{word}' is wider than the screen");
        await Frames(3);
        Shoot($"{tongue.Id}-film");
        over.QueueFree();
        Check($"{tongue.English}: the words of a film fit", wrong.Count == 0, "\n     " + string.Join("\n     ", wrong));
        await Frames(2);
    }
}
