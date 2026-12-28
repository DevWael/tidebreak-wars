namespace TidebreakWars.NewCoast;

/// <summary>What the title of a drawn coast says. It carries the whole drawing as a word (<see cref="Code"/>), so whoever has the title has the coast.</summary>
public static class OwnCoast
{
    /// <summary>
    /// Goes up with every change that makes another land from the same drawing, as Coast.Version does for the numbers, and also whenever Coast.Version goes up, because a drawing can lie on a
    /// new coast. At most 31. A test compares some drawings with what they were.
    /// </summary>
    public const int Version = 1;
    private const string Name = "Own Coast "; // no text

    public static string TitleOf(Drawing drawing) => Name + Code.Write(drawing);
    public static string TitleOf(string code) => Name + code;
    /// <summary>What <see cref="Short"/> says of a drawing without a name.</summary>
    public const string Nameless = "Own Coast"; // no text
    /// <summary>For where there is no room for a drawing: its name, or "Own Coast". Other titles stay.</summary>
    public static string Short(string title) => !IsTitle(title) ? title : Of(title) is { Name.Length: > 0 } drawing ? drawing.Name : Nameless;

    private const string Marked = Name + "#";
    /// <summary>
    /// What stands for the title at the table of a match together: a print of the drawing. The drawing itself comes once, before it, and brings the name. A card
    /// cannot be read as a drawing. Other titles stay.
    /// </summary>
    public static string Card(string title) => !IsTitle(title) || title.StartsWith(Marked, StringComparison.Ordinal) ? title
        : $"{Marked}{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(CodeOf(title))), 0, 8)}";
    /// <summary>The title that a card stands for, when it is the one of this drawing, or null.</summary>
    public static string? Behind(string card, string? title) => title != null && card.StartsWith(Marked, StringComparison.Ordinal) && Card(title) == card ? title : null;
    public static bool IsTitle(string? title) => title?.StartsWith(Name, StringComparison.Ordinal) == true;
    /// <summary>The word in a title.</summary>
    public static string CodeOf(string title) => title[Name.Length..];

    private static readonly Lock _door = new();
    private static readonly List<(string Title, Drawing? Drawing)> _read = [];

    /// <summary>The drawing of a title, or null when it is none that this version can read. The menu asks often, so the last ones are kept.</summary>
    public static Drawing? Of(string? title)
    {
        if (!IsTitle(title)) return null;
        lock (_door)
        {
            int at = _read.FindIndex(r => r.Title == title);
            if (at >= 0) return _read[at].Drawing;
        }
        Drawing? drawing = Code.Read(CodeOf(title!));
        lock (_door)
        {
            _read.Add((title!, drawing));
            if (_read.Count > 64) _read.RemoveAt(0);
        }
        return drawing;
    }

    /// <summary>What somebody has copied: a word alone, or in the middle of a message.</summary>
    public static Drawing? Find(string text)
    {
        foreach (string word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).OrderByDescending(w => w.Length))
            if (Code.Read(word.Trim('"', '\'', '.', ',', ':', '`', '(', ')')) is { } drawing) return drawing;
        // A long word comes in lines from some programs.
        return Code.Read(string.Concat(text.Where(c => !char.IsWhiteSpace(c))));
    }
}
