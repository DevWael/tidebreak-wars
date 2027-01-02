using System.Text;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Small files of the player: settings, missions, his choice of match, his name. ConfigFile.Save empties the old file and then writes the new one: when
/// the program ends in between or the disk is full, both are gone. Here the new one is written beside it and takes its place at one blow.
/// </summary>
public static class KeptFile
{
    private static readonly HashSet<string> _unread = []; // files that are there and could be neither read nor copied

    /// <summary>For the self-test: stands for a disk that is full.</summary>
    internal static bool Fails { get; set; }

    private static int _failed; // 0 all is well, 1 one could not be written and nobody has told the player, 2 he knows
    /// <summary>One could not be written, and the player has not heard of it. True only once in a run of the program: he can do nothing about each one.</summary>
    internal static bool ToTell => Interlocked.CompareExchange(ref _failed, 2, 1) == 1;
    /// <summary>For the self-test: as if the program had just begun.</summary>
    internal static void ForgetFailure() => _failed = 0;

    /// <summary>Writes it. When that is not possible the old file stays as it was.</summary>
    /// <param name="atOnce">The player has earned what is in it: it has to be on the disk also when the power fails in the next moment, and it is kept twice. That takes a while, so it is not for a slider.</param>
    public static bool SaveWhole(this ConfigFile file, string path, bool atOnce = false)
    {
        string whole = ProjectSettings.GlobalizePath(path);
        try
        {
            if (_unread.Contains(whole)) { SetAside(whole); _unread.Remove(whole); }
            string text = file.EncodeToText();
            Write(whole, atOnce ? SumOf(text) + text : text, atOnce);
            return true;
        }
        catch (Exception problem) when (Expected(problem))
        {
            Interlocked.CompareExchange(ref _failed, 1, 0);
            return false;
        }
    }

    private const string Second = ".copy";

    /// <summary>Puts a text into a file at one blow, so that there is always a whole one. It throws what the disk says.</summary>
    /// <param name="twice">It is on the disk when this comes back, and once more beside it, for the day when one of the two is damaged.</param>
    internal static void Write(string whole, string text, bool twice)
    {
        Put(whole);
        if (twice) try { Put(whole + Second); } catch (Exception problem) when (Expected(problem)) { } // the file itself is there

        void Put(string to)
        {
            string fresh = $"{to}.{Guid.NewGuid():N}.new"; // two games may write at the same time
            try
            {
                using (var stream = new FileStream(fresh, FileMode.CreateNew, System.IO.FileAccess.Write))
                {
                    stream.Write(Encoding.UTF8.GetBytes(text));
                    stream.Flush(twice);
                }
                if (Fails) throw new IOException();
                File.Move(fresh, to, true);
            }
            catch (Exception problem) when (Expected(problem))
            {
                try { File.Delete(fresh); } catch (Exception other) when (Expected(other)) { }
                throw;
            }
        }
    }

    /// <summary>Reads a file that was written twice. When it is damaged it is kept as .old, and the second one takes its place. Null: there is none, or both are damaged.</summary>
    internal static T? Read<T>(string whole, Func<string, T?> read) where T : class
    {
        try
        {
            if (!File.Exists(whole)) return null;
            if (Text(whole) is not { } text) return null; // somebody holds it just now
            if (read(text) is { } found) return found;
            GD.PushWarning($"{Path.GetFileName(whole)} could not be read. It is kept as {Path.GetFileName(whole)}.old");
            File.Move(whole, whole + ".old", true);
            if (Text(whole + Second) is not { } other || read(other) is not { } kept) return null;
            Write(whole, other, false);
            return kept;
        }
        catch (Exception problem) when (Expected(problem)) { GD.PushWarning($"{Path.GetFileName(whole)} could not be read: {problem.Message}"); return null; }
    }

    /// <summary>Deletes a file that was written twice.</summary>
    internal static void Delete(string whole) { File.Delete(whole); File.Delete(whole + Second); }

    /// <summary>
    /// Reads it. One that is there and cannot be read is kept as .old, because the next thing written takes its place; if it was written twice, the second one
    /// counts then. A virus scanner or another game may hold it for a moment, so it asks more than once.
    /// </summary>
    public static bool LoadWhole(this ConfigFile file, string path)
    {
        string whole = ProjectSettings.GlobalizePath(path);
        string? text = Text(whole);
        string? second = File.Exists(whole + Second) ? Text(whole + Second) : null;
        if (text != null && Good(text)) return true;
        bool there = File.Exists(whole);
        try { if (there) SetAside(whole); } catch (Exception problem) when (Expected(problem)) { _unread.Add(whole); }
        if ((there || Directory.Exists(whole)) && second != null && Good(second)) return true;
        file.Clear();
        if (text != null) file.Parse(text.Replace("\0", "")); // what can still be read of it
        return false;

        // A file that is empty or full of zeros can be parsed too. The game never writes one.
        bool Good(string of) { file.Clear(); return !of.Contains('\0') && (of.StartsWith('[') || of.StartsWith(Sum) && of.IndexOf('\n') is var end && SumOf(of[(end + 1)..]) == of[..(end + 1)]) && file.Parse(of) == Error.Ok && file.GetSections().Length > 0; }
    }

    // The first line of a file that is kept twice, a remark for the engine. Without it a number that the disk has changed looks like every other. Files of older versions have none,
    // and begin with the name of a part. Whatever begins in another way was damaged in its first line.
    private const string Sum = "; sum "; // no text
    private static string SumOf(string text) => $"{Sum}{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16]}\n";

    private static string? Text(string whole)
    {
        for (int n = 0; n < 5 && File.Exists(whole); n++)
            try { return File.ReadAllText(whole); } catch (Exception problem) when (Expected(problem)) { Thread.Sleep(50); }
        return null;
    }

    private static void SetAside(string whole) => File.Copy(whole, whole + ".old", true);
    private static bool Expected(Exception problem) => problem is IOException or UnauthorizedAccessException;
}
