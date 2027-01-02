global using static TidebreakWars.Game.Texts;
using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The texts of the game in the language of the player. The English text stands in the code and is the name of the text in the
/// tables: <c>T("Settings")</c>, <c>T($"{won} won, {lost} lost")</c>. What a table does not have stays English.
/// How to add a language: docs/languages.md.
/// </summary>
public static partial class Language
{
    /// <param name="Name">What the people who speak it call it.</param>
    /// <param name="Fonts">The start of the names of its font files, or nothing when Barlow has all its letters.</param>
    /// <param name="Complete">Its table has every text, so a new player whose computer speaks it begins with it.</param>
    public sealed record Tongue(string Id, string Name, string English, Func<int, string> Form, bool RightToLeft = false, string? Fonts = null, bool Complete = false);

    /// <summary>In the order of the settings.</summary>
    public static readonly Tongue[] All =
    [
        new("en", "English", "English", Plural.Two, Complete: true),
        new("ar", "العربية", "Arabic", Plural.Arabic, true, "Cairo", Complete: true),
        new("es", "Español (Latinoamérica)", "Spanish (Latin America)", Plural.Two, Complete: true),
        new("pt", "Português (Brasil)", "Portuguese (Brazil)", Plural.French, Complete: true),
        new("tr", "Türkçe", "Turkish", Plural.Two, Complete: true),
        new("zh", "简体中文", "Chinese (simplified)", Plural.None, Fonts: "NotoSansSC", Complete: true),
        new("de", "Deutsch", "German", Plural.Two, Complete: true),
        new("fr", "Français", "French", Plural.French, Complete: true),
        new("ru", "Русский", "Russian", Plural.Slavic, Fonts: "SofiaSans", Complete: true),
        new("uk", "Українська", "Ukrainian", Plural.Slavic, Fonts: "SofiaSans", Complete: true),
        new("ja", "日本語", "Japanese", Plural.None, Fonts: "NotoSansJP", Complete: true),
        new("ko", "한국어", "Korean", Plural.None, Fonts: "NotoSansKR", Complete: true),
        new("fa", "فارسی", "Persian", Plural.French, true, "Cairo", Complete: true),
    ];

    public static Tongue Now { get; private set; } = All[0];
    public static bool IsEnglish { get; private set; } = true;
    /// <summary>The writing goes from right to left.</summary>
    public static bool Rtl => Now.RightToLeft;

    internal sealed record Entry(string? Text, Dictionary<string, string>? Forms);
    internal static Dictionary<string, Entry> Table { get; private set; } = [];

    // ---- Voices ----

    /// <summary>The voices speak it: that of the player's choice, else that of the texts, else English.</summary>
    public static Tongue Voice => Find(Settings.VoiceLanguage) is { } chosen && HasVoices(chosen) ? chosen : HasVoices(Now) ? Now : All[0];

    /// <summary>Whether anybody has recorded something in it: then there is a folder with its name in game/sounds.</summary>
    public static bool HasVoices(Tongue tongue) => tongue.Id == "en" || DirAccess.DirExistsAbsolute(VoiceFolder + tongue.Id);

    /// <summary>Where the folders of the other languages are. The self-test takes another place.</summary>
    internal static string VoiceFolder { get; set; } = "res://sounds/";

    /// <summary>The file of a voice in the chosen language, whether it is there or not. Another language never stands in for it.</summary>
    public static string VoiceFile(string name) => Voice is { Id: not "en" } tongue ? $"{VoiceFolder}{tongue.Id}/{name}.ogg" : $"res://sounds/{name}.ogg";

    /// <summary>Whether somebody has recorded it in the chosen language.</summary>
    public static bool IsRecorded(string name)
    {
        // A match asks for hundreds of them when it begins, so each folder is read once.
        string file = VoiceFile(name), folder = file.GetBaseDir();
        if (!_folders.TryGetValue(folder, out HashSet<string>? there)) _folders[folder] = there = [.. ResourceLoader.ListDirectory(folder)];
        return there.Contains(file.GetFile()) || Godot.FileAccess.FileExists(file);
    }

    private static readonly Dictionary<string, HashSet<string>> _folders = [];

