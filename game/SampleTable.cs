using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Film;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

/// <summary>Development only: a table with a host, three guests and two computers, all in this program, for pictures.</summary>
internal sealed partial class SampleTable : Node
{
    private readonly List<Session> _all = [];
    public Session Host => _all[0];
    public Session Guest => _all[1];

    /// <summary>Everybody sits when this returns.</summary>
    /// <param name="mission">A mission for two: then there is one guest.</param>
    /// <param name="evening">They have played already tonight.</param>
    public static SampleTable Set(string? mission = null, bool evening = false, bool eight = false)
    {
        var table = new SampleTable();
        List<Session> all = table._all;
        var patient = new Together.Settings(Gone: 600_000); // one picture can take many seconds here, and nobody shall leave meanwhile
        Table empty = mission != null ? new StorySide(mission).Table() : TogetherScreen.FirstTable();
        bool survival = empty.Waves != null; // then two guests and a computer
        for (int n = 1; mission == null && n < (survival ? 3 : eight ? 8 : 4); n++) empty.Chairs[n] = new Chair(ChairKind.Open, survival ? 0 : n % 2);
        if (mission != null) { }
        else if (survival) empty.Chairs[3] = new Chair(ChairKind.Computer, 0, "ukraine", 5, Level: BotLevel.Hard); // no text
        else if (!eight) empty.Chairs[4] = new Chair(ChairKind.Computer, 0, "ukraine", 5, Level: BotLevel.Hard); // no text
        if (!survival && !eight && mission == null) empty.Chairs[5] = new Chair(ChairKind.Computer, 1, Level: BotLevel.Hard);
        all.Add(Session.Host(new UdpCarrier(onlyHere: true), Passports[0], empty, patient)); // no text
        if (evening) all[0].Count(Evenings.Now, Tonight(eight));
        foreach ((string name, string _, int colour, int start, bool ready) in (ReadOnlySpan<(string, string, int, int, bool)>)[("Sami", "france", 1, 4, true), ("Lena", "germany", 2, 2, true), ("Mei", "china", 6, 5, false), .. eight ? (ReadOnlySpan<(string, string, int, int, bool)>)[("Karim", "", 3, 1, true), ("Alexandra", "", 4, 3, true), ("Jo", "", 5, 6, true), ("Hamza", "", 7, 7, true)] : []]) // no text
        {
            if (survival && name == "Mei" || mission != null && name != "Sami") continue; // no text
            Session guest = Session.Join(new UdpCarrier(onlyHere: true), new IPEndPoint(IPAddress.Loopback, all[0].Port), Passports.First(p => Called.NameOf(p.Name) == name), patient);
            all.Add(guest);
            table.Until(() => guest.Stage == Phase.Table);
            guest.Wish(guest.Table!.Chairs[guest.Chair] with { Colour = colour, Start = start, Ready = ready });
            table.Until(() => guest.Table!.Chairs[guest.Chair].Ready == ready && (mission != null || guest.Table.Chairs[guest.Chair].Colour == colour));
        }
        if (evening) table.Until(() => all.All(s => s.Evening is { IsEmpty: false }));
        foreach (Session one in all) one.Lands = CoastWork.PrintOf;
        table.Until(() => all.All(s => s.Table!.Chairs.SequenceEqual(all[0].Table!.Chairs)));
        return table;
    }

    private static readonly Passport[] Passports = [Passport.New(Called.Of("Nour", 0), "egypt"), Passport.New(Called.Of("Sami", 7), "france"), Passport.New(Called.Of("Lena", 21), "germany"), Passport.New(Called.Of("Mei", 28), "china"), Passport.New(Called.Of("Karim", 12), "iran"), Passport.New(Called.Of("Alexandra", 4), "russia"), Passport.New(Called.Of("Jo", 15), "ukraine"), Passport.New(Called.Of("Hamza", 19), "usa")]; // no text

    private static readonly int[] Colours = [0, 1, 2, 6, 3, 4, 5, 7];

    /// <summary>An evening of four with five matches.</summary>
    public static Evening Tonight(bool eight = false)
    {
        ulong[] who = [.. Passports.Take(eight ? 8 : 4).Select(p => p.Print)];
        Companion[] friends = [.. Passports.Take(eight ? 8 : 4).Select((p, n) => new Companion(p.Print, p.Name, p.Country, Colours[n]))];
        Played One(Way way, string map, int seconds, params int[] won) => new(way, map, (ulong)seconds, seconds, who, [.. won.Select(n => who[n])]);
        return new Evening(9, Evenings.Now, friends, [One(Way.Versus, "Great Delta", 1310, 0, 2), One(Way.Vents, "Coral Isles", 262, 1, 3), One(Way.Survival, "Storm Coast", 1804, 0, 1, 2, 3), // no text
            One(Way.Harbour, "Ember Island", 1325, 0, 2) with { Peak = new Peak(14_200, (int)TurnKind.GiantFalls, 700_000, 640_000, 9000, who[0]) }, One(Way.Tournament, "Storm Coast", 905, 0),
            .. eight ? (Played[])[One(Way.Versus, "Great Delta", 1500, 1, 3, 5, 7), One(Way.Computers, "Great Delta", 1700, 0, 1, 2, 3, 4, 5, 6, 7), One(Way.Sharp, "Storm Coast", 480, 5), One(Way.Survival, "Storm Coast", 2004), One(Way.Versus, "Storm Coast", 1600, 4, 6, 7)] : []]); // no text
    }

    public void BeginTourney() { Host.SetTourney(true); Until(() => _all.All(s => s.Table!.Tourney != null)); }

    private void Until(Func<bool> done)
    {
        for (int n = 0; n < 2000 && !done(); n++) { foreach (Session one in _all) one.Look(); OS.DelayMsec(1); }
    }

    public override void _Process(double delta) { foreach (Session one in _all) one.Look(); }
    public override void _ExitTree() { foreach (Session one in _all) one.Dispose(); }
}
