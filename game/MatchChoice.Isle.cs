using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The walking island: the player alone against it, on the coast that is made for it. With friends: the table of PLAY TOGETHER. docs/walking-island.md.
public static partial class MatchChoice
{
    /// <summary>The next match is the one against the walking island. It always has bases, and its own coast.</summary>
    public static bool Isle { get; private set; }

    /// <summary>The name of its coast for the tables of the languages: SkerryBay.Title.</summary>
    internal static string Shore => N("Skerry Bay");

    public static void SetIsle() { (_bases, Survival, Harbour, Isle) = (true, false, false, true); Save(); }

    private static MatchSetup Island(ulong seed)
    {
        MatchSetup match = MatchSetup.AgainstIsle(seed, Map, Level, (BotLevel?)null).With(Country, Someone(seed));
        // It lives by the tide, so the sea goes as fast as it does in the rules.
        return Wished(match) with { MapKnown = MapKnown, Weapons = Weapons, UnlimitedMoney = UnlimitedMoney, Sea = SeaSpeed.Normal, Weather = Weather, Hour = Day, Boons = Boons, Giants = Giants };
    }
}
