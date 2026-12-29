namespace TidebreakWars.Rules;

public enum GoldSize : byte { Small, Large, Great }

/// <summary>Gold that lies on the map. Trucks take it away, and it grows again slowly.</summary>
public sealed class GoldField(GoldSize size, int cell, int x, int y, int sides)
{
    public readonly GoldSize Size = size;
    public readonly int Cell = cell, X = x, Y = y; // mm
    /// <summary>What lies there, in brine-fire.</summary>
    public int Left = Holds(size);
    /// <summary>What each side saw there when it looked last. Before that it is what everybody expects: a whole field.</summary>
    public readonly int[] Seen = [.. Enumerable.Repeat(Holds(size), sides)];

    /// <summary>The land has not brought it up yet: see Match.Wild.cs. Until then it is not there for anybody.</summary>
    public bool Asleep;

    /// <summary>The land has brought it up in this match. It lies loose, and a truck is full in a third of the time.</summary>
    public bool Fresh;

    public int Full => Holds(Size);
    public int Radius => Reach(Size);
    /// <summary>What grows in a minute.</summary>
    public int Grows => Size switch { GoldSize.Small => 90, GoldSize.Large => 250, _ => 450 };

    public static int Holds(GoldSize size) => size switch { GoldSize.Small => 9000, GoldSize.Large => 24_000, _ => 45_000 };
    /// <summary>From its middle to its edge, in mm.</summary>
    public static int Reach(GoldSize size) => size switch { GoldSize.Small => 12_000, GoldSize.Large => 17_000, _ => 23_000 };
}
