namespace TidebreakWars.Film.Music;

/// <summary>One thing that sounds: a file from some place on, how loud and how bright.</summary>
public sealed class Voice
{
    /// <summary>The file, or nothing while it is silent.</summary>
    public string? File { get; internal set; }
    /// <summary>Counts how often it has begun: a new number means that it starts again at At.</summary>
    public int Begun { get; internal set; }
    /// <summary>Seconds of the file. Who plays it for real may correct it.</summary>
    public double At { get; set; }
    /// <summary>How far it is faded in, 0 to 1.</summary>
    public double Gain { get; internal set; }
    /// <summary>In dB, 0 is as loud as the file.</summary>
    public double Level { get; internal set; }
    /// <summary>What is higher than this is taken away, in Hz.</summary>
    public double Cut { get; internal set; } = Band.Open;
    public double Pitch { get; internal set; } = 1;
    public double Volume => File == null || Gain <= 0.001 ? 0 : Gain * Math.Pow(10, Level / 20);

    internal void Begin(string file, double at) { (File, At, Gain, Begun) = (file, at, 0, Begun + 1); }
    internal void Stop() => (File, Gain) = (null, 0);
}

/// <summary>Something new in the line of the music, for tests and pictures.</summary>
public readonly record struct Bar(double Time, Cue Cue, string What, string Piece, double At);

/// <summary>
/// Plays what the conductor wants: it knows the pieces, goes from bar to bar, opens and closes the filter, and leaves silence. It makes no
/// sound itself. Music.cs in the game gives its voices to the engine, and tools/sounds/score.py mixes the same line without one.
/// Everything turns on a bar line. A new piece begins silently a moment before it, so that its first beat is exactly there.
/// </summary>
/// <param name="first">Which pair of pieces is the first.</param>
public sealed class Band(int first)
{
    public const double Open = 20_000, Ahead = 0.3; // Hz, and seconds that a voice starts before it is heard
    private const double Under = 0.12, Over = 0.01; // seconds: one bar takes over from another within this, before and after the line
    /// <summary>The blow falls so many seconds after the beginning of its file. Before it the air is drawn in.</summary>
    public const double BlowAt = 1.2;
    public const int Drummed = 4; // bars of the drums, before they begin again

    // Each calm piece goes together with a fight in a key that is near.
    private static readonly (string Calm, string Fight)[] Pairs = [("music_calm1", "music_fight0"), ("music_calm0", "music_fight1"), ("music_calm2", "music_fight0")];
    private const string Orchestra = "music_fight2";

    /// <summary>How a cue sounds.</summary>
    /// <param name="Level">In dB: the fights are as loud as their files.</param>
    /// <param name="Soft">It comes at the end of four bars and the old one goes first. Otherwise it is there with the next bar.</param>
    /// <param name="Blow">A deep blow falls on its first beat.</param>
    private sealed record Style(double Level, double Cut, Use[] Uses, bool Soft, bool Blow = false, double Drums = 0, double Low = 0);

    private static readonly Style[] Styles = [.. Enum.GetValues<Cue>().Select(cue => cue switch
    {
        Cue.Build => new(-6.5, 700, [Use.Calm, Use.Low], true),
        Cue.Scout => new(-4.5, Open, [Use.Lead, Use.Calm], true),
        Cue.Night => new(-7.5, 1500, [Use.Low, Use.Calm], true, Low: 0.5),
        Cue.Sea => new(-5, 260, [Use.Calm, Use.Lead, Use.Low], true),
        Cue.Comes => new(-3.5, 300, [Use.Fight, Use.Open], false, Drums: 0.55, Low: 0.7),
        Cue.Fight => new(-2, Open, [Use.Fight, Use.Great], false, true),
        Cue.Ahead => new(-0.5, Open, [Use.Ahead], false, true),
        Cue.Brink => new(-3, 1100, [Use.Break, Use.Fight], false, true, Drums: 0.6, Low: 1),
        Cue.Giant => new(-0.8, Open, [Use.Great, Use.Drums], false, true, Drums: 0.7),
        Cue.Last => new(-0.8, Open, [Use.Great], false, true, Drums: 1),
        _ => new Style(-60, 200, [], true),
    })];

