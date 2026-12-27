namespace TidebreakWars.Rules;

// Which upgrades it buys. It asks what its army would be worth with each of them, against what it expects of the enemy, in the
// same way in which it chooses its units (Worth). So a new row in upgrades.csv with a gift that exists needs no line here.
// What it has bought makes the units that have it worth more, and it makes more of them.
public sealed partial class Builder
{
    // In a test of one computer against another: this one buys none.
    internal static Func<Match, byte, bool>? Unimproved;

    private const int LooksForUpgrades = 12 * Second;
    private int _nextUpgrade;
    private int _supposed = -1;                     // the number of an upgrade that it imagines to have
    private int _shown;                             // the upgrades that it has seen on enemies: a bit for each
    private readonly List<Upgrade> _wears = [];     // those of the type that it judges now
    private readonly List<Upgrade> _theyWear = [];

    /// <summary>
    /// How many times its army an upgrade counts for: those that come later have it too, and a better player thinks further
    /// ahead. In percent.
    /// </summary>
    private int Foresight => _level switch { BotLevel.Easy => 150, BotLevel.Medium => 180, BotLevel.Hard => 200, _ => 220 };

    private void WearUpgrades(UnitType unit)
    {
        _wears.Clear();
        foreach (Upgrade upgrade in _world.Types.Upgrades)
            if ((_world.HasUpgrade(_player, upgrade) || upgrade.Number == _supposed) && upgrade.Suits(unit)) _wears.Add(upgrade);
        _theyWear.Clear();
        if (_shown != 0) foreach (Upgrade upgrade in _world.Types.Upgrades) if ((_shown >> upgrade.Number & 1) != 0) _theyWear.Add(upgrade);
    }

    /// <summary>What upgrades of both change in a fight of two types.</summary>
    private void Upgraded(UnitType unit, UnitType enemy, ref long gain, ref long loss)
    {
        foreach (Upgrade upgrade in _wears) Improve(upgrade, unit, enemy, ref gain, ref loss);
        foreach (Upgrade upgrade in _theyWear) if (upgrade.Suits(enemy)) Improve(upgrade, enemy, unit, ref loss, ref gain);
    }

    /// <summary>What an upgrade of one type adds to what it takes from another, and what it saves of what it loses.</summary>
    private void Improve(Upgrade upgrade, UnitType unit, UnitType enemy, ref long gain, ref long loss)
    {
        Weapon? ours = _world.Types.GunFor(unit.Index, enemy.Index), theirs = _world.Types.GunFor(enemy.Index, unit.Index);
        int beside = Math.Clamp(_crowd / 4, 0, 6);
        switch (upgrade.Gift)
        {
            case Gift.Arc when ours is { Blast: 0 }: gain = gain * (100 + upgrade.Percent * Math.Min(beside, 3) / 4) / 100; break;
            case Gift.Shock when ours is { Blast: 0 }: gain = gain * (100 + upgrade.Percent * Math.Min(beside, 4) * 3 / 11) / 100; break;
            case Gift.Fire when ours != null && enemy.Mover is not (Mover.Air or Mover.Ship or Mover.Fixed): gain += Beats(upgrade.Gun!) * 2 / 3; break; // several burn the same ground, and not everybody stays in it
            case Gift.Wing: gain += Beats(upgrade.Gun!) * upgrade.Gun!.HitChance / 135; break;
            case Gift.Pack: loss = loss * 100 / (100 + 4 * upgrade.Amount * upgrade.Percent / (100 - upgrade.Percent)); break;
            case Gift.Plates when theirs != null:
                int hit = _world.Types.Harm(theirs, unit.Index) / unit.Health; // percent of its health
                if (hit >= 3) loss = loss * 100 / (100 + Math.Min(100, hit * upgrade.Amount) * upgrade.Percent / 35);
                break;
            case Gift.Arms: loss = loss * 100 / (100 + upgrade.Amount * 2 / 5); break; // so much in the thirty seconds of a fight
            case Gift.Flares when theirs is { Flight: not (Flight.Beam or Flight.Lightning or Flight.Flame) }: loss = loss * (100 - Math.Min(80, upgrade.Amount * Second * 300 / upgrade.Time)) / 100; break; // it goes there and back, so the first moment counts for more
            case Gift.Dust when theirs is { Scatter: 0 }: loss = loss * (100 - upgrade.Percent * 3 / 2) / 100; break;
            case Gift.Jets: (gain, loss) = (gain * (200 + upgrade.Percent) / 300, loss * 100 / upgrade.Percent); break;
            case Gift.Nets: (gain, loss) = (gain * (100 + upgrade.Percent / 5) / 100, loss * 85 / 100); break;
            case Gift.Parts: loss = loss * (100 - upgrade.Percent) / 100; break;
            case Gift.Vests when !_world.Map.Clock.Still || _match.Setup.Sea == SeaSpeed.HighWater: (gain, loss) = (gain * 112 / 100, loss * 88 / 100); break;
            case Gift.Marks when ours != null && upgrade.Puts!.Works(enemy):
                Condition puts = upgrade.Puts;
                if (puts.Taken > 100) gain = gain * (100 + (puts.Taken - 100) * 4 / 3) / 100;
                if (puts.Reload > 100) loss = loss * (100 + puts.Reload) / (2 * puts.Reload);  // not all who shoot are hit at that moment
                if (puts.Speed < 100) (gain, loss) = (gain * (100 + (100 - puts.Speed) / 4) / 100, loss * (100 - (100 - puts.Speed) / 5) / 100);
                break;
        }

        // The same measure as Rate, for a gun beside the first.
        long Beats(Weapon gun) => _world.Types.Harm(gun, enemy.Index) * (60L * Second / gun.Reload) * enemy.Cost / enemy.Health * 10 / unit.Cost;
    }

