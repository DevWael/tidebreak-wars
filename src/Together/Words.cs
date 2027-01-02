using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Together;

/// <summary>The kinds of messages. First what a person says to the referee, then what the referee says to all.</summary>
public enum Word : byte { Me, Wish, Loaded, Order, Did, Print, SetPace, Bye, Give, Table, Begin, State, Turns, Pace, Folk, Peers, No, Differs, Again, Resume, Land, Drawing, War, Mark, Evening, Watch, Ask, Answer, Tourney, Sign, Race, Try, Hand, Open, Here }

/// <summary>Why somebody is not let in.</summary>
public enum Refusal : byte { None, OtherVersion, Full, Running, SentAway, NoAnswer, NotTheHost, Nobody, NoWay, NotLetIn, Stood, TooSlow, TooLate }

/// <summary>What happens to an army between two orders.</summary>
public enum ChangeKind : byte { ComputerTakes, PersonIsBack, PersonTakes }
public readonly record struct Change(ChangeKind Kind, byte Player, BotLevel Level = BotLevel.Medium);

/// <summary>All that comes into the match in one tick. Every computer gets the same turns in the same order.</summary>
/// <param name="Keep">Before anything of it happens, the state of the match is kept: somebody needs it.</param>
public sealed record Turn(Command[] Orders, Change[] Changes, bool Keep = false)
{
    public static readonly Turn Empty = new([], []);

    /// <summary>Brings it into the match, between two ticks.</summary>
    public void Into(Match match)
    {
        foreach (Change change in Changes)
            if (change.Kind == ChangeKind.ComputerTakes) match.StandIn(change.Player, change.Level); else match.StandAside(change.Player);
        foreach (Command order in Orders)
        {
            if (order.Kind == OrderKind.GiveUp && match.CanGiveUp(order.Player)) match.StandIn(order.Player, BotLevel.Hard); // a replay has the orders of this computer, so it is not part of the order
            match.Give(order);
        }
    }
}

public enum ChairKind : byte { Closed, Open, Person, Computer }

/// <summary>Whether the computer of a person has the same land as that of the host. It matters only for a coast that the game draws from a number: every computer draws it for itself.</summary>
/// <remarks>Waits: it is still drawing. Other: it has drawn another one, and a match on it would fall apart.</remarks>
public enum LandState : byte { Same, Waits, Other }

/// <summary>A place at the table before a match.</summary>
/// <param name="Country">Its id, or <see cref="Table.Any"/>.</param>
/// <param name="Colour">From 0 on, or -1 for chance.</param>
/// <param name="Start">The start place from 0 on, or -1 for chance.</param>
/// <param name="Away">Of a person: he is still at the result of the last match. Nothing begins before he is at the table: docs/evening.md.</param>
/// <param name="Extra">Of a person: as in <see cref="PlayerSetup"/>. Only the host gives it.</param>
public sealed record Chair(ChairKind Kind, int Team, string Country = Table.Any, int Colour = -1, int Start = -1, BotLevel Level = BotLevel.Medium, string Name = "", bool Ready = false, LandState Land = LandState.Same, int Extra = 0, bool Away = false)
{
    public bool Plays => Kind is ChairKind.Person or ChairKind.Computer;
}

/// <summary>Whom everybody at the table plays against in survival. They have no chair.</summary>
/// <param name="Country">Its id, or <see cref="Table.Any"/>.</param>
public sealed record WaveSide(BotLevel Level = BotLevel.Medium, string Country = Table.Any);

/// <summary>The mission that two persons at the table play: docs/missions-together.md. The rest of the set-up follows from it.</summary>
/// <param name="Mission">The id of a mission for two.</param>
/// <param name="Turned">The host leads the friend of the story, and his friend the first player.</param>
public sealed record StorySide(string Mission, BotLevel Level = BotLevel.Medium, bool Turned = false)
{
    public MissionPlan Plan => MissionPlan.Find(Mission)!;
    /// <summary>The number in the match of who sits on a chair.</summary>
    public int PlayerOf(int chair) => chair == 0 == Turned ? Plan.Friend : 0;
    /// <summary>The set-up as everybody at the table sees it, without the players.</summary>
    public MatchSetup Frame => Plan.Setup(Level) with { Players = [] };
    /// <summary>A table on which it is played, with nobody at it yet.</summary>
    public Table Table() => new(Frame, [Dress(0, new Chair(ChairKind.Open, 0)), Dress(1, new Chair(ChairKind.Open, 0))], null, this);

