using System.Net;
using System.Security.Cryptography;

namespace TidebreakWars.Together;

// In the same house nobody has to ask the phone book: the table answers there itself, to everybody or only to those who show that they have the code.
public sealed partial class FarCarrier
{
    /// <summary>A question in the house for this table: with another number each time it looks different, and it tells nobody the code.</summary>
    internal byte[]? HouseSign(ulong question) => _keys == null ? null : HMACSHA256.HashData(_keys.House, BitConverter.GetBytes(question));

    /// <summary>Somebody in the house has shown that he has the code, or that he is a friend from before.</summary>
    internal bool IsSign(ulong question, ReadOnlySpan<byte> shown) => HouseSign(question) is { } right && CryptographicOperations.FixedTimeEquals(right, shown)
        || _circle != null && CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(_circle.House, BitConverter.GetBytes(question)), shown);

    private System.Net.Sockets.Socket? _house;
    private long _houseAt = -100_000;
    private readonly Queue<ulong> _questions = new();

    // Who has typed a code calls into the house once a second, and only the table with this code answers.
    private void CallHouse(long now)
    {
        if (!_settings.CallsHouse || Leads || !Seeks || _friends.Count > 0) { _house?.Dispose(); _house = null; return; }
        if (now - _houseAt >= 1000)
        {
            _houseAt = now;
            try { _house ??= HouseCall.Open(0, false); } catch (System.Net.Sockets.SocketException) { return; }
            ulong question = HouseCall.Draw();
            _questions.Enqueue(question);
            if (_questions.Count > 3) _questions.Dequeue();
            Parcel call = new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.WithCode).Long(question).Raw(HouseSign(question));
            foreach (IPAddress address in HouseCall.Everybody()) HouseCall.Send(_house, new IPEndPoint(address, _settings.HousePort), call);
        }
        for (int n = 0; _house != null && n < 50 && HouseCall.Receive(_house, _open, out IPEndPoint from) is >= 0 and var length; n++)
            try
            {
                var letter = new Unpacking(_open.AsSpan(0, length));
                if (!letter.Raw(4).SequenceEqual(HouseCall.Mark) || letter.One<HouseCall.Kind>() != HouseCall.Kind.ThatIsMe || !_questions.Contains(letter.Long())) continue;
                Found = true;
                KnockAt(new IPEndPoint(from.Address, letter.Num(1, 65535)));
            }
            catch (BadParcelException) { }
    }

    /// <summary>The question is as long as the answer, so that nobody can make me shout at somebody else.</summary>
    internal static Parcel AskForCode(ulong question) => new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.AskCode).Long(question).Raw(new byte[16]);

    // Somebody has typed the address of this computer, as one did before there were codes.
    private void AnswerHouse(ReadOnlySpan<byte> letter, IPEndPoint from, long now)
    {
        if (!Near || !Leads || !HouseCall.IsBeside(from.Address) || letter.Length != 4 + 1 + 8 + 16) return;
        var question = new Unpacking(letter);
        if (!question.Raw(4).SequenceEqual(HouseCall.Mark) || question.One<HouseCall.Kind>() != HouseCall.Kind.AskCode) return;
        int count = _answered.GetValueOrDefault(from.Address);
        if (count >= 6 || _answered.Count >= 40) return;
        _answered[from.Address] = count + 1;
        _inner.Send(from, new Parcel().Raw(HouseCall.Mark).Byte((byte)HouseCall.Kind.Code).Long(question.Long()).Text(Code.Text).Written);
    }
}
