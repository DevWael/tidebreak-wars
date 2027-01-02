using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The walking island on the screen: how it moves the sea, the ground and the air, what it is about to hit, and how it ends. docs/walking-island.md.
public partial class Battle
{
    private IsleModel? _isle;
    private readonly List<MeshInstance3D> _isleMarks = [], _isleFalls = [];
    private readonly (float Way, double Until)[] _isleAims = new (float, double)[5];
    private OmniLight3D? _isleGlow;
    private LegWater? _legWater;
    private int _rockFell = -1, _isleBurst = -1;            // how many pieces of the rock have hit the sea, and the last burst of its end
    private float _isleTick = -1;
    private static readonly (float Side, float Wide)[] Falls = [(-1.98f, 7), (-0.72f, 5), (0.61f, 6), (1.22f, 9), (2.35f, 6), (-2.9f, 8)]; // around its rim, 0 is ahead

    public static bool IsOfIsle(UnitType type) => type.IsOfIsle;

    /// <summary>All that is seen of it goes on in every picture. With delta 0 the battle stands still, or it was just loaded.</summary>
    private void DrawIsle(float tick, float level, float delta)
    {
        if (Now.Isle is not { } isle) return;
        if (_isle == null) AddIsle();
        float blend = tick - Mathf.Floor(tick);
        bool jumped = _isleTick < 0 || Math.Abs(tick - _isleTick) > 40;
        _isleTick = tick;
        if (jumped) (_rockFell, _isleBurst) = (isle.Broke > 0 ? (int)((tick - isle.Broke) / Tide.TicksPerSecond * 100) : -1, isle.FellAt > 0 ? (int)((tick - isle.FellAt) / Tide.TicksPerSecond * 4) : -1);
        // Its eyes go to where it will shoot, or to where it is going.
        Vector3 goal = isle.Marks.Length > 0 ? new Vector3(isle.Marks[^1].X, 2000, isle.Marks[^1].Y) / 1000f : new Vector3(isle.Goal.X, 2, isle.Goal.Y);
        _isle!.LookAt(goal, jumped ? 0 : delta);
        Color team = Paint.Of(isle.Team, isle.Player);
        _isle.Draw(isle, tick, level, blend, jumped ? null : _before.Isle, jumped ? 0 : delta, team, AimOfIsle);

        FlyIsleGulls(isle, tick, jumped ? 0 : delta);
        _legWater!.Draw(isle, _isle, level, BedAt, jumped ? 0 : delta);
        DrawIsleMarks(isle, tick, level);
        DrawIsleFalls(isle, tick, level);
        _isleGlow!.Visible = isle.Act == 3 && isle.FellAt == 0 || isle.FellAt > 0 && tick - isle.FellAt < 160;
        if (_isleGlow.Visible) (_isleGlow.Position, _isleGlow.LightEnergy) = (_isle.On(new Vector3(0, 56, -12)), 5 + 1.6f * Mathf.Sin((float)_clock * 5));
        if (delta > 0) StirIsle(isle, tick, level, delta);
    }

    /// <summary>Whether a place is in the rock of the walking island as it is drawn, also while it leans. Below its belly one can go through between its legs.</summary>
    private bool InIsle(Vector3 place, float room = 0) => _isle != null && _isle.Body.AffineInverse() * place is var at && at.Y > -room && IsleView.IsRock(at.X, at.Y, at.Z, room);

    /// <summary>How high its deck is now, in m over the sea.</summary>
    internal float DeckOfIsle => _isle == null ? 0 : Math.Max(0, _isle.Body.Origin.Y + IslePlan.Deck / 1000f - WaterLevel);

    private float? AimOfIsle(int gun)
    {
        if (_isleAims[gun].Until > _clock) return _isleAims[gun].Way;
        if (Now.Isle is { } isle && isle.Slots[gun] is >= 0 and var i && i < Now.Count && Now.Aim[i] is >= 0 and var target && target < Now.Count && Now.Alive[target]) return Mathf.Atan2(Now.Place[target].X - Now.Place[i].X, Now.Place[target].Z - Now.Place[i].Z);
        return null;
    }

