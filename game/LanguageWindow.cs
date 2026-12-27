using Godot;

namespace TidebreakWars.Game;

/// <summary>Chooses the language of the texts, and apart from it that of the voices. Every language stands there in its own letters, so that everybody finds his own.</summary>
public static partial class LanguageWindow
{
    /// <summary>The button that leads to it. A globe says what it is for in every language.</summary>
    /// <param name="changed">Makes the screen again in the new language.</param>
    public static Button Key(Container into, Control over, Action changed, float high = 46)
    {
        // On an English screen the button also has the word of those who read no English, and the other way round.
        Language.Tongue other = Language.All.First(t => t.Id == (Language.IsEnglish ? "ar" : "en"));
        Button key = Menu.Key(into, $"{Language.Now.Name}  |  {other.Name}", () => Open(over, changed), 0, high, size: 20, icon: "globe", option: true);
        (key.ToggleMode, key.Name) = (false, "LanguageKey");
        key.AddThemeFontOverride("font", Both());
        return key;
    }

    private static Font? _both;

    /// <summary>The letters of all languages in the list, whatever language the game has now.</summary>
    private static Font Both() => _both ??= new FontVariation { BaseFont = Look.Strong, Fallbacks = [.. Language.All.Where(t => t.Fonts != null && Language.HasLetters(t)).Select(t => Language.LettersOf(t, "SemiBold"))] };

    public static Control Open(Control over, Action changed)
    {
        Control root = null!;
        VBoxContainer body;
        (root, body) = Menu.Window(over, T("Language"), T("For the texts and for the voices"), 760, () => root.QueueFree());
        root.Name = "LanguageWindow";
        root.AddChild(new OnEsc(() => root.QueueFree()));

        Menu.Heading(body, T("Texts"), 24, Menu.Gold);
        Grid(body, [.. Language.All.Where(Language.HasTexts)], Language.Now, tongue =>
        {
            if (tongue == Language.Now) return;
            Settings.SetLanguage(tongue);
            changed();
        });
        if (!Language.Now.Read) Menu.Words(body, T("Nobody who grew up with this language has read these texts yet."), 18, Menu.Gold, wrap: 690);

        Menu.Heading(body, T("Voices"), 24, Menu.Gold);
        Language.Tongue[] spoken = [.. Language.All.Where(Language.HasVoices)];
        Grid(body, spoken, Language.Voice, tongue => Settings.SetVoiceLanguage(tongue.Id));
        if (!spoken.Contains(Language.Now)) Menu.Words(body, T("There are no voices in this language yet. They speak English, and what they say is written on the screen."), 18, Menu.Quiet, wrap: 690);
        return root;
    }

    /// <summary>Esc closes the window and not the screen behind it.</summary>
    private sealed partial class OnEsc(Action close) : Node
    {
        public override void _Input(InputEvent input)
        {
            if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Godot.Key.Escape }) return;
            GetViewport().SetInputAsHandled();
            close();
        }
    }

    private static void Grid(Container into, Language.Tongue[] tongues, Language.Tongue now, Action<Language.Tongue> choose)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        into.AddChild(grid);
        var group = new ButtonGroup();
        foreach (Language.Tongue tongue in tongues)
        {
            Button key = Menu.Key(grid, Language.HasLetters(tongue) ? tongue.Name : tongue.English, () => choose(tongue), 226, 48, size: 19, option: true);
            (key.ButtonGroup, key.Name) = (group, tongue.Id);
            key.AddThemeFontOverride("font", Both());
            key.SetPressedNoSignal(tongue == now);
        }
    }
}
