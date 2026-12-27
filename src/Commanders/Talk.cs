using TidebreakWars.Rules;

namespace TidebreakWars.Commanders;

/// <summary>What the screen knows about this moment, and the rules do not.</summary>
/// <param name="Seconds">Seconds of the player since the last look, while the match was going on.</param>
/// <param name="Speed">How fast the match runs: 1 is normal.</param>
/// <param name="VoiceFree">The narrator is silent, and nothing of his waits.</param>
/// <param name="Calm">There was no warning in the last seconds.</param>
public readonly record struct TalkMoment(double Seconds, double Speed, bool VoiceFree, bool Calm);

/// <param name="Player">The number of the enemy who speaks.</param>
public readonly record struct Said(int Player, Line Line);

/// <summary>
/// Everything that has to be kept of the talk of a match: plain fields, for a saved match. The arrays have a row for each
/// player and a column for each <see cref="Cue"/>, with the tick of it, or -1.
/// </summary>
public sealed class TalkMemory
{
    /// <summary>The files of the lines that were spoken, the oldest first. No line comes twice in a match.</summary>
    public List<string> Said = [];
    /// <summary>The tick of each of them.</summary>
    public List<int> At = [];
    /// <summary>How many lines each player has spoken.</summary>
    public int[] Lines = [];
    /// <summary>How many seconds of the player ago the last one was.</summary>
    public double Since;
    public int[][] First = [], Last = [];
}

