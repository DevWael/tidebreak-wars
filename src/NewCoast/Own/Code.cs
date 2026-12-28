using System.Numerics;
using System.Text;

namespace TidebreakWars.NewCoast;

/// <summary>
/// A drawing as a word of letters and digits, to copy into a message. It holds strokes and not land, each number with as few bits as its neighbours let one expect (a range coder that learns
/// as it goes). The word is also the title of the map: so a save, a replay and a film carry the whole coast with them, whatever the player does with his drawing afterwards.
/// </summary>
public static class Code
{
    private const string Letters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"; // no text
    /// <summary>Longer ones are not read.</summary>
    public const int Longest = 6000;

    public static string Write(Drawing d)
    {
        var to = new Bits();
        to.Plain(OwnCoast.Version, 5);
        Both(to, d);
        byte[] bytes = to.Done();
        // The last byte tells a word that somebody has mistyped or cut off.
        return Word([.. bytes, Check(bytes)]);
    }

    /// <summary>The drawing of a word, or null when it is none, or one of another version.</summary>
    public static Drawing? Read(string word) => Bytes(word) is { } bytes ? Read(bytes) : null;

    /// <summary>Whether the drawing can be written so that everybody can read it. One with too much on it, or a name that is too long, cannot, and nobody could play on it.</summary>
    public static bool Fits(Drawing drawing) { try { return Read(Write(drawing)) != null; } catch (FormatException) { return false; } }

    /// <summary>Whether a word is whole but was made by another version of the game.</summary>
    public static bool IsOther(string word) => Bytes(word) is { } bytes && new Bits(bytes).Plain(0, 5) != OwnCoast.Version;

    private static byte[]? Bytes(string word)
    {
        if (word.Length is < 6 or > Longest || word.Any(c => Letters.IndexOf(c) < 0)) return null;
        BigInteger number = 0;
        // In pieces: a thousand letters one by one would take long.
        const int piece = 10;
        for (int at = 0; at < word.Length; at += piece)
        {
            long part = 0, times = 1;
            for (int n = at; n < Math.Min(word.Length, at + piece); n++) (part, times) = (part * 62 + Letters.IndexOf(word[n]), times * 62);
            number = number * times + part;
        }
        byte[] all = number.ToByteArray(isUnsigned: true, isBigEndian: true);
        // A one stands in front of everything, so that zeros at the beginning are not lost.
        return all.Length < 4 || all[0] != 1 || Check(all.AsSpan(1..^1)) != all[^1] ? null : all[1..^1];
    }

    private static string Word(byte[] bytes)
    {
        var number = new BigInteger((ReadOnlySpan<byte>)[1, .. bytes], isUnsigned: true, isBigEndian: true);
        var word = new List<char>();
        BigInteger piece = BigInteger.Pow(62, 10);
        while (!number.IsZero)
        {
            number = BigInteger.DivRem(number, piece, out BigInteger rest);
            long part = (long)rest;
            for (int n = 0; n < 10 && (part > 0 || !number.IsZero); n++) { word.Add(Letters[(int)(part % 62)]); part /= 62; }
        }
        word.Reverse();
        return new string([.. word]);
    }

    private static byte Check(ReadOnlySpan<byte> bytes) { uint sum = 2166136261; foreach (byte b in bytes) sum = (sum ^ b) * 16777619; return (byte)(sum ^ sum >> 8 ^ sum >> 16 ^ sum >> 24); }

    private static Drawing? Read(byte[] bytes)
    {
        var from = new Bits(bytes);
        if (from.Plain(0, 5) != OwnCoast.Version) return null;
        try
        {
            Drawing d = Both(from, null);
            return from.Over ? null : d;
        }
        catch (FormatException) { return null; }
    }

    // ---- The order of everything. One way for writing and reading, so that the two cannot differ ----