    /// <summary>In a mission everybody is somebody of the story, and has its country and colour.</summary>
    public Chair Dress(int n, Chair chair)
    {
        MissionPlayer role = Plan.Players[PlayerOf(n)];
        if (chair.Kind != ChairKind.Person) chair = new Chair(ChairKind.Open, 0);
        return chair with { Team = 0, Country = role.Country ?? Together.Table.Any, Colour = role.Colour ?? -1, Start = -1 };
    }
}

/// <summary>The set-up that everybody at the table sees.</summary>
/// <param name="Frame">Everything but the players.</param>
/// <param name="Waves">In survival: what comes. Null in every other match.</param>
/// <param name="Story">The mission. Null in every other match.</param>
/// <param name="War">The war for the coast that everybody at the table fights together: see Table.War.cs. Null in every other match.</param>
public sealed partial record Table(MatchSetup Frame, Chair[] Chairs, WaveSide? Waves = null, StorySide? Story = null, Conquest.Alliance? War = null)
{
    /// <summary>So many hold a shore together at most: see docs/survival.md.</summary>
    public const int MostDefenders = 4;
    public const string Any = "any";
    public const int Colours = 8;

    /// <summary>Why the match cannot begin, or null.</summary>
    public string? Missing => Chairs.Any(c => c is { Kind: ChairKind.Person, Away: true }) ? "away" : Race != null ? MissingInRace : Running != null ? MissingInTourney : War != null ? Chairs.Any(c => c.Plays) ? null : "enemy" : (Waves != null || Story != null ? Chairs.Count(c => c.Plays) : Chairs.Where(c => c.Plays).Select(c => c.Team).Distinct().Count()) < 2 ? "enemy" : Chairs.Any(c => c is { Kind: ChairKind.Person, Ready: false }) ? "ready" : Chairs.Any(c => c.Kind == ChairKind.Person && c.Land != LandState.Same) ? "land" : null;

    /// <summary>In an open match a chair that nobody has taken gets a computer, and whoever comes later takes its army.</summary>
    public Table Filled(BotLevel level) => this with { Chairs = [.. Chairs.Select(c => c.Kind == ChairKind.Open ? c with { Kind = ChairKind.Computer, Level = level } : c)] };

