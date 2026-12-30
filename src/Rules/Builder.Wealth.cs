namespace TidebreakWars.Rules;

// An Admiral does not let money lie, and on the big maps nobody does. What he owns decides how much he builds at the same time, how large his base and his
// army become and on how many fronts he attacks. He has nothing for it that a person does not have: the same orders, the
// same prices, the same time. With unlimited money every level does so, the better the more.
public sealed partial class Builder
{
    // In a test of one computer against another, whether this one still plays as it did before.
    internal static Func<Match, byte, bool>? Plainly;

    private const int Purse = 3000;                 // brine-fire that he keeps for what comes next
    private const int AtOnceMost = 8;               // jobs of one building at the same time

    private readonly bool _grows;
    private readonly int _settles;                  // the time for each step of wealth

    /// <summary>
    /// How rich he is: 0 for somebody who spends what he earns, and one more for each three thousand that lie idle, up to 10. It takes him time to get used
    /// to it: with unlimited money everybody would be overrun in three minutes otherwise. With unlimited money there is no end to it: see Builder.Growth.cs.
    /// </summary>
    private int Wealth => !_grows || _gentle && !Spreads ? 0 : Spreads ? _world.Tick / _settles : Math.Clamp((Me.Money - Purse) / 3000, 0, Math.Min(10, _world.Tick / _settles));

    private int MostStrength => Spreads ? _crowded ? 0 : _wants * 5 / 4 : _habits.Most + 16 * Wealth + Grown;
    private int MostSent => Spreads ? Math.Max(_habits.Largest, Strength(_mine) * (IsFarAhead ? 10 : 8) / 10) : _habits.Largest + 8 * Wealth;
    private int MostTurrets => Spreads ? 3 * Math.Max(1, Count(_command)) + _threat / 3 : Turrets + Wealth * 2 / 3;
    private int MostFlak => Spreads ? int.MaxValue : 4 + Wealth / 2;
    private int WantedExtractors => _habits.Extractors + Math.Min(4, Wealth);

    /// <summary>Lets each building work on more things at once while there is money for them, as a person can.</summary>
    private void SpendMore()
    {
        if (!_grows) return;
        int wanted = Math.Min(AtOnceMost, Spreads ? Math.Min(1 + Wealth, NeededAtOnce) : 1 + Wealth);
        // Not up and down with every purchase: it goes back only when the money is really gone.
        if (wanted > Me.AtOnce || wanted == 1 && Me.AtOnce > 1 && Me.Money < Purse / 2) _match.Give(new Command(_player, OrderKind.SetAtOnce, wanted, -1, []));
    }

    /// <summary>Gives a factory as many units to make as it can work on. Each one counts for the choice of the next, so that it is not ten times the same.</summary>
    private void FillUp(int factory, int id)
    {
        for (int n = Me.Queue.Count(j => j.Maker == id); n < Me.AtOnce; n++)
        {
            (int type, int score) = BestOf(factory);
            if (type < 0 || score <= 0 || _match.HasEnough(_player, _ordered)) return;
            Give(OrderKind.Build, -1, [factory], type);
            _have[type] += _world.Types[type].Cost;
            Cover(_world.Types[type], _world.Types[type].Cost);
            _ordered[type]++;
            if (_world.Types[type] is { Helps: true } or { Pulls: true }) _nextHelper = _world.Tick + HelperRest;
            if (_world.Types[type].Robs) { _nextSpy = _world.Tick + SpyRest; return; }
            if (_world.Types[type].Role == Role.Spy) { _nextHacker = _world.Tick + 100 * Second; return; }
        }
    }

    private readonly int[] _ordered; // of each type since the queue was looked at: an order is carried out only later

    /// <summary>What is being made counts like what is there.</summary>
    private void CountQueue()
    {
        Array.Clear(_ordered);
        foreach (Job job in Me.Queue) if (_world.Types[job.Type] is { IsBuilding: false, Upgrade: null }) _have[job.Type] += _world.Types[job.Type].Cost;
    }

    private int Queued(int type) => Me.Queue.Count(j => j.Type == type);

    /// <summary>The power that is left when everything stands that is ordered now.</summary>
    private int PowerToCome => Me.PowerMade - Me.PowerUsed + Me.Queue.Where(j => _world.Types[j.Type].IsBuilding).Sum(j => _world.Types[j.Type].Power);

    /// <summary>What a rich one builds besides the plan: more of everything that makes units, by turns, with the power for it.</summary>
    /// <returns>The type to order now, or -1.</returns>
    private int Luxury()
    {
        int wealth = Wealth;
        if (wealth == 0 || _crowded || Me.Queue.Count(j => _world.Types[j.Type].Tab == Tab.Structures) >= Math.Min(4, wealth)) return -1;
        if (PowerToCome < (HasManyHands ? PowerSpare : 15)) return _plant;
        int airfield = _match.Own(_player, Role.Airfield), barracks = _match.Own(_player, Role.Barracks);
        ReadOnlySpan<(int Type, int Most)> list = Spreads
            ? [(_hangar, 1 + _wants / 12), (_yard, 1 + _wants / 45 + _fleet / 10), (airfield, 1 + _wants / 35 + _aloft / 6000), (barracks, 1 + _wants / 45)]
            : [(_hangar, MostHangars + wealth / 2), (_yard, 1 + wealth / 4), (airfield, 1 + wealth / 3), (barracks, 1 + wealth / 5)];
        int best = -1, least = int.MaxValue;
        foreach ((int type, int most) in list)
        {
            int have = Count(type) + Queued(type);
            if (type < 0 || HasManyHands && HasNoPlace(type) || have >= most || have == 0 || have * 100 / most >= least || _match.WhyNot(_player, type) != Lack.None) continue;
            (best, least) = (type, have * 100 / most);
        }
        return best >= 0 && PowerToCome + _world.Types[best].Power < 0 ? _plant : best;
    }

    /// <summary>A second place for a very large army, far from the first: what makes buildings and units, or else an extractor. Or -1.</summary>
    private int SecondFront(int first)
    {
        int best = -1;
        long most = 120_000L * 120_000;
        bool core = false;
        foreach ((int enemy, int at) in Enemies())
        {
            if (_many && _world.Player[enemy] != _rival || _world.TypeOf(enemy) is not { IsBuilding: true, OnWater: false } type || !type.IsCore && !type.OnVent) continue;
            if (core && !type.IsCore || Far(first, at) is var far && far < (core == type.IsCore ? most : 120_000L * 120_000) || !CanReach(at, false)) continue;
            (best, most, core) = (at, far, type.IsCore);
        }
        return best;
    }

    /// <summary>Sends an army, or the quicker third of a very large one to another place at the same time, so that whoever defends has to be in two places.</summary>
    private void Send(int[] ready, int target, bool land, bool sea)
    {
        if (land && _character.Fronts > 1) ready = Fan(ready, target);
        else if (_grows && land && _character.Fronts > 0 && Strength(ready) >= 2 * Strong && SecondFront(target) is >= 0 and var second)
        {
            int[] quick = [.. ready.OrderByDescending(_world.SpeedOf).ThenBy(i => i).Take(ready.Length / 3)];
            if (!_many || CanCross(Base, second, quick))
            {
                Give(OrderKind.AttackMove, second, quick, cautious: true);
                ready = [.. ready.Except(quick)];
            }
        }
        if (sea) ready = OverWater(ready);
        ready = ThroughTunnel(ready, target);
        if (ready.Length > 0) Give(OrderKind.AttackMove, target, ready, cautious: true);
    }
}
