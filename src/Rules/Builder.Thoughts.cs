namespace TidebreakWars.Rules;

/// <summary>What the better computers think of besides the rest. Each one can be left out, to measure what it is worth: docs/clever.md.</summary>
[Flags]
internal enum Thought
{
    None = 0,
    /// <summary>What it has seen of the enemy counts for more than what the enemy could have besides.</summary>
    Believes = 1,
    /// <summary>It strikes an army before its base when the sea is about to close the way home behind it.</summary>
    Traps = 2,
    /// <summary>A group that is losing its fight goes home together, as long as somebody is left.</summary>
    Lives = 4,
    /// <summary>A few quick ones show themselves somewhere else before its army comes.</summary>
    Feints = 8,
    /// <summary>What flies against it and nobody can hit is answered before anything else.</summary>
    Skies = 16,
    /// <summary>With money without end it places everything that is ready, and not one building at a time.</summary>
    Hands = 32,
    /// <summary>On a large map its armies gather before they attack against a single enemy too, and it finishes what it has won: Builder.Press.cs.</summary>
    Gathers = 64,
    /// <summary>A match that it has clearly won it ends, at every tide: Builder.Ends.cs.</summary>
    Ends = 128,
    /// <summary>Against a team Easy and Medium take an enemy each, and from Hard on one chooses and the others follow him: Builder.Shares.cs. The only one that every level has.</summary>
    Shares = 32768,
    /// <summary>As Hands, with money that has an end, on a map with more than two starts: Builder.Hands.cs.</summary>
    Places = 512,
    /// <summary>Does not build an extractor again at once where one fell before it had paid for itself: Builder.Vents.cs.</summary>
    Shuns = 1024,
    /// <summary>To finish somebody it does not wait for dry ground: what floats and flies goes over the water: Builder.Floods.cs.</summary>
    Waves = 4096,
    /// <summary>On a map with more than two starts a second gun later, of a type that it does not have: Builder.Arsenal.cs.</summary>
    Varies = 16384,
    /// <summary>It knows that a blast hits several at once, for units as for defences: Builder.Warriors.cs.</summary>
    Blasts = 8192,
    /// <summary>With a second gun on a map with more than two starts it can still have something that helps the guns, or reaches far: Builder.Arsenal.cs.</summary>
    Domes = 65536,
    /// <summary>What flies only once has a leader of its own: Builder.Stings.cs.</summary>
    Stings = 131072,
    /// <summary>An army that shoots from behind wants somebody hard before it: Builder.Front.cs.</summary>
    Fronts = 262144,
    /// <summary>Of two vents that are about as near it takes the one first that is further from the enemy: Builder.Vents.cs. Nobody has it yet: docs/main-tanks.md.</summary>
    Quiet = 524288,
    All = 255 + Places + Shuns + Waves + Blasts + Varies + Shares + Domes + Stings + Fronts,
}

// Which computer has which thoughts. Many others were tried and brought nothing: docs/clever.md has the list, with the numbers.
public sealed partial class Builder
{
    /// <summary>For the match tool: the thoughts that a player has. In the game nobody sets it.</summary>
    internal static Func<Match, byte, Thought?>? ThinksOf;

    /// <summary>For the match tool: what a factory that is free thinks of a unit: its worth, how well it gets there, how many of the kind it has, the sum of it all, and how much its commander likes it.</summary>
    internal static Action<Match, byte, UnitType, int, int, int, int, int>? Weighed;

    private readonly Thought _thoughts;

    // Missions were weighed without them.
    private static Thought Of(Match match, byte player, BotLevel level) => ThinksOf?.Invoke(match, player) ?? (match.Setup.Mission != null ? Thought.None : level switch { >= BotLevel.Hard => Thought.All, BotLevel.Medium => Thought.Ends | Thought.Shares | Thought.Fronts, _ => Thought.Shares });

    /// <summary>For tests.</summary>
    internal Thought Thoughts => _thoughts;

    internal int WorthNow(UnitType unit) { Consider(); return Worth(unit); }

    private bool Has(Thought thought) => (_thoughts & thought) != 0;

    /// <summary>
    /// How much counts of what an enemy could have and nobody has seen, in percent. With 100 it built a little against everything, and too little
    /// against what was there. With 40 it wins less, with 4 about as much. Not 0: then it would be helpless against the first thing it has not seen.
    /// </summary>
    private int Imagined => Has(Thought.Believes) ? 15 : 100;

    // ---- The water behind them ----

    private const int TrapFrom = 130 * Second;       // so long before tanks have to be off the flats it begins
    private const int TrapReach = 260_000;          // mm: so far from its base it looks for them
    private int _trapAgain, _trapAt = -Minute;

    /// <summary>For the match tool: how many traps it has sprung.</summary>
    internal int Sprung { get; private set; }

    /// <summary>
    /// Who stands on this side of the flats when the water comes back cannot go home and gets no help. So shortly before that the whole army
    /// that is at home goes for the largest group it sees there, when it is clearly stronger. It never goes onto the flats itself: the order is a careful one.
    /// </summary>
    private void SpringTrap()
    {
        if (!Has(Thought.Traps) || _world.Tick < _trapAgain || Map.Clock.Still) return;
        int left = TimeToCross();
        if (left <= 0 || left > TrapFrom * Map.Clock.Slower) return;
        int best = -1, most = 0;
        foreach ((int enemy, int at) in Enemies())
        {
            if (!IsStranded(enemy, at)) continue;
            int size = 0;
            foreach ((int other, int cell) in Enemies()) if (IsStranded(other, cell) && Far(cell, at) < 60_000L * 60_000) size += _world.TypeOf(other).Cost;
            if (size > most) (most, best) = (size, at);
        }
        if (best < 0 || most < 2 * OneStrong) return;
        int[] army = [.. _mine.Where(i => _role[i] == Post.Army && !Rests(i) && _world.TypeOf(i) is { Damage: > 0, Jet: false, OnlySinks: false } && _world.Kind[i] != Mover.Ship && _world.Health[i] > _world.TypeOf(i).Health * 50 && MayGo(i, best))];
        if (army.Sum(i => (long)_world.TypeOf(i).Cost) * 10 < most * 12L) return;
        _trapAgain = _world.Tick + 12 * Second;
        if (_world.Tick - _trapAt > 60 * Second) Sprung++; // else it only follows them
        _trapAt = _world.Tick;
        LastTrick = ("trap", _world.Tick, Base, best, army);
        foreach (int i in army) _sentAt[i] = _world.Tick;
        Give(OrderKind.AttackMove, best, [.. army.Where(i => _world.Aim[i] < 0)], cautious: true);

        // A land unit that it sees, on this side, with flats between it and its home.
        bool IsStranded(int enemy, int at) => _world.Kind[enemy] == Mover.Land && _world.TypeOf(enemy).Damage > 0 && View.CanSee(enemy) && Far(at, Base) < (long)TrapReach * TrapReach
            && HomeOf(_world.Player[enemy]) is var home && Far(at, Base) < Far(at, home) && !HasRoad(at, home);
    }
}
