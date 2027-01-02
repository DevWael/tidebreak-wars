using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TidebreakWars.Rules;

namespace TidebreakWars.Conquest;

/// <summary>A person who has fought in the war at least once.</summary>
/// <param name="Key">What follows from the key of his passport: with it he is known again next evening, whatever he calls himself.</param>
/// <param name="Colour">His own in every match of this war. No power of the coast has it.</param>
public sealed record Friend(ulong Key, string Name, string Country, int Colour);

/// <summary>What one friend did in a round: units of the enemy that he beat, and his own that he lost.</summary>
/// <param name="Friend">His place in <see cref="Alliance.Friends"/>.</param>
public sealed record Deed(int Friend, int Beaten, int Lost);

/// <summary>A round that was played: where, how it ended, and who was there.</summary>
public sealed record PlayedRound(int Round, int Region, int Enemy, bool Attack, bool Won, Deed[] Deeds);

/// <summary>
/// The war for the coast of up to four friends. The power 0 of the <see cref="War"/> is all of them together: its regions are
/// theirs, and in each round the gifts are dealt out to whoever is there. What the others do is decided by the war as always.
/// Whoever has the same alliance and the same result of a round gets the same alliance after it. docs/war-together.md
/// </summary>
public sealed partial class Alliance
{
    public const int Most = 4, Layout = 1, MostName = 21; // with its crest
    private const int MostFriends = 32, MostRounds = 2000, MostPowers = 5; // with four friends and four powers every one has a colour of his own

    public int Version { get; set; } = Layout;
    public War War { get; set; } = null!;
    public List<Friend> Friends { get; set; } = [];
    public List<PlayedRound> Rounds { get; set; } = [];
    /// <summary>While a round is fought: who plays it, by his place in <see cref="Friends"/>. The order is that of the players in the match.</summary>
    public int[] Here { get; set; } = [];

    /// <summary>Tells this war from every other one.</summary>
    public ulong Id => War.Seed;

    /// <param name="country">Of whoever begins it. The powers of the coast are drawn so that it is not among them.</param>
    public static Alliance Begin(ulong seed, string country, BotLevel level)  => new() { War = War.Begin(seed, country, level) };

    // ---- Who is there ----

    /// <summary>The colours of the powers that are still there. A friend has another one.</summary>
    public bool IsTaken(int colour) => War.Powers.Skip(1).Any(p => p.Fell == 0 && p.Colour == colour);

    /// <summary>A power that is still there has this country. No friend has it too, or nobody could tell their flags apart.</summary>
    public bool IsEnemy(string country) => War.Powers.Skip(1).Any(p => p.Fell == 0 && p.Country == country);

    /// <summary>A war in which nothing has happened yet: a power that has the country of a friend takes another one of its union. Later it keeps what it has.</summary>
    /// <param name="friends">The countries of all who stand around the map.</param>
    /// <returns>This war, or another one in its place.</returns>
    public Alliance WithoutThese(IReadOnlyCollection<string> friends)
    {
        if (Rounds.Count > 0 || War.Round > 1 || War.Fight != null || !friends.Any(IsEnemy)) return this;
        Alliance other = Read(Write())!;
        foreach (Force power in other.War.Powers.Skip(1).Where(p => friends.Contains(p.Country)))
        {
            Union union = Country.Find(power.Country)!.Union;
            Country[] free = [.. Country.All.Where(c => c.Union == union && !friends.Contains(c.Id) && Friends.All(f => f.Country != c.Id) && other.War.Powers.All(p => p.Country != c.Id))];
            if (free.Length > 0) power.Country = free[(int)(War.Seed % (ulong)free.Length)].Id;
        }
        return other;
    }

    public Friend? Known(ulong key) => Friends.Find(f => f.Key == key);

    /// <summary>These play the next round. Whoever is new becomes a friend of the war, and the others are as they are now.</summary>
    private void Enlist(IReadOnlyList<Friend> here)
    {
        Here = new int[here.Count];
        for (int n = 0; n < here.Count; n++)
        {
            int at = Friends.FindIndex(f => f.Key == here[n].Key);
            if (at < 0 && Friends.Count < MostFriends) { at = Friends.Count; Friends.Add(here[n]); }
            // So many have never fought in one war. The last place is given away before the war stops.
            if (at < 0) at = Enumerable.Range(0, Friends.Count).Last(i => here.All(h => h.Key != Friends[i].Key));
            Friends[at] = here[n];
            Here[n] = at;
        }
    }