    /// <summary>The match as the rules want it. Chance decides now what was left to it.</summary>
    /// <param name="players">The number in the match of each chair, or -1.</param>
    public MatchSetup Deal(ulong seed, out int[] players)
    {
        if (War != null) return DealWar(out players);
        if (Story is { } story)
        {
            players = [.. Enumerable.Range(0, Chairs.Length).Select(n => Chairs[n].Plays ? story.PlayerOf(n) : -1)];
            return story.Plan.Setup(story.Level);
        }
        int[] at = [.. Enumerable.Range(0, Chairs.Length).Where(n => Chairs[n].Plays)];
        players = [.. Enumerable.Range(0, Chairs.Length).Select(n => Array.IndexOf(at, n))];
        int[] teams = [.. at.Select(n => Chairs[n].Team).Distinct()];
        var dice = new Random64(seed * 0x9E3779B97F4A7C15UL + 77);
        for (int n = 0; n < 8; n++) dice.Next(2);
        List<string> countries = [.. Country.All.Select(c => c.Id).Where(id => at.All(n => Chairs[n].Country != id) && Waves?.Country != id)];
        List<int> colours = [.. Enumerable.Range(0, Colours).Where(c => at.All(n => Chairs[n].Colour != c))];
        var all = new PlayerSetup[at.Length];
        for (int n = 0; n < at.Length; n++)
        {
            Chair chair = Chairs[at[n]];
            string country = chair.Country;
            if (country == Any)
            {
                if (countries.Count == 0) countries.AddRange(Country.All.Select(c => c.Id));
                int one = dice.Next(countries.Count);
                country = countries[one];
                countries.RemoveAt(one);
            }
            int colour = chair.Colour;
            if (colour < 0) { colour = colours[0]; colours.RemoveAt(0); }
            all[n] = new PlayerSetup((byte)Array.IndexOf(teams, chair.Team), chair.Kind == ChairKind.Computer ? chair.Level : null, Country: country, Start: chair.Start < 0 ? null : chair.Start, Colour: colour, Extra: chair.Kind == ChairKind.Person && Frame.Mode == MatchMode.Bases ? chair.Extra : 0);
        }
        if (Waves == null) return Frame with { Seed = seed, Players = all };
        if (Frame.Isle)
        {
            // Its shore has places for so many beside each other, and the island has a rock of its own.
            int[] seats = MatchSetup.IsleSeats(all.Length);
            string its = countries.Count > 0 ? countries[dice.Next(countries.Count)] : Country.All[dice.Next(Country.All.Count)].Id;
            int dark = Enumerable.Range(1, Colours - 1).Append(0).First(c => all.All(p => p.Colour != c));
            return Frame with { Seed = seed, Players = [.. all.Select((p, n) => p with { Side = 0, Start = seats[n] }), new PlayerSetup(1, Waves.Level, Country: its, Start: seats[^1], Colour: dark)] };
        }
        // The waves are the last player. They are red when nobody else is.
        string theirs = Waves.Country;
        if (theirs == Any) theirs = countries.Count > 0 ? countries[dice.Next(countries.Count)] : Country.All[dice.Next(Country.All.Count)].Id;
        int red = Enumerable.Range(1, Colours - 1).Append(0).First(c => all.All(p => p.Colour != c));
        return Frame with { Seed = seed, Shared = at.Count(n => Chairs[n].Kind == ChairKind.Person) > 1, Players = [.. all.Select(p => p with { Side = 0 }), new PlayerSetup(1, Waves.Level, Country: theirs, Colour: red)] };
    }
}

/// <summary>How somebody is doing.</summary>
/// <remarks>Slow: the match waits for his computer. Away: nothing is heard of him, and the match waits. Led: a computer plays for him.</remarks>
public enum Presence : byte { Here, Loading, Slow, Away, Led }

/// <summary>A person in the match.</summary>
/// <param name="Player">His number in the match.</param>
/// <param name="Key">Not the key itself, but what follows from it: with it the next host knows him again.</param>
public sealed record Person(int Player, string Name, ulong Key, Presence Presence = Presence.Here, int Trip = 0);

/// <summary>Who somebody is.</summary>
/// <param name="Key">Drawn by chance once. Only the hosts of his matches see it, and it brings him back into a match that he has left.</param>
public sealed record Passport(string Name, ulong Key, string Country = Table.Any)
{
    /// <summary>He has chosen the name himself. Else it is the one that everybody has at first.</summary>
    public bool Named { get; init; } = true;
    public ulong Print => PrintOf(Key);
    /// <summary>For a match of strangers: its host gets another key than any other host, and the same one again when somebody comes back.</summary>
    public Passport For(byte[] match) => this with { Key = BitConverter.ToUInt64(System.Security.Cryptography.HMACSHA256.HashData(BitConverter.GetBytes(Key), match)) };
    public static ulong PrintOf(ulong key) => BitConverter.ToUInt64(System.Security.Cryptography.SHA256.HashData(BitConverter.GetBytes(key ^ 0x5449444542524541UL)));
    public static Passport New(string name, string country = Table.Any) => new(name, BitConverter.ToUInt64(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8)), country);
}

/// <summary>Turns everything that travels into bytes and back. Whatever is read is a stranger's: limits first.</summary>
public static partial class Post
{
    public const int MostName = Called.MostLetters + 1 /* its crest */, MostOrders = 64, MostUnits = 4096, MostTurns = 4096, MostState = 1 << 28;
    private const int MostCell = 1 << 24;