    /// <summary>The filter opens with the base, with the water, and with the first shots.</summary>
    private double Bright(Cue cue) => cue switch
    {
        Cue.Build => 700 * Math.Pow(12, _now.Grown),
        Cue.Sea => 260 * Math.Pow(45, Math.Clamp(_now.Water, 0, 1)),
        Cue.Comes => 300 * Math.Pow(4, Math.Min(1, _now.Heat / 90.0)),
        _ => Styles[(int)cue].Cut,
    };

    /// <summary>0 and 1 are for the pieces, one after the other, 2 for the drums, 3 for the long low tone, 4 for the blow.</summary>
    public readonly Voice[] Voices = [new(), new(), new(), new(), new()];
    /// <summary>The one that keeps the time.</summary>
    public Voice Main => Voices[_main];
    private Voice Other => Voices[1 - _main];
    public Cue Cue { get; private set; } = Cue.Build;
    public Piece? Piece { get; private set; }
    /// <summary>What has happened so far, when somebody wants to know it.</summary>
    public List<Bar>? Line { get; init; }
    /// <summary>Only the sea is heard.</summary>
    public bool Rests => Piece == null;

    private readonly Dictionary<(string, int), int> _played = [];
    private Passage _passage = null!;
    private Cue _heard;                             // what is heard: the cue comes first, and the music with the next bar line
    private Style _style => Styles[(int)_heard];
    private Reading _now;
    private (double Exit, Piece? Piece, Passage? Passage, Cue Cue, double Fades)? _next; // Exit: seconds of the piece that plays
    private double _time, _rest = 1.5, _inPiece, _blown = -1000, _since;
    private int _main, _act = first, _count;
    private bool _full, _drums, _doom, _strikes;    // great battle: wanted and heard. Big weapon: it is there, and its blow is still to come
    private double _falls = -1;                     // seconds of the piece at which the blow falls
    private double _on = -1;                        // seconds of the piece at which the drums or the blow come
    private bool _turned;                           // the cue is new and nothing is planned for it yet

    /// <summary>Whether another piece or other bars have begun, still silent, so that they are there in time.</summary>
    public Voice? Coming => _next is { Piece: not null } && Other.File != null && Other.Gain <= 0 ? Other : null;
    /// <summary>Where the coming one has to be now.</summary>
    public double ComingAt => _next is { Piece: { } piece, Passage: { } passage } next ? piece.AtBar(passage.From) - (next.Exit - Main.At) : 0;

    /// <summary>Where the drums have to be now: they stand on the bars of the piece.</summary>
    public double DrumsAt => Piece == null ? 0 : ((Piece.BarAt(Main.At) - _drummed) % Drummed + Drummed) % Drummed * Piece.Bar;
    /// <summary>How far they are from there, in seconds. After a jump in the piece it can be whole bars.</summary>
    public double DrumsOff(double at)
    {
        double all = Drummed * (Piece?.Bar ?? 1), off = at - DrumsAt;
        return off - Math.Round(off / all) * all;
    }
    private double _ran;  // seconds since they began
    private int _drummed; // the bar of the piece on which they began

    /// <summary>What the conductor wants from now on. Call it once a second.</summary>
    /// <param name="full">A great battle: the big drums.</param>
    /// <param name="doom">A big weapon: a blow and a low tone over everything, also over silence.</param>
    public void Follow(Cue cue, in Reading now, bool full = false, bool doom = false)
    {
        (_now, _full) = (now, full);
        if (doom && !_doom) _strikes = true;
        _doom = doom;
        if (cue == Cue) return;
        (Cue, _turned) = (cue, true);
        if (cue == Cue.After || _next is not { Piece: not null } next) return;
        // What was planned for the old cue is not wanted any more, unless it has begun already.
        if (next.Exit - Main.At > Ahead + 0.1) (_next, _falls) = (null, -1);
    }

