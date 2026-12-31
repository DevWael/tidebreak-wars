using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The great moments of a match, each with a breath before, a blow, and something that stays: docs/great-moments.md. Only for the eye.
// What belongs to a big weapon is in its own file (StrikeLook.cs); here is what happens to the sea, giants, main buildings and airships.
public partial class Battle
{
    private sealed class GreatMoments
    {
        public readonly List<(double When, Action Act)> Next = [];              // what is still to come of a blow that has begun, by the clock of the match
        public readonly List<(Vector3 Place, float Size, double From, float Lasts)> Fires = [];
        public TidePhase Phase = TidePhase.Ebb;
        public double Turned = -1000;                                           // when the sea was full, by the same clock
        public readonly List<(Vector3 Place, double From, double Until, float Deep)> Dusks = [];
        public float Drift;                                                     // how far the wall of sand was when it last let sand fall
        public Vector2 Torn;                                                    // and where the whirlwind last tore the ground
        public int[][]? Burnt;                                                  // from before this battle was built, until it has a ground to lie on
        public TideWall? Wall;                                                  // the last wave of the sea
        public bool Walled;
        public bool Looked, Knows, Broke, Scared;
    }

    private readonly GreatMoments _great = new();

    private void Soon(double seconds, Action act) => _great.Next.Add((_clock + seconds, act));

    private void DrawGreat(float delta)
    {
        if (!_great.Looked) { _great.Looked = true; LayBurnt(); }
        if (_great.Burnt is { } before) { _great.Burnt = null; if (StrikeMarks.Fit(before)) Strikes.Marks.Know(before); }
        for (int n = 0; n < _great.Next.Count; n++)
        {
            if (_great.Next[n].When > _clock) continue;
            Action act = _great.Next[n].Act;
            _great.Next.RemoveAt(n--);
            act();
        }
        for (int n = _great.Fires.Count - 1; n >= 0; n--)
        {
            (Vector3 place, float size, double from, float lasts) = _great.Fires[n];
            float age = (float)(_clock - from);
            if (age > lasts || age < -60) { _great.Fires.RemoveAt(n); continue; }
            if (age > 0 && place.Y > WaterLevel - 0.5f) _effects.Burn(place, Mathf.SmoothStep(lasts, lasts * 0.5f, age), delta * size);
        }
        RaiseSea(delta);
        LeaveTracks();
        DrawWakers(delta);
        WarnOfGreat(delta);
        float dusk = 0;
        for (int n = _great.Dusks.Count - 1; n >= 0; n--)
        {
            (Vector3 place, double from, double until, float deep) = _great.Dusks[n];
            if (_clock > until + 1.5 || _clock < from - 60) { _great.Dusks.RemoveAt(n); continue; }
            float now = Mathf.SmoothStep(0, 1, (float)((_clock - from) / Math.Max(0.1, (until - from) * 0.8))) * Mathf.SmoothStep(1.5f, 0, (float)(_clock - until));
            dusk = Math.Max(dusk, deep * now * Mathf.Clamp(1.4f - place.DistanceTo(_focus) / 200, 0, 1));
        }
        Strikes.Dusk = dusk;
    }

    /// <summary>The breath before a blow: it gets darker around the place until then.</summary>
    private void Darken(Vector3 place, double wait, double lasts, float deep) => _great.Dusks.Add((place, _clock + wait, _clock + wait + lasts, deep));

    /// <summary>A place that burns on, and dies down slowly.</summary>
    private void KeepBurning(Vector3 place, float size, float lasts, double wait = 0) { if (_great.Fires.Count < 40) _great.Fires.Add((place, size, _clock + wait, lasts)); }

    private void BurnGround(Vector3 place, float size, float hot = 1) { if (BedAt(place.X, place.Z) > WaterLevel - 0.3f) Strikes.Marks.Blast(place, size, Now.Tick / (float)Tide.TicksPerSecond, hot); }

    // ---- The sea ----

    /// <summary>
    /// How high the sea is drawn, in m. It is the sea of the rules, except in the last seconds before it is full: then it draws back from the shores first, the
    /// flats lie bare and wet, and it comes back with the great wave. Only for the eye, and by the tick alone, so ships, docks and every replay agree about it.
    /// </summary>
    internal static float SeaAt(SeaClock tides, int tick) => tides.Level(tick) / 1000f - DrawnBack(tides, tick);

