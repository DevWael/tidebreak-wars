using System.Runtime.InteropServices;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>
/// A match as it was before its first tick. Whoever makes a match with the same set-up again gets the same objects in the
/// same order, so a save can name them by their number and only say what has changed. That is most of the map, and it is why
/// a save is small and quick.
/// </summary>
internal sealed class Origin
{
    internal const int PieceSize = 4096;
    internal const int Large = 2 * PieceSize; // bytes
    private const int Small = 256; // bytes: below that it is written always. A large map has tens of thousands of lists between the two, for its ways, and nearly all stay as they were

    /// <summary>The objects of the match, by the order in which they are found.</summary>
    private readonly List<object> _things = [];
    public readonly Dictionary<object, int> Numbers = new(ReferenceEqualityComparer.Instance);
    /// <summary>For each list of numbers that is not quite small: a print of each of its pieces.</summary>
    public readonly Dictionary<object, ulong[]> Prints = new(ReferenceEqualityComparer.Instance);
    /// <summary>What all matches share and never change: units, weapons, countries, the plan of the map.</summary>
    public readonly Dictionary<object, int> Tables = new(ReferenceEqualityComparer.Instance);
    private readonly List<object> _tables = [];
    /// <summary>The bytes of all these lists together.</summary>
    public long Size { get; private set; }
    /// <summary>What can never change, only be replaced, by the order in which it is found: a large map has 15,000 blocks for its ways, 27 MB of them.</summary>
    public readonly Dictionary<object, int> Fixed = new(ReferenceEqualityComparer.Instance);
    private readonly List<object> _fixed = [];
    private readonly HashSet<int> _claimed = [];
    private bool _inTables;

    /// <summary>One number for all of it. Two that differ are two different beginnings, and nothing can be loaded across them.</summary>
    public ulong Total { get; private set; } = 14695981039346656037UL;

    public Origin(Match match)
    {
        if (match.World.Tick != 0 || match.Log.Count != 0) throw new ArgumentException("The match has begun already", nameof(match));
        _inTables = true;
        Look(match.World.Types);
        Look(match.World.Map.Plan);
        Look(Country.All.ToArray());
        Look(Power.All.ToArray());
        Look(GroundKind.All.ToArray());
        _inTables = false;
        Look(match);
        Total = (Total ^ (ulong)_things.Count << 32 ^ (ulong)_tables.Count ^ (ulong)_fixed.Count << 16) * 1099511628211UL;
    }

    private void Look<T>(T thing) where T : class { Meet(thing); Body.Of(thing.GetType()).Visit(this, thing); }

    /// <summary>Whether this is new, so that somebody has to look into it.</summary>
    public bool Meet(object thing)
    {
        if (Tables.ContainsKey(thing) || Numbers.ContainsKey(thing)) return false;
        if (_inTables) { Tables.Add(thing, _tables.Count); _tables.Add(thing); }
        else { Numbers.Add(thing, _things.Count); _things.Add(thing); }
        return true;
    }

    public void Keep(object thing) { if (!_inTables && !Tables.ContainsKey(thing) && Fixed.TryAdd(thing, _fixed.Count)) _fixed.Add(thing); }
    public object? FixedAt(int number) => (uint)number < (uint)_fixed.Count ? _fixed[number] : null;

    public void Note(object list, ReadOnlySpan<byte> bytes)
    {
        if (_inTables || bytes.Length < Small) return;
        Size += bytes.Length;
        var prints = new ulong[(bytes.Length + PieceSize - 1) / PieceSize];
        for (int n = 0; n < prints.Length; n++) Total = (Total ^ (prints[n] = Print(Piece(bytes, n)))) * 1099511628211UL;
        Prints.Add(list, prints);
    }

    public object? TableAt(int number) => (uint)number < (uint)_tables.Count ? _tables[number] : null;

    /// <summary>An object from the start, for the one place in the file that says what is in it.</summary>
    public object? Claim(int number) => (uint)number < (uint)_things.Count && _claimed.Add(number) ? _things[number] : null;

    public static Span<byte> Piece(Span<byte> bytes, int n) => bytes.Slice(n * PieceSize, Math.Min(PieceSize, bytes.Length - n * PieceSize));
    private static ReadOnlySpan<byte> Piece(ReadOnlySpan<byte> bytes, int n) => bytes.Slice(n * PieceSize, Math.Min(PieceSize, bytes.Length - n * PieceSize));

    /// <summary>Four sums side by side, because this looks at the whole map each time.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    public static ulong Print(ReadOnlySpan<byte> bytes)
    {
        ulong a = 1, b = 2, c = 3, d = 4;
        ReadOnlySpan<ulong> words = MemoryMarshal.Cast<byte, ulong>(bytes);
        int n = 0;
        for (; n + 4 <= words.Length; n += 4)
        {
            a = Mix(a, words[n]);
            b = Mix(b, words[n + 1]);
            c = Mix(c, words[n + 2]);
            d = Mix(d, words[n + 3]);
        }
        for (; n < words.Length; n++) a = Mix(a, words[n]);
        foreach (byte rest in bytes[(words.Length * 8)..]) b = Mix(b, rest);
        return Mix(Mix(Mix(a, b), c), d);

        static ulong Mix(ulong sum, ulong word) => System.Numerics.BitOperations.RotateLeft((sum ^ word) * 0x9E3779B97F4A7C15UL, 29);
    }
}
