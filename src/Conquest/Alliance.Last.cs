using TidebreakWars.Rules;

namespace TidebreakWars.Conquest;

// The last battle of friends: everybody who is left against everybody who is there. docs/whole-war.md
public sealed partial class Alliance
{
    /// <summary>So many bases stand against so many friends: one for each commander who is left, and never fewer than friends.</summary>
    public int BasesAgainst(int friends) => War.IsLast ? Math.Max(War.Bases.Length, friends) : ArmiesAgainst(friends);

    /// <summary>Whether the commander who fell last comes to their side: always, as long as the map has a place for him. Without him friends on Medium won none of thirteen.</summary>
    public bool HasComrade(int friends) => friends + 1 + BasesAgainst(friends) <= World.MostPlayers;

    /// <summary>Who plays each of these bases, as in <see cref="War.LevelOfBase"/>. Whoever leads them is no better than the war has come to when nobody could come to the side of the friends.</summary>
    public BotLevel LevelOfBase(int nth, int friends) => nth == 0 && !HasComrade(friends) ? War.LevelNow : War.LevelOfBase(nth);

    private MatchSetup LastSetup(MatchSetup alone, PlayerSetup[] friends)
    {
        PlayerSetup[] theirs = [.. alone.Players.Where(p => p.Side == 1)];
        PlayerSetup? comrade = HasComrade(friends.Length) ? alone.Players[1] : null;
        var colours = new HashSet<int>(friends.Select(f => f.Colour!.Value));
        int bases = BasesAgainst(friends.Length), places = MapFile.PlacesOf(alone.Map), first = alone.Players[1].Start!.Value, way = (alone.Players[0].Start!.Value - first + places) % places;
        int row = 0;
        int Seat() => (first + row++ * way) % places;
        // In a row around the map, as for one alone: his comrade first.
        PlayerSetup[] helps = comrade == null ? [] : [Dressed(comrade)];
        PlayerSetup[] ours = [.. friends.Select(f => f with { Start = Seat() })];
        return alone with { Leader = ours.Length + helps.Length, Players = [.. ours, .. helps, .. Enumerable.Range(0, bases).Select(n => Dressed(theirs[n % theirs.Length]) with { Computer = LevelOfBase(n, friends.Length), Aids = n < theirs.Length ? theirs[n].Aids : [] })] };

        // The colour of his power on the map, as long as nobody else has it.
        PlayerSetup Dressed(PlayerSetup player)
        {
            int colour = colours.Contains(player.Colour!.Value) ? Enumerable.Range(0, World.MostPlayers).First(c => !colours.Contains(c)) : player.Colour.Value;
            colours.Add(colour);
            return player with { Colour = colour, Start = Seat() };
        }
    }
}
