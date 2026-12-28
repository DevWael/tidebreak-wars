using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How far the player is with the missions: which he has won, at what level and how fast. It is kept from one mission to the next.</summary>
public static class Campaign
{
    private const string File = "user://missions.cfg", Main = "main"; // no text
    private static ConfigFile? _file;
    private static ConfigFile Kept { get { if (_file == null) { _file = new ConfigFile(); _file.Load(File); } return _file; } }

    /// <summary>For tests and pictures: other numbers, which are not written down.</summary>
    internal static void Pretend(params (string Mission, BotLevel Level, int Seconds)[] won)
    {
        _file = new ConfigFile();
        foreach ((string mission, BotLevel level, int seconds) in won) Note(mission, level, seconds);
    }

    /// <summary>What each campaign is called, by the id in the files of its missions.</summary>
    public static string NameOf(string campaign) => campaign switch { "nine" => T("Station Nine"), "ten" => T("Station Ten"), "xi" => T("Station Eleven"), _ => campaign };

    public static BotLevel Level
    {
        get => (BotLevel)Math.Clamp(Kept.GetValue(Main, "level", (int)BotLevel.Medium).AsInt32(), 0, 3);
        set { Kept.SetValue(Main, "level", (int)value); Kept.Save(File); }
    }

    /// <summary>The highest level at which a mission was won and the best time there, or null.</summary>
    public static (BotLevel Level, int Seconds)? Won(MissionPlan mission) => !Kept.HasSection(mission.Id) ? null
        : ((BotLevel)Math.Clamp(Kept.GetValue(mission.Id, "level", 0).AsInt32(), 0, 3), Kept.GetValue(mission.Id, "seconds", 0).AsInt32());

    /// <summary>The first one is always open, each other after the one before it is won.</summary>
    public static bool IsOpen(MissionPlan mission) => mission.Number == 1 || MissionPlan.All.FirstOrDefault(m => m.Campaign == mission.Campaign && m.Number == mission.Number - 1) is { } before && Won(before) != null;

    /// <summary>The first one that is not won yet, or the last.</summary>
    public static MissionPlan Next => MissionPlan.All.FirstOrDefault(m => Won(m) == null) ?? MissionPlan.All[^1];

    /// <summary>After a mission that was won.</summary>
    public static void Keep(Battle battle)
    {
        if (battle is not { Replay: null, Mission: { } mission } || battle.Now.Winner != battle.Side || battle.Match.Setup.Players[Battle.Player].Computer != null || MissionPlan.All.All(m => m.Id != mission.Id)) return;
        Note(mission.Id, battle.Match.MissionLevel, battle.Now.Tick / Tide.TicksPerSecond);
        if (Kept.Save(File) != Error.Ok) GD.PushWarning("The missions could not be written down");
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
