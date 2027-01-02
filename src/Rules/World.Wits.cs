namespace TidebreakWars.Rules;

/// <summary>What crews do by themselves since point 30. The match tool can take one of them away from a player, to let the crews of today fight those of yesterday.</summary>
[Flags]
public enum Wit
{
    None = 0,
    /// <summary>A group with an attack-move goes together, tanks in front and guns behind.</summary>
    Together = 1,
    /// <summary>Guns that cannot hit what is close step back from it.</summary>
    StepsBack = 2,
    /// <summary>Nobody stands still under fire that he cannot answer.</summary>
    Answers = 4,
    /// <summary>Whoever stands near a building of his side helps it.</summary>
    Helps = 8,
    /// <summary>The first of a group who meet an enemy that is too strong for them alone wait for the others.</summary>
    Gathers = 16,
    /// <summary>Friends who block each other squeeze past after a moment.</summary>
    Slips = 128,
    /// <summary>Idle units leave the red area of a weapon of mass destruction.</summary>
    StepsOut = 256,
    /// <summary>It takes a place only when that is clearly better, and does not count on friends to draw the fire.</summary>
    Careful = 64,
    /// <summary>Aircraft do not hang over each other, and vehicles of one side leave some space between their hulls.</summary>
    Room = 512,
    /// <summary>A group goes side by side and not in single file.</summary>
    Abreast = 1024,
    /// <summary>Who can cross the water at once waits on the shore for those of his group who need the ebb.</summary>
    Musters = 2048,
    /// <summary>It helps a building from further away: a base is wider than the reach of a gun, and an army stands at one side of it. It also comes home from there when its post is taken.</summary>
    HelpsFar = 4096,
    /// <summary>Who has to wait for the sea does so where no known gun reaches, and goes to the water when it is about to fall.</summary>
    Shelters = 8192,
    /// <summary>Who is shot at while he waits there goes out of the fire once, and comes back in time.</summary>
    LeavesFire = 16384,
    /// <summary>On the last part of the way whoever is far ahead of his group goes slower than the slowest of it, so that the last ones really come up. Not for the computers (Match.cs).</summary>
    Closes = 32768,
    /// <summary>Where it is narrow one goes after the other, and nobody pushes back who is in front of him.</summary>
    Queues = 65536,
    /// <summary>It does what it was told or what its card says, also where a rule once forgot it: docs/drills.md, orders and abilities.</summary>
    Obeys = 131072,
    /// <summary>New vehicles stand in rows in front of their factory, and when the sea comes a slope will do: docs/drills.md, how units stand.</summary>
    Parks = 262144,
    /// <summary>Ships lie at berths, in rows and with water between them: the same page.</summary>
    Berths = 524288,
    /// <summary>They wait on the bank of a river bed, and get the same order again: then they go anyway. Not for computers, which repeat their orders all the time (Match.cs).</summary>
    Insists = 1048576,
    /// <summary>Whoever is ahead of the tanks of his group lets them pass, also when the tanks are the slowest.</summary>
    Passes = 2097152,
    /// <summary>A ship with somebody inside that the sea holds up lands him on the nearest ground, when he is to get out or when it was sent onto dry land. Not for computers, which plan their landings (Match.cs).</summary>
    Lands = 4194304,
    All = ~0,
}

public sealed partial class World
{
    /// <summary>What the crews of each player do by themselves. In the game people have all of it, and Match.cs says what computers do not have. Else only the match tool changes this.</summary>
    internal readonly Wit[] Wits = [.. Enumerable.Repeat(Wit.All, MostPlayers)];

    /// <summary>For pictures of before and now: nobody in this match has that habit any more.</summary>
    public void Unlearn(string habit) { for (int p = 0; p < Wits.Length; p++) Wits[p] &= ~Enum.Parse<Wit>(habit); }

    private bool Has(int i, Wit habit) => (Wits[Player[i]] & habit) != 0;
}