    private static float DrawnBack(SeaClock tides, int tick)
    {
        const float most = 1.7f;
        if (tides.Still || tides.Phase(tick) != TidePhase.Rising) return 0;
        float left = tides.TicksUntil(TidePhase.Flood, tick) / (float)Tide.TicksPerSecond;
        return left > 24 ? 0 : most * Mathf.SmoothStep(24, 13, left) * Mathf.SmoothStep(0.2f, 7, left);
    }

    /// <summary>
    /// The sea does not only get deeper: rollers run in over the flats as long as it rises, and with the last of them it breaks on every shore at once,
    /// in the moment in which it is full.
    /// </summary>
    private void RaiseSea(float delta)
    {
        const float runs = 13; // seconds that the last great wave needs from the deep to the shore
        TidePhase phase = Tides.Phase(Now.Tick);
        if (!_great.Knows) (_great.Knows, _great.Phase) = (true, phase);
        if (phase != _great.Phase)
        {
            if (phase == TidePhase.Flood && _great.Phase == TidePhase.Rising) _great.Turned = _clock;
            _great.Phase = phase;
            _great.Broke = _great.Scared = _great.Walled = false;
        }
        float rush = 0, wave = -9;
        if (!Tides.Still)
        {
            float full = (float)(_clock - _great.Turned);
            if (phase == TidePhase.Rising)
            {
                float left = Tides.TicksUntil(TidePhase.Flood, Now.Tick) / (float)Tide.TicksPerSecond, high = Mathf.Clamp(WaterLevel / 0.5f, 0, 1);
                rush = Mathf.Max(0.48f * high, Mathf.SmoothStep(28, 9, left));
                rush *= 1 - 0.45f * DrawnBack(Tides, Now.Tick) * Mathf.SmoothStep(8, 13, left); // the breath before it: no roller comes in
                if (left < runs) wave = 3.3f * left / runs;
                if (left < TideWall.Runs && left > 4 && !_great.Walled) { _great.Walled = true; BuildWall(left); }
                if (left < 1.4f && !_great.Broke) { _great.Broke = true; WaveStrikes(left); if (NearestShore() is { } shore) _sounds.PlayAt("wave", shore, softer: 2, rest: 20); }
            }
            else if (phase == TidePhase.Flood && full is >= 0 and < 40) (rush, wave) = (Mathf.SmoothStep(40, 3, full), full < 16 ? -0.22f * full : -9);
            if (!_great.Scared && phase == TidePhase.Flood && full is >= 0 and < 2) { _great.Scared = true; _seaLife.Scare(_focus); }
        }
        if (_great.Wall is { } wall && !wall.Show(_clock, WaterLevel, Now, _effects, _plumes, delta)) { wall.QueueFree(); _great.Wall = null; }
        // It runs up the shore, falls back, and comes twice more, each time less. What it has reached is wet and dark for a minute, with weed and wood along its edge.
        const float Highest = 0.85f;
        float up = phase == TidePhase.Flood && !Tides.Still ? (float)(_clock - _great.Turned) + 0.9f : phase == TidePhase.Rising && wave > -5 && wave < 0.25f ? 0.9f - wave / 3.3f * runs : -1;
        float Surge(float from, float part) => up < from ? 0 : part * Mathf.SmoothStep(-0.3f, 2.2f, up - from) * Mathf.SmoothStep(8.5f, 2.4f, up - from);
        _terrain.RunUp = Highest * Math.Max(Surge(0, 1), Math.Max(Surge(9, 0.55f), Surge(17, 0.35f)));
        (_terrain.Swept, _terrain.Fresh) = up < 0 ? (0, 0) : (Highest * Mathf.SmoothStep(-0.3f, 2.2f, up), Mathf.SmoothStep(85, 45, up));
        if (up < 0 && DrawnBack(Tides, Now.Tick) is > 0 and var bare) (_terrain.Swept, _terrain.Fresh) = (bare, 1); // what it leaves is wet
        _terrain.Rush = rush;
        _terrain.LastWave = wave;
        const float fastest = 0.045f; // m in a second
        _terrain.Race = Tides.Still ? 0 : Math.Clamp((Tides.Level(Now.Tick + Tide.TicksPerSecond) - Tides.Level(Now.Tick)) / 1000f / fastest, -1, 1);
        float moves = phase is TidePhase.Rising or TidePhase.Falling && !Tides.Still ? (Tides.At(Now.Tick) - (phase == TidePhase.Rising ? Tide.RisingAt : Tide.FallingAt)) / (float)Tide.TicksPerSecond : 0;
        _terrain.TurnedTide = Mathf.SmoothStep(0, 12, moves) * Mathf.SmoothStep(80, 40, moves);
        _seaLife.Breaks = phase == TidePhase.Flood && !Tides.Still ? (float)(_clock - _great.Turned) : -1;
    }

