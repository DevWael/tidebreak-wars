using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TidebreakWars.Rules;

namespace TidebreakWars.Saves;

/// <summary>Why a save was made.</summary>
public enum SaveKind : byte { Named, Quick, Auto }

/// <summary>What keeps a save from being loaded.</summary>
/// <remarks>Foreign: another person or another computer made it. Its match could count in the wrong record, and nobody knows who has changed it.</remarks>
public enum SaveTrouble : byte { None, Gone, NoSave, Damaged, OtherVersion, Foreign, Unreadable }

/// <summary>One place of a saved match.</summary>
/// <param name="Country">The id of a country, or null for none.</param>
/// <param name="Computer">The name of the level of the computer, or null for a person.</param>
/// <param name="Colour">As in <see cref="PlayerSetup"/>.</param>
public sealed record SavedPlace(int Side, string? Country = null, string? Computer = null, int? Colour = null);

/// <summary>Somebody who was in a match together when it was saved.</summary>
/// <param name="Player">His place in the match.</param>
/// <param name="Print">Made from the key of his computer, which cannot be found from it: so he is known again when he comes back.</param>
public sealed record SavedFriend(int Player, string Name, ulong Print);

/// <summary>What the page of saved matches shows of a save. It holds nothing about the person or the computer but the name that the player typed, and of friends the names that they typed.</summary>
public sealed record SaveHead
{
    public string Name { get; init; } = "";
    public SaveKind Kind { get; init; }
    /// <summary>In universal time.</summary>
    public DateTime Saved { get; init; }
    /// <summary>Counts up with every save in the folder and says which is the newer one. The time cannot: somebody may set the clock back.</summary>
    public long Number { get; init; }
    internal const long MostNumber = 1L << 60;
    /// <summary>The version of the game, for the player to read.</summary>
    public string Game { get; init; } = "";
    /// <summary>Tells every build apart, because a match goes on in the same way only with the same rules.</summary>
    public string Build { get; init; } = "";
    /// <summary>A number drawn by chance when the match began. All saves of a match have the same, so it counts only once.</summary>
    public string Match { get; init; } = "";
    /// <summary>How often the player went back to an earlier moment of this match.</summary>
    public int WentBack { get; init; }
    /// <summary>The code of the table, when friends from other houses were there: they find it again with the same one.</summary>
    public string Code { get; init; } = "";
    public string Map { get; init; } = "";
    public string Mode { get; init; } = "";
    /// <summary>The title of the mission, or nothing.</summary>
    public string Mission { get; init; } = "";
    /// <summary>The fight of the conquest that it decides, as in MatchSetup, or 0.</summary>
    public int War { get; init; }
    public int Tick { get; init; }
    /// <summary>The place of the player in <see cref="Players"/>.</summary>
    public int Me { get; init; }
    public SavedPlace[] Players { get; init; } = [];
    /// <summary>All persons of a match together, the player too, or null when it was played alone.</summary>
    public SavedFriend[]? Friends { get; init; }
    /// <summary>It can be gone on with together. A battle of the war is played again from the map: docs/war-together.md.</summary>
    public bool IsForFriends => Friends is { Length: > 1 } && War == 0;

    /// <summary>The facts about a match as it is now.</summary>
    public static SaveHead Of(Match match, int me) => new()
    {
        Map = match.Setup.Map, Mission = match.MissionPlan?.Title ?? "", Mode = match.Mission != null ? "Mission" : match.Survival != null ? "Survival" : match.Isle != null ? "Isle" : match.Harbour != null ? "Harbour" : match.Setup.Mode.ToString(), War = match.Setup.War, Tick = match.World.Tick, Me = me,
        Players = [.. match.Setup.Players.Select(p => new SavedPlace(p.Side, p.Country, p.Computer?.ToString(), p.Colour))],
    };

    internal bool MakesSense =>
        (object?)Name is not null && Name.Length <= 200 && (object?)Game is not null && (object?)Build is not null && (object?)Match is { } && Match.Length is > 0 and <= 64 && (object?)Map is not null && (object?)Mode is not null && (object?)Mission is not null
        && Enum.IsDefined(Kind) && Saved.Year is > 2000 and < 9999 && Number is >= 0 and <= MostNumber && Tick >= 0 && WentBack >= 0 && (object?)Players is not null && Players.Length is > 0 and <= 64 && Me >= 0 && Me < Players.Length && Players.All(p => (object?)p is not null)
        && (Friends is not { } friends || friends.Length <= Players.Length && friends.All(f => (object?)f is not null && (object?)f.Name is not null && f.Name.Length <= 200 && f.Player >= 0 && f.Player < Players.Length) && friends.Select(f => f.Player).Distinct().Count() == friends.Length);
}

