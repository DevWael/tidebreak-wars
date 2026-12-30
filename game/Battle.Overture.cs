using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The first ten seconds: the camera comes in over the sea while the command vehicle drives up and unfolds, the flag goes up, and the first
// soldiers salute it. The match waits before its first tick, for everybody, so nobody loses a second; and all of it is only drawn: the rules
// have the base there from the beginning. The way of the camera: Overture.cs. Why it is like this: docs/first-last.md.
public partial class Battle
{
    /// <summary>What is on the way to its place, and the way it takes: a point for every metre.</summary>
    private sealed record Arrival(int Slot, Vector3[] Way, float Late, float Heading);

    private Overture? _overture;
    private double _opened, _tracked;
    private float _began;                          // the time of the land runs on while the match waits
    private List<Arrival> _arrivals = [];
    private Arrival? _carrier;                     // the command vehicle, before it is a building
    private int _mainAt = -1, _towerAt = -1;       // the slots of the main building and of the first tower
    private const int Parade = UnitModels.Parade;  // the first slot for soldiers who are not in the match
    private const int Honour = 10;                 // of them
    private double _crewLeaves = double.MaxValue;  // when they go inside, by the clock of the battle

    /// <summary>The camera flies in, and the match has not begun.</summary>
    public bool Opening => _overture != null;
    /// <summary>Seconds since it began, and all about its way.</summary>
    internal double Opened => _opened;
    internal Overture? Flown => _overture;
    /// <summary>The flight is over, or somebody has ended it. Tells whether it was seen to its end.</summary>
    public event Action<bool>? Landed;

    /// <summary>Finds the way at once, for pictures and tests.</summary>
    internal bool PrepareOverture(bool brief)
    {
        _life?.Settle();
        return PlanOverture(brief).GetAwaiter().GetResult();
    }

    private readonly TaskCompletionSource _hurries = new(TaskCreationOptions.RunContinuationsAsynchronously);
    /// <summary>Everything else is loaded: the way is found now with what is known, and nobody waits for the villages.</summary>
    internal void HurryOverture() => _hurries.TrySetResult();

    /// <summary>Finds the way. It takes a moment, so it is done beside the drawing, behind the loading screen. The battle must rest meanwhile.</summary>
    /// <summary>Where the camera begins, and how far away: a mission can say so itself.</summary>
    private Vector3 FirstView => Mission?.Look is { } first ? new Vector3(first[0], 0, first[1]) : StartView;
    private float FirstZoom => Mission?.Look is { } first ? first[2] : ChosenZoom;