    /// <summary>The great wave comes to the shore next to the view, straight from where the sea is deepest. There is none where the player sees no shore.</summary>
    private void BuildWall(float left)
    {
        float full = Tides.Level(Now.Tick + (int)(left * Tide.TicksPerSecond) - 1) / 1000f; // the sea has drawn back now
        if (NearestShore(full) is not { } shore) return;
        var inland = Vector3.Zero;
        for (int n = 0; n < 24; n++)
        {
            var way = new Vector3(Mathf.Sin(n * Mathf.Tau / 24), 0, Mathf.Cos(n * Mathf.Tau / 24));
            foreach (float far in (ReadOnlySpan<float>)[25, 50, 80, 110]) inland += way * Math.Clamp(BedAt(shore.X + way.X * far, shore.Z + way.Z * far) - full, -4, 1.5f);
        }
        if (inland.Length() < 6) return; // water or land on all sides
        inland = inland.Normalized();
        Vector3 deep = shore - inland * 70;
        if (BedAt(deep.X, deep.Z) > full - 1) return;
        _great.Wall?.QueueFree();
        AddChild(_great.Wall = new TideWall(_terrain, shore, inland, _clock + left, Tides.Level(Now.Tick + (int)(left * Tide.TicksPerSecond) - 1) / 1000f));
    }

    /// <summary>The last wave strikes: the sea stands up along the shores around the view, throws earth and driftwood on land, and what it has reached stays wet and brown.</summary>
    private void WaveStrikes(float wait)
    {
        const float near = 170, step = 15;
        float full = WaterLevel;
        int columns = 0, wood = 0;
        for (float x = -near; x <= near; x += step)
            for (float z = -near; z <= near; z += step)
            {
                Vector3 at = _focus + new Vector3(x + _plumes.Any(-6, 6), 0, z + _plumes.Any(-6, 6));
                if (at.X < 0 || at.Z < 0 || at.X > _terrain.Land.MapWide || at.Z > _terrain.Land.MapHigh || !Now.Knows(at)) continue;
                float bed = BedAt(at.X, at.Z) - full;
                if (bed is < -0.7f or > 1.1f) continue;
                at.Y = full;
                double late = wait + _plumes.Any(-0.2f, 0.9f);
                if (columns < 46 && bed < 0.4f)
                {
                    columns++;
                    float size = _plumes.Any(2.2f, 4.2f);
                    Soon(late, () => { _plumes.Column(at, size); _plumes.Scatter(at + Vector3.Up, 3, 7, 3, new Color(0.17f, 0.12f, 0.07f), 0.7f); });
                }
                if (wood < 40 && bed is > 0.3f and < 1f)
                {
                    // Driftwood, and now and then a pale board: it lies there for a minute.
                    wood++;
                    Vector3 lies = at with { Y = full + bed + 1.5f };
                    Soon(late + 0.5, () => { for (int n = 0; n < 2; n++) _plumes.Chip(lies + new Vector3(_plumes.Any(-3, 3), n, _plumes.Any(-3, 3)), new Vector3(_plumes.Any(-1.5f, 1.5f), 2, _plumes.Any(-1.5f, 1.5f)), new Vector3(_plumes.Any(1.6f, 3.4f), 0.3f, 0.36f), n == 0 ? new Color(0.13f, 0.09f, 0.055f) : new Color(0.33f, 0.27f, 0.19f), 65); });
                }
            }
        if (columns > 4) Soon(wait, () => { Quake(_focus, 0.45f); });
    }

    /// <summary>The edge of the water that is next to the middle of the view, or null when the player looks at dry land or the open sea.</summary>
    private Vector3? NearestShore(float? level = null)
    {
        for (float far = 0; far <= 90; far += 15)
            for (int n = 0; n < 8; n++)
            {
                Vector3 at = _focus + new Vector3(Mathf.Sin(n * Mathf.Pi / 4), 0, Mathf.Cos(n * Mathf.Pi / 4)) * far;
                if (Math.Abs(BedAt(at.X, at.Z) - (level ?? WaterLevel)) < 1) return at with { Y = level ?? WaterLevel };
            }
        return null;
    }

