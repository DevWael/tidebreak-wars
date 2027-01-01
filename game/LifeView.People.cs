using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// People: they leave the house, do something, and come home again. When the war comes they run home and stay inside.
public sealed partial class LifeView
{
    private enum Doing : byte { Inside, GoesOut, There, GoesHome, RunsHome }

    private record struct PersonState(Doing Doing, float Far, float Timer, float Step, float Pace, float Heading, Vector2 Aside, float Waves, float Rests, float Owed = 0, bool Seen = false);
    private PersonState[] _people = [];
    /// <summary>How many are outside now, for tests.</summary>
    public int Outside { get; private set; }
    internal bool IsInside(int person) => _people[person].Doing == Doing.Inside;
    /// <summary>How many of them run.</summary>
    public int Running { get; private set; }

    /// <summary>People are a little larger than life, as the soldiers are, or nobody would find them from above.</summary>
    private const float Tall = 1.3f;

    private void BeginPeople() => _people = new PersonState[_plan!.People.Count];

    private void PlacePeople()
    {
        for (int n = 0; n < _people.Length; n++)
        {
            LifePlan.Person who = _plan!.People[n];
            float luck = who.Luck * 7.31f % 1, along = who.Luck * 3.77f % 1;
            _people[n] = IsDark(who.Village) || !WantsOut(who) || luck < 0.22f ? new PersonState(Doing.Inside, 0, 5 + 50 * along, 0, 0, 0, default, 0, 0)
                : luck < 0.40f ? new PersonState(Doing.GoesOut, along * who.Way.Length, 0, luck * 40, 0, 0, default, 0, 0)
                : luck < 0.82f ? new PersonState(Doing.There, who.Way.Length, 10 + 50 * along, luck * 40, 0, 0, default, 0, 0)
                : new PersonState(Doing.GoesHome, along * who.Way.Length, 0, luck * 40, 0, 0, default, 0, 0);
        }
    }

    /// <summary>At night most sleep, in bad weather everybody stays in, and the sand is only for who is back before the sea.</summary>
    private bool WantsOut(in LifePlan.Person who)
    {
        if (who.Task == LifeTask.Fire) return !_moment.Wet && _moment.Dark > 0.25f && IsWhole(who.Way);
        if (who.Task == LifeTask.Kite && !IsTime(who.Luck, 640, 0.4f) || who.Task == LifeTask.Paint && (_moment.Dark > 0.3f || !IsTime(who.Luck, 900, 0.5f))) return false;
        if (_moment.Wet || who.Luck < _moment.Dark * 0.8f || _moment.Dark > 0.3f && who.Kind == LifeKind.Child) return false;
        if (!IsWhole(who.Way) || who.Task == LifeTask.Sweep && !Sweeps(who) || who.Task == LifeTask.Market && !Shops(who)) return false;
        return who.Task != LifeTask.Pick || SandFor(who.Way, 25);
    }

    /// <summary>Whether the sand under a way stays dry for so many seconds and the way back.</summary>
    private bool SandFor(LifeWay way, float seconds)
    {
        int later = (int)((seconds + way.Length / 1.5f) * Tide.TicksPerSecond);
        float dry = way.Lowest * 1000 - 120;
        return _moment.Level * 1000 < dry && _battle.Tides.Level(_tick + later) < dry && _battle.Tides.Level(_tick + later / 2) < dry;
    }

    private float WorkTime(LifeTask task) => task switch { LifeTask.Farm => Any(40, 90), LifeTask.Fish => Any(30, 80), LifeTask.Pick => Any(60, 140), LifeTask.Play => Any(20, 60), LifeTask.Wash => Any(14, 26), LifeTask.Road => Any(3, 9), LifeTask.Kite => Any(80, 150), LifeTask.Paint => Any(150, 280), LifeTask.Fire => Any(120, 260), LifeTask.Sweep => Any(35, 60), _ => Any(12, 40) };

