using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Boats go out when the sea carries them and are back before it leaves. Cars and carts go from village to village, and turn around when there is war ahead.
public sealed partial class LifeView
{
    // ---- Boats ----

    private record struct BoatState(float Far, float Pace, bool Out, float Wake, float Turned, Vector2 Aside, float Owed = 0, bool Seen = false);
    private BoatState[] _boats = [];
    private readonly Dictionary<int, MeshInstance3D> _hulls = []; // the boats with a model of the map
    /// <summary>How many boats are away from their mooring.</summary>
    public int AtSea { get; private set; }
    /// <summary>For tests: boats that lie where they cannot.</summary>
    internal int BoatsWrong { get; private set; }

    private void BeginBoats()
    {
        _boats = new BoatState[_plan!.Boats.Count];
        for (int n = 0; n < _boats.Length; n++)
        {
            if (_plan.Boats[n].Model is not { } model) continue;
            (Mesh shape, Material paint) = Hull(model);
            AddChild(_hulls[n] = new MeshInstance3D { Mesh = shape, MaterialOverride = paint });
        }
    }

    private static (Mesh Shape, Material Paint) Hull(string model) => (UnitModels.LoadLevels($"res://assets/scenery/{model}.glb")[1], Scenery.Paint(model));

    private void PlaceBoats()
    {
        for (int n = 0; n < _boats.Length; n++)
        {
            LifePlan.Boat boat = _plan!.Boats[n];
            bool away = IsAway(boat);
            // Who has just left or is on the way back is somewhere between.
            float far = !away ? 0 : _battle.Tides.Still ? boat.Way.Length : Math.Min(boat.Way.Length, 2 + SinceAfloat(boat) * Cruise(boat));
            _boats[n] = new BoatState(far, 0, away, 0, away ? 0 : 1, default);
        }
    }

    private static float Cruise(in LifePlan.Boat boat) => boat.Kind == LifeKind.Longboat ? 5 : boat.Kind == LifeKind.WeddingBoat ? 2.3f : boat.Kind is LifeKind.Sailboat ? 3.6f : 4.2f;

    /// <summary>The water that it needs on its way, in m.</summary>
    private static float Needs(in LifePlan.Boat boat)
    {
        float over = Math.Max(boat.Bed, boat.Way.Highest) + 0.35f, needs = over + 0.5f * Math.Max(0.1f, boat.Draft);
        return over < Landscape.FloodLine - 0.2f ? Math.Min(needs, Landscape.FloodLine - 0.15f) : needs; // a large one that lies high goes with the top of the Flood
    }

    /// <summary>Seconds since the rising sea was high enough.</summary>
    private float SinceAfloat(in LifePlan.Boat boat)
    {
        int at = _battle.Tides.At(_tick), lifts = Tide.RisingAt + (int)(Math.Clamp(Needs(boat) / Landscape.FloodLine, 0, 1) * (Tide.FloodAt - Tide.RisingAt));
        return Math.Max(0, at - lifts) * _battle.Tides.Slower / (float)Tide.TicksPerSecond - 20 * boat.Luck;
    }

    /// <summary>It is time to be at sea: the water carries it now, and still will on the way back.</summary>
    private bool IsAway(in LifePlan.Boat boat)
    {
        if (boat.Way.Length < 5 || _moment.Wet) return false;
        float needs = Needs(boat);
        if (boat.Kind == LifeKind.WeddingBoat && !IsTime(boat.Luck, 700, 0.45f)) return false; // not every day
        if (_moment.Level < needs) return false;
        if (_battle.Tides.Still) return (_time / 150 + boat.Luck) % 1 > 0.4f;
        if (needs < 0.1f) return boat.Kind == LifeKind.WeddingBoat || (_time / 210 + boat.Luck) % 1 > 0.35f; // from deep water one can always go
        int later = (int)((boat.Way.Length / Cruise(boat) * 1.15f + 12) * Tide.TicksPerSecond);
        return _battle.Tides.Level(_tick + later) / 1000f > needs && SinceAfloat(boat) > 0;
    }

