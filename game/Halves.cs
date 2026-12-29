using System.Numerics;
using System.Runtime.InteropServices;

namespace TidebreakWars.Game;

/// <summary>Many numbers at once into the short form that the graphics card gets, to the last bit the same as (Half) of each. A map of 2 km has forty million of them.</summary>
internal static class Halves
{
    /// <summary>Not for what is no number (NaN).</summary>
    public static void Of(ReadOnlySpan<float> from, Span<Half> to)
    {
        ReadOnlySpan<Vector<float>> wide = MemoryMarshal.Cast<float, Vector<float>>(from);
        Span<Vector<ushort>> made = MemoryMarshal.Cast<Half, Vector<ushort>>(to[..from.Length]);
        for (int n = 0; n < made.Length; n++) made[n] = Vector.Narrow(Bits(wide[n * 2]), Bits(wide[n * 2 + 1]));
        for (int n = made.Length * Vector<ushort>.Count; n < from.Length; n++) to[n] = (Half)from[n];
    }

    // The way of .NET itself for one number: a sum with the right power of two rounds it, and what is left are the bits.
    private static Vector<uint> Bits(Vector<float> number)
    {
        Vector<uint> sign = Vector.AsVectorUInt32(number) & new Vector<uint>(0x80000000);
        number = Vector.Min(Vector.Abs(number), new Vector<float>(65520));
        Vector<uint> power = (Vector.AsVectorUInt32(Vector.Max(number, new Vector<float>(BitConverter.UInt32BitsToSingle(0x38800000)))) & new Vector<uint>(0x7F800000)) + new Vector<uint>(0x06800000);
        Vector<uint> bits = Vector.AsVectorUInt32(number + Vector.AsVectorSingle(power)) - new Vector<uint>(0x3F000000);
        return bits + (bits >>> 13) | sign >>> 16;
    }
}
