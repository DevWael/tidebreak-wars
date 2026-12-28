namespace TidebreakWars.NewCoast;

/// <summary>
/// Numbers that are the same on every computer. The land of a new coast is worked out with fractions, and the rules stand on it. Plus, minus, times,
/// divide, root and floor of float and double give the same bits everywhere (IEEE 754, and .NET never melts two of them into one). Sines and powers come
/// from the system and do not. So nothing in this project calls Math.Sin, Cos, Tan, Atan2, Exp, Log or Pow, nor adds numbers up in an order that threads
/// decide: what is needed stands here. A test looks for them.
/// </summary>
internal static class Exact
{
    public const float Pi = 3.14159274f, Turn = 6.28318548f;

    public static float Sin(double a)
    {
        // To -1/4 .. 1/4 of a turn, and then a series.
        double t = a * 0.15915494309189535;
        t -= Math.Floor(t + 0.5);
        if (t > 0.25) t = 0.5 - t; else if (t < -0.25) t = -0.5 - t;
        double x = t * 6.283185307179586, q = x * x;
        return (float)(x * (1 + q * (-1.0 / 6 + q * (1.0 / 120 + q * (-1.0 / 5040 + q * (1.0 / 362880 - q / 39916800))))));
    }

    public static float Cos(double a) => Sin(a + 1.5707963267948966);

    /// <summary>The direction of (x, y) from the east on, -pi to pi.</summary>
    public static float Atan2(double y, double x)
    {
        double ax = Math.Abs(x), ay = Math.Abs(y);
        if (ax + ay == 0) return 0;
        bool steep = ay > ax;
        double t = steep ? ax / ay : ay / ax, add = 0;
        if (t > 0.4142135623730951) (t, add) = ((t - 1) / (t + 1), 0.7853981633974483);
        double q = t * t, a = add + t * (1 + q * (-1.0 / 3 + q * (1.0 / 5 + q * (-1.0 / 7 + q * (1.0 / 9 + q * (-1.0 / 11 + q * (1.0 / 13 - q / 15)))))));
        if (steep) a = 1.5707963267948966 - a;
        if (x < 0) a = 3.141592653589793 - a;
        return (float)(y < 0 ? -a : a);
    }

    public static float Sqrt(double v) => (float)Math.Sqrt(v);
    public static float Hypot(double x, double y) => (float)Math.Sqrt(x * x + y * y);
    public static int Floor(double v) => (int)Math.Floor(v);

    /// <summary>0 below a, 1 above b, smooth in between. Also with a above b.</summary>
    public static float Step(float a, float b, float x)
    {
        float t = (x - a) / (b - a);
        t = t < 0 ? 0 : t > 1 ? 1 : t;
        return t * t * (3 - 2 * t);
    }

    public static float Mix(float a, float b, float t) => a + (b - a) * t;
    public static float Clamp(float v, float least, float most) => v < least ? least : v > most ? most : v;

    /// <summary>A value between points: at[n] belongs to value[n]. Beyond the ends it stays.</summary>
    public static float Table(ReadOnlySpan<float> at, ReadOnlySpan<float> value, float x)
    {
        if (x <= at[0]) return value[0];
        for (int n = 1; n < at.Length; n++)
            if (x < at[n]) return value[n - 1] + (value[n] - value[n - 1]) * ((x - at[n - 1]) / (at[n] - at[n - 1]));
        return value[at.Length - 1];
    }

    /// <summary>A soft roof: up to `from` nothing changes, and above it never gets higher than `most`.</summary>
    public static float Under(float v, float from, float most) => v <= from ? v : from + (most - from) * ((v - from) / (v - from + most - from));
}

/// <summary>The dice of a coast.</summary>
internal sealed class Dice(ulong seed)
{
    private ulong _at = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;

    public ulong Next()
    {
        ulong z = _at += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>0 up to count - 1.</summary>
    public int Of(int count) => (int)(Next() % (ulong)count);
    /// <summary>From 0 up to 1.</summary>
    public float Share() => (Next() >> 40) / 16777216f;
    public float Between(float a, float b) => a + (b - a) * Share();
    public bool Luck(float chance) => Share() < chance;
    public T One<T>(params T[] of) => of[Of(of.Length)];
    /// <summary>Mostly near 0, seldom more than 2 away from it.</summary>
    public float Bell() => (Share() + Share() + Share() - 1.5f) * 1.6f;
    public Dice Part(int number) => new(_at ^ (ulong)(number + 1) * 0xD1B54A32D192ED03UL);
}