    private void ShowBoats(float picture, float share)
    {
        AtSea = BoatsWrong = 0;
        for (int n = 0; n < _boats.Length; n++)
        {
            LifePlan.Boat boat = _plan!.Boats[n];
            bool own = _hulls.TryGetValue(n, out MeshInstance3D? hull);
            if (!own && boat.Luck * 5.3f % 1 > share) continue;
            ref BoatState it = ref _boats[n];
            it.Owed += picture;
            if (!own && Waits(n, it.Seen, picture)) { if (it.Far > 1.5f) AtSea++; continue; }
            float delta = it.Owed;
            (it.Owed, it.Seen) = (0, false);
            float needs = Needs(boat), length = boat.Way.Length, cruise = Cruise(boat);
            Vector3 place = boat.Way.At(it.Far, out float heading);
            bool scared = IsDark(boat.Village) || _fear.Quiet(place, _time) < 25, carries = _moment.Level > needs - 0.2f;
            it.Out = IsAway(boat);
            if (scared && length > 5)
            {
                // Away from the war: out to sea when it is at home, and home when it is out there.
                bool home = _fear.Quiet(boat.Way.Start, _time) < Calm, sea = _fear.Quiet(boat.Way.End, _time) < Calm;
                it.Out = home && !sea ? it.Far > 3 || carries && _moment.Level > needs : sea && !home ? false : it.Far > length / 2;
                cruise *= 1.7f;
            }
            float left = it.Out ? length - it.Far : it.Far, wanted = length < 5 || !carries && it.Far < 3 ? 0 : Math.Min(cruise, 0.25f + left * 0.35f);
            if (left < 0.05f) wanted = 0;
            // It never drives onto dry ground: when the way back has fallen dry it waits for the water.
            Vector3 bow = boat.Way.At(it.Far + (it.Out ? 5 : -5), out _);
            if (it.Far > 3 && _land.HeightAt(bow.X, bow.Z) > _moment.Level - 0.3f - 0.1f * boat.Draft) (wanted, it.Pace) = (0, it.Pace * 0.5f);
            // It turns in a wide curve, slowly.
            float aim = it.Out ? 0 : 1;
            if (it.Far > 1.5f) { if (Math.Abs(it.Turned - aim) > 0.1f) wanted *= 0.35f; it.Turned = Mathf.MoveToward(it.Turned, aim, delta * 0.13f); }
            else it.Turned = aim;
            it.Pace = Mathf.MoveToward(it.Pace, wanted * (it.Out ? 1 : -1), delta * 0.9f);
            it.Far = Math.Clamp(it.Far + it.Pace * delta, 0, length);
            bool away = it.Far > 1.5f, manned = away || it.Out && carries;
            if (away) AtSea++;
            if (away && _land.HeightAt(boat.Way.At(it.Far, out _).X, boat.Way.At(it.Far, out _).Z) > _moment.Level + 0.3f) BoatsWrong++;
            place = boat.Way.At(it.Far, out heading);
            float shown = Mathf.SmoothStep(0, 12, it.Far), clock = _time + boat.Luck * 90;
            heading = Mathf.LerpAngle(boat.Turn, heading + Mathf.Pi * Mathf.SmoothStep(0, 1, it.Turned), shown);
            float resting = Mathf.SmoothStep(16, 0, length - it.Far) * (away ? 1 : 0); // over the fish it drifts
            place += new Vector3(Mathf.Sin(clock * 0.05f), 0, Mathf.Cos(clock * 0.062f)) * 5 * resting;
            heading += 0.5f * Mathf.Sin(clock * 0.04f) * resting;
            it.Aside = away ? it.Aside.Lerp(ClearOf(place), 1 - Mathf.Exp(-0.8f * delta)) : default;
            place += new Vector3(it.Aside.X, 0, it.Aside.Y);
            if (!own && !_crowd.Sees(place, 9)) continue;
            it.Seen = true;
            float bed = away ? _land.HeightAt(place.X, place.Z) : boat.Bed, level = _moment.Level;
            float draft = own ? boat.Draft : 0, lies = own ? boat.Draft > 0 ? -0.1f : 0.4f : LifeModels.KeelOf(boat.Empty);
            bool floats = level - draft > bed + (own ? 0 : 0.35f * boat.Draft + 0.1f);
            float y = Math.Max(level - draft + (own ? 0.1f : LifeModels.RideOf(boat.Kind)) + 0.05f * Mathf.Sin(clock * 0.9f), bed + lies);
            Basis turn = new(Vector3.Up, heading);
            if (floats) turn *= Basis.FromEuler(new Vector3(0.02f * Mathf.Sin(clock * 0.72f) - 0.012f * Math.Abs(it.Pace), 0, 0.05f * Mathf.Sin(clock * 0.9f)));
            else if (!own)
            {
                Vector3 up = _land.NormalAt(place.X, place.Z, 2);
                turn = new Basis(Vector3.Up.Cross(up).Length() > 0.001f ? Vector3.Up.Cross(up).Normalized() : Vector3.Right, Vector3.Up.AngleTo(up)) * turn * new Basis(Vector3.Back, boat.Luck > 0.5f ? 0.17f : -0.17f); // on its side in the sand
            }
            place.Y = y;
            if (own) hull!.Transform = new Transform3D(turn.Scaled(Vector3.One * boat.Size), place);
            else _crowd.Put(manned ? boat.Kind : boat.Empty, new Transform3D(turn.Scaled(Vector3.One * boat.Size), place), boat.Dye, 0, clock * 6, _moment.Dark > 0.1f && manned && !scared ? 1 : 0, 0, 0);
            if (_moment.Dark > 0.15f && !scared && (manned || own)) Glow(place, manned ? 11 : 5, Lantern * (manned ? 0.55f : 0.25f));
            it.Wake -= delta * Math.Abs(it.Pace);
            if (floats && IsSeen(place) && it.Wake < 0 && Math.Abs(it.Pace) > 1.2f)
            {
                it.Wake = 2.2f;
                float astern = LifeModels.SizeOf(boat.Kind) * 0.42f;
                _battle.Trails.Stain(place - new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * astern, 1.7f, true, 120);
            }
        }
    }

