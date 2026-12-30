using System.Text.Json;
using TidebreakWars.Rules;

namespace TidebreakWars.Conquest;

/// <summary>One of those who fight for the coast. The first is the player.</summary>
public sealed class Force
{
    public string Country { get; set; } = "";
    public int Colour { get; set; }
    /// <summary>Fights in which the player took something from him, and in which he took a region from the player. He remembers both: see Memory.</summary>
    public int Lost { get; set; }
    public int Won { get; set; }
    /// <summary>The round in which his last region fell, or 0, and to whom.</summary>
    public int Fell { get; set; }
    public int FellTo { get; set; } = -1;
}

/// <summary>Who holds a region now, and how many armies of his stand there: 0 to <see cref="War.MostArmies"/>.</summary>
public sealed class Post
{
    public int Owner { get; set; }
    public int Army { get; set; }
}

/// <summary>An attack on a region of the player that comes when the round is over.</summary>
public sealed record Threat(int From, int To);

/// <summary>The match that the player has chosen for this round.</summary>
/// <param name="Attack">He attacks the region, or he defends it.</param>
/// <param name="From">Where the attack comes from.</param>
public sealed record Fight(int Region, int From, bool Attack, int Enemy);

/// <summary>What happened on the map, in the order to show it.</summary>
/// <remarks>
/// Took: a region has a new owner after a fight. Follows: it stood empty beside one that was taken, and goes along. Held: an
/// attack was beaten off. Grew: a new army. Threat: an attack on the player is on its way. Fell: a power has lost everything.
/// Won: the coast is the player's. Stand: all who are left stand together for the last battle.
/// </remarks>
public enum MoveKind : byte { Took, Follows, Held, Grew, Threat, Fell, Won, Stand }

/// <param name="Power">Who did it.</param>
/// <param name="From">Where he came from, or -1.</param>
/// <param name="Other">Whom it was done to, or -1.</param>
public sealed record Move(MoveKind Kind, int Power, int Region, int From = -1, int Other = -1);

/// <summary>A line of the story: a region went from one to another.</summary>
public sealed record Change(int Round, int Region, int From, int To);

/// <summary>What a commander thinks of the player.</summary>
/// <remarks>Last: he stands in the last battle. Fallen: what he says when all is over. Comrade: he was beaten, and stands on the side of the player in the last battle. After: his word on the last page of the war.</remarks>
public enum Memory : byte { New, Lost, LostTwice, Winning, Capital, Last, Fallen, Comrade, After }

/// <summary>
/// The war for the coast: whose region is whose, what the player can do, and what the others do. A round is one match of the
/// player. Everything else is decided by the dice of the war, so the same seed and the same results give the same war. No
/// Godot, no clock. docs/conquest.md has the rules in words and the measurements.
/// </summary>
public sealed partial class War
{
    public const int MostArmies = 3, MostAlong = 4, LeastSkill = -100, Layout = 1;