    /// <summary>The time goes on. Whoever plays it for real sets Main.At to what is heard before he calls this.</summary>
    /// <param name="seconds">Since the last call.</param>
    /// <param name="moved">Main.At is set already.</param>
    public void Advance(double seconds, bool moved = false)
    {
        _time += seconds;
        for (int n = 0; n < Voices.Length; n++) if (Voices[n].File != null && !(moved && n == _main)) Voices[n].At += seconds * Voices[n].Pitch;
        if (Piece == null) Wait(seconds);
        else
        {
            _inPiece += seconds;
            if (_next == null) Plan();
            if (_next != null) Join();
        }
        Stress();
        Colour(seconds);
        Fade(seconds);
    }

    /// <summary>In silence: the next piece comes when the rest is over, or at once when something happens.</summary>
    private void Wait(double seconds)
    {
        _rest -= seconds;
        if (Cue == Cue.After || _rest > 0 && Cue < Cue.Comes || Other.File != null && Other.Gain > 0.2) return;
        (Piece piece, Passage passage) = Choose(null);
        _turned = false;
        if (Styles[(int)Cue].Blow) Blow(BlowAt - 0.01);
        Take(piece, passage, Cue);
        Main.Begin(piece.File, piece.AtBar(passage.From));
        (Main.Level, Main.Cut) = (_style.Level, Bright(Cue));
        Tell(Cue == Cue.Build && _count == 1 ? "begins" : "comes back");
    }

    private void Take(Piece piece, Passage passage, Cue cue)
    {
        if (piece != Piece) _inPiece = 0;
        if (cue != _heard) _since = _time;
        (Piece, _passage, _heard) = (piece, passage, cue);
        _played[(piece.File, passage.From)] = ++_count;
    }

    /// <summary>Which bar comes next, and when.</summary>
    private void Plan()
    {
        Piece piece = Piece!;
        double bar = piece.BarAt(Main.At);
        if (_turned)
        {
            _turned = false;
            Style style = Styles[(int)Cue];
            // Far enough away that the next voice can begin in silence before it.
            int soon = (int)Math.Ceiling(bar + (Ahead + 0.1) / piece.Bar);
            if (Cue == Cue.After) { _next = (piece.AtBar(soon + 1), null, null, Cue, piece.Bar * (soon + 1 - bar)); return; }
            if (style.Soft) soon = Math.Min(_passage.To, _passage.From + (soon - _passage.From + 3) / 4 * 4);
            if (soon < bar + (Ahead + 0.1) / piece.Bar) soon += 4;
            soon = Math.Min(soon, _passage.To); // the bars after it may be others, or none
            (Piece next, Passage passage) = Choose(piece);
            // The same bars can go on, only darker or brighter.
            if (next == piece && style.Uses.Contains(_passage.Use) && soon < _passage.To) passage = _passage;
            _next = (piece.AtBar(soon), next, passage, Cue, next == piece || !style.Soft ? 0 : Math.Min(1.6 * piece.Bar, piece.AtBar(soon) - Main.At));
            if (style.Blow && Cue > _heard) _falls = piece.AtBar(soon);
            return;
        }
        double left = piece.AtBar(_passage.To) - Main.At;
        if (left > Ahead + 2 * piece.Bar) return;
        Style now = Styles[(int)Cue];
        if (_inPiece > (now.Soft ? 105 : Conductor.Exhausts + 15) && _time - _since > 30)
        {
            // A calm piece ends, and there is only the sea for a while. A fight goes on with the other piece.
            _act++;
            if (now.Soft) { _rest = 40; _next = (piece.AtBar(_passage.To), null, null, Cue, 1.8 * piece.Bar); return; }
            (Piece fresh, Passage begins) = Choose(null);
            _next = (piece.AtBar(_passage.To), fresh, begins, Cue, 0);
            return;
        }
        // What follows in the piece itself is the best join of all.
        Passage? follows = Array.Find(piece.Passages, p => p.From == _passage.To);
        if (_full && Cue == Cue.Fight && follows?.Use != Use.Great && Oldest(piece, [Use.Great], _passage) is { } strong) _next = (piece.AtBar(_passage.To), piece, strong, Cue, 0);
        else if (follows != null && now.Uses.Contains(follows.Use)) _next = (piece.AtBar(_passage.To), piece, follows, Cue, 0);
        else _next = (piece.AtBar(_passage.To), piece, Oldest(piece, now.Uses, _passage) ?? _passage, Cue, 0);
    }