    // ---- The gifts of a round ----

    /// <summary>
    /// Deals gifts out to so many: one after the other, always to whoever has the fewest, and of these to whoever has the fewest
    /// of this kind. So nobody has two more than another one, and all have different things as far as that is possible.
    /// </summary>
    /// <param name="first">Who comes first when all are equal: another one in each round.</param>
    /// <returns>Who gets each gift.</returns>
    public static int[] Deal(IReadOnlyList<Aid> gifts, int among, int first)
    {
        var to = new int[gifts.Count];
        var all = new int[among];
        var kinds = new int[among, Enum.GetValues<Aid>().Length];
        foreach (int n in Enumerable.Range(0, gifts.Count).OrderBy(n => gifts[n]).ThenBy(n => n))
        {
            int one = Enumerable.Range(0, among).OrderBy(p => all[p]).ThenBy(p => kinds[p, (int)gifts[n]]).ThenBy(p => (p - first % among + among) % among).First();
            to[n] = one;
            all[one]++;
            kinds[one, (int)gifts[n]]++;
        }
        return to;
    }

    /// <summary>Who gets the gift of each region in this round, or -1 where it is not ours.</summary>
    public int[] Dealt(int among)
    {
        Region[] own = [.. Coast.Regions.Where(r => War.Posts[r.Number].Owner == War.Player)];
        int[] to = Deal([.. own.Select(r => r.Aid)], among, War.Round), all = [.. Enumerable.Repeat(-1, Coast.Regions.Length)];
        for (int n = 0; n < own.Length; n++) all[own[n].Number] = to[n];
        return all;
    }

    /// <summary>What each friend brings into a fight.</summary>
    public Aid[][] Gifts(int region, int among)
    {
        int[] to = Dealt(among);
        // What the war adds when it goes badly is not a gift of a region: everybody gets it.
        List<Aid> more = [.. War.AidsOf(War.Player, region)];
        foreach (Region r in Coast.Regions) if (to[r.Number] >= 0) more.Remove(r.Aid);
        return [.. Enumerable.Range(0, among).Select(p => (Aid[])[.. Coast.Regions.Where(r => to[r.Number] == p).Select(r => r.Aid).Concat(more).Order()])];
    }

    /// <summary>What each army of the enemy brings.</summary>
    public Aid[][] EnemyGifts(Fight fight, int armies)
    {
        Aid[] all = War.EnemyAids(fight);
        int[] to = Deal(all, armies, War.Round);
        return [.. Enumerable.Range(0, armies).Select(p => (Aid[])[.. all.Where((_, n) => to[n] == p)])];
    }

    // ---- The match of a round ----

    /// <summary>The enemy sends an army for each friend.</summary>
    public static int ArmiesAgainst(int friends) => friends;

    /// <summary>Somebody with the last word has chosen: these fight there. Until <see cref="Finish"/> nothing else happens.</summary>
    /// <returns>False when nobody can fight there.</returns>
    public bool Choose(int region, IReadOnlyList<Friend> here)
    {
        if (here.Count is 0 or > Most || !War.Choose(region)) return false;
        Enlist(here);
        return true;
    }

    /// <summary>The round breaks off, and the map is as it was.</summary>
    public void CallOff() => (War.Fight, Here) = (null, []);

    /// <summary>The match of the chosen fight. Its players are the friends in the order of <see cref="Here"/>, and then the armies of the enemy.</summary>
    public MatchSetup Setup()
    {
        MatchSetup alone = War.Setup();
        Fight fight = War.Fight!;
        PlayerSetup enemy = alone.Players[1];
        int armies = ArmiesAgainst(Here.Length);
        Aid[][] ours = Gifts(fight.Region, Here.Length), theirs = EnemyGifts(fight, armies);
        PlayerSetup[] friends = [.. Here.Select((f, n) => new PlayerSetup(0, Country: Friends[f].Country, Colour: Friends[f].Colour, Aids: ours[n]))];
        if (War.IsLast) return LastSetup(alone, friends);
        // The first army has the colour of its power on the map. No two players of a match have the same one.
        var free = new Queue<int>(Enumerable.Range(0, World.MostPlayers).Where(c => c != enemy.Colour && friends.All(f => f.Colour != c)));
        return alone with { Map = Coast.Regions[fight.Region].Map, Players = [.. friends, .. Enumerable.Range(0, armies).Select(n => enemy with { Start = null, Colour = n == 0 ? enemy.Colour : free.Dequeue(), Aids = theirs[n] })] };
    }

