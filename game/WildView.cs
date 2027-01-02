using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The wild land as the player sees it: a volcano that smokes, wakes, throws glowing rocks and sends lava into the sea. All of
/// it follows from the tick and from what the rules say. The rules: WildClock.cs and Match.Wild.cs, the thoughts: docs/wild.md.
/// </summary>
public sealed partial class WildView : Node3D
{
    private static readonly float[] Share = [0.45f, 0.75f, 1];      // of the puffs, by the setting Effects
    private const float Flight = 3.6f;                              // seconds that a rock is in the air

    private sealed class Seen(Upheaval one, WildPlace plan)
    {
        public readonly Upheaval One = one;
        public readonly WildPlace Plan = plan;
        public LavaModel? Lava;
        public OmniLight3D[] Lights = [];
        public SlideLook? Slide;
        public WhirlLook? Whirl;
        public ShipLook? Ship;
        public FireLook? Fire;
        public Vector3 Peak, Wind, Heart;            // Heart: where it is worst now
        public int Felled;
        public float Burnt;
        public readonly Dictionary<int, int> Buried = Enumerable.Range(0, one.Cells.Length).ToDictionary(n => one.Cells[n], n => one.When[n]);
        public float Told = one.Told / (float)Tide.TicksPerSecond, From = one.From / (float)Tide.TicksPerSecond, Rocks = one.WorstUntil / (float)Tide.TicksPerSecond, Until = one.Until / (float)Tide.TicksPerSecond;
    }

