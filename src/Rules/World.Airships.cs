namespace TidebreakWars.Rules;

// An airship drops its bombs on what lies below it, so the usual way of thinking, to stand where the gun reaches and to
// step back from what hurts, leaves it hanging beside a base with nothing to do. It flies over one target after the other.
public sealed partial class World
{
    private const int Roams = 75_000, RoamsFar = 110_000; // how far from its post it goes by itself, in mm. Far: when it is aggressive

    /// <summary>Whether it hangs in the air and bombs what is below. Jets fly by rules of their own.</summary>
    private bool IsAirship(int i) => Kind[i] == Mover.Air && TypeOf(i) is { Jet: false, OneWay: false, Guns: [{ Flight: Flight.Bomb }, ..] };

    /// <summary>Flies over the best target near its post, or near its way on an attack-move. False: there is nothing to bomb.</summary>
    private bool Bombard(int i)
    {
        if (Stances[i] is Stance.HoldGround or Stance.HoldFire) return false;
        int post = Order[i] != OrderKind.None ? PostOf(i) : _guard[i] >= 0 ? _guard[i] : CellOf(i);
        long roams = Stances[i] == Stance.Aggressive ? RoamsFar : Roams, most = 0;
        int best = -1;
        for (int enemy = 0; enemy < Count; enemy++)
        {
            if (!Alive[enemy] || Team[enemy] == Team[i] || !Shows(i, enemy) || Types.GunFor(Type[i], Body(enemy)) is not { } gun || !CanBeHitBy(enemy, gun)) continue;
            if (Beyond(post >= 0 ? post : CellOf(i), X[enemy], Y[enemy], roams)) continue;
            // What can hurt it goes first. Whoever drives will be gone when it gets there.
            long far = Numbers.Sqrt(DistanceBetween(i, enemy)), worth = Prize(i, enemy) * (ReachOf(enemy, i) > 0 ? 250 : 100) / (_moved[enemy] ? 3 : 1);
            worth = worth * 1000 / (15_000 + far);
            if (Aim[i] == enemy || _step[i] >= 0 && Near(enemy, _step[i], 3000)) worth = worth * 3 / 2;
            worth /= 1 + Busy(i, enemy);
            if (worth <= most) continue;
            (most, best) = (worth, enemy);
        }
        if (best < 0) return false;
        _lastSeen[i] = _fought[i] = Tick;
        int place = CellOf(best);
        if (_step[i] == place || _step[i] < 0 && Near(i, place, 3000)) return true;
        if (Order[i] == OrderKind.None && _guard[i] < 0) _guard[i] = CellOf(i);
        Step(i, place);
        return true;
    }

    // ---- When it falls ----

    private const int Ahead = 5000, FireEvery = Tide.TicksPerSecond / 2, FireLasts = 8 * Tide.TicksPerSecond; // mm a second that it drifts on while it falls
    private int _wreck = -1, _wreckFire = -1;

    /// <summary>How long an airship falls, in ticks: as long as the picture shows it, 9 m in the first second.</summary>
    public static int FallsFor(UnitType type) => Numbers.Sqrt(type.Height * 400L * 100 / 9) / 10;

    /// <summary>Whether what is left of it is so heavy that it hurts whoever is below: airships, and every large aircraft.</summary>
    public static bool FallsHard(UnitType type) => type is { Mover: Mover.Air, OneWay: false } && (type.Health >= 1200 || type is { Jet: false, Guns: [{ Flight: Flight.Bomb }, ..] });

    /// <summary>A lost airship comes down on what is below, whoever it belongs to, and burns there for a while. In the water nothing burns.</summary>
    private void Crash(int i)
    {
        if (_wreck < 0) (_wreck, _wreckFire) = (Array.FindIndex(Types.Weapons, w => w.Id == "airship-wreck"), Array.FindIndex(Types.Weapons, w => w.Id == "wreck-fire"));
        if (_wreck < 0) return;
        int falls = FallsFor(TypeOf(i)), way = Ahead * falls / Tide.TicksPerSecond;
        int x = Math.Clamp(X[i] + FaceX[i] * way / 1000, 0, Map.Width * Map.CellSize - 1), y = Math.Clamp(Y[i] + FaceY[i] * way / 1000, 0, Map.Height * Map.CellSize - 1);
        int hard = IsAirship(i) ? 100 : Math.Clamp(TypeOf(i).Health / 30, 40, 100);
        Add(_wreck, falls);
        if (Map.IsClosed(Mover.Land, Map.CellAt(x, y), Tick + falls)) return;
        for (int t = FireEvery; t <= FireLasts; t += FireEvery) Add(_wreckFire, falls + t);

        // Without a target a shot spares nobody.
        void Add(int gun, int after) => Shots.Add(new Shot(gun, IdOf(i), Team[i], hard, -1, -1, x, y, x, y, Tick + after, Tick + after, true));
    }

    /// <summary>How many other airships of its side are on their way to the same target: they spread over a base.</summary>
    private int Busy(int i, int enemy)
    {
        int busy = 0;
        for (int n = 0; n < Count; n++) if (n != i && Alive[n] && Team[n] == Team[i] && Kind[n] == Mover.Air && IsAirship(n) && (Aim[n] == enemy || _step[n] >= 0 && Near(enemy, _step[n], 3000))) busy++;
        return busy;
    }
}