    private void ShowPeople(float delta, float share)
    {
        (Outside, Running) = (0, 0);
        for (int n = 0; n < _people.Length; n++)
        {
            LifePlan.Person who = _plan!.People[n];
            if (who.Luck * 11.7f % 1 > share) continue;
            ref PersonState he = ref _people[n];
            he.Owed += delta;
            if (Waits(n, he.Seen, delta))
            {
                if (he.Doing == Doing.Inside) continue;
                Outside++;
                if (he.Doing == Doing.RunsHome) Running++;
                if (who.Task == LifeTask.Fire && he.Doing == Doing.There && FireOf(who.Village) is >= 0 and var burns) _atFire[burns]++;
                continue;
            }
            float passed = he.Owed;
            (he.Owed, he.Seen) = (0, false);
            bool afraid = IsDark(who.Village) || he.Doing != Doing.Inside && _fear.Quiet(who.Way.At(he.Far, out _), _time) < 3;
            Live(ref he, who, afraid, passed);
            if (he.Doing == Doing.Inside) continue;
            Outside++;
            if (he.Doing == Doing.RunsHome) Running++;
            if (who.Task == LifeTask.Fire && he.Doing == Doing.There && FireOf(who.Village) is >= 0 and var fire) _atFire[fire]++;
            Vector3 place = who.Way.At(he.Far, out float heading);
            if (!_crowd.Sees(place, 6)) continue;
            he.Seen = true;
            Draw(ref he, who, n, place, heading, passed);
        }
    }

    private int FireOf(int village)
    {
        for (int n = 0; n < _plan!.Fires.Count; n++) if (_plan.Fires[n].Village == village) return n;
        return -1;
    }

    private void Live(ref PersonState he, in LifePlan.Person who, bool afraid, float delta)
    {
        if (he.Doing == Doing.Inside)
        {
            // Not towards the war either, when only the far end of his way is near it.
            if (afraid || _fear.Quiet(who.Way.Start, _time) < Calm || _fear.Quiet(who.Way.End, _time) < Calm) { he.Timer = Any(3, 55); return; } // when it is over, one after the other
            if ((he.Timer -= delta) > 0) return;
            if (!WantsOut(who) || HasFallen(_plan!.Homes[who.Home].House)) { he.Timer = Any(8, 30); return; }
            he = he with { Doing = Doing.GoesOut, Far = 0, Rests = _fear.Quiet(who.Way.Start, _time) < Calm + 90 ? Any(3, 7) : 0 }; // the first look goes around
            return;
        }
        if (!IsWhole(who.Way)) { he = he with { Doing = Doing.Inside, Far = 0, Timer = 20 }; return; } // the bridge fell long after he had run
        if (afraid && he.Doing != Doing.RunsHome) (he.Doing, he.Waves) = (Doing.RunsHome, 0);
        else if (he.Doing is Doing.GoesOut or Doing.There && (_moment.Wet || who.Task == LifeTask.Pick && !SandFor(who.Way, 0))) he.Doing = Doing.GoesHome;
        if (he.Waves > 0 && he.Doing != Doing.RunsHome) { he.Waves -= delta; he.Pace = 0; return; }
        float usual = who.Kind == LifeKind.Child ? 1.9f : 1.25f + 0.35f * who.Luck, wanted = he.Doing switch { Doing.RunsHome => who.Kind == LifeKind.Child ? 4.4f : 4.0f + who.Luck, Doing.There => 0, _ => _moment.Wet ? 2.4f : usual };
        if (he.Rests > 0 && he.Far > 3 && he.Doing == Doing.GoesOut) { he.Rests -= delta; wanted = 0; }
        he.Pace = Mathf.MoveToward(he.Pace, wanted, delta * 5);
        he.Far += he.Pace * delta * (he.Doing == Doing.GoesOut ? 1 : -1) * (he.Doing == Doing.There ? 0 : 1);
        he.Step += he.Pace * delta * (he.Pace > 2.6f ? 2.5f : 3.9f) * 1.75f / (1.75f * who.Size);
        if (he.Doing == Doing.GoesOut && he.Far >= who.Way.Length) (he.Doing, he.Far, he.Timer) = (Doing.There, who.Way.Length, WorkTime(who.Task));
        else if (he.Doing == Doing.There && (he.Timer -= delta) < 0) he.Doing = Doing.GoesHome;
        else if (he.Far <= 0 && he.Doing is Doing.GoesHome or Doing.RunsHome && he.Far <= 0) he = he with { Doing = Doing.Inside, Far = 0, Timer = Any(10, 45) };
    }

