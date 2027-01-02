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
    private static string _own = "", _self = "";
    private static bool _keeps;
    private static double _ownAt;
    private static FarGuests _guests = new();
    private static int _saved;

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
            Self = Me(),
            Guests = _guests,
            Works = work => Beside.Knows(work),
        };
        _plays = plays;
    }

    // By it the friends know this game again. It is drawn once, and nobody ever sees it.
    private static FarSelf Me()
    {
        if (FarSelf.From(_self) is { } kept) return kept;
        FarSelf drawn = FarSelf.New();
        _self = drawn.Kept;
        Save();
        return drawn;
    }

    /// <summary>For the self-test: whom this game knows, and whom it has not let in.</summary>
    internal static FarGuests Guests { get => _guests; set { _guests = value; FarSettings.Usual = FarSettings.Usual with { Guests = value }; } }

    /// <summary>Goes to the table of a friend from before, if he has one. No digits are needed.</summary>
    public static FarCarrier To((string Name, TableCode Way) friend) => To(friend.Way);

    /// <summary>Somebody new was let in: he is known from now on.</summary>
    public static void Follow() { if (_guests.Changes != _saved) { _saved = _guests.Changes; Save(); } }

    private static bool _plays;
    private static IPEndPoint[] Kept => [.. _good.Select(g => IPEndPoint.TryParse(g, out IPEndPoint? at) ? at : null).OfType<IPEndPoint>()];

    /// <summary>Everybody in the house sees my table, or only who has the code comes in. Kept for the next time.</summary>
    public static bool Near { get { Load(); return _near; } set { Load(); _near = value; Save(); } }

    private static bool _everybody, _mayWatch, _agreed;
    /// <summary>Anybody may come into my match: docs/open-matches.md. Kept for the next time.</summary>
    public static bool Everybody { get { Load(); return _everybody; } set { Load(); _everybody = value; Save(); } }
    /// <summary>Strangers may look on without an army.</summary>
    public static bool MayWatch { get { Load(); return _mayWatch; } set { Load(); _mayWatch = value; Save(); } }
    /// <summary>The player knows that strangers see his internet address.</summary>
    public static bool Agreed { get { Load(); return _agreed; } set { Load(); _agreed = value; Save(); } }
    /// <summary>The open match that I was in last: I can come back to it.</summary>
    public static ulong LastOpen { get { Load(); return _lastOpen; } set { Load(); _lastOpen = value; Save(); } }
    private static ulong _lastOpen;
    /// <summary>There is a phone book. A test has none, unless it says so.</summary>
    public static bool CanLook => FarSettings.Usual.Roots.Length + FarSettings.Usual.Good.Length > 0;

    /// <summary>The code of the last table, for whoever comes back to it. Empty the next day.</summary>
    public static string Last { get { Load(); return _last; } }
    public static void Keep(TableCode? code) { if (code == null || code.Text == Last) return; _last = code.Text; Save(); }

    /// <summary>The code of my own table. It stays for the evening, and for the next ones when I want that.</summary>
    public static bool Keeps { get { Load(); return _keeps; } }
    public static void KeepOwn(TableCode? code, bool always)
    {
        Load();
        if (code == null || code.Text == _own && always == _keeps) return;
        if (code.Text != _own) _ownAt = Time.GetUnixTimeFromSystem();
        (_own, _keeps) = (code.Text, always);
        Save();
    }
    public static void Forget() { Load(); _own = ""; }

    /// <summary>The key with the code says for a moment that it was copied.</summary>
    public static void Copy(Button key, string code)
    {
        DisplayServer.ClipboardSet(code);
        Label? small = key.GetChildren().OfType<Label>().FirstOrDefault();
        string said = small?.Text ?? key.Text;
        if (said == "" || said == T("Copied").Caps()) return;
        key.CustomMinimumSize = key.Size;
        Say(T("Copied").Caps());
        key.GetTree().CreateTimer(2).Timeout += () => { if (GodotObject.IsInstanceValid(key)) { Say(said); key.CustomMinimumSize = new Vector2(0, key.CustomMinimumSize.Y); } };

        void Say(string words) { if (small != null) small.Text = words; else key.Text = words; }
    }

    private static bool _warm;
    public static void Warm() { if (!_warm) Beside.Run(FarCarrier.Warm); _warm = true; }

    /// <summary>A way for a new table, or to one with a code.</summary>
    public static FarCarrier Table(UdpCarrier way, TableCode? code = null)
    {
        Load();
        code ??= TableCode.Read(_own);
        return new(way, code ?? TableCode.Draw(), Main.HandClock) { Near = Near, Checks = code == null };
    }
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
        ? Session.Join(new FarCarrier(new UdpCarrier(), code, settings: FarSettings.Usual with { Self = null, Guests = null }, knocks: [new IPEndPoint(IPAddress.Loopback, host.Port)]), who, version: Main.Version)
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
        (_everybody, _mayWatch, _agreed) = (file.GetValue("open", "everybody", false).AsBool(), file.GetValue("open", "watch", false).AsBool(), file.GetValue("open", "agreed", false).AsBool());
        _ = ulong.TryParse(file.GetValue("open", "last", "").AsString(), out _lastOpen);
        if (Time.GetUnixTimeFromSystem() - file.GetValue("table", "at", 0.0).AsDouble() < 20 * 3600) _last = file.GetValue("table", "code", "").AsString();
        (_keeps, _ownAt) = (file.GetValue("table", "keeps", false).AsBool(), file.GetValue("table", "ownat", 0.0).AsDouble());
        if (_keeps || Time.GetUnixTimeFromSystem() - _ownAt < 20 * 3600) _own = file.GetValue("table", "own", "").AsString();
        _self = file.GetValue("me", "self", "").AsString();
        _guests = new FarGuests { Circle = file.GetValue("friends", "circle", "").AsString(), Kept = file.GetValue("friends", "known", Array.Empty<string>()).AsStringArray() };
        _good = file.GetValue("book", "good", Array.Empty<string>()).AsStringArray();
    }

    private static void Save()
    {
        if (_forgets) return;
        var file = new ConfigFile();
        file.SetValue("table", "near", _near);
        file.SetValue("open", "everybody", _everybody);
        file.SetValue("open", "watch", _mayWatch);
        file.SetValue("open", "agreed", _agreed);
        file.SetValue("open", "last", $"{_lastOpen}"); // no text
        file.SetValue("table", "code", _last);
        file.SetValue("table", "at", Time.GetUnixTimeFromSystem());
        file.SetValue("table", "own", _own);
        file.SetValue("table", "keeps", _keeps);
        file.SetValue("table", "ownat", _ownAt);
        file.SetValue("me", "self", _self);
        file.SetValue("friends", "known", _guests.Kept);
        file.SetValue("friends", "circle", _guests.Circle);
        file.SetValue("book", "good", _good);
        if (!file.SaveWhole(Path, true)) GD.PushWarning("The last table could not be kept.");
    }
}
