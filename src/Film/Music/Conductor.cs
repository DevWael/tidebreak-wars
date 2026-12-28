namespace TidebreakWars.Film.Music;

/// <summary>What the music tells: one chapter of a match. The calmest first.</summary>
public enum Cue : byte { Build, Scout, Night, Sea, After, Comes, Fight, Ahead, Brink, Giant, Last }

/// <summary>
/// Decides what the music tells. It is slow on purpose: the player shall feel five or six chapters in half an hour. A chapter stands for a
/// minute, unless something really great begins, and what was left does not come again soon. What happens more often than that is told
/// inside of a chapter: a great battle brings the drums, and a big weapon a blow and a low tone. Seconds here are those of the player, not of the match.
/// </summary>
public sealed class Conductor
{
    /// <summary>Seconds that a chapter stands: normally, and when something cannot wait: a giant, the last minute, the first attack on the own base, and shots after the quiet before them.</summary>
    public const double Least = 60, LeastUrgent = 20;
    /// <summary>The calm ones do not take turns: what was left comes again after so long at the earliest.</summary>
    public const double NotAgain = 150;
    /// <summary>The drums come and go no quicker than this.</summary>
    public const double FullLasts = 40;
    public const double Afterwards = 45, SeaLasts = 80, ComesLasts = 90, GiantLasts = 75;
    /// <summary>A fight gets a breath after so long, and one that is great just then after the second number. Nobody wants to hear guitars for ten minutes.</summary>
    public const double Tires = 150, Exhausts = 240;
    private const double Settles = 14;              // so long it has to be calm before a fight is over
    private const int FightAt = 90, FightEnds = 30, GreatAt = 230;
    private const long GreatLoss = 3000, ComesAt = 1500;
    /// <summary>What is usual in this match, over about three minutes. One gets used to a long war: then only what is more than usual is a great battle.</summary>
    private const double Usual = 170;

    public Cue Now { get; private set; } = Cue.Build;
    /// <summary>A great battle: the same music with the big drums.</summary>
    public bool Full { get; private set; }
    /// <summary>A big weapon is on its way or works: a blow and a low tone over whatever plays.</summary>
    public bool Doom { get; private set; }
    public string Why { get; private set; } = "the match begins";
    /// <summary>Seconds since the last change.</summary>
    public double Stayed { get; private set; } = Least; // the first fight need not wait

    private readonly double[] _left = [.. Enumerable.Repeat(-1000.0, Enum.GetValues<Cue>().Length)];
    private double _time, _calm, _lower, _sea, _usual, _cooler, _loud, _full = FullLasts;
    private bool _attacked, _big;

    /// <summary>For a match that is entered in the middle.</summary>
    public void Begin(Cue cue, double stayed = Least) => (Now, Stayed) = (cue, stayed);

    /// <param name="seconds">How long ago the last reading was, for the player.</param>
    /// <returns>Whether a new chapter begins.</returns>
    public bool Hear(in Reading now, double seconds)
    {
        _time += seconds;
        Stayed += seconds;
        _full += seconds;
        _loud = Now >= Cue.Fight ? _loud + seconds : Now == Cue.Comes ? _loud : 0;
        _usual += (now.Heat - _usual) * Math.Min(1, seconds / Usual);
        _calm = now.Heat < Math.Max(FightEnds, _usual * 0.5) ? _calm + seconds : 0;
        _cooler = now.Heat < Math.Max(GreatAt * 0.6, _usual) ? _cooler + seconds : 0;
        _sea = now.Water < 0 ? 0 : _sea + seconds;
        Doom = now.Strike;
        bool great = Full ? _cooler < Settles / 2 : now.Heat >= Math.Max(GreatAt, _usual * 1.4) && now.Lost >= GreatLoss;
        if (great != Full && _full >= FullLasts) (Full, _full) = (great, 0);
        _big |= Full || now.Strike;

        (Cue cue, string why) = Wanted(now);
        if (cue == Now) { _lower = 0; return false; }
        bool up = cue > Now && cue >= Cue.Comes, first = now.AtHome && !_attacked;
        _lower = up ? 0 : _lower + seconds;
        bool urgent = cue is Cue.Giant or Cue.Last || cue == Cue.Fight && (first || Now == Cue.Comes);
        if (Stayed < (Now == Cue.After && !urgent ? Afterwards : urgent ? LeastUrgent : Least)) return false;
        if (!up && _lower < 5) return false;
        if (cue <= Cue.Sea && Now <= Cue.Sea && _time - _left[(int)cue] < NotAgain) return false;
        if (cue == Cue.Comes && _time - _left[(int)cue] < NotAgain) return false;
        if (cue is not (Cue.Giant or Cue.Last) && _time - _left[(int)cue] < Afterwards) return false; // never back and forth
        _attacked |= now.AtHome;
        _left[(int)Now] = _time;
        if (cue == Cue.After) (_big, _loud) = (false, 0);
        (Now, Why, Stayed, _lower) = (cue, why, 0, 0);
        return true;
    }

    private (Cue, string) Wanted(in Reading now)
    {
        bool fights = now.Heat >= Math.Max(FightAt, _usual * 0.9) || Now >= Cue.Fight && _calm < Settles;
        if (now.Last) return (Cue.Last, "the last minute");
        // It may walk through the match for ten minutes: the orchestra is for its great moments.
        if (now.Giant && (Now == Cue.Giant ? Stayed < GiantLasts : _time - _left[(int)Cue.Giant] > 4 * GiantLasts)) return (Cue.Giant, "a giant");
        if (Now == Cue.After && Stayed < Afterwards && !(now.AtHome && !_attacked)) return (Cue.After, "only the sea");
        bool tired = Now is Cue.Fight or Cue.Ahead or Cue.Brink && Stayed > LeastUrgent && _loud > (Full ? Exhausts : Tires);
        if (fights && tired) return (Cue.After, "a breath: only the sea");
        if (now.Weak && fights) return (Cue.Brink, "hardly alive");
        if (now.Ahead && fights) return (Cue.Ahead, "almost won");
        if (fights) return (Cue.Fight, now.AtHome ? "an attack on the own base" : "a fight");
        // After something great there is only the sea, also when the next ones are on their way: they are heard after it.
        if (_big && Now >= Cue.Fight) return (Cue.After, "it is over: only the sea");
        // An army that only stands before a base is no news after a while.
        if (now.Coming >= ComesAt && !(Now == Cue.Comes && Stayed > ComesLasts)) return (Cue.Comes, $"an attack that comes: worth {now.Coming}");
        if (_sea is > 0 and < SeaLasts) return (Cue.Sea, "the sea returns");
        if (now.Dark) return (Cue.Night, "night");
        return now.Met ? (Cue.Scout, "scouting") : (Cue.Build, "building");
    }
}
