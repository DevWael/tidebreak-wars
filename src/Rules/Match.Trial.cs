namespace TidebreakWars.Rules;

// The armoury: one tries a unit on a shore, with the rules of every match, but nobody wins and nobody has to build a base first.
public sealed partial class Match
{
    /// <summary>Nobody can win or lose here, and there is always enough power. False in every match.</summary>
    public bool Trial { get; private init; }

    /// <summary>Nobody is there yet: whoever tries something puts it on the ground with <see cref="World.Add"/>.</summary>
    public static Match ForTrial(string? own, string? other)
    {
        var match = new Match(new MatchSetup(7, [new PlayerSetup(0, null, Bonus.None, own), new PlayerSetup(1, null, Bonus.None, other)], Map: MapFile.Armoury.Title, Mode: MatchMode.Bases, UnlimitedMoney: true)) { Trial = true };
        for (int i = 0; i < match.World.Count; i++) match.Take(i);
        match.World.Events.Clear();
        return match;
    }

    /// <summary>Somebody is taken off the ground, without a wreck.</summary>
    public void Take(int unit)
    {
        if (Trial && World.Alive[unit]) World.Remove(unit);
    }
}