    private void AddIsle()
    {
        AddChild(_isle = new IsleModel(_terrain.Land));
        AddChild(_legWater = new LegWater());
        AddChild(_isleGlow = new OmniLight3D { OmniRange = 95, LightColor = new Color(1, 0.55f, 0.2f), OmniAttenuation = 1.4f, Visible = false });
        var strip = new ArrayMesh();
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int rows = 14, columns = 4;
        for (int y = 0; y <= rows; y++) for (int x = 0; x <= columns; x++) { tool.SetUV(new Vector2(x / (float)columns, y / (float)rows)); tool.AddVertex(new Vector3(x / (float)columns - 0.5f, 0, 0)); }
        for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++) foreach (int k in (ReadOnlySpan<int>)[0, 1, columns + 1, 1, columns + 2, columns + 1]) tool.AddIndex(y * (columns + 1) + x + k);
        tool.Commit(strip);
        foreach ((_, float wide) in Falls)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://isle_fall.gdshader") };
            var fall = new MeshInstance3D { Mesh = strip, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-10, -80, -5, 20, 90, 30), Scale = new Vector3(wide, 1, 1) };
            AddChild(fall);
            _isleFalls.Add(fall);
        }
    }

    // ---- What it will hit ----

    private void DrawIsleMarks(IsleView isle, float tick, float level)
    {
        while (_isleMarks.Count < isle.Marks.Length)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://isle_mark.gdshader"), RenderPriority = 2 };
            _terrain.Teach(paint);
            var mark = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 14, SubdivideDepth = 14 }, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-90, -30, -90, 180, 90, 180) };
            AddChild(mark);
            _isleMarks.Add(mark);
        }
        for (int n = 0; n < _isleMarks.Count; n++)
        {
            MeshInstance3D it = _isleMarks[n];
            if (it.Visible = n < isle.Marks.Length && _ringDraw.Visible) // not in a picture without rings
            {
                IsleMark mark = isle.Marks[n];
                var paint = (ShaderMaterial)it.MaterialOverride;
                Vector2 from = new Vector2(mark.X, mark.Y) / 1000f, to = new Vector2(mark.ToX, mark.ToY) / 1000f, middle = (from + to) / 2, way = to - from;
                float reach = mark.Reach / 1000f, part = Mathf.Clamp((tick - mark.From) / (mark.At - mark.From), 0, 1);
                it.Position = new Vector3(middle.X, 0, middle.Y);
                it.Rotation = new Vector3(0, mark.IsLine ? Mathf.Atan2(way.X, way.Y) : 0, 0);
                paint.Tell("size", mark.IsLine ? new Vector2(reach, way.Length() / 2 + reach) : new Vector2(reach, reach));
                paint.Tell("strip", mark.IsLine);
                paint.Tell("part", part);
                paint.Tell("beat", 0.5f + 0.5f * Mathf.Sin((float)_clock * (6 + 16 * part)));
                paint.Tell("level", level);
            }
        }
    }

    // ---- Water, dust and shaking ----

    private void DrawIsleFalls(IsleView isle, float tick, float level)
    {
        float since = (tick - isle.Since) / Tide.TicksPerSecond, lift = isle.LiftAt(tick), much = isle.State switch
        {
            IsleState.Sleeps => 0,
            IsleState.Rises => Mathf.SmoothStep(3, 7, since),
            IsleState.Walks when since < 70 => Mathf.Lerp(1, 0.42f, since / 70),
            _ => 0.42f * lift,
        };
        if (isle.FellAt > 0) much = 0.5f * Mathf.SmoothStep(8, 4, (tick - isle.FellAt) / Tide.TicksPerSecond);
        for (int n = 0; n < _isleFalls.Count; n++)
        {
            float a = Falls[n].Side, r = isle.Broke > 0 ? 0.975f : 1.045f;
            Vector3 top = _isle!.On(new Vector3(IslePlan.Wide / 1000f * r * Mathf.Sin(a), isle.Broke > 0 ? 12.5f : 15 + 2 * Mathf.Sin(n * 1.9f), IslePlan.Long / 1000f * r * Mathf.Cos(a)));
            float ground = Math.Max(level, BedAt(top.X, top.Z)), high = top.Y - ground;
            MeshInstance3D it = _isleFalls[n];
            if (!(it.Visible = much > 0.02f && high > 6)) continue;
            Vector3 way = _isle.Body.Basis * new Vector3(Mathf.Sin(a) / IslePlan.Wide, 0, Mathf.Cos(a) / IslePlan.Long);
            it.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)).Scaled(new Vector3(1, 1, 1)), top) * Transform3D.Identity.Scaled(new Vector3(Falls[n].Wide, 1, 1));
            var paint = (ShaderMaterial)it.MaterialOverride;
            paint.Tell("high", high);
            paint.Tell("much", much);
        }
    }

    /// <summary>What it does to the sea, the mud and the air around it, and the end of it.</summary>
    private void StirIsle(IsleView isle, float tick, float level, float delta)
    {
        IsleModel it = _isle!;
        float since = (tick - isle.Since) / Tide.TicksPerSecond, lift = isle.LiftAt(tick);
        Vector3 middle = it.Body.Origin with { Y = level };
        float near = Mathf.SmoothStep(620, 90, new Vector2(middle.X - _focus.X, middle.Z - _focus.Z).Length());
        bool wakes = isle.State == IsleState.Rises, down = isle.State == IsleState.Kneels;
        if (wakes) _shock = Math.Max(_shock, near * (0.10f + 0.24f * Mathf.SmoothStep(3.5f, 6, since) * Mathf.SmoothStep(14, 9, since)));
        if (isle.State == IsleState.Shakes) _shock = Math.Max(_shock, near * 0.09f);
        // Steam out of its joints when it gets up and when it goes down, and water boils along the rim.
        if (wakes && since > 1.5f || down)
            for (int n = 0; n < 6; n++)
            {
                _effects.Vent(it.On(new Vector3(IslePlan.Hips[n].Side / 1000f * 1.05f, 9, IslePlan.Hips[n].Ahead / 1000f * 1.05f)), new Vector3(Math.Sign(IslePlan.Hips[n].Side) * 14, 9, Math.Sign(IslePlan.Hips[n].Ahead) * 9), 3.4f, 13, delta);
                if (Now.Tick % 4 == n % 4 && _isleStirred != Now.Tick)
                {
                    float a = _plumes.Any(0, Mathf.Tau);
                    Vector3 rim = it.On(new Vector3(116 * Mathf.Sin(a), 0, 76 * Mathf.Cos(a)));
                    if (BedAt(rim.X, rim.Z) < level - 0.4f) { _effects.Wade(rim with { Y = level }, 1.5f); WaterMarks.Foam(rim with { Y = level }, 15, 12); }
                    else _plumes.Roll(rim with { Y = BedAt(rim.X, rim.Z) }, 13, new Color(0.40f, 0.36f, 0.29f, 0.35f), 0);
                }
            }
        // Waves around its legs, and foam where its waters fall.
        if (_isleStirred != Now.Tick && Now.Tick % 5 == 0)
        {
            for (int n = 0; n < 6; n++)
                if (isle.State != IsleState.Sleeps && it.FootOf(n) is var foot && BedAt(foot.X, foot.Z) < level - 0.4f && foot.Y < level + 9) _terrain.Trails.Stain(foot, 13, true, 170);
            foreach (MeshInstance3D fall in _isleFalls)
                if (fall.Visible && fall.Transform * new Vector3(0, 0, 9) is var foot && BedAt(foot.X, foot.Z) < level - 0.4f) _terrain.Trails.Stain(foot, 8, true, 200);
            if (isle.State == IsleState.Sleeps || lift < 0.4f) for (int n = 0; n < 5; n++) { float a = n * 1.256f + Now.Tick * 0.7f; _terrain.Trails.Stain(it.On(new Vector3(116 * Mathf.Sin(a), 0, 76 * Mathf.Cos(a))), 6, true, 110); }
        }
        if (isle.State != IsleState.Sleeps && isle.FellAt == 0)
        {
            foreach (int n in (ReadOnlySpan<int>)[0, 1]) if (isle.Health[6] > 0) _effects.Stack(it.On(new Vector3(-63.4f + 2.2f * n, 33.5f - 2 * n, -30.6f)), 1.0f, delta);
            for (int n = 0; n < IslePlan.Heart; n++)
                if (isle.Health[n] < 0.55f && PlaceOfPart(isle, n) is var hurt) _effects.Burn(hurt, isle.Health[n] > 0 ? 0.75f - isle.Health[n] : 0.7f, delta * (isle.Lost[n] > 0 ? 0.6f : 1));
            if (isle.Act == 3) { _effects.Burn(it.On(new Vector3(6 * Mathf.Sin((float)_clock), 66, -12)), 0.55f, delta); _effects.Vent(it.On(new Vector3(0, 60, -12)), Vector3.Up * 14, 4.5f, 12, delta); }
        }
        // The rock hits the sea, one piece after another.
        if (isle.Broke > 0)
        {
            int now = (int)((tick - isle.Broke) / Tide.TicksPerSecond * 100);
            for (int n = 0; n < IsleModel.RockCount && _rockFell < 1200; n++)
                if (it.RockHits(isle, n) is var (when, where) && when * 100 > _rockFell && when * 100 <= now)
                {
                    bool wet = BedAt(where.X, where.Z) < level - 0.6f;
                    where.Y = wet ? level : BedAt(where.X, where.Z);
                    var across = Vector3.Up.Cross((where - it.Body.Origin) with { Y = 0 }).Normalized();
                    if (wet) { for (int k = -1; k <= 1; k++) _plumes.Surge(where + across * 17 * k, across, 1.8f, 0.1f * Math.Abs(k)); WaterMarks.Ring(where, 11); WaterMarks.Foam(where, 26, 22); _terrain.Trails.Stain(where, 30, true, 235); }
                    else { _plumes.Roll(where, 26, new Color(0.42f, 0.36f, 0.29f, 0.42f), 0); _plumes.Billow(where, 22, 14, new Color(0.42f, 0.36f, 0.29f, 0.42f), 0); }
                    _plumes.Scatter(where + Vector3.Up * 4, 18, 24, 26, new Color(0.24f, 0.20f, 0.16f), 1.5f);
                    _sounds.PlayAt(wet ? "giant_wade" : "giant_part", where);
                    QuakeFar(where, 0.8f);
                }
            _rockFell = now;
        }
        if (isle.FellAt > 0) EndIsle(isle, tick, level, delta);
        _isleStirred = Now.Tick;
    }
    private int _isleStirred = -1;

    /// <summary>The ground shakes farther around than from any other step.</summary>
    private void QuakeFar(Vector3 place, float force) => _shock = Math.Max(_shock, force * Mathf.SmoothStep(520, 60, new Vector2(place.X - _focus.X, place.Z - _focus.Z).Length()));

    private Vector3 PlaceOfPart(IsleView isle, int part) => part < IslePlan.FirstLeg
        ? _isle!.On(new Vector3(IslePlan.Parts[part].Side / 1000f, IslePlan.Deck / 1000f + 4, IslePlan.Parts[part].Ahead / 1000f))
        : isle.Lost[part] > 0 ? isle.LostAt[part] + Vector3.Up * 3 : _isle!.KneeOf(part - IslePlan.FirstLeg);

    /// <summary>
    /// Its end. The heart flares up, its lights go out one after the other, its legs give way, and it comes down into the sea with a wave that runs to every shore.
    /// Then it is quiet. It is an island again, and after a while its lighthouse goes on.
    /// </summary>
    private void EndIsle(IsleView isle, float tick, float level, float delta)
    {
        IsleModel it = _isle!;
        float since = (tick - isle.FellAt) / Tide.TicksPerSecond;
        int burst = (int)(since * 4);
        Vector3 middle = it.Body.Origin with { Y = Math.Max(level, BedAt(it.Body.Origin.X, it.Body.Origin.Z)) };
        for (int b = _isleBurst + 1; b <= burst && b < 44; b++)
        {
            float a = b * 2.4f, r = 0.25f + 0.7f * (b * 0.37f % 1);
            Vector3 at = it.On(new Vector3(IslePlan.Wide / 1000f * r * Mathf.Sin(a), 19 + 14 * (1 - r), IslePlan.Long / 1000f * r * Mathf.Cos(a)));
            _effects.Explode(at, 1.6f + 1.5f * (b * 0.61f % 1));
            if (b % 3 == 0) _plumes.Ball(at, 4.5f);
            if (b % 2 == 0) _sounds.PlayAt("explode", at);
            if (b == 16) // the heart
            {
                Vector3 heart = it.On(new Vector3(0, isle.Act == 3 ? 52 : 34, -12));
                _effects.Erupt(heart);
                _plumes.Fire(heart, 11, 5);
                for (int n = 0; n < 7; n++) _plumes.Ball(heart + new Vector3(9 * Mathf.Sin(n * 0.9f), 2, 9 * Mathf.Cos(n * 0.9f)), 8, 0.08f * n);
                _plumes.Scatter(heart, 9, 44, 60, new Color(0.10f, 0.09f, 0.08f), 1.1f, hot: 1);
                Shock.Send(heart, 0.5f);
                QuakeFar(middle, 1.6f);
            }
            if (b == 33) // it comes down
            {
                for (int n = 0; n < 30; n++)
                {
                    float way = n * Mathf.Tau / 30;
                    Vector3 rim = it.On(new Vector3(122 * Mathf.Sin(way), 0, 82 * Mathf.Cos(way))), out_ = (rim - it.Body.Origin) with { Y = 0 };
                    float bed = BedAt(rim.X, rim.Z);
                    if (bed < level - 0.6f) { _plumes.Surge(rim with { Y = level }, Vector3.Up.Cross(out_.Normalized()), 2.6f, 0.012f * (n % 5)); WaterMarks.Foam(rim with { Y = level }, 30, 40); _terrain.Trails.Stain(rim, 34, true, 245); }
                    else { _plumes.Roll(rim with { Y = bed }, 30, new Color(0.42f, 0.36f, 0.29f, 0.45f), 0); _plumes.Billow(rim with { Y = bed }, 26, 18, new Color(0.42f, 0.36f, 0.29f, 0.40f), 0.1f); }
                }
                foreach (float far in (ReadOnlySpan<float>)[14, 20]) WaterMarks.Ring(middle with { Y = level }, far);
                _sounds.PlayAt("giant_down", middle);
                Shock.Send(middle, 0.7f);
                QuakeFar(middle, 4.2f);
                Tread(middle, 2.4f, 210);
            }
        }
        _isleBurst = burst;
        // For a long time smoke stands over it.
        for (int n = 0; n < 5; n++) _effects.Burn(it.On(new Vector3(70 * Mathf.Sin(n * 2.4f), 22, 42 * Mathf.Cos(n * 2.4f))), Math.Max(0.3f, 1.1f - since * 0.03f), delta * (since > 12 ? 0.6f : 1));
        if (since is > 4.2f and < 40) _effects.Vent(it.On(new Vector3(0, 40, -12)), Vector3.Up * 15, 6, 14 * Mathf.SmoothStep(40, 10, since), delta);
    }

    private float _isleWatch;                               // from 0 to 1: how far the view has gone to where one sees it fall
    private bool _isleLeft;                                 // the player looks at something else

    /// <summary>When its heart is out, the view goes to where all of it can be seen, low over the sea. Whoever moves the view himself keeps it.</summary>
    private bool WatchesIsleFall(float delta)
    {
        if (Now.Isle is not { FellAt: > 0 } isle || _isle == null || _finale != null || !Settings.Has(Habit.Scenes) || Watching && Replay != null || !_follows && !Telling.Began("--scene")) { if (_isleWatch > 0 && _finale == null) LeaveIsleFall(); _isleWatch = 0; return false; }
        if (Pad.View != Vector2.Zero || Keys.Holds(Act.ScrollLeft) || Keys.Holds(Act.ScrollRight) || Keys.Holds(Act.ScrollUp) || Keys.Holds(Act.ScrollDown)) _isleLeft = true;
        if (_isleLeft) { if (_isleWatch > 0) LeaveIsleFall(); _isleWatch = 0; return false; }
        if (_isleWatch == 0) { _isleEye = Camera.GlobalTransform; Dress(false); HudHidden = true; Selected.Clear(); }
        _isleWatch = Math.Min(1, _isleWatch + delta / 2.6f);
        float since = (Now.Tick - isle.FellAt) / (float)Tide.TicksPerSecond + (float)(_sinceTick * 1), part = Mathf.SmoothStep(0, 1, _isleWatch);
        Vector3 middle = new(isle.Place.X, WaterLevel, isle.Place.Y);
        // From the side of the land, where the players are.
        Vector3 home = HomePlace with { Y = middle.Y }, way = (home - middle).Normalized();
        way = way.Rotated(Vector3.Up, 0.45f + 0.018f * since);
        Vector3 eye = middle + way * (285 + 3.2f * since);
        eye.Y = Math.Max(WaterLevel, BedAt(eye.X, eye.Z)) + 42 - 0.8f * since;
        var there = new Transform3D(Basis.Identity, eye).LookingAt(middle + Vector3.Up * (34 - 14 * Mathf.SmoothStep(4, 9, since)), Vector3.Up);
        Camera.GlobalTransform = _isleEye.InterpolateWith(there, part);
        Camera.Position += Shaking;
        return true;
    }
    private Transform3D _isleEye;

    /// <summary>He goes on playing meanwhile, so everything is on the screen again.</summary>
    private void LeaveIsleFall() { HudHidden = false; Dress(true); }

    // ---- What happens to it ----

    private void ReactToIsle(Event happened, Vector3 place)
    {
        switch (happened.Kind)
        {
            case EventKind.IsleTurns when happened.Unit < 0:
                _sounds.PlayAt("giant_part", place);
                _sounds.Play("giant_falls");
                _sounds.Excite(1);
                break;
            case EventKind.IsleTurns when (IsleState)happened.Unit == IsleState.Rises:
                _sounds.Play("giant_wakes_domna");
                _sounds.Excite(0.7f);
                break;
            case EventKind.IsleTurns when (IsleState)happened.Unit == IsleState.Shakes:
                _sounds.Play("giant_begun");
                break;
            case EventKind.IsleTurns when (IsleState)happened.Unit == IsleState.Sits:
                _sounds.PlayAt("giant_down", place);
                QuakeFar(place, 1.1f);
                break;
            case EventKind.IsleStep:
                bool wet = BedAt(place.X, place.Z) < WaterLevel - 0.4f;
                Vector3 foot = place with { Y = wet ? WaterLevel : BedAt(place.X, place.Z) };
                if (wet)
                {
                    // The largest splash there is: a crown of water all around, a column that closes the hole, and a wave that runs away from it.
                    _effects.Wade(foot, 2.6f);
                    if (_isle != null) _legWater!.Land(_isle, foot);
                    WaterMarks.Ring(foot, 9);
                    WaterMarks.Foam(foot, 34, 20);
                    for (int n = 0; n < 9; n++) { float a = n * Mathf.Tau / 9; var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); _plumes.Surge(foot + way * 14, Vector3.Up.Cross(way), 1.55f, 0.015f * (n % 4)); }
                    for (int n = 0; n < 3; n++) _plumes.Column(foot + new Vector3(3 * Mathf.Sin(n * 2.1f), 0, 3 * Mathf.Cos(n * 2.1f)), 6, 0.45f + 0.12f * n);
                }
                else
                {
                    _effects.Tread(foot, 2.8f);
                    _plumes.Roll(foot, 21, new Color(0.42f, 0.36f, 0.29f, 0.38f), 0);
                    _terrain.Scenery?.Fell(foot, 13, true, 0.3f);
                    Scars.Crater(foot, 8);
                }
                _terrain.Trails.Stain(foot, wet ? 30 : 13, wet, 240);
                _sounds.PlayAt(wet ? "giant_wade" : "giant_step", foot);
                Tread(foot, 1.6f, 80);
                _units.Feel(foot, 1);
                QuakeFar(foot, 0.75f);
                IsleStrides(foot, wet);
                break;
            case EventKind.IsleShoots when happened.Unit >= 0:
                if (_isle == null || Now.Isle is not { } shooter) break;
                IsleMark aim = shooter.Marks.LastOrDefault(m => m.Part == happened.Unit);
                _isleAims[happened.Unit] = (Mathf.Atan2(aim.X / 1000f - place.X, aim.Y / 1000f - place.Z), _clock + 6);
                _isleSalvos.Add((_clock + 1.5, happened.Unit, aim));
                break;
            case EventKind.IsleHits when happened.Other == 0:
                bool sea = BedAt(place.X, place.Z) < WaterLevel - 0.5f;
                place.Y = sea ? WaterLevel : HeightAt(place.X, place.Z);
                if (sea) { _plumes.Column(place, 2.6f); WaterMarks.Ring(place, 5); WaterMarks.Foam(place, 12, 8); }
                else { _effects.Explode(place, 2.6f); _plumes.Billow(place, 8, 10, new Color(0.36f, 0.31f, 0.25f, 0.45f), 0); Scars.Crater(place, 6); Scars.Burn(place, 11, 80); _terrain.Scenery?.Fell(place, 10, false, 0.6f); }
                _sounds.PlayAt("explode", place);
                Quake(place, 0.5f);
                break;
            case EventKind.IsleHits:
                BurnLine(place, happened);
                break;
            case EventKind.IslePartGone when happened.Unit < IslePlan.Heart:
                Vector3 hurt = _isle != null && Now.Isle is { } whole ? PlaceOfPart(whole, Math.Min(happened.Unit, IslePlan.Heart - 1)) with { X = place.X, Z = place.Z } : place;
                _effects.Explode(hurt, 3.4f);
                for (int n = 0; n < 5; n++) _plumes.Ball(hurt + new Vector3(6 * Mathf.Sin(n * 1.3f), 1.5f * n, 6 * Mathf.Cos(n * 1.3f)), 4.2f, 0.12f * n);
                _plumes.Scatter(hurt, 6, 26, 36, new Color(0.10f, 0.09f, 0.08f), 0.9f, hot: 1);
                _plumes.Fire(hurt, 5, 9);
                _sounds.PlayAt("giant_part", hurt);
                Shock.Send(hurt, 0.22f);
                QuakeFar(hurt, 0.9f);
                break;
            case EventKind.IsleFalls:
                _sounds.Play("giant_falls");
                _sounds.Excite(1);
                break;
        }
    }

    private readonly List<(double When, int Gun, IsleMark Mark)> _isleSalvos = [];

    /// <summary>The flash of its guns, a moment after the rings are there.</summary>
    private void FireIsle()
    {
        for (int n = _isleSalvos.Count - 1; n >= 0; n--)
        {
            (double when, int gun, IsleMark mark) = _isleSalvos[n];
            if (when > _clock) continue;
            _isleSalvos.RemoveAt(n);
            if (_isle == null || Now.Isle is not { } isle || isle.Lost[gun] != 0) continue;
            Vector3 mouth = _isle.MuzzleOf(gun), to = new Vector3(mark.X / 1000f - mouth.X, 0, mark.Y / 1000f - mouth.Z).Normalized();
            for (int k = 0; k < 3; k++) _plumes.Ball(mouth + to * 3 * k, 2.6f - 0.5f * k, 0.05f * k);
            for (int k = 0; k < 9; k++) _plumes.Puff(Plumes.Of.Smoke, mouth + to * k, to * _plumes.Any(9, 26) + Vector3.Up * 2, 2.2f, 2.6f, 2.2f, new Color(0.62f, 0.60f, 0.57f, 0.5f));
            _sounds.PlayAt("giant_hammer", mouth);
            QuakeFar(mouth, 0.35f);
        }
    }

    /// <summary>Both lights of it burn along the line.</summary>
    private void BurnLine(Vector3 place, Event happened)
    {
        if (_before.Isle?.Marks.FirstOrDefault(m => m.IsLine && m.X == happened.X && m.Y == happened.Y) is not { Reach: > 0 } mark || _isle == null) return;
        Vector3 from = new(mark.X / 1000f, 0, mark.Y / 1000f), to = new(mark.ToX / 1000f, 0, mark.ToY / 1000f);
        for (int n = 0; n <= 16; n++)
        {
            Vector3 at = On(from.Lerp(to, n / 16f)) + Vector3.Up * 0.5f;
            bool wet = BedAt(at.X, at.Z) < WaterLevel - 0.4f;
            foreach (Vector3 eye in IsleModel.Eyes) if (n % 2 == 0) _effects.LanternRay(_isle.On(eye + new Vector3(0, 0, 4)), at, new Color(1.9f, 0.9f, 0.3f));
            if (wet) { _effects.Vent(at, Vector3.Up * 16, 3.5f, 260, 0.03f); WaterMarks.Foam(at, 9, 6); }
            else { _plumes.Fire(at, 3.2f, 5 + n % 4, 1, 0.03f * n); Scars.Burn(at, 9, 90); }
        }
        _terrain.Scenery?.Fell(On((from + to) / 2), 20, false, 0.5f);
        _sounds.PlayAt("giant_light", On((from + to) / 2));
        Quake(On((from + to) / 2), 0.6f);
    }

    /// <summary>At night its eyes go over the land, its windows shine on the sea, and its lighthouse turns.</summary>
    private void LightIsle(NightView night, float level)
    {
        if (_isle == null || Now.Isle is not { } isle) return;
        Vector3 lamp = _isle.LampAt, middle = _isle.Body.Origin with { Y = level };
        float since = isle.FellAt > 0 ? (Now.Tick - isle.FellAt) / (float)Tide.TicksPerSecond : -1, shines = since < 0 ? isle.Act < 3 ? 1 : 0 : Mathf.SmoothStep(22, 24, since), turn = (float)_clock * 0.5f;
        if (shines > 0)
        {
            var way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            night.Beam(lamp, lamp + way * 190 + Vector3.Down * 26, 1.4f, 17, White * 0.5f * shines);
        }
        if (since >= 0) return;
        night.Glow(middle, 118, Steam * (isle.State == IsleState.Sleeps ? 0.10f : isle.Act == 1 ? 0.24f : 0.55f));
        if (isle.Act == 3) night.Glow(middle, 150, Molten * 0.8f);
        for (int n = 0; n < 2; n++)
        {
            Vector3 eye = _isle.On(IsleModel.Eyes[n] + new Vector3(0, 0, 4)), to = _isle.Look with { Y = level } - eye;
            float far = Math.Min(170, to.Length()), heading = Mathf.Atan2(to.X, to.Z);
            night.Cone(eye + to.Normalized() * 14, heading, far, 34, White * 0.9f * _isle.Open);
            night.Beam(eye, eye + to.Normalized() * far, 4, 15, White * 0.45f * _isle.Open);
        }
    }
}
