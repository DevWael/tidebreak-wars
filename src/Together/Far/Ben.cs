using System.Globalization;
using System.Text;

namespace TidebreakWars.Together;

/// <summary>The writing of the torrents: numbers, strings, lists and tables. It reads what strangers send, so it has limits for depth and number.</summary>
internal static class Ben
{
    private const int Deepest = 5, Most = 400;

    /// <summary>A long, a byte[], a List or a Dictionary. Null when it is damaged or too much.</summary>
    public static Dictionary<string, object>? Read(ReadOnlySpan<byte> bytes)
    {
        int left = Most;
        return One(ref bytes, 0, ref left) as Dictionary<string, object>; // some send a few bytes too many
    }

    private static object? One(ref ReadOnlySpan<byte> from, int depth, ref int left)
    {
        if (from.Length < 2 || depth > Deepest || --left < 0) return null;
        switch (from[0])
        {
            case (byte)'i':
                int end = from[..Math.Min(from.Length, 24)].IndexOf((byte)'e');
                if (end < 2 || !long.TryParse(from[1..end], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number)) return null;
                from = from[(end + 1)..];
                return number;
            case (byte)'l':
                List<object> list = [];
                for (from = from[1..]; from.Length > 0 && from[0] != 'e';) if (One(ref from, depth + 1, ref left) is { } item) list.Add(item); else return null;
                if (from.Length == 0) return null;
                from = from[1..];
                return list;
            case (byte)'d':
                Dictionary<string, object> table = [];
                for (from = from[1..]; from.Length > 0 && from[0] != 'e';)
                {
                    if (Text(ref from) is not { } key || One(ref from, depth + 1, ref left) is not { } value) return null;
                    table[Encoding.Latin1.GetString(key)] = value;
                }
                if (from.Length == 0) return null;
                from = from[1..];
                return table;
            default: return Text(ref from);
        }
    }

    private static byte[]? Text(ref ReadOnlySpan<byte> from)
    {
        int colon = from[..Math.Min(from.Length, 6)].IndexOf((byte)':');
        if (colon < 1 || !int.TryParse(from[..colon], NumberStyles.None, CultureInfo.InvariantCulture, out int length) || length > from.Length - colon - 1) return null;
        byte[] text = from.Slice(colon + 1, length).ToArray();
        from = from[(colon + 1 + length)..];
        return text;
    }

    /// <summary>Strings, byte[]s, whole numbers, arrays and tables. The keys of a table have to be in order.</summary>
    public static byte[] Write(object what)
    {
        var all = new MemoryStream();
        Put(what);
        return all.ToArray();

        void Put(object one)
        {
            switch (one)
            {
                case int or long: Raw($"i{one}e"); break;
                case string text: Put(Encoding.Latin1.GetBytes(text)); break;
                case byte[] bytes: Raw($"{bytes.Length}:"); all.Write(bytes); break;
                case object[] list: Raw("l"); foreach (object item in list) Put(item); Raw("e"); break;
                case (string, object)[] table: Raw("d"); foreach ((string key, object value) in table) { Put(key); Put(value); } Raw("e"); break;
                default: throw new ArgumentException(one.GetType().Name);
            }
        }
        void Raw(string text) => all.Write(Encoding.ASCII.GetBytes(text));
    }
}