    /// <summary>The piece for the cue, and the passage of it that was not heard for the longest time.</summary>
    private (Piece, Passage) Choose(Piece? now)
    {
        (string calm, string fight) = Pairs[_act % Pairs.Length];
        Piece piece = Piece.Find(Cue switch
        {
            Cue.Giant => Orchestra,
            Cue.Ahead => "music_fight0",
            Cue.Brink or Cue.Last => "music_fight1",
            Cue.Comes or Cue.Fight => now?.File is "music_fight0" or "music_fight1" ? now.File : fight,
            _ => now?.File.StartsWith("music_calm") == true ? now.File : calm,
        });
        return (piece, Oldest(piece, Styles[(int)Cue].Uses, null) ?? piece.Passages[0]);
    }

    private Passage? Oldest(Piece piece, Use[] uses, Passage? without)
    {
        Passage? best = null;
        foreach (Use use in uses)
        {
            foreach (Passage one in piece.Passages)
                if (one.Use == use && one != without && piece.AtBar(one.From) > Ahead && (best == null || Played(one) < Played(best))) best = one;
            if (best != null && Played(best) == 0) break;
        }
        return best;
        int Played(Passage one) => _played.GetValueOrDefault((piece.File, one.From));
    }

    /// <summary>Goes over to what is planned, around the bar line.</summary>
    private void Join()
    {
        (double exit, Piece? piece, Passage? passage, Cue cue, double fades) = _next!.Value;
        double left = exit - Main.At;
        bool goesOn = piece != null && piece == Piece && passage!.From == _passage.To && Math.Abs(piece.AtBar(passage.From) - exit) < 0.01 || passage == _passage && piece == Piece && exit < Piece!.AtBar(_passage.To) - 0.01;
        if (!goesOn && fades > 0) Main.Gain = Math.Clamp(left / fades * 1.15, 0, 1);
        if (!goesOn && piece != null)
        {
            double entry = piece.AtBar(passage!.From);
            if (left <= Ahead && Other.File == null) { Other.Begin(piece.File, Math.Max(0, entry - left)); (Other.Level, Other.Cut) = (Styles[(int)cue].Level, Bright(cue)); }
            double through = Math.Clamp((Under - left) / (Under + Over), 0, 1) * Math.PI / 2;
            Other.Gain = Math.Sin(through);
            if (fades == 0) Main.Gain = Math.Cos(through);
        }
        if (left > (goesOn ? 0 : -Over)) return;
        bool newPiece = piece != Piece;
        if (piece == null)
        {
            Main.Stop();
            if (cue == Cue.After) _act++; // after the rest there is another piece
            (Piece, _next) = (null, null);
            Tell(cue == Cue.After ? "only the sea" : "a rest");
            return;
        }
        if (!goesOn) { Main.Stop(); _main = 1 - _main; Main.Gain = 1; }
        bool same = passage == _passage;
        if (same) (_heard, _since) = (cue, _time); else Take(piece, passage!, cue);
        _next = null;
        Tell(newPiece ? "goes over" : same ? "turns" : goesOn ? "goes on" : "jumps");
    }

    /// <summary>The drums of a great battle and the blow of a big weapon come with a bar line, and nothing else changes: it is the same music.</summary>
    private void Stress()
    {
        if (Piece is not { } piece)
        {
            (_drums, _on, _falls) = (_full, -1, -1);
            if (_strikes) { _strikes = false; Blow(0, true); }
            return;
        }
        if (_falls >= 0 && _falls - Main.At <= BlowAt) { Blow(BlowAt - (_falls - Main.At)); _falls = -1; }
        if (_on < 0 && (_full != _drums || _strikes)) _on = piece.AtBar(Math.Ceiling(piece.BarAt(Main.At) + (_full && !_drums || _strikes ? BlowAt : 0.05) / piece.Bar));
        if (_on < 0) return;
        double left = _on - Main.At;
        if (left > piece.Bar + BlowAt + 0.1) { _on = -1; return; } // other bars have begun
        if ((_full && !_drums || _strikes) && left <= BlowAt) { Blow(BlowAt - left, _strikes); _strikes = false; }
        if (left > 0) return;
        (_drums, _on) = (_full, -1);
    }