    public static Parcel Put(this Parcel to, Command order)
    {
        int flags = (order.Cautious ? 1 : 0) | (order.Queue ? 2 : 0) | (order.Legs ? 4 : 0) | (order.CellEnd != -1 ? 8 : 0) | (order.Type != -1 ? 16 : 0) | (order.Target != -1 ? 32 : 0);
        to.Byte((byte)order.Kind).Byte(order.Player).Byte((byte)flags).Num(order.Cell);
        if (order.Target != -1) to.Num(order.Target);
        if (order.CellEnd != -1) to.Num(order.CellEnd);
        if (order.Type != -1) to.Num(order.Type);
        to.Num(order.Units.Length);
        int last = 0;
        foreach (int unit in order.Units) { to.Num(unit - last); last = unit; } // most stand beside each other in the lists
        return to;
    }

    public static Command Order(ref Unpacking from)
    {
        var kind = from.One<OrderKind>();
        byte player = (byte)from.Num2(World.MostPlayers);
        byte flags = from.Byte();
        if (flags > 63) throw new BadParcelException("An order has unknown marks");
        int cell = from.Num(-1, MostCell), target = (flags & 32) != 0 ? from.Num(-1) : -1, end = (flags & 8) != 0 ? from.Num(-1, MostCell) : -1, type = (flags & 16) != 0 ? from.Num(-1, 1 << 16) : -1;
        int count = from.Num(0, Math.Min(MostUnits, from.Left));
        var units = new int[count];
        for (int n = 0, last = 0; n < count; n++) units[n] = last = unchecked(last + from.Num()) is >= 0 and var unit ? unit : throw new BadParcelException("There is no such unit");
        return new Command(player, kind, cell, target, units, (flags & 1) != 0, end, (flags & 2) != 0, type, (flags & 4) != 0);
    }

    private static int Num2(this ref Unpacking from, int count) => from.Byte() is var value && value < count ? value : throw new BadParcelException($"{value} is not below {count}");

    public static Parcel Put(this Parcel to, Turn turn)
    {
        to.Byte((byte)((turn.Orders.Length > 0 ? 1 : 0) | (turn.Changes.Length > 0 ? 2 : 0) | (turn.Keep ? 4 : 0)));
        if (turn.Orders.Length > 0) { to.Num(turn.Orders.Length); foreach (Command order in turn.Orders) to.Put(order); }
        if (turn.Changes.Length > 0) { to.Num(turn.Changes.Length); foreach (Change change in turn.Changes) to.Byte((byte)change.Kind).Byte(change.Player).Byte((byte)change.Level); }
        return to;
    }

    public static Turn ReadTurn(ref Unpacking from)
    {
        byte flags = from.Byte();
        if (flags == 0) return Turn.Empty;
        if (flags > 7) throw new BadParcelException("A turn has unknown marks");
        var orders = (flags & 1) != 0 ? new Command[from.Num(1, MostOrders * World.MostPlayers)] : [];
        for (int n = 0; n < orders.Length; n++) orders[n] = Order(ref from);
        var changes = (flags & 2) != 0 ? new Change[from.Num(1, 64)] : [];
        for (int n = 0; n < changes.Length; n++) changes[n] = new(from.One<ChangeKind>(), (byte)from.Num2(World.MostPlayers), from.One<BotLevel>());
        return new Turn(orders, changes, (flags & 4) != 0);
    }

    // What of a set-up can be chosen for a match together. A field that is missing here cannot be used there.
    public static Parcel Put(this Parcel to, MatchSetup setup)
    {
        // A mission is the same on every computer: its name is enough.
        to.Text(setup.Mission ?? "");
        if (setup.Mission != null) return to.Byte((byte)(setup.Players.FirstOrDefault(p => p.Side != 0)?.Computer ?? BotLevel.Medium));
        to.Long(setup.Seed).Text(NewCoast.OwnCoast.Card(setup.Map)).Byte((byte)setup.Mode).Num(setup.PointsToWin).Num(setup.StartMoney).Yes(setup.MapKnown).Byte((byte)setup.Weapons).Yes(setup.UnlimitedMoney).Byte((byte)setup.Sea).Yes(setup.Landmarks)
            .Byte((byte)setup.Weather).Yes(setup.Boons).Yes(setup.Harbour).Byte((byte)setup.Hour).Yes(setup.Giants).Yes(setup.Wild).Yes(setup.Survival).Yes(setup.Isle).Yes(setup.Shared).Num(setup.Leader).Num(setup.SeaFrom).Num(setup.Players.Length);
        foreach (PlayerSetup player in setup.Players) to.Byte(player.Side).Num(player.Computer is { } level ? (int)level : -1).Text(player.Country ?? "").Num(player.Start ?? -1).Num(player.Colour ?? -1).Num(player.Extra);
        return to.PutWar(setup);
    }

