using System.Net;

namespace TidebreakWars.Together;

// What a session does when friends find each other by a code. Below it lies a carrier that knows the ways, and here stands when it has to look for somebody. docs/far-friends.md
public sealed partial class Session
{
    /// <summary>So long a code is looked for before the page says that there is no way.</summary>
    public const int FarPatience = 20_000;
    /// <summary>And so long when somebody stands there and does not answer: perhaps his host is just asked whether a friend may help.</summary>
    private const int FarPatienceWhenFound = 45_000;
    private FarCarrier? Far => _carrier as FarCarrier;

    /// <summary>The code of this table, or null when it is one without.</summary>
    public TableCode? Code => Far?.Code is { IsCircle: false } code ? code : null;
    /// <summary>It is known that nobody else has this code, so it can be shown.</summary>
    public bool IsCodeReady { get { lock (_door) return Far?.IsCodeReady ?? false; } }
    public void NewCode() { lock (_door) Far?.NewCode(); }
    /// <summary>Everybody in the house sees this table and may come. Without it only who has the code.</summary>
    public bool Near { get { lock (_door) return Far?.Near ?? true; } set { lock (_door) Far?.Near = value; } }
    internal bool IsSign(ulong question, ReadOnlySpan<byte> shown) { lock (_door) return Far?.IsSign(question, shown) == true; }
    /// <summary>Somebody of this match sits in another house.</summary>
    public bool HasFar { get { lock (_door) return Far?.HasFar ?? false; } }
    /// <summary>What happens on the way to the friends, and what the page may say about it.</summary>
    public FarStage FarStage { get { lock (_door) return Far?.Stage ?? FarStage.Here; } }
    /// <summary>Who waits at my door. They do not hear anything of the table before I have said yes.</summary>
    public FarKnock[] Knocks { get { lock (_door) return _referee != null ? Far?.Knocks ?? [] : []; } }
    public void Answer(FarKnock knock, bool yes) { lock (_door) Far?.Answer(knock.Id, yes); }
    /// <summary>After many times no only known friends may come, until the host opens the door again.</summary>
    public bool OnlyKnown { get { lock (_door) return Far?.OnlyKnown ?? false; } }
    public void OpenAgain() { lock (_door) Far?.OpenAgain(); }
    /// <summary>More than one table has the typed code.</summary>
    public FarTable[] Choices { get { lock (_door) return Far?.Choices ?? []; } }
    public void Choose(FarTable table) { lock (_door) Far?.Choose(table.Id); }
    /// <summary>I have knocked there, and the host has not answered yet.</summary>
    public FarTable? AtDoor { get { lock (_door) return Far?.AtDoor; } }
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

    /// <summary>For tests in one program, which have no phone book: somebody of this computer may have the code.</summary>
    public void KnockAt(int port) { lock (_door) Far?.KnockAt(new IPEndPoint(IPAddress.Loopback, port)); }

    private void TendFar()
    {
        if (Far is not { } far) return;
        if (far.Called == "") far.Called = _me.Named ? _me.Name : Called.Of("", Called.CrestOf(_me.Name));
        far.Leads = _referee != null;
        far.Seeks = _referee != null
            ? Setup == null ? Table?.Chairs.Any(c => c.Kind == ChairKind.Open) == true : !_over && (Persons.Any(p => p.Player != Player && p.Presence is Presence.Led or Presence.Away) || _referee.MayComeLate)
            : Stage == Stage.Knocking || _lost >= 0 || _up?.Silence(_clock()) > _settings.Hiccup;
        TendOpenDoor(far);
        far.MissesHost = !Open && _referee != null && Setup != null && !_over && Persons.Any(p => p.Player != Player && p.Presence is Presence.Led or Presence.Away);
        _referee?.Misses = far.Misses;
        _referee?.Expels = far.SendAway;
        _referee?.Bans = far.Ban;
        _referee?.IsFriend = far.IsFriend;
    }

    // The host is known as soon as there is a way to him.
    private IPEndPoint? HostAt => Far is { } far ? _hostAt ?? far.Host : _hostAt;

    private bool FarGivesUp(long now)
    {
        if (Far is not { Quiet: false } far || _hostAt != null) return now - _knocksSince > 8000;
        if (far.IsRefused) { Refusal = Refusal.NotLetIn; return true; }
        if (far.AtDoor != null || far.Choices.Length > 0) { _knocksSince = now; return false; } // a person is asked
        if (!far.IsReady) _knocksSince = now;
        // Who is reached and builds his match answers later.
        if (now - _knocksSince <= (far.Found ? FarPatienceWhenFound : FarPatience)) return false;
        Note($"no way after {(now - _knocksSince) / 1000} s");
        Refusal = far.Found ? Refusal.NoWay : Refusal.Nobody;
        return true;
    }
}
