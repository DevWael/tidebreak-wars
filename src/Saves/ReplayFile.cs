using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>How the match went for the player. Left: he left it before it was decided.</summary>
public enum ReplayResult : byte { Left, Won, Lost }

/// <summary>What the page of replays shows of a match. It holds nothing about the person or the computer but the names that the players typed.</summary>
public sealed record ReplayHead
{
    /// <summary>The number of the match: see <see cref="SaveHead.Match"/>.</summary>
    public string Match { get; init; } = "";
    /// <summary>When it ended, in universal time.</summary>
    public DateTime Played { get; init; }
    /// <summary>Counts up with every replay and says which is the newer one, also when somebody sets the clock back.</summary>
    public long Number { get; init; }
    public string Game { get; init; } = "";
    /// <summary>Of the rules: see <see cref="ReplayFile.Build"/>.</summary>
    public string Build { get; init; } = "";
    public string Map { get; init; } = "";
    public string Mode { get; init; } = "";
    public string Mission { get; init; } = "";
    public int Ticks { get; init; }
    public ReplayResult Result { get; init; }
    public int Me { get; init; }
    public SavedPlace[] Players { get; init; } = [];
    /// <summary>What the persons of the match are called, by their places. Null in a replay from before there were names.</summary>
    public Dictionary<int, string>? Persons { get; init; }

    public static ReplayHead Of(Match match, int me, ReplayResult result)
    {
        SaveHead head = SaveHead.Of(match, me);
        return new() { Map = head.Map, Mode = head.Mode, Mission = head.Mission, Ticks = head.Tick, Me = me, Players = head.Players, Result = result };
    }

    internal bool MakesSense =>
        (object?)Mission is not null && (object?)Match is not null && Match.Length is > 0 and <= 64 && Played.Year is > 2000 and < 9999 && Number is >= 0 and <= SaveHead.MostNumber && (object?)Game is not null && (object?)Build is not null && (object?)Map is not null && (object?)Mode is not null
        && Ticks >= 0 && Enum.IsDefined(Result) && (object?)Players is not null && Players.Length is > 0 and <= 64 && Me >= 0 && Me < Players.Length && Players.All(p => (object?)p is not null)
        && (Persons is not { } persons || persons.Count <= Players.Length && persons.All(p => p.Key >= 0 && p.Key < Players.Length && (object?)p.Value is not null && p.Value.Length <= 200));
}

/// <summary>
/// The file of one replay:
/// <code>
/// TBWPLAY and the version of this layout            8 bytes
/// length of the head, the head as JSON              read alone for the list
/// SHA-256 of all this
/// the tape: the length unpacked and packed, and the bytes
/// SHA-256 of everything before it                   32 bytes, always the last
/// </code>
/// It needs no seal: nothing of a replay counts anywhere.
/// </summary>
public static class ReplayFile
{
    private static ReadOnlySpan<byte> Magic => "TBWPLAY"u8;
    private const byte Layout = (byte)'1';
    private const int Sum = 32, MostHead = 1 << 16, Largest = 1 << 28;
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>A replay is the same match only with the same rules and maps. The screen may change: a new version that leaves the rules alone still shows it.</summary>
    public static string Build { get; } = SaveFile.BuildOf();

    public static byte[] Pack(ReplayHead head, Tape tape)
    {
        if (!head.MakesSense) throw new ArgumentException("The head of the replay makes no sense", nameof(head));
        byte[] all = Things.Write(tape), about = JsonSerializer.SerializeToUtf8Bytes(head, Json);
        using var file = new MemoryStream();
        file.Write(Magic);
        file.WriteByte(Layout);
        Number(about.Length);
        file.Write(about);
        file.Write(SHA256.HashData(Sofar()));
        using var small = new MemoryStream();
        using (var zip = new DeflateStream(small, CompressionLevel.Optimal, true)) zip.Write(all);
        Number(all.Length);
        Number((int)small.Length);
        small.WriteTo(file);
        file.Write(SHA256.HashData(Sofar()));
        return file.ToArray();

        ReadOnlySpan<byte> Sofar() => file.GetBuffer().AsSpan(0, (int)file.Length);
        void Number(int number) => file.Write(BitConverter.IsLittleEndian ? BitConverter.GetBytes(number) : [.. BitConverter.GetBytes(number).Reverse()]);
    }

    /// <summary>Reads the head alone.</summary>
    public static (SaveTrouble Trouble, ReplayHead? Head) Front(Stream file)
    {
        try
        {
            var start = new byte[12];
            if (file.ReadAtLeast(start, 12, false) < 12 || !start.AsSpan(0, Magic.Length).SequenceEqual(Magic)) return (SaveTrouble.NoSave, null);
            if (start[Magic.Length] != Layout) return (SaveTrouble.OtherVersion, null);
            int length = BinaryPrimitives.ReadInt32LittleEndian(start.AsSpan(8));
            if (length is <= 0 or > MostHead) return (SaveTrouble.Damaged, null);
            var rest = new byte[length + Sum];
            file.ReadExactly(rest);
            if (!SHA256.HashData([.. start, .. rest.AsSpan(0, length)]).AsSpan().SequenceEqual(rest.AsSpan(length))) return (SaveTrouble.Damaged, null);
            return JsonSerializer.Deserialize<ReplayHead>(rest.AsSpan(0, length), Json) is { MakesSense: true } head ? (SaveTrouble.None, head) : (SaveTrouble.Damaged, null);
        }
        catch (Exception problem) when (problem is EndOfStreamException or JsonException or NotSupportedException or InvalidOperationException) { return (SaveTrouble.Damaged, null); }
    }

    /// <summary>Opens a whole replay. The tape is only read when all of the file is whole and of these rules.</summary>
    public static (SaveTrouble Trouble, ReplayHead? Head, Tape? Tape) Open(byte[] file, string build)
    {
        if (file.Length < Magic.Length + 1 || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic)) return (SaveTrouble.NoSave, null, null);
        if (file.Length < 2 * Sum + 20 || !SHA256.HashData(file.AsSpan(0, file.Length - Sum)).AsSpan().SequenceEqual(file.AsSpan(file.Length - Sum))) return (SaveTrouble.Damaged, null, null);
        (SaveTrouble trouble, ReplayHead? head) = Front(new MemoryStream(file, false));
        if (trouble != SaveTrouble.None) return (trouble, null, null);
        if (head!.Build != build || MapFile.IsGone(head.Map)) return (SaveTrouble.OtherVersion, head, null);
        try
        {
            int at = 12 + BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(8)) + Sum;
            int length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at)), packed = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + 4));
            if (length is < 0 or > Largest || packed < 0 || packed != file.Length - Sum - at - 8 || length / 1100 > packed) return (SaveTrouble.Damaged, head, null);
            var all = new byte[length];
            using var zip = new DeflateStream(new MemoryStream(file, at + 8, packed, false), CompressionMode.Decompress);
            zip.ReadExactly(all);
            Tape tape = Things.Read<Tape>(all);
            return tape.MakesSense() ? (SaveTrouble.None, head, tape) : (SaveTrouble.Damaged, head, null);
        }
        catch (Exception problem) when (problem is InvalidDataException or EndOfStreamException or ArgumentException or BrokenSaveException) { return (SaveTrouble.Damaged, head, null); }
    }
}
