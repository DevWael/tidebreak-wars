using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>
/// A whole match as it is seen from high above: where the armies stood second by second, what was built and lost and where, and who went
/// where to attack. It watches the tape together with <see cref="Story"/> and the scout of the film and only reads. Whole numbers and no
/// chance. The game draws it: StoryMap.cs. See docs/story.md.
/// </summary>
/// <param name="eyes">Only what this side saw, or -1 for everything.</param>
public sealed partial class Chart(int eyes = -1)
{
    private const int Second = Tide.TicksPerSecond;
    /// <summary>One point of a place is so many mm.</summary>
    public const int Grain = 40;
    /// <summary>A fight is what is lost near one place (mm) without a pause of so many ticks.</summary>
    public const int Near = 75_000, Pause = 14 * Second;
    private const int Back = 45, Most = 5_000_000; // seconds that a way is followed back; marks that are kept

    /// <summary>A unit with a gun, at one moment. Worth is in hundreds of money.</summary>
    public readonly record struct Mark(ushort X, ushort Y, byte Side, byte Worth);
    /// <summary>A building from the tick in which it was first there to the one in which it was gone. Fell: it was destroyed and not sold.</summary>
    public sealed record House(int Slot, int Type, int Side, int X, int Y, int From, int Size, bool Core) { public int Until { get; internal set; } = int.MaxValue; public bool Fell { get; internal set; } }
    /// <summary>Something that is gone, with what it cost.</summary>
    public readonly record struct Loss(int Tick, int X, int Y, int Worth, int Side, int Type, bool Building, bool Sea);
    /// <summary>An attack: from where a force came, to where it fought, and what it was worth.</summary>
    public readonly record struct Push(int From, int Until, int Side, int FromX, int FromY, int X, int Y, long Worth);
    /// <summary>A big weapon on its way.</summary>
    public readonly record struct Blow(int Start, int Hits, int Side, int FromX, int FromY, int X, int Y);

    /// <summary>What somebody drew for his side, from when until when it lay there. The places are in mm.</summary>
    public sealed record Drawn(int Number, int Player, int Side, PlanKind Kind, (int X, int Y)[] Points, int From) { public int Until { get; internal set; } public int Due { get; internal set; } }

    private readonly List<Mark[]> _marks = [];
    private readonly List<int[]> _money = [];
    private readonly List<long[]> _seen = [];                   // when only one side looks: what it knew of each side, for each second
    private readonly List<long[]> _points = [];                 // of each side for each second, in a match about vents only
    private readonly List<House> _houses = [];
    private readonly Dictionary<int, House> _stands = [];       // by slot
    private readonly List<Loss> _losses = [];
    private readonly List<Blow> _blows = [];
    private readonly List<(int Tick, int Vent, int Side)> _vents = [];
    private readonly List<Drawn> _drawn = [];
    private readonly List<(int Tick, int Id, int Side, int X, int Y, int FromX, int FromY, int Worth)> _shooters = [];
    private readonly Dictionary<int, int> _shot = [];           // when a unit was last noted as shooting, by its id
    private (int Id, int X, int Y)[]?[] _trail = new (int, int, int)[Back][]; // where everybody was in the last seconds
    private readonly Lock _lock = new();
    private long _kept;

    /// <summary>Seconds between two pictures of the armies. It grows when a match is very long.</summary>
    public int Every { get; private set; } = 1;
    public int Ticks { get; private set; }
    public int Sides { get; private set; }
    public int Eyes => eyes;
    /// <summary>In a mission nobody chooses how much to spend, so money that lies there says nothing.</summary>
    public bool IsMission { get; private set; }