    private static Drawing Both(Bits bits, Drawing? d)
    {
        bool reads = d == null;
        int wide = bits.Number("w", (d?.Wide ?? 0) / 25, d != null && d.Wide % 25 == 0 && d.High == d.Wide), high;
        // Papers are squares of 25 steps and more. What comes from another map has any size.
        if (wide >= 0) high = wide *= 25; else (wide, high) = (bits.Plain(d?.Wide ?? 0, 8), bits.Plain(d?.High ?? 0, 8));
        if (wide is < Drawing.LeastSide or > Drawing.MostSide || high is < Drawing.LeastSide or > Drawing.MostSide) throw new FormatException();
        int climate = bits.Plain(d?.Climate ?? 0, 3), luck = bits.Number("luck", d?.Luck ?? 0), under = bits.Signed("under", d?.Under ?? 0);
        if (climate >= Drawing.Climates.Length || luck > 9999 || !Below.Knows(under)) throw new FormatException();
        int places = bits.Plain((d?.Places ?? 0) - 2, 3) + 2;
        if (places > 8) throw new FormatException();

        int count = bits.Number("strokes", d?.Strokes.Count ?? 0);
        if (count > Drawing.MostStrokes) throw new FormatException();
        var strokes = new Stroke[count];
        int all = 0;
        (int brush, int size, int fair) = (2, 3, 0);
        Peg last = new(wide / 2, high / 2);
        for (int n = 0; n < count; n++)
        {
            Stroke? s = d?.Strokes[n];
            int before = brush;
            brush = bits.Pick($"brush{before}", (int)(s?.Brush ?? 0), 3);
            size = bits.Pick($"size{size}", s?.Size ?? 0, 3);
            fair = bits.Pick($"fair{fair}", (int)(s?.Fair ?? 0), 3);
            if (brush > (int)Brush.Ford || size >= Drawing.Sizes.Length || fair > (int)Fair.Quarters) throw new FormatException();
            int points = bits.Number("points", (s?.Line.Length ?? 1) - 1) + 1;
            if (points > Drawing.MostPoints || (all += points) > Drawing.MostInAll) throw new FormatException();
            var line = new Peg[points];
            Peg way = default;
            for (int k = 0; k < points; k++)
            {
                string how = k == 0 ? "to" : "on";
                Peg p = s?.Line[k] ?? default;
                // The hand mostly goes on the way it went: half of the last step is expected again.
                Peg guess = k == 0 ? last : new(last.X + way.X / 2, last.Y + way.Y / 2);
                Peg at = new(guess.X + bits.Signed(how + "x", p.X - guess.X), guess.Y + bits.Signed(how + "y", p.Y - guess.Y));
                if (at.X < -64 || at.Y < -64 || at.X > wide + 64 || at.Y > high + 64) throw new FormatException();
                way = k == 0 ? default : new(at.X - last.X, at.Y - last.Y);
                line[k] = last = at;
            }
            strokes[n] = new Stroke((Brush)brush, size, (Fair)fair, line);
        }

        Peg Place(Peg p)
        {
            Peg at = new(bits.Plain(p.X, 8), bits.Plain(p.Y, 8));
            return at.X <= wide && at.Y <= high ? at : throw new FormatException();
        }
        T[]? Some<T>(IReadOnlyList<T>? list, int most, Func<T, T> one)
        {
            if (!bits.Yes("own", list != null)) return null;
            int some = bits.Number("some", list?.Count ?? 0);
            if (some > most) throw new FormatException();
            var all = new T[some];
            for (int n = 0; n < some; n++) all[n] = one(reads ? default! : list![n]);
            return all;
        }
        Peg[]? starts = Some(d?.Starts, 8, Place), villages = Some(d?.Villages, Drawing.MostVillages, Place);
        if (starts is { Length: < 2 }) throw new FormatException();
        Keep[]? forts = Some(d?.Forts, Drawing.MostKeeps, k => new Keep(Place(k.At), bits.Yes("great", k.Great)));
        Veins[]? vents = Some(d?.Vents, 64, g =>
        {
            int kind = bits.Pick("kind", g?.Kind ?? 0, 4);
            return new Veins(kind, Some(g?.At, 8, Place) is { Length: > 0 } at && kind < Judge.Names.Length ? at : throw new FormatException());
        });

        byte[] name = Encoding.UTF8.GetBytes(d?.Name ?? "");
        int letters = bits.Number("name", name.Length);
        if (letters > Drawing.MostName * 4) throw new FormatException();
        var said = new byte[letters];
        for (int n = 0; n < letters; n++) said[n] = (byte)bits.Pick(n > 0 && said[n - 1] >= 128 ? "far" : "letter", reads ? 0 : name[n], 8); // no text
        string named = Encoding.UTF8.GetString(said);
        if (named.Length > Drawing.MostName || named.Any(char.IsControl)) throw new FormatException();
        return new Drawing { Wide = wide, High = high, Climate = climate, Luck = luck, Under = under, Places = places, Strokes = strokes, Starts = starts, Forts = forts, Villages = villages, Vents = vents, Name = named };
    }