    /// <param name="brief">The player has seen this coast today.</param>
    internal Task<bool> PlanOverture(bool brief)
    {
        if (Replay != null || _memory != null || Now.Tick > 0) return Task.FromResult(false);
        Vector3 home = StartView;
        bool settles = Match.HasBases && !Baseless && Mission == null;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Player[i] != Player) continue;
            Role role = Match.World.Types[Now.Type[i]].Role;
            if (role == Role.Command && _mainAt < 0) (_mainAt, home) = (i, Now.Place[i]); else if (role == Role.Turret && _towerAt < 0) _towerAt = i;
        }
        if (_mainAt < 0) home = GroundOf(CellOf(StartView));
        var buildings = Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Kind[i] == Mover.Fixed && i != _towerAt).Select(i => (Now.Place[i], Now.Kind[i] == Mover.Fixed ? (float)Math.Max(Match.World.Types[Now.Type[i]].Wide, Match.World.Types[Now.Type[i]].Deep) : 0, Now.Place[i].Y + 12)).ToArray();
        float down = Mathf.DegToRad(ChosenTilt), far = FirstZoom * 1.232f;
        // A low view tips up: see MoveCamera.
        if (Settings.Has(Habit.LowView)) down = Mathf.DegToRad(Mathf.Lerp(ChosenTilt, 38, Mathf.SmoothStep(125, 55, ChosenZoom)));
        Vector3[] rivals = [.. Enumerable.Range(0, Match.Players.Length).Where(p => Match.World.SideOf(p) != Side).Select(p => GroundOf(Map.Home(Match.World.StartOf(p), Mover.Land)))];
        (Landscape land, float level, float turn) = (_terrain.Land, WaterLevel, ChosenTurn);
        Vector3 view = FirstView;
        Overture.Sight[] forts = [.. (Map.Plan.Forts ?? []).Select(f => new Overture.Sight(f.Name, GroundOf(Map.CellAt(f.Place[0], f.Place[1])), f.Reach, f.Great ? 34 : 26))];
        Task<LifePlan>? life = _life?.Planning;
        return Beside.Run(async () =>
        {
            if (life != null) await Task.WhenAny(life, _hurries.Task);
            // What is worth flying past: forts and villages.
            Overture.Sight[] sights = life is { IsCompletedSuccessfully: true } ? [.. forts, .. life.Result.Villages.Where(v => v.Homes.Length > 2).Select(v => new Overture.Sight($"village {v.Number}", v.Middle, Math.Min(60, v.Reach), 14 + Math.Min(12, v.Homes.Length)))] : forts; // no text
            var way = new Overture(new Skyline(land, level, buildings), new Vector2(land.MapWide, land.MapHigh), home, view, far, down, turn, sights, rivals, brief);
            if (settles && _mainAt >= 0) SendConvoy(home, way.From);
            lock (_startDoor) { if (_tooLate) return false; _overture = way; }
            return true;
        });
    }

    private readonly Lock _startDoor = new();
    private bool _tooLate;

    /// <summary>In a match together the others are ready before the way is found. Then there is no flight, and the search may end when it likes.</summary>
    internal void DropOverture() { lock (_startDoor) (_tooLate, _overture) = (true, null); }

    /// <summary>For pictures and tests: how it comes, in words.</summary>
    internal string Convoy => _carrier == null ? "none" : $"{_carrier.Way.Length} m from {_carrier.Way[0].X:F0} {_carrier.Way[0].Z:F0} to {_carrier.Way[^1].X:F0} {_carrier.Way[^1].Z:F0}, with {_arrivals.Count}"; // no text

    /// <summary>Starts it. The panels are away until it is over.</summary>
    internal void BeginOverture()
    {
        if (_overture == null) return;
        (_opened, HudHidden, _ringDraw.Visible) = (0, true, false);
        Dress(false);
        Stage(0);
        Perform(0);
    }

    // ---- The convoy ----

    /// <summary>Everything that stands there in the first tick comes by the road from the sea: the command vehicle, and the first vehicles around it.</summary>
    private void SendConvoy(Vector3 home, float round)
    {
        var search = new LifeSearch(Map, apart: true); // the villages may still be worked out beside this
        var price = new byte[Map.Cells];
        for (int cell = 0; cell < Map.Cells; cell++) if (Map.Has(cell) && !Map.IsBlocked(cell) && !Map.IsBarred(Mover.Land, cell) && !Map.IsClosed(Mover.Land, cell, Now.Tick)) price[cell] = LifeSearch.Price(Map.KindAt(cell).Id == "road" ? 1 : 1.25f);
        int middle = CellOf(home);
        int under = Math.Max(Match.World.Types[Now.Type[_mainAt]].Wide, Match.World.Types[Now.Type[_mainAt]].Deep) / 2 + 1;
        for (int row = -under; row <= under; row++) for (int column = -under; column <= under; column++) if (Map.InGrid(middle + row * Map.Width + column)) price[middle + row * Map.Width + column] = Math.Max((byte)10, price[middle + row * Map.Width + column]); // the main building itself stands there
        search.Spread(middle, price, 700, 190);
        // From where the camera comes from, or it would overtake nobody. And a way that is not much longer than it is far.
        var comes = new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round));
        int from = -1;
        float best = float.MinValue;
        foreach (int cell in search.Reached)
        {
            Vector3 way = GroundOf(cell) - home with { Y = 0 };
            way.Y = 0;
            float far = way.Length();
            if (far is < 58 or > 118) continue;
            float worth = way.Normalized().Dot(comes) * 30 - Math.Abs(far - 92) * 0.12f - (search.CostOf(cell) - far) * 0.5f;
            if (worth > best) (best, from) = (worth, cell);
        }
        if (from < 0) return;
        Vector3[] road = Calm([.. search.WayTo(from).AsEnumerable().Reverse().Select(c => GroundOf(c))]);
        int main = _mainAt;
        UnitType type = Match.World.Types[Match.Own(Player, Role.BaseVehicle)];
        _carrier = new Arrival(Parade - 1, [.. Metres([.. road, home])], 0, Now.Heading[main]);
        int number = 0;
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Player[i] != Player || Now.Kind[i] is Mover.Fixed or Mover.Air or Mover.Ship || Now.Within[i] >= 0) continue;
            Vector3 place = Now.Place[i];
            // Along the road, and off it on the last metres to its own place.
            int leaves = 0;
            for (int n = 0; n < road.Length; n++) if (road[n].DistanceTo(place) < road[leaves].DistanceTo(place) - 0.5f) leaves = n;
            leaves = Math.Max(1, leaves - 9);
            Vector3 aside = number % 2 == 0 ? new Vector3(comes.Z, 0, -comes.X) : new Vector3(-comes.Z, 0, comes.X);
            Vector3[] own = Calm([.. road[..leaves].Select((p, n) => p + aside * (number == 0 ? 0 : 4.6f)), .. Bridge(road[leaves - 1], place)]);
            _arrivals.Add(new Arrival(i, [.. Metres(own)], number switch { 0 => -0.55f, 1 => 0.35f, 2 => 0.75f, _ => 0.9f + 0.25f * number }, Now.Heading[i]));
            number++;
        }

        static IEnumerable<Vector3> Bridge(Vector3 from, Vector3 to) { int steps = Math.Max(2, (int)(from.DistanceTo(to) / 2)); for (int n = 1; n <= steps; n++) yield return from.Lerp(to, n / (float)steps); }
    }

    /// <summary>Takes the corners out of a way. Its ends stay.</summary>
    private static Vector3[] Calm(Vector3[] way)
    {
        for (int round = 0; round < 3; round++)
        {
            var next = new Vector3[way.Length];
            for (int n = 0; n < way.Length; n++)
            {
                int near = Math.Min(4, Math.Min(n, way.Length - 1 - n));
                Vector3 sum = default;
                for (int d = -near; d <= near; d++) sum += way[n + d];
                next[n] = sum / (2 * near + 1);
            }
            way = next;
        }
        return way;
    }

    private static IEnumerable<Vector3> Metres(Vector3[] way)
    {
        float left = 0;
        for (int n = 0; n < way.Length - 1; n++)
        {
            Vector3 step = way[n + 1] - way[n];
            float long_ = new Vector2(step.X, step.Z).Length();
            for (; left < long_; left++) yield return way[n] + step * (left / long_);
            left -= long_;
        }
        yield return way[^1];
    }

    /// <summary>Where somebody is who will be at the end of his way in so many seconds: he brakes on the last metres.</summary>
    private static (Vector3 Place, float Heading, bool Moves) Along(Arrival one, float left)
    {
        const float pace = 13, brakes = 1.6f; // m a second, and seconds
        if (left <= 0) return (one.Way[^1], one.Heading, false);
        float rest = left < brakes ? pace * left * left / (2 * brakes) : pace * (left - brakes / 2);
        float at = Math.Max(0, one.Way.Length - 1 - rest);
        Vector3 here = On(at), ahead = On(Math.Min(one.Way.Length - 1, at + 3)) - On(Math.Max(0, at - 3));
        float heading = ahead.LengthSquared() > 0.5f ? Mathf.Atan2(ahead.X, ahead.Z) : one.Heading;
        return (here, Mathf.LerpAngle(one.Heading, heading, Mathf.SmoothStep(0, 5, rest)), rest > 0.05f);

        Vector3 On(float n) { int low = Math.Min((int)n, one.Way.Length - 1); return low + 1 < one.Way.Length ? one.Way[low].Lerp(one.Way[low + 1], n - low) : one.Way[^1]; }
    }

    // ---- What happens when ----

    /// <summary>A moment of the flight in the time of the long one: a brief one is quicker in everything.</summary>
    private float Beat(double after) => (float)(_overture!.Arrives + after * (_overture.Turned - _overture.Arrives) / 3);
    private float Stops => Beat(-0.2);
    private float Rises => Beat(3.1);

    /// <summary>Puts everything where it is at a moment. It only writes into the picture of the tick, never into the match.</summary>
    private void Stage(double now)
    {
        foreach (Arrival one in _arrivals)
        {
            (Vector3 place, float heading, bool moves) = Along(one, Stops + one.Late * (Beat(3) - Beat(0)) / 3 - (float)now);
            if (Now.Kind[one.Slot] is not Mover.Hover || place.Y > WaterLevel) place.Y = HeightAt(place.X, place.Z);
            (Now.Place[one.Slot], Now.Heading[one.Slot], Now.Moving[one.Slot]) = (place, heading, moves);
            (_before.Place[one.Slot], _before.Heading[one.Slot]) = (place, heading);
        }
        if (_carrier == null) return;
        float unfolds = Mathf.Clamp((float)(now - Beat(0.6)) / (Beat(2.4) - Beat(0.6)), 0, 1);
        (Now.Alive[_mainAt], Now.Unfolded[_mainAt]) = (unfolds > 0, unfolds);
        if (_towerAt >= 0) Now.Alive[_towerAt] = now > Beat(1.6);
    }

    /// <summary>How long a building has stood, in seconds, when the start of the match shows it coming. Otherwise nothing.</summary>
    private float? AgeAtStart(int slot) => _overture == null || _carrier == null || slot != _towerAt ? null : (float)(_opened - Beat(1.6)) * 3 / (Beat(3) - Beat(0));

    /// <summary>How far the flag of a building is up, from 0 to 1.</summary>
    private float HoistOf(int slot) => _overture == null || _carrier == null || slot != _mainAt ? 1 : Mathf.SmoothStep(0, 1, (float)(_opened - Beat(2.3)) / (Rises - Beat(2.1)));

    /// <summary>One picture of it.</summary>
    /// <returns>Whether the start has the screen. Then the match waits.</returns>
    private bool Perform(double delta)
    {
        if (_overture == null) return false;
        if (Together is { Waiting: > 0 }) { EndOverture(); return false; } // all are there: nobody waits for a scene
        if (Paused) { SaveStandingStill(); return true; } // whoever saves from the menu does not wait for ever
        _opened += delta;
        _time += delta;
        _clock += delta;
        _began += (float)delta;
        if (_opened >= _overture.Lasts) { EndOverture(true); return false; }
        Stage(_opened);
        FollowOverture();
        (_sounds.Weather, _sounds.Dark) = (_weather.Now, _night?.Dark ?? 0);
        _sounds.Follow(Tides, _focus, _yaw, _zoom, Now, false, false, (float)delta);
        if (_opened - _tracked > 0.05) { _tracked = _opened; LeaveTrails(); }
        if (!Crossed(Beat(0.1), delta) || _carrier == null) { } else { _sounds.PlayAt("lock", _carrier.Way[^1]); for (int n = 0; n < 9; n++) _effects.Whirl(_carrier.Way[^1] + new Vector3(Mathf.Sin(n * 0.7f), 0.1f, Mathf.Cos(n * 0.7f)) * 6); }
        Draw((float)delta);
        return true;

        bool Crossed(double moment, double step) => _opened >= moment && _opened - step < moment;
    }

    private void FollowOverture()
    {
        Eye eye = _overture!.At(_opened);
        float away = eye.Place.DistanceTo(eye.Target), film = 1 - Mathf.SmoothStep(0, 1, (float)((_opened - _overture.Turned) / (_overture.Lasts - _overture.Turned)));
        (_focus, _zoom) = (eye.Target with { Y = 0 }, Mathf.Clamp(away / 1.232f, 95, 330));
        Vector3 ahead = (eye.Target - eye.Place) with { Y = 0 };
        _yaw = Mathf.Atan2(-ahead.X, -ahead.Z);
        Camera.Fov = eye.Fov;
        Camera.LookAtFromPosition(eye.Place, eye.Target);
        _terrain.Curtain(film);
        // The clouds over the unknown come when the camera is up. Before, one sees the land, as on the map of the set-up, but nothing that is on it: vents, places and enemies come out of what the player knows.
        if (Fog != null) RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_on"), _opened > _overture.Turned ? 1f : 0f);
    }

    /// <summary>The match begins: everything is where the rules have it, and the view is the usual one.</summary>
    /// <param name="seen">It has come to its end by itself.</param>
    public void EndOverture(bool seen = false)
    {
        if (_overture == null) return;
        bool guard = _carrier != null && _opened > Beat(0.2);
        (_overture, _carrier) = (null, null);
        _arrivals = [];
        Now.Read(Match);
        _before.Read(Match);
        Camera.Fov = Usual;
        (_focus, _yaw, _zoom, _wantedZoom) = (FirstView, ChosenTurn, FirstZoom, FirstZoom);
        _terrain.Curtain(0);
        if (Fog != null) RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_on"), 1f);
        (HudHidden, _ringDraw.Visible) = (false, true);
        Dress(true);
        _crewLeaves = guard ? _clock + 0.4 : -1;
        Landed?.Invoke(seen);
    }

    /// <summary>The rings and beams around vents and the harbour, which only a player needs.</summary>
    private void Dress(bool shown)
    {
        foreach (VentModel vent in _vents) vent.Undress(!shown);
        foreach (HarbourMark mark in _harbours) mark.Undress(!shown);
    }

    private const float Usual = 40; // the angle of the lens in a match

    // ---- The soldiers ----

    /// <summary>The first ones on the ground: they jump off the command vehicle, stand in line before the new building, salute the flag and go inside to work. They are no units: nobody can choose or lose them.</summary>
    private void DrawHonour(float delta)
    {
        bool opens = _overture != null && _carrier != null;
        if (!opens && (_crewLeaves < 0 || _honour == null || _clock > _crewLeaves + 5) || _mainAt < 0 || opens && _opened < Beat(-0.15) || Match.Own(Player, Role.Rifles) is not (>= 0 and var rifles)) return;
        UnitType type = Match.World.Types[rifles], main = Match.World.Types[Now.Type[_mainAt]];
        Vector3 home = Now.Place[_mainAt];
        // On the side from which the camera sees them salute.
        float side = _honour ??= Mathf.LerpAngle(_overture!.Rests, ChosenTurn, 0.2f), half = Math.Max(main.Wide, main.Deep);
        Vector3 out_ = new(Mathf.Sin(side), 0, Mathf.Cos(side)), along = new(out_.Z, 0, -out_.X);
        for (int n = 0; n < Honour; n++)
        {
            Vector3 post = home + out_ * (half + 5.5f + 2.3f * (n % 2)) + along * ((n / 2 - (Honour / 2 - 1) / 2f) * 3.0f), door = home + out_ * (half * 0.45f) + along * (n - Honour / 2f) * 0.5f, off = home + out_ * 4.2f + along * ((n % 5 - 2) * 1.5f);
            float since = opens ? (float)(_opened - Beat(-0.15) - 0.05 * n) : 99, runs = off.DistanceTo(post) / 10f; // away before it unfolds under them
            if (since < 0) continue;
            Vector3 place;
            Deed deed = Deed.None;
            float heading = side;
            bool goes = false;
            if (!opens)
            {
                float left = (float)(_clock - _crewLeaves - 0.12 * (n / 2)), part = left * 3.4f / post.DistanceTo(door);
                if (part >= 1) continue;
                (place, goes) = part <= 0 ? (post, false) : (post.Lerp(door, part), true);
                if (goes) heading = side + Mathf.Pi;
            }
            else if (since < 0.3f) place = off;
            else if (since - 0.3f < runs) (place, goes) = (off.Lerp(post, (since - 0.3f) / runs), true);
            else
            {
                (place, heading) = (post, side + Mathf.Pi); // they look at the flag
                if (_opened > Beat(2.3) - 0.05 * (n % 3)) deed = Deed.Salutes;
            }
            place.Y = HeightAt(place.X, place.Z);
            int slot = Parade + n;
            _units.Say(slot, deed);
            _units.Draw(slot, type, Side, Player, place, new Basis(Vector3.Up, heading), heading, null, goes ? 1 : 0, 0, 1, FootAt);
        }
    }
    private float? _honour;

    /// <summary>The command vehicle, until it is a building.</summary>
    private void DrawCarrier(float delta)
    {
        if (_overture == null || _carrier == null || Now.Unfolded[_mainAt] > 0.12f) return;
        UnitType type = Match.World.Types[Match.Own(Player, Role.BaseVehicle)];
        (Vector3 place, float heading, bool moves) = Along(_carrier, Stops - (float)_opened);
        place.Y = HeightAt(place.X, place.Z);
        _units.Draw(_carrier.Slot, type, Side, Player, place, Stand(_carrier.Slot, place, heading, delta), heading, null, moves ? 1 : 0, 0);
        if (moves && Random.Shared.NextSingle() < delta * 14) _effects.Whirl(place - new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * 4 + Vector3.Up * 0.4f);
    }

    /// <summary>How a heavy vehicle that is not in the match stands on the ground.</summary>
    private Basis Stand(int slot, Vector3 place, float heading, float delta)
    {
        Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading)), side = new(ahead.Z, 0, -ahead.X);
        (ahead.Y, side.Y) = (Lean(place, ahead, 3.4f), Lean(place, side, 2.2f));
        Vector3 up = ahead.Cross(side).Normalized();
        _up[slot] = up = _up[slot] == Vector3.Zero ? up : _up[slot].Lerp(up, 1 - Mathf.Exp(-4 * delta)).Normalized();
        return Upright(up, heading);
    }
}