    /// <summary>After every tick, before its events are cleared.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        TeamView? view = eyes < 0 ? null : world.Views[eyes];
        lock (_lock)
        {
            (Ticks, Sides, IsMission) = (world.Tick, world.Sides, match.Setup.Mission != null);
            int gone = Story.SideThatLeaves(match);
            foreach (Event happened in world.Events) if ((view == null || view.Notices(happened)) && !IsSwept(world, happened, gone)) Note(match, happened);
            if (world.Tick % Second != 0) return;
            int second = world.Tick / Second;
            Follow(world, view, second);
            Follow(match);
            LookAtHouses(world, view);
            LookAtPlans(match);
            if (!match.HasBases && match.Survival == null) _points.Add([.. match.Points.Select(p => (long)p)]);
            if (view != null) _seen.Add(Known(world, view));
            if (second % Every != 0) return;
            Mark[] now = Look(world, view);
            _marks.Add(now);
            _money.Add([.. match.Players.Select((p, n) => view == null || world.SideOf(n) == eyes ? p.Money : -1)]);
            _kept += now.Length;
            if (_kept < Most) return;
            // Every second picture goes, and from now on they are twice as far apart.
            for (int n = _marks.Count - 1; n >= 0; n--) if (n % 2 == 1) { _kept -= _marks[n].Length; _marks.RemoveAt(n); _money.RemoveAt(n); }
            Every *= 2;
        }
    }

    /// <summary>A copy that only pretends. Whoever looks with the eyes of one side does not learn which ones of the enemy were false.</summary>
    private bool IsFalse(World world, int i) => world.IsCopy(i) && (eyes < 0 || world.Team[i] == eyes);

    /// <summary>What still stood of a side that is out: it goes with it and did not fall in battle. Its buildings lie there all the same.</summary>
    private bool IsSwept(World world, in Event happened, int gone)
    {
        if (gone < 0 || happened.Kind != EventKind.Destroyed || happened.Other >= 0 || world.Team[happened.Unit] != gone) return false;
        if (_stands.Remove(happened.Unit, out House? house)) (house.Until, house.Fell) = (world.Tick, true);
        return true;
    }

    private void Note(Match match, in Event happened)
    {
        World world = match.World;
        int unit = happened.Unit;
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss when happened.Other >= 0 && world.Team[unit] != world.Team[happened.Other] && world.Kind[unit] != Mover.Fixed && !world.TypeOf(unit).IsOfPlace && !world.TypeOf(happened.Other).IsOfPlace:
                int id = world.IdOf(unit);
                if (_shot.TryGetValue(id, out int last) && world.Tick - last < 5 * Second) break;
                _shot[id] = world.Tick;
                (int fromX, int fromY) = WayOf(id, unit, world);
                _shooters.Add((world.Tick, id, world.Team[unit], world.X[unit], world.Y[unit], fromX, fromY, Math.Max(100, world.TypeOf(unit).Cost)));
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                UnitType type = world.TypeOf(unit);
                if (_stands.Remove(unit, out House? house)) (house.Until, house.Fell) = (world.Tick, true);
                if (type.IsSnare || type.IsOfPlace || IsFalse(world, unit)) break;
                _losses.Add(new Loss(world.Tick, world.X[unit], world.Y[unit], Math.Max(100, type.Cost), world.Team[unit], world.Type[unit], type.IsBuilding, happened.Kind == EventKind.Drowned));
                break;
            case EventKind.VentTaken: _vents.Add((world.Tick, unit, happened.Other)); break;
            case EventKind.Launched when match.Strikes.LastOrDefault(s => s.Player == unit && s.Start >= world.Tick - 1) is { } strike:
                _blows.Add(new Blow(strike.Start, strike.Hits, world.SideOf(unit), strike.From.X, strike.From.Y, happened.X, happened.Y));
                break;
            case EventKind.CalledOff:
                int side = world.SideOf(unit);
                _blows.RemoveAll(b => b.Side == side && b.Hits > world.Tick);
                break;
        }
    }

    private void LookAtPlans(Match match)
    {
        foreach (WarPlan plan in match.Plans)
        {
            int side = match.World.SideOf(plan.Player);
            if (eyes >= 0 && side != eyes) continue;
            Drawn? known = _drawn.FindLast(d => d.Number == plan.Number);
            if (known == null) _drawn.Add(known = new Drawn(plan.Number, plan.Player, side, plan.Kind, [.. plan.Cells.Select(c => (match.World.Map.CentreX(c), match.World.Map.CentreY(c)))], plan.Since));
            (known.Until, known.Due) = (match.World.Tick + Second, plan.Due);
        }
    }

    // ---- The armies ----

    private static bool IsArmed(World world, int i) => world.Alive[i] && world.Kind[i] != Mover.Fixed && !world.TypeOf(i).IsOfPlace && !world.TypeOf(i).IsForNow && world.TypeOf(i).Guns.Length > 0;

    private Mark[] Look(World world, TeamView? view)
    {
        var now = new List<Mark>();
        for (int i = 0; i < world.Count; i++)
            if (IsArmed(world, i) && !IsFalse(world, i) && !world.IsAboard(i) && (view == null || view.CanSee(i)))
                now.Add(new Mark((ushort)Math.Clamp(world.X[i] / Grain, 0, 65535), (ushort)Math.Clamp(world.Y[i] / Grain, 0, 65535), world.Team[i], (byte)Math.Clamp(world.TypeOf(i).Cost / 100, 1, 255)));
        return [.. now];
    }

    /// <summary>Of the enemy only what is in sight or was last seen where it stands: his real strength would be a cheat in a match that still goes on.</summary>
    private long[] Known(World world, TeamView view)
    {
        var all = new long[world.Sides];
        for (int i = 0; i < world.Count; i++)
            if (!world.TypeOf(i).IsOfPlace && !IsFalse(world, i) && (view.CanSee(i) || world.Kind[i] == Mover.Fixed && view.Remembers(i))) all[world.Team[i]] += Math.Max(100, world.TypeOf(i).Cost);
        return all;
    }

    private void Follow(World world, TeamView? view, int second)
    {
        ref (int Id, int X, int Y)[]? now = ref _trail[second % Back];
        if (now == null || now.Length < world.Count) now = new (int, int, int)[world.Count + 64];
        Array.Fill(now, (-1, 0, 0));
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Kind[i] != Mover.Fixed && (view == null || view.CanSee(i))) now[i] = (world.IdOf(i), world.X[i], world.Y[i]);
    }

    /// <summary>Where a unit was as long ago as is known: for one side, where it saw it.</summary>
    private (int X, int Y) WayOf(int id, int slot, World world)
    {
        int second = world.Tick / Second;
        for (int back = Back - 1; back > 0; back--)
            if (second - back >= 0 && _trail[(second - back) % Back] is { } then && slot < then.Length && then[slot].Id == id) return (then[slot].X, then[slot].Y);
        return (world.X[slot], world.Y[slot]);
    }

    private void LookAtHouses(World world, TeamView? view)
    {
        for (int i = 0; i < world.Count; i++)
        {
            if (world.Kind[i] != Mover.Fixed) continue;
            bool there = world.Alive[i] && !world.TypeOf(i).IsOfPlace && !world.TypeOf(i).IsForNow && !IsFalse(world, i);
            if (_stands.TryGetValue(i, out House? house))
            {
                if (there && house.Side == world.Team[i] && house.Type == world.Type[i] && house.X == world.X[i] && house.Y == world.Y[i]) continue;
                // Who does not see that it is gone goes on believing in it.
                if (view != null && view.Remembers(i)) continue;
                (house.Until, _) = (world.Tick, _stands.Remove(i));
            }
            if (!there || view != null && !view.CanSee(i)) continue;
            UnitType type = world.TypeOf(i);
            var built = new House(i, world.Type[i], world.Team[i], world.X[i], world.Y[i], world.Tick, type.Radius, type.IsCore || type.Role == Role.Command);
            _houses.Add(_stands[i] = built);
        }
    }

    // ---- What the game draws ----

    /// <summary>The armies at a moment, as the two pictures around it and how far it is from the first to the second.</summary>
    public (Mark[] Before, Mark[] After, float Part) At(double tick)
    {
        lock (_lock)
        {
            if (_marks.Count == 0) return ([], [], 0);
            double at = Math.Clamp(tick / (Every * Second) - 1, 0, _marks.Count - 1); // the first picture is that of the first second
            int first = (int)at;
            return (_marks[first], _marks[Math.Min(first + 1, _marks.Count - 1)], (float)(at - first));
        }
    }

    /// <summary>What the side that looks knew of each side for each second, or null when everything is seen.</summary>
    public long[][]? Sight { get { lock (_lock) return eyes < 0 ? null : [.. _seen]; } }
    /// <summary>In a match about vents only: the points of each side for each second, 20 for one that is shown. Everybody may know them. Else nothing.</summary>
    public long[][] Points { get { lock (_lock) return [.. _points]; } }
    public House[] Houses { get { lock (_lock) return [.. _houses]; } }
    public Loss[] Losses { get { lock (_lock) return [.. _losses]; } }
    public Drawn[] Plans { get { lock (_lock) return [.. _drawn]; } }
    public Blow[] Blows { get { lock (_lock) return [.. _blows]; } }
    public (int Tick, int Vent, int Side)[] Vents { get { lock (_lock) return [.. _vents]; } }
    /// <summary>For each picture the money of each player that he had and did not spend, or -1 when nobody knows it.</summary>
    public int[][] Money { get { lock (_lock) return [.. _money]; } }

    /// <summary>What each side has with the money that it has not spent, for each second, from what the story knows of its things. Else whoever builds first in the first minutes looks stronger.</summary>
    /// <param name="sides">The side of each player.</param>
    public long[][] Worth(long[][] strength, byte[] sides)
    {
        int[][] money = Money;
        var all = new long[strength.Length][];
        for (int n = 0; n < all.Length; n++)
        {
            all[n] = [.. strength[n]];
            if (money.Length == 0) continue;
            int[] now = money[Math.Min(money.Length - 1, n / Every)];
            for (int player = 0; player < now.Length; player++) all[n][sides[player]] += Math.Max(0, now[player]);
        }
        return all;
    }

    /// <summary>One fight: when, where, and what each side lost in it.</summary>
    public sealed record Fight(int From, int X, int Y, long[] Lost) { public int Until { get; internal set; } = From; public long All => Lost.Sum(); }

    /// <summary>All fights in the order in which they began. Losses near each other in place and time are one.</summary>
    public Fight[] Fights()
    {
        Loss[] losses = Losses;
        var all = new List<(Fight Fight, long X, long Y, long Worth)>();
        var open = new List<int>();
        foreach (Loss loss in losses)
        {
            if (loss.Sea) continue; // the sea is no enemy
            open.RemoveAll(n => loss.Tick - all[n].Fight.Until > Pause);
            int best = -1;
            long least = (long)Near * Near;
            foreach (int n in open)
            {
                long dx = all[n].X / all[n].Worth - loss.X, dy = all[n].Y / all[n].Worth - loss.Y, far = dx * dx + dy * dy;
                if (far < least) (best, least) = (n, far);
            }
            if (best < 0) { best = all.Count; open.Add(best); all.Add((new Fight(loss.Tick, loss.X, loss.Y, new long[Math.Max(2, Sides)]), 0, 0, 0)); }
            var so = all[best];
            so.Fight.Lost[loss.Side] += loss.Worth;
            so.Fight.Until = loss.Tick;
            all[best] = (so.Fight, so.X + (long)loss.X * loss.Worth, so.Y + (long)loss.Y * loss.Worth, so.Worth + loss.Worth);
        }
        return [.. all.Select(a => a.Fight with { X = (int)(a.X / a.Worth), Y = (int)(a.Y / a.Worth) })];
    }

    /// <summary>The attacks: for each fight worth it, each side that came from afar to it.</summary>
    public Push[] Pushes(Fight[] fights, long least = 1500)
    {
        (int Tick, int Id, int Side, int X, int Y, int FromX, int FromY, int Worth)[] shooters;
        lock (_lock) shooters = [.. _shooters];
        var pushes = new List<Push>();
        foreach (Fight fight in fights.Where(f => f.All >= least))
            for (int side = 0; side < Sides; side++)
            {
                var seen = new HashSet<int>();
                long worth = 0, x = 0, y = 0;
                int first = int.MaxValue;
                // Who came first says from where the attack came: later ones have been there for long.
                for (int n = Array.FindIndex(shooters, s => s.Tick >= fight.From - 12 * Second); n >= 0 && n < shooters.Length && shooters[n].Tick <= fight.Until; n++)
                {
                    var one = shooters[n];
                    long dx = one.X - fight.X, dy = one.Y - fight.Y;
                    if (one.Side != side || dx * dx + dy * dy > 4L * Near * Near || !seen.Add(one.Id)) continue;
                    (worth, x, y, first) = (worth + one.Worth, x + (long)one.FromX * one.Worth, y + (long)one.FromY * one.Worth, Math.Min(first, one.Tick));
                }
                if (worth < 1000) continue;
                (int fromX, int fromY) = ((int)(x / worth), (int)(y / worth));
                long wayX = fromX - fight.X, wayY = fromY - fight.Y;
                if (wayX * wayX + wayY * wayY < 70_000L * 70_000) continue; // it stood there already
                pushes.Add(new Push(Math.Max(0, first - Back / 2 * Second), fight.Until, side, fromX, fromY, fight.X, fight.Y, worth));
            }
        return Joined([.. pushes.OrderBy(p => p.From)]);
    }

    // One army that fights in several places near each other is one attack, or its arrows would hide everything.
    private static Push[] Joined(Push[] all)
    {
        var joined = new List<Push>();
        foreach (Push push in all)
        {
            int with = joined.FindIndex(p => p.Side == push.Side && p.From <= push.Until && push.From <= p.Until && IsNear(p.X - push.X, p.Y - push.Y, 100_000) && IsNear(p.FromX - push.FromX, p.FromY - push.FromY, 180_000));
            if (with < 0) { joined.Add(push); continue; }
            Push one = joined[with];
            long sum = one.Worth + push.Worth;
            int Between(int a, int b) => (int)((a * one.Worth + b * push.Worth) / sum);
            joined[with] = new Push(one.From, Math.Max(one.Until, push.Until), one.Side, Between(one.FromX, push.FromX), Between(one.FromY, push.FromY), Between(one.X, push.X), Between(one.Y, push.Y), Math.Max(one.Worth, push.Worth) + Math.Min(one.Worth, push.Worth) / 2); // some fought in both
        }
        return [.. joined];

        static bool IsNear(long x, long y, long far) => x * x + y * y < far * far; // mm
    }
}