    /// <summary>What an upgrade would add to the army that it has now, in the money for which it would get as much more of it.</summary>
    internal long Adds(Upgrade upgrade)
    {
        long adds = 0;
        for (int type = 0; type < _have.Length; type++)
        {
            UnitType unit = _world.Types[type];
            if (_have[type] == 0 || !upgrade.Suits(unit)) continue;
            // Who has no weapon gains what keeps him alive, and that is no reason to buy it.
            if (unit.Damage == 0) continue;
            long without = Math.Clamp(Compare(unit), 1, 990);
            _supposed = upgrade.Number;
            long with = Math.Clamp(Compare(unit), 1, 990);
            _supposed = -1;
            // Twice as strong in a duel is as good as 1.4 times as many: the more there are, the longer all of them shoot.
            long stronger = with * (1000 - without) * 10_000 / Math.Max(1, without * (1000 - with));
            adds += _have[type] * (Numbers.Sqrt(stronger) - 100) / 100;
        }
        return adds;
    }

    /// <summary>For the match tool: what it thinks of an upgrade with all that it sees now.</summary>
    internal long Judge(Upgrade upgrade)
    {
        _mine.Clear();
        for (int i = 0; i < _world.Count; i++) if (_world.Alive[i] && _world.Player[i] == _player && _world.Kind[i] != Mover.Fixed) _mine.Add(i);
        Consider();
        return Adds(upgrade);
    }

    /// <summary>Buys what is worth its money for the army that it has. The guard of its base comes first.</summary>
    private void BuyUpgrades()
    {
        int tick = _world.Tick;
        if (tick < _nextUpgrade || Unimproved?.Invoke(_match, _player) == true) return;
        _nextUpgrade = tick + LooksForUpgrades;
        if (!Guarding || _match.LacksCommand(_player) || Me.LowPower || Me.Queue.Exists(j => _world.Types[j.Type].Upgrade != null)) return;
        // It pays bit by bit, and whoever plays well has nothing in his purse. But a building that waits for money comes first.
        if (Me.Queue.Exists(j => _world.Types[j.Type].IsBuilding && j.State == JobState.NoMoney)) return;
        bool idle = _match.UnlimitedMoney || Me.Money > Rich;
        Upgrade? best = null;
        long most = 0;
        bool looked = false;
        foreach (Upgrade upgrade in _world.Types.Upgrades)
        {
            if (_match.WhyNot(_player, upgrade.Type.Index) != Lack.None) continue;
            if (!looked) { Consider(); looked = true; }
            // Whose money lies idle loses less by it.
            long worth = Adds(upgrade) * (Foresight + (idle ? 60 : 0)) / 100 * 1000 / upgrade.Cost;
            if (worth > Math.Max(most, 999)) (most, best) = (worth, upgrade);
        }
        if (best != null) Give(OrderKind.Build, -1, [_world.SlotOf(_match.MakerFor(_player, best.Type.Index))], best.Type.Index);
    }

    /// <summary>What enemies carry that it sees now. It does not forget it.</summary>
    private void NoticeUpgrades(int enemy)
    {
        if (_world.GiftsOf(enemy) == 0 || !View.CanSee(enemy)) return;
        foreach (Upgrade upgrade in _world.Types.Upgrades)
            if (_world.HasUpgrade(_world.Player[enemy], upgrade) && upgrade.Suits(_world.TypeOf(enemy))) _shown |= 1 << upgrade.Number;
    }
}
