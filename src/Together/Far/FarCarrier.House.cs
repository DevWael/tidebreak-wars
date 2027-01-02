using System.Net;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

// In the same house nobody has to ask the phone book: the table answers there itself, to everybody or only to those who show that they have the code.
public sealed partial class FarCarrier
{
    /// <summary>A question in the house for this table: with another number each time it looks different, and it tells nobody the code.</summary>
    internal byte[]? HouseSign(ulong question) => _keys == null ? null : HMACSHA256.HashData(_keys.House, BitConverter.GetBytes(question));

    /// <summary>The question is as long as the answer, so that nobody can make me shout at somebody else.</summary>
    internal static Parcel AskForCode(ulong question) => new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.AskCode).Long(question).Raw(new byte[16]);

    // Somebody has typed the address of this computer, as one did before there were codes.
    private void AnswerHouse(ReadOnlySpan<byte> letter, IPEndPoint from, long now)
    {
        if (!Near || !Leads || !OfHouseOrOwnNetwork(from.Address) || letter.Length != 4 + 1 + 8 + 16) return;
        var question = new Unpacking(letter);
        if (!question.Raw(4).SequenceEqual(HouseCall.Mark) || question.One<HouseCall.Kind>() != HouseCall.Kind.AskCode) return;
        int count = _answered.GetValueOrDefault(from.Address);
        if (count >= 6 || _answered.Count >= 40) return;
        _answered[from.Address] = count + 1;
        _inner.Send(from, new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.Code).Long(question.Long()).Text(Code.Text).Written);
    }

    private static bool OfHouseOrOwnNetwork(IPAddress address) => HouseCall.IsOfHouse(address) || address.GetAddressBytes() is [100, >= 64 and < 128, ..]; // 100.64: a private network between friends
}
