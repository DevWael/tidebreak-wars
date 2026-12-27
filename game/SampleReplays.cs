using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>Development only: invented replays for pictures and tests, always the same ones. None can be watched: there is no match in them. The replays of the player are never touched.</summary>
internal static class SampleReplays
{
    public static string Folder => ProjectSettings.GlobalizePath(Replays.Test);

    public static void Empty()
    {
        Replays.Use(Replays.Test);
        Replays.Written.Wait();
        if (Directory.Exists(Folder)) foreach (string old in Directory.GetFiles(Folder)) File.Delete(old);
    }

    /// <summary>Puts so many invented replays into the test folder, in the place of all that was there. The fifth is from another version, the last one is damaged, and some are locked.</summary>
    public static void Use(int count)
    {
        Empty();
        var chance = new Random(5);
        string[] own = ["egypt", "germany", "usa", "ukraine", "north-korea"];
        for (int n = count - 1; n >= 0; n--)
        {
            Nation me = Nation.Find(own[n % own.Length])!;
            Nation[] others = [.. Nation.All.Where(o => o.Union != me.Union)];
            int enemies = n % 4 == 2 ? 3 : 1;
            var head = new ReplayHead
            {
                Match = $"sample-{n}", Map = MatchChoice.Open[n % MatchChoice.Open.Length].Title, Mode = n % 7 == 3 ? Record.PlayedMatch.Survival : nameof(MatchMode.Bases), Ticks = Tide.TicksPerSecond * (300 + chance.Next(2400)), Me = 0,
                Result = (ReplayResult)((n + 1) % 3), Players = [new(0, me.Id), .. Enumerable.Range(0, enemies).Select(e => new SavedPlace(e + 1, others[(n + e) % others.Length].Id, ((BotLevel)(n % 4)).ToString()))],
            };
            var tape = new Tape { Setup = MatchSetup.Bases((ulong)n), Ticks = head.Ticks };
            if ((n == 4 ? Replays.NewShelf("another", "0.14") : Replays.Shelf).Keep(head, tape) is { } wrong) GD.PrintErr(wrong);
            if (n is 1 or 6) Replays.Shelf.SetLock(Replays.Shelf.List()[0].File, true);
        }
        if (count > 3) Damage(Replays.Shelf.List()[^1].File, 40);
    }

    public static void Damage(string file, int at)
    {
        string path = Path.Combine(Folder, file);
        DateTime changed = File.GetLastWriteTimeUtc(path);
        byte[] bytes = File.ReadAllBytes(path);
        bytes[at < 0 ? bytes.Length + at : at] ^= 0x55;
        File.WriteAllBytes(path, bytes);
        File.SetLastWriteTimeUtc(path, changed);
    }
}