/// <summary>Bytes that are packed already.</summary>
/// <param name="Length">How many they were.</param>
public sealed record Packed(int Length, ReadOnlyMemory<byte> Bytes)
{
    private const int Room = 1 << 16;

    public static Packed Of(byte[] bytes) => Of(into => into(bytes));

    /// <param name="write">Gives all of them, in pieces of any size.</param>
    public static Packed Of(Action<Action<ReadOnlySpan<byte>>> write)
    {
        var small = new MemoryStream();
        int length = 0, used = 0;
        using (var zip = new DeflateStream(small, CompressionLevel.Fastest, true))
        {
            byte[] room = System.Buffers.ArrayPool<byte>.Shared.Rent(Room);
            write(piece =>
            {
                length += piece.Length;
                if (piece.Length > Room - used) { zip.Write(room, 0, used); used = 0; }
                if (piece.Length > Room) { zip.Write(piece); return; }
                piece.CopyTo(room.AsSpan(used));
                used += piece.Length;
            });
            zip.Write(room, 0, used);
            System.Buffers.ArrayPool<byte>.Shared.Return(room);
        }
        return new Packed(length, small.GetBuffer().AsMemory(0, (int)small.Length));
    }
}

/// <summary>
/// The file of one saved match:
/// <code>
/// TBWSAVE and the version of this layout            8 bytes
/// length of the head, the head as JSON              read alone for the list of saves
/// length of the picture, the picture
/// SHA-256 of all this
/// for the match and for the screen: the length unpacked and packed, and the bytes
/// a seal that only this installation can make       32 bytes
/// SHA-256 of everything before it                   32 bytes, always the last: so a damaged file and one of another version are told apart
/// </code>
/// </summary>
public static class SaveFile
{
    private static ReadOnlySpan<byte> Magic => "TBWSAVE"u8;
    private const byte Layout = (byte)'1';
    private const int Sum = 32, MostHead = 1 << 16, MostPicture = 1 << 22;
    /// <summary>No honest save is larger, packed or not: the largest map has less than 200 MB in all.</summary>
    private const int Largest = 1 << 29;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>The build of the rules, of the coasts and of the saves, and of whoever else keeps something in a save.</summary>
    public static string BuildOf(params Type[] others) =>
        Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(string.Join(" ", others.Prepend(typeof(NewCoast.Coast)).Prepend(typeof(SaveFile)).Prepend(typeof(Match)).Select(t => t.Module.ModuleVersionId)))))[..16];

    /// <param name="key">32 bytes that only this installation has.</param>
    public static byte[] Pack(SaveHead head, ReadOnlySpan<byte> picture, byte[] match, byte[] screen, byte[] key) => Pack(head, picture, Packed.Of(match), screen, key);

    /// <param name="key">32 bytes that only this installation has.</param>
    public static byte[] Pack(SaveHead head, ReadOnlySpan<byte> picture, Packed match, byte[] screen, byte[] key)
    {
        if (!head.MakesSense) throw new ArgumentException("The head of the save makes no sense", nameof(head));
        using var file = new MemoryStream(match.Bytes.Length + screen.Length + picture.Length + 4096);
        file.Write(Magic);
        file.WriteByte(Layout);
        Block(file, JsonSerializer.SerializeToUtf8Bytes(head, Json));
        Block(file, picture);
        file.Write(SHA256.HashData(Sofar()));
        Put(match);
        Put(Packed.Of(screen));
        file.Write(HMACSHA256.HashData(key, Sofar()));
        file.Write(SHA256.HashData(Sofar()));
        return file.ToArray();

        ReadOnlySpan<byte> Sofar() => file.GetBuffer().AsSpan(0, (int)file.Length);

        void Put(Packed bytes)
        {
            Number(file, bytes.Length);
            Block(file, bytes.Bytes.Span);
        }
    }

    private static void Number(Stream into, int number)
    {
        Span<byte> four = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(four, number);
        into.Write(four);
    }

    private static void Block(Stream into, ReadOnlySpan<byte> bytes)
    {
        Number(into, bytes.Length);
        into.Write(bytes);
    }

    /// <summary>Reads the head and the picture alone, for a list of many saves. What it says may still be of another version or person.</summary>
    public static (SaveTrouble Trouble, SaveHead? Head, byte[] Picture) Front(Stream file)
    {
        try
        {
            var start = new byte[12];
            if (file.ReadAtLeast(start, 12, false) < 12 || !start.AsSpan(0, Magic.Length).SequenceEqual(Magic)) return (SaveTrouble.NoSave, null, []);
            if (start[Magic.Length] != Layout) return (SaveTrouble.OtherVersion, null, []);
            int length = BinaryPrimitives.ReadInt32LittleEndian(start.AsSpan(8));
            if (length is <= 0 or > MostHead) return (SaveTrouble.Damaged, null, []);
            var head = new byte[length + 4];
            file.ReadExactly(head);
            int picture = BinaryPrimitives.ReadInt32LittleEndian(head.AsSpan(length));
            if (picture is < 0 or > MostPicture) return (SaveTrouble.Damaged, null, []);
            var rest = new byte[picture + Sum];
            file.ReadExactly(rest);
            if (!SHA256.HashData([.. start, .. head, .. rest.AsSpan(0, picture)]).AsSpan().SequenceEqual(rest.AsSpan(picture))) return (SaveTrouble.Damaged, null, []);
            var read = JsonSerializer.Deserialize<SaveHead>(head.AsSpan(0, length), Json);
            return read is { MakesSense: true } ? (SaveTrouble.None, read, rest[..picture]) : (SaveTrouble.Damaged, null, []);
        }
        catch (Exception problem) when (problem is EndOfStreamException or JsonException or NotSupportedException or InvalidOperationException) { return (SaveTrouble.Damaged, null, []); }
    }

    /// <summary>Opens a whole save. Nothing of it is used before all of it is known to be whole, of this build and from here.</summary>
    /// <param name="build">Of this game: see <see cref="BuildOf"/>.</param>
    public static (SaveTrouble Trouble, SaveHead? Head, byte[] Match, byte[] Screen) Open(byte[] file, byte[] key, string build)
    {
        if (file.Length < Magic.Length + 1 || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic)) return Not(SaveTrouble.NoSave);
        if (file.Length < 2 * Sum + 12 || !SHA256.HashData(file.AsSpan(0, file.Length - Sum)).AsSpan().SequenceEqual(file.AsSpan(file.Length - Sum))) return Not(SaveTrouble.Damaged);
        (SaveTrouble trouble, SaveHead? head, byte[] picture) = Front(new MemoryStream(file, false));
        if (trouble != SaveTrouble.None) return Not(trouble);
        if (head!.Build != build || MapFile.IsGone(head.Map)) return Not(SaveTrouble.OtherVersion);
        ReadOnlySpan<byte> sealed_ = file.AsSpan(0, file.Length - 2 * Sum);
        if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, sealed_), file.AsSpan(file.Length - 2 * Sum, Sum))) return Not(SaveTrouble.Foreign);
        try
        {
            int at = 8 + 4 + BinaryPrimitives.ReadInt32LittleEndian(sealed_[8..]) + 4 + picture.Length + Sum;
            byte[] match = Unpacked(sealed_), screen = Unpacked(sealed_);
            return at == sealed_.Length ? (SaveTrouble.None, head, match, screen) : Not(SaveTrouble.Damaged);

            byte[] Unpacked(ReadOnlySpan<byte> all)
            {
                int length = BinaryPrimitives.ReadInt32LittleEndian(all[at..]), packed = BinaryPrimitives.ReadInt32LittleEndian(all[(at + 4)..]);
                if (length is < 0 or > Largest || packed < 0 || packed > all.Length - at - 8 || length / 1100 > packed) throw new InvalidDataException(); // nothing can be packed smaller than that
                var bytes = new byte[length];
                using var zip = new DeflateStream(new MemoryStream(file, at + 8, packed, false), CompressionMode.Decompress);
                zip.ReadExactly(bytes);
                at += 8 + packed;
                return zip.ReadByte() < 0 ? bytes : throw new InvalidDataException();
            }
        }
        catch (Exception problem) when (problem is InvalidDataException or EndOfStreamException or ArgumentException) { return Not(SaveTrouble.Damaged); }

        static (SaveTrouble, SaveHead?, byte[], byte[]) Not(SaveTrouble trouble) => (trouble, null, [], []);
    }
}
