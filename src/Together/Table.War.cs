using System.Text;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>Where a person at the table of a war points: his flag stands on a region, and his pointer is on a place of the coast.</summary>
/// <param name="Region">The region that he wants, or -1.</param>
/// <param name="X">In m on the coast, as <see cref="Region.X"/>, or -1 when his pointer is not on it.</param>
public readonly record struct Mark(int Chair, int Region, int X, int Y);

// The table of a war for the coast: docs/war-together.md. Up to four friends sit at it, and nobody has to be ready. The match
// follows from the war and from the region that the host has chosen.
public sealed partial record Table
{
    /// <summary>A table with a war on it, and nobody at it yet.</summary>
    public static Table OfWar(Alliance war, Chair host) => new(FrameOf(war), [host with { Kind = ChairKind.Open, Team = 0, Start = -1 }, .. Enumerable.Repeat(new Chair(ChairKind.Open, 0), Alliance.Most - 1)], null, war);

    /// <summary>What everybody sees before a region is chosen. Only its form counts.</summary>
    internal static MatchSetup FrameOf(Alliance war) => new(0, [], Map: Coast.Regions[0].Map, Mode: MatchMode.Bases, Hour: war.War.Hour);

    /// <summary>The persons play in the order of their chairs, and behind them the armies of the enemy.</summary>
    private MatchSetup DealWar(out int[] players)
    {
        int next = 0;
        players = [.. Chairs.Select(c => c.Kind == ChairKind.Person ? next++ : -1)];
        return War!.Setup();
    }
}

public static partial class Post
{
    private const int MostWar = 1 << 16, MostWarText = 1 << 20, MostGifts = 32;

    // What the regions give, and which fight it is. Every other match has one byte for it.
    private static Parcel PutWar(this Parcel to, MatchSetup setup)
    {
        to.Num(setup.War);
        if (setup.War == 0) return to;
        foreach (PlayerSetup player in setup.Players)
        {
            to.Num(player.Aids?.Length ?? 0);
            foreach (Aid aid in player.Aids ?? []) to.Byte((byte)aid);
        }
        return to;
    }

    private static int ReadWar(ref Unpacking from, PlayerSetup[] all)
    {
        int war = from.Num(0);
        for (int n = 0; war != 0 && n < all.Length; n++)
        {
            var aids = new Aid[from.Num(0, MostGifts)];
            for (int k = 0; k < aids.Length; k++) aids[k] = from.One<Aid>();
            all[n] = all[n] with { Aids = aids };
        }
        return war;
    }

    /// <summary>The whole war: it goes once, before the first table or match that needs it.</summary>
    internal static Parcel Put(Alliance war) => new Parcel(Word.War).Bytes(Pack.Small(Encoding.UTF8.GetBytes(war.Write())));

    internal static Alliance ReadAlliance(ref Unpacking from)
    {
        ReadOnlySpan<byte> small = from.Bytes(MostWar);
        if (small.Length < 4 || BitConverter.ToInt32(small) > MostWarText) throw new BadParcelException("The war is too long");
        return Alliance.Read(Encoding.UTF8.GetString(Pack.Large(small))) ?? throw new BadParcelException("Nobody can read this war");
    }

    internal static Parcel Put(this Parcel to, Mark mark) => to.Num(mark.Region).Num(mark.X).Num(mark.Y);
    internal static Mark ReadMark(ref Unpacking from, int chair) => new(chair, from.Num(-1, Coast.Regions.Length - 1), from.Num(-1, Coast.Wide), from.Num(-1, Coast.High));
}