    /// <summary>A voice by the name of its file. One that was put into its folder a moment ago can be played as well: Godot has not taken it in yet.</summary>
    public static AudioStream LoadVoice(string name) => VoiceFile(name) is var file && ResourceLoader.Exists(file) ? GD.Load<AudioStream>(file) : AudioStreamOggVorbis.LoadFromFile(file);

    private static Dictionary<string, string> _said = [];

    /// <summary>What is said in the file of a voice, in the language of the texts, or nothing when nobody has written it down.</summary>
    public static string? Said(string file) => _said.GetValueOrDefault(file);
    /// <summary>All of them, for the self-test.</summary>
    public static IEnumerable<string> SaidLines => _said.Values;

    /// <summary>The player hears another language than the one he reads, so what is said has to be written on the screen.</summary>
    public static bool WritesVoices => Voice != Now && _said.Count > 0;

    /// <summary>Whether it has a table. The voices of a language can come before its texts.</summary>
    public static bool HasTexts(Tongue tongue) => tongue.Id == "en" || Godot.FileAccess.FileExists($"res://languages/{tongue.Id}.json");

    /// <summary>Whether its letters can be shown: a language of which there are only voices has no font yet.</summary>
    public static bool HasLetters(Tongue tongue) => tongue.Fonts == null || ResourceLoader.Exists($"res://fonts/{tongue.Fonts}-SemiBold.ttf");

    /// <summary>For the self-test: remembers what was shown without a text in the table.</summary>
    public static bool Watches { get; set; }
    public static readonly HashSet<string> Around = [];
    /// <summary>Texts of which the last lines had no room.</summary>
    public static readonly HashSet<string> Cut = [];

    public static Tongue? Find(string id) => All.FirstOrDefault(t => t.Id == id);

    /// <summary>Changes the language. What is on the screen has to be made again after it.</summary>
    public static void Use(Tongue tongue)
    {
        Now = tongue;
        IsEnglish = tongue.Id == "en";
        Table = IsEnglish ? [] : Load($"res://languages/{tongue.Id}.json");
        string voices = $"res://languages/voices/{tongue.Id}.json";
        _said = !Godot.FileAccess.FileExists(voices) ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(Godot.FileAccess.GetFileAsString(voices))!.ToDictionary(l => l.Key, l => Ready(l.Value));
        GiveLetters(tongue);
        Menu.ForgetTheme();
        ((SceneTree)Engine.GetMainLoop()).Root.SetLayoutDirection(tongue.RightToLeft ? Window.LayoutDirection.Rtl : Window.LayoutDirection.Ltr);
    }

    /// <summary>Barlow has no letters for some languages. Their font stands behind it, so digits and Latin names stay the same.</summary>
    private static void GiveLetters(Tongue tongue)
    {
        foreach ((Font font, string weight) in (ReadOnlySpan<(Font, string)>)[(Look.Letters, "Medium"), (Look.Strong, "SemiBold"), (Look.Title, "Bold")])
            font.Fallbacks = [.. tongue.Fonts == null ? [] : (Font[])[LettersOf(tongue, weight)], Pad.Font, Crest.Font, .. Strangers.Where(t => t.Fonts != tongue.Fonts).Select(t => Low(LettersOf(t, weight)))]; // the signs of a controller and the crests are letters too
    }

    // A friend may write his name in Arabic or Cyrillic, whatever language the game has here. For Chinese, Japanese and Korean names the computer has letters itself: ours are only those of the texts.
    private static Tongue[] Strangers => [.. ((string[])["ar", "ru"]).Select(Find).OfType<Tongue>()]; // no text

    private static readonly Dictionary<Font, Font> _low = [];

