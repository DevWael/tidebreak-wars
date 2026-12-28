namespace TidebreakWars.Film.Music;

/// <summary>What the music tells, the calmest first. From Brink on it cannot wait.</summary>
public enum Cue : byte { Build, Scout, Night, Sea, After, Comes, Fight, Ahead, Great, Brink, Giant, Weapon, Last }

/// <summary>
/// Decides what the music tells. It is slow on purpose: a change stands for at least 20 seconds, a way back to something calmer takes
/// longer, and what was left a moment ago does not come again, unless it is urgent. Seconds here are those of the player, not of the match.
/// </summary>
public sealed class Conductor
{
    public const double Least = 20, LeastDown = 28, LeastBack = 32, NotAgain = 60, Settles = 9, Afterwards = 32, SeaLasts = 75, ComesLasts = 80, GiantLasts = 70;
    private const int FightAt = 90, FightEnds = 30, GreatAt = 230;
    /// <summary>What is usual in this match, over about three minutes. One gets used to a long war: then only what is more than usual is a great battle, and what is much less is a break.</summary>
    private const double Usual = 170;
    /// <summary>A great battle is over when it is calmer for so long, or when it no longer grows after so long.</summary>
    private const double GreatLasts = 75;
    /// <summary>A fight that goes on and on and does not grow gets a breath after so long: nobody wants to hear drums for ten minutes.</summary>
    private const double Tires = 140;
    private const long GreatLoss = 3000, ComesAt = 1500;

    public Cue Now { get; private set; } = Cue.Build;
    public string Why { get; private set; } = "the match begins";
    /// <summary>Seconds since the last change.</summary>
    public double Stayed { get; private set; } = Least; // the first fight need not wait

    private readonly double[] _left = [.. Enumerable.Repeat(-1000.0, Enum.GetValues<Cue>().Length)];
    private double _time, _calm, _lower, _after, _sea, _usual, _cooler;
    private bool _big;
    private Cue _before = Cue.Build;

    /// <summary>For a match that is entered in the middle.</summary>
    public void Begin(Cue cue) => (Now, Stayed) = (cue, 0);

    /// <param name="seconds">How long ago the last reading was, for the player.</param>
    /// <returns>Whether the music has to turn.</returns>
    public bool Hear(in Reading now, double seconds)
    {
        _time += seconds;
        Stayed += seconds;
        _usual += (now.Heat - _usual) * Math.Min(1, seconds / Usual);
        _calm = now.Heat < Math.Max(FightEnds, _usual * 0.5) ? _calm + seconds : 0;
        _cooler = now.Heat < Math.Max(GreatAt * 0.6, _usual) ? _cooler + seconds : 0;
        _after = Math.Max(0, _after - seconds);
        _sea = now.Water < 0 ? 0 : _sea + seconds;
        if (Now is Cue.Great or Cue.Giant or Cue.Weapon) _big = true;
        (Cue cue, string why) = Wanted(now);
        if (cue == Now) { _lower = 0; return false; }
        bool up = cue > Now && cue >= Cue.Comes;
        _lower = up ? 0 : _lower + seconds;
        if (Stayed < (cue == _before && cue < Cue.Weapon ? LeastBack : up ? Least : LeastDown)) return false;
        if (!up && _lower < (cue == Cue.After || Now < Cue.Fight ? 3 : Settles)) return false;
        if (cue < Cue.Fight && _time - _left[(int)cue] < NotAgain) return false;
        Turn(cue, why);
        return true;
    }

    private void Turn(Cue cue, string why)
    {
        (_left[(int)Now], _before) = (_time, Now);
        if (cue == Cue.After) (_after, _big) = (Afterwards, false);
        (Now, Why, Stayed, _lower) = (cue, why, 0, 0);
    }

    private (Cue, string) Wanted(in Reading now)
    {
        bool fights = now.Heat >= Math.Max(FightAt, _usual * 0.9) || Now >= Cue.Fight && _calm < Settles;
        if (now.Last) return (Cue.Last, "the last minute");
        if (now.Strike) return (Cue.Weapon, "a big weapon is on its way");
        // It may walk through the match for ten minutes: the orchestra is for its great moments.
        if (now.Giant && (Now == Cue.Giant ? Stayed < GiantLasts : _time - _left[(int)Cue.Giant] > 2 * GiantLasts)) return (Cue.Giant, "a giant");
        if (now.Weak && (fights || now.Coming >= ComesAt || Now == Cue.Brink)) return (Cue.Brink, "hardly alive");
        if (now.Heat >= Math.Max(GreatAt, _usual * 1.5) && now.Lost >= GreatLoss && (Now == Cue.Great || _time - _left[(int)Cue.Great] > NotAgain) || Now == Cue.Great && fights && _cooler < Settles && Stayed < GreatLasts) return (Cue.Great, $"a great battle: {now.Lost} lost in 24 s");
        if (now.Ahead && fights) return (Cue.Ahead, "almost won");
        if (fights && Now == Cue.Fight && Stayed > Tires && now.Heat < Math.Max(GreatAt, _usual * 1.3) || Now == Cue.After && _after > 0) return (Cue.After, "a breath: only the sea");
        if (fights) return (Cue.Fight, "a fight");
        // After something great there is only the sea, also when the next ones are on their way: they are heard after it.
        if (_big && Now >= Cue.Fight) return (Cue.After, "it is over: only the sea");
        // An army that only stands before a base is no news after a while.
        if (now.Coming >= ComesAt && !(Now == Cue.Comes && Stayed > ComesLasts)) return (Cue.Comes, $"an attack that comes: worth {now.Coming}");
        if (_sea is > 0 and < SeaLasts) return (Cue.Sea, "the sea returns");
        if (now.Dark) return (Cue.Night, "night");
        return now.Met ? (Cue.Scout, "scouting") : (Cue.Build, "building");
    }
}