    /// <summary>The drawing of a player's own coast: it goes once, as a message of its own, before the first table or set-up on it. Those only name it (<see cref="NewCoast.OwnCoast.Card"/>).</summary>
    public static Parcel Drawing(string title) => new Parcel(Word.Drawing).Text(NewCoast.OwnCoast.CodeOf(title));

    /// <summary>The title of the drawing that comes. Nobody keeps one that he cannot draw.</summary>
    public static string ReadDrawing(ref Unpacking from)
    {
        string title = NewCoast.OwnCoast.TitleOf(System.Text.Encoding.ASCII.GetString(from.Bytes(NewCoast.Code.Longest)));
        return MapFile.Knows(title) ? title : throw new BadParcelException("Nobody can read this drawing");
    }

    /// <param name="drawing">The title of the last drawing that came, or null.</param>
    public static MatchSetup Setup(ref Unpacking from, bool players, string? drawing = null)
    {
        if (from.Text(20) is { Length: > 0 } mission)
        {
            MatchSetup story = StoryOf(mission).Setup(from.One<BotLevel>());
            return players ? story : story with { Players = [] };
        }
        ulong seed = from.Long();
        string title = from.Text(60);
        if (NewCoast.OwnCoast.IsTitle(title)) title = NewCoast.OwnCoast.Behind(title, drawing) ?? throw new BadParcelException("The drawing of this coast did not come");
        int starts = MapFile.Knows(title) ? MapFile.PlacesOf(title) : throw new BadParcelException("There is no such map"); // nothing is drawn here
        var mode = from.One<MatchMode>();
        int points = from.Num(1, 1_000_000), money = from.Num(0, 10_000_000);
        bool known = from.Yes();
        var weapons = from.One<MassWeapons>();
        bool unlimited = from.Yes();
        var sea = from.One<SeaSpeed>();
        bool landmarks = from.Yes();
        var weather = from.One<WeatherChoice>();
        bool boons = from.Yes(), harbour = from.Yes();
        var hour = from.One<DayChoice>();
        bool giants = from.Yes(), wild = from.Yes(), survival = from.Yes(), isle = from.Yes(), shared = from.Yes();
        int leader = from.Num(-1, World.MostPlayers - 1), begins = from.Num(0, Tide.Cycle / Tide.TicksPerSecond - 1);
        if (survival && (harbour || mode != MatchMode.Bases) || shared && (isle || mode != MatchMode.Bases) || isle && (survival || harbour || mode != MatchMode.Bases || title != NewCoast.SkerryBay.Title)) throw new BadParcelException("Such a match does not exist");
        int room = starts == 2 ? 4 : starts;
        var all = new PlayerSetup[from.Num(players ? 2 : 0, players ? room : 0)];
        for (int n = 0; n < all.Length; n++)
        {
            byte side = (byte)from.Num2(starts);
            int level = from.Num(-1, (int)BotLevel.Admiral);
            string country = CountryOf(from.Text(20));
            int start = from.Num(-1, starts - 1), colour = from.Num(-1, Table.Colours - 1);
            int extra = from.Num(0, level < 0 ? PlayerSetup.MostExtra : 0);
            if (start >= 0 && all.Take(n).Any(p => p.Start == start)) throw new BadParcelException("Two have the same place");
            all[n] = new PlayerSetup(side, level < 0 ? null : (BotLevel)level, Country: country == Table.Any ? throw new BadParcelException("A country is missing") : country, Start: start < 0 ? null : start, Colour: colour < 0 ? null : colour, Extra: extra);
        }
        // Sides are numbered in the order in which they come, without a gap.
        if (players) for (int n = 0, most = -1; n < all.Length; n++) { if (all[n].Side > most + 1) throw new BadParcelException("A side is missing"); most = Math.Max(most, all[n].Side); if (n == all.Length - 1 && most < 1) throw new BadParcelException("Nobody is against them"); }
        if (leader < -1 || leader >= all.Length || leader >= 0 && (mode != MatchMode.Bases || survival || isle)) throw new BadParcelException("Nobody can lead there");
        if (players && (survival || isle) && (all[^1] is not { Side: 1, Computer: not null } || all.SkipLast(1).Any(p => p.Side != 0))) throw new BadParcelException("The waves are the last player");
        int war = ReadWar(ref from, all);
        return new MatchSetup(seed, all, points, money, known, title, mode, Weapons: weapons, UnlimitedMoney: unlimited, Sea: sea, Landmarks: landmarks, Weather: weather, Boons: boons, Harbour: harbour, Hour: hour, Giants: giants, Wild: wild, Isle: isle, Survival: survival, Shared: shared, War: war, Leader: leader, SeaFrom: begins);
    }