    /// <summary>What everybody did in the match of the round.</summary>
    public Deed[] DeedsOf(Match match) => [.. Here.Select((f, n) => new Deed(f, match.World.Beaten[n], match.World.Losses[n]))];

    /// <summary>The match of the round is over: the map changes, and the next round begins.</summary>
    /// <param name="mark">Which match it was, as it stands in its set-up. Another one changes nothing.</param>
    public bool Finish(int mark, bool won, Deed[] deeds)
    {
        if (War.Fight is not { } fight || War.Mark != mark) return false;
        if (Rounds.Count < MostRounds) Rounds.Add(new PlayedRound(War.Round, fight.Region, fight.Enemy, fight.Attack, won, deeds));
        War.Finish(won);
        Here = [];
        return true;
    }

    // ---- All rounds together ----

    /// <summary>How often a friend was there, how many of these rounds were won, and what he did in all of them.</summary>
    public (int Rounds, int Won, int Beaten, int Lost) SumOf(int friend)
    {
        (int rounds, int won, int beaten, int lost) = (0, 0, 0, 0);
        foreach (PlayedRound round in Rounds)
            foreach (Deed deed in round.Deeds)
                if (deed.Friend == friend) (rounds, won, beaten, lost) = (rounds + 1, won + (round.Won ? 1 : 0), beaten + deed.Beaten, lost + deed.Lost);
        return (rounds, won, beaten, lost);
    }

    /// <summary>
    /// Two copies of one war have gone apart: some played on without the others. The one in which more was fought counts, a round
    /// of three friends like three rounds of one: so nobody who goes on alone takes an evening away from the others.
    /// </summary>
    public bool IsFurther(Alliance than)
    {
        int here = Rounds.Sum(r => r.Deeds.Length), there = than.Rounds.Sum(r => r.Deeds.Length);
        return here != there ? here > there : War.Round > than.War.Round;
    }

    /// <summary>So many changes of the map are the same in both copies, from the first one on.</summary>
    public int Shared(Alliance other) => War.Story.Zip(other.War.Story).TakeWhile(both => both.First == both.Second).Count();

    /// <summary>The round in which a region was fought for last, or null.</summary>
    public PlayedRound? LastAt(int region) => Rounds.FindLast(r => r.Region == region);

    // ---- The file, and the way over the network ----

    private static readonly JsonSerializerOptions Json = new() { IgnoreReadOnlyProperties = true, MaxDepth = 16 };

    public string Write() => JsonSerializer.Serialize(this, Json);

    /// <summary>The same number means the same war to the last army.</summary>
    public ulong Print() => BitConverter.ToUInt64(SHA256.HashData(Encoding.UTF8.GetBytes(Write())));

    /// <summary>Reads a war together, or null when it is broken, from another version, or makes no sense. It may come from a stranger.</summary>
    public static Alliance? Read(string text)
    {
        Alliance? all;
        try { all = JsonSerializer.Deserialize<Alliance>(text, Json); }
        catch (Exception problem) when (problem is JsonException or NotSupportedException) { return null; }
        return all is { Version: Layout, War: not null } && all.MakesSense() ? all : null;
    }

    private bool MakesSense()
    {
        bool Who(int friend) => friend >= 0 && friend < Friends.Count;
        return War.MakesSense() && War.Version == War.Layout && War.Powers.Length <= MostPowers
            && Friends is { Count: <= MostFriends } && Friends.All(f => f is { Name.Length: > 0 } && f.Name.EnumerateRunes().Count() <= MostName && !f.Name.Any(char.IsControl) && Country.Find(f.Country) != null && f.Colour is >= 0 and < World.MostPlayers) && Friends.DistinctBy(f => f.Key).Count() == Friends.Count
            && Here is { Length: <= Most } && Here.All(Who) && Here.Distinct().Count() == Here.Length && Here.Length > 0 == (War.Fight != null)
            && Rounds is { Count: <= MostRounds } && Rounds.All(r => r is { Deeds.Length: <= Most } && r.Round >= 1 && r.Region >= 0 && r.Region < Coast.Regions.Length && r.Enemy > 0 && r.Enemy < War.Powers.Length && r.Deeds.All(d => d != null && Who(d.Friend) && d is { Beaten: >= 0, Lost: >= 0 }));
    }
}
