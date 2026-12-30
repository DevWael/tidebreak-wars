namespace TidebreakWars.Rules;

// What makes Easy a match for somebody who plays for the first time, builds a little of everything and sends it all with one order. Its units
// and its prices stay those of everybody: it only has fewer of them for a while, and leaves the enemy in peace until it attacks. The numbers come from
// "beginner" of the match tool (docs/first-hour.md). It is so only against a person: two computers would never finish each other like that. Missions,
// survival and the walking island were weighed with the Easy of before and keep it.
public sealed partial class Builder
{
    private const int SmallArmy = 5, FirstParty = 3;                    // strength of its whole army, and of what it sends out: a visit of two or three vehicles is news, and no end
    private const int Slowly = 30 * Second;                             // a factory rests after each unit: what falls in an attack is not there again at once
    private const int FewUntil = 12 * Minute, OneMoreEach = 2 * Minute; // so long its army stays small, and how fast it grows then: whoever does nothing has to lose in the end
    private const int FirstAircraft = 18 * Minute, FirstFarAircraft = 30 * Minute; // a beginner has nothing against them, and one airship took a whole army. On a large coast his army is on the way for minutes, and they catch it there
    private const long LargeCoast = 500_000;                            // mm from base to base
    /// <summary>From when it thinks of a giant and of a weapon of mass destruction: only to end a match that does not end.</summary>
    internal const int GreatThings = 30 * Minute;

    private readonly bool _gentle;

    internal static bool IsGentle(MatchSetup setup, int player) => setup is { Mission: null, AgainstOne: false } && setup.Players[player] is { Computer: BotLevel.Easy } own && setup.Players.Any(p => p.Computer == null && p.Side != own.Side);

    /// <summary>Strength that its army may have besides the usual: none at first, and later more and more.</summary>
    private int Grown => _gentle ? Math.Max(0, _world.Tick - FewUntil) / OneMoreEach : 0;

    /// <summary>Whether a unit is more than it may still have. A single Colossus is twice its whole early army, and nothing of a beginner stops it.</summary>
    private bool IsTooGreat(UnitType unit) => _gentle && !Spreads && unit.Damage > 0 && unit.Cost > (MostStrength - Strength(_mine) + 1) * OneStrong;

    /// <summary>Whether a building of its plan has to wait for later.</summary>
    private bool IsForLater(int type) => _gentle && _world.Types[type].Role == Role.Airfield && _world.Tick < (Far(Base, EnemyHome(Base)) > LargeCoast * LargeCoast ? FirstFarAircraft : FirstAircraft);

    /// <summary>Whether it leaves a place alone that it could explore. Its two hovercraft shoot at what they meet, and so a beginner lost his first extractors before he had an army.</summary>
    private bool KeepsAway(int cell) => _gentle && !IsNear(cell);
}
