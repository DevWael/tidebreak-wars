using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>Development only: invented saves for pictures and tests, always the same ones. None can be loaded: there is no match in them. The saves of the player are never touched.</summary>
internal static class SampleSaves
{
    public const string LongName = "Before the landing at the old lighthouse";

    public static string Folder => ProjectSettings.GlobalizePath(Saves.Test);

    /// <summary>Puts so many invented saves into the test folder, in the place of all that was there. The last two are damaged and from another version.</summary>
    /// <param name="shots">Pictures for them. Without any they get those of the menus.</param>
    public static void Use(int count, params byte[][] shots)
    {
        Saves.Use(Saves.Test);
        Saves.Written.Wait();
        if (Directory.Exists(Folder)) foreach (string old in Directory.GetFiles(Folder)) File.Delete(old);
        var chance = new Random(11);
        string[] own = ["egypt", "germany", "usa", "ukraine", "north-korea"], names = ["Before high water", "Fleet ready", LongName, "Second try", "Last stand", "Harbour taken", "All on one card", "The long way round", "First landing"], pictures = ["home", "flood", "ebb", "victory", "above"];
        for (int n = count - 1; n >= 0; n--)
        {
            string country = own[n % own.Length];
            Nation[] others = [.. Nation.All.Where(o => o.Union != Nation.Find(country)!.Union)];
            var kind = n switch { 0 => SaveKind.Auto, 1 => SaveKind.Quick, 4 => SaveKind.Auto, _ => SaveKind.Named };
            var head = new SaveHead
            {
                Name = kind == SaveKind.Named ? n < 9 ? names[n % names.Length] : $"{n} {names[n % names.Length]}" : "", Kind = kind, Match = n is 5 ? "ended" : $"sample-{n / 2}", Map = MatchChoice.Maps[n % MatchChoice.Maps.Length].Title,
                Mode = n % 3 == 1 ? nameof(MatchMode.Vents) : nameof(MatchMode.Bases), Tick = Tide.TicksPerSecond * (300 + chance.Next(2400)), Me = 0, WentBack = n % 4,
                Players = [new(0, country), new(1, others[chance.Next(others.Length)].Id, ((BotLevel)(n % 4)).ToString())],
            };
            // The older of two versions is another shelf.
            SaveShelf shelf = n == count - 1 && count > 2 ? new SaveShelf(Folder, "0.14", "another") : Saves.Shelf;
            if (shelf.Save(head, shots.Length > 0 ? shots[n % shots.Length] : Picture(pictures[n % pictures.Length]), [], []) is { } wrong) GD.PrintErr(wrong);
        }
        if (count > 3) Damage(Saves.Shelf.List()[^2].File, 40);
        if (count > 5) Saves.Shelf.End("ended");
    }

    /// <summary>Changes one byte of a save.</summary>
    /// <param name="at">Where, from the beginning, or from the end when it is less than 0.</param>
    public static void Damage(string file, int at)
    {
        string path = Path.Combine(Folder, file);
        DateTime changed = File.GetLastWriteTimeUtc(path);
        byte[] bytes = File.ReadAllBytes(path);
        bytes[at < 0 ? bytes.Length + at : at] ^= 0x55;
        File.WriteAllBytes(path, bytes);
        File.SetLastWriteTimeUtc(path, changed); // so it keeps its place in the list
    }

    private static byte[] Picture(string name)
    {
        using Image image = GD.Load<Texture2D>($"res://assets/menu/{name}.webp").GetImage();
        if (image.IsCompressed()) image.Decompress();
        image.Convert(Image.Format.Rgb8);
        image.Resize(SavePicture.Wide, SavePicture.High, Image.Interpolation.Lanczos);
        return image.SaveWebpToBuffer(true, 0.75f);
    }
}