    private static MissionPlan StoryOf(string id) => MissionPlan.Two.FirstOrDefault(m => m.Id == id) ?? throw new BadParcelException("There is no such mission for two");

    private static string CountryOf(string id) => id == Table.Any || Country.Find(id) != null ? id : throw new BadParcelException("There is no such country");

    public static Parcel Put(this Parcel to, Chair chair) =>
        to.Byte((byte)chair.Kind).Num(chair.Team).Text(chair.Country).Num(chair.Colour).Num(chair.Start).Byte((byte)chair.Level).Text(chair.Name).Yes(chair.Ready).Byte((byte)chair.Land).Num(chair.Extra).Yes(chair.Away);

    public static Chair ReadChair(ref Unpacking from) =>
        new(from.One<ChairKind>(), from.Num(0, World.MostPlayers - 1), CountryOf(from.Text(20)), from.Num(-1, Table.Colours - 1), from.Num(-1, World.MostPlayers - 1), from.One<BotLevel>(), from.Text(MostName), from.Yes(), from.One<LandState>(), from.Num(0, PlayerSetup.MostExtra), from.Yes());

    public static Parcel Put(this Parcel to, Table table)
    {
        to.Put(table.Frame with { Players = [] }).Num(table.Chairs.Length);
        foreach (Chair chair in table.Chairs) to.Put(chair);
        to.Yes(table.Waves != null);
        if (table.Waves is { } waves) to.Byte((byte)waves.Level).Text(waves.Country);
        if (table.Story is { } story) to.Byte((byte)story.Level).Yes(story.Turned); // which one the frame says
        if (table.Story != null) return to;
        to.Yes(table.War != null).Yes(table.Tourney != null);
        if (table.Tourney != null) to.Put(table.Tourney);
        return to.PutRace(table);
    }

    public static Table ReadTable(ref Unpacking from, string? drawing = null, Conquest.Alliance? war = null)
    {
        MatchSetup frame = Setup(ref from, false, drawing);
        var chairs = new Chair[from.Num(2, World.MostPlayers)];
        for (int n = 0; n < chairs.Length; n++) chairs[n] = ReadChair(ref from);
        if (frame.Mission is { } mission)
        {
            if (from.Yes() || chairs.Length != 2) throw new BadParcelException("Such a table does not exist");
            var story = new StorySide(mission, from.One<BotLevel>(), from.Yes());
            return new Table(story.Frame, chairs, null, story);
        }
        Table table = from.Yes() == frame.AgainstOne ? new Table(frame, chairs, frame.AgainstOne ? new WaveSide(from.One<BotLevel>(), CountryOf(from.Text(20))) : null) : throw new BadParcelException("Waves without survival");
        if (from.Yes()) table = table with { War = war ?? throw new BadParcelException("The war of this table did not come") };
        if (from.Yes()) table = table with { Tourney = ReadTourney(ref from) };
        return ReadRaceOf(ref from, table);
    }