    /// <summary>The same letters in a line that is no taller than ours. A line gets as tall as the tallest of all its fonts, also when none of its letters is used: Arabic made every line of the game an eighth taller.</summary>
    private static Font Low(Font font)
    {
        if (font is not FontFile file) return font;
        if (_low.TryGetValue(font, out Font? had)) return had;
        byte[] data = file.Data;
        (int head, int lines, int system) = (0, 0, 0);
        for (int n = 0; n < BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(4)); n++)
        {
            ReadOnlySpan<byte> row = data.AsSpan(12 + 16 * n, 16);
            int at = (int)BinaryPrimitives.ReadUInt32BigEndian(row[8..]);
            if (row[..4].SequenceEqual("head"u8)) head = at; else if (row[..4].SequenceEqual("hhea"u8)) lines = at; else if (row[..4].SequenceEqual("OS/2"u8)) system = at;
        }
        if (head == 0 || lines == 0) return font;
        short high = BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(head + 18)), deep = (short)(-high / 5); // as Barlow has it
        foreach (int at in (ReadOnlySpan<int>)[lines + 4, system == 0 ? lines + 4 : system + 68]) { BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(at), high); BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(at + 2), deep); BinaryPrimitives.WriteInt16BigEndian(data.AsSpan(at + 4), 0); }
        var low = (FontFile)file.Duplicate();
        low.ClearCache(); // or it keeps the height that it had
        low.Data = data;
        return _low[font] = low;
    }

    /// <summary>The letters of a language, also when it is not the one of the game: its name in the list of languages.</summary>
    public static Font LettersOf(Tongue tongue, string weight) => tongue.Fonts == null ? Look.Strong : GD.Load<Font>($"res://fonts/{tongue.Fonts}-{weight}.ttf");

    private static Dictionary<string, Entry> Load(string path)
    {
        var table = new Dictionary<string, Entry>();
        using JsonDocument file = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
        foreach (JsonProperty part in file.RootElement.EnumerateObject())
            foreach (JsonProperty text in part.Value.EnumerateObject())
                table[text.Name] = text.Value.ValueKind == JsonValueKind.String ? new(Ready(text.Value.GetString()!), null) : new(null, text.Value.EnumerateObject().ToDictionary(f => f.Name, f => Ready(f.Value.GetString()!)));
        return table;
    }

    // ---- Two directions in one line ----

    private const char RightMark = '\u200F', LeftApart = '\u2066', EndApart = '\u2069';

    /// <summary>A number or a Latin name inside a line that goes from right to left: it keeps its own order, and what stands around it does not move.</summary>
    internal static string Apart(string value) => !Rtl || value == "" || value.Any(IsRight) ? value : LeftApart + value + EndApart;

    internal static bool IsRight(char c) => c is >= '\u0590' and <= '\u08FF' or >= '\uFB1D' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFC' or RightMark;

    /// <summary>A line that begins from the right even when its first word is Latin.</summary>
    public static string Begin(string line) => !Rtl || line == "" || IsRight(line[0]) ? line : RightMark + line;

    /// <summary>Makes a line of a table ready: numbers in it stay in their order, and it begins from the right even when its first word is Latin.</summary>
    private static string Ready(string text)
    {
        if (!Rtl) return text;
        text = Numbers().Replace(text, m => LeftApart + m.Value + EndApart);
        return Begin(text);
    }

    // "3 / 8", "1:30", "-25%", "+10", "2 x 3", and Latin words with what is between them.
    [GeneratedRegex(@"(?<![\p{L}\d{])[+\-−×]?(?:\d|[A-Za-z][A-Za-z\-'’.]*)(?:[\d.,:%]*\d%?|%)?(?:\s?[/×–\-+]\s?\d+%?|\s[A-Za-z][A-Za-z\-'’]*|\s\d+)*(?![\d}])")]
    private static partial Regex Numbers();
}

/// <summary>Every file of the game can ask for a text with these.</summary>
public static partial class Texts
{
    /// <summary>A text in the language of the player.</summary>
    /// <param name="about">For an English word that means two things: what it is about here. The table has it as "word#about".</param>
    public static string T(string english, string about = "")
    {
        if (MapName.OfCoast(english) is { } coast) return coast;
        if (Language.IsEnglish || english == "") return english;
        if (about != "" && Language.Table.TryGetValue(english + "#" + about, out Language.Entry? own)) return own.Text!;
        if (Language.Table.TryGetValue(english, out Language.Entry? entry) && entry.Text != null) return entry.Text;
        if (english.Any(char.IsLetter)) Missing.Add(english); // the light signals of a lighthouse are the same everywhere
        return english;
    }

    /// <summary>A text with numbers and names in it. In the table each has a number: "{0} won, {1} lost".</summary>
    public static string T(Filled text, string about = "") => text.In(null, about);

