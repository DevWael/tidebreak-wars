using System.Text.Json.Serialization;
using TidebreakWars.Rules;

namespace TidebreakWars.Conquest;

/// <summary>
/// The last battle. Whoever holds two thirds of the coast has always won the war, but seven more rounds had to be played for it, and
/// the very last one was the smallest of all. So when it has come to that, everybody who is left stands together, and one great
/// battle decides about the rest of the coast. docs/whole-war.md has the measurements.
/// </summary>
public sealed partial class War
{
    /// <summary>With so many regions the war is decided, and the others stand together.</summary>
    public const int Decided = 12;
    /// <summary>When he has lost so much again that he has fewer than this, they go apart, and the war goes on as before.</summary>
    public const int Undecided = 9;
    /// <summary>So many bases stand against him at least. One alone is not a last battle.</summary>
    public const int LeastBases = 2;

    /// <summary>Whether this war ends with a last battle. A war from before that comes to it as soon as the fight that it was left in is over.</summary>
    public bool Ends { get; set; }
    /// <summary>All who are left stand together.</summary>
    public bool Stand { get; set; }
    /// <summary>The next fight, or the one that is going on, is the last battle.</summary>
    public bool IsLast => Stand && !Over;

    /// <summary>Who stands against the player in the last battle: first whoever holds the most.</summary>
    [JsonIgnore] public int[] Standing => [.. Enumerable.Range(1, Powers.Length - 1).Where(Lives).OrderByDescending(Holds).ThenBy(p => p)];

    /// <summary>Who leads each base in the last battle, as numbers of <see cref="Powers"/>. Who is alone has two.</summary>
    [JsonIgnore] public int[] Bases { get { int[] all = Standing; return all.Length == 0 ? [] : [.. Enumerable.Range(0, Math.Max(LeastBases, all.Length)).Select(n => all[n % all.Length])]; } }

    /// <summary>Whoever the player beat last stands on his side in the last battle, or null when nobody has fallen.</summary>
    [JsonIgnore] public int? Comrade => Enumerable.Range(1, Powers.Length - 1).Where(p => !Lives(p)).OrderByDescending(p => Powers[p].FellTo == Player).ThenByDescending(p => Powers[p].Fell).Select(p => (int?)p).FirstOrDefault();

    /// <summary>Who stands at the side of the player: the one he beat last, or somebody of his union who had no part in the war until now.</summary>
    [JsonIgnore] public string Helper
    {
        get
        {
            if (Comrade is { } beaten) return Powers[beaten].Country;
            Union union = Country.Find(Powers[Player].Country)!.Union;
            Country[] free = [.. Country.All.Where(c => Powers.All(p => p.Country != c.Id)).OrderBy(c => c.Union == union ? 0 : 1)];
            Country[] near = [.. free.Where(c => c.Union == union)];
            return (near.Length > 0 ? near : free)[(int)(Seed % (ulong)(near.Length > 0 ? near : free).Length)].Id;
        }
    }

    /// <summary>The country of whoever stood at his side in the last battle, when it is won. Empty in a war from before.</summary>
    public string StoodBy { get; set; } = "";

    /// <summary>What everybody has at the start of it. Twice the usual: the armies are there soon, and it is no longer than other battles.</summary>
    public const int LastMoney = 12_000;

    private void Gather(List<Move>? moves = null)
    {
        bool before = Stand;
        Stand = Ends && !Over && (Holds(Player) >= Decided || Stand && Holds(Player) >= Undecided);
        if (!Stand) return;
        Threat = null; // nobody goes out alone any more
        moves?.RemoveAll(m => m.Kind == MoveKind.Threat);
        if (!before) moves?.Add(new Move(MoveKind.Stand, Standing[0], LastFight().Region, -1, Player));
    }

    /// <summary>It is about all that is left, wherever he points at it. The battle is where the most stand before him.</summary>
    private Fight LastFight()
    {
        int at = Regions.Select(r => r.Number).Where(r => Posts[r].Owner != Player && Regions[r].Beside.Any(b => Posts[b].Owner == Player))
            .OrderByDescending(r => Holds(Posts[r].Owner)).ThenBy(r => Posts[r].Owner).ThenByDescending(r => Posts[r].Army).First();
        return new Fight(at, Regions[at].Beside.Where(b => Posts[b].Owner == Player).MaxBy(b => Posts[b].Army), true, Posts[at].Owner);
    }

    /// <summary>What each base brings: what the regions of its commander give. Whoever leads them has a wall, a tank, money and an airfield besides: when he falls it is over.</summary>
    private Aid[] LastAids(int nth)
    {
        int[] bases = Bases;
        int power = bases[nth], mates = bases.Count(b => b == power);
        if (Skill < 0) return nth == 0 ? Guard[..1] : [];
        IEnumerable<Aid> own = Regions.Where(r => Posts[r.Number].Owner == power).Where((_, n) => n % mates == nth / Standing.Length).Select(r => r.Aid);
        return [.. (nth == 0 ? own.Concat(Guard[..4]) : own).Order()];
    }