    public int Version { get; set; } = Layout;
    public ulong Seed { get; set; }
    public ulong Dice { get; set; }
    /// <summary>Counts from 1. In each round the player fights once.</summary>
    public int Round { get; set; } = 1;
    /// <summary>How well the computers play, in 1/100 levels: it follows the player, also below Easy (see AidsOf). And where it began.</summary>
    public int Skill { get; set; }
    public int FirstSkill { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public Force[] Powers { get; set; } = [];
    public Post[] Posts { get; set; } = [];
    /// <summary>Regions with bad weather.</summary>
    public int[] Storms { get; set; } = [];
    public Threat? Threat { get; set; }
    public Fight? Fight { get; set; }
    public List<Change> Story { get; set; } = [];
    /// <summary>What the player has not seen on the map yet.</summary>
    public List<Move> News { get; set; } = [];
    /// <summary>So many changes of <see cref="Story"/> are older than the news. Their round does not tell it: what the others take belongs to the next one already.</summary>
    public int Told => Math.Max(0, Story.Count - News.Count(m => m.Kind is MoveKind.Took or MoveKind.Follows));

    public const int Player = 0;
    private static Region[] Regions => Coast.Regions;

    // ---- What can be asked ----

    public int Holds(int power) => Posts.Count(p => p.Owner == power);
    public bool Lives(int power) => Powers[power].Fell == 0;
    public bool Over => Posts.All(p => p.Owner == Player);
    /// <summary>The last region of a power: a stronger base, and a better commander.</summary>
    public bool IsCapital(int region) => Posts[region].Owner != Player && Holds(Posts[region].Owner) == 1;
    /// <summary>By day, at dusk or at night: it goes on with the rounds, and the light on the map shows it.</summary>
    public DayChoice Hour => HourOf(Round);
    public static DayChoice HourOf(int round) => (round % 4) switch { 3 => DayChoice.Dusk, 0 => DayChoice.Night, _ => DayChoice.Day };
    public bool InStorm(int region) => Storms.Contains(region);

    public bool CanAttack(int region) => !Over && Posts[region].Owner != Player && (IsLast || Regions[region].Beside.Any(b => Posts[b].Owner == Player));
    public bool CanDefend(int region) => Threat is { } threat && threat.To == region;

    /// <summary>Where an attack comes that the player does not meet when he fights for another region, and whether his army there holds. It is certain: the armies decide, and no die.</summary>
    /// <returns>Null when nobody comes, or when he would beat those who come.</returns>
    public (int Region, bool Holds)? Undefended(int region)
    {
        if (Threat is not { } threat || !CanAttack(region) || region == threat.From) return null;
        return (threat.To, Posts[threat.To].Army >= Posts[threat.From].Army || Holds(Player) == 1);
    }

    /// <summary>What the player gets besides a region when he wins there: regions of the same power that stand empty beside it, or that are cut off then. Never his last one.</summary>
    public int[] FallAlong(int region)
    {
        int owner = Posts[region].Owner;
        if (IsLast) return owner == Player ? [] : [.. Regions.Select(r => r.Number).Where(r => r != region && Posts[r].Owner != Player)]; // all or nothing
        if (owner == Player) return CanDefend(region) ? [Threat!.From, .. Follow(Threat.From)] : []; // the army that came from there is beaten
        return Follow(region);
    }

    /// <summary>All that a win there brings.</summary>
    public int[] Gains(int region) => CanAttack(region) ? [region, .. FallAlong(region)] : FallAlong(region);

    private int[] Follow(int region)
    {
        int owner = Posts[region].Owner;
        int left = Math.Min(Holds(owner) - 2, MostAlong); // one falls anyway, and one stays
        if (left <= 0) return [];
        var falls = new List<int>();
        foreach (int b in Regions[region].Beside.Order()) if (falls.Count < left && Posts[b].Owner == owner && Posts[b].Army == 0) falls.Add(b);
        // Who has no neighbour of his own left is cut off, however strong he is.
        foreach (Region r in Regions)
            if (falls.Count < left && r.Number != region && Posts[r.Number].Owner == owner && !falls.Contains(r.Number) && !r.Beside.Any(b => b != region && Posts[b].Owner == owner && !falls.Contains(b))) falls.Add(r.Number);
        return [.. falls];
    }

    /// <summary>What a side brings into a fight. The player has all that his regions give; an enemy what is near, more in his capital, and at least half as much as the player.</summary>
    public Aid[] AidsOf(int power, int region)
    {
        IEnumerable<Aid> all = power == Player ? Regions.Where(r => Posts[r.Number].Owner == Player).Select(r => r.Aid)
            : Regions[region].Beside.Prepend(region).Where(b => Posts[b].Owner == power).Select(b => Regions[b].Aid);
        if (power != Player && Holds(power) == 1) all = all.Concat(Powers.Count(p => p.Fell > 0) switch { 0 => Guard[..2], 1 => Guard[..4], _ => Guard });
        // Nobody plays worse than Easy. Who loses there too gets help, and his enemy comes with less.
        if (Skill < 0) all = power == Player ? all.Concat([Aid.Tanks, Aid.Money, Aid.Walls]) : all.Take(1);
        List<Aid> brings = [.. all];
        // The larger the player is, the more the others gather against him: at least half of what he brings. Otherwise the last matches would be won before they begin.
        if (power != Player && Skill >= 0)
        {
            int half = Enum.GetValues<Aid>().Sum(aid => Math.Min(Match.MostAids, Regions.Count(r => Posts[r.Number].Owner == Player && r.Aid == aid))) / 2;
            for (int n = 0; brings.Count < half && n < 3 * Guard.Length; n++) if (brings.Count(a => a == Guard[n % Guard.Length]) < Match.MostAids) brings.Add(Guard[n % Guard.Length]);
        }
        return [.. brings.Order()];
    }

    // What a capital has besides: the later one comes to it, the more.
    private static readonly Aid[] Guard = [Aid.Walls, Aid.Tanks, Aid.Money, Aid.Aircraft, Aid.Walls, Aid.Tanks];

    /// <summary>Where the enemy of a fight has his base: in the region that is attacked, or in the one from which he comes.</summary>
    private int Seat(Fight fight) => fight.Attack ? fight.Region : fight.From;
    public Aid[] EnemyAids(Fight fight) => IsLast ? [.. Bases.SelectMany((_, n) => LastAids(n)).Order()] : AidsOf(fight.Enemy, Seat(fight));

    /// <summary>How well the enemy plays in a fight.</summary>
    public BotLevel LevelOf(Fight fight) => IsLast ? LevelOfBase(0) : (BotLevel)Math.Clamp((Skill + 50) / 100 + (fight.Attack && IsCapital(fight.Region) ? 1 : 0), 0, 3);

    /// <summary>The fight that comes out of a click on a region, or null.</summary>
    public Fight? FightFor(int region)
    {
        if (IsLast) return Posts[region].Owner == Player ? null : LastFight();
        if (CanDefend(region)) return new Fight(region, Threat!.From, false, Posts[Threat.From].Owner);
        return CanAttack(region) ? new Fight(region, Regions[region].Beside.Where(b => Posts[b].Owner == Player).MaxBy(b => Posts[b].Army), true, Posts[region].Owner) : null;
    }

    /// <summary>What the commander of a power has to say to the player.</summary>
    public Memory MemoryOf(int power) => !Lives(power) ? IsLast && Comrade == power ? Memory.Comrade : Memory.Fallen : IsLast ? Memory.Last : Holds(power) == 1 ? Memory.Capital : Powers[power].Won > Powers[power].Lost ? Memory.Winning : Powers[power].Lost switch { 0 => Memory.New, 1 => Memory.Lost, _ => Memory.LostTwice };

    /// <summary>Tells this fight from every other one, also of another war: it stands in the set-up of its match.</summary>
    public int Mark => (int)(Seed % 9_000_000 + 1) * 200 + Round % 200;

    /// <summary>Every region has land of its own. A war that was begun before that keeps the maps it began with.</summary>
    public bool OwnLands { get; set; }

    /// <summary>Where one alone fights for a region in this war.</summary>
    public string GroundOf(int region) => OwnLands ? Regions[region].Ground : Regions[region].Map;

    /// <summary>The rounds in which the last battle was fought, as <see cref="Mark"/> has them: more than one when it was lost.</summary>
    public List<int> LastRounds { get; set; } = [];

    /// <summary>Whether a match with this mark was one of this war, in whatever round.</summary>
    public bool HasMark(int mark) => mark / 200 == (int)(Seed % 9_000_000 + 1);

    /// <summary>The match of the chosen fight.</summary>
    public MatchSetup Setup()
    {
        Fight fight = Fight ?? throw new InvalidOperationException("nobody has chosen a fight");
        Region region = Regions[fight.Region];
        Force own = Powers[Player], enemy = Powers[fight.Enemy];
        ulong dice = Seed * 0x9E3779B97F4A7C15UL + (ulong)Round;
        ulong seed = Mix(ref dice) >> 1;
        if (IsLast) return LastSetup(fight, seed);
        int here = (int)(seed >> 7 & 1);
        int? Seat(int side) => OwnLands && region.Seats is [_, _] ? region.Seats[side ^ here] - 1 : null; // who sits where changes, so the same region is another match
        return new MatchSetup(seed,
            [new PlayerSetup(0, Country: own.Country, Colour: own.Colour, Aids: AidsOf(Player, fight.Region), Start: Seat(0)), new PlayerSetup(1, LevelOf(fight), Country: enemy.Country, Colour: enemy.Colour, Aids: EnemyAids(fight), Start: Seat(1))],
            Map: GroundOf(fight.Region), Mode: MatchMode.Bases, Sea: region.Sea, Landmarks: true, Boons: true, Weather: InStorm(fight.Region) ? WeatherChoice.Often : WeatherChoice.None, Hour: Hour, War: Mark,
            Weapons: LevelOf(fight) == BotLevel.Easy ? MassWeapons.None : MassWeapons.All); // one missile razes the whole base of a beginner, and then the evening is over
    }

    // ---- What the player does ----

    /// <summary>He chooses where to fight in this round. Until the match is over nothing else happens.</summary>
    public bool Choose(int region)
    {
        if (Fight != null || FightFor(region) is not { } fight) return false;
        Fight = fight;
        return true;
    }

    /// <summary>The match is over. The map changes, the others make their moves, and the next round begins.</summary>
    /// <returns>What happened, in the order to show it. It also stands in <see cref="News"/> until somebody has looked at it.</returns>
    public Move[] Finish(bool won)
    {
        if (Fight is not { } fight) return [];
        var moves = new List<Move>();
        int[] along = won ? FallAlong(fight.Region) : [];
        Force enemy = Powers[fight.Enemy];
        if (won) Wins++; else Losses++;
        // Up a little after a win, down more after a loss: whoever is in trouble soon has it easier.
        Skill = Math.Clamp(Skill + (won ? 16 : -45), Math.Max(LeastSkill, FirstSkill - 200), Math.Min(300, FirstSkill + 130));
        bool last = IsLast;
        if (last) LastRounds.Add(Round % 200);
        if (last) FinishLast(fight, won, moves);
        else if (fight.Attack && won)
        {
            enemy.Lost++;
            Take(fight.Region, Player, 2, fight.From, moves);
            foreach (int empty in along) Take(empty, Player, 1, fight.Region, moves, MoveKind.Follows);
        }
        else if (fight.Attack)
        {
            Posts[fight.Region].Army = Math.Min(MostArmies, Posts[fight.Region].Army + 1);
            moves.Add(new Move(MoveKind.Held, fight.Enemy, fight.Region, fight.From, Player));
        }
        else if (won)
        {
            // His army is beaten, and what it came from lies open.
            moves.Add(new Move(MoveKind.Held, Player, fight.Region, fight.From, fight.Enemy));
            Posts[fight.Region].Army = Math.Min(MostArmies, Posts[fight.Region].Army + 1);
            enemy.Lost++;
            foreach (int open in along) Take(open, Player, 1, open == fight.From ? fight.Region : fight.From, moves, open == fight.From ? MoveKind.Took : MoveKind.Follows);
        }
        else if (Holds(Player) > 1) { enemy.Won++; Take(fight.Region, fight.Enemy, Math.Max(1, Posts[fight.From].Army - 1), fight.From, moves); Posts[fight.From].Army = 1; }
        else moves.Add(new Move(MoveKind.Held, Player, fight.Region, fight.From, fight.Enemy)); // nobody loses his last region
        // Nobody defended where another attack was on its way: the armies on the map decide.
        if (Threat is { } threat && fight.Attack && Posts[threat.To].Owner == Player && Posts[threat.From].Owner != Player)
        {
            int comes = Posts[threat.From].Owner;
            if (Posts[threat.To].Army >= Posts[threat.From].Army || Holds(Player) == 1) { moves.Add(new Move(MoveKind.Held, Player, threat.To, threat.From, comes)); Posts[threat.From].Army = Math.Max(0, Posts[threat.From].Army - 1); }
            else { Powers[comes].Won++; int army = Posts[threat.From].Army; Take(threat.To, comes, Math.Max(1, army - 1), threat.From, moves); Posts[threat.From].Army = army > 2 ? 1 : 0; }
        }
        (Threat, Fight) = (null, null);
        Round++;
        Ends = true;
        Gather(moves);
        if (Over) moves.Add(new Move(MoveKind.Won, Player, fight.Region));
        else if (!Stand) // else they stand where they are
        {
            Recruit(moves);
            foreach (int power in Order()) if (Lives(power)) Act(power, moves);
            MoveStorms();
        }
        News = moves;
        return [.. moves];
    }

    private void Take(int region, int power, int army, int from, List<Move> moves, MoveKind kind = MoveKind.Took)
    {
        int before = Posts[region].Owner;
        (Posts[region].Owner, Posts[region].Army) = (power, army);
        Story.Add(new Change(Round, region, before, power));
        moves.Add(new Move(kind, power, region, from, before));
        if (before == Player || Holds(before) > 0) return;
        (Powers[before].Fell, Powers[before].FellTo) = (Round, power);
        moves.Add(new Move(MoveKind.Fell, power, region, from, before));
    }

    // ---- What the others do ----

    /// <summary>Who holds many regions cannot be everywhere: the player gets an army in each round, the others in every second one, and after six rounds in every third.</summary>
    private void Recruit(List<Move> moves)
    {
        for (int power = 0; power < Powers.Length; power++)
        {
            if (!Lives(power) || power != Player && (Round + power) % (Round > 6 ? 3 : 2) != 0) continue;
            int[] borders = [.. Regions.Where(r => Posts[r.Number].Owner == power && Posts[r.Number].Army < MostArmies && r.Beside.Any(b => Posts[b].Owner != power)).Select(r => r.Number)];
            if (borders.Length == 0) continue;
            // The player where the fewest stand against the most. The others gather for an attack, and what lies behind stays empty.
            int place = borders.MaxBy(r => (Regions[r].Beside.Where(b => Posts[b].Owner != power).Max(b => Posts[b].Army) - (power == Player ? Posts[r].Army : 0)) * 8 + (power != Player && Posts[r].Army > 0 ? 20 : 0) + Throw(12));
            Posts[place].Army++;
            moves.Add(new Move(MoveKind.Grew, power, place));
        }
    }

    /// <summary>A power looks for the best attack from where it is strong. Not every round.</summary>
    private void Act(int power, List<Move> moves)
    {
        if (Throw(100) < 8) return;
        int most = Enumerable.Range(0, Powers.Length).Max(Holds), best = -1, from = -1, least = 0;
        foreach (Region home in Regions)
        {
            if (Posts[home.Number].Owner != power || Posts[home.Number].Army < 2) continue;
            foreach (int next in home.Beside)
            {
                int owner = Posts[next].Owner;
                if (owner == power || owner == Player && (Threat != null || Holds(Player) == 1)) continue;
                int worth = 10 + (Posts[home.Number].Army - Posts[next].Army) * 9 + Throw(16)
                    + (Holds(owner) == most ? 6 : 0)            // against the largest, whoever it is
                    + (owner == Player ? 3 + 2 * Math.Min(3, Powers[power].Lost) : 0) // he has not forgotten
                    - (owner != Player && Holds(owner) == 1 ? 8 : 0); // a capital is hard
                if (worth > least) (best, from, least) = (next, home.Number, worth);
            }
        }
        if (best < 0) return;
        if (Posts[best].Owner == Player) { Threat = new Threat(from, best); moves.Add(new Move(MoveKind.Threat, power, best, from, Player)); return; }
        int strong = Posts[from].Army, weak = Posts[best].Army + (IsCapital(best) ? 1 : 0), victim = Posts[best].Owner;
        if (strong * 2 + Throw(4) > weak * 2 + Throw(4)) { Take(best, power, Math.Max(1, strong - 1), from, moves); Posts[from].Army = 0; }
        else { Posts[from].Army = Math.Max(0, strong - 2); Posts[best].Army = Math.Max(0, Posts[best].Army - 1); moves.Add(new Move(MoveKind.Held, victim, best, from, power)); }
    }

    private int[] Order()
    {
        int[] order = [.. Enumerable.Range(1, Powers.Length - 1)];
        for (int n = order.Length - 1; n > 0; n--) { int other = Throw(n + 1); (order[n], order[other]) = (order[other], order[n]); }
        return order;
    }

    private void MoveStorms()
    {
        for (int n = 0; n < Storms.Length; n++) if (Throw(3) > 0) Storms[n] = Regions[Storms[n]].Beside is var beside ? beside[Throw(beside.Length)] : 0;
    }

    // ---- How it begins ----

    /// <summary>So many countries can stand against the player.</summary>
    public const int MostEnemies = 4;

    /// <param name="enemies">How many there are against the player, or 0: chance says so, two to four.</param>
    public static War Begin(ulong seed, string country, BotLevel level, int colour = 0, int enemies = 0)
    {
        var war = new War { Seed = seed, Dice = seed * 0xD6E8FEB86659FD93UL + 77, Skill = (int)level * 100, FirstSkill = (int)level * 100, OwnLands = true, Ends = true };
        for (int n = 0; n < 3; n++) war.Throw(2);
        if (enemies == 0) enemies = war.Throw(6) switch { 0 => 2, < 4 => 3, _ => 4 };
        // Most of them are of the other union, as in every match, but not all: here everybody fights for himself.
        Country own = Country.Find(country) ?? Country.All[0];
        List<Country> others = [.. Country.All.Where(c => c.Union != own.Union)], friends = [.. Country.All.Where(c => c.Union == own.Union && c.Id != own.Id)];
        var free = new Queue<int>(Enumerable.Range(0, World.MostPlayers).Where(c => c != colour));
        Country Draw(List<Country> from) { Country drawn = from[war.Throw(from.Count)]; from.Remove(drawn); return drawn; }
        war.Powers = [new Force { Country = own.Id, Colour = colour }, .. Enumerable.Range(0, enemies).Select(n => new Force { Country = Draw(n is 1 or 3 ? friends : others).Id, Colour = free.Dequeue() })];

        // Everybody begins somewhere far from the others, and they take turns until the coast is dealt out. The player has two regions.
        int[] owner = [.. Regions.Select(_ => -1)], far = [.. Regions.Select(_ => 99)];
        for (int power = 0; power <= enemies; power++)
        {
            int start = power == 0 ? war.Throw(Regions.Length) : Regions.Where(r => owner[r.Number] < 0).MaxBy(r => far[r.Number] * 4 + war.Throw(4))!.Number;
            owner[start] = power;
            var next = new Queue<int>([start]);
            far[start] = 0;
            while (next.TryDequeue(out int at)) foreach (int b in Regions[at].Beside) if (far[b] > far[at] + 1) { far[b] = far[at] + 1; next.Enqueue(b); }
        }
        for (int turn = 0; owner.Contains(-1); turn++)
        {
            int left = owner.Count(o => o < 0);
            for (int power = 0; power <= enemies; power++)
            {
                if (power == Player && turn > 0) continue;
                int[] near = [.. Regions.Where(r => owner[r.Number] < 0 && r.Beside.Any(b => owner[b] == power)).Select(r => r.Number)];
                if (near.Length > 0) owner[near.MaxBy(r => Regions[r].Beside.Count(b => owner[b] == power) * 3 + war.Throw(4))] = power;
            }
            // What nobody else can reach, because the player lies before it, is his too.
            if (turn > 0 && owner.Count(o => o < 0) == left) for (int r = 0; r < owner.Length; r++) if (owner[r] < 0) owner[r] = Player;
        }
        // Whoever was shut in gets a second region from the largest one beside him.
        for (int power = 1; power <= enemies; power++)
        {
            if (owner.Count(o => o == power) > 1) continue;
            int[] near = [.. Regions[Array.IndexOf(owner, power)].Beside.Where(b => owner[b] != Player && owner.Count(o => o == owner[b]) > 2)];
            if (near.Length > 0) owner[near.MaxBy(b => owner.Count(o => o == owner[b]))] = power;
        }
        war.Posts = [.. owner.Select(o => new Post { Owner = o, Army = o == Player ? 1 : war.Throw(4) switch { < 2 => 0, 2 => 1, _ => 2 } })];
        int first = war.Throw(Regions.Length);
        war.Storms = [first, (first + 5 + war.Throw(8)) % Regions.Length];
        return war;
    }

    // ---- Dice, and the file ----

    private static ulong Mix(ref ulong state)
    {
        ulong x = state += 0x9E3779B97F4A7C15UL;
        x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9UL;
        x = (x ^ x >> 27) * 0x94D049BB133111EBUL;
        return x ^ x >> 31;
    }

    private int Throw(int sides) { ulong dice = Dice; ulong thrown = Mix(ref dice); Dice = dice; return (int)(thrown % (ulong)sides); }

    public string Write() => JsonSerializer.Serialize(this, Json);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IgnoreReadOnlyProperties = true };

