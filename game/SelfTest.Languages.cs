using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The self-test reads every page in every language that has a table: nothing is missing, and every text fits its place.</summary>
public partial class SelfTest
{
    private static readonly string[] Pages = ["home", "home-continue", "start", "start-eight", "opponent", "players", "rules", "help", "keys", "orders", "match-keys", "fixed", "credits", "record", "record-empty", "record-delete", "medals", "medals-empty", "medals-all",
        "saves", "saves-other", "saves-damaged", "saves-delete", "saves-empty", "graphics", "video", "sound", "gameplay", "controls", "loading", "loading-teams", "loading-eight"];

    private async Task CheckLanguages()
    {
        main.ShowHome();
        await Frames(2);
        Check("the game speaks English at first", Language.IsEnglish && FindButton(main, "PLAY") != null);
        // Somebody who reads no English finds the globe and his own language behind it.
        await Click(Find<Button>(main).Single(b => b.Name == "LanguageKey").GetGlobalRect().GetCenter(), MouseButton.Left);
        Check("the first screen leads to the languages", Find<Button>(main).Any(b => b.Name == "ar" && b.Text == "العربية" && b.IsVisibleInTree()));
        await Click(Find<Button>(main).First(b => b.Name == "ar").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        var kept = new ConfigFile();
        kept.Load("user://settings.cfg");
        Button play = Find<Button>(main).First(b => b.Text == T("PLAY").Caps());
        Check("one click changes the language, and it is saved", Language.Now.Id == "ar" && kept.GetValue("language", "texts").AsString() == "ar" && play.Text != "PLAY");
        Check("the menu stands at the right", play.GetGlobalRect().GetCenter().X > GetViewport().GetVisibleRect().Size.X / 2);
        CheckForms();
        foreach (Language.Tongue tongue in Language.All.Where(t => t.Id != "en" && Language.HasTexts(t)))
        {
            Settings.SetLanguage(tongue);
            Language.Watches = true;
            Texts.Missing.Clear(); Language.Around.Clear(); Language.Cut.Clear();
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
                    if (page == "credits") Language.Around.IntersectWith(before); // names of works, people and licences
                    if (size == 2) Shoot($"{tongue.Id}-{page}");
                }
            }
            Video.Set(Setting.InterfaceSize, 2);
            await CheckLanguageInBattle(tongue);
            Told("has every text that was asked for", Texts.Missing);
            Told("has a text for everything that was shown", Language.Around.Where(IsWord));
            Told("cuts no text", Language.Cut);
            void Told(string what, IEnumerable<string> texts) => Check($"{tongue.English} {what}", !texts.Any(), "\n     " + string.Join("\n     ", texts.Take(40)));
        }
        Language.Watches = false;
        Settings.SetLanguage(Language.All[0]);
        main.ShowHome();
        await Frames(2);
        Check("and back to English", FindButton(main, "PLAY") is { } english && english.GetGlobalRect().GetCenter().X < GetViewport().GetVisibleRect().Size.X / 2);
    }

    /// <summary>Names of works and people, keys, units and versions stay as they are.</summary>
    private static bool IsWord(string text) => text.Any(char.IsLower) && !text.Contains("http") && !text.Contains(".org") && !text.Contains("github") && !KeyNamesOf().Any(k => text == k);

    private static IEnumerable<string> KeyNamesOf() => Enum.GetValues<Act>().SelectMany(a => (string[])[Keys.Get(a).ToString(), Keys.Get(a, 1).ToString(), Keys.Get(a).Short, Keys.Get(a, 1).Short]);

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
            if (!IsInstanceValid(on) || on is not Control control || !control.IsVisibleInTree()) continue;
            Rect2 room = on is HudPart part ? part.AreaAt(box.GetCenter()) ?? screen : new Rect2(Vector2.Zero, control.Size);
            if (box.Position.X < room.Position.X - 2 || box.End.X > room.End.X + 2) yield return $"'{text}' of {on.GetType().Name} from {box.Position.X:F0} to {box.End.X:F0} is not between {room.Position.X:F0} and {room.End.X:F0}";
        }
        // Two texts over each other.
        foreach (var lines in Look.Written.Where(w => IsInstanceValid(w.On) && w.On is Control { } c && c.IsVisibleInTree()).Distinct().GroupBy(w => w.On))
        {
            var all = lines.ToArray();
            for (int a = 0; a < all.Length; a++)
                for (int b = a + 1; b < all.Length; b++)
                    if (all[a].Text != all[b].Text && all[a].Box.Grow(-2).Intersects(all[b].Box.Grow(-2))) yield return $"'{all[a].Text}' and '{all[b].Text}' of {lines.Key.GetType().Name} lie over each other";
        }
    }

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
                Vector2 at = Window(picture.GetCenter());
                Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
                await Until(() => main.Hud!.Part<Tooltip>().Said != "", 60);
                await Read($"tooltip on {tab}");
            }
        }
        Shoot($"{tongue.Id}-battle");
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
        battle.SelectAll(Mover.Land);
        foreach (bool down in (bool[])[true, false]) Input.ParseInputEvent(new InputEventKey { Keycode = (Key)'ش', KeyLabel = (Key)'ش', Unicode = 'ش', PhysicalKeycode = Key.A, Pressed = down });
        await Frames(2);
        Check($"{tongue.English}: the keys work by their place on an Arabic keyboard", battle.Pending != null);
        await Tap(Key.Escape);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text fits in a match", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
        main.Preview("pause");
        await Frames(3);
        await Read("pause");
        main.ShowHome();
        await Frames(2);
    }
}
