using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A day in a village: smoke in the morning, the market at noon, lamps in the evening, doors that stand open in peace, and who sweeps when the war has gone by.
public sealed partial class LifeView
{
    /// <summary>What hour it is for the people, each from 0 to 1. A match whose light stays the same has hours too, eight minutes for a day.</summary>
    private float _morning, _noon, _evening;

    /// <summary>Development only, --life-scare=100: at this second a shot falls in every village, for pictures of the time after it.</summary>
    private static readonly float _scare = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--life-scare=")) is { } wish ? wish[13..].ToFloat() : float.MaxValue;

    private void TellHour()
    {
        if (_time >= _scare && _time < _scare + Calm) foreach (LifePlan.Village v in _plan!.Villages) _fear.Stir(v.Middle, v.Reach + 25, _scare); // again and again: before a picture the time goes in large steps
        DayClock day = _battle.Match.World.Day;
        float now;
        if (day.Choice == DayChoice.Changing)
        {
            now = _moment.Time * Tide.TicksPerSecond % DayClock.Cycle / DayClock.Cycle;
            float dawn = DayClock.DawnAt / (float)DayClock.Cycle, dusk = DayClock.DuskAt / (float)DayClock.Cycle;
            _morning = now > dawn ? Mathf.SmoothStep(dawn, dawn + 0.04f, now) : Mathf.SmoothStep(0.14f, 0.07f, now);
            _noon = Mathf.SmoothStep(0.08f, 0.13f, now) * Mathf.SmoothStep(dusk - 0.02f, dusk - 0.09f, now);
        }
        else
        {
            now = _moment.Time % 480 / 480;
            bool light = _moment.Dark < 0.3f;
            _morning = light ? Math.Max(Mathf.SmoothStep(0.26f, 0.18f, now), Mathf.SmoothStep(0.97f, 1, now)) : 0;
            _noon = light ? Mathf.SmoothStep(0.20f, 0.28f, now) * Mathf.SmoothStep(0.74f, 0.66f, now) : 0;
        }
        _evening = Mathf.SmoothStep(0.05f, 0.25f, _moment.Dark) * Mathf.SmoothStep(0.95f, 0.7f, _moment.Dark);
    }

    /// <summary>At noon everybody is at the market, in the morning and in the evening a few.</summary>
    private bool Shops(in LifePlan.Person who) => who.Luck * 5.3f % 1 < 0.35f + 0.65f * _noon;

    /// <summary>Who sweeps does it in the morning, and first of all when the war has gone by.</summary>
    private bool Sweeps(in LifePlan.Person who) => _time - _villages[who.Village].Calmed < 150 || _morning > 0.5f && who.Luck < 0.6f;

    private void Sweep(ref PersonState he, ref Vector3 place, ref float heading, ref float bend, ref float lift, ref float work, ref float phase, float clock)
    {
        float along = clock * 0.22f;
        (bend, lift, work, phase) = (0.20f, 0.62f, 0.28f, clock * 3.4f);
        place += new Vector3(Mathf.Sin(along), 0, Mathf.Sin(along * 2.1f) * 0.5f) * 1.6f;
        heading = along * 1.3f;
        Vector3 on = place with { Y = _land.HeightAt(place.X, place.Z) };
        _crowd.Put(LifeKind.Broom, new Transform3D(Turned(he.Heading + 0.45f * Mathf.Sin(phase), Tall), on), Colors.White);
    }

    /// <summary>For the tests: how many sweep in a village, and how many of its doors stand open.</summary>
    internal int Sweeping(int village) => Enumerable.Range(0, _people.Length).Count(n => _plan!.People[n] is { Task: LifeTask.Sweep } who && who.Village == village && _people[n].Doing == Doing.There);
    internal int DoorsOpen(int village) => Enumerable.Range(0, _ajar.Length).Count(n => _ajar[n] > 0 && _plan!.Homes[_plan.Doorways[n].Home].Village == village);

    private static readonly Color[] _leaves = [new("6e5138"), new("45627a"), new("3f5f4a"), new("7c3b30")];
    private float[] _ajar = []; // how far each door stands open
    private (Vector3 Place, int Home, int Village, float Luck)[] _flues = [];

    private void BeginStreets()
    {
        _ajar = new float[_plan!.Doorways.Count];
        // A house without a flue has its smoke through the roof.
        var highs = new Dictionary<string, float>();
        var with = _plan.Flues.Select(f => f.Home).ToHashSet();
        var dressed = _land.Worked.Dressed;
        _flues = [.. _plan.Flues.Select(f => (f.Place, f.Home, f.Village, f.Luck)), .. _plan.Homes.Select((home, n) => (home, n)).Where(h => !with.Contains(h.n) && h.n % 5 is 0 or 2 or 4 && !dressed.ContainsKey((h.home.Place.X, h.home.Place.Z))).Select(h =>
        {
            if (!highs.TryGetValue(h.home.Name, out float high)) high = highs[h.home.Name] = UnitModels.LoadLevels($"res://assets/scenery/{h.home.Name}.glb")[^1].GetAabb().End.Y;
            return (h.home.Place + Vector3.Up * (high - 0.3f), h.n, h.home.Village, h.n * 0.618f % 1);
        })];
    }

