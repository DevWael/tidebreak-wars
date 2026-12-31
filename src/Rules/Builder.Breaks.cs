namespace TidebreakWars.Rules;

// How an army breaks a base. Whoever is ahead sent thirty of strength at a time against a base of sixty to eighty, and even at the end no more than fifty, while
// a hundred and more stood at home: both lost the same, and what fell was built again. So the size follows what it has seen there. docs/clever.md.
public sealed partial class Builder
{
    private const int MostShare = 65;               // percent of its strength on land that go at once at most: the rest guards the base

    private bool BreaksIn => _many && _grows && !Spreads && Has(Thought.Breaks);

    /// <summary>
    /// With what strength it goes against a base: a quarter more than it has seen there, when it can bring that together and still guard its own.
    /// Otherwise as before, for whoever cannot break a base only disturbs.
    /// </summary>
    internal static int ToBreak(int feared, int own, int before) => feared * 5 / 4 is var needed && needed > before && needed * 100 <= own * MostShare ? needed : before;

    private int OnLand() => Strength(_mine.Where(i => _role[i] is Post.Army or Post.Attacker && _world.Kind[i] != Mover.Ship && !_world.TypeOf(i).Jet));

    /// <summary>Whether those at the assembly go now, although they are fewer than they wanted to be: as long as others are on the way to them it waits longer.</summary>
    private int StormsWhen => BreaksIn && _mine.Any(i => _role[i] == Post.Attacker && _gathers[i] && _world.Order[i] != OrderKind.None) ? Patience : StormsAfter;
}
