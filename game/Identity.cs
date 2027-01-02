using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// Who I am: a name that I have typed, a crest that I have chosen, and a number drawn by chance that brings me back into a match that I have left. It is kept in
/// together.cfg, and the number is never shown. docs/own-name.md
/// </summary>
internal static class Identity
{
    private const string Path = "user://together.cfg";
    private static ulong _key;
    private static string? _name;
    private static int _crest = -1;
    /// <summary>Nothing about the person or the computer is taken for it.</summary>
    private static string First => T("Player");

    /// <summary>What stands in the field.</summary>
    public static string Name { get { Load(); return string.IsNullOrWhiteSpace(_name) ? First : _name!; } }
    /// <summary>The person has never typed a name.</summary>
    public static bool IsNew { get { Load(); return string.IsNullOrWhiteSpace(_name); } }
    /// <summary>Neither a name nor a crest was ever chosen: alone against computers such a person is called by his country, as always.</summary>
    public static bool IsNobody => IsNew && _crest < 0;
    /// <summary>Whoever has not chosen one has one too, drawn by chance with the number, so that two friends seldom have the same.</summary>
    public static int Crest { get { Load(); return Game.Crest.IsThere(_crest) ? _crest : (int)(Passport.PrintOf(_key) % (ulong)Game.Crest.Count); } }
    /// <summary>The name with its crest, as others get it.</summary>
    public static string Called => Together.Called.Of(Name, Crest);
    /// <summary>The colour that I have chosen for my matches.</summary>
    public static Color Colour { get { MatchChoice.Load(); return Sides.CoatOf(MatchChoice.Colour); } }

    public static Passport Passport { get { Load(); return new Passport(Called, _key, MatchChoice.Country) { Named = !IsNew }; } }

    public static void SetName(string name)
    {
        Load();
        _name = Plain(name);
        Save();
    }

    public static void SetCrest(int crest)
    {
        Load();
        _crest = crest;
        Save();
    }

    private static string Plain(string name) => Together.Called.Cut(Together.Called.NameOf(Together.Called.Clean(name, 200)), Together.Called.MostLetters);

    private static void Load()
    {
        if (_key != 0) return;
        var file = new ConfigFile();
        if (file.LoadWhole(Path))
        {
            _name = Plain(file.GetValue("me", "name", "").AsString());
            _crest = file.GetValue("me", "crest", -1).AsInt32();
            _ = ulong.TryParse(file.GetValue("me", "key", "").AsString(), System.Globalization.NumberStyles.HexNumber, null, out _key);
        }
        if (_key != 0) return;
        _key = Passport.New("").Key;
        Save();
    }

    private static void Save()
    {
        var file = new ConfigFile();
        file.SetValue("me", "name", _name ?? "");
        file.SetValue("me", "crest", _crest);
        file.SetValue("me", "key", $"{_key:x16}"); // no text
        if (!file.SaveWhole(Path, true)) GD.PushWarning("The name for matches together could not be saved.");
    }
}

/// <summary>Who of the players is a person, and what he is called: also alone against computers, and in replays and films of it.</summary>
internal static class Persons
{
    /// <summary>In a replay and its film: the names that are kept in it. Null while a match is played.</summary>
    public static IReadOnlyDictionary<int, string>? Kept { get; set; }

    public static string? Of(int player) => Sides.PersonOf(player) ?? (Kept != null ? Kept.GetValueOrDefault(player) : Sides.Persons.Count == 0 && player == Battle.Player && !Identity.IsNobody ? Identity.Called : null);

    /// <summary>For a replay: everybody of a match together, or the one who played alone.</summary>
    public static Dictionary<int, string>? ToKeep(int me) => Kept != null ? null : Sides.Persons.Count > 0 ? new(Sides.Persons) : Identity.IsNobody ? null : new() { [me] = Identity.Called };

    /// <summary>A replay begins: its people have the names of then. Nothing but plain text comes out of a file.</summary>
    public static void Take(Dictionary<int, string>? kept)
    {
        Dictionary<int, string> all = (kept ?? []).ToDictionary(p => p.Key, p => Called.Clean(p.Value, Post.MostName));
        Kept = all;
        if (all.Count > 1) Sides.Persons = all;
    }
}