    /// <summary>Only where it goes up, and not every time: otherwise nobody hears it any more.</summary>
    private void Blow(double from, bool always = false)
    {
        if (Voices[4].File != null || !always && _time - _blown < 60) return;
        _blown = _time;
        Voices[4].Begin("music_blow", Math.Max(0, from));
        Voices[4].Level = -3;
        if (from > BlowAt - 0.1) Voices[4].Gain = 1; // out of silence: it is the first thing that is heard
    }

    private void Tell(string what) => Line?.Add(new Bar(_time, Cue, what, Piece?.File ?? "", Piece?.BarAt(Main.At) ?? 0));

    /// <summary>Loudness and filter of the piece. Up it goes with the bar, down it glides.</summary>
    private void Colour(double seconds)
    {
        if (Piece == null) return;
        double loud = _style.Level + (_drums && (_heard is Cue.Fight or Cue.Ahead or Cue.Brink) ? 1.2 : 0) - (_doom ? 2 : 0);
        Main.Level = Near(Main.Level, loud, seconds * (loud > Main.Level ? 25 : 2.5));
        double octaves = Math.Log2(Main.Cut), to = Math.Log2(Math.Min(Open, Bright(_heard)));
        Main.Cut = Math.Pow(2, Near(octaves, to, seconds * (to > octaves && _style.Cut >= Open ? 45 : to > octaves ? 0.7 : 1.6)));
    }

    private static double Near(double from, double to, double step) => from < to ? Math.Min(to, from + step) : Math.Max(to, from - step);

    /// <summary>The start of a voice, its end, and the layers.</summary>
    private void Fade(double seconds)
    {
        if (Piece != null && _next is not { Fades: > 0 } && (_next == null || _next.Value.Exit - Main.At > Under)) Main.Gain = Near(Main.Gain, 1, seconds / 0.04);
        Voice drums = Voices[2], low = Voices[3], blow = Voices[4];
        // The drums belong to one piece and stand on its bars.
        string? file = Piece is { } p && p.File.StartsWith("music_fight") ? p.File.Replace("fight", "drums") : null;
        double loud = file == null ? 0 : Math.Max(_style.Drums, _drums ? 1 : 0);
        // They run silently from the beginning of the piece on, so that they fit exactly when they are wanted, and they come with a bar line.
        if (file != null && drums.Gain <= 0.01 && (drums.File != file || Math.Abs(DrumsOff(drums.At)) > Piece!.Bar / 2)) { (_ran, _drummed) = (0, _passage.From); drums.Begin(file!, DrumsAt); }
        if (drums.File != null)
        {
            _ran += seconds;
            if (drums.File != file || drums.Gain <= 0 && (_ran < 0.4 || Piece!.BarAt(Main.At) % 1 > 0.08)) loud = 0;
            drums.Level = -7;
            drums.Gain = Near(drums.Gain, loud, seconds / (loud > drums.Gain ? 0.06 : 0.5));
            if (drums.File == file && drums.At >= Drummed * Piece!.Bar) drums.At -= Drummed * Piece.Bar;
            if (drums.Gain <= 0 && file == null) drums.Stop();
        }
        double pitch = Piece == null ? low.File == null ? 1 : low.Pitch : Math.Pow(2, Piece.FromD / 12.0), tone = _doom ? 1 : Piece == null ? 0 : _style.Low;
        if (low.File == null && tone > 0) { low.Begin("music_low", 0); low.Pitch = pitch; }
        if (low.File != null)
        {
            if (tone > 0 && Math.Abs(low.Pitch - pitch) > 0.001) { tone = 0; if (low.Gain <= 0.01) low.Pitch = pitch; }
            low.Level = -9;
            low.Gain = Near(low.Gain, tone, seconds / 2.5);
            if (low.Gain <= 0 && tone <= 0) low.Stop();
        }
        if (blow.File != null) { blow.Gain = Near(blow.Gain, 1, seconds / 0.15); if (blow.At > BlowLasts) blow.Stop(); }
    }

    public const double BlowLasts = 5;
}
