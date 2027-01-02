using System.Net;
using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// What the game does around a table with a code: who may come, the code that was typed last, those of the phone book who answered, and the file of notes that a
/// friend can send when it does not work. docs/far-friends.md
/// </summary>
internal static class FarDoor
{
    private const string Path = "user://far.cfg", Notes = "user://together.txt";
    private static bool _loaded, _near = true, _forgets; // a test begins as if nobody had played before, and leaves nothing
    private static string _last = "";
    private static string[] _good = [];

    /// <summary>Only a game that somebody plays asks anybody outside. For a test the phone book is named: --book=ADDRESS:PORT,… --router</summary>
    public static void Begin(string[] arguments)
    {
        _forgets = arguments.Length > 0 && !arguments.Any(a => a.StartsWith("--book=")); // no text
        Load();
        string? book = arguments.FirstOrDefault(a => a.StartsWith("--book="))?[7..]; // no text
        bool plays = arguments.Length == 0;
        FarSettings.Usual = new FarSettings
        {
            Roots = book?.Split(',') ?? (plays ? FarSettings.Public : []),
            Good = plays ? Kept : [],
            AsksRouter = plays || arguments.Contains("--router"), // no text
            CallsHouse = true,
            Works = work => Beside.Knows(work),
        };
        _plays = plays;
    }

    private static bool _plays;
    private static IPEndPoint[] Kept => [.. _good.Select(g => IPEndPoint.TryParse(g, out IPEndPoint? at) ? at : null).OfType<IPEndPoint>()];

    /// <summary>Everybody in the house sees my table, or only who has the code comes in. Kept for the next time.</summary>
    public static bool Near { get { Load(); return _near; } set { Load(); _near = value; Save(); } }

    /// <summary>The code of the last table, for whoever comes back to it. Empty the next day.</summary>
    public static string Last { get { Load(); return _last; } }
    public static void Keep(TableCode? code) { if (code == null || code.Text == Last) return; _last = code.Text; Save(); }

    /// <summary>The key with the code says for a moment that it was copied.</summary>
    public static void Copy(Button key, string code)
    {
        DisplayServer.ClipboardSet(code);
        if (key.Text == "") return;
        string said = key.Text;
        (key.CustomMinimumSize, key.Text, key.Disabled) = (key.Size, T("Copied").Caps(), true);
        key.GetTree().CreateTimer(1.5).Timeout += () => { if (GodotObject.IsInstanceValid(key)) (key.CustomMinimumSize, key.Text, key.Disabled) = (new Vector2(0, key.CustomMinimumSize.Y), said, false); };
    }

    private static bool _warm;
    public static void Warm() { if (!_warm) Beside.Run(FarCarrier.Warm); _warm = true; }

    /// <summary>A way for a new table, or to one with a code.</summary>
    public static FarCarrier Table(UdpCarrier way, TableCode? code = null) => new(way, code ?? TableCode.Draw(), Main.HandClock) { Near = Near };
    public static FarCarrier To(TableCode code, params IPEndPoint[] at) => new(new UdpCarrier(), code, Main.HandClock, knocks: at);

    /// <summary>Goes to a match of the house: its host tells the code to whoever wants to come in.</summary>
    public static async Task<Session> Join(Invitation match)
    {
        TableCode? code = (match.Coded ? await HouseCall.AskCode(match.At) : null) ?? (match.Mine ? TableCode.Read(Last) : null);
        return code == null ? Session.Join(new UdpCarrier(), match.At, Identity.Passport, clock: Main.HandClock, version: Main.Version) : Join(new FarCarrier(new UdpCarrier(), code, Main.HandClock, knocks: [match.At]) { Quiet = true });
    }

    public static Session Join(FarCarrier way) => Session.Join(way, Identity.Passport, clock: Main.HandClock, version: Main.Version);

    /// <summary>The same for the friends of a test, who sit in this program.</summary>
    public static Session Visit(Session host, Passport who) => host.Code is { } code
        ? Session.Join(new FarCarrier(new UdpCarrier(), code, knocks: [new IPEndPoint(IPAddress.Loopback, host.Port)]), who, version: Main.Version)
        : Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Loopback, host.Port), who, version: Main.Version);

    /// <summary>A table is left, or nobody was found: what happened on the way is written down for whoever wants to send it.</summary>
    public static void Write(Session? session)
    {
        if (session?.FarReport() is not { Length: > 0 } lines) return;
        string[] good = [.. session.FarGood().Select(g => g.ToString())];
        if (good.Length > 5)
        {
            _good = [.. good.Take(40)];
            if (_plays) FarSettings.Usual = FarSettings.Usual with { Good = Kept };
            Save();
        }
        using var file = Godot.FileAccess.Open(Notes, Godot.FileAccess.ModeFlags.Write);
        if (file == null) return;
        file.StoreLine($"version {Main.Version}, rules {Pack.Rules:x16}, {OS.GetName()}, {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC, {(session.IsHost ? "host" : "guest")}"); // no text
        foreach (string line in lines.Concat(session.Log.TakeLast(60))) file.StoreLine(line);
    }

    private static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        if (_forgets) return;
        var file = new ConfigFile();
        if (!file.LoadWhole(Path)) return;
        _near = file.GetValue("table", "near", true).AsBool();
        if (Time.GetUnixTimeFromSystem() - file.GetValue("table", "at", 0.0).AsDouble() < 20 * 3600) _last = file.GetValue("table", "code", "").AsString();
        _good = file.GetValue("book", "good", Array.Empty<string>()).AsStringArray();
    }

    private static void Save()
    {
        if (_forgets) return;
        var file = new ConfigFile();
        file.SetValue("table", "near", _near);
        file.SetValue("table", "code", _last);
        file.SetValue("table", "at", Time.GetUnixTimeFromSystem());
        file.SetValue("book", "good", _good);
        if (!file.SaveWhole(Path, true)) GD.PushWarning("The last table could not be kept.");
    }
}
