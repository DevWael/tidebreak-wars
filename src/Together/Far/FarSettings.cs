using System.Net;
using System.Net.Sockets;

namespace TidebreakWars.Together;

/// <summary>What a way to friends far away may use. The tests have a phone book and routers of their own.</summary>
public sealed record FarSettings
{
    /// <summary>What every match takes that says nothing else. Without roots nobody outside is ever asked.</summary>
    public static FarSettings Usual { get; set; } = new();

    /// <summary>Where the phone book begins: computers that the makers of well known programs keep for everybody.</summary>
    public static readonly string[] Public = ["dht.transmissionbt.com:6881", "router.bittorrent.com:6881", "dht.libtorrent.org:25401", "router.utorrent.com:6881"];

    public string[] Roots { get; init; } = [];
    /// <summary>Those who answered the last time. With them the public ones are hardly needed.</summary>
    public IPEndPoint[] Good { get; init; } = [];
    /// <summary>Whether the router of the house is asked to open a door.</summary>
    public bool AsksRouter { get; init; }
    /// <summary>The addresses of this computer, for the tests.</summary>
    public Func<IEnumerable<IPAddress>>? Own { get; init; }
    /// <summary>The network outside is one on this table: every address may be in it.</summary>
    public bool Everywhere { get; init; }
    /// <summary>Who has typed a code looks in his own house too.</summary>
    public bool CallsHouse { get; init; }
    public int HousePort { get; init; } = HouseCall.Port;
    /// <summary>Hears of everything that goes on beside the game: the program may not end in the middle of it.</summary>
    public Action<Task>? Works { get; init; }
    /// <summary>By this the friends know this game again. Without it a new one is drawn.</summary>
    public FarSelf? Self { get; init; }
    public FarGuests? Guests { get; init; }
    /// <summary>For tests: whoever knocks is let in at once.</summary>
    public bool LetsAllIn { get; init; }
    /// <summary>For tests: what the clock of this computer takes for today.</summary>
    public int? Today { get; init; }
    internal int Port { get; init; }

    internal IPAddress[] Here()
    {
        return [.. (Own?.Invoke() ?? HouseCall.OwnNow()).Distinct().Take(8)];
    }

    /// <summary>Whether somebody far away can have this address. What a stranger tells must not lead into the own house, or to a service that answers with much.</summary>
    internal bool MayBeOutside(IPEndPoint at)
    {
        if (Everywhere) return at.Port > 0;
        if (at.Port < 1024) return false;
        byte[] a = at.Address.GetAddressBytes();
        return at.AddressFamily == AddressFamily.InterNetwork
            ? !HouseCall.IsOfHouse(at.Address) && a[0] is not (0 or >= 224) && !(a[0] == 100 && a[1] is >= 64 and < 128)
            : (a[0] & 0xE0) == 0x20;
    }
}
