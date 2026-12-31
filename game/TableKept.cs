using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>Friends who have played side by side against computers find their next table like that: so many computers, and as strong. The set-up of a match alone knows nothing of it.</summary>
internal static class TableKept
{
    /// <summary>Empty: nothing is kept, for the self-test.</summary>
    internal static string Path { get; set; } = "user://together-table.cfg"; // no text

    /// <param name="Computers">None: the friends were not all in one team, or against no computer.</param>
    internal readonly record struct Kept(int Computers, BotLevel Level);

    internal static Kept Last
    {
        get
        {
            if (Path == "") return default;
            var file = new ConfigFile();
            return file.LoadWhole(Path) && Enum.TryParse(file.GetValue("table", "level", "").AsString(), out BotLevel level) && Enum.IsDefined(level) ? new(Math.Clamp(file.GetValue("table", "computers", 0).AsInt32(), 0, World.MostPlayers - 2), level) : default;
        }
    }

    /// <summary>When a match begins. Survival, missions and the war have tables of their own.</summary>
    internal static void Keep(Table table)
    {
        if (Path == "" || table is not { Waves: null, Story: null, War: null, Race: null, Running: null } || table.Chairs.Count(c => c.Kind == ChairKind.Person) < 2) return;
        Chair[] computers = [.. table.Chairs.Where(c => c.Kind == ChairKind.Computer)];
        bool side = table.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Team).Distinct().Count() == 1 && computers.Length > 0 && computers.All(c => c.Team != table.Chairs[0].Team);
        Kept now = side ? new(computers.Length, computers[0].Level) : default;
        if (now == Last) return;
        var file = new ConfigFile();
        file.SetValue("table", "computers", now.Computers);
        file.SetValue("table", "level", now.Level.ToString());
        if (!file.SaveWhole(Path)) GD.PushWarning("The table for matches together could not be saved.");
    }
}