    /// <summary>Reads a war, or null when the file is broken, from another version, or makes no sense.</summary>
    public static War? Read(string text)
    {
        War? war;
        try { war = JsonSerializer.Deserialize<War>(text, Json); }
        catch (JsonException) { return null; }
        if (war is not { Version: Layout } || !war.MakesSense()) return null;
        if (war.Fight == null && !war.Ends) { war.Ends = true; war.Gather(war.News); } // from before there was a last battle
        return war;
    }

    internal bool MakesSense()
    {
        bool Place(int region) => region >= 0 && region < Regions.Length;
        bool Who(int power) => power >= 0 && power < Powers.Length;
        return Powers is { Length: >= 2 and <= World.MostPlayers } && Powers.All(p => p != null && Country.Find(p.Country) != null && p.Colour is >= 0 and < World.MostPlayers && p.FellTo >= -1 && p.FellTo < Powers.Length)
            && Posts is { } posts && posts.Length == Regions.Length && posts.All(p => p != null && Who(p.Owner) && p.Army is >= 0 and <= MostArmies) && Holds(Player) > 0
            && Round >= 1 && Skill is >= LeastSkill and <= 300 && FirstSkill is >= LeastSkill and <= 300 && Storms != null && Storms.All(Place)
            && (Threat == null || Place(Threat.From) && Place(Threat.To) && Posts[Threat.To].Owner == Player && Posts[Threat.From].Owner != Player)
            && (!Stand || Threat == null)
            && (Fight == null || Place(Fight.Region) && Place(Fight.From) && Who(Fight.Enemy) && Fight.Enemy != Player && FightFor(Fight.Region) == Fight)
            && LastRounds != null && (StoodBy == "" || Country.Find(StoodBy) != null) && Story != null && Story.All(c => c != null && Place(c.Region) && Who(c.From) && Who(c.To))
            && News != null && News.All(m => m != null && Enum.IsDefined(m.Kind) && Place(m.Region) && Who(m.Power) && m.From >= -1 && m.From < Regions.Length && m.Other >= -1 && m.Other < Powers.Length)
            && Enumerable.Range(1, Powers.Length - 1).All(p => Holds(p) > 0 == Lives(p));
    }
}
