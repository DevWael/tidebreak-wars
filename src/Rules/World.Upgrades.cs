namespace TidebreakWars.Rules;

// What a player has bought once for all his units: data/game/upgrades.csv. A unit has an upgrade as long as the player who
// leads it has it, so there is nothing to put on and nothing to lose. In a match without upgrades all of this costs one question.
public sealed partial class World
{
    private static readonly int GiftKinds = Enum.GetValues<Gift>().Length;
    private const int HardHit = 3;                  // percent of the full health: what plates are made for

    /// <summary>What each player has bought: a bit for each row of the table.</summary>
    public readonly int[] Upgrades;
    private bool _gifted;                           // somebody has something
    internal bool HasGifts => _gifted;
    private readonly int[] _gifts;                  // of each player and type: a bit for each gift
    private readonly int[] _giver;                  // of each player and gift: the number of the upgrade that brings it
    private readonly int[] _worn;                   // of a pack: the harm that it has swallowed, in 1/100 of a hit point. Of plates: how many are gone
    private readonly int[] _giftAt;                 // the tick from which its drone shoots again, or its flares are ready
    /// <summary>Lost units whose parts are worth money to their player: the match pays.</summary>
    internal readonly List<(int Player, int Money, int X, int Y)> Parts = [];

    public bool HasUpgrade(int player, Upgrade upgrade) => (Upgrades[player] >> upgrade.Number & 1) != 0;

    /// <summary>A player has it from now on, on all units that he has and will have.</summary>
    public void Grant(int player, Upgrade upgrade)
    {
        if (HasUpgrade(player, upgrade)) return;
        _gifted = true;
        Upgrades[player] |= 1 << upgrade.Number;
        _giver[player * GiftKinds + (int)upgrade.Gift] = upgrade.Number;
        foreach (UnitType type in Types.All)
        {
            if (!upgrade.Suits(type)) continue;
            _gifts[player * Types.Count + type.Index] |= 1 << (int)upgrade.Gift;
            if (upgrade.Gift == Gift.Jets) _edge[player].Hasten(type.Index, upgrade.Percent);
        }
        _hasVehicles |= upgrade.Gift == Gift.Fire;  // they look after ground that burns
    }

    /// <summary>The upgrade that gives something to a unit, or null when it does not have it.</summary>
    public Upgrade? GiftOf(int i, Gift gift) => _gifted ? GiftOf(Player[i], Type[i], gift) : null;

    public Upgrade? GiftOf(int player, int type, Gift gift) => (_gifts[player * Types.Count + type] >> (int)gift & 1) == 0 ? null : Types.Upgrades[_giver[player * GiftKinds + (int)gift]];

    /// <summary>All that a type of a player has.</summary>
    public IEnumerable<Upgrade> UpgradesOf(int player, int type) => Types.Upgrades.Where(u => HasUpgrade(player, u) && u.Suits(Types[type]));

    /// <summary>The same as bits, for the screen: 1 for each gift.</summary>
    public int GiftsOf(int i) => _gifted ? _gifts[Player[i] * Types.Count + Type[i]] : 0;

    // ---- What a unit is and can do ----

    /// <summary>The sea does not stop this soldier: it freezes under his feet, or he wears a vest.</summary>
    public bool Floats(int i) => TypeOf(i).Skates || GiftOf(i, Gift.Vests) != null;

    private bool IsTrapFor(int i, int cell, int tick) => !Floats(i) && IsTrap(Team[i], Type[i], cell, tick);

    /// <summary>From how near enemies see it when it stands still, in mm. 0: from as far as everybody.</summary>
    public int StillOf(int i) => GiftOf(i, Gift.Nets) is not { } nets ? TypeOf(i).Still : TypeOf(i).Still > 0 ? Math.Min(TypeOf(i).Still, nets.Reach) : nets.Reach;

    /// <summary>What its first shot does more after it has stood still, in percent.</summary>
    private int AmbushOf(int i) => TypeOf(i).Ambush + (GiftOf(i, Gift.Nets)?.Percent ?? 0);

