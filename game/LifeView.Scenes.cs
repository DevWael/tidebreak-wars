using Godot;

namespace TidebreakWars.Game;

// Small scenes that one finds by chance: a whale far out, dolphins, seals on the sand, a kite, a painter, a fire in the evening, the keeper of a
// lighthouse. (The wedding boat is one of the boats: LifeView.Traffic.cs.) They follow the time of the match, so a replay shows the same.
public sealed partial class LifeView
{
    private const int Pod = 5; // dolphins that swim together
    private Vector3[] _towers = [];
    private int[] _atFire = []; // how many sit at each fire now
    private int[] _splashed = []; // the last leap or breath of each sight that made foam

    private void BeginScenes()
    {
        _towers = [.. _battle.Lighthouses];
        _atFire = new int[_plan!.Fires.Count];
        _splashed = new int[_plan.Sights.Count * Pod];
    }

    /// <summary>Now and then: whether it is one of the times when this happens.</summary>
    /// <param name="round">After so many seconds it may come again.</param>
    /// <param name="part">For how much of that time it lasts.</param>
    private bool IsTime(float luck, float round, float part) => (_time / round + luck * 7.7f) % 1 < part;

    private void ShowScenes(float delta)
    {
        for (int n = 0; n < _plan!.Sights.Count; n++)
        {
            LifePlan.Sight sight = _plan.Sights[n];
            if (!_crowd.Sees(sight.Place, LifePlan.Wide + 12) || !IsSeen(sight.Place) || _fights.Quiet(sight.Place, _time) < 90 || IsNear(sight.Place, LifePlan.Wide + 16)) continue;
            if (sight.Kind == LifeKind.Whale) ShowWhale(sight, n, delta); else ShowDolphins(sight, n);
        }
        for (int n = 0; n < _atFire.Length; n++)
        {
            Vector3 place = _plan.Fires[n].Place;
            if (_atFire[n] > 0 && _crowd.Sees(place, 8) && IsSeen(place))
            {
                float amount = Math.Min(1, _atFire[n] / 3f);
                _effects.Campfire(place + Vector3.Up * 0.25f, amount, delta);
                Glow(place + Vector3.Up * 1.2f, 13, new Color(1f, 0.52f, 0.20f) * (amount * (0.95f + 0.10f * Mathf.Sin(_time * 11) + 0.07f * Mathf.Sin(_time * 23 + n))));
            }
            _atFire[n] = 0;
        }
        for (int n = 0; n < _towers.Length; n++) ShowKeeper(_towers[n], n);
    }

