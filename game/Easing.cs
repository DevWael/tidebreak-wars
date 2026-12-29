using Godot;

namespace TidebreakWars.Game;

/// <summary>What of the computer is too slow. Nothing: neither of the two is busy enough to hold up the pictures.</summary>
[Flags]
public enum Slow { Nothing = 0, Card = 1, Processor = 2 }

/// <summary>
/// What a computer that is a little too slow loses, and in which order: first what nobody misses, in small steps, and only what
/// helps. Fewer points help a graphics card and do nothing for a processor. Far too slow is something else: see Graphics.Easier.
/// </summary>
public static class Easing
{
    /// <summary>Whether one sees that it is gone. What nobody sees may go before the game stutters, and only what one sees is told.</summary>
    public enum Miss { Nobody, Hardly, Seen }

    /// <summary>One thing less: a setting that goes down to a value, or without one a part of the lines that the player chose.</summary>
    public readonly record struct Rung(Miss Miss, Setting? Setting, float To);

    /// <summary>The settings in use and the lines of the 3D picture.</summary>
    public readonly record struct Look(int[] Values, float Lines);

    // Smoothing and contact shading come late: without them the graphics card needs other programs, which can hold up a picture.
    // The first steps only change numbers.
    public static readonly Rung[] ForCard =
    [
        new(Miss.Nobody, null, 0.92f), new(Miss.Nobody, Setting.Shadows, 3), new(Miss.Nobody, Setting.Shadows, 2), new(Miss.Nobody, null, 0.85f),
        new(Miss.Hardly, Setting.Shade, 0), new(Miss.Hardly, Setting.UnitDetail, 1), new(Miss.Hardly, Setting.Effects, 1), new(Miss.Hardly, Setting.Scenery, 1), new(Miss.Hardly, null, 0.72f),
        new(Miss.Seen, Setting.Water, 0), new(Miss.Seen, Setting.Glow, 0), new(Miss.Seen, Setting.Smoothing, 1), new(Miss.Seen, Setting.Shadows, 1), new(Miss.Seen, null, 0.6f),
        new(Miss.Seen, Setting.UnitDetail, 0), new(Miss.Seen, Setting.Filtering, 0), new(Miss.Seen, Setting.Effects, 0), new(Miss.Seen, Setting.Scenery, 0), new(Miss.Seen, null, 0), new(Miss.Seen, Setting.Shadows, 0),
    ];

    /// <summary>All that may go while somebody plays with what he chose. Nothing of it makes a picture or a program of the graphics card anew.</summary>
    public static readonly Rung[] ForChosen = [new(Miss.Nobody, Setting.Effects, 1), new(Miss.Nobody, Setting.Scenery, 1)];

    /// <summary>The next of these, or the same again when all of them are gone.</summary>
    public static Look Quieter(Look now)
    {
        if (Array.Find(ForChosen, r => now.Values[(int)r.Setting!] > r.To) is not { Setting: { } setting } rung) return now;
        int[] next = [.. now.Values];
        next[(int)setting] = (int)rung.To;
        return now with { Values = next };
    }

    // Contact shading makes the engine go through everything twice, and so do the shadows.
    public static readonly Rung[] ForProcessor =
    [
        new(Miss.Nobody, Setting.Effects, 1), new(Miss.Nobody, Setting.Scenery, 1), new(Miss.Hardly, Setting.Shade, 0),
        new(Miss.Seen, Setting.Effects, 0), new(Miss.Seen, Setting.Scenery, 0), new(Miss.Seen, Setting.Shadows, 0),
    ];

    // How long an Apple M1 Pro works at a million points, in ms, for each value of a setting, and what it needs for all the rest of
    // the ground and units. Added up they are what the presets took in version 0.13: about 4, 7, 7.5 and 13. Only how they relate
    // counts. The speed test says it anew: see docs/speed.md.
    private const float Plain = 3.1f;
    private static readonly Dictionary<Setting, float[]> Points = new()
    {
        [Setting.Shadows] = [0, 0.9f, 1.3f, 1.8f, 2.6f], [Setting.Smoothing] = [0, 0.2f, 0.9f, 1.5f, 2.7f], [Setting.Water] = [0, 0.5f, 1.2f], [Setting.Shade] = [0, 2, 3.4f],
        [Setting.Glow] = [0, 0.3f], [Setting.Filtering] = [0, 0.1f, 0.2f, 0.3f], [Setting.Effects] = [0, 0.1f, 0.2f], [Setting.Scenery] = [0, 0.05f, 0.1f],
    };
    private const float Always = 6.5f; // ms for a picture, however small it is