    /// <summary>Whether lava flows over a place now.</summary>
    public bool Buries(Vector3 place)
    {
        foreach (Seen seen in _all)
            if (seen.One.Kind != WildKind.Fire && _last > seen.From && _last < seen.Until && seen.Buried.TryGetValue(_map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000)), out int when) && _last - seen.From > when / (float)Tide.TicksPerSecond) return true;
        return false;
    }

    /// <summary>The ground has got its last height.</summary>
    public event Action? Grounded;

    private bool _gone;
    /// <summary>The match ends: the next one gets the land as the map file has it, and this one changes it no more.</summary>
    public void GiveBack()
    {
        if (_gone) return;
        _gone = true;
        _terrain.Land.Restore();
        RenderingServer.GlobalShaderParameterSet(Telling.Name("ash_fall"), new Vector4());
    }

    private readonly Terrain _terrain;
    private readonly Effects _effects;
    private readonly Map _map;
    private readonly Seen[] _all;
    private readonly WildPuffs _puffs, _ash;
    private float _last = -1;
    private readonly WildClock _clock;
    private readonly List<DuneModel> _dunes = [];

    /// <summary>How much the ground trembles where the player looks, how loud the mountain is there, and how much of the light its ash takes, all from 0 to 1.</summary>
    public float Shake { get; private set; }
    public float Loud { get; private set; }
    public float Gloom { get; private set; }

    public WildView(WildClock clock, Map map, Terrain terrain, Effects effects)
    {
        (_terrain, _effects, _map) = (terrain, effects, map);
        terrain.Land.Restore();
        WildPlace[] places = (WildPlan.OfLand(map.Plan) ?? WildPlan.Of(map.Plan.Id))?.Places ?? [];
        _clock = clock;
        foreach (Dune dune in clock.Dunes) { var model = new DuneModel(dune, map, terrain.Land); AddChild(model); _dunes.Add(model); }
        _all = [.. clock.All.Select(one => new Seen(one, places[one.Place]))];
        AddChild(_ash = new WildPuffs(950, terrain.Land, true));
        AddChild(_puffs = new WildPuffs(700, terrain.Land, false));
        foreach (Seen seen in _all)
        {
            int peak = Array.FindIndex(seen.One.Cells, c => c == map.CellAt(seen.One.X, seen.One.Y));
            Bend up = seen.Plan.Streams[0][0];
            seen.Heart = new Vector3(seen.One.X / 1000f, 0, seen.One.Y / 1000f);
            seen.Peak = new Vector3(seen.One.X / 1000f, peak >= 0 ? seen.One.Tops[peak] / 1000f : up.Top / 100f, seen.One.Y / 1000f);
            seen.Wind = new Vector3(seen.Plan.Wind[0], 0, seen.Plan.Wind[1]).Normalized();
        }
    }

    public override void _ExitTree()
    {
        GiveBack();
    }

    /// <param name="tick">The tick of the picture, with its part.</param>
    public void Draw(float tick, float level, Camera3D camera, Vector3 focus, float delta)
    {
        if (_gone) return;
        float now = tick / Tide.TicksPerSecond;
        if (now < _last - 1) { _terrain.Land.Restore(); foreach (Seen seen in _all) { seen.Lava?.QueueFree(); (seen.Lava, seen.Felled, seen.Burnt) = (null, 0, 0); if (seen.Slide is { } slide) slide.Fell = false; if (seen.Ship is { } ship) (ship.Struck, ship.Called, ship.Foamed, ship.Ahead) = (false, -100, 0, default); if (seen.Fire is { } wood) wood.Burnt = -1; } foreach (DuneModel dune in _dunes) dune.Forget(); } // a replay went back
        _last = now;
        (Shake, Loud, Gloom, Howl) = (0, 0, 0, 0);
        _puffs.Begin(camera.GlobalPosition);
        _ash.Begin(camera.GlobalPosition);
        Vector4 ash = default;
        for (int n = 0; n < _dunes.Count; n++) if (_dunes[n].Show(_clock.Lies(n, (int)tick) / 1000f, now, _clock.Known((int)tick) is { } storm && tick > storm.From)) Grounded?.Invoke();
        foreach (Seen seen in _all)
        {
            if (now < seen.Told) continue;
            if (seen.One.Kind != WildKind.Volcano)
            {
                if (seen.One.Kind == WildKind.Slide) { if (seen.Lava == null) AddChild(seen.Lava = new LavaModel(seen.One, seen.Plan, _map, _terrain.Land, "slide", 1.4f)); if (seen.Lava.Show(now, level)) Grounded?.Invoke(); DrawSlide(seen, now, level); }
                else if (seen.One.Kind == WildKind.Whirl) DrawWhirl(seen, now, level);
                else if (seen.One.Kind == WildKind.Ship) DrawShip(seen, now, level);
                else if (seen.One.Kind == WildKind.Fire)
                {
                    DrawFire(seen, now);
                    float fell = 0.92f * Mathf.SmoothStep(8, WildPlan.FireRuns, now - seen.From) * Mathf.SmoothStep(seen.Until + 300, seen.Until + 90, now);
                    if (fell > ash.W && seen.Fire is { } fire) ash = new Vector4(fire.Middle.X, fire.Middle.Z, fire.Wide * 1.15f, fell);
                }
                else DrawSand(seen, now, focus);
                Feel(seen, now, focus);
                continue;
            }
            if (seen.Lava == null) Prepare(seen);
            if (seen.Lava!.Show(now, level)) Grounded?.Invoke();
            Smoke(seen, now);
            Fountain(seen, now);
            Rocks(seen, now, level);
            Steam(seen, now, level);
            Burn(seen, now, delta);
            Shine(seen, now);
            float near = Mathf.Clamp(1.3f - new Vector2(focus.X - seen.Peak.X, focus.Z - seen.Peak.Z).Length() / 420, 0, 1), wakes = Mathf.SmoothStep(seen.Told + 8, seen.From, now), over = Mathf.SmoothStep(seen.Until + 6, seen.Rocks, now);
            // Before it begins the ground trembles now and then, and more often towards the end.
            float shiver = now < seen.From ? 0.13f * wakes * Mathf.SmoothStep(0.55f, 0.95f, 0.5f + 0.5f * Mathf.Sin(now * (0.5f + 0.4f * wakes) + 2)) : 0.10f + 0.55f * Mathf.Exp(-(now - seen.From) / 2.2f);
            Shake = Math.Max(Shake, shiver * near * over);
            float loud = (now < seen.From ? 0.35f * wakes : 1) * over;
            Loud = Math.Max(Loud, loud * near);
            Gloom = Math.Max(Gloom, near * over * Mathf.SmoothStep(seen.From, seen.From + 12, now));
            float lies = Mathf.SmoothStep(seen.From + 10, seen.Rocks, now) * Mathf.SmoothStep(seen.Until + 260, seen.Until + 60, now);
            if (lies > ash.W) ash = new Vector4(seen.Peak.X + seen.Wind.X * 60, seen.Peak.Z + seen.Wind.Z * 60, 330, lies);
        }
        _puffs.End();
        _ash.End();
        RenderingServer.GlobalShaderParameterSet(Telling.Name("ash_fall"), ash);
        _terrain.Overcast(Gloom);
    }

    /// <summary>How loud the wind of it is where the player looks, from 0 to 1.</summary>
    public float Howl { get; private set; }

    /// <summary>What one feels and hears of the others, by how near they are.</summary>
    private void Feel(Seen seen, float now, Vector3 focus)
    {
        float since = now - seen.From, over = Mathf.SmoothStep(seen.Until + 3, seen.Until - 8, now), before = Mathf.SmoothStep(seen.Told, seen.From, now), near = Mathf.Clamp(1.25f - new Vector2(focus.X - seen.Heart.X, focus.Z - seen.Heart.Z).Length() / 330, 0, 1);
        switch (seen.One.Kind)
        {
            case WildKind.Slide:
                float shiver = since < 0 ? 0.12f * before * Mathf.SmoothStep(0.6f, 0.95f, 0.5f + 0.5f * Mathf.Sin(now * (0.5f + 0.5f * before))) : 0.75f * Mathf.SmoothStep(15, 6, since) * Mathf.SmoothStep(0, 1, since);
                Shake = Math.Max(Shake, shiver * near);
                Loud = Math.Max(Loud, near * (since < 0 ? 0.35f * before : Mathf.SmoothStep(20, 8, since)));
                break;
            case WildKind.Ship:
                float struck = since - WildPlan.HullSails;
                Shake = Math.Max(Shake, near * (struck > 0 ? 0.8f * Mathf.Exp(-struck / 1.4f) : since > 0 ? 0.05f : 0));
                Loud = Math.Max(Loud, near * (struck > 0 ? Mathf.Exp(-struck / 4) : 0.30f * before));
                Howl = Math.Max(Howl, 0.35f * near * before * over);
                Gloom = Math.Max(Gloom, 0.5f * near * before * over);
                break;
            case WildKind.Fire:
                float burns = Mathf.SmoothStep(-3, 6, since) * over;
                Loud = Math.Max(Loud, 0.30f * near * burns);
                Howl = Math.Max(Howl, 0.45f * near * burns);
                Gloom = Math.Max(Gloom, 0.45f * near * burns);
                break;
            case WildKind.Whirl:
                Shake = Math.Max(Shake, since > 0 ? 0.10f * near * near * over : 0);
                Howl = Math.Max(Howl, near * over * (since < 0 ? 0.45f * before : 1));
                Gloom = Math.Max(Gloom, 0.55f * near * over * Mathf.SmoothStep(-25, 4, since));
                break;
            default:
                Howl = Math.Max(Howl, over * (since < 0 ? 0.25f * before : Mathf.Clamp(near * 1.2f, 0, 1)));
                break;
        }
    }

    private void Prepare(Seen seen)
    {
        AddChild(seen.Lava = new LavaModel(seen.One, seen.Plan, _map, _terrain.Land));
        if (seen.Lights.Length > 0) return;
        int[] at = [0, seen.Plan.Shore / 2, seen.Plan.Shore, seen.Plan.Shore + 2];
        seen.Lights = [.. at.Select((n, k) =>
        {
            Bend bend = seen.Plan.Streams[0][n];
            var light = new OmniLight3D { Position = new Vector3(bend.X, bend.Top / 100f + (k == 0 ? 22 : 11), bend.Z), OmniRange = k == 0 ? 170 : 75, OmniAttenuation = 1.1f, LightColor = new Color(1f, 0.36f, 0.09f), LightEnergy = 0, Visible = false };
            AddChild(light);
            return light;
        })];
    }

    private static float Luck(int n, float salt) => (float)((n * 0.6180339887 + salt * 0.7548776662) % 1);
    private int Some(int count) => (int)(count * Share[Video.Get(Setting.Effects)]);

    /// <summary>How hard the mountain works: from 0, asleep, to 1.</summary>
    private static float Power(Seen seen, float now) =>
        now < seen.From ? 0 : Mathf.SmoothStep(seen.Until - 8, seen.Rocks - 20, now) * (0.80f + 0.20f * Mathf.Sin(now * 1.7f) * Mathf.Sin(now * 0.61f + 1));

    /// <summary>First a thin white thread, then a tower of ash that leans over with the wind, and for the rest of the match a little steam.</summary>
    private void Smoke(Seen seen, float now)
    {
        const float life = 24;
        float begun = seen.From + 1;
        for (int n = 0, all = Some(300); n < all; n++)
        {
            float a = Luck(n, 0.13f), b = Luck(n * 3 + 1, 0.57f), c = Luck(n * 7 + 2, 0.31f), age = (now / life + a) % 1, born = now - age * life, up = 1 - Mathf.Pow(1 - age, 1.8f);
            if (born < seen.Told) continue;
            bool great = born >= begun && born < seen.Until - 20;
            if (!great && n % (born < seen.From ? 2 : 9) != 0) continue;                    // a thread before and after
            float strong = great ? Mathf.SmoothStep(seen.Until - 10, seen.Rocks - 25, born) * 0.45f + 0.55f : 0, turn = b * Mathf.Tau + age * 1.6f;
            float grows = born < seen.From ? 0.7f + 1.5f * Mathf.SmoothStep(seen.Told + 5, seen.From - 8, born) : 0.7f; // the thread becomes a column
            float high = great ? 88 * strong : 34 + 14 * grows, wide = great ? 5 + 33 * Mathf.Pow(age, 0.9f) * strong : (2 + 7 * age) * grows;
            Vector3 at = seen.Peak + new Vector3(Mathf.Cos(turn) * wide * Mathf.Sqrt(c), 1 + high * up, Mathf.Sin(turn) * wide * Mathf.Sqrt(c)) + seen.Wind * ((great ? 175 : 70) * age * age + 14 * age);
            float size = great ? 5.5f + 14.5f * Mathf.Sqrt(age) * (0.55f + 0.9f * b) : (2.4f + 7.5f * age) * grows;
            Color ash = great ? new Color(0.050f, 0.043f, 0.042f).Lerp(new Color(0.215f, 0.195f, 0.185f), Mathf.Clamp(0.05f + 0.85f * age + 0.5f * (c - 0.5f), 0, 1)) : new Color(0.50f, 0.495f, 0.50f).Lerp(new Color(0.13f, 0.115f, 0.11f), Mathf.SmoothStep(0.9f, 2.1f, grows));
            float fire = great ? Power(seen, now) * Mathf.Exp(-(at.Y - seen.Peak.Y) / 20) : 0.55f * Mathf.SmoothStep(seen.Told + 15, seen.From, now) * Mathf.Exp(-age * 9);
            ash += new Color(0.42f, 0.44f, 0.60f) * Bolt(seen, now, at) * (great ? 1 : 0);
            _ash.Cloud(at, size, ash with { A = (great ? 0.96f : 0.42f + 0.22f * grows) * Mathf.SmoothStep(0, 0.05f, age) * Mathf.SmoothStep(1, great ? 0.30f : 0.2f, age) }, b, c * 6.28f + now * 0.12f * (b - 0.5f), fire, great ? 1 - 0.45f * age : 0.25f);
        }
    }

    /// <summary>Lightning in the ash: how bright it is at a place. The same in every picture of a match.</summary>
    private static float Bolt(Seen seen, float now, Vector3 at)
    {
        if (now < seen.From + 4 || now > seen.Rocks) return 0;
        const float every = 4.3f;
        int n = (int)(now / every);
        float since = now - (n + 0.6f * Luck(n, 0.77f)) * every;
        if (since is < 0 or > 0.45f || Luck(n * 5, 0.21f) < 0.35f) return 0;
        float high = 22 + 62 * Luck(n * 3, 0.4f);
        Vector3 heart = seen.Peak + Vector3.Up * high + seen.Wind * high * high * 0.012f + new Vector3(24 * (Luck(n, 0.9f) - 0.5f), 0, 24 * (Luck(n, 0.1f) - 0.5f));
        float bright = Mathf.Exp(-since / 0.08f) + 0.7f * Mathf.Exp(-Math.Abs(since - 0.2f) / 0.04f);
        return bright * Mathf.Exp(-at.DistanceSquaredTo(heart) / 210) * (Settings.Has(Habit.BrightFlashes) ? 0.75f : 0.25f);
    }

    /// <summary>Fire out of the vent: clots of lava that fly up and fall back, and sparks between them.</summary>
    private void Fountain(Seen seen, float now)
    {
        float power = Power(seen, now), first = Mathf.Exp(-Math.Max(0, now - seen.From) / 5);
        if (now < seen.From) Glow(seen, now);
        if (power < 0.02f) return;
        for (int n = 0, all = Some(190); n < all; n++)
        {
            bool spark = n % 2 == 0;
            float life = (spark ? 2.6f : 2.1f) + 1.3f * Luck(n, 0.3f), age = (now + Luck(n, 0.7f) * life) % life, born = now - age;
            if (born < seen.From) continue;
            int turn = n * 31 + (int)(born / life) * 7;
            float round = Luck(turn, 0.11f) * Mathf.Tau, aside = (1.5f + 9 * Luck(turn, 0.47f)) * (spark ? 1.6f : 1), speed = (14 + 27 * Luck(turn * 3, 0.83f)) * (0.55f + 0.45f * power + 0.55f * first);
            Vector3 way = new(Mathf.Cos(round) * aside, speed, Mathf.Sin(round) * aside), at = seen.Peak + new Vector3(0, 1, 0) + way * age + Vector3.Down * 7.5f * age * age;
            if (at.Y < seen.Peak.Y - 4) continue;
            float part = age / life;
            if (spark) _puffs.Put(WildPuffs.Kind.Spark, at, 0.22f, new Color(2.4f, 0.85f, 0.18f), part, 0, 0, (way + Vector3.Down * 15 * age) * 0.09f);
            else _puffs.Put(WildPuffs.Kind.Fire, at, (1.9f - 1.0f * part) * (0.5f + 0.9f * Luck(turn, 0.6f)), new Color(0.95f, 0.72f, 0.6f), part * 0.8f, Luck(turn, 0.2f), Luck(turn, 0.9f) * 6);
        }
        _puffs.Put(WildPuffs.Kind.Light, seen.Peak + Vector3.Up * 9, 46 * (0.8f + 0.5f * first), new Color(0.50f, 0.13f, 0.02f) * power, 0, 0);
        if (first > 0.05f) _puffs.Put(WildPuffs.Kind.Light, seen.Peak + Vector3.Up * 12, 130 * first, new Color(1.8f, 0.75f, 0.22f) * first, 0, 0);
    }

    /// <summary>Before it wakes, fire shows through cracks along the ridge where the lava will run, first at the peak and then further down, and it beats like a heart.</summary>
    private void Glow(Seen seen, float now)
    {
        float near = Mathf.SmoothStep(seen.Told + 3, seen.From, now), beat = 0.62f + 0.38f * Mathf.Sin(now * (1.6f + 2.2f * near));
        Bend[] way = seen.Plan.Streams[0];
        for (int n = 0; n < 34; n++)
        {
            float along = n / 34f * (seen.Plan.Shore - 1), shown = Mathf.SmoothStep(along / seen.Plan.Shore * 0.75f, along / seen.Plan.Shore * 0.75f + 0.2f, near) * (n == 0 ? 1 : 0.75f);
            if (shown < 0.02f) continue;
            Bend a = way[(int)along], b = way[(int)along + 1];
            float part = along - (int)along, x = Mathf.Lerp(a.X, b.X, part) + 7 * (Luck(n, 0.3f) - 0.5f), z = Mathf.Lerp(a.Z, b.Z, part) + 7 * (Luck(n, 0.8f) - 0.5f);
            Vector3 at = new(x, _terrain.Land.HeightAt(x, z) + 0.8f, z);
            _puffs.Put(WildPuffs.Kind.Light, at, (n == 0 ? 30 : 9) * (0.8f + 0.4f * Luck(n, 0.5f)), new Color(1.5f, 0.30f, 0.04f) * shown * beat * (n == 0 ? 0.9f : 0.7f), 0, 0);
            _puffs.Put(WildPuffs.Kind.Fire, at, 0.9f + 1.1f * Luck(n, 0.6f), new Color(0.9f, 0.45f, 0.25f, shown), 0.35f, Luck(n, 0.2f), n);
        }
    }

    /// <summary>Glowing rocks fly in a high bow to where the rules let them fall. Whoever looks sees them for more than three seconds.</summary>
    private void Rocks(Seen seen, float now, float level)
    {
        foreach (Hit rock in seen.One.Rocks)
        {
            float lands = rock.Tick / (float)Tide.TicksPerSecond, left = lands - now;
            if (left is <= 0 or > Flight) continue;
            var to = new Vector3(rock.X / 1000f, 0, rock.Y / 1000f);
            to.Y = Math.Max(_terrain.Land.HeightAt(to.X, to.Z), level);
            float seed = Luck(rock.Tick, 0.37f), size = 1.5f + 1.1f * seed;
            Vector3 At(float part) => seen.Peak.Lerp(to, part) + Vector3.Up * (46 + 20 * seed) * 4 * part * (1 - part);
            float part = 1 - left / Flight;
            for (int n = 9; n >= 0; n--)
            {
                float back = part - n * 0.019f;
                if (back < 0) continue;
                if (n < 5) _puffs.Put(WildPuffs.Kind.Fire, At(back), size * (1.5f - 0.2f * n), new Color(1.7f, 1.3f, 1), 0.12f * n, seed, seed * 9 + n);
                else _puffs.Put(WildPuffs.Kind.Smoke, At(back), size * (0.7f + 0.16f * n), new Color(0.06f, 0.055f, 0.055f, 0.55f), 0.2f + 0.07f * n, seed + n * 0.13f, seed * 5 + n);
            }
            _puffs.Put(WildPuffs.Kind.Light, At(part), size * 5, new Color(1f, 0.38f, 0.08f), 0, 0);
            // Where it will fall the ground is lit, brighter and brighter.
            float near = Mathf.SmoothStep(2.4f, 0.2f, left);
            if (near > 0.02f) _puffs.Put(WildPuffs.Kind.Light, to + Vector3.Up * 1.2f, 7 + 4 * near, new Color(1.0f, 0.22f, 0.05f) * near * 0.8f, 0, 0);
        }
    }

    /// <summary>Where lava runs into the sea the water boils.</summary>
    private void Steam(Seen seen, float now, float level)
    {
        if (now < seen.From || now > seen.Until + 30) return;
        const float life = 6.5f;
        int left = Some(320);
        foreach ((Vector3 place, float when) in seen.Lava!.Shore)
        {
            float since = now - seen.From - when;
            if (since < 0 || left <= 0) continue;
            float bed = _terrain.Land.HeightAt(place.X, place.Z);
            if (level < 0.4f && place.Y > 4.6f && since > 14) continue;          // dry sand steams only for a moment
            int n = (int)(place.X * 13 + place.Z * 7);
            float hot = Mathf.Exp(-since / 26) + 0.22f * Mathf.SmoothStep(seen.Until + 25, seen.Until - 40, now), age = (now / life + Luck(n, 0.5f)) % 1;
            if (Luck(n, 0.2f) > hot * 1.5f || bed > level + 4.5f) continue;
            left--;
            Vector3 at = new Vector3(place.X, Math.Max(level, Math.Min(bed, place.Y)) + 1, place.Z) + new Vector3(Mathf.Sin(n) * 5 * age, 36 * age * (0.6f + 0.5f * Luck(n, 0.8f)), Mathf.Cos(n) * 4 * age) + seen.Wind * 22 * age * age;
            Color white = new Color(0.86f, 0.87f, 0.88f);
            _ash.Cloud(at, 3.6f + 13 * age, white with { A = 0.80f * Mathf.Min(1, hot * 1.4f) * Mathf.SmoothStep(1, 0.20f, age) * Mathf.SmoothStep(0, 0.08f, age) }, Luck(n, 0.4f), n + now * 0.2f, 0.35f * Mathf.Exp(-age * 8), 0.45f - 0.3f * age);
        }
    }

    /// <summary>What grows in the way burns before the lava is there.</summary>
    private void Burn(Seen seen, float now, float delta)
    {
        if (now < seen.From || now > seen.Until || delta <= 0 && seen.Felled > 0) return;
        (Vector3 Place, float When)[] field = seen.Lava!.Field;
        float since = now - seen.From;
        // The field is in a loose order, so a part of it speaks for all of it. Each place counts once.
        for (int n = 0; n < field.Length; n += 9)
        {
            if (field[n].When > since + 1.5f || field[n].When < seen.Burnt) continue;
            _terrain.Scenery?.Fell(field[n].Place, 7, true, 0.4f);
        }
        seen.Burnt = since + 1.5f;
        seen.Felled = 1;
        // Small flames along the front.
        for (int n = (int)(now * 60) % 7; n < field.Length; n += 7)
            if (since - field[n].When is > 0 and < 4 && GD.Randf() < delta * 1.6f) _effects.Burn(field[n].Place with { Y = _terrain.Land.HeightAt(field[n].Place.X, field[n].Place.Z) + 1 }, 0.7f, 0.12f);
    }

    private void Shine(Seen seen, float now)
    {
        float power = Power(seen, now);
        for (int n = 0; n < seen.Lights.Length; n++)
        {
            float there = n == 0 ? power + 1.4f * Mathf.Exp(-Math.Max(0, now - seen.From) / 1.5f) * (now > seen.From ? 1 : 0) + 0.12f * Mathf.SmoothStep(seen.From - 30, seen.From, now) * (now < seen.From ? 1 : 0)
                : Mathf.SmoothStep(0, 8, now - seen.From - seen.Plan.Streams[0][n == 1 ? seen.Plan.Shore / 2 : n == 2 ? seen.Plan.Shore : seen.Plan.Shore + 2].Second) * Mathf.SmoothStep(seen.Until, seen.Until - 60, now);
            seen.Lights[n].LightEnergy = (n == 0 ? 9 : 3.2f) * there * (0.88f + 0.12f * Mathf.Sin(now * 7.3f + n * 2) * Mathf.Sin(now * 4.1f + n));
            seen.Lights[n].Visible = there > 0.01f;
        }
    }
}
