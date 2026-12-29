using Godot;

namespace TidebreakWars.Game;

/// <summary>Chooses the language of the texts, and apart from it that of the voices. Every language stands there in its own letters, so that everybody finds his own.</summary>
public static partial class LanguageWindow
{
    /// <summary>The button that leads to it. A globe says what it is for in every language.</summary>
    /// <param name="changed">Makes the screen again in the new language.</param>
    public static Button Key(Container into, Control over, Action changed) => Key(into, () => Open(over, changed));

    public static Button Key(Container into, Action open, float high = Kit.Low)
    {
        // On an English screen the button also has the language of the computer, or Arabic, for those who read no English. On all others it has English.
        Language.Tongue other = !Language.IsEnglish ? Language.All[0] : Language.Find(OS.GetLocaleLanguage()) is { Id: not "en" } own && Language.HasTexts(own) ? own : Language.Find("ar")!;
        Button key = Menu.Key(into, $"{Short(Language.Now)}  |  {Short(other)}", open, 0, high, size: Kit.Text, icon: "globe");
        key.Name = "LanguageKey";
        Slab.Bare(key, 12); // it is no page and no choice
        key.AddThemeFontOverride("font", _titles ??= new FontVariation { BaseFont = Look.Title, Fallbacks = Others("Bold") });
        return key;
    }

    /// <summary>"Español" is enough where there is little room.</summary>
    private static string Short(Language.Tongue tongue) => tongue.Name.Split(" (")[0];

    private static Font? _both, _titles;

    /// <summary>The letters of all languages in the list, whatever language the game has now.</summary>
    private static Font Both() => _both ??= new FontVariation { BaseFont = Look.Strong, Fallbacks = Others("SemiBold") };

    private static Godot.Collections.Array<Font> Others(string weight) => [.. Language.All.Where(t => t.Fonts != null && Language.HasLetters(t)).Select(t => Language.LettersOf(t, weight))];

    public static Control Open(Control over, Action changed)
    {
        Control root = null!;
        VBoxContainer body;
        (root, body) = Menu.Window(over, T("Language"), 760, () => root.QueueFree());
        root.Name = "LanguageWindow";
        root.AddChild(new OnEsc(() => root.QueueFree()));

        Fill(body, changed);
        return root;
    }

    /// <summary>The two settings, one below the other: for the window of the first screen and for the page of the settings.</summary>
    public static void Fill(VBoxContainer body, Action changed, int columns = 3)
    {
        Head(body, T("Language of the game"));
        Grid(body, "Texts", [.. Language.All.Where(Language.HasTexts)], Language.Now, columns, tongue => // no text
        {
            if (tongue == Language.Now) return;
            Settings.SetLanguage(tongue);
            changed();
        });
        body.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });

        var speaker = new AudioStreamPlayer { Bus = "Voices", VolumeDb = -3, Name = "VoiceSample" };
        body.AddChild(speaker);
        HBoxContainer head = Head(body, T("Language of the voices"));
        Menu.Gap(head);
        Button play = Menu.Key(head, T("Listen"), Hear, 0, Kit.Low, size: Kit.Text, icon: "speaker", option: true);
        (play.ToggleMode, play.Name) = (false, "HearVoice");
        Grid(body, "Voice", [.. Language.All.Where(Language.HasVoices)], Language.Voice, columns, tongue => { Settings.SetVoiceLanguage(tongue.Id); Hear(); }); // no text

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
        Menu.Heading(row, name, Kit.Title);
        return row;
    }

    /// <summary>Esc closes the window and not the screen behind it.</summary>
    internal sealed partial class OnEsc(Action close) : Node
    {
        public override void _Input(InputEvent input)
        {
            if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Godot.Key.Escape }) return;
            GetViewport().SetInputAsHandled();
            close();
        }
    }

    private static void Grid(Container into, string setting, Language.Tongue[] tongues, Language.Tongue now, int columns, Action<Language.Tongue> choose)
    {
        var grid = new GridContainer { Columns = columns, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        into.AddChild(grid);
        var group = new ButtonGroup();
        foreach (Language.Tongue tongue in tongues)
        {
            Button key = Menu.Key(grid, Language.HasLetters(tongue) ? tongue.Name : tongue.English, () => choose(tongue), 226, Kit.High, size: Kit.Text, option: true);
            (key.ButtonGroup, key.SizeFlagsHorizontal, key.Name) = (group, Control.SizeFlags.ExpandFill, $"{setting}-{tongue.Id}");
            key.AddThemeFontOverride("font", Both());
            key.SetPressedNoSignal(tongue == now);
        }
    }
}