    private void Draw(ref PersonState he, in LifePlan.Person who, int number, Vector3 place, float heading, float delta)
    {
        if (he.Doing is Doing.GoesHome or Doing.RunsHome) heading += Mathf.Pi;
        float bend = 0, lift = 0, work = 0, phase = he.Step, stride = Mathf.Clamp(he.Pace * 0.36f, 0, 0.95f), clock = _time + who.Luck * 50;
        LifeKind kind = who.Kind;
        if (he.Doing == Doing.There)
        {
            switch (who.Task)
            {
                case LifeTask.Farm:
                    (bend, lift, work, phase) = (0.30f + 0.16f * Mathf.Sin(clock * 3.0f), 0.65f, 1.0f, clock * 3.0f + 1.6f);
                    place += new Vector3(Mathf.Sin(clock * 0.05f), 0, Mathf.Cos(clock * 0.043f)) * 1.8f; // along the row, slowly
                    heading = clock * 0.05f;
                    break;
                case LifeTask.Fish: (lift, work, phase) = (0.75f + 0.1f * Mathf.Sin(clock * 0.5f), Mathf.Sin(clock * 0.23f) > 0.75f ? 0.9f : 0.02f, clock * 2.2f); break;
                case LifeTask.Pick: (bend, lift, work, phase) = (0.95f, 0.35f, 0.35f, clock * 2.6f); place += new Vector3(Mathf.Sin(clock * 0.11f), 0, Mathf.Cos(clock * 0.09f)) * 4; heading = clock * 0.35f; break;
                case LifeTask.Sweep: Sweep(ref he, ref place, ref heading, ref bend, ref lift, ref work, ref phase, clock); break;
                case LifeTask.Wash: (lift, work, phase) = (1.7f, 0.5f, clock * 1.4f); break;
                case LifeTask.Play:
                {
                    // Around and around, and the dog behind.
                    float round = clock * 0.75f;
                    place += new Vector3(Mathf.Cos(round), 0, Mathf.Sin(round)) * 3.2f;
                    (heading, stride, phase, lift, work) = (-round, 0.8f, clock * 8.5f, Mathf.Sin(clock * 0.7f) > 0.4f ? 2.3f : 0, 0);
                    if (number % 2 == 0)
                    {
                        Vector3 dog = place - new Vector3(Mathf.Cos(round), 0, Mathf.Sin(round)) * 3.2f + new Vector3(Mathf.Cos(round - 0.75f), 0, Mathf.Sin(round - 0.75f)) * 3.3f;
                        _crowd.Put(LifeKind.Dog, new Transform3D(Turned(-round + 0.75f), dog with { Y = _land.HeightAt(dog.X, dog.Z) + 0.12f * Math.Abs(Mathf.Sin(clock * 5)) }), _hide[number * 3 % 5], 0, clock * 10, 0.7f, -0.2f, 0.1f);
                    }
                    break;
                }
                case LifeTask.Kite or LifeTask.Paint or LifeTask.Fire: Accompany(who, ref place, ref heading, ref lift, ref work, ref phase, ref stride, clock); break;
                default:
                    // Two who meet look at each other and talk with their hands.
                    heading = who.Luck * Mathf.Tau + 0.5f * Mathf.Sin(clock * 0.21f);
                    if (Mathf.Sin(clock * 0.61f) > 0.3f) (lift, work, phase) = (0.5f, 0.45f, clock * 3.4f);
                    break;
            }
            if (who.Task is not (LifeTask.Play or LifeTask.Kite or LifeTask.Fire)) stride = 0;
        }
        else if (he.Doing == Doing.GoesHome && who.Task is LifeTask.Fish or LifeTask.Pick && kind is LifeKind.Fisher && he.Doing == Doing.GoesHome) lift = 1.15f; // with the catch in the arms
        Meet(ref he, who, number, ref place, ref heading, ref lift, ref work, ref phase, delta);
        he.Heading = Mathf.LerpAngle(he.Heading, heading, 1 - Mathf.Exp(-7 * delta));
        if (delta == 0 && he.Heading == 0) he.Heading = heading;
        place.X += he.Aside.X;
        place.Z += he.Aside.Y;
        if (_map.BridgeAt(CellAt(place)) < 0) place.Y = _land.HeightAt(place.X, place.Z);
        if (he.Pace > 2.6f) bend = 0.16f;
        _crowd.Put(kind, new Transform3D(Turned(he.Heading, who.Size * Tall), place), who.Dye, bend, phase, stride, lift, work);
        if (who.With is { } friend)
        {
            // Beside him, and while they talk face to face.
            bool talks = he.Doing == Doing.There;
            Vector3 beside = place + new Vector3(Mathf.Cos(he.Heading), 0, -Mathf.Sin(he.Heading)) * (talks ? 0.5f : 1.15f) + new Vector3(Mathf.Sin(he.Heading), 0, Mathf.Cos(he.Heading)) * (talks ? 1.25f : 0);
            if (_map.BridgeAt(CellAt(beside)) < 0) beside.Y = _land.HeightAt(beside.X, beside.Z);
            bool speaks = talks && Mathf.Sin(clock * 0.61f) < -0.2f;
            _crowd.Put(friend, new Transform3D(Turned(talks ? he.Heading + Mathf.Pi + 0.3f : he.Heading, Tall), beside), _plan!.Style.Cloth[(number * 5 + 2) % _plan.Style.Cloth.Length], 0, speaks ? clock * 3.1f : phase * (friend == LifeKind.Child ? 1.3f : 1) + 1, stride, speaks ? 0.5f : he.Waves > 0 ? lift : 0, speaks ? 0.4f : he.Waves > 0 ? work : 0);
        }
        if (_moment.Dark > 0.3f && he.Doing != Doing.RunsHome) Glow(place + Vector3.Up, 3.4f, Lantern * 0.5f);
    }