    /// <summary>How far a boat makes room for the ships around it. Never up onto the land.</summary>
    private Vector2 ClearOf(Vector3 place)
    {
        Vector2 away = default;
        foreach ((int unit, float wide) in _near.Around(place, 24))
        {
            Vector2 gap = new(place.X - _moment.Now.Place[unit].X, place.Z - _moment.Now.Place[unit].Z);
            float far = gap.Length(), room = wide * 1.6f + 9;
            if (far < room) away += gap / Math.Max(0.5f, far) * (room - far);
        }
        away = away.LimitLength(16);
        return _land.HeightAt(place.X + away.X, place.Z + away.Y) < _moment.Level - 0.7f ? away : default;
    }

    // ---- Cars ----

    private record struct TripState(float Far, bool Back, float Pace, float Timer, float Roll, float Turned, float Stuck, float Gone);
    private TripState[] _trips = [];
    public int Driving { get; private set; }
    /// <summary>For tests: cars in view that stand in the sea.</summary>
    internal int CarsWet { get; private set; }

    private bool IsWet(Vector3 place) => _map.BridgeAt(CellAt(place)) < 0 && _land.HeightAt(place.X, place.Z) < _moment.Level + 0.1f;

    private void BeginTrips() => _trips = new TripState[_plan!.Trips.Count];

    private void PlaceTrips()
    {
        for (int n = 0; n < _trips.Length; n++)
        {
            LifePlan.Trip trip = _plan!.Trips[n];
            float luck = trip.Luck * 5.17f % 1;
            bool rests = !trip.Farm && (luck < 0.45f || !MayDrive(trip));
            _trips[n] = new TripState(rests ? (luck < 0.2f ? trip.Way.Length : 0) : luck * trip.Way.Length, luck < 0.2f || luck > 0.7f, 0, rests ? 60 * trip.Luck : 0, 0, luck < 0.2f || luck > 0.7f ? 1 : 0, 0, 0);
        }
    }

