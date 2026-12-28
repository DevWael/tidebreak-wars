using System.Runtime.InteropServices;

namespace TidebreakWars.NewCoast;

/// <summary>
/// A coast that the game draws itself. One number says everything about it: whoever types it in gets the same land, on every computer. docs/new-coast.md tells how it is made.
/// </summary>
public sealed partial class Coast
{
    /// <summary>
    /// Goes up with every change that gives a number another land. It is a part of the name under which saves, replays and the record know a coast, so an old save says that it
    /// belongs to another version instead of putting its tanks on land that is not there any more. A test compares some coasts with what they were.
    /// </summary>
    public const int Version = 1;
    public const int MostNumber = 99_999;
    private const string Name = "New Coast"; // no text

    public int Number { get; }
    public int Places { get; }
    public Story Story { get; }
    public string Climate { get; }
    /// <summary>The size in cells of 2 m, and for each cell its height in mm and its kind of ground, row by row.</summary>
    public int Wide { get; }
    public int High { get; }
    public short[] Ground { get; }
    public byte[] Kind { get; }
    /// <summary>How many were drawn until this one was good, and what is still wrong with it: nothing, unless no try was good.</summary>
    public int Tries { get; }
    public IReadOnlyList<string> Wrong { get; }

    private Raise? _land; // it is large, and nobody needs it any more when the view is there
    private readonly Lazy<View> _view;
    /// <summary>What the player sees. The work begins when somebody asks for the first time.</summary>
    public View View => _view.Value;

    /// <summary>Every number has a size: 4 or 8 start places.</summary>
    public static int PlacesOf(int number) => number % 2 == 0 ? 4 : 8;
    /// <summary>The number next to another one with room for so many players, or itself.</summary>
    public static int WithRoom(int number, int players)
    {
        int wanted = players <= 4 ? 0 : 1, to = number / 2 * 2 + wanted;
        return to > MostNumber ? to - 2 : to < 1 ? to + 2 : to;
    }

    /// <summary>Whether the bases of this number lie in a ring, or in two rows along a water. It costs nothing.</summary>
    public static bool IsRing(int number) => Plan.Stories[number / 2 % Plan.Stories.Length].Story is Story.Volcano or Story.Lagoon;

    /// <summary>
    /// The number of a coast that suits a match, near this one or itself: with room for everybody, and for five to eight who all play for themselves a ring. In a row those in
    /// the middle have enemies on both sides and win too seldom; between teams each side has as many ends as middles.
    /// </summary>
    public static int Suited(int number, int players, bool alone)
    {
        int stories = 2 * Plan.Stories.Length, first = number / stories * stories; // a volcano and a lagoon for eight stand at the two ends of these numbers
        if (players > 4 && alone && !(IsRing(number) && PlacesOf(number) == 8)) return first + (number - first < stories / 2 ? 1 : stories - 1);
        return PlacesOf(number) >= players ? number : WithRoom(number, players);
    }

    public static string TitleOf(int number) => $"{Name} {Version}.{number}";
    /// <summary>The number of a coast, or nothing when the title is of another map or of a coast from another version.</summary>
    public static int? NumberOf(string? title) => title != null && title.StartsWith($"{Name} {Version}.", StringComparison.Ordinal) && int.TryParse(title.AsSpan(Name.Length + Version.ToString().Length + 2), System.Globalization.NumberStyles.None, null, out int number) && number is >= 1 and <= MostNumber && title == TitleOf(number) ? number : null;
    /// <summary>Whether the title is of any coast, also one that this version cannot draw any more.</summary>
    public static bool IsTitle(string? title) => title?.StartsWith(Name + " ", StringComparison.Ordinal) == true;

    private const int Most = 24, MostPlans = 4000;

    public Coast(int number)
    {
        (Number, Places) = (number, PlacesOf(number));
        Raise? land = null;
        Find? find = null;
        for (int plan = 0, tries = 0; tries < Most; plan++)
        {
            var next = new Plan(number / 2, Places, plan, easy: tries >= (Places == 4 ? 10 : 5)); // nobody waits half a minute for a chain of islands
            if (plan % MostPlans != MostPlans - 1 && next.Uneven() > 1.13f) continue;
            tries++;
            GoOn();
            var raised = new Raise(next);
            GoOn();
            var found = new Find(raised);
            if (find == null || found.Miss < find.Miss) (land, find, Tries) = (raised, found, tries);
            if (find.Miss == 0) break;
        }
        _land = land!;
        (Story, Climate, Wrong, Wide, High) = (_land.Plan.Story, _land.Climate.Name, find!.Wrong, find.M.Wide, find.M.High_);
        (Ground, Kind) = ([.. find.M.Ground.Select(g => (short)g)], [.. find.M.Kind.Select(k => (byte)k)]);
        int[][] Mms(int[] cells) => [.. cells.Select(Mm)];
        Starts = [.. Enumerable.Range(0, Places).Select(s => (Mm(find.Homes[s]), Mm(find.Seas[s]), Mm(find.Harbours[s]), Mm(find.Fronts[s])))];
        Vents = [.. find.Vents.Select(v => (v.Names, v.Places.Select(Mms).ToArray()))];
        Salvage = [.. find.Salvage.Select(v => v.Places.Select(Mms).ToArray())];
        Bridges = [.. _land.Bridges.Select(b => ("Bridge", Exactly(b.From), Exactly(b.To), Measure.Mm(b.Wide), Measure.Mm(b.Deck)))];
        Fortress great = _land.Forts.First(f => f.Great);
        int[] Middle(P p) => Mm(find.M.Cell(p));
        Forts = [.. _land.Forts.Select(f => (f.Great && f != great ? "Lighthouse Fort" : NameOf(f), Middle(f.Middle), Exact.Floor(f.Stamp.Reach / 2 + 0.5f), f.Great, f.Holes.Where(h => !h.Gap || h.At != f.Weak.At).Select(h => Middle(h.At)).ToArray(), Middle(f.Weak.At)))];
        _view = new(() => { GoOn(); var view = new View(_land!); _land = null; return view; });
    }

