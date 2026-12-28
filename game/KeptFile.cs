using System.Text;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Small files of the player: settings, missions, his choice of match, his name. ConfigFile.Save empties the old file and then writes the new one: when
/// the program ends in between or the disk is full, both are gone. Here the new one is written beside it and takes its place at one blow.
/// </summary>
public static class KeptFile
{
    /// <summary>Writes it. When that is not possible the old file stays as it was.</summary>
    public static bool SaveWhole(this ConfigFile file, string path)
    {
        string whole = ProjectSettings.GlobalizePath(path), fresh = whole + ".new";
        try
        {
            using (var stream = new FileStream(fresh, FileMode.Create, System.IO.FileAccess.Write))
            {
                stream.Write(Encoding.UTF8.GetBytes(file.EncodeToText()));
                stream.Flush(true);
            }
            File.Move(fresh, whole, true);
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Reads it. One that is there and cannot be read is kept as .old, because the next thing written would take its place.</summary>
    public static bool LoadWhole(this ConfigFile file, string path)
    {
        if (file.Load(path) == Error.Ok) return true;
        string whole = ProjectSettings.GlobalizePath(path);
        try { if (File.Exists(whole)) File.Copy(whole, whole + ".old", true); }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { }
        return false;
    }
}