    /// <summary>Writes or reads bits. Each has a name, and how often a bit with this name was a one says how much room the next one needs.</summary>
    private sealed class Bits
    {
        private readonly List<byte> _to = [];
        private readonly byte[]? _from;
        private readonly Dictionary<(string, int), int> _known = [];
        private ulong _low;
        private uint _range = uint.MaxValue, _code;
        private int _at, _waiting = 1;
        private byte _held;

        public Bits() { }
        public Bits(byte[] from) { _from = from; for (int n = 0; n < 5; n++) _code = _code << 8 | Next(); }

        /// <summary>It has read far more than there was: this was no drawing.</summary>
        public bool Over => _from != null && _at > _from.Length + 8;
        private byte Next() => _at < _from!.Length ? _from[_at++] : (byte)(0 * _at++);

        // As in LZMA, only that a bit gets sure of itself more quickly: the words are short.
        private int Bit(string name, int part, int bit)
        {
            int ones = _known.GetValueOrDefault((name, part), 2048);
            uint bound = (_range >> 12) * (uint)ones;
            if (_from != null) bit = _code < bound ? 0 : 1;
            if (bit == 0) { _range = bound; ones += (4096 - ones) >> 3; }
            else { if (_from != null) _code -= bound; else _low += bound; _range -= bound; ones -= ones >> 3; }
            _known[(name, part)] = Math.Clamp(ones, 64, 4032);
            Shift();
            return bit;
        }

        private void Shift()
        {
            while (_range < 1 << 24)
            {
                _range <<= 8;
                if (_from != null) _code = _code << 8 | Next(); else Push();
            }
        }

        private void Push()
        {
            if (_low < 0xFF000000 || _low > uint.MaxValue)
            {
                byte more = (byte)(_low >> 32), held = _held;
                do { _to.Add((byte)(held + more)); held = 0xFF; } while (--_waiting != 0);
                _held = (byte)(_low >> 24);
            }
            _waiting++;
            _low = (_low & 0x00FFFFFF) << 8;
        }

        public byte[] Done()
        {
            for (int n = 0; n < 5; n++) Push();
            // The first byte is always 0, and the reader takes zeros for what is missing at the end.
            while (_to.Count > 3 && _to[^1] == 0) _to.RemoveAt(_to.Count - 1);
            return [.. _to];
        }

        /// <summary>A number of so many bits, each as likely as the other.</summary>
        public int Plain(int value, int bits)
        {
            int read = 0;
            for (int n = bits - 1; n >= 0; n--)
            {
                _range >>= 1;
                int bit = value >> n & 1;
                if (_from != null) { bit = _code < _range ? 0 : 1; if (bit == 1) _code -= _range; }
                else if (bit == 1) _low += _range;
                Shift();
                read = read << 1 | bit;
            }
            return read;
        }

        public bool Yes(string name, bool yes) => Bit(name, 0, yes ? 1 : 0) == 1;

        /// <summary>One of a few things that come again and again.</summary>
        public int Pick(string name, int value, int bits)
        {
            int read = 1;
            for (int n = bits - 1; n >= 0; n--) read = read << 1 | Bit(name, read, value >> n & 1);
            return read - (1 << bits);
        }

        /// <summary>0 or more, and small ones are short: first how many bits it has, then the bits.</summary>
        public int Number(string name, int value)
        {
            int size = 0, read = 1;
            while (size < 16 && Bit(name, size, value + 1 >> size + 1 > 0 ? 1 : 0) == 1) size++;
            for (int n = size - 1; n >= 0; n--) read = read << 1 | (n == size - 1 ? Bit(name, 100 + size, value + 1 >> n & 1) : Plain(value + 1 >> n & 1, 1));
            return read - 1;
        }

        /// <summary>The same, or -1 when there is none.</summary>
        public int Number(string name, int value, bool any) => Yes(name + "?", any) ? Number(name, value) : -1;

        public int Signed(string name, int value)
        {
            int size = Number(name, Math.Abs(value));
            return size == 0 ? 0 : Bit(name, 99, value < 0 ? 1 : 0) == 1 ? -size : size;
        }
    }
}
