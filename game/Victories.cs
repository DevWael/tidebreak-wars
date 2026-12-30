using System.Text.Json;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A war for the coast that was won.</summary>
/// <param name="Mark">Which one: a war is written down once, however often its end is looked at.</param>
public sealed record Victory(string Country, BotLevel Level, int Battles, int Won, ulong Mark);

/// <summary>All wars for the coast that the player has won, in wars-won.json in the game's user data folder. The war itself is gone with the next one; this stays.</summary>
public static class Victories
{
    private const string Own = "user://wars-won.json", Test = "user://wars-won-test.json";
    private static string Path => Saves.IsOwn ? Own : Test;
    private static List<Victory>? _all;
    private static string? _read;

    public static IReadOnlyList<Victory> All
    {
        get
        {
            if (_all != null && _read == Path) return _all;
            _read = Path;
            return _all = KeptFile.Read(ProjectSettings.GlobalizePath(Path), Read) ?? [];
        }
    }

    /// <summary>The hardest level on which the coast was won for a country, or null.</summary>
    public static BotLevel? Best(string country) => All.Where(v => v.Country == country).Select(v => (BotLevel?)v.Level).Max();

    public static void Add(War war)
    {
        if (!war.Over || All.Any(v => v.Mark == war.Seed)) return;
        _all!.Add(new Victory(war.Powers[War.Player].Country, (BotLevel)Math.Clamp(war.FirstSkill / 100, 0, 3), war.Wins + war.Losses, war.Wins, war.Seed));
        try { KeptFile.Write(ProjectSettings.GlobalizePath(Path), JsonSerializer.Serialize(_all), true); }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { GD.PushWarning($"The wars that were won could not be written: {problem.Message}"); }
    }

    /// <summary>For the self-test: as when the game starts anew.</summary>
    internal static void Forget() => (_all, _read) = (null, null);
    /// <summary>For the self-test and pictures: nothing was won yet.</summary>
    internal static void Clear() { if (Saves.IsOwn) return; KeptFile.Delete(ProjectSettings.GlobalizePath(Path)); Forget(); }

    private static List<Victory>? Read(string text)
    {
        try { return JsonSerializer.Deserialize<List<Victory>>(text) is { } all && all.All(v => v != null && Country.Find(v.Country) != null && Enum.IsDefined(v.Level)) ? all : null; }
        catch (JsonException) { return null; }
    }
}
