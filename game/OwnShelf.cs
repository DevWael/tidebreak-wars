using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

/// <summary>The coasts that the player has drawn. Each is a small text file with its code, and a picture beside it. A match does not need them: the title of its map has the whole drawing.</summary>
internal static class OwnShelf
{
    /// <param name="Id">The name of its file.</param>
    public sealed record Entry(string Id, string Code, Drawing Drawing) { public string Title => OwnCoast.TitleOf(Code); }

    /// <summary>More are not kept in view. Old ones stay on the disk.</summary>
    public const int Most = 400;
    private static string Folder => SelfTest.Started || OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--screens")) ? "user://own-test" : "user://own"; // no text
    private static List<Entry>? _all;
    private static readonly Dictionary<string, Texture2D> _pictures = [];

    /// <summary>The newest first.</summary>
    public static IReadOnlyList<Entry> All
    {
        get
        {
            if (_all != null) return _all;
            var found = new List<(ulong Time, Entry Entry)>();
            foreach (string file in DirAccess.DirExistsAbsolute(Folder) ? DirAccess.GetFilesAt(Folder) : [])
                if (file.EndsWith(".coast") && Whole($"{Folder}/{file}") is ({ } code, { } drawing)) // one from another version stays where it is, and is not shown
                    found.Add((Godot.FileAccess.GetModifiedTime($"{Folder}/{file}"), new Entry(file[..^6], code, drawing)));
            return _all = [.. found.OrderByDescending(f => f.Time).ThenByDescending(f => f.Entry.Id, StringComparer.Ordinal).Take(Most).Select(f => f.Entry)];
        }
    }

    // A drawing from another version cannot be read either, so nothing is moved here.
    private static (string? Code, Drawing? Drawing) Whole(string path)
    {
        foreach (string one in (string[])[path, path + ".copy"]) // no text
            if (Godot.FileAccess.FileExists(one) && Godot.FileAccess.GetFileAsString(one).Trim() is var code && Code.Read(code) is { } drawing) return (code, drawing);
        return (null, null);
    }

    public static Entry? WithTitle(string title) => All.FirstOrDefault(e => e.Title == title);

    /// <summary>A name for a file that is not there yet.</summary>
    public static string NewId()
    {
        string day = Time.GetDatetimeStringFromSystem().Replace(":", "").Replace("-", "");
        for (int n = 0; ; n++) if ($"{day}{(n == 0 ? "" : $"-{n}")}" is var id && !Godot.FileAccess.FileExists($"{Folder}/{id}.coast")) return id;
    }

    /// <summary>Writes a drawing. The old file stays whole until the new one is.</summary>
    /// <returns>Whether it is on the disk.</returns>
    public static bool Save(string id, Drawing drawing, Image? picture)
    {
        _ = All;
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        string code = Code.Write(drawing), path = $"{Folder}/{id}.coast";
        try { KeptFile.Write(ProjectSettings.GlobalizePath(path), code, true); }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { return false; }
        _all!.RemoveAll(e => e.Id == id);
        _all.Insert(0, new Entry(id, code, drawing));
        if (picture != null)
        {
            picture.SaveWebp($"{Folder}/{id}.webp", true, 0.86f);
            _pictures[id] = Handed.Texture(picture);
        }
        else { _pictures.Remove(id); if (Godot.FileAccess.FileExists($"{Folder}/{id}.webp")) DirAccess.RemoveAbsolute($"{Folder}/{id}.webp"); }
        return true;
    }

    public static void Delete(string id)
    {
        foreach (string file in (string[])[$"{Folder}/{id}.coast", $"{Folder}/{id}.coast.copy", $"{Folder}/{id}.webp"]) if (Godot.FileAccess.FileExists(file)) DirAccess.RemoveAbsolute(file);
        _all?.RemoveAll(e => e.Id == id);
        _pictures.Remove(id);
    }

    public static Texture2D? Picture(string id)
    {
        if (_pictures.TryGetValue(id, out Texture2D? known)) return known;
        string path = $"{Folder}/{id}.webp";
        if (!Godot.FileAccess.FileExists(path)) return null;
        var image = new Image();
        if (image.LoadWebpFromBuffer(Godot.FileAccess.GetFileAsBytes(path)) != Error.Ok) return null;
        return _pictures[id] = Handed.Texture(image);
    }

    /// <summary>For the self-test: reads everything from the disk again, or begins with nothing.</summary>
    public static void Again(bool empty = false)
    {
        if (empty) foreach (Entry e in All.ToArray()) Delete(e.Id);
        _all = null;
        _pictures.Clear();
    }
}

/// <summary>A number for every coast that has to be drawn first: its own above 0, and for one that a player has drawn one below 0. <see cref="CoastWork"/> counts with them.</summary>
internal static class CoastKey
{
    private static readonly System.Threading.Lock _door = new();
    private static readonly List<string> _own = [];

    public static int? Of(string? title)
    {
        if (Coast.NumberOf(title) is { } number) return number;
        if (OwnCoast.Of(title) is null) return null;
        lock (_door)
        {
            int at = _own.IndexOf(title!);
            if (at < 0) { at = _own.Count; _own.Add(title!); }
            return -1 - at;
        }
    }

    public static string TitleOf(int key) { if (key > 0) return Coast.TitleOf(key); lock (_door) return _own[-1 - key]; }
}
