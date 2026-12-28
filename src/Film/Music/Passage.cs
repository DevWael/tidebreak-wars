using System.Globalization;
using TidebreakWars.Rules;

namespace TidebreakWars.Film.Music;

/// <summary>What a passage is good for: only its low end is busy, calm, with a tune in front, the usual fight, its strongest bars, the bars after the key has gone up, a dark break, drums alone.</summary>
public enum Use : byte { Low, Calm, Lead, Open, Fight, Great, Ahead, Break, Drums }

/// <summary>A piece of music that keeps its tempo from the first bar to the last, so that a bar can be joined to a bar of another.</summary>
/// <param name="First">Seconds of its first bar line.</param>
/// <param name="Key">"Em" is E minor.</param>
public sealed record Piece(string File, double Tempo, double First, string Key, Passage[] Passages)
{
    /// <summary>Four beats, in seconds.</summary>
    public double Bar => 240 / Tempo;
    public double Beat => 60 / Tempo;
    public double AtBar(double bar) => First + bar * Bar;
    public double BarAt(double seconds) => (seconds - First) / Bar;

    /// <summary>Half tones from D up or down to its key, never more than six: for the long low tone, which is a D.</summary>
    public int FromD
    {
        get
        {
            int tone = "C D EF G A B".IndexOf(Key[0]) + (Key.Contains('#') ? 1 : 0) - 2;
            return tone > 6 ? tone - 12 : tone;
        }
    }

    /// <summary>All pieces that a battle can have: data/game/music.csv, which tools/sounds/score.py measures.</summary>
    public static readonly IReadOnlyList<Piece> All = Read(Catalogue.BuiltIn("music.csv"));
    public static Piece Find(string file) => All.First(p => p.File == file);

    internal static Piece[] Read(string table)
    {
        string[][] rows = [.. table.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Skip(1).Select(line => line.Split(','))];
        static double Number(string cell) => double.Parse(cell, CultureInfo.InvariantCulture);
        return [.. rows.GroupBy(r => r[0]).Select(g => new Piece(g.Key, Number(g.First()[1]), Number(g.First()[2]), g.First()[3], [.. g.Select(r => new Passage(int.Parse(r[4]), int.Parse(r[5]), Enum.Parse<Use>(r[6], true), Number(r[7]), Number(r[8])))]))];
    }
}

/// <summary>Some bars of a piece that belong together. One can go in at its beginning and out at every bar.</summary>
/// <param name="To">The bar after its last one.</param>
/// <param name="Loud">In LUFS.</param>
/// <param name="Under">The same when only what is below 260 Hz is left.</param>
public sealed record Passage(int From, int To, Use Use, double Loud, double Under)
{
    public int Bars => To - From;
}
