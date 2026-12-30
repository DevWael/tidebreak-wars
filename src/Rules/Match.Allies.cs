namespace TidebreakWars.Rules;

/// <summary>What an ally is asked for: to destroy something, to go somewhere and hold it, or to save a base.</summary>
public enum CallKind : byte { Attack, Hold, Defend }

/// <summary>What a mark of an ally says: come here, I am on my way, or I am there.</summary>
public enum MarkKind : byte { Asks, Coming, There }

/// <summary>A mark of an ally on the map. It is all that allies ever tell each other.</summary>
/// <param name="Player">Whose colour it has.</param>
/// <param name="Target">The slot of the enemy it belongs to, or -1 for a place.</param>
/// <param name="From">Where the army is that comes, or -1.</param>
/// <param name="Since">The tick in which it began.</param>
public readonly record struct AllyMark(byte Player, MarkKind Kind, int Cell, int Target, int From, int Since);

/// <summary>One player wants something from one of his allies.</summary>
/// <param name="number">Counts up in a match, so that nobody answers twice.</param>
/// <param name="target">The id of the enemy to destroy, or -1.</param>
public sealed class Call(int number, byte from, byte to, CallKind kind, int cell, int target, int since)
{
    public readonly int Number = number, Target = target, Since = since;
    public readonly byte From = from, To = to;
    public readonly CallKind Kind = kind;
    public int Cell = cell;
    /// <summary>The tick in which a person began to see it as a ring, or -1.</summary>
    public int Shown = -1;
}

// Allies who help each other: the owner's wish of December 27, point 33. Somebody asks with an order, computers answer by
// going there, and nobody says a word. Here is who asks whom; what a computer does about it is in Builder.Allies.cs.
public sealed partial class Match
{
    private const int CallLasts = 10 * 60 * Tide.TicksPerSecond;   // then it is forgotten, whatever has become of it
    /// <summary>How long the ring of an ally who asks can be seen.</summary>
    public const int RingLasts = 30 * Tide.TicksPerSecond;
    private const int RestAfterAttack = 5 * 60 * Tide.TicksPerSecond, RestAfterDefence = 2 * 60 * Tide.TicksPerSecond; // between two rings for the same person
    private const long SamePlace = 25_000L * 25_000;                // square mm: a second click so near takes the first one back
    private const long Before = 280_000L * 280_000, AtCore = 130_000L * 130_000; // an army so near to what makes things is about to attack it, and friends so near can protect it
    private const int AlarmFrom = 6 * 550, AlarmUntil = 2 * 550;    // brine-fire of enemies there
    private const int WatchEvery = 2 * Tide.TicksPerSecond;

    private readonly List<Call> _calls = [];
    private readonly int[] _ringRest = new int[World.MostPlayers];  // for each person: the tick before which nobody asks him again
    private int _callsMade;

    /// <summary>What players want from their allies now.</summary>
    public IReadOnlyList<Call> Calls => _calls;

    /// <summary>Whether a player has an ally who plays by himself and is still there.</summary>
    public bool HasHelpers(int player)
    {
        for (int p = 0; HasBases && p < Players.Length; p++) if (IsHelper(player, p)) return true;
        return false;
    }

    /// <summary>Whether somebody can be asked by a player: a computer on his side that is not out, and in a match together also another person.</summary>
    public bool IsHelper(int player, int ally) => IsAlly(player, ally) && (Setup.Players[ally].Computer != null || Setup.Players[player].Computer == null);

    private bool IsAlly(int player, int ally) => (uint)ally < (uint)Players.Length && ally != player && Setup.Players[ally].Side == Setup.Players[player].Side && !Players[ally].Out && !IsRaider(ally);

    /// <summary>
    /// Somebody asks his allies: all of them, or the one that Type names. Target is the enemy to destroy; without one they
    /// go to Cell and hold it. With neither he wants nothing any more. The same again takes it back, and something new takes the place of what he wanted before.
    /// </summary>
    private void Ask(Command order)
    {
        if (!HasBases) return;
        if (order is { Cell: < 0, Target: < 0 }) { _calls.RemoveAll(c => c.From == order.Player && c.Kind != CallKind.Defend && (order.Type < 0 || c.To == order.Type)); return; }
        TeamView view = World.Views[Setup.Players[order.Player].Side];
        bool person = Setup.Players[order.Player].Computer == null;
        int slot = World.SlotOf(order.Target), cell = order.Cell;
        if (slot >= 0 && (World.Team[slot] == view.Team || !view.HasMet(slot) || view.SawFall(slot))) slot = -1;
        if (slot >= 0) { (int x, int y, _, _) = view.LastSeen(slot); cell = view.CanSee(slot) ? World.CellOf(slot) : Map.CellAt(x, y); }
        if (!Map.Has(cell)) return;
        int target = slot >= 0 ? order.Target : -1;
        bool Asked(Call c) => c.From == order.Player && c.Kind != CallKind.Defend && (order.Type < 0 || c.To == order.Type);
        if (_calls.RemoveAll(c => Asked(c) && (target >= 0 ? c.Target == target : c.Target < 0 && Map.Between(c.Cell, cell) < SamePlace)) > 0) return;
        _calls.RemoveAll(Asked);
        for (int p = 0; p < Players.Length; p++)
        {
            if (order.Type >= 0 && p != order.Type || !(person ? IsHelper(order.Player, p) : IsAlly(order.Player, p))) continue;
            Add(order.Player, p, target >= 0 ? CallKind.Attack : CallKind.Hold, cell, target);
        }
    }

