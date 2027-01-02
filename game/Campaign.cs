using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How far the player is with the missions: which he has won, at what level and how fast. It is kept from one mission to the next.</summary>
public static class Campaign
{
    private const string File = "user://missions.cfg", Main = "main"; // no text
    private static ConfigFile? _file;
    private static ConfigFile Kept { get { if (_file == null) { _file = new ConfigFile(); _file.LoadWhole(File); } return _file; } }

    /// <summary>For tests and pictures: other numbers, which are not written down.</summary>
    internal static void Pretend(params (string Mission, BotLevel Level, int Seconds)[] won)
    {
        _file = new ConfigFile();
        foreach ((string mission, BotLevel level, int seconds) in won) Note(mission, level, seconds);
    }

    /// <summary>What each campaign is called, by the id in the files of its missions.</summary>
    public static string NameOf(string campaign) => campaign switch { "nine" => T("Station Nine"), "ten" => T("Station Ten"), "xi" => T("Station Eleven"), "xii" => T("Station Twelve"), "sharp" => T("Sharp battles"), "orders" => T("Field orders"), _ => campaign };

    // ---- The sharp battles: no level, and stars ----

    /// <summary>The stars that somebody has ever won in a battle, one bit for each. They need not come in one go.</summary>
    public static int StarsOf(MissionPlan battle) => Kept.GetValue(battle.Id, "stars", 0).AsInt32() & 7;
    public static int Stars => MissionPlan.Sharp.Sum(b => System.Numerics.BitOperations.PopCount((uint)StarsOf(b)));
    /// <summary>What was new in the last battle that ended, one bit for each star.</summary>
    public static int NewStars { get; private set; }

    /// <summary>For tests and pictures, like <see cref="Pretend"/>.</summary>
    internal static void PretendStars(params (string Battle, int Stars, int Seconds)[] won)
    {
        _file = new ConfigFile();
        foreach ((string battle, int stars, int seconds) in won) { Kept.SetValue(battle, "stars", stars); Note(battle, BotLevel.Medium, seconds); }
    }

    /// <summary>The first battle that was never won, then the first without all three stars, then the first of all.</summary>
    public static MissionPlan NextSharp => MissionPlan.Sharp.FirstOrDefault(b => StarsOf(b) == 0) ?? MissionPlan.Sharp.FirstOrDefault(b => StarsOf(b) != 7) ?? MissionPlan.Sharp[0];

    public static BotLevel Level
    {
        get => (BotLevel)Math.Clamp(Kept.GetValue(Main, "level", (int)BotLevel.Medium).AsInt32(), 0, 3);
        set { Kept.SetValue(Main, "level", (int)value); Write(); }
    }

    /// <summary>The highest level at which a mission was won and the best time there, or null.</summary>
    public static (BotLevel Level, int Seconds)? Won(MissionPlan mission) => !Kept.HasSection(mission.Id) ? null
        : ((BotLevel)Math.Clamp(Kept.GetValue(mission.Id, "level", 0).AsInt32(), 0, 3), Kept.GetValue(mission.Id, "seconds", 0).AsInt32());

    // ---- Missions for two: docs/missions-together.md ----

    /// <summary>As <see cref="Won"/>, for a mission for two. The times of two are not those of one.</summary>
    public static (BotLevel Level, int Seconds)? WonTogether(MissionPlan two) => Won(two);

    /// <summary>Any mission at all. The file is there as soon as one begins, and who broke off his first one is still new.</summary>
    internal static bool HasWon => Kept.GetSections().Any(s => s != Main);

    // Won alone or together: both open the next one.
    private static bool IsPast(MissionPlan mission) => Won(mission) != null || MissionPlan.TwoOf(mission) is { } two && Won(two) != null;

    /// <summary>Open is what the host has open for himself, and what comes after a mission that he has won with a friend.</summary>
    public static bool IsOpenForTwo(MissionPlan two) => two.Before is not { } before || Won(before) != null || IsOpen(MissionPlan.Find(two.Of)!);

    /// <summary>The first one for two that is open and that nobody has won with this player, or the first of all.</summary>
    public static MissionPlan NextForTwo => MissionPlan.Two.FirstOrDefault(m => IsOpenForTwo(m) && Won(m) == null) ?? MissionPlan.Two[0];

    /// <summary>The first one is always open, each other after the one before it is won.</summary>
    public static bool IsOpen(MissionPlan mission) => mission.IsSharp || mission.Number == 1 || MissionPlan.All.FirstOrDefault(m => m.Campaign == mission.Campaign && m.Number == mission.Number - 1) is { } before && IsPast(before);

    /// <summary>The first one that is not won yet, or the last.</summary>
    public static MissionPlan Next => MissionPlan.All.FirstOrDefault(m => !IsPast(m)) ?? MissionPlan.All[^1];

    /// <summary>After a mission that was won.</summary>
    public static void Keep(Battle battle)
    {
        NewStars = 0;
        FieldBook.Keep(battle);
        if (battle is not { Replay: null, Mission: { } mission } || battle.Now.Winner != battle.Side || battle.Match.Setup.Players[Battle.Player].Computer != null || MissionPlan.All.Concat(MissionPlan.Sharp).Concat(MissionPlan.Two).All(m => m.Id != mission.Id)) return;
        if (mission.IsSharp)
        {
            int before = StarsOf(mission), stars = battle.Match.Stars;
            NewStars = stars & ~before;
            Kept.SetValue(mission.Id, "stars", before | stars); // no text
        }
        Note(mission.Id, battle.Match.MissionLevel, battle.Now.Tick / Tide.TicksPerSecond);
        if (!Write()) GD.PushWarning("The missions could not be written down");
    }

    /// <summary>For --earned: as if it had been won.</summary>
    internal static void Earn(string mission, BotLevel level, int seconds, int stars)
    {
        if (stars != 0) Kept.SetValue(mission, "stars", stars); // no text
        Note(mission, level, seconds);
        Write();
    }

    // Another game that is open at the same time may have won something meanwhile, and it stays won.
    private static bool Write()
    {
        var other = new ConfigFile();
        if (other.LoadWhole(File))
            foreach (string mission in other.GetSections().Where(s => s != Main))
            {
                if (other.HasSectionKey(mission, "stars")) Kept.SetValue(mission, "stars", Kept.GetValue(mission, "stars", 0).AsInt32() | other.GetValue(mission, "stars").AsInt32()); // no text
                if (other.HasSectionKey(mission, "seconds")) Note(mission, (BotLevel)other.GetValue(mission, "level", 0).AsInt32(), other.GetValue(mission, "seconds").AsInt32()); // no text
            }
        return Kept.SaveWhole(File, true);
    }

    private static void Note(string mission, BotLevel level, int seconds)
    {
        bool had = Kept.HasSection(mission);
        int before = Kept.GetValue(mission, "level", -1).AsInt32(), best = Kept.GetValue(mission, "seconds", int.MaxValue).AsInt32();
        if (had && before > (int)level || had && before == (int)level && best <= seconds) return;
        Kept.SetValue(mission, "level", (int)level);
        Kept.SetValue(mission, "seconds", seconds);
    }
}
