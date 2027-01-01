using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Work in the bases: each building shows what it does. Few people, near the walls and out of the way. In a fight they go inside.
public sealed partial class LifeView
{
    private static readonly Color Ochre = new("b98d4f"), Grey = new("8b8f8a"), Sand = new("c9b48a"), White = new("e9e4d8"), Olive = new("7f8560");
    private readonly float[] _ease = [.. Enumerable.Repeat(1f, Snapshot.Capacity)]; // of each building: 1 while they work, 0 when all are inside
    private readonly Dictionary<int, (int Id, Vector3 Place, float Since, float Left)> _parked = []; // aircraft on the ground, for their crews
    private readonly Color[] _overall = [Ochre, Grey, Sand, Olive];
    private readonly (int Id, bool Welds, float There)[] _task = new (int, bool, float)[Snapshot.Capacity]; // of each building: what its people do, and how far they have come out with what they need for it
    private const float Builds = 26; // seconds in which a new building still gets its last touch
    /// <summary>How many work in the bases in view.</summary>
    public int AtWork { get; private set; }

    private readonly bool[] _hides = new bool[Snapshot.Capacity]; // an armed enemy of its own side is near

    /// <summary>In a base they fear the enemies of that base, and not their own army.</summary>
    private void AlarmBases(Snapshot now)
    {
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Kind[i] != Mover.Fixed) continue;
            _hides[i] = false;
            foreach ((int unit, _) in _near.Around(now.Place[i], 70))
                if (now.Kind[unit] != Mover.Fixed && now.Team[unit] != now.Team[i] && _battle.Match.World.Types[now.Type[unit]].Guns.Length > 0 && now.Place[unit].DistanceSquaredTo(now.Place[i]) < 80 * 80) { _hides[i] = true; break; }
        }
    }

    /// <summary>The building whose people are drawn now.</summary>
    private (int Slot, Vector3 Place, Basis Turn, float Ease, float Delta) _site;

    private void ShowBases(float delta)
    {
        AtWork = 0;
        Snapshot now = _moment.Now;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Kind[i] != Mover.Fixed || now.Remembered[i] || now.Unfolded[i] < 1) continue;
            UnitType type = _battle.Match.World.Types[now.Type[i]];
            Vector3 place = now.Place[i];
            bool hides = _hides[i] || _fights.Quiet(place, _time) < 14 || now.Health[i] < 0.25f;
            _ease[i] = Mathf.MoveToward(_ease[i], hides ? 0 : 1, delta * (hides ? 0.4f : 0.12f));
            bool rises = _battle.Buildings.IsRising(i);
            if (rises && !hides) _ease[i] = 1; // who puts it up is there before it stands, and need not come out of a door that is not there yet
            if (!_crowd.Sees(place, 16)) continue;
            bool empty = _ease[i] <= 0.02f; // everybody hides, but what they work with stays where it is
            _site = (i, place, new Basis(Vector3.Up, now.Heading[i]), _ease[i], delta);
            Serves(i);
            bool welds = NextTask(i, now, rises);
            float wide = type.Wide * Map.CellSize / 2000f, deep = type.Deep * Map.CellSize / 2000f, age = now.Born[i] == 0 ? 1000 : (now.Tick - now.Born[i]) / (float)Tide.TicksPerSecond; // half of its ground, in m

            bool works = now.Works[i] && !now.Asleep[i];
            if (!rises && !empty) Deck(type, works); // LifeView.Decks.cs
            if (now.Floats[i] || now.Legs[i] || type.OnWater) continue; // no ground beside it
            _site.Ease = Math.Min(_site.Ease, _task[i].There);
            if (welds) Weld(wide, deep, rises || age < Builds ? 3 : 2);
            else
            {
                Work(type, wide, deep, works, now.Asleep[i]);
                if (!empty) Rounds(type, wide, deep, works); // LifeView.Decks.cs
            }
        }
        ShowCrews(delta);
    }

    /// <summary>Whether they weld. Who begins another work goes in first and comes out again with his things, so nothing is there from one picture to the next.</summary>
    private bool NextTask(int i, Snapshot now, bool rises)
    {
        bool welds = rises || now.Born[i] != 0 && now.Tick - now.Born[i] < Builds * Tide.TicksPerSecond || now.Health[i] < (_task[i].Welds ? 0.9f : 0.85f);
        ref (int Id, bool Welds, float There) task = ref _task[i];
        if (task.Id != now.Id[i] || rises) task = (now.Id[i], welds, 1);
        else if (task.Welds == welds) task.There = Mathf.MoveToward(task.There, 1, _site.Delta * 0.25f);
        else if ((task.There = Mathf.MoveToward(task.There, 0, _site.Delta * 0.4f)) <= 0) task.Welds = welds;
        return task.Welds;
    }

    private float Clock(float luck) => _time + _site.Slot * 13.7f + luck * 31;
    private Vector3 Spot(float x, float z) { Vector3 at = _site.Place + _site.Turn * new Vector3(x, 0, z); at.Y = _land.HeightAt(at.X, at.Z); return at; }

    /// <summary>Whether one can stand there: no other building, no water, no slope.</summary>
    private bool IsFree(Vector3 at, bool stays = false)
    {
        if (at.Y < _moment.Level + 0.05f || Math.Abs(at.Y - _site.Place.Y) > 1.6f) return false;
        if (!stays) return NothingAt(at);
        // Who stays where he is, and his things, need not look around in every picture.
        (int, int, int) place = (_site.Slot, (int)MathF.Round(at.X * 50), (int)MathF.Round(at.Z * 50));
        if (_free.TryGetValue(place, out (bool Free, float Until) known) && known.Until > _time && known.Until < _time + 2) return known.Free;
        if (_free.Count > 4000) _free.Clear();
        return (_free[place] = (NothingAt(at), _time + 0.8f + 0.4f * Luck(place.Item2))).Item1;
    }
    private readonly Dictionary<(int, int, int), (bool Free, float Until)> _free = [];

    private bool NothingAt(Vector3 at)
    {
        foreach ((int unit, _) in _near.Around(at, 6))
        {
            if (unit == _site.Slot || _moment.Now.Kind[unit] != Mover.Fixed) continue;
            UnitType type = _battle.Match.World.Types[_moment.Now.Type[unit]];
            Vector3 gap = at - _moment.Now.Place[unit];
            if (Math.Abs(gap.X) < type.Wide + 0.8f && Math.Abs(gap.Z) < type.Deep + 0.8f) return false;
        }
        return true;
    }

    /// <summary>Somebody at a place beside the building. When he has to hide he runs to its gate.</summary>
    /// <param name="heading">0: he looks away from the building's front.</param>
    private bool Post(LifeKind kind, float x, float z, float heading, Color dye, float bend = 0, float phase = 0, float stride = 0, float lift = 0, float work = 0)
    {
        if (_site.Ease <= 0.02f && !LifeModels.Stays(kind)) return Missing(kind);
        Vector3 at = Spot(x, z);
        if (!IsFree(at, stride == 0)) return Missing(kind);
        float turn = _moment.Now.Heading[_site.Slot] + heading;
        if (_site.Ease < 0.98f && !LifeModels.Stays(kind))
        {
            UnitType type = _battle.Match.World.Types[_moment.Now.Type[_site.Slot]];
            Vector3 door = Spot(Math.Clamp(x, -type.Wide * 0.4f, type.Wide * 0.4f), type.Deep * 0.7f * Mathf.Sign(z == 0 ? 1 : z)), way = door - at;
            at = door.Lerp(at, _site.Ease);
            at.Y = _land.HeightAt(at.X, at.Z);
            turn = Mathf.Atan2(way.X, way.Z) + (_hides[_site.Slot] || _fights.Quiet(at, _time) < 14 ? 0 : Mathf.Pi);
            (bend, phase, stride, lift, work) = (0.15f, _time * 11 + x, 0.9f, 0, 0);
        }
        Put(kind, new Transform3D(Turned(turn, kind <= LifeKind.Pilot ? Tall : 1.1f), at), dye, bend, phase, stride, lift, work); // LifeView.Posts.cs
        if (!LifeModels.Stays(kind))
        {
            AtWork++;
            if (_moment.Dark > 0.3f) Glow(at, 3.5f, Lantern * 0.35f);
        }
        return true;
    }

    private void Thing(LifeKind kind, float x, float z, float heading, Color dye)
    {
        Vector3 at = Spot(x, z);
        float there = Mathf.SmoothStep(0.15f, 0.55f, _task[_site.Slot].There);
        if (there > 0.02f && IsFree(at, true)) _crowd.Put(kind, new Transform3D(new Basis(Vector3.Up, _moment.Now.Heading[_site.Slot] + heading) * Basis.FromScale(Vector3.One * there), at), dye);
    }

    /// <summary>He goes to and fro between two places, rests at both, and carries something one way.</summary>
    private void Carry(LifeKind kind, Vector2 from, Vector2 to, Color dye, float luck, float pace = 1.3f, float rest = 5, bool loaded = true)
    {
        float length = Math.Max(0.5f, from.DistanceTo(to)), walk = length / pace, all = 2 * (walk + rest), at = Clock(luck) % all;
        bool back = at > walk + rest;
        float part = back ? at - walk - rest : at, gone = Math.Clamp(part / walk, 0, 1);
        Vector2 here = back ? to.Lerp(from, gone) : from.Lerp(to, gone), way = (back ? from - to : to - from) / length;
        bool moves = part < walk;
        Post(kind, here.X, here.Y, Mathf.Atan2(way.X, way.Y), dye, 0, moves ? part * pace * 3.9f : _time * 2, moves ? 0.46f : 0, !back && loaded ? 1.2f : moves ? 0 : 0.4f, moves || !back && loaded ? 0 : 0.4f);
    }

    /// <summary>He goes around the building, and looks at it now and then.</summary>
    private void Round(LifeKind kind, float wide, float deep, Color dye, float luck, float pace = 1.2f, bool pauses = true, float stride = 0.45f)
    {
        float all = 4 * (wide + deep), s = (Clock(luck) * pace + luck * all) % all;
        bool rests = pauses && Mathf.Sin(Clock(luck) * 0.23f) > 0.55f;
        if (rests) s = Mathf.Snapped(s, 5);
        (float x, float z, float heading) = s < 2 * wide ? (-wide + s, deep, Mathf.Pi / 2) : s < 2 * wide + 2 * deep ? (wide, deep - (s - 2 * wide), Mathf.Pi) : s < 4 * wide + 2 * deep ? (wide - (s - 2 * wide - 2 * deep), -deep, -Mathf.Pi / 2) : (-wide, -deep + (s - 4 * wide - 2 * deep), 0);
        Post(kind, x, z, rests ? heading + Mathf.Pi / 2 : heading, dye, 0, s / pace * pace * 3.9f, rests ? 0 : stride, rests ? 0.7f : 0, rests ? 0.3f : 0);
    }

    /// <summary>The last seams of a new building, or the first of a repair.</summary>
    private void Weld(float wide, float deep, int count)
    {
        ReadOnlySpan<(float X, float Z, float Heading)> places = [(-wide * 0.55f, deep + 0.9f, Mathf.Pi), (wide + 0.9f, deep * 0.35f, -Mathf.Pi / 2), (wide * 0.6f, deep + 0.9f, Mathf.Pi)];
        for (int n = 0; n < count; n++)
        {
            (float x, float z, float heading) = places[n];
            float clock = Clock(n * 0.37f);
            bool sparks = Mathf.Sin(clock * 0.9f) > -0.3f;
            if (!Post(LifeKind.Worker, x, z, heading, _overall[(n + _site.Slot) % 4], 0.35f, clock * 3, 0, 1.1f, sparks ? 0.04f : 0.5f) || !sparks || _site.Ease < 0.98f) continue;
            _effects.Seam(Spot(x, z) + _site.Turn * new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * 0.7f + Vector3.Up * 1.1f, _site.Delta);
        }
        Thing(LifeKind.WeldSet, -wide * 0.55f - 1.8f, deep + 1.4f, 0.4f, Ochre);
        Thing(LifeKind.CrateStack, wide * 0.6f + 2.2f, deep + 1.6f, 0.2f, Sand);
    }

    private void Work(UnitType type, float wide, float deep, bool works, bool asleep)
    {
        Color one = _overall[_site.Slot % 4], two = _overall[(_site.Slot + 1) % 4];
        bool fair = !_moment.Wet;
        switch (type.Role)
        {
            case Role.Command:
                // The kitchen of the base, and who waits for his soup.
                Thing(LifeKind.FieldKitchen, -wide * 0.7f, deep + 2.6f, 0, White);
                Post(LifeKind.Cook, -wide * 0.7f, deep + 1.4f, 0, White, 0.12f, Clock(0) * 2.4f, 0, 0.7f, 0.45f);
                if (fair)
                {
                    Post(LifeKind.Worker, -wide * 0.7f + 0.5f, deep + 4.2f, Mathf.Pi, one, 0, Clock(1) * 1.7f, 0, 0.8f, 0.2f);
                    Post(LifeKind.Man, -wide * 0.7f - 1, deep + 4.6f, Mathf.Pi - 0.4f, Sand, 0, Clock(2) * 1.3f, 0, Mathf.Sin(Clock(2) * 0.4f) > 0 ? 0.9f : 0, 0.15f);
                }
                if (_site.Ease > 0.9f) _effects.Hearth(Spot(-wide * 0.7f, deep + 2.6f) + Vector3.Up * 1.9f, _site.Delta * 1.6f);
                Carry(LifeKind.Worker, new(wide * 0.8f, deep + 3), new(wide * 0.15f, deep + 1), two, 0.6f);
                Thing(LifeKind.CrateStack, wide * 0.8f + 1.8f, deep + 3, 0.3f, Sand);
                break;
            case Role.Power:
                Round(LifeKind.Worker, wide + 1.5f, deep + 1.5f, one, 0.3f);
                Thing(LifeKind.ToolCart, wide + 1.5f, deep * 0.4f, 0.2f, Ochre);
                if (!asleep) _effects.Vapour(_site.Place + _site.Turn * new Vector3(-wide * 0.8f, 1.2f, deep * 0.9f), _site.Delta, Mathf.Sin(_time * 0.8f + _site.Slot) > 0.2f ? 1 : 0.15f);
                break;
            case Role.Extractor:
                Post(LifeKind.Worker, wide + 1.2f, deep * 0.3f, -Mathf.Pi / 2, one, 0.2f, Clock(0) * 2.2f, 0, 0.9f, asleep ? 0 : 0.5f);
                if (!asleep) _effects.Vapour(_site.Place + _site.Turn * new Vector3(wide * 0.9f, 1.4f, -deep * 0.5f), _site.Delta, 0.6f);
                break;
            case Role.Barracks:
                // A lap around the house, before breakfast.
                if (fair && _moment.Dark < 0.7f)
                    for (int n = 0; n < 4; n++) Lap(wide + 2.4f + n % 2 * 0.9f, deep + 2.4f + n % 2 * 0.9f, n);
                Thing(LifeKind.Bench, -wide * 0.6f, deep + 1.2f, 0, Sand);
                if (fair && BuildingLife.Rich && _moment.Zoom < 260) Drill(BuildingModels.IsBrick(type) ? Olive : Sand, deep + 6.8f, works); // LifeView.Decks.cs
                break;
            case Role.Factory:
                Fork(wide, deep, works);
                if (works) { Post(LifeKind.Worker, -wide * 0.5f, deep + 1, Mathf.Pi, one, 0.3f, Clock(0) * 5, 0, 1.0f, 0.6f); if (_site.Ease > 0.98f && Mathf.Sin(_time * 1.1f + _site.Slot) > 0.1f) _effects.Seam(Spot(wide * 0.2f, deep - 0.5f) + Vector3.Up * 1.6f, _site.Delta); }
                else Post(LifeKind.Worker, -wide * 0.5f, deep + 1.5f, 0.5f, one, 0, Clock(0), 0, Mathf.Sin(Clock(0) * 0.3f) > 0.4f ? 0.9f : 0, 0.1f);
                break;
            case Role.Airfield:
                Thing(LifeKind.CrateStack, -wide - 1.8f, -deep * 0.4f, 0, Sand);
                Post(LifeKind.Tug, -wide - 2.2f, deep * 0.2f, 0, Ochre);
                Post(LifeKind.Worker, -wide - 1.4f, deep * 0.55f, Mathf.Pi / 2, one, 0, Clock(0) * 2, 0, 0.5f, 0.3f);
                break;
            case Role.Tech:
                Round(LifeKind.Worker, wide + 1.6f, deep + 1.6f, White, 0.7f, 0.9f);
                break;
            case Role.GoldRefinery:
                Carry(LifeKind.Worker, new(-wide * 0.6f, deep + 3.2f), new(-wide * 0.6f + 5, deep + 1), one, 0.1f);
                Carry(LifeKind.Worker, new(wide + 1.4f, -deep * 0.5f), new(wide + 1.4f, deep * 0.6f), two, 0.55f);
                Thing(LifeKind.Handcart, -wide * 0.6f - 1.4f, deep + 3.4f, 0.9f, Ochre);
                break;
            case Role.OilRefinery:
                Post(LifeKind.FuelCart, wide + 2.2f, deep * 0.2f, 0, Olive);
                Post(LifeKind.Worker, wide + 1.2f, deep * 0.2f + 2.4f, -Mathf.Pi / 2, one, 0.15f, Clock(0) * 1.6f, 0, 1.1f, 0.35f);
                Round(LifeKind.Worker, wide + 1.5f, deep + 1.5f, two, 0.4f);
                break;
            case Role.Silo or Role.NationalWeapon or Role.GiantDock:
                Round(LifeKind.Worker, wide + 1.8f, deep + 1.8f, one, 0.2f);
                Round(LifeKind.Worker, wide + 1.8f, deep + 1.8f, two, 0.75f);
                Thing(LifeKind.ToolCart, -wide - 1.6f, deep * 0.5f, 0, Ochre);
                if (works && _site.Ease > 0.98f && Mathf.Sin(_time * 0.9f + _site.Slot) > 0) _effects.Seam(Spot(wide * 0.5f, deep - 0.4f) + Vector3.Up * 2.2f, _site.Delta);
                break;
        }
    }

    /// <summary>Runners around a house, two and two, in white shirts.</summary>
    private void Lap(float wide, float deep, int n)
    {
        float all = 4 * (wide + deep), s = (Clock(0) * 2.9f - n / 2 * 1.7f + all * 100) % all, x, z, heading;
        if (s < 2 * wide) (x, z, heading) = (-wide + s, deep, Mathf.Pi / 2);
        else if (s < 2 * wide + 2 * deep) (x, z, heading) = (wide, deep - (s - 2 * wide), Mathf.Pi);
        else if (s < 4 * wide + 2 * deep) (x, z, heading) = (wide - (s - 2 * wide - 2 * deep), -deep, -Mathf.Pi / 2);
        else (x, z, heading) = (-wide, -deep + (s - 4 * wide - 2 * deep), 0);
        Post(LifeKind.Man, x, z, heading, White, 0.12f, Clock(0) * 9 + n * 1.3f, 0.75f, 0.45f, 0);
    }

    /// <summary>The forklift brings crates from the stack to the gate.</summary>
    private void Fork(float wide, float deep, bool works)
    {
        Thing(LifeKind.CrateStack, wide + 2.4f, deep * 0.1f, 0.1f, Sand);
        Thing(LifeKind.CrateStack, wide + 2.6f, deep * 0.1f - 2.4f, 1.4f, Ochre);
        // From the stack around the corner to the gate, and back in reverse.
        float x0 = wide + 2.4f, z0 = deep * 0.1f + 3, z1 = deep + 2.6f, x1 = wide * 0.35f, first = z1 - z0, all = first + x0 - x1, cycle = 2 * (all / 1.9f + 3), at = works ? Clock(0.2f) % cycle : 0, half = cycle / 2;
        bool back = at > half;
        float s = Math.Clamp((back ? at - half : at) * 1.9f, 0, all);
        if (back) s = all - s;
        float bend = Mathf.SmoothStep(first - 1.6f, first + 1.6f, s) * Mathf.Pi / 2;
        (float x, float z) = s < first ? (x0, z0 + s) : (x0 - (s - first), z1);
        Post(LifeKind.Forklift, x, z, -bend, Ochre, 0, s / LifeModels.WheelOf(LifeKind.Forklift), _moment.Dark > 0.1f ? 1 : 0);
    }

    // ---- Crews of aircraft ----

    private readonly List<int> _gone = [];

    /// <summary>When an aircraft has come down its crew runs to it, with fuel, and away before it leaves.</summary>
    private void ShowCrews(float delta)
    {
        Snapshot now = _moment.Now;
        foreach ((int unit, _) in _parked) if (unit >= now.Count || !now.Alive[unit] || now.Id[unit] != _parked[unit].Id || _parked[unit].Left > 9) _gone.Add(unit);
        foreach (int unit in _gone) _parked.Remove(unit);
        _gone.Clear();
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Kind[i] != Mover.Air || !now.Landed[i] && !_parked.ContainsKey(i)) continue;
            (int Id, Vector3 Place, float Since, float Left) crew = _parked.TryGetValue(i, out var known) ? known : (now.Id[i], now.Place[i], Any(-1.5f, 0), 0);
            crew = now.Landed[i] ? crew with { Since = crew.Since + delta, Left = 0, Place = now.Place[i] } : crew with { Left = crew.Left + delta };
            _parked[i] = crew;
            if (!_crowd.Sees(crew.Place, 20) || _fights.Quiet(crew.Place, _time) < 5 || _land.HeightAt(crew.Place.X, crew.Place.Z) < _moment.Level + 0.05f) continue; // no field on legs or floats
            // They come from the side of the field.
            var way = new Vector3(Mathf.Sin(now.Heading[i] + 1.9f), 0, Mathf.Cos(now.Heading[i] + 1.9f));
            float reach = _battle.Match.World.Types[now.Type[i]].Reach / 1000f, from = reach + 17;
            for (int n = 0; n < 3; n++)
            {
                float near = reach * 0.55f + n * 0.5f, far = now.Landed[i] ? Math.Max(near, from - Math.Max(0, crew.Since - 0.7f * n) * 4.2f) : Math.Min(from, near + crew.Left * 5);
                bool runs = far > near && far < from;
                if (far >= from) continue;
                Vector3 across = new(way.Z, 0, -way.X), at = crew.Place + way * far + across * (n - 1) * (1.4f + 0.25f * reach);
                at.Y = _land.HeightAt(at.X, at.Z);
                float heading = Mathf.Atan2(-way.X, -way.Z) + (now.Landed[i] ? 0 : Mathf.Pi);
                if (n == 1)
                {
                    float roll = far / LifeModels.WheelOf(LifeKind.FuelCart);
                    if (now.Landed[i]) at -= way * -2.5f;
                    _crowd.Put(LifeKind.FuelCart, new Transform3D(new Basis(Vector3.Up, heading), at), Olive, 0, -roll, _moment.Dark > 0.1f ? 1 : 0);
                    continue;
                }
                bool waves = !now.Landed[i] && crew.Left > 2;
                Serves(i, n);
                Put(LifeKind.Worker, new Transform3D(Turned(waves ? heading + Mathf.Pi : heading, Tall), at), _overall[(i + n) % 4], runs ? 0.12f : 0.1f, runs ? _time * 11 + n : _time * 3 + n, runs ? 0.9f : 0, runs ? 0 : waves ? 2.3f : 1.1f, runs ? 0 : 0.5f);
                AtWork++;
            }
        }
    }
}