    private void Add(int from, int to, CallKind kind, int cell, int target)
    {
        var call = new Call(++_callsMade, (byte)from, (byte)to, kind, cell, target, World.Tick);
        BuilderOf(to)?.Hear(from: call); // a computer, or one that plays for somebody who is away
        // What a person asks of another is always seen.
        if (Setup.Players[to].Computer == null && Setup.Players[from].Computer == null && kind != CallKind.Defend) call.Shown = World.Tick;
        else if (Setup.Players[to].Computer == null && World.Tick >= _ringRest[to]) (call.Shown, _ringRest[to]) = (World.Tick, World.Tick + RingLasts + (kind == CallKind.Defend ? RestAfterDefence : RestAfterAttack));
        _calls.Add(call);
    }

    /// <summary>Whether a ring for a person would be seen now: they come one at a time, and seldom.</summary>
    internal bool MayRing(int person) => World.Tick >= _ringRest[person];

    private void RunCalls()
    {
        if (!HasBases || Players.Length <= 2) return;
        for (int n = _calls.Count - 1; n >= 0; n--)
            if (_calls[n] is var c && (Players[c.From].Out || Players[c.To].Out || World.Tick - c.Since > CallLasts)) _calls.RemoveAt(n);
        // Each player in turn, so that no tick has all of them.
        for (int p = 0; p < Players.Length; p++) if ((World.Tick + p * WatchEvery / Players.Length) % WatchEvery == 0) WatchBase(p);
    }

    /// <summary>When the heart of a base may fall, the allies of its player are asked for help without a word of his. It ends when the enemies there are gone.</summary>
    private void WatchBase(int player)
    {
        bool allied = false;
        for (int p = 0; p < Players.Length; p++) allied |= IsAlly(player, p);
        if (!allied || Players[player].Out) return;
        byte side = Setup.Players[player].Side;
        TeamView view = World.Views[side];
        int worst = -1;
        long most = 0, friends = 0;
        _cores.Clear();
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == player && World.TypeOf(i).IsCore) _cores.Add(i);
        if (_cores.Count == 0) return;
        Span<long> foes = stackalloc long[Math.Min(64, _cores.Count)];
        foes.Clear();
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Team[i] == side || World.TypeOf(i) is not { IsBuilding: false, Damage: > 0, Jet: false } || !view.CanSee(i)) continue;
            for (int n = 0; n < foes.Length; n++) if (World.DistanceBetween(i, _cores[n]) < Before) foes[n] += World.TypeOf(i).Cost;
        }
        for (int n = 0; n < foes.Length; n++) if (foes[n] > most) (most, worst) = (foes[n], _cores[n]);
        bool asked = _calls.Exists(c => c.From == player && c.Kind == CallKind.Defend);
        if (most < (asked ? AlarmUntil : AlarmFrom)) { if (asked) _calls.RemoveAll(c => c.From == player && c.Kind == CallKind.Defend); return; }
        int cell = World.CellOf(worst);
        if (asked) { foreach (Call c in _calls) if (c.From == player && c.Kind == CallKind.Defend) c.Cell = cell; return; }
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Team[i] == side && World.TypeOf(i) is { Damage: > 0, Jet: false } type && World.DistanceBetween(i, worst) < AtCore) friends += type.Cost;
        if (most * 4 < friends * 3) return;         // who waits until they are more has fallen before anybody is there: a friend needs 45 seconds, docs/middle-game.md
        for (int p = 0; p < Players.Length; p++) if (IsAlly(player, p)) Add(player, p, CallKind.Defend, cell, -1);
    }

    private readonly List<int> _cores = [];         // of the player whose base it looks at

    /// <summary>Whether the heart of a player's base may fall now.</summary>
    internal bool IsInAlarm(int player) => _calls.Exists(c => c.From == player && c.Kind == CallKind.Defend);

    /// <summary>The marks that a player sees: of those who are really on their way for him, and one of an ally who asks him.</summary>
    public void ReadMarks(int viewer, List<AllyMark> into)
    {
        into.Clear();
        foreach (Call call in _calls)
            if (call.To == viewer && call.Shown >= 0 && World.Tick - call.Shown < RingLasts)
                into.Add(new AllyMark(call.From, MarkKind.Asks, call.Cell, -1, -1, call.Shown));
        // Who asks has only his ring as long as it can be seen, also when he has set off himself.
        foreach (Builder builder in _builders) if (builder.MarkFor(viewer) is { } mark && !into.Exists(m => m.Player == mark.Player && m.Kind == MarkKind.Asks && Map.Between(m.Cell, mark.Cell) < AtCore)) into.Add(mark);
    }

    // Only what orders and rules have brought about counts here: a match that is played again from its orders has no computers who think.
    private void AddCalls(ref Hash hash)
    {
        foreach (Call c in _calls) { hash.Add(c.Number); hash.Add(c.From << 8 | c.To); hash.Add(c.Cell); hash.Add(c.Target); hash.Add(c.Shown); }
    }
}