/// <summary>
/// Decides when a commander speaks, and what. It only knows what the side of the player knows: every look at an enemy goes
/// through its TeamView, and events come in after they have passed it. So no line can give away a unit, a plan or an
/// empty purse. It gives no orders and uses no chance of the match, so a match with it is the same as without it.
/// </summary>
/// <remarks>
/// The needs of a line are cues that must be fresh, and words about the sea: ebb, rising, flood, falling, turning (rising or
/// falling), mid-flood, moves (not in a sea that stands still), and half-minute for a strike that is still far away.
/// Ahead and Behind go by points and vents when the match is about vents. With bases they go by what fell in the last four
/// minutes: he is ahead when the player lost twice as much as he saw fall, and also lost ground.
/// A deed is a vent or a large building taken from him, or a fight that cost him three times as much as the player.
/// </remarks>
public sealed class Talk
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second, Cues = (int)Cue.Behind + 1;
    /// <summary>The least time between two lines, in seconds of the match and of the player.</summary>
    public const int Pause = 45;
    /// <summary>Without the warning before his own weapon and the last word, which may come on top.</summary>
    public const int MostLines = 7;
    private const int Greets = 9 * Second, GreetsUntil = 40 * Second, Settles = 150 * Second;
    private const int Window = 4 * Minute;
    private static readonly HashSet<string> OfTheSea = ["ebb", "rising", "flood", "falling", "turning", "mid-flood", "moves", "half-minute"];
    private static readonly Dictionary<string, Cue> Names = Enum.GetValues<Cue>().ToDictionary(c => string.Concat(c.ToString().Select((letter, n) => char.IsUpper(letter) ? (n > 0 ? "-" : "") + char.ToLowerInvariant(letter) : $"{letter}")));

    /// <summary>
    /// Commanders speak at the start and at the end: a greeting, and the last word of who has lost or won. The lines for all
    /// other occasions are kept in lines.csv and on the disk, and are not used: they were too many words in the middle of a fight.
    /// </summary>
    public static readonly Occasion[] Used = [Occasion.Greeting, Occasion.Defeat, Occasion.Victory];

    /// <summary>Whether lines.csv may ask for it.</summary>
    public static bool IsKnown(string need) => OfTheSea.Contains(need) || Names.ContainsKey(need);

    public TalkMemory Memory { get; }
    private int LastTick => Memory.At.Count > 0 ? Memory.At[^1] : -1;
    private readonly int _viewer;
    private readonly ulong _seed;
    private readonly (int Player, byte Side, Line[] Lines)[] _enemies;
    // What fell, for both sides, in the last minutes. After loading it fills again.
    private readonly Queue<(int Tick, int Player, int Cost, bool Machine, bool Ours)> _fallen = [];
    private readonly int[] _owner;
    private readonly int[] _health, _id;
    private readonly int[] _aheadSince;
    private double _healed;
    private int _boats;     // of the player, at the last look around
    private int _blast = int.MinValue / 2;

    /// <param name="viewer">The player at the screen. Every player with a country on another side is an enemy who may speak.</param>
    /// <param name="everything">Also the lines that are not used. Only the tests ask for them, so that they still work when they come back.</param>
    public Talk(Match match, int viewer, TalkMemory? memory = null, bool everything = false)
    {
        (_viewer, _seed) = (viewer, match.Setup.Seed);
        PlayerSetup[] players = match.Setup.Players;
        _enemies = [.. players.Select((p, n) => (n, p.Side, Commander.Of(p.Country) == null ? [] : Commander.Lines.Where(l => l.Country == p.Country && (everything || Used.Contains(l.On))).ToArray())).Where(e => e.Side != players[viewer].Side && e.Item3.Length > 0)];
        Memory = memory ?? new TalkMemory { Lines = new int[players.Length], First = Empty(), Last = Empty() };
        _owner = [.. match.Owner];
        _aheadSince = [.. Enumerable.Repeat(-1, players.Length)];
        (_health, _id) = (new int[match.World.X.Length], new int[match.World.X.Length]);
        Array.Fill(_id, -1);

        int[][] Empty() => [.. players.Select(_ => Enumerable.Repeat(-1, Cues).ToArray())];
    }

    /// <summary>Call it once after every tick. Gives a line when somebody has one to say now.</summary>
    /// <param name="noticed">What happened in this tick, and only what the player noticed.</param>
    /// <param name="over">The match is over: then <see cref="LastWord"/> is the only one.</param>
    public Said? Look(Match match, IReadOnlyList<Event> noticed, in TalkMoment moment)
    {
        World world = match.World;
        Memory.Since += moment.Seconds;
        // Who is out only watches: nobody has anything to say to him before the end.
        if (_enemies.Length == 0 || match.Winner >= 0 || match.Players[_viewer].Out) return null;
        TeamView view = world.Views[match.Setup.Players[_viewer].Side];
        foreach (Event happened in noticed) Note(match, view, happened);
        match.Owner.CopyTo(_owner, 0);
        foreach (Strike strike in match.Strikes) if (strike.Power.Nuclear || strike.Power.Fallout > 0) _blast = world.Tick;
        if (world.Tick % 10 != 0) return null;
        LookAround(match, view);
        return Choose(match, moment);
    }

    /// <summary>After the end one of those who lost, or won, has a last word.</summary>
    public Said? LastWord(Match match)
    {
        if (match.Winner < 0 || _enemies.Length == 0) return null;
        bool won = match.Winner == match.Setup.Players[_viewer].Side;
        (int Player, byte Side, Line[] Lines)[] able = [.. _enemies.Where(e => (won || e.Side == match.Winner) && !Memory.Said.Contains(Last(e.Lines).File))];
        if (able.Length == 0) return null;
        // The one the player knows best.
        var (player, _, lines) = able.MaxBy(e => Memory.Lines[e.Player]);
        return Take(player, Last(lines), match.World.Tick);

        Line Last(Line[] lines) => lines.First(l => l.On == (won ? Occasion.Defeat : Occasion.Victory));
    }

    // ---- What the player sees ----

    private void Note(Match match, TeamView view, Event e)
    {
        World world = match.World;
        byte ours = view.Team;
        int tick = world.Tick;
        switch (e.Kind)
        {
            case EventKind.Shot or EventKind.Miss:
                bool shoots = world.Team[e.Unit] == ours;
                if (shoots == (world.Team[e.Other] == ours)) break;
                (int mine, int his) = shoots ? (e.Unit, e.Other) : (e.Other, e.Unit);
                if (world.Player[mine] != _viewer) break; // a fight of an ally is his own story
                UnitType own = world.TypeOf(mine), other = world.TypeOf(his);
                int enemy = world.Player[his];
                // Before the mark of this fight is set: nobody has heard anything for a while.
                if (shoots && (own.Stealth > 0 || own.Dives > 0)) Mark(enemy, Cue.Quiet, tick);
                Mark(enemy, Cue.Fight, tick);
                if (!shoots && own.Mover == Mover.Air) Mark(enemy, Cue.OurAircraft, tick);
                if (IsTank(other)) Mark(enemy, Cue.HisTanks, tick);
                if (IsTank(other) && IsTank(own)) Mark(enemy, Cue.TankBattle, tick);
                if (shoots && own.Mover is Mover.Land or Mover.Fixed && Swims(other)) Mark(enemy, Cue.ShoreGuns, tick);
                if (Swims(own) && _boats >= 3) Mark(enemy, Cue.ManyBoats, tick);
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                UnitType fallen = world.TypeOf(e.Unit);
                if (fallen.IsOfPlace) break; // the gun of a fort comes back
                int owner = world.Player[e.Unit];
                bool byUs = e.Kind == EventKind.Destroyed && e.Other >= 0 && world.SideOf(e.Other) == ours; // the sea or a third side can do it too
                _fallen.Enqueue((tick, owner, fallen.Cost, fallen.Mover is not (Mover.Foot or Mover.Fixed), byUs));
                if (world.Team[e.Unit] == ours) { if (fallen.IsBuilding && _enemies.Any(foe => foe.Player == e.Other)) Mark(e.Other, Cue.TookOurs, tick); break; }
                Mark(owner, Cue.LostOne, tick);
                if (_fallen.Count(f => f.Machine && f.Ours && f.Player == owner && f.Tick > tick - 20 * Second) >= 3) Mark(owner, Cue.LostMany, tick);
                if (e.Kind == EventKind.Drowned) Mark(owner, Cue.Drowned, tick);
                if (fallen.Mover == Mover.Air) Mark(owner, Cue.LostAir, tick);
                if (Swims(fallen)) Mark(owner, Cue.LostBoat, tick);
                if (byUs && fallen.Armour == Armour.Light && fallen.Mover is Mover.Land or Mover.Hover) Mark(owner, Cue.LostFast, tick);
                if (fallen.Role == Role.Extractor) Mark(owner, Cue.LostExtractor, tick);
                if (fallen.Carries > 0) Mark(owner, Cue.LostBridge, tick);
                if (fallen.Dives > 0) Memory.Last[owner][(int)Cue.Submarine] = -1; // that one says hello no more
                if (byUs && fallen.IsBuilding && fallen.Cost >= 1000) Mark(owner, Cue.Deed, tick);
                break;
            case EventKind.VentTaken:
                int before = _owner[e.Unit];
                if (e.Other == ours)
                {
                    foreach (var foe in _enemies.Where(f => f.Side == before))
                    {
                        if (Memory.Last[foe.Player][(int)Cue.Fight] < tick - 40 * Second) Mark(foe.Player, Cue.Quiet, tick);
                        Mark(foe.Player, Cue.Deed, tick);
                    }
                }
                else if (before == ours) foreach (var foe in _enemies.Where(f => f.Side == e.Other)) Mark(foe.Player, Cue.TookOurs, tick);
                break;
            case EventKind.Captured:
                foreach (var foe in _enemies) if (e.Other == _viewer ? foe.Player == world.Player[e.Unit] : foe.Player == e.Other) Mark(foe.Player, e.Other == _viewer ? Cue.Deed : Cue.TookOurs, tick);
                break;
            // Who fell before his team did has said goodbye already.
            case EventKind.PlayerOut: foreach (var foe in _enemies) if (foe.Player == e.Unit) Mark(foe.Player, Cue.Out, tick); break;
            case EventKind.SideOut: foreach (var foe in _enemies) if (foe.Side == e.Unit && Memory.First[foe.Player][(int)Cue.Out] < 0) Mark(foe.Player, Cue.Out, tick); break;
            case EventKind.BridgeDown: foreach (var foe in _enemies) if (Fresh(foe.Player, Cue.Fight, 30, tick)) Mark(foe.Player, Cue.LostBridge, tick); break;
        }
    }

    private static bool IsTank(UnitType type) => type.Mover == Mover.Land && type.Armour == Armour.Heavy;
    private static bool Swims(UnitType type) => type.Mover is Mover.Hover or Mover.Ship;

    /// <summary>What stands in sight now, and how the match goes. Twice a second.</summary>
    private void LookAround(Match match, TeamView view)
    {
        World world = match.World;
        int tick = world.Tick, crossing = 0, sea = world.Map.Clock.Level(tick);
        byte ours = view.Team;
        _boats = 0;
        Span<int> onSand = stackalloc int[match.Setup.Players.Length];
        for (int i = 0; i < world.Count; i++)
        {
            UnitType type;
            if (world.Team[i] == ours)
            {
                if (world.Player[i] != _viewer || !world.Alive[i] || world.Kind[i] == Mover.Fixed) { _id[i] = -1; continue; }
                (int cell, type) = (world.CellOf(i), world.TypeOf(i));
                if (Swims(type)) _boats++;
                if (type.Mover is Mover.Land or Mover.Hover or Mover.Foot && world.Map.IsDeck(cell) || type.Mover == Mover.Hover && world.Map.Ground[cell] < sea - 1000 && world.IsMoving(i)) crossing++;
                if (_id[i] == world.IdOf(i) && world.Health[i] > _health[i]) _healed += (world.Health[i] - _health[i]) / (type.Health * 100.0);
                (_id[i], _health[i]) = (world.IdOf(i), world.Health[i]);
                continue;
            }
            int owner = world.Player[i];
            if (view.HasMet(i) && world.Kind[i] == Mover.Fixed && (view.CanSee(i) || view.Remembers(i)) && world.TypeOf(i).Role is Role.Factory or Role.Yard) Mark(owner, Cue.Yard, tick);
            if (!view.CanSee(i)) continue;
            type = world.TypeOf(i);
            if (type.Mover == Mover.Air) Mark(owner, Cue.Air, tick);
            if (Swims(type)) Mark(owner, Cue.Boats, tick);
            if (type.Mover == Mover.Land) { Mark(owner, Cue.Tanks, tick); if (world.Map.Ground[world.CellOf(i)] < Tide.FloodLevel - 1000 && !world.Map.IsDeck(world.CellOf(i))) onSand[owner]++; }
            if (type.Dives > 0) Mark(owner, Cue.Submarine, tick);
            if (world.LaysFloats(i) && world.Map.Ground[world.CellOf(i)] < sea) Mark(owner, Cue.Rig, tick);
        }
        if (tick % (3 * Minute) == 0) _healed = 0;
        while (_fallen.TryPeek(out var old) && old.Tick < tick - Window) _fallen.Dequeue();
        int home = world.Map.Home(world.StartOf(_viewer), Mover.Land), centre = world.Map.CellAt(world.Map.Wide * 500, world.Map.High * 500);
        foreach ((int player, byte side, _) in _enemies)
        {
            if (onSand[player] >= 2) Mark(player, Cue.TanksOnSand, tick);
            if (crossing >= 3) Mark(player, Cue.Crossing, tick);
            if (_healed >= 1.5 && Fresh(player, Cue.Fight, 120, tick)) Mark(player, Cue.Repaired, tick);
            if (match.PowersOf(player).Any(i => Power.Of(world.TypeOf(i))?.Country == match.Setup.Players[player].Country)) Mark(player, Cue.WeaponStands, tick);
            int his = match.Owner.Count(o => o == side), mine = match.Owner.Count(o => o == ours);
            if (his >= 2 && his > mine) Mark(player, Cue.MoreVents, tick);
            for (int v = 0; v < match.Owner.Length; v++)
                if (match.Owner[v] == side && view.Knows(world.Map.Vents[v].Cell) && Far(world.Map.Vents[v].Cell, home) < Far(centre, home) * 3 / 4) Mark(player, Cue.FarVent, tick);
            Weigh(match, player, side, ours, his, mine);
        }

        long Far(int a, int b) => (long)Math.Sqrt(Math.Pow(world.Map.CentreX(a) - world.Map.CentreX(b), 2) + Math.Pow(world.Map.CentreY(a) - world.Map.CentreY(b), 2));
    }

    /// <summary>Who is ahead, and whether the player did well in the last fight.</summary>
    private void Weigh(Match match, int player, byte side, byte ours, int hisVents, int ourVents)
    {
        int tick = match.World.Tick;
        int Lost(bool his, int seconds) => _fallen.Where(f => f.Tick > tick - seconds * Second && (his ? f.Player == player : match.World.SideOf(f.Player) == ours)).Sum(f => f.Cost);
        var beaten = _fallen.Where(f => f.Ours && f.Tick > tick - 40 * Second && f.Player == player);
        if (beaten.Count() >= 4 && beaten.Sum(f => f.Cost) is var won && won >= 2500 && won >= 3 * Lost(false, 40)) Mark(player, Cue.Deed, tick);
        bool ahead, behind;
        if (match.Setup.Mode == MatchMode.Vents)
        {
            int lead = match.Score(side) - match.Score(ours), least = match.PointsToWin / 8;
            (ahead, behind) = (lead >= least && hisVents >= ourVents, lead <= -least && ourVents >= hisVents);
        }
        else
        {
            bool fought = Fresh(player, Cue.Fight, 60, tick);
            int his = Lost(true, 240), mine = Lost(false, 240);
            ahead = fought && mine >= 3000 && mine >= 2 * his && (hisVents > ourVents || Fresh(player, Cue.TookOurs, 120, tick));
            behind = fought && his >= 3000 && his >= 2 * mine && (ourVents > hisVents || Fresh(player, Cue.Deed, 120, tick));
        }
        // It has to stay so for a while. The number is below 0 while he is behind.
        int since = _aheadSince[player];
        if (!ahead && !behind) _aheadSince[player] = -1;
        else if (since < 0) _aheadSince[player] = tick;
        else if (tick - since >= 10 * Second) Mark(player, ahead ? Cue.Ahead : Cue.Behind, tick);
    }

    private void Mark(int player, Cue cue, int tick)
    {
        if (Memory.First[player][(int)cue] < 0) Memory.First[player][(int)cue] = tick;
        Memory.Last[player][(int)cue] = tick;
    }

    private bool Fresh(int player, Cue cue, int seconds, int tick) => Memory.Last[player][(int)cue] is >= 0 and var last && tick - last <= seconds * Second;

    // ---- Who speaks ----

    private Said? Choose(Match match, in TalkMoment moment)
    {
        int tick = match.World.Tick;
        if (!moment.VoiceFree || LastTick >= 0 && (tick - LastTick < Pause * Second || Memory.Since < Pause)) return null;
        if (Strike(match, tick) is { } warning) return warning;
        if (!moment.Calm || Memory.Said.Count >= MostLines || IsWarned(match, tick, moment.Speed)) return null;
        // Those who have said least come first; among equals the seed decides.
        foreach ((int player, _, Line[] lines) in _enemies.OrderBy(e => Memory.Lines[e.Player]).ThenBy(e => Dice(e.Player, 1, 1000)))
            foreach (Occasion on in (ReadOnlySpan<Occasion>)[Occasion.Greeting, Occasion.Defeat, Occasion.Contact, Occasion.Respect, Occasion.Losing, Occasion.Winning, Occasion.TideGood, Occasion.TideBad, Occasion.Free])
                foreach (Line line in lines)
                    if (line.On == on && !Memory.Said.Contains(line.File) && IsTime(match, player, line, tick) && Fits(match, player, line, tick)) return Take(player, line, tick);
        return null;
    }

    private Said Take(int player, Line line, int tick)
    {
        Memory.Said.Add(line.File);
        Memory.Lines[player]++;
        Memory.At.Add(tick);
        Memory.Since = 0;
        return new Said(player, line);
    }

    /// <summary>His own weapon is on its way. The words are a warning, so they come only while they are of use.</summary>
    private Said? Strike(Match match, int tick)
    {
        foreach (Strike strike in match.Strikes)
        {
            if (strike.Hits - tick < 5 * Second || strike.Power.Nuclear) continue;
            foreach ((int player, _, Line[] lines) in _enemies)
                if (player == strike.Player && match.Setup.Players[player].Country == strike.Power.Country && lines.FirstOrDefault(l => l.On == Occasion.Weapon) is { } line && !Memory.Said.Contains(line.File)
                    && (!line.Needs.Contains("half-minute") || strike.Hits - tick >= 25 * Second)) return Take(player, line, tick);
        }
        return null;
    }

    /// <summary>A warning is near, or the end: the sea is about to turn or has just turned, a strike runs, or a countdown ends.</summary>
    private bool IsWarned(Match match, int tick, double speed)
    {
        SeaClock sea = match.World.Map.Clock;
        // Ten seconds before the turn the siren sounds. A line has to be over by then, also when the match runs faster.
        if (!sea.Still && (sea.TicksToNextPhase(tick) < (12 + 7 * Math.Max(1, speed)) * Second || sea.Phase(tick) != sea.Phase(Math.Max(0, tick - 8 * Second)))) return true;
        // The last word is near: nobody gets in its way.
        if (match.Setup.Mode == MatchMode.Vents && Enumerable.Range(0, match.World.Sides).Max(match.Score) > match.PointsToWin * 9 / 10) return true;
        if (match.Strikes.Count > 0 || tick - _blast < Minute) return true;
        for (int p = 0; p < match.Setup.Players.Length; p++) if (match.Countdown(p) is > 0 and var left && !match.IsHeld(p) && (left < 25 * Second || Math.Abs(left - Minute) < 15 * Second)) return true;
        return false;
    }

    private bool IsTime(Match match, int player, Line line, int tick)
    {
        // Who is out while others fight on has his last word at once, when he fought the player. Then he is silent.
        bool gone = match.Players[player].Out;
        if (line.On == Occasion.Defeat) return Fresh(player, Cue.Out, 30, tick) && Fresh(player, Cue.Fight, 120, tick);
        if (gone) return false;
        // A match for the vents is over in ten minutes. One with bases takes twenty or more, so there the pauses grow with each line.
        bool brief = match.Setup.Mode == MatchMode.Vents;
        bool rested = LastTick < 0 || tick - LastTick >= (brief ? 60 : 70 + 25 * Memory.Said.Count) * Second;
        if (line.On is not (Occasion.Greeting or Occasion.Contact) && (!rested || tick < Settles)) return false;
        switch (line.On)
        {
            // Only one of several enemies greets.
            case Occasion.Greeting: return tick is >= Greets and <= GreetsUntil && Memory.Said.Count == 0;
            case Occasion.Contact:
                Cue first = line.Needs.Length > 0 ? Names[line.Needs[0]] : Cue.Fight;
                return Memory.First[player][(int)first] is >= 0 and var met && tick - met is >= 2 * Second and <= 50 * Second;
            case Occasion.Winning: return Fresh(player, Cue.Ahead, 5, tick) && !HasSaid(player, Occasion.Losing, 180, tick);
            // A bridge, an extractor or a squadron that he loses hurts also when the match is even.
            case Occasion.Losing: return !Fresh(player, Cue.Ahead, 60, tick) && (Fresh(player, Cue.Behind, 5, tick) || line.Needs.Any(n => n is "lost-extractor" or "lost-bridge" or "lost-many")) && !HasSaid(player, Occasion.Winning, 180, tick);
            case Occasion.Respect: return Fresh(player, Cue.Deed, 20, tick);
            // Not in the first second in which it could be, so that no two matches are alike.
            case Occasion.TideGood or Occasion.TideBad: return Dice(tick, 2, 30) == 0;
            case Occasion.Free:
                bool early = line.Number == Dice(player, 4, 2);
                return tick - LastTick >= (brief ? 75 : 170) * Second && tick >= (brief ? early ? 3 : 6 : early ? 4 : 11) * Minute && _enemies.All(e => !Fresh(e.Player, Cue.Fight, brief ? 6 : 20, tick)) && Dice(tick, 3, brief ? 10 : 30) == 0;
            default: return false;
        }
    }

    /// <summary>Whether somebody of his country said it a short while ago.</summary>
    private bool HasSaid(int player, Occasion on, int seconds, int tick)
    {
        int at = Memory.Said.IndexOf(_enemies.First(e => e.Player == player).Lines.First(l => l.On == on).File);
        return at >= 0 && tick - Memory.At[at] < seconds * Second;
    }

    /// <summary>Whether everything that the words speak of is true for the player.</summary>
    private bool Fits(Match match, int player, Line line, int tick)
    {
        SeaClock sea = match.World.Map.Clock;
        TidePhase phase = sea.Phase(tick);
        foreach (string need in line.Needs)
        {
            bool good = need switch
            {
                "ebb" => phase == TidePhase.Ebb,
                "rising" => phase == TidePhase.Rising,
                "flood" => phase == TidePhase.Flood,
                "falling" => phase == TidePhase.Falling,
                "turning" => phase is TidePhase.Rising or TidePhase.Falling,
                "mid-flood" => phase == TidePhase.Flood && sea.At(tick) is var at && at > Tide.FloodAt + (Tide.FallingAt - Tide.FloodAt) / 3 && at < Tide.FallingAt - (Tide.FallingAt - Tide.FloodAt) / 4,
                "moves" => !sea.Still,
                _ => Fresh(player, Names[need], Lasts(Names[need]), tick),
            };
            if (!good) return false;
        }
        return true;
    }

    /// <summary>For how many seconds a cue is worth a word.</summary>
    private static int Lasts(Cue cue) => cue switch
    {
        Cue.TanksOnSand or Cue.MoreVents or Cue.FarVent or Cue.WeaponStands or Cue.Yard => 2,
        Cue.Air or Cue.Boats or Cue.Tanks or Cue.Submarine => 240,
        Cue.LostOne or Cue.LostExtractor or Cue.LostBridge => 15,
        Cue.LostMany or Cue.LostAir or Cue.LostBoat or Cue.LostFast or Cue.Drowned => 30,
        Cue.TookOurs or Cue.Quiet or Cue.Crossing or Cue.Repaired or Cue.Rig => 60,
        _ => 50,
    };

    /// <summary>A number from 0 to below the sides, always the same for the same match and moment. Not the chance of the match itself: that one must not notice.</summary>
    private int Dice(int moment, int kind, int sides)
    {
        ulong hash = (_seed + 1) * 0x9E3779B97F4A7C15UL ^ ((ulong)moment << 8 | (uint)kind) * 0xD6E8FEB86659FD93UL;
        hash = (hash ^ hash >> 32) * 0xD6E8FEB86659FD93UL;
        return (int)((hash ^ hash >> 29) % (ulong)sides);
    }
}
