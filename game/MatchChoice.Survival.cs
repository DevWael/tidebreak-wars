using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Survival: the player, alone or with a computer as a friend, against waves. See docs/survival.md.
public static partial class MatchChoice
{
    /// <summary>The next match is one against waves. It always has bases.</summary>
    public static bool Survival { get; private set; }
    /// <summary>How well the friend plays, or null: the player is alone.</summary>
    public static BotLevel? Friend { get; private set; }

    public static void SetSurvival(bool on) { (Survival, Harbour, Isle) = (on, Harbour && !on, Isle && !on); Save(); }
    public static void SetFriend(BotLevel? level) { Friend = level; Save(); }

    /// <summary>The most waves survived on the map of the moment at a level, with the friend and the money of the moment.</summary>
    public static int BestWave(BotLevel level) => Best.WavesOf(Records.Book.Matches, Map, level.ToString(), Friend != null, UnlimitedMoney);

    private static MatchSetup Waves(ulong seed)
    {
        MatchSetup match = MatchSetup.Survive(seed, Map, Level, friend: Friend);
        string enemy = Enemy == Any ? Someone(seed) : Enemy;
        // The friend comes from the own union, and is somebody else.
        Rules.Country[] friends = [.. Rules.Country.All.Where(c => c.Union == Rules.Country.Find(Country)!.Union && c.Id != Country)];
        match = Friend == null ? match.With(Country, enemy) : match.With(Country, friends[seed % (ulong)friends.Length].Id, enemy);
        return Wished(match) with { MapKnown = MapKnown, Weapons = Weapons, UnlimitedMoney = UnlimitedMoney, Sea = Sea, Weather = Weather, Hour = Day, Landmarks = Places && HasPlaces, Boons = Boons, Giants = Giants };
    }
}