    /// <summary>A moment of a replay begins: what was burnt before it is black, and gone as far as the sea has come since.</summary>
    private void LayBurnt()
    {
        if (Replay is not { } show || Now.Tick < 40) return;
        var places = show.Burnt.Until(Now.Tick - 2).ToList();
        foreach (WreckView giant in Now.Lying)
            for (int n = 0; n < 2; n++)
            {
                Vector3 at = giant.Place + giant.Fall * (GiantPlan.Of(Match.World.Types[giant.Type]).Long / 1000f) * (0.25f + 0.5f * n);
                places.Add(new BurntList.Place(Now.Tick - 1200, (int)(at.X * 1000), (int)(at.Z * 1000), 46, 0.9f));
            }
        foreach (BurntList.Place p in places.TakeLast(Past.MostBurnt))
        {
            float bed = BedAt(p.X / 1000f, p.Y / 1000f), washed = -100;
            if (bed <= Tides.Level(p.Tick) / 1000f - 0.3f) continue; // it fell into the sea
            for (int tick = p.Tick; tick < Now.Tick; tick += 100) washed = Math.Max(washed, Tides.Level(tick) / 1000f);
            Strikes.Marks.Blast(new Vector3(p.X / 1000f, 0, p.Y / 1000f), p.Size, p.Tick / (float)Tide.TicksPerSecond, p.Hot, washed);
        }
    }

    // ---- Storms ----

    /// <summary>A wall of sand leaves drifts on everything it has gone over, and a whirlwind a torn, wet track.</summary>
    private void LeaveTracks()
    {
        if (_wild == null) return;
        float now = Now.Tick / (float)Tide.TicksPerSecond;
        if (_wild.WallAt(Now.Tick) is var (goes, front, _) && Math.Abs(front - _great.Drift) > 24)
        {
            bool goesOn = front > _great.Drift && front - _great.Drift < 60;
            _great.Drift = front;
            Vector2 side = goes.Orthogonal(), focus = new(_focus.X, _focus.Z);
            if (goesOn && Math.Abs(front - 34 - focus.Dot(goes)) < 230)
                for (float off = -200; off <= 200; off += 36)
                {
                    Vector2 at = goes * (front - 34 + GD.Randf() * 16) + side * (focus.Dot(side) + off + GD.Randf() * 24);
                    if (BedAt(at.X, at.Y) > WaterLevel) Strikes.Marks.Burn(StrikeMarks.Kind.Sand, new Vector3(at.X, 0, at.Y), 15 + 9 * GD.Randf(), now, 110);
                }
        }
        if (Upheaval is not { Kind: WildKind.Whirl } whirl || Now.Tick < whirl.From || Now.Tick > whirl.Until) return;
        (int x, int y) = whirl.At(Now.Tick);
        var foot = new Vector2(x / 1000f, y / 1000f);
        if (foot.DistanceTo(_great.Torn) < 8) return;
        _great.Torn = foot;
        var place = new Vector3(foot.X, WaterLevel, foot.Y);
        if (BedAt(foot.X, foot.Y) > WaterLevel - 0.2f) Strikes.Marks.Burn(StrikeMarks.Kind.Mud, place, 15 + 5 * GD.Randf(), now, 100);
        else WaterMarks.Foam(place, 15, 34);
        // What it carried falls out of it, and floats or lies there.
        _plumes.Scatter(On(place) + Vector3.Up * 24, 12, 9, 5, new Color(0.20f, 0.14f, 0.08f), 0.9f);
    }

    // ---- A main building ----

