using Godot;

namespace TidebreakWars.Game;

/// <summary>The picture of the greatest moment of a war for the coast: his flag goes up after the last battle. The last page of the war shows it, also a week later. One file, for the war that was won last.</summary>
internal static class WarPicture
{
    public const int Wide = 960, High = 540;
    private const string Own = "user://war-won.webp", Test = "user://war-won-test.webp";
    private static string Path => ProjectSettings.GlobalizePath(Saves.IsOwn ? Own : Test);

    /// <summary>The number of the war whose last battle this is, or nothing.</summary>
    private static ulong? WarOf(Battle battle)
    {
        if (battle.Match.Setup.Leader < 0 || !battle.HasWon || battle.Replay != null || battle.WhatIf) return null;
        if (battle.Together != null) return battle.Together.War?.War.Seed;
        return Conquests.Current is { } war && war.HasMark(battle.Match.Setup.War) ? war.Seed : null;
    }

    /// <summary>Takes it from where the camera stands now. Nobody waits for it.</summary>
    public static async void Take(Battle battle, Camera3D from)
    {
        if (WarOf(battle) is not { } war) return;
        var stamp = new SavePicture(Wide, High, 200_000);
        battle.GetParent().AddChild(stamp); // the battle goes when somebody presses a key
        try { if (await stamp.Take(from) is { Length: > 0 } picture) Keep(war, picture); }
        catch (Exception problem) { GD.PushWarning($"No picture of the victory: {problem.Message}"); }
        finally { if (GodotObject.IsInstanceValid(stamp)) stamp.QueueFree(); }
    }

    /// <summary>The number of the war stands before the picture.</summary>
    public static void Keep(ulong war, byte[] picture)
    {
        string path = Path;
        Beside.Run(() => { try { File.WriteAllBytes(path + ".new", [.. BitConverter.GetBytes(war), .. picture]); File.Move(path + ".new", path, true); } catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { } }); // the page is there without it too
    }

    public static Texture2D? Of(ulong war)
    {
        try
        {
            if (!File.Exists(Path) || new FileInfo(Path).Length is < 40 or > 2_000_000) return null;
            byte[] all = File.ReadAllBytes(Path);
            return BitConverter.ToUInt64(all) == war ? SavePicture.Read(all[8..], Wide, High) : null;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { return null; }
    }
}

/// <summary>The picture in a golden frame, over the whole width of the panel, cut to its height.</summary>
public sealed partial class WarPhoto(Texture2D picture) : Control
{
    public override void _Ready() => (MouseFilter, TextureFilter, Name) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, "Triumph"); // no text

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        // What counts, the flag and the soldiers, is in the middle and below it. The sky can go.
        Vector2 of = picture.GetSize();
        float high = Math.Min(of.Y, of.X * box.Size.Y / box.Size.X);
        DrawTextureRectRegion(picture, box, new Rect2(0, (of.Y - high) * 0.55f, of.X, high));
        DrawRect(box, new Color(Menu.Gold, 0.9f), false, 2);
    }
}
