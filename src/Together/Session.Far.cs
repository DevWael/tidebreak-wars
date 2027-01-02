using System.Net;

namespace TidebreakWars.Together;

// What a session does when friends find each other by a code. Below it lies a carrier that knows the ways, and here stands when it has to look for somebody. docs/far-friends.md
public sealed partial class Session
{
    /// <summary>So long a code is looked for before the page says that there is no way.</summary>
    public const int FarPatience = 20_000;
    private FarCarrier? Far => _carrier as FarCarrier;

    /// <summary>The code of this table, or null when it is one without.</summary>
    public TableCode? Code => Far?.Code;
    /// <summary>Everybody in the house sees this table and may come. Without it only who has the code.</summary>
    public bool Near { get { lock (_door) return Far?.Near ?? true; } set { lock (_door) if (value) Far?.Near = true; else Far?.Shut(); } }
    internal byte[]? HouseSign(ulong question) { lock (_door) return Far?.HouseSign(question); }
    /// <summary>Somebody of this match sits in another house.</summary>
    public bool HasFar { get { lock (_door) return Far?.HasFar ?? false; } }
    /// <summary>What happens on the way to the friends, and what the page may say about it.</summary>
    public FarStage FarStage { get { lock (_door) return Far?.Stage ?? FarStage.Here; } }
    /// <summary>The internet does not know this table: only friends in the house can come.</summary>
    public bool OnlyHouse { get { lock (_door) return Far?.BookIsSilent ?? false; } }
    /// <summary>For the report that a friend can send. No address in full, and no code.</summary>
    public string[] FarReport() { lock (_door) return Far is not { } far ? [] : [.. far.Notes, "", .. far.Report()]; }
    /// <summary>Those of the phone book who have answered.</summary>
    public IPEndPoint[] FarGood() { lock (_door) return [.. Far?.Good ?? []]; }

    /// <summary>Goes to the table with this code, wherever it is.</summary>
    public static Session Join(FarCarrier carrier, Passport me, Settings? settings = null, Func<long>? clock = null, string version = "", ulong? rules = null)
    {
        var session = new Session(carrier, me, settings, clock) { Version = version, Rules = rules ?? Pack.Rules };
        session._knocksSince = session._clock();
        session.Look();
        return session;
    }

    private void TendFar()
    {
        if (Far is not { } far) return;
        far.Leads = _referee != null;
        far.Seeks = _referee != null
            ? Setup == null ? Table?.Chairs.Any(c => c.Kind == ChairKind.Open) == true : !_over && Persons.Any(p => p.Player != Player && p.Presence is Presence.Led or Presence.Away)
            : Stage == Stage.Knocking || _lost >= 0 || _up?.Silence(_clock()) > _settings.Hiccup;
        far.MissesHost = _referee != null && Setup != null && !_over && Persons.Any(p => p.Player != Player && p.Presence is Presence.Led or Presence.Away);
        _referee?.Misses = far.Misses;
    }

    // The host is known as soon as there is a way to him.
    private IPEndPoint? HostAt => Far is { } far ? _hostAt ?? far.Host : _hostAt;

    private bool FarGivesUp(long now)
    {
        if (Far is not { Quiet: false } far || _hostAt != null) return now - _knocksSince > 8000;
        // Who is reached and builds his match answers later.
        if (now - _knocksSince <= FarPatience) return false;
        Note($"no way after {(now - _knocksSince) / 1000} s");
        Refusal = far.Found ? Refusal.NoWay : Refusal.Nobody;
        return true;
    }
}