    private void ShowStreets(float delta)
    {
        bool near = _moment.Zoom < 130;
        for (int n = 0; n < _ajar.Length; n++)
        {
            LifePlan.Doorway door = _plan!.Doorways[n];
            LifePlan.Home home = _plan.Homes[door.Home];
            // In peace half of them stand open by day, and few in the evening. Before the war all of them fall shut.
            bool open = !IsDark(home.Village) && !_moment.Wet && door.Luck < (_moment.Dark > 0.5f ? 0.14f : 0.55f) && !HasFallen(home.House);
            _ajar[n] = Mathf.MoveToward(_ajar[n], open ? 1 : 0, delta * (open ? 0.5f : 1.8f));
            if (!near || _ajar[n] <= 0 || !_crowd.Sees(door.Middle, 3)) continue;
            bool lit = _moment.Dark > 0.15f;
            _crowd.Put(LifeKind.Doorway, new Transform3D(Turned(door.Turn) * Basis.FromScale(new Vector3(door.Wide * 0.98f, door.High * 0.98f, 1)), door.Middle), Colors.White, 0, 0, lit ? 1 : 0);
            _crowd.Put(LifeKind.DoorLeaf, new Transform3D(Turned(door.Turn - Mathf.SmoothStep(0, 1, _ajar[n]) * (1.5f + 0.5f * door.Luck)) * Basis.FromScale(new Vector3(door.Wide, door.High, 1)), door.Hinge), _leaves[door.Colour]);
            if (lit) Glow(door.Middle + new Vector3(Mathf.Sin(door.Turn), 0.6f, Mathf.Cos(door.Turn)) * 1.2f, 4, Lantern * 0.5f);
        }
        foreach ((Vector3 place, int village) in _plan!.Beacons)
        {
            if (_moment.Dark < 0.2f || _villages[village].Ease < 0.5f || !_crowd.Sees(place, 10)) continue;
            _crowd.Put(LifeKind.Lantern, new Transform3D(Basis.Identity.Scaled(Vector3.One * 1.5f), place), Colors.White, 0, 0, 1);
            Glow(place, 15, Lantern * 0.7f);
        }
        ShowHounds(delta);
        if (_moment.Zoom > 300) return;
        float share = Math.Max(0.28f, Math.Max(_morning, 0.75f * _evening)), strong = 1 + 0.35f * _morning;
        foreach ((Vector3 place, int home, int village, float luck) in _flues)
        {
            if (luck > share || IsDark(village) || home >= 0 && HasFallen(_plan.Homes[home].House) || !_crowd.Sees(place, 7) || !IsSeen(place)) continue;
            _effects.Hearth(place, _smoking, strong * (1 + 1.6f * (_crowd.Grown - 1)));
        }
    }

    /// <summary>A dog sleeps before its door, goes to the well and back, and is inside before the first shot falls.</summary>
    private void ShowHounds(float delta)
    {
        for (int n = 0; n < _plan!.Hounds.Count; n++)
        {
            LifePlan.Hound dog = _plan.Hounds[n];
            float ease = _villages[dog.Village].Ease;
            if (_moment.Wet || ease < 0.35f || !_crowd.Sees(dog.Bed, 40)) continue;
            // Out, a look around, back, and a long sleep. By the time of the match alone, so it is the same after a jump.
            float way = dog.Way.Length, walk = way / 1.5f, round = 2 * walk + 75, now = (_time + dog.Luck * round) % round;
            bool sleeps = _moment.Dark > 0.5f || IsDark(dog.Village) || now > 2 * walk + 12, looks = now > walk && now < walk + 12;
            float far = sleeps ? 0 : looks ? way : now < walk ? now * 1.5f : Math.Max(0, way - (now - walk - 12) * 1.5f);
            Vector3 place = dog.Way.At(far, out float heading);
            if (!sleeps && !looks && now > walk) heading += Mathf.Pi;
            if (sleeps) heading = dog.Turn;
            if (looks) heading += 1.2f * Mathf.Sin(_time * 0.7f);
            place.Y = _land.HeightAt(place.X, place.Z) - (sleeps ? 0.10f : 0);
            Basis stands = Turned(heading, 1.15f);
            if (sleeps) stands *= Basis.FromScale(new Vector3(1.08f, 0.58f, 1)); // on its belly
            _crowd.Put(LifeKind.Dog, new Transform3D(stands, place), _hide[n * 3 % 5], 0, far * 5, sleeps || looks ? 0 : 0.5f, sleeps ? 0.35f : -0.1f, looks ? 0.1f : 0.02f);
        }
    }
}