    /// <summary>
    /// The first strong shot that would hit an aircraft sets off its flares: for a moment every shot misses it, and then they
    /// have to be loaded again. No flare helps against light and lightning.
    /// </summary>
    private bool Dodges(int i, Weapon gun)
    {
        if (GiftOf(i, Gift.Flares) is not { } flares || gun.Flight is Flight.Beam or Flight.Lightning or Flight.Flame || Types.Harm(gun, Body(i)) == 0) return false;
        if (Tick < _giftAt[i]) return Tick < _giftAt[i] - flares.Time + flares.Amount * Tide.TicksPerSecond;
        if (Types.Harm(gun, Body(i)) < TypeOf(i).Health * HardHit) return false;
        _giftAt[i] = Tick + flares.Time;
        Note(EventKind.GiftWorks, i, (int)Gift.Flares);
        return true;
    }

    private int DustOf(int i) => GiftOf(i, Gift.Dust)?.Percent ?? 0; // only asked for somebody who moves

    // ---- Harm that a pack or plates take ----

    /// <summary>What is left of the shield of a soldier or of the plates of a tank, from 0 to 1000. -1: it has neither.</summary>
    public int GuardOf(int i) =>
        GiftOf(i, Gift.Pack) is { } pack ? Math.Max(0, 1000 - (int)(_worn[i] * 1000L / Swallows(i, pack)))
        : GiftOf(i, Gift.Plates) is { } plates ? Math.Max(0, 1000 - _worn[i] * 1000 / plates.Amount) : -1;

    private int Swallows(int i, Upgrade pack) => Math.Max(1, TypeOf(i).Health * pack.Amount); // 1/100 of a hit point, and Amount is in percent

    private int Softened(int i, int harm)
    {
        if (GiftOf(i, Gift.Pack) is { } pack && _worn[i] < Swallows(i, pack)) return harm * (100 - pack.Percent) / 100;
        if (GiftOf(i, Gift.Plates) is { } plates && _worn[i] < plates.Amount && harm >= TypeOf(i).Health * HardHit)
            return Math.Max(TypeOf(i).Health * HardHit, harm * (100 - plates.Percent) / 100); // never below a hard hit: by that Wear knows it
        return harm;
    }

    /// <param name="harm">What was left of the hit.</param>
    private void Wear(int i, int harm)
    {
        if (GiftOf(i, Gift.Pack) is { } pack)
        {
            if (_worn[i] >= Swallows(i, pack)) return;
            _worn[i] += harm;
            Note(EventKind.GiftWorks, i, (int)Gift.Pack);
        }
        else if (GiftOf(i, Gift.Plates) is { } plates && _worn[i] < plates.Amount && harm >= TypeOf(i).Health * HardHit)
        {
            _worn[i]++;
            Note(EventKind.GiftWorks, i, (int)Gift.Plates);
        }
    }

    /// <summary>For the tests: a hit of so much, in 1/100 of a hit point, that nobody has shot.</summary>
    internal void Strike(int i, int harm) => Hit(-1, i, _gifted ? Softened(i, harm) : harm);