    /// <summary>The heart of a base goes: first it burns out from inside, one floor after the other, while its storeys sink into each other, and what is left of it goes up at once.</summary>
    private void HeartFalls(Vector3 foot, float wide, float high, bool wet, double last)
    {
        double blast = Math.Max(0.3, last - 0.95);
        Darken(foot, blast - 0.9, 1.0, 0.62f);
        for (int k = 0; k < 6; k++)
        {
            int n = k;
            float turn = n * 2.4f, off = wide * (0.25f + 0.45f * (n % 3) / 2);
            Vector3 at = foot + new Vector3(Mathf.Sin(turn) * off, high * (0.15f + 0.11f * n), Mathf.Cos(turn) * off);
            // Small, or their smoke would hide how it falls.
            Soon(last * (0.03 + 0.12 * n), () => { _effects.Burst(at); _plumes.Ball(at, 1.5f); _plumes.Shards(n % 2 == 0 ? Plumes.Form.Plate : Plumes.Form.Beam, at, 2, 14, 5, new Color(0.13f, 0.11f, 0.10f), 1.5f, 1); });
        }
        // Its heart goes up while it is half way down: one sees the tower against the fire, and it breaks apart in it.
        Soon(blast, () =>
        {
            Vector3 heart = foot + Vector3.Up * high * 0.3f;
            _effects.Explode(heart, 2.9f);
            _effects.Glow(heart + Vector3.Up * 4, 40, new Color(0.45f, 0.26f, 0.11f), 0.25f);
            for (int n = 0; n < 5; n++) _plumes.Ball(heart + new Vector3(Mathf.Sin(n * 1.26f) * wide * 0.42f, n % 2 * high * 0.12f, Mathf.Cos(n * 1.26f) * wide * 0.42f), 3.4f, 0.05f + 0.09f * n);
            _plumes.Ball(heart + Vector3.Up * high * 0.35f, 6.5f, 0.12f);
            // The ground under the whole base breaks, and a wall of dust runs out between the houses.
            Vector3 low = foot with { Y = Math.Max(foot.Y, WaterLevel) };
            if (!wet) Strikes.Marks.Burn(StrikeMarks.Kind.Rift, foot, wide * 3.6f, Now.Tick / (float)Tide.TicksPerSecond - 3, 130);
            Skirt(low, wide * 2.6f, new Color(0.47f, 0.40f, 0.32f, 0.42f), 0.05f, 40);
            for (int n = 0; n < 8; n++) _effects.Fling(heart, 40);
            // It stands over the whole base as a tower of fire, and throws burning beams over the roofs.
            for (int n = 0; n < 7; n++) _plumes.Puff(Plumes.Of.Blast, heart + new Vector3(3 * Mathf.Sin(n * 2.4f), 5 * n, 3 * Mathf.Cos(n * 2.4f)), Vector3.Up * (11 + 6.5f * n), 15f - 0.9f * n, 3, 2.8f + 0.3f * n, Plumes.Soot with { A = 1 }, 2, 0.06f * n);
            for (int n = 0; n < 12; n++)
            {
                float turn = n * 2.4f + foot.X, far = wide * 1.4f + 5.5f * n;
                _slag.Add((heart, On(foot + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far), _clock + 0.05 * n, 1.7f + 0.07f * n));
            }
            Shock.Send(foot with { Y = Math.Max(foot.Y, WaterLevel) }, 0.8f, !wet);
            Quake(foot, 1.3f);
        });
        Soon(last, () =>
        {
            Vector3 heart = foot + Vector3.Up * 4, ground = foot with { Y = Math.Max(foot.Y, WaterLevel) };
            _effects.Hammer(ground, 1.5f, wet);
            Skirt(ground, wide * 1.5f, new Color(0.44f, 0.38f, 0.31f, 0.26f), 0, 26);
            _plumes.Shards(Plumes.Form.Plate, heart, wide * 0.5f, 26, 14, new Color(0.13f, 0.11f, 0.10f), 1.9f, 1, 0, 60);
            _plumes.Shards(Plumes.Form.Beam, heart, wide * 0.5f, 24, 10, new Color(0.11f, 0.08f, 0.07f), 2.2f, 1, 0, 60);
            _plumes.Shards(Plumes.Form.Slab, heart, wide * 0.5f, 18, 14, new Color(0.34f, 0.29f, 0.25f), 1.8f, 0.3f, 0, 60);
            for (int n = 0; n < 5; n++) _effects.Fling(heart, 44);
            _sounds.PlayAt("giant_down", foot, softer: -1);
            Quake(foot, 1.5f);
            _terrain.Scenery?.Fell(foot, wide * 3.4f, true, 0.5f);
            BurnGround(foot, wide * 2.9f, 0.12f);
            if (wet) return;
            // A black column that everybody sees for a minute.
            _plumes.Pillar(foot + new Vector3(2, 4, -wide * 0.4f), 8.5f, 75, 0.95f, 1.6f, 12);
            for (int n = 0; n < 7; n++) _plumes.Fire(foot + new Vector3(Mathf.Sin(n * 2.4f) * wide * (0.2f + 0.10f * n), 1.6f, Mathf.Cos(n * 2.4f) * wide * (0.2f + 0.10f * n)), 1.4f + 0.35f * (n % 4), 34 + 5 * n, 1, 0.4f);
        });
    }