    // What the game and the engine have to do for a picture, in ms of the same computer. An estimate until there is a report.
    private const float Must = 5;
    private static readonly Dictionary<Setting, float[]> Chores = new()
    {
        [Setting.Shadows] = [0, 1.6f, 1.6f, 1.6f, 1.6f], [Setting.Shade] = [0, 1, 1], [Setting.Effects] = [0, 0.4f, 0.8f], [Setting.Scenery] = [0, 0.4f, 0.8f],
    };

    /// <summary>The work of the graphics card with these settings, in ms.</summary>
    public static float OfCard(Look look) => Always + PerMillion(look.Values) * Millions(look.Lines);
    public static float OfProcessor(Look look) => Must + Chores.Sum(c => c.Value[look.Values[(int)c.Key]]);
    private static float PerMillion(int[] values) => Plain + Points.Sum(p => p.Value[values[(int)p.Key]]);
    private static float Millions(float lines) => lines * lines * 16 / 9 / 1e6f;

    private const float Early = 0.93f, Least = 0.95f; // of the time for a picture; the smallest step in lines that is worth making all pictures anew

    /// <summary>Who holds the pictures up, and how much of its work each of the two can do in time: 1 is all of it.</summary>
    /// <param name="late">There are fewer pictures than wanted.</param>
    /// <param name="turn">The time for one picture. The others: what it took, and of it the graphics card and the processor, 0 when nobody knows. All in ms.</param>
    public static (Slow Who, float Card, float Processor) Judge(bool late, float turn, float picture, float card, float processor)
    {
        // Without a measurement it is the graphics card, as nearly always.
        Slow who = (card > Early * turn ? Slow.Card : 0) | (processor > Early * turn ? Slow.Processor : 0);
        if (card <= 0 && late && who == 0) who = Slow.Card;
        float all = late ? Math.Min(1, turn / picture) : 1;
        return (who, card > Early * turn ? Early * turn / card : all, who.HasFlag(Slow.Processor) ? Early * turn / processor : all);
    }

    /// <summary>A little less, until the computer can do it by the numbers above. The same again: there is nothing left to take away.</summary>
    /// <param name="chosen">The lines that the player chose, before the game lowered anything.</param>
    /// <param name="share">How much of the work it can do in time.</param>
    /// <param name="most">Nothing that one would miss more than this.</param>
    public static (Look Look, Miss Miss) Lighter(Look now, float chosen, float share, bool processor, Miss most = Miss.Seen)
    {
        Func<Look, float> work = processor ? OfProcessor : OfCard;
        var next = new Look([.. now.Values], now.Lines);
        float goal = work(now) * share;
        var missed = Miss.Nobody;
        bool any = false;
        foreach (Rung rung in processor ? ForProcessor : ForCard)
        {
            if (rung.Miss > most || any && work(next) <= goal || processor && missed == Miss.Seen) break; // what a processor saves is less sure, so only one thing that one sees at a time
            if (rung.Setting is { } setting)
            {
                if (next.Values[(int)setting] <= rung.To) continue;
                next.Values[(int)setting] = (int)rung.To;
            }
            else
            {
                // No fewer than needed, but every change costs a moment, so it should be worth it.
                float least = Math.Max(rung.To * chosen, Video.FewestLines), fits = MathF.Sqrt(Math.Max(0, (goal - Always) / PerMillion(next.Values)) * 1e6f * 9 / 16);
                float lines = Math.Max(least, Math.Min(fits, Least * next.Lines));
                if (lines > next.Lines - 8) continue;
                next = next with { Lines = lines };
            }
            (any, missed) = (true, rung.Miss > missed ? rung.Miss : missed);
        }
        return (next, missed);
    }

    // ---- Plants and people go one by one ----

    private const float Pace = 0.12f; // steps of the setting Scenery in a second
    private static float _more;       // how many steps more there still are than the setting says
    private static float _told;
    /// <summary>A few less are shown now.</summary>
    public static event Action? Thinned;

    /// <summary>The game has lowered the setting Scenery by so many steps. Nothing of it disappears at once.</summary>
    public static void Thin(int steps) => _told = _more += steps;
    /// <summary>The player chose something: that is shown at once.</summary>
    public static void Settle() => _more = 0;

    public static void Follow(float delta)
    {
        if (_more <= 0) return;
        _more = Math.Max(0, _more - delta * Pace);
        if (_more > 0 && _told - _more < 0.04f) return;
        _told = _more;
        Thinned?.Invoke();
    }

    /// <summary>How much of the plants and of the life there is now, from the share for each value of the setting Scenery.</summary>
    public static float Scenery(float[] shares)
    {
        float at = Math.Min(Video.Get(Setting.Scenery) + _more, shares.Length - 1);
        return Mathf.Lerp(shares[(int)at], shares[Math.Min((int)at + 1, shares.Length - 1)], at % 1);
    }
}
