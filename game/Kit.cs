using Godot;

namespace TidebreakWars.Game;

/// <summary>The few steps of which every page is made. No page has numbers or colours of its own for letters, keys and gaps. docs/design-system.md</summary>
public static class Kit
{
    // ---- Letters: five sizes. A longer language makes them smaller, never a page. ----

    public const int Small = 18, Text = 22, Title = 28, Page = 36, Great = 44;

    /// <summary>Only for the one golden key of the first screen and the set-up, and for the name of the coast there.</summary>
    public const int Vast = 72;

    /// <summary>The size of the system that is nearest. Only the name of the game on the first screen is larger.</summary>
    public static int Letters(int size) => size switch { <= 19 => Small, <= 24 => Text, <= 31 => Title, <= 39 => Page, < 60 => Great, _ => size };

    /// <summary>Only on the field of a battle, at units and places. In its panels 18 is the smallest.</summary>
    public const int Mark = 16;

    // ---- Keys: three heights ----

    /// <summary>Low: a choice, a tab or a small key. High: a key of the foot. Tall: the key that begins, and a key with two lines.</summary>
    public const float Low = 44, High = 56, Tall = 68;

    public static float Height(float high) => high switch { < 49 => Low, < 62 => High, < 80 => Tall, _ => high };

    // ---- Gaps: one unit and its multiples ----

    public const int Unit = 4;

    /// <summary>0, 4, 8, 12, 16, 24 or 32. When the letters are the largest, the smaller of two.</summary>
    public static int Gap(int gap)
    {
        if (gap <= 0) return gap;
        ReadOnlySpan<int> steps = [4, 8, 12, 16, 24, 32];
        int best = steps[0];
        foreach (int step in steps) if (Math.Abs(step - gap) < Math.Abs(best - gap) || Math.Abs(step - gap) == Math.Abs(best - gap) && !Menu.Tight) best = step;
        return best;
    }

    // ---- Colours, by what they mean ----

    /// <summary>Rest: words. Quiet: words that can wait. Chosen: the light of the sea. Changed: not as usual, and the one main key of a page.</summary>
    public static readonly Color Rest = Menu.Ink, Quiet = Menu.Quiet, Chosen = Menu.Sea, Changed = Menu.Gold, Ally = Look.Good, Enemy = Look.Bad, Warning = new("ff9a86"), Ground = Menu.Dark;
    /// <summary>For what is painted over the battle. Lit: the ground of what is chosen. Steel: that of a small field. Alarm: that of white words about a loss.</summary>
    public static readonly Color Lit = new("1f5f88"), Steel = new("12252f"), Alarm = new("a81f14");
    /// <summary>What holds a panel or a picture together: its corners and its edge. Gold would say that something can be won or was changed.</summary>
    public static readonly Color Corner = new("5f7d8c");
}