    private static readonly Color Lantern = new(1f, 0.62f, 0.28f);

    /// <summary>He steps aside for what drives, and waves to his friends when they come by.</summary>
    private void Meet(ref PersonState he, in LifePlan.Person who, int number, ref Vector3 place, ref float heading, ref float lift, ref float work, ref float phase, float delta)
    {
        Vector2 at = new(place.X, place.Z), away = default;
        List<(int Unit, float Reach)> around = _near.Around(place, 26);
        foreach ((int unit, float reach) in around)
        {
            Vector3 there = _moment.Now.Place[unit];
            Vector2 gap = at - new Vector2(there.X, there.Z);
            float far = gap.Length();
            if (far < reach + 1.4f) away += gap / Math.Max(0.1f, far) * (reach + 1.4f - far);
            if (he.Waves > 0 || far > 26 || far < 5 || he.Doing == Doing.RunsHome || _moment.Now.Kind[unit] == Mover.Fixed || !_moment.Now.Moving[unit] || _moment.Now.Team[unit] != _moment.Now.Eyes || he.Waves > -30 && he.Waves < 0) continue;
            if (Mathf.Abs(Mathf.Sin(number * 12.9f + (int)(_time / 9))) < 0.55f) continue;
            (he.Waves, he.Timer) = (Any(2.5f, 4.5f), he.Timer + 4);
        }
        he.Aside = he.Aside.Lerp(away, 1 - Mathf.Exp(-5 * delta));
        if (he.Waves > 0)
        {
            int nearest = -1;
            float best = 60;
            foreach ((int unit, _) in around) if (_moment.Now.Kind[unit] != Mover.Fixed && _moment.Now.Place[unit].DistanceTo(place) is var far && far < best) (best, nearest) = (far, unit);
            if (nearest >= 0) heading = Mathf.Atan2(_moment.Now.Place[nearest].X - place.X, _moment.Now.Place[nearest].Z - place.Z);
            (lift, work, phase) = (2.3f, 0.6f, _time * 9 + number);
        }
        else if (he.Waves <= 0 && he.Waves > -31) he.Waves -= delta; // not again at once
        if (he.Waves is > -0.001f and <= 0) he.Waves = 0;
    }

    private bool HasFallen(int house) => house >= 0 && house < _moment.Now.Houses.Length && _moment.Now.Houses[house].Ruin;
    private int CellAt(Vector3 place) => _map.CellAt((int)(Math.Clamp(place.X, 0, _land.MapWide - 1) * 1000), (int)(Math.Clamp(place.Z, 0, _land.MapHigh - 1) * 1000));
}