    /// <summary>Whoever stands at the side of the player is as good as whoever leads the others: with one level less a third of the battles was lost after half an hour.</summary>
    public BotLevel LevelOfComrade => LevelOfBase(0);
    /// <summary>What the war has come to.</summary>
    public BotLevel LevelNow => (BotLevel)Math.Clamp((Skill + 50) / 100, 0, 3);

    /// <summary>Whoever leads them plays one level better than the war has come to, as in every last region, and the others beside him one level worse. Who has lost on Easy meets nobody better than that.</summary>
    public BotLevel LevelOfBase(int nth) => (BotLevel)Math.Clamp((Skill + 50) / 100 - (nth > 0 ? 1 : Skill < 0 ? 0 : -1), 0, 3);

    /// <summary>The set-up of the last battle: the large map of that part of the coast, everybody who is left on one side, and whatever the game has.</summary>
    private MatchSetup LastSetup(Fight fight, ulong seed)
    {
        Force own = Powers[Player];
        int[] bases = Bases;
        var free = new Queue<int>(Enumerable.Range(0, World.MostPlayers).Where(c => Powers.All(p => p.Colour != c)));
        // They sit in a row around the map: at one end his comrade, then he, then whoever leads the others, so that the first enemy is his. With
        // places far apart half of the battles were not over after 42 minutes.
        const int places = 8;
        int first = (int)(seed >> 9 & 7), way = (seed >> 13 & 1) == 0 ? 1 : places - 1;
        int Seat(int after) => (first + after * way) % places;
        return new MatchSetup(seed,
            StartMoney: LastMoney, Players: [new PlayerSetup(0, Country: own.Country, Colour: own.Colour, Aids: AidsOf(Player, fight.Region), Start: Seat(1)),
                new PlayerSetup(0, LevelOfComrade, Country: Helper, Colour: Comrade is { } beaten ? Powers[beaten].Colour : free.Dequeue(), Start: Seat(0)),
                .. bases.Select((p, n) => new PlayerSetup(1, LevelOfBase(n), Country: Powers[p].Country, Colour: Array.IndexOf(bases, p) == n ? Powers[p].Colour : free.Dequeue(), Aids: LastAids(n), Start: Seat(2 + n)))],
            Map: Regions[fight.Region].Map, Mode: MatchMode.Bases, Sea: Regions[fight.Region].Sea, Landmarks: true, Boons: true, Hour: DayChoice.Changing, War: Mark, Giants: true, Wild: true, Leader: 2,
            Weapons: LevelNow == BotLevel.Easy ? MassWeapons.None : MassWeapons.All);
    }

    /// <summary>What he loses when he loses it: beside whoever leads them, where the fewest stand.</summary>
    public int AtRisk(Fight fight)
    {
        int leads = Standing[0];
        return Regions.Where(r => Posts[r.Number].Owner == Player && r.Beside.Any(b => Posts[b].Owner == leads)).OrderBy(r => Posts[r.Number].Army).ThenBy(r => r.Number).FirstOrDefault()?.Number ?? fight.From;
    }

    /// <summary>Won, and all of the coast is his. Lost, and they take one region back. They still stand there.</summary>
    private void FinishLast(Fight fight, bool won, List<Move> moves)
    {
        int[] all = Standing;
        if (!won)
        {
            int back = AtRisk(fight);
            int from = Regions[back].Beside.Where(b => Posts[b].Owner == all[0]).DefaultIfEmpty(fight.Region).MaxBy(b => Posts[b].Army);
            Powers[all[0]].Won++;
            Take(back, all[0], 1, from, moves);
            return;
        }
        StoodBy = Helper;
        foreach (int power in all) Powers[power].Lost++;
        // It goes on from region to region: one commander after the other as far as the way leads there, and whoever led them falls last.
        var hit = new HashSet<int>();
        int last = -1;
        while (!Over)
        {
            int next = Regions.Select(r => r.Number).Where(r => Posts[r].Owner != Player && Regions[r].Beside.Any(b => Posts[b].Owner == Player))
                .OrderBy(r => Posts[r].Owner == all[0] ? 1 : 0).ThenBy(r => Posts[r].Owner == last ? 0 : 1).ThenByDescending(r => Array.IndexOf(all, Posts[r].Owner)).ThenBy(r => r).First();
            last = Posts[next].Owner;
            Take(next, Player, 1, Regions[next].Beside.First(b => Posts[b].Owner == Player), moves, hit.Add(last) ? MoveKind.Took : MoveKind.Follows);
        }
    }
}