    /// <summary>The road is dry and whole all the way. At night and in bad weather few go.</summary>
    private bool MayDrive(in LifePlan.Trip trip)
    {
        if (_moment.Wet && trip.Speed < 5 || trip.Luck < _moment.Dark * 0.6f) return false;
        if (!IsWhole(trip.Way)) return false;
        int later = (int)(trip.Way.Length / trip.Speed * Tide.TicksPerSecond);
        float dry = trip.Way.Lowest * 1000 - 150;
        return _moment.Level * 1000 < dry && _battle.Tides.Level(_tick + later) < dry && _battle.Tides.Level(_tick + later / 2) < dry;
    }

    private void ShowTrips(float delta, float share)
    {
        Driving = CarsWet = 0;
        for (int n = 0; n < _trips.Length; n++)
        {
            LifePlan.Trip trip = _plan!.Trips[n];
            if (trip.Luck * 9.1f % 1 > share) continue;
            ref TripState it = ref _trips[n];
            float length = trip.Way.Length;
            Vector3 place = trip.Way.At(it.Far, out float heading);
            float ahead = it.Back ? -1 : 1;
            bool cut = !IsWhole(trip.Way), parked = !trip.Farm && it.Timer > 0 || cut, hot = _fear.Quiet(place, _time) < Calm * 0.5f;
            if (trip.Farm)
            {
                // Up and down the field, home with the dark, and it stands where it is when there is war.
                bool works = !hot && !IsDark(trip.Village) && !_moment.Wet && _moment.Dark < 0.4f;
                it.Pace = Mathf.MoveToward(it.Pace, works ? trip.Speed : 0, delta * 2);
                it.Far += it.Pace * delta * ahead;
                if (it.Far >= length) it.Back = true;
                if (it.Far <= 0) it.Back = false;
            }
            else if (parked)
            {
                it.Pace = 0;
                if (!hot && !IsDark(it.Far < 1 ? trip.Village : trip.Other)) it.Timer -= delta;
                if (it.Timer <= 0 && !MayDrive(trip)) it.Timer = Any(6, 20);
            }
            else
            {
                Driving++;
                Vector3 next = trip.Way.At(it.Far + ahead * 45, out _), rear = trip.Way.At(it.Far - ahead * 45, out _);
                bool danger = _fear.Quiet(next, _time) < Calm * 0.7f && _fear.Quiet(rear, _time) > Calm * 0.7f;
                if (danger && it.Turned == (it.Back ? 1 : 0)) (it.Back, ahead) = (!it.Back, -ahead);
                float wanted = trip.Speed * (hot || danger ? 1.5f : 1), left = it.Back ? it.Far : length - it.Far;
                // In the middle of a fight, with no quiet end of the road: it stands until it is over. What moves there has to be a unit.
                if (hot && _fear.Quiet(next, _time) < Calm * 0.7f && _fear.Quiet(rear, _time) < Calm * 0.7f) wanted = 0;
                bool turning = Math.Abs(it.Turned - (it.Back ? 1 : 0)) > 0.02f;
                if (turning && wanted > 0) wanted = 1.6f;
                wanted = Math.Min(wanted, 0.6f + left * 0.45f);
                if (Blocks(place, heading + (it.Back ? Mathf.Pi : 0), 3 + it.Pace * 1.1f)) { wanted = 0; it.Stuck += delta; if (it.Stuck > 5) (it.Back, it.Stuck) = (!it.Back, 0); } else it.Stuck = 0;
                it.Pace = Mathf.MoveToward(it.Pace, wanted, delta * (wanted < it.Pace ? 7 : 2.4f));
                it.Far = Math.Clamp(it.Far + it.Pace * delta * ahead, 0, length);
                if (left < 0.3f) (it.Back, it.Timer) = (!it.Back, Any(20, 75));
            }
            it.Turned = Mathf.MoveToward(it.Turned, it.Back ? 1 : 0, delta * (parked ? 0 : 0.75f));
            place = trip.Way.At(it.Far, out heading);
            if (!_crowd.Sees(place, 7) || cut && _map.BridgeAt(CellAt(place)) >= 0) continue; // when a bridge has fallen everybody waits where he is
            // They keep to the right, and stand at the side of the road.
            float side = trip.Farm ? 0 : 1.3f + 1.3f * Mathf.SmoothStep(9, 1, Math.Min(it.Far, length - it.Far));
            heading = Smooth(trip.Way, it.Far, heading) + it.Turned * Mathf.Pi;
            var right = new Vector3(-Mathf.Cos(heading), 0, Mathf.Sin(heading));
            // At the edge of the sea it stays in the middle of the road, or goes over to the dry side.
            if (IsWet(place + right * (side + 1))) side = !IsWet(place - right * (side + 1)) && it.Pace < 1 ? -side : 0;
            place += right * side;
            if (IsWet(place)) CarsWet++;
            if (_map.BridgeAt(CellAt(place)) < 0) place.Y = _land.HeightAt(place.X, place.Z);
            float wheel = LifeModels.WheelOf(trip.Kind);
            it.Roll = (it.Roll + it.Pace * delta / Math.Max(0.1f, wheel)) % Mathf.Tau;
            float lamp = _moment.Dark > 0.1f && !hot && (!parked || trip.Luck > 0.8f) ? 1 : 0;
            Basis turn = _map.BridgeAt(CellAt(place)) < 0 ? OnSlope(place, heading, 1.6f) : new Basis(Vector3.Up, heading);
            // Where an army stands in war there is no car among its tanks: it has gone to the side before.
            it.Gone = Mathf.MoveToward(it.Gone, hot && IsNear(place, it.Gone > 0 ? 16 : 11) ? 1 : 0, delta * 1.5f);
            if (it.Gone >= 1) continue;
            _crowd.Put(trip.Kind, new Transform3D(turn.Scaled(Vector3.One * 1.15f * (1 - it.Gone)), place), trip.Dye, 0, it.Roll, trip.Kind == LifeKind.Bicycle ? Math.Min(0.35f, it.Pace) : lamp, 0, 0);
            if (trip.Puller is { } puller)
            {
                Vector3 before = place + turn.Z * LifeModels.PullOf(trip.Kind) * 1.15f * _crowd.Grown;
                before.Y = Math.Max(before.Y, _land.HeightAt(before.X, before.Z));
                float stride = Mathf.Clamp(it.Pace * 0.25f, 0, 0.5f);
                _crowd.Put(puller, new Transform3D(turn.Scaled(Vector3.One * 1.15f), before), Colors.White, 0, it.Roll * 1.4f, stride, 0.05f, 0.04f);
            }
            if (lamp > 0 && !parked && trip.Kind is not (LifeKind.Cart or LifeKind.Bicycle)) Cone(place + turn.Z * 1.5f, heading, 22, 9, new Color(1f, 0.88f, 0.66f) * 0.75f);
            if (it.Pace > 3 && !_moment.Wet && _moment.Zoom < 150 && _land.Air.Snow <= 0 && Random.Shared.NextSingle() < delta * 2.2f && IsSeen(place)) _effects.Whirl(place - turn.Z * 2 + Vector3.Up * 0.2f);
        }
    }

    /// <summary>The direction of a way as a car takes it: over its own length and not at once.</summary>
    private static float Smooth(LifeWay way, float far, float heading)
    {
        Vector3 a = way.At(far - 2.5f, out _), b = way.At(far + 2.5f, out _);
        return a.DistanceSquaredTo(b) > 0.2f ? Mathf.Atan2(b.X - a.X, b.Z - a.Z) : heading;
    }

    /// <summary>Whether something of the armies stands in the way.</summary>
    private bool Blocks(Vector3 place, float heading, float reach)
    {
        Vector3 at = place + new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * reach;
        foreach ((int unit, float wide) in _near.Around(at, 9)) if (new Vector2(_moment.Now.Place[unit].X - at.X, _moment.Now.Place[unit].Z - at.Z).Length() < wide + 2.5f) return true;
        return false;
    }
}
