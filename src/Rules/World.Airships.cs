namespace TidebreakWars.Rules;

// An airship drops its bombs on what lies below it, so the usual way of thinking, to stand where the gun reaches and to
// step back from what hurts, leaves it hanging beside a base with nothing to do. It flies over one target after the other.
public sealed partial class World
{
    private const int Roams = 75_000, RoamsFar = 110_000; // how far from its post it goes by itself, in mm. Far: when it is aggressive

    /// <summary>Whether it hangs in the air and bombs what is below. Jets fly by rules of their own.</summary>
    private bool IsAirship(int i) => Kind[i] == Mover.Air && TypeOf(i) is { Jet: false, OneWay: false, Guns: [{ Flight: Flight.Bomb }, ..] };

    // ---- Room in the air ----

    private const int ShipOfTheAir = 5500, Layer = 8, Gap = 1500, Berth = 16_000; // mm of radius, m of height, and mm of air between two that hang and two that circle

    /// <summary>So large that two of them inside each other would be seen: airships, and what carries small ones.</summary>
    private static bool IsAirborneShip(UnitType type) => type is { Mover: Mover.Air, Jet: false, Radius: >= ShipOfTheAir };

    /// <summary>Whether two that fly would touch: what flies much lower or higher passes.</summary>
    private static bool SameHeight(UnitType one, UnitType other) => Math.Abs(one.Height - other.Height) < Layer;

    /// <summary>
    /// Two airships push each other along the line between their middles, by how deep the long hulls reach into each other. It is the same
    /// whether they fly or hang, so their speed never jumps; and hulls that lie across each other come apart too.
    /// </summary>
    private void DriftFrom(int i, int other, long dx, long dy, ref long pushX, ref long pushY)
    {
        (UnitType me, UnitType you) = (TypeOf(i), TypeOf(other));
        long least = long.MaxValue;
        foreach (int mine in me.Hull)
            foreach (int theirs in you.Hull)
            {
                long ox = dx + (FaceX[i] * mine - FaceX[other] * theirs) / 1000, oy = dy + (FaceY[i] * mine - FaceY[other] * theirs) / 1000;
                least = Math.Min(least, ox * ox + oy * oy);
            }
        long overlap = me.Radius + you.Radius + Gap - Numbers.Sqrt(least);
        if (overlap <= 0) return;
        Overlap += Math.Max(0, overlap - Gap);
        int far = Numbers.Sqrt(dx * dx + dy * dy);
        if (far == 0) (dx, far) = (i < other == !IsTurned(Math.Min(i, other)) ? -1 : 1, 1);
        (pushX, pushY) = (pushX + dx * overlap / 3 / far, pushY + dy * overlap / 3 / far);
    }

    /// <summary>
    /// How much one that circles drifts away from other large aircraft near it, in mm a tick. It grows softly from nothing, so nobody jumps:
    /// two on the same round draw apart until they are on two sides of it.
    /// </summary>
    private (int X, int Y) Berths(int i, int speed)
    {
        long driftX = 0, driftY = 0;
        for (int other = 0; other < Count; other++)
        {
            if (other == i || !Alive[other] || Kind[other] != Mover.Air || TypeOf(other) is var you && !(you.Circles > 0 || IsAirborneShip(you)) || !SameHeight(TypeOf(i), you) || Team[other] != Team[i] && !Shows(i, other)) continue;
            long dx = X[i] - X[other], dy = Y[i] - Y[other], room = TypeOf(i).Reach + you.Reach + Berth;
            if (Math.Abs(dx) >= room || Math.Abs(dy) >= room) continue;
            int far = Numbers.Sqrt(dx * dx + dy * dy);
            if (far >= room) continue;
            if (far < 1000) (dx, dy, far) = i < other == !IsTurned(Math.Min(i, other)) ? (FaceX[i], FaceY[i], 1000) : (-FaceX[i], -FaceY[i], 1000); // made at the same spot: one goes ahead
            long part = speed * 6L / 10 * Math.Min(room - far, Berth) / Berth;
            (driftX, driftY) = (driftX + dx * part / far, driftY + dy * part / far);
        }
        int all = Numbers.Sqrt(driftX * driftX + driftY * driftY), most = speed * 6 / 10;
        return all <= most ? ((int)driftX, (int)driftY) : ((int)(driftX * most / all), (int)(driftY * most / all));
    }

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