    /// <summary>One sees it coming: a main building that is nearly lost burns out of its windows, and a dock in which a giant is nearly ready steams and trembles.</summary>
    private void WarnOfGreat(float delta)
    {
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Fixed) continue;
            Role role = Match.World.Types[Now.Type[i]].Role;
            if (role is not (Role.Command or Role.GiantDock)) continue;
            Vector3 at = PlaceOf(i);
            if (at.DistanceTo(_focus) > 400 || !Now.Knows(at)) continue;
            if (role == Role.Command && Now.Health[i] < 0.4f)
            {
                float bad = 1 - Now.Health[i] / 0.4f;
                for (int n = 0; n < 2 + (int)(bad * 5); n++) _effects.Burn(at + new Vector3(Mathf.Sin(n * 2.4f) * 7, 4 + 2.2f * n, Mathf.Cos(n * 2.4f) * 7), 1, delta * (1.2f + 1.5f * bad));
            }
            else if (role == Role.GiantDock && Now.Grows[i] > 0.8f && _plumes.Any(0, 1) < delta * 7)
            {
                float turn = _plumes.Any(0, Mathf.Tau);
                var out_ = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                for (int n = 0; n < 3; n++) _plumes.Puff(Plumes.Of.Smoke, at + out_ * 16 + Vector3.Up * 2, out_ * 12 + Vector3.Up * (5 + 5 * n), 3.2f, 3.0f, 3.4f, new Color(0.80f, 0.83f, 0.85f, 0.65f), 2);
                Quake(at, 0.12f);
            }
        }
    }

    // ---- An airship ----

    /// <summary>The gas in its hull burns from one end to the other.</summary>
    private void HullBursts(UnitType type, Vector3 spot, float heading)
    {
        float half = UnitModels.LengthOf(type) * 0.42f;
        var ahead = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        _effects.Explode(spot + ahead * half * 0.6f, 2.1f);
        _effects.Glow(spot, 34, new Color(0.8f, 0.42f, 0.16f), 0.6f);
        for (int n = 0; n < 7; n++) _plumes.Ball(spot + ahead * half * (1 - n / 3f) + Vector3.Up * 2, 3.8f, 0.09f * n);
        _plumes.Scatter(spot, half * 0.6f, 14, 26, new Color(0.16f, 0.12f, 0.09f), 0.6f, hot: 1);
    }

    /// <summary>As long as it falls, flames stand along all of it and leave a trail down the sky.</summary>
    private void HullBurns(UnitType type, Vector3 heart, Vector3 ahead, float delta)
    {
        float half = UnitModels.LengthOf(type) * 0.42f;
        for (int n = -2; n <= 2; n++) _effects.Burn(heart + ahead * half * n / 2f + Vector3.Up * 2, 1, delta * 5, who: 53 + n);
        if (_plumes.Any(0, 1) < delta * 16) _plumes.Ball(heart + ahead * half * _plumes.Any(-1, 1) + Vector3.Up * 2, 2.9f);
    }

    /// <summary>It strikes with all of its length, and lies there and burns.</summary>
    private void HullStrikes(UnitType type, Vector3 at, Vector3 ahead, bool wet)
    {
        float half = UnitModels.LengthOf(type) * 0.45f;
        for (int n = -2; n <= 2; n++)
        {
            Vector3 place = at + ahead * half * n / 2f;
            float late = 0.08f * (2 - n); // its nose is there first
            place.Y = Math.Max(BedAt(place.X, place.Z), WaterLevel);
            Soon(late, () =>
            {
                _effects.Explode(place + Vector3.Up * 1.5f, 2.2f);
                if (wet) { _plumes.Column(place, 4.2f); WaterMarks.Foam(place, 9, 7); return; }
                _plumes.Ball(place + Vector3.Up * 2, 5.2f);
                KeepBurning(place + Vector3.Up * 1.2f, 3.2f, 30, 0.2);
            });
        }
        Vector3 ground = at with { Y = Math.Max(BedAt(at.X, at.Z), WaterLevel) };
        _effects.Hammer(ground, 1.15f, wet);
        _plumes.Roll(ground, half * 1.7f, wet ? Plumes.Foam with { A = 0.5f } : new Color(0.38f, 0.31f, 0.24f, 0.55f), 0, 44);
        _plumes.Scatter(ground + Vector3.Up * 2, half * 0.5f, 21, 30, new Color(0.13f, 0.11f, 0.10f), 0.7f, hot: 1);
        _sounds.PlayAt("breaks", ground, Weight.Big);
        Quake(ground, 1.1f);
        Shock.Send(ground, 0.45f);
        // The gas that is left runs burning over the ground on both sides, and stands up as one sheet of fire.
        Vector3 beside = Vector3.Up.Cross(ahead);
        for (int n = 0; n < 14; n++)
        {
            float along = (n % 7 - 3) / 3f, side = n < 7 ? 1 : -1;
            _plumes.Puff(Plumes.Of.Fire, ground + ahead * half * along + Vector3.Up * 1.5f, beside * side * _plumes.Any(13, 22) + Vector3.Up * _plumes.Any(2, 7), 6.5f, 9, _plumes.Any(0.9f, 1.4f), Colors.White, 2, 0.05f + 0.10f * (1 + along), brake: 1.4f);
        }
        for (int n = 0; n < 6; n++) _plumes.Puff(Plumes.Of.Blast, ground + ahead * half * (n / 2.5f - 1) + Vector3.Up * 4, Vector3.Up * (14 + 5 * (n % 3)), 11, 2, 2.6f, Plumes.Soot with { A = 1 }, 2, 0.12f + 0.05f * n);
        for (int n = 0; n < 9; n++) { float turn = n * 2.4f + at.X; _slag.Add((ground + Vector3.Up * 6, On(ground + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * (20 + 4.5f * n)), _clock + 0.05 * n, 1.5f + 0.07f * n)); }
        if (!wet) Strikes.Marks.Burn(StrikeMarks.Kind.Rift, ground, half * 2.6f, Now.Tick / (float)Tide.TicksPerSecond - 3, 70);
        _terrain.Scenery?.Fell(ground, half * 2, true, 0.5f);
        BurnGround(ground, half * 3.2f, 0.15f);
        if (!wet) for (int n = 0; n < 7; n++) _plumes.Puff(Plumes.Of.Smoke, ground + ahead * half * _plumes.Any(-0.6f, 0.6f) + Vector3.Up * 3, new Vector3(_plumes.Any(-1, 1), 6, _plumes.Any(-1, 1)), 2.6f, 1.9f, _plumes.Any(6, 8), Plumes.Soot with { A = 0.7f }, 3, 0.4f + n * 0.9f, burns: 26);
    }

    // ---- Giants ----

    /// <summary>It wakes: steam bursts out of the dock on all sides, the ground feels it stand up, and with its first look it shows what it is.</summary>
    private void Awakes(int unit, UnitType type)
    {
        bool slender = type.Army == "nato";
        Vector3 At() => On(Now.Place[unit]);
        bool Lives() => unit < Now.Count && Now.Alive[unit] && Now.Kind[unit] != Mover.Fixed;
        Color steam = slender ? new Color(0.80f, 0.86f, 0.90f, 0.62f) : new Color(0.52f, 0.46f, 0.42f, 0.62f);
        // The ground cracks before it moves. Around a furnace light comes out of the cracks.
        Strikes.Marks.Burn(slender ? StrikeMarks.Kind.Frost : StrikeMarks.Kind.Rift, At(), slender ? 74 : 62, Now.Tick / (float)Tide.TicksPerSecond, slender ? 110 : 170);
        Glimmers(At(), 66, slender ? Cool * 0.7f : Steam * 1.2f, slender ? 20 : 80);
        Darken(At(), 0.2, slender ? 5.2 : 8.6, slender ? 0.6f : 0.85f);
        Scatters(0.4, 9);
        for (int n = 0; n < 4; n++)
        {
            int blow = n;
            Soon(0.9 + 0.95 * n, () =>
            {
                if (!Lives()) return;
                _plumes.Roll(At() + Vector3.Up, 15 + 2.5f * blow, steam, 0, 25);
                for (int k = 0; k < 6; k++) { float turn = k * Mathf.Tau / 6 + blow; _plumes.Puff(Plumes.Of.Smoke, At() + new Vector3(Mathf.Sin(turn) * 10, 3, Mathf.Cos(turn) * 10), new Vector3(Mathf.Sin(turn) * 3, 17, Mathf.Cos(turn) * 3), 2.4f, 2.3f, _plumes.Any(2.6f, 3.8f), steam, 2); }
                // One of them stands in water, which runs out of the dock; in the other a furnace burns.
                if (slender) for (int k = 0; k < 5; k++) { float turn = k * Mathf.Tau / 5 + blow * 0.6f; _plumes.Column(At() + new Vector3(Mathf.Sin(turn) * 15, 0, Mathf.Cos(turn) * 15), 2.6f + 0.5f * blow, 0.1f * k); }
                else for (int k = 0; k < 5; k++) { float turn = k * Mathf.Tau / 5 + blow * 0.6f; Vector3 vent = At() + new Vector3(Mathf.Sin(turn) * 13, 2, Mathf.Cos(turn) * 13); _plumes.Ball(vent, 3.0f + 0.7f * blow, 0.08f * k); _plumes.Scatter(vent, 1, 13, 5, new Color(0.12f, 0.08f, 0.05f), 0.4f, hot: 1); }
                Quake(At(), 0.22f + 0.08f * blow);
            });
        }
        void Scatters(double wait, int count) => Soon(wait, () => { if (Lives()) for (int k = 0; k < 4; k++) _plumes.Scatter(At() + new Vector3(Mathf.Sin(k * 1.57f) * 14, 1, Mathf.Cos(k * 1.57f) * 14), 4, 15, count / 4 + 1, new Color(0.17f, 0.12f, 0.07f), 0.75f); });
        // Its weight comes onto its feet.
        Soon(5.6, () =>
        {
            if (!Lives()) return;
            _plumes.Roll(At(), 29, new Color(0.42f, 0.36f, 0.28f, 0.58f), 0, 34);
            Scatters(0, 34);
            _terrain.Scenery?.Fell(At(), 44, !slender, 0.6f);
            // What was built over it flies apart.
            _plumes.Shards(Plumes.Form.Slab, At() + Vector3.Up * 4, 13, 11, 14, new Color(0.24f, 0.20f, 0.17f), 1.5f, slender ? 0 : 0.8f, 0, 12);
            _plumes.Shards(Plumes.Form.Beam, At() + Vector3.Up * 8, 13, 11, 10, new Color(0.11f, 0.09f, 0.08f), 2.0f, slender ? 0 : 0.8f, 0, 12);
            _effects.Tread(At(), 1.8f);
            Tread(At(), 1.6f, 60);
            Quake(At(), 0.95f);
            BurnGround(At(), BurntList.OfDock(type).Size, BurntList.OfDock(type).Hot); // the earth around the dock is torn open by its weight
            Darken(At(), 1.2, 1.8, 0.6f);
            Shock.Send(At(), 0.30f, hot: false);
            _seaLife.Scare(At());
        });
        Soon(8.6, () =>
        {
            if (!Lives() || GiantOf(unit) is null) return;
            if (slender)
            {
                _effects.GreatLight(Giants.MuzzleOf(unit), At(), 130, 0.6f);
                Sweeps(unit);
                // What it has gathered goes to earth around it, in long blue arcs.
                for (int k = 0; k < 11; k++) { float turn = k * 2.4f; _effects.Lightning(Giants.MuzzleOf(unit), On(At() + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * (26 + 3.5f * k)) + Vector3.Up * 0.8f, 1.5f, 3); }
                Shock.Send(At(), 0.5f, hot: false);
            }
            else { Vector3 top = Giants.PlaceOn(unit, new Vector3(0, 34, -7)); _effects.Erupt(top); _effects.Glow(top, 38, new Color(1.2f, 0.52f, 0.16f), 0.8f); Shock.Send(At(), 0.5f); Throws(top, At()); }
            Quake(At(), slender ? 0.6f : 1.1f);
        });
    }

    /// <summary>All of its steel lies down at once: a bank of dust on both sides, earth that is torn open, and a fire that burns for a while.</summary>
    private void Lies(Vector3 from, Vector3 way, float length)
    {
        bool dry = false;
        for (float far = 6; far < length; far += 11)
        {
            Vector3 at = On(from + way * far);
            if (BedAt(at.X, at.Z) < WaterLevel - 0.5f) continue;
            dry = true;
            float wait = 0.012f * far;
            _plumes.Roll(at, 17, new Color(0.40f, 0.33f, 0.26f, 0.58f), wait, 24);
            _plumes.Billow(at, 12, 9, new Color(0.38f, 0.32f, 0.26f, 0.45f), wait);
            _plumes.Ball(at + Vector3.Up * 3, 4.6f, wait);
            KeepBurning(at + Vector3.Up * 5, 3.2f, 38 + far * 0.4f, 0.5);
        }
        Vector3 middle = On(from + way * length * 0.5f);
        _plumes.Scatter(middle + Vector3.Up * 4, length * 0.35f, 24, 44, new Color(0.13f, 0.12f, 0.11f), 0.85f, hot: 1);
        _effects.Glow(middle + Vector3.Up * 5, 34, new Color(0.7f, 0.42f, 0.2f), 0.28f);
        Shock.Send(middle, 0.5f);
        if (dry) for (int n = 0; n < 2; n++) BurnGround(from + way * length * (0.25f + 0.5f * n), length * (0.8f + 0.02f * n), 0.35f);
        _plumes.Roll(middle, length * 0.62f, new Color(0.42f, 0.35f, 0.28f, 0.5f), 0.25f, 46); // the bank of dust that runs out over everything around it
        _terrain.Scenery?.Fell(middle, length * 1.1f, true, 0.4f);
    }
}
