using System.Net;
using Godot;
using TidebreakWars.Rules;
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
    public static SampleTable Set(string? mission = null)
    {
        var table = new SampleTable();
        List<Session> all = table._all;
        var patient = new Together.Settings(Gone: 600_000); // one picture can take many seconds here, and nobody shall leave meanwhile
        Table empty = mission != null ? new StorySide(mission).Table() : TogetherScreen.FirstTable();
        bool survival = empty.Waves != null; // then two guests and a computer
        for (int n = 1; mission == null && n < (survival ? 3 : 4); n++) empty.Chairs[n] = new Chair(ChairKind.Open, survival ? 0 : n % 2);
        if (mission != null) { }
        else if (survival) empty.Chairs[3] = new Chair(ChairKind.Computer, 0, "ukraine", 5, Level: BotLevel.Hard); // no text
        else empty.Chairs[4] = new Chair(ChairKind.Computer, 0, "ukraine", 5, Level: BotLevel.Hard); // no text
        if (!survival && mission == null) empty.Chairs[5] = new Chair(ChairKind.Computer, 1, Level: BotLevel.Hard);
        all.Add(Session.Host(new UdpCarrier(onlyHere: true), Passport.New("Nour", "egypt"), empty, patient)); // no text
        foreach ((string name, string country, int colour, int start, bool ready) in (ReadOnlySpan<(string, string, int, int, bool)>)[("Sami", "france", 1, 4, true), ("Lena", "germany", 2, 2, true), ("Mei", "china", 6, 5, false)]) // no text
        {
            if (survival && name == "Mei" || mission != null && name != "Sami") continue; // no text
            Session guest = Session.Join(new UdpCarrier(onlyHere: true), new IPEndPoint(IPAddress.Loopback, all[0].Port), Passport.New(name, country), patient);
            all.Add(guest);
            table.Until(() => guest.Stage == Phase.Table);
            guest.Wish(guest.Table!.Chairs[guest.Chair] with { Colour = colour, Start = start, Ready = ready });
            table.Until(() => guest.Table!.Chairs[guest.Chair].Ready == ready && (mission != null || guest.Table.Chairs[guest.Chair].Colour == colour));
        }
        foreach (Session one in all) one.Lands = CoastWork.PrintOf;
        table.Until(() => all.All(s => s.Table!.Chairs.SequenceEqual(all[0].Table!.Chairs)));
        return table;
    }

    private void Until(Func<bool> done)
    {
        for (int n = 0; n < 2000 && !done(); n++) { foreach (Session one in _all) one.Look(); OS.DelayMsec(1); }
    }

    public override void _Process(double delta) { foreach (Session one in _all) one.Look(); }
    public override void _ExitTree() { foreach (Session one in _all) one.Dispose(); }
}