    /// <summary>A text about a number of things: English has two forms, Arabic six. The table has it under the second one.</summary>
    public static string P(int number, Filled one, Filled many, string about = "") => Language.IsEnglish ? (number == 1 ? one : many).In(null) : many.In(number, about);

    /// <summary>Marks an English text in a list that is made once. Whoever shows it asks <see cref="T(string, string)"/>.</summary>
    public static string N(string english) => english;

    /// <summary>In capitals, as titles and buttons have it. Turkish has an i with a dot in capitals too, and the capitals of the others know nothing of it.</summary>
    public static string Caps(this string text) => Language.Now.Id == "tr" ? text.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant().Replace("TİDEBREAK", "TIDEBREAK") : text.ToUpper();

    /// <summary>In small letters, for the middle of a line. German keeps the capitals of its nouns.</summary>
    public static string Lower(this string text) => Language.Now.Id switch { "de" => text, "tr" => text.Replace('I', 'ı').Replace('İ', 'i').ToLowerInvariant(), _ => text.ToLower() };

    /// <summary>What was asked for and is not in the table, for the self-test.</summary>
    public static readonly HashSet<string> Missing = [];

    /// <summary>A text with places. The compiler makes it from $"...".</summary>
    [InterpolatedStringHandler]
    public ref struct Filled
    {
        private DefaultInterpolatedStringHandler _plain;
        private readonly StringBuilder? _key;
        private readonly List<string>? _values;

        public Filled(int letters, int places)
        {
            _plain = new(letters, places);
            if (!Language.IsEnglish) (_key, _values) = (new(letters + places * 3), new(places));
        }

        public void AppendLiteral(string text) { if (_key == null) _plain.AppendLiteral(text); else _key.Append(text); }
        // A name that has its own line in the table comes in the language of the player by itself.
        public void AppendFormatted<V>(V value) { if (_key == null) { if (value is string title && MapName.OfCoast(title) is { } coast) _plain.AppendFormatted(coast); else _plain.AppendFormatted(value); } else Add(value is string name ? Shown(name) : value is IFormattable number ? number.ToString(null, CultureInfo.InvariantCulture) : value?.ToString() ?? ""); }
        public void AppendFormatted<V>(V value, string? format) { if (_key == null) _plain.AppendFormatted(value, format); else Add(value is IFormattable number ? number.ToString(format, CultureInfo.InvariantCulture) : value?.ToString() ?? ""); }

        private readonly void Add(string value)
        {
            _key!.Append('{').Append(_values!.Count).Append('}');
            _values.Add(value);
        }

        internal string In(int? number, string about = "")
        {
            if (_key == null) return _plain.ToStringAndClear();
            string key = _key.ToString(), text = key;
            if (about != "" && Language.Table.ContainsKey(key + "#" + about)) key += "#" + about;
            if (Language.Table.TryGetValue(key, out Language.Entry? entry)) text = entry.Forms == null ? entry.Text! : entry.Forms.GetValueOrDefault(number is { } n ? Language.Now.Form(n) : "other") ?? entry.Forms["other"];
            else Missing.Add(key);
            var made = new StringBuilder(text.Length + 16);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '{' && i + 2 < text.Length && text[i + 2] == '}' && text[i + 1] - '0' is >= 0 and < 10 and var place && place < _values!.Count) 
                {
                    string value = _values[place];
                    i += 2;
                    // The signs of a number stay on its sides: +50%, -30%.
                    if (value != "" && char.IsDigit(value[0]) && made.Length > 0 && made[^1] is '+' or '-' && (made.Length == 1 || made[^2] == ' ')) { value = made[^1] + value; made.Length--; }
                    if (value != "" && char.IsDigit(value[^1]) && i + 1 < text.Length && text[i + 1] == '%') { value += "%"; i++; }
                    made.Append(Language.Apart(value));
                }
                else made.Append(text[i]);
            }
            return made.ToString();
        }
    }

    /// <summary>A name that is the same in every language, such as that of a key: nobody looks for it in the table, although "Delete" may stand there.</summary>
    public static string AsIs(string name) => Language.IsEnglish ? name : LeftMark + name;

    /// <summary>So many of so many, "3 / 8". Read from the right that would begin with the 8, so a word stands between them there.</summary>
    public static string Of(IFormattable have, IFormattable all) => Language.Rtl ? T($"{have} of {all}") : AsIs($"{have.ToString(null, CultureInfo.InvariantCulture)} / {all.ToString(null, CultureInfo.InvariantCulture)}"); // no text

    internal const char LeftMark = '\u200E';

    /// <summary>About so many minutes, short. Read from the right, "≈ 15:00" has its sign at the wrong end and is an hour of the afternoon, so it is written out there.</summary>
    public static string About(int minutes) => Language.Rtl ? P(minutes, $"About {minutes} minute", $"About {minutes} minutes") : $"≈ {minutes}:00"; // no text

    /// <summary>What everything goes through that is drawn or stands on a button: names from the data and texts from lists get their translation here.</summary>
    public static string Shown(string text) => Pad.Words(InOwn(text));

    private static string InOwn(string text)
    {
        if (Together.Called.CrestOf(text) >= 0) return text; // a person is called what he wants, also "Join"
        if (MapName.OfCoast(text) is { } coast) return coast;
        if (Language.IsEnglish || text == "") return text;
        if (Language.Table.TryGetValue(text, out Language.Entry? entry) && entry.Text != null) return entry.Text;
        if (Language.Watches && text[0] != LeftMark && !text.Any(Language.IsRight) && text.Any(char.IsLower)) Language.Around.Add(text);
        return Language.Now.Id switch { "zh" or "ja" => Chinese(text), "pt" or "de" => Commas(text, "."), "fr" or "ru" or "uk" => Commas(text, "\u00A0"), "tr" => Share().Replace(Commas(text, "."), "%$1"), _ => text };
    }

    /// <summary>Numbers as Brazil, Turkey and Germany write them, 1.000 and 5,6, or as France, Russia and Ukraine do, 1 000 and 5,6. The number of the version has two digits behind its point and stays.</summary>
    private static string Commas(string text, string between) => !text.Any(char.IsDigit) ? text : Tenths().Replace(Thousands().Replace(text, between), ",");

    // In Turkish the sign stands in front: %50.
    [GeneratedRegex(@"(?<![\d%.,])(\d+(?:[.,]\d+)?)%")]
    private static partial Regex Share();

    [GeneratedRegex(@"(?<=\d),(?=\d{3}(?!\d))")]
    private static partial Regex Thousands();

    [GeneratedRegex(@"(?<=(?<![\d.])\d+)\.(?=\d(?![\d.]))")]
    private static partial Regex Tenths();

    /// <summary>Sentences that were put side by side: in Chinese and Japanese there is no space between them, and the full stop is another one.</summary>
    private static string Chinese(string text)
    {
        if (!text.Contains('.') && !text.Contains("。 ") && !text.Contains("！ ") && !text.Contains("？ ")) return text;
        text = text.Replace("。 ", "。").Replace("！ ", "！").Replace("？ ", "？").Replace(" ...", "……");
        for (int i = text.IndexOf('.'); i >= 0; i = text.IndexOf('.', i + 1))
            if (i > 0 && text[i - 1] is '%' or >= '\u3000' and <= '\u9FFF' && (i + 1 == text.Length || text[i + 1] is ' ' or '\n')) text = text[..i] + "。" + text[(i + 1 < text.Length && text[i + 1] == ' ' ? i + 2 : i + 1)..];
        return text;
    }
}

/// <summary>Which form of a word goes with a number, by the rules of Unicode (CLDR).</summary>
public static class Plural
{
    public static string None(int n) => "other";
    /// <summary>In French and in the Portuguese of Brazil nothing at all counts as one.</summary>
    public static string French(int n) => n is 0 or 1 ? "one" : "other";
    public static string Two(int n) => n == 1 ? "one" : "other";
    /// <summary>Russian and Ukrainian: 1, 21, 31; 2 to 4, 22 to 24; and all others.</summary>
    public static string Slavic(int n) => (n % 100 is >= 11 and <= 14 ? 0 : n % 10) switch { 1 => "one", >= 2 and <= 4 => "few", _ => "many" };
    public static string Arabic(int n) => n switch { 0 => "zero", 1 => "one", 2 => "two", _ => (Math.Abs(n) % 100) switch { >= 3 and <= 10 => "few", >= 11 => "many", _ => "other" } };
}