    /// <summary>It swims around its place, breathes three times, lifts its tail and is gone for minutes.</summary>
    private void ShowWhale(in LifePlan.Sight whale, int number, float delta)
    {
        const float rests = 390, lasts = 96;
        float time = (_time + whale.Luck * rests) % rests, round = whale.Luck * Mathf.Tau + time * 2.2f / LifePlan.Wide;
        if (time > lasts) return;
        Vector3 at = whale.Place + new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * LifePlan.Wide;
        float heading = round + Mathf.Pi / 2, level = _moment.Level;
        int breath = (int)(time / 22);
        float part = (time - breath * 22) / 11; // 0 to 1 while its back is up
        if (breath < 3)
        {
            if (part > 1) return;
            float up = Mathf.Sin(part * Mathf.Pi);
            at.Y = level - 2.2f + 2.0f * up;
            _crowd.Put(LifeKind.Whale, new Transform3D(Turned(heading) * new Basis(Vector3.Right, -0.16f * Mathf.Cos(part * Mathf.Pi)), at), Colors.White);
            Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading));
            if (part is > 0.22f and < 0.50f) _effects.Spout(at with { Y = level + 0.7f } + ahead * 3.5f, delta);
            Foam(number * Pod, (int)((_time + whale.Luck * rests) * 1.6f), at + ahead * 4, 2.4f * up);
        }
        else
        {
            // Last of all the tail.
            float dive = (time - 66) / 9;
            if (dive > 1) return;
            at.Y = level - 2.6f + 3.0f * Mathf.Sin(dive * Mathf.Pi);
            _crowd.Put(LifeKind.Fluke, new Transform3D(Turned(heading, 1.15f) * new Basis(Vector3.Right, 0.75f - 1.0f * dive), at), Colors.White);
            Foam(number * Pod, (int)((_time + whale.Luck * rests) * 1.2f), at, 2.2f);
        }
    }

    /// <summary>Five that leap one after the other.</summary>
    private void ShowDolphins(in LifePlan.Sight pod, int number)
    {
        if (!IsTime(pod.Luck, 260, 0.34f)) return;
        for (int n = 0; n < Pod; n++)
        {
            float clock = _time / 4.4f + n * 0.23f + pod.Luck, part = clock % 1 / 0.42f, round = pod.Luck * Mathf.Tau + (_time * 4.6f - n * 2.7f) / LifePlan.Wide;
            Vector3 at = pod.Place + new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * (LifePlan.Wide + 2.4f * (n * 2 % Pod - 2));
            if (part is > 0.93f and < 1.4f) Foam(number * Pod + n, (int)clock, at, 1.1f);
            if (part > 1) continue;
            at.Y = _moment.Level - 0.9f + 2.9f * Mathf.Sin(part * Mathf.Pi);
            _crowd.Put(LifeKind.Dolphin, new Transform3D(Turned(round + Mathf.Pi / 2, 1.35f) * new Basis(Vector3.Right, -0.95f * Mathf.Cos(part * Mathf.Pi)), at), Colors.White);
        }
    }

    private static readonly Color[] _silk = [new("ffb02e"), new("f2e04a"), new("7fc24a"), new("ff7f3a")]; // of kites: bright, and of no side

    /// <summary>For --times: which scenes one could see now, and where.</summary>
    private string Scenes => string.Concat(Enumerable.Range(0, _boats.Length).Where(n => _plan!.Boats[n].Kind == LifeKind.WeddingBoat).Select(n => { Vector3 at = _plan!.Boats[n].Way.At(_boats[n].Far, out _); return $", wedding at {at.X:F0}, {at.Z:F0}{(_boats[n].Far > 1 ? " under way" : "")}"; })) // no text
        + string.Concat(Enumerable.Range(0, _people.Length).Where(n => _people[n].Doing == Doing.There && _plan!.People[n].Task is LifeTask.Kite or LifeTask.Paint or LifeTask.Fire && _people[n].Doing == Doing.There).Select(n => { Vector3 at = _plan!.People[n].Way.End; return $", {_plan.People[n].Task} at {at.X:F0}, {at.Z:F0}"; }))
        + string.Concat(_towers.Select(t => $", tower at {t.X:F0}, {t.Z:F0}")); // no text

    private void Foam(int which, int moment, Vector3 place, float radius)
    {
        if (_splashed[which] == moment || radius < 0.4f) return;
        _splashed[which] = moment;
        _battle.Trails.Stain(place, radius, true, 80);
    }

    /// <summary>Seals lie where the sea ends, swim when it covers their sand, and slip into it when somebody comes.</summary>
    private void ShowSeals(in LifePlan.Shorebirds herd, int number, float delta, float share)
    {
        ref FlockState it = ref _flocks[number];
        bool first = it.Far == 0;
        if (first) it.Since = 60;
        Vector3 middle = herd.Way.At(it.Far, out _);
        bool afraid = _fear.Quiet(middle, _time) < 50 || IsNear(middle, 26);
        if (afraid) it.Since = 0; else it.Since += delta;
        float wanted = it.Since < 20 ? _moment.Level - 1.1f : Math.Min(_moment.Level + 0.45f, 1.25f), low = 0, high = herd.Way.Length;
        for (int n = 0; n < 12; n++) { float between = (low + high) / 2; if (herd.Way.At(between, out _).Y > wanted) low = between; else high = between; }
        if (first) it.Far = Math.Max(low, 0.01f);
        it.Far = Mathf.MoveToward(it.Far, low, delta * (it.Since < 20 ? 2.6f : 0.45f));
        middle = herd.Way.At(it.Far, out float heading);
        if (!_crowd.Sees(middle, 20)) return;
        var across = new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading));
        for (int n = 0; n < herd.Count * share; n++)
        {
            float luck = Mathf.Abs(Mathf.Sin(n * 12.99f + number * 7.1f)), clock = _time + n * 5.3f + number;
            Vector3 place = herd.Way.At(it.Far + 2.4f * (luck - 0.5f), out _) + across * ((n - herd.Count / 2f) * 2.5f + luck);
            float ground = _land.HeightAt(place.X, place.Z), deep = _moment.Level - ground;
            Basis turn;
            if (deep > 0.45f)
            {
                // Only the head looks out, and now and then it is under water.
                float dives = Mathf.SmoothStep(0.55f, 0.75f, Mathf.Sin(clock * 0.21f)) + (it.Since < 12 ? 1 : 0);
                place.Y = Math.Max(ground, _moment.Level - 0.95f + 0.05f * Mathf.Sin(clock * 1.1f) - 0.8f * Math.Min(1, dives));
                turn = Turned(heading + luck * 5 + clock * 0.03f, 1.3f) * new Basis(Vector3.Right, -0.95f);
            }
            else
            {
                place.Y = ground;
                bool flees = it.Since < 20, rolls = !flees && luck > 0.62f;
                float hop = flees ? 0.16f * Math.Abs(Mathf.Sin(clock * 6)) : 0.10f * Mathf.SmoothStep(0.7f, 0.9f, Mathf.Sin(clock * 0.33f));
                turn = OnSlope(place, flees ? heading : heading + 2.6f * (luck - 0.5f), 0.7f).Scaled(Vector3.One * 1.3f) * new Basis(Vector3.Right, -hop) * new Basis(Vector3.Back, rolls ? 1.0f + 0.05f * Mathf.Sin(clock * 0.5f) : 0);
                if (rolls) place.Y += 0.12f;
            }
            _crowd.Put(LifeKind.Seal, new Transform3D(turn, place), _wool[n % 3].Lerp(_hide[(n + number) % 5], 0.7f));
        }
    }

    /// <summary>He comes out of the lamp room, walks around his tower, looks at the sea twice, and goes in again.</summary>
    private void ShowKeeper(Vector3 tower, int number)
    {
        float luck = number * 0.37f % 1, clock = (_time + luck * 170) % 170;
        if (clock > 74 || _moment.Wet || !_crowd.Sees(tower + Vector3.Up * 16, 4) || !IsSeen(tower) || _fear.Quiet(tower, _time) < Calm) return;
        float outside = Mathf.SmoothStep(0, 3, clock) * Mathf.SmoothStep(74, 71, clock), walks = Math.Clamp(clock - 3, 0, 14) + Math.Clamp(clock - 37, 0, 14), round = -1.6f + walks * 0.115f; // over the side of the sea that one looks at from the south
        bool stands = clock is > 17 and < 37 or > 51 and < 71;
        Vector3 at = tower + new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * (1.5f + 1.4f * outside) + Vector3.Up * 16;
        bool waves = stands && IsNear(tower, 45) && clock is > 22 and < 30;
        _crowd.Put(LifeKind.Fisher, new Transform3D(Turned(stands ? round : round + Mathf.Pi / 2, Tall), at), new Color("c8b48a"), 0, waves ? _time * 9 : walks * 4, stands ? 0 : 0.4f, waves ? 2.3f : stands ? 0.9f : 0, waves ? 0.6f : 0.02f); // with no work at all he would carry a catch
        if (_moment.Dark > 0.3f) Glow(at + Vector3.Up, 4, Lantern * 0.5f);
    }

    /// <summary>What is around those who do something special: the kite and its line, the easel, the fire.</summary>
    private void Accompany(in LifePlan.Person who, ref Vector3 place, ref float heading, ref float lift, ref float work, ref float phase, ref float stride, float clock)
    {
        switch (who.Task)
        {
            case LifeTask.Kite:
            {
                float wind = 1.22f + 0.2f * (who.Luck - 0.5f); // as the smoke drifts: Effects.Wind
                heading = wind + 0.15f * Mathf.Sin(clock * 0.4f);
                (lift, work, phase) = (2.0f, 0.25f, clock * 1.7f);
                place += new Vector3(Mathf.Sin(clock * 0.17f), 0, Mathf.Cos(clock * 0.13f)) * 1.6f; // a few steps to and fro
                stride = 0.18f;
                float swing = 0.32f * Mathf.Sin(clock * 0.9f) + 0.14f * Mathf.Sin(clock * 2.3f), far = 10.5f, high = 10 + 1.4f * Mathf.Sin(clock * 0.63f);
                float ground = _land.HeightAt(place.X, place.Z);
                Vector3 hand = place with { Y = ground + 1.55f * _crowd.Grown }, kite = place with { Y = ground + high } + new Vector3(Mathf.Sin(wind + swing), 0, Mathf.Cos(wind + swing)) * far;
                _crowd.Put(LifeKind.Kite, new Transform3D(Turned(wind + swing * 0.6f, 2.3f * _crowd.Grown) * new Basis(Vector3.Right, 0.95f) * new Basis(Vector3.Back, -swing * 1.3f), kite), _silk[(int)(who.Luck * 97) % 4]);
                Vector3 line = kite - hand, side = line.Cross(Vector3.Up).Normalized();
                _crowd.Put(LifeKind.KiteLine, new Transform3D(new Basis(side * _crowd.Grown, side.Cross(line), line), hand), Colors.White);
                break;
            }
            case LifeTask.Paint:
            {
                // He looks at the water, which lies where the ground goes down.
                Vector3 lean = _land.NormalAt(place.X, place.Z, 9);
                heading = Mathf.Atan2(lean.X, lean.Z);
                bool paints = Mathf.Sin(clock * 0.37f) > -0.4f;
                (lift, work, phase, stride) = (paints ? 0.95f : 0.2f, paints ? 0.22f : 0, clock * 4.4f, 0);
                Vector3 easel = place + new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * 1.15f * _crowd.Grown;
                easel.Y = _land.HeightAt(easel.X, easel.Z);
                _crowd.Put(LifeKind.Easel, new Transform3D(Turned(heading + Mathf.Pi - 0.35f, Tall * _crowd.Grown), easel), Colors.White);
                break;
            }
            case LifeTask.Fire:
            {
                int village = who.Village, fire = _plan!.Fires.FindIndex(f => f.Village == village);
                if (fire < 0) break;
                Vector3 to = _plan.Fires[fire].Place - place;
                heading = Mathf.Atan2(to.X, to.Z);
                // Two dance, the others clap or tell stories.
                if (who.Luck > 0.6f) { heading += Mathf.Sin(clock * 0.9f) * 1.4f; (lift, work, phase, stride) = (1.9f + 0.5f * Mathf.Sin(clock * 1.8f), 0.4f, clock * 5.2f, 0.28f); }
                else if (Mathf.Sin(clock * 0.31f) > 0) (lift, work, phase, stride) = (0.95f, 0.3f, clock * 6.5f, 0);
                else (lift, work, phase, stride) = (0.45f, 0.35f, clock * 2.6f, 0);
                break;
            }
        }
    }
}