    private static bool _stopped;
    /// <summary>The program ends: whoever waits for a coast gets an <see cref="OperationCanceledException"/> soon.</summary>
    public static void StopAll() => Volatile.Write(ref _stopped, true);
    private static void GoOn() { if (Volatile.Read(ref _stopped)) throw new OperationCanceledException("The program ends"); }

    private static readonly Lock _door = new();
    private static readonly List<Lazy<Coast>> _kept = [];
    private static readonly List<int> _numbers = [];

    /// <summary>The coast with this number. The last three stay in memory, so that going back and forth in the menu costs nothing.</summary>
    public static Coast Of(int number)
    {
        Lazy<Coast> coast;
        lock (_door)
        {
            int at = _numbers.IndexOf(number);
            coast = at >= 0 ? _kept[at] : new Lazy<Coast>(() => new Coast(number));
            if (at >= 0) { _kept.RemoveAt(at); _numbers.RemoveAt(at); }
            _kept.Add(coast);
            _numbers.Add(number);
            if (_kept.Count > 3) { _kept.RemoveAt(0); _numbers.RemoveAt(0); }
        }
        try { return coast.Value; }
        catch
        {
            // Too little memory, perhaps. The next one who asks may have more luck.
            lock (_door) if (_kept.IndexOf(coast) is >= 0 and var bad) { _kept.RemoveAt(bad); _numbers.RemoveAt(bad); }
            throw;
        }
    }

    /// <summary>A match begins on this map: the other coasts go, because each holds a hundred MB and more.</summary>
    /// <param name="title">Any map. On one made by hand no coast stays.</param>
    public static void KeepOnly(string title)
    {
        KeepOwn(title);
        int number = NumberOf(title) ?? 0;
        lock (_door)
            for (int n = _numbers.Count - 1; n >= 0; n--)
                if (_numbers[n] != number) { _numbers.RemoveAt(n); _kept.RemoveAt(n); }
    }

    // ---- The plan, for the rules: places in mm ----

    private int[] Mm(int cell) => [cell % Wide * 2000 + 1000, cell / Wide * 2000 + 1000];
    private static int[] Exactly(P p) => [Measure.Mm(p.X), Measure.Mm(p.Z)];

    public IReadOnlyList<(int[] Land, int[] Sea, int[] Harbour, int[] Front)> Starts { get; }
    public IReadOnlyList<(string[] Names, int[][][] Places)> Vents { get; }
    public IReadOnlyList<int[][][]> Salvage { get; }
    public IReadOnlyList<(string Name, int[] From, int[] To, int Wide, int Deck)> Bridges { get; }
    public IReadOnlyList<(string Name, int[] Place, int Reach, bool Great, int[][] Gates, int[] Weak)> Forts { get; }

    // The names are those of the maps made by hand: they are good, and there are words for them in every language.
    private static readonly Dictionary<string, string[]> _forts = new()
    {
        ["storm"] = ["Tempest Fort", "Tin Fort", "Gull Tower", "North Battery", "Moor Redoubt"], ["desert"] = ["Fortress of the Salt", "Fort of the Wells", "Cistern Tower", "Customs Rock", "Canyon Watch"],
        ["delta"] = ["City of the Nine Arms", "Fork Fort", "Lotus Tower", "Heron Rock", "Mouth Fort"], ["north"] = ["Sound Fortress", "Pass Fort", "Narrows Tower", "Frozen Sound Battery", "Kelp Ruin"],
        ["coral"] = ["Pearl Fortress", "Clove Fort", "Lantern Tower", "Heron Battery", "Old Spice Fort"], ["yard"] = ["Old Shipyard", "Ropewalk Fort", "Raft Tower", "Pilot Battery", "Tar Kiln Ruin"],
        ["ash"] = ["Crater Fortress", "Cinder Fort", "Obsidian Tower", "Sulphur Battery", "Bathhouse Ruin"],
    };

    private static string NameOf(Fortress fort)
    {
        string[] parts = fort.Stamp.Name.Split('-');
        return _forts[parts[0]][Array.IndexOf(["great", "walls", "tower", "battery", "ruin"], parts[1])];
    }

    /// <summary>A number for the whole land and for all that lies on it, for tests: two coasts with the same one are the same.</summary>
    public ulong Print()
    {
        ulong print = 14695981039346656037;
        void Add(ReadOnlySpan<byte> bytes) { foreach (byte b in bytes) print = (print ^ b) * 1099511628211; }
        Add(MemoryMarshal.AsBytes(Ground.AsSpan()));
        Add(Kind);
        void Numbers(params int[] some) => Add(MemoryMarshal.AsBytes(some.AsSpan()));
        foreach (var b in Bridges) Numbers([.. b.From, .. b.To, b.Wide, b.Deck]);
        foreach (var f in Forts) Numbers([.. f.Place, f.Reach, f.Great ? 1 : 0, .. f.Gates.SelectMany(g => g), .. f.Weak]);
        foreach (char c in Climate) Numbers(c);
        foreach (int[] at in (int[][])[.. Starts.SelectMany(s => (int[][])[s.Land, s.Sea, s.Harbour, s.Front]), .. Vents.SelectMany(v => v.Places).Concat(Salvage.SelectMany(s => s)).SelectMany(p => p)]) Add(MemoryMarshal.AsBytes(at.AsSpan()));
        return print;
    }
}