    /// <summary>Once a second: what comes back in peace, and arms that repair all the time.</summary>
    private void CareForGifts()
    {
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || GiftsOf(i) == 0) continue;
            if (_worn[i] > 0 && (GiftOf(i, Gift.Pack) ?? GiftOf(i, Gift.Plates)) is var guard && (guard == null || Quiet(i) >= guard.Time)) _worn[i] = 0;
            if (GiftOf(i, Gift.Arms) is { } arms && Health[i] < TypeOf(i).Health * 100 && !IsCopy(i) && !IsCaught(i)) Mend(i, arms.Amount);
        }
    }

    // ---- What a hit does besides ----

    /// <summary>The upgrade that a shot carries, also when its gunner has fallen since.</summary>
    private Upgrade? CarriedBy(Shot shot, Gift gift) =>
        shot.Shooter >= 0 && (shot.Shooter & 0xFFFF) is var slot && slot < Count && Generation[slot] == shot.Shooter >> 16 && GiftOf(slot, gift) is { } upgrade && upgrade.Gun?.Index != shot.Gun ? upgrade : null;

    /// <param name="direct">It was aimed at this one and has no blast of its own.</param>
    private void GiveMore(Shot shot, Weapon gun, int target, bool direct)
    {
        if (CarriedBy(shot, Gift.Marks) is { } marks) Afflict(target, marks.Puts!, OwnerOf(shot.Shooter));
        if (!direct) return;
        if (CarriedBy(shot, Gift.Arc) is { } arc)
        {
            _struck.Clear();
            _struck.Add(target);
            int next = NearestVictim(shot.Team, gun, target, arc.Reach);
            if (next >= 0)
            {
                _hits.Add((shot.Shooter, next, Taken(next, Types.Harm(gun, Body(next)) * shot.Power / 100 * arc.Percent / 100, gun)));
                if (KeepEvents) Events.Add(new Event(EventKind.GiftWorks, target, (int)Gift.Arc, next, 0));
            }
        }
        if (CarriedBy(shot, Gift.Shock) is { } shock)
        {
            int bx = X[target] / BucketSize, by = Y[target] / BucketSize;
            for (int cy = Math.Max(0, by - 1); cy <= Math.Min(BucketsY - 1, by + 1); cy++)
                for (int cx = Math.Max(0, bx - 1); cx <= Math.Min(BucketsX - 1, bx + 1); cx++)
                    for (int other = _bucketHead[cy * BucketsX + cx]; other >= 0; other = _bucketNext[other])
                        if (other != target && Team[other] != shot.Team && Alive[other] && !IsUnder(other) && Types.Harm(gun, Body(other)) is > 0 and var harm && CanBeHitBy(other, gun) && FarFrom(other, X[target], Y[target], shock.Reach) < shock.Reach)
                            _hits.Add((shot.Shooter, other, Taken(other, harm * shot.Power / 100 * shock.Percent / 100, gun)));
            Note(EventKind.GiftWorks, target, (int)Gift.Shock);
        }
    }

    /// <summary>The ground burns where the shot has landed, unless the sea lies there or it was meant for the sky.</summary>
    private void SetGiftAlight(Shot shot, Weapon gun)
    {
        if (CarriedBy(shot, Gift.Fire) is not { } fire || shot.Target >= 0 && SlotOf(shot.TargetId) is >= 0 and var target && Kind[target] is Mover.Air or Mover.Ship) return;
        int cell = Map.CellAt(shot.ToX, shot.ToY);
        if (Map.Clock.Level(Tick) > Map.Ground[cell] || gun.Prefers[(int)Armour.Infantry] + gun.Prefers[(int)Armour.Heavy] == 0) return;
        SetAlight(shot, fire.Gun!);
    }

    // ---- The drone beside it ----

    /// <summary>It shoots at whomever its vehicle aims at, also while that one loads or drives.</summary>
    private void FlyWing(int i)
    {
        if (Aim[i] < 0 || Tick < _giftAt[i] || GiftOf(i, Gift.Wing) is not { } wing || IsCopy(i) || _stunned[i] || IsCaught(i)) return;
        int enemy = Aim[i];
        Weapon gun = wing.Gun!;
        long far = DistanceBetween(i, enemy);
        if (far > (long)gun.Range * gun.Range || Types.Harm(gun, Body(enemy)) == 0 || !CanBeHitBy(enemy, gun)) return;
        _giftAt[i] = Tick + gun.Reload;
        int time = gun.FlightTicks(Numbers.Sqrt(far));
        bool hits = !_moved[enemy] || _random.Next(100) < gun.HitChance * (100 - DustOf(enemy)) / 100;
        int x = X[enemy] + _wayX[enemy] * time, y = Y[enemy] + _wayY[enemy] * time;
        if (!hits) (x, y) = (x + WayX[Turned(i, _random.Next(16))] * 3, y + WayY[Turned(i, _random.Next(16))] * 3);
        Shots.Add(new Shot(gun.Index, IdOf(i), Team[i], PowerOf(i), enemy, IdOf(enemy), X[i], Y[i], Math.Clamp(x, 0, Map.Width * Map.CellSize - 1), Math.Clamp(y, 0, Map.Height * Map.CellSize - 1), Tick, Tick + time, hits));
        if (KeepEvents) Events.Add(new Event(EventKind.GiftWorks, i, (int)Gift.Wing, enemy, 0));
    }

    // ---- What is left of a lost one ----

    private void KeepParts(int i)
    {
        if (IsCopy(i) || NativeOf(i) != Player[i] || GiftOf(i, Gift.Parts) is not { } parts) return;
        Parts.Add((Player[i], _edge[Player[i]].Price[Type[i]] * parts.Percent / 100, X[i], Y[i]));
    }
}

public sealed partial class Match
{
    private void PayForParts()
    {
        if (World.Parts.Count == 0) return;
        foreach ((int player, int money, int x, int y) in World.Parts)
        {
            Players[player].Earn(money, World.Tick, Source.Salvage);
            Tell(EventKind.Salvaged, player, money, x, y);
        }
        World.Parts.Clear();
    }
}
