namespace TidebreakWars.Rules;

// What a computer does with the aids of regions (Match.Aids.cs), its own and those of others. Its own things join its army, its
// fleet and its plan by themselves. Only the first minutes need a thought: a base that has just begun falls to three tanks or a
// bomber, and a match of two minutes is fun for nobody. So what the regions gave guards the base first, and who meets somebody
// with tanks or aircraft from a region builds an answer early. Everybody sees on the map of the coast who holds what.
public sealed partial class Builder
{
    private const int GiftsGuard = 5 * Minute;      // so long they stay at home
    private const int GiftsFeared = 8 * Minute;     // and so long others expect them

    private bool? _gifted;

    /// <summary>Whether units that a region gave wait at home for the rest of the army.</summary>
    private bool GuardsWithGifts => _world.Tick < GiftsGuard && (_gifted ??= _match.AidsOf(_player, Aid.Tanks) + _match.AidsOf(_player, Aid.Aircraft) + _match.AidsOf(_player, Aid.Ship) > 0);

    /// <summary>How many regions give an enemy one kind of aid, at most, while that still decides something.</summary>
    private int TheirAids(Aid aid)
    {
        if (_world.Tick >= GiftsFeared) return 0;
        int most = 0;
        for (int p = 0; p < _match.Players.Length; p++) if (_world.SideOf(p) != _side) most = Math.Max(most, _match.AidsOf(p, aid));
        return most;
    }

    /// <summary>
    /// On a big map one extractor after the other would leave it without an army until minute five or six, with the price of three factories in the bank.
    /// So what makes units comes first as soon as it has two extractors and money for more than the next one. Who knows the whole coast finds every vent
    /// in the first minutes: after three it builds what makes units, whatever is in the bank.
    /// </summary>
    private bool FactoryComesFirst => (Me.Money > EnoughForBoth && Count(_extractor) >= 2 || _match.AidsOf(_player, Aid.Sight) > 0 && Count(_extractor) >= VentsAtFirst) && (Count(_hangar) == 0 || Count(_match.Own(_player, Role.Barracks)) == 0);
    private const int EnoughForBoth = 2500; // brine-fire
    private const int VentsAtFirst = 3;

    /// <summary>And its first hovercraft go by what is nearer, a vent or salvage. Otherwise all the salvage of the first minutes would lie there while they drive from vent to vent.</summary>
    private bool TakesTheNearest => _world.Tick < GiftsGuard && _match.AidsOf(_player, Aid.Sight) > 0;

    /// <summary>Whether a lone ship may go and shoot at something that nobody guards. Without a region that gives ships it waits for others.</summary>
    private bool SailsAlone(int size, int danger) => size >= 2 && danger == 0 && _match.AidsOf(_player, Aid.Ship) > 0;
}
