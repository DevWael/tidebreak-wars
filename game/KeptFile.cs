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
    /// <param name="atOnce">It has to be on the disk also when the power fails in the next moment. That takes a while, so it is not for a slider.</param>
    public static bool SaveWhole(this ConfigFile file, string path, bool atOnce = false)
    {
        string whole = ProjectSettings.GlobalizePath(path), fresh = $"{whole}.{Guid.NewGuid():N}.new"; // two games may write at the same time
        try
        {
            if (_unread.Contains(whole)) { SetAside(whole); _unread.Remove(whole); }
            using (var stream = new FileStream(fresh, FileMode.CreateNew, System.IO.FileAccess.Write))
            {
                stream.Write(Encoding.UTF8.GetBytes(file.EncodeToText()));
                stream.Flush(atOnce);
            }
            if (Fails) throw new IOException();
            File.Move(fresh, whole, true);
            return true;
        }
        catch (Exception problem) when (Expected(problem))
        {
            try { File.Delete(fresh); } catch (Exception other) when (Expected(other)) { }
            Interlocked.CompareExchange(ref _failed, 1, 0);
            return false;
        }
    }

    /// <summary>
    /// Reads it. One that is there and cannot be read is kept as .old, because the next thing written takes its place. A virus scanner or another game may
    /// hold it for a moment, so it asks more than once.
    /// </summary>
    public static bool LoadWhole(this ConfigFile file, string path)
    {
        string whole = ProjectSettings.GlobalizePath(path);
        string? text = null;
        for (int n = 0; n < 5 && text == null && File.Exists(whole); n++)
            try { text = File.ReadAllText(whole); } catch (Exception problem) when (Expected(problem)) { Thread.Sleep(50); }
        if (text != null && file.Parse(text) == Error.Ok) return true;
        try { if (File.Exists(whole)) SetAside(whole); } catch (Exception problem) when (Expected(problem)) { _unread.Add(whole); }
        return false;
    }

    private static void SetAside(string whole) => File.Copy(whole, whole + ".old", true);
    private static bool Expected(Exception problem) => problem is IOException or UnauthorizedAccessException;
}
