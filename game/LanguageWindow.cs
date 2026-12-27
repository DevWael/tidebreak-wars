using Godot;

namespace TidebreakWars.Game;

/// <summary>Chooses the language of the texts, and apart from it that of the voices. Every language stands there in its own letters, so that everybody finds his own.</summary>
public static partial class LanguageWindow
{
    /// <summary>The button that leads to it. A globe says what it is for in every language.</summary>
    /// <param name="changed">Makes the screen again in the new language.</param>
    public static Button Key(Container into, Control over, Action changed) => Key(into, () => Open(over, changed));

    public static Button Key(Container into, Action open, float high = 46)
    {
        // On an English screen the button also has the language of the computer, or Arabic, for those who read no English. On all others it has English.
        Language.Tongue other = !Language.IsEnglish ? Language.All[0] : Language.Find(OS.GetLocaleLanguage()) is { Id: not "en" } own && Language.HasTexts(own) ? own : Language.Find("ar")!;
        Button key = Menu.Key(into, $"{Short(Language.Now)}  |  {Short(other)}", open, 0, high, size: 20, icon: "globe", option: true);
        (key.ToggleMode, key.Name) = (false, "LanguageKey");
        key.AddThemeFontOverride("font", Both());
        return key;
    }

    /// <summary>"Español" is enough where there is little room.</summary>
    private static string Short(Language.Tongue tongue) => tongue.Name.Split(" (")[0];

    private static Font? _both;

    /// <summary>The letters of all languages in the list, whatever language the game has now.</summary>
    private static Font Both() => _both ??= new FontVariation { BaseFont = Look.Strong, Fallbacks = [.. Language.All.Where(t => t.Fonts != null && Language.HasLetters(t)).Select(t => Language.LettersOf(t, "SemiBold"))] };

    public static Control Open(Control over, Action changed)
    {
        Control root = null!;
        VBoxContainer body;
        (root, body) = Menu.Window(over, T("Language"), "", 760, () => root.QueueFree());
        root.Name = "LanguageWindow";
        root.AddChild(new OnEsc(() => root.QueueFree()));

        Fill(body, changed);
        return root;
    }

    /// <summary>The two settings, one below the other: for the window of the first screen and for the page of the settings.</summary>
    public static void Fill(VBoxContainer body, Action changed)
    {
        Head(body, T("Language of the game"));
        Grid(body, "Texts", [.. Language.All.Where(Language.HasTexts)], Language.Now, tongue => // no text
        {
            if (tongue == Language.Now) return;
            Settings.SetLanguage(tongue);
            changed();
        });
        if (!Language.Now.Read) Menu.Words(body, T("No native speaker has read these texts yet."), 18, Menu.Quiet);
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });

        var speaker = new AudioStreamPlayer { Bus = "Voices", VolumeDb = -3, Name = "VoiceSample" };
        body.AddChild(speaker);
        HBoxContainer head = Head(body, T("Language of the voices"));
        Menu.Gap(head);
        Button play = Menu.Key(head, T("Listen"), Hear, 0, 38, size: 18, icon: "speaker", option: true);
        (play.ToggleMode, play.Name) = (false, "HearVoice");
        Grid(body, "Voice", [.. Language.All.Where(Language.HasVoices)], Language.Voice, tongue => { Settings.SetVoiceLanguage(tongue.Id); Hear(); }); // no text
        if (!Language.HasVoices(Language.Now)) Menu.Words(body, T("No voices in your language yet. What they say is written on the screen."), 18, Menu.Quiet);

        // A short line of the announcer, in what was chosen.
        void Hear()
        {
            if (Voices.Sample() is not { } file) return;
            speaker.Stream = Sounds.Load(file);
            speaker.Play();
        }
    }

    private static HBoxContainer Head(Container into, string name)
    {
        HBoxContainer row = Menu.Row(into, 12);
        row.CustomMinimumSize = new Vector2(0, 40);
        Menu.Heading(row, name, 24, Menu.Gold);
        return row;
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

    private static void Grid(Container into, string setting, Language.Tongue[] tongues, Language.Tongue now, Action<Language.Tongue> choose)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        into.AddChild(grid);
        var group = new ButtonGroup();
        foreach (Language.Tongue tongue in tongues)
        {
            Button key = Menu.Key(grid, Language.HasLetters(tongue) ? tongue.Name : tongue.English, () => choose(tongue), 226, 48, size: 19, option: true);
            (key.ButtonGroup, key.Name) = (group, $"{setting}-{tongue.Id}");
            key.AddThemeFontOverride("font", Both());
            key.SetPressedNoSignal(tongue == now);
        }
    }
}