    public static Parcel Put(this Parcel to, IReadOnlyList<Person> persons)
    {
        to.Num(persons.Count);
        foreach (Person person in persons) to.Byte((byte)person.Player).Text(person.Name).Long(person.Key).Byte((byte)person.Presence).Num(person.Trip);
        return to;
    }

    public static Person[] ReadPersons(ref Unpacking from)
    {
        var persons = new Person[from.Num(1, World.MostPlayers)];
        for (int n = 0; n < persons.Length; n++) persons[n] = new(from.Num2(World.MostPlayers), from.Text(MostName), from.Long(), from.One<Presence>(), from.Num(0, 100_000));
        return persons;
    }

    public static Parcel Put(this Parcel to, IPEndPoint point) => to.Bytes(point.Address.GetAddressBytes()).Num(point.Port);

    public static IPEndPoint ReadPoint(ref Unpacking from)
    {
        ReadOnlySpan<byte> address = from.Bytes(16);
        if (address.Length is not (4 or 16)) throw new BadParcelException("That is no address");
        return new IPEndPoint(new IPAddress(address), from.Num(1, 65535));
    }

    /// <summary>What a replay needs besides the orders.</summary>
    public static Parcel Put(this Parcel to, Chronicle chronicle)
    {
        to.Num(chronicle.Prints.Count);
        foreach (ulong print in chronicle.Prints) to.Long(print);
        to.Num(chronicle.Highlights.Count);
        foreach (Highlight h in chronicle.Highlights) to.Num(h.Tick).Byte((byte)h.Kind).Num(h.Player).Num(h.What).Num(h.X).Num(h.Y);
        return to;
    }

    public static Chronicle ReadChronicle(ref Unpacking from)
    {
        var chronicle = new Chronicle();
        for (int n = from.Num(0, from.Left / 8); n > 0; n--) chronicle.Prints.Add(from.Long());
        for (int n = from.Num(0, from.Left / 6); n > 0; n--) chronicle.Highlights.Add(new Highlight(from.Num(0), from.One<HighlightKind>(), from.Num(-1, World.MostPlayers), from.Num(-1), from.Num(), from.Num()));
        return chronicle;
    }

    /// <summary>What the state of a match no longer tells: Past.cs.</summary>
    public static Parcel Put(this Parcel to, Past past)
    {
        to.Num(past.Sunken.Length);
        foreach (Sunk s in past.Sunken) to.Num(s.Type).Byte(s.Team).Byte(s.Player).Num(s.X).Num(s.Y).Num(s.FaceX).Num(s.FaceY).Num(s.Seed).Num(s.Unit).Num(s.Tick).Long((ulong)s.Known);
        to.Num(past.FellAt.Length);
        foreach (int fell in past.FellAt) to.Num(fell);
        to.Num(past.Course.Length);
        foreach (int[] moment in past.Course) foreach (int one in moment) to.Num(one);
        to.Num(past.Burnt.Length);
        foreach (int[] place in past.Burnt) foreach (int one in place) to.Num(one);
        return to;
    }

    public static Past ReadPast(ref Unpacking from)
    {
        var sunken = new Sunk[from.Num(0, from.Left / 17)];
        for (int n = 0; n < sunken.Length; n++) sunken[n] = new Sunk(from.Num(0), from.Byte(), from.Byte(), from.Num(), from.Num(), from.Num(), from.Num(), from.Num(), from.Num(0), from.Num(0), (long)from.Long());
        var fell = new int[from.Num(0, World.MostPlayers)];
        for (int n = 0; n < fell.Length; n++) fell[n] = from.Num(-1);
        int wide = 1 + 2 * fell.Length;
        var course = new int[from.Num(0, from.Left / wide)][];
        for (int m = 0; m < course.Length; m++)
        {
            course[m] = new int[wide];
            for (int n = 0; n < wide; n++) course[m][n] = from.Num();
        }
        var burnt = new int[from.Num(0, Past.MostBurnt)][];
        for (int m = 0; m < burnt.Length; m++)
        {
            burnt[m] = new int[Past.OfBurnt];
            for (int n = 0; n < Past.OfBurnt; n++) burnt[m][n] = from.Num();
        }
        return new Past(sunken, course, fell) { Burnt = burnt };
    }
}
