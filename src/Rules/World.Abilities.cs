namespace TidebreakWars.Rules;

// What abilities do besides changing the numbers of their unit. The numbers are in data/game/abilities.csv.
public sealed partial class World
{
    private const int WorkEvery = 10;               // ticks between two steps of a lasting effect

    /// <summary>Whether the ability of a unit works now: a stand that is set up, or a burst that has not run out.</summary>
    public bool IsActive(int i) => Locked[i] ? Tick >= _busyUntil[i] : Tick < _boostUntil[i];

    private void RunAbilities()
    {
        if (Tick % WorkEvery != 0) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || TypeOf(i).Ability.Effect is Effect.None or Effect.Decoys or Effect.Storm or Effect.Magazine or Effect.Raise or Effect.Flare or Effect.SetDown or Effect.Crate or Effect.LetGo or Effect.FireWall || !IsActive(i) || _stunned[i]) continue;
            Ability ability = TypeOf(i).Ability;
            if (ability.Effect == Effect.Mend)
                for (int other = 0; other < Count; other++)
                    if (IsMendable(i, other) && FarFrom(other, X[i], Y[i], ability.Radius) < ability.Radius) Mend(other, ability.Amount * WorkEvery / Tide.TicksPerSecond);
        }
    }

    /// <summary>Whether something is a friend that is damaged and can be repaired. Soldiers are no machines.</summary>
    private bool IsMendable(int i, int other) => Alive[other] && Team[other] == Team[i] && other != i && Kind[other] != Mover.Foot && !IsAboard(other) && Health[other] < TypeOf(other).Health * 100;

    /// <summary>Nobody is there for whom it could do anything: then it stays ready.</summary>
    public bool IsWasted(int i) => TypeOf(i).Ability is var ability && ability.Effect is Effect.Mend or Effect.Decoys && Has(i, Wit.Obeys) && (ability.Effect == Effect.Mend && WorthMending(i, ability.Radius) == 0 || ability.Effect == Effect.Decoys && WorthCopying(i, ability.Radius) == 0);

    /// <summary>What repairs around a unit would be worth, in brine-fire.</summary>
    private long WorthMending(int i, int radius)
    {
        long worth = 0;
        for (int other = 0; other < Count; other++)
            if (IsMendable(i, other) && FarFrom(other, X[i], Y[i], radius) < radius)
                worth += (long)TypeOf(other).Cost * Math.Min(TypeOf(other).Health * 30, TypeOf(other).Health * 100 - Health[other]) / (TypeOf(other).Health * 100);
        return worth;
    }
}
