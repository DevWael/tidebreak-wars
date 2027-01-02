using System.Globalization;
using System.Text;

namespace TidebreakWars.Together;

/// <summary>
/// What a person is called: his crest and his name in one text. The crest is its first letter, one that no language has and our own font draws. So it is there
/// wherever the name goes: at the table, in the match, in saves, in replays and in the evening. docs/own-name.md
/// </summary>
public static class Called
{
    /// <summary>A name that somebody types has so many letters at most.</summary>
    public const int MostLetters = 20;
    /// <summary>The place of the first crest among the letters, and how many there may ever be.</summary>
    public const int First = 0xEA00, Room = 0x80;
    private const int MostMarks = 3; // above and below one letter: more of them climb over the lines around it

    private static bool IsCrest(char letter) => letter is >= (char)First and < (char)(First + Room);

    /// <summary>The number of the crest, or -1 for a name from before there were any.</summary>
    public static int CrestOf(string called) => called.Length > 0 && IsCrest(called[0]) ? called[0] - First : -1;
    public static string NameOf(string called) => CrestOf(called) < 0 ? called : called[1..];
    public static string Of(string name, int crest) => crest is < 0 or >= Room ? NameOf(name) : (char)(First + crest) + NameOf(name);

    /// <summary>A plain text on one line, whoever wrote it: nothing that cannot be seen or that turns the words around it, and no crest but one at its start.</summary>
    public static string Clean(string text, int most)
    {
        var clean = new StringBuilder();
        int letters = 0, marks = 0;
        foreach (Rune letter in text.EnumerateRunes())
        {
            if (letters >= most) break;
            UnicodeCategory kind = Rune.GetUnicodeCategory(letter);
            bool crest = letters == 0 && letter.IsBmp && IsCrest((char)letter.Value);
            if (!crest && (kind is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)) continue;
            marks = kind is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark ? marks + 1 : 0;
            if (marks > MostMarks) continue;
            if (letters == 0 && Rune.IsWhiteSpace(letter)) continue;
            clean.Append(letter);
            letters++;
        }
        string all = clean.ToString();
        return CrestOf(all) < 0 ? all.Trim() : all[0] + all[1..].Trim();
    }

    /// <summary>The first letters of a name. No letter is cut in two, also none that is put together from several signs.</summary>
    public static string Cut(string name, int most)
    {
        var parts = StringInfo.GetTextElementEnumerator(name);
        var cut = new StringBuilder();
        for (int letters = 0; parts.MoveNext(); )
        {
            letters += parts.GetTextElement().EnumerateRunes().Count();
            if (letters > most) break;
            cut.Append(parts.GetTextElement());
        }
        return cut.ToString().TrimEnd();
    }

    /// <summary>A name without its last letter, for a plate that is too narrow: a face that is put together from several signs goes as a whole.</summary>
    public static string WithoutLast(string name) => StringInfo.ParseCombiningCharacters(name) is { Length: > 1 } starts ? name[..starts[^1]].TrimEnd() : "";

    /// <summary>Two with the same name could not be told apart when somebody speaks of them, whatever their crests are. The second gets a number.</summary>
    public static string Apart(string called, IEnumerable<string> taken)
    {
        string[] names = [.. taken.Select(NameOf)];
        string name = NameOf(called), own = name;
        for (int n = 2; names.Contains(own, StringComparer.OrdinalIgnoreCase); n++) own = $"{Cut(name, MostLetters - 1 - $"{n}".Length)} {n}";
        return Of(own, CrestOf(called));
    }
}
