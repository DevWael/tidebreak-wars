using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws the walking island. There is only one, so each of its pieces is a thing of its own in the scene. Where all of them are follows from the match and the time
/// alone, so a saved match, a replay and the computer of a friend show the same. The pieces come from tools/blender/isle.py, the measures are those of src/Rules/Isle.cs.
/// </summary>
public sealed partial class IsleModel : Node3D
{
    private const string Shapes = "res://assets/scenery/isle.glb", DeckMap = "res://assets/scenery/isle_deck.webp"; // no text
    public static readonly string[] Needs = [Shapes, DeckMap];

    private const float Deck = IslePlan.Deck / 1000f, Stands = IslePlan.Stands / 1000f, Ankle = 6, Thigh = 50, Shin = 68, HipHigh = 11, StepHigh = 15;
    private const int Rocks = 10, Wedges = 3;
    private static readonly Vector3 PeakFoot = new(0, Deck, IslePlan.PeakAhead / 1000f), HeartAt = new(0, 31, IslePlan.PeakAhead / 1000f);
    /// <summary>The lamp of the lighthouse, on the wedge behind.</summary>
    public static readonly Vector3 Lamp = new(0, 75.5f, -19.5f);
    public static readonly Vector3[] Eyes = [new(15.5f, 5.5f, 73.5f), new(-15.5f, 5.5f, 73.5f)];
    private static readonly float[] WedgeWay = [-0.295f * Mathf.Pi, 0.345f * Mathf.Pi, 1.02f * Mathf.Pi];

    private readonly Dictionary<string, Mesh> _meshes = [];
    private readonly Dictionary<string, MeshInstance3D> _pieces = [];
    private readonly Dictionary<string, ShaderMaterial> _paints = [];
    private readonly Landscape _land;
    private readonly float[] _turrets = new float[5], _hurt = new float[15], _before = new float[15];
    private readonly Vector3[] _feet = new Vector3[6], _knees = new Vector3[6];
    private readonly Vector3[] _rockHeart = new Vector3[Rocks];
    private float _eyesAt, _sway, _swayed, _floor = float.NaN, _clock, _wet, _lids, _stares;
    public Transform3D Body { get; private set; } = Transform3D.Identity;
    /// <summary>Where its eyes look, in the world, and how far they are open.</summary>
    public Vector3 Look { get; private set; }
    public float Open => _lids;

    public IsleModel(Landscape land)
    {
        _land = land;
        var scene = Ahead.Load<PackedScene>(Shapes).Instantiate();
        foreach (MeshInstance3D shape in scene.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) _meshes[shape.Name.ToString()["level".Length..]] = shape.Mesh; // no text
        scene.Free();
        for (int n = 0; n < Rocks; n++) { _rockHeart[n] = _meshes[$"rock{n}"].GetAabb().GetCenter(); Put($"rock{n}"); }
        for (int n = 0; n < Wedges; n++) Put($"peak{n}");
        Put("core").SetShaderParameter("has_deck", true);
        foreach (string name in (string[])["hangar", "yard", "crane", "shield", "ball", "cradle", "heart", "cage"]) Put(name); // no text
        for (int n = 0; n < 5; n++) { Put($"gunbase{n}", "gunbase"); Put($"guntop{n}", "guntop"); }
        for (int n = 0; n < 6; n++) { Put($"thigh{n}", "thigh"); Put($"shin{n}", "shin"); Put($"foot{n}", "foot"); }
        for (int n = 0; n < 4; n++) Put($"ramp{n}", "ramp");
        for (int n = 0; n < 2; n++) { Put($"eye{n}", "eye").SetShaderParameter("eye", true); Put($"lid{n}", "lid"); }
    }

    private ShaderMaterial Put(string name, string? shape = null)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://isle.gdshader") };
        paint.SetShaderParameter("colour_layers", Ahead.Load<CompressedTexture2DArray>("res://assets/terrain/ground_colour.webp"));
        paint.SetShaderParameter("detail_layers", Ahead.Load<CompressedTexture2DArray>("res://assets/terrain/ground_detail.webp"));
        paint.SetShaderParameter("deck_map", Ahead.Load<Texture2D>(DeckMap));
        var piece = new MeshInstance3D { Mesh = _meshes[shape ?? name], MaterialOverride = paint };
        AddChild(piece);
        (_pieces[name], _paints[name]) = (piece, paint);
        return paint;
    }

    private void Tell(string piece, string what, float value) => _paints[piece].SetShaderParameter(what, value);
    private void Hang(string piece, Transform3D where, bool seen = true)
    {
        MeshInstance3D it = _pieces[piece];
        it.Visible = seen;
        if (seen) it.Transform = where;
    }

    private static Transform3D At(Vector3 place, float turn = 0) => new(new Basis(Vector3.Up, turn), place);
    public Vector3 On(Vector3 place) => Body * place;
    public Vector3 FootOf(int n) => _feet[n];
    public Vector3 KneeOf(int n) => _knees[n];
    /// <summary>Where the shells of a gun leave.</summary>
    public Vector3 MuzzleOf(int gun) => _pieces[$"guntop{gun}"].Transform * new Vector3(0, 5.5f, 21);
    public Vector3 LampAt => _pieces["peak2"].Transform * Lamp;

    /// <summary>How far something is after a while, from 0 to 1.</summary>
    private static float Part(float since, float from, float to) => Mathf.Clamp((since - from) / (to - from), 0, 1);

    public void Draw(IsleView isle, float tick, float level, float blend, IsleView? before, float delta, Color team, Func<int, float?> aims)
    {
        _clock += delta;
        const float second = Tide.TicksPerSecond;
        Vector2 place = before != null ? before.Place.Lerp(isle.Place, blend) : isle.Place, face = before != null ? before.Face.Lerp(isle.Face, blend) : isle.Face;
        float heading = Mathf.Atan2(face.X, face.Y), fell = isle.FellAt > 0 ? (tick - isle.FellAt) / second : -1, turned = (tick - isle.Turned) / second;
        float wanted = IsleView.FloorAt(_land, place.X, place.Y);
        bool jumps = float.IsNaN(_floor) || delta == 0;
        _floor = jumps || isle.Down ? wanted : Mathf.Lerp(_floor, wanted, 1 - Mathf.Exp(-0.8f * delta));
        float lift = isle.LiftAt(tick), high = _floor + Stands * lift;

        // It hangs to the side of the legs that are in the air, and it nods with every step.
        float side = 0, nod = 0;
        for (int n = 0; n < 6; n++)
        {
            (Vector3 to, Vector3 from, int lifted) = isle.Feet[n];
            float part = lifted > 0 ? Mathf.Clamp((tick - lifted) / IslePlan.LiftFor(isle.Act), 0, 1) : 1;
            Vector3 foot = from.Lerp(to, Mathf.SmoothStep(0.10f, 0.94f, part));
            foot.Y = Mathf.Lerp(from.Y, to.Y, part) + (part < 1 ? StepHigh * Mathf.Sin(Mathf.Pi * Mathf.Pow(part, 0.75f)) : 0) + Ankle;
            _feet[n] = foot;
            if (isle.Lost[IslePlan.FirstLeg + n] != 0) { side += 0.022f * Math.Sign(IslePlan.Feet[n].Side) * lift; nod += 0.016f * Math.Sign(IslePlan.Feet[n].Ahead) * lift; }
            else if (part < 1) side += 0.008f * Math.Sign(IslePlan.Feet[n].Side) * Mathf.Sin(Mathf.Pi * part);
        }
        (_sway, _swayed) = jumps ? (side, nod) : (Mathf.Lerp(_sway, side, 1 - Mathf.Exp(-1.8f * delta)), Mathf.Lerp(_swayed, nod, 1 - Mathf.Exp(-1.8f * delta)));
        float shakes = isle.State == IsleState.Shakes || isle.State == IsleState.Rises && tick - isle.Since < IslePlan.RisesFor * 0.4f ? 0.35f : fell is >= 0 and < 9 ? 0.5f : Part(turned, 5, 0) * (isle.Act > 1 && turned > 0 ? 0.5f : 0);
        float sinks = 0, leans = 0;
        if (fell >= 0)
        {
            // Its legs give way one after the other, it stands on the last ones for a moment, and then all of it comes down.
            float drop = Mathf.Pow(Part(fell, 4.2f, 8.4f), 2.3f), stagger = 0.18f * Mathf.SmoothStep(0.4f, 1.6f, fell) + 0.14f * Mathf.SmoothStep(2.4f, 3.4f, fell);
            float down = Math.Min(1, stagger * (1 - drop) + drop), bounce = fell > 8.4f ? 1.2f * Mathf.Exp(-(fell - 8.4f) * 1.3f) * Mathf.Sin((fell - 8.4f) * 3.4f) : 0;
            float rests = _land.HeightAt(place.X, place.Y) < -3 ? -9.5f - Deck + 10 : _floor;
            high = Mathf.Lerp(high, rests, down) + bounce - 2.2f * Mathf.SmoothStep(9, 30, fell);
            leans = 0.075f * Mathf.SmoothStep(0.6f, 3.4f, fell) * (1 - drop) + 0.028f * drop;
        }
        sinks += shakes * 0.25f * (Mathf.Sin(_clock * 31) + Mathf.Sin(_clock * 23.3f));
        float breath = isle.State == IsleState.Sleeps || fell > 9 ? 0 : 0.35f * Mathf.Sin(_clock * 0.55f) * lift;
        Basis turn = new Basis(Vector3.Up, heading) * new Basis(Vector3.Back, -_sway - leans + shakes * 0.002f * Mathf.Sin(_clock * 27)) * new Basis(Vector3.Right, _swayed + leans * 0.6f + 0.004f * Mathf.Sin(_clock * 0.7f) * lift);
        Body = new Transform3D(turn, new Vector3(place.X, high + sinks + breath, place.Y));

        // Its lights: out while it sleeps but for the village, and they flicker and go when it dies. Later the lighthouse comes back.
        float wakes = isle.State == IsleState.Sleeps ? 0 : isle.State == IsleState.Rises && isle.Act == 1 && isle.Gone == 0 ? Part((tick - isle.Since) / second, 4, 10) : 1;
        float lamps = fell < 0 ? 1 : fell < 7 ? (Mathf.Sin(_clock * 19) + Mathf.Sin(_clock * 31) > 0.9f * fell - 2.4f ? 0.9f : 0.08f) : 0;
        float burns = fell < 0 ? isle.Act == 3 ? 1.15f + 0.25f * Mathf.Sin(_clock * 5) : 0.85f + 0.12f * Mathf.Sin(_clock * 1.6f) : fell < 4.2f ? 1.2f + 2.2f * Part(fell, 0, 4.2f) : Mathf.Exp(-(fell - 4.2f) * 1.1f) * 3;
        _wet = isle.State == IsleState.Rises && tick - isle.Since > IslePlan.RisesFor * 0.35f ? 1 : Mathf.MoveToward(_wet, 0, delta / 26);
        float cracks = fell >= 0 ? Mathf.Min(1, burns) : isle.Act == 1 ? wakes * (0.30f + 0.5f * isle.Gone / IslePlan.Breaks) : 1;

        // ---- The rock ----
        float broke = isle.Broke > 0 ? (tick - isle.Broke) / second : -1;
        for (int n = 0; n < Rocks; n++)
        {
            string name = $"rock{n}";
            if (broke < 0) { Hang(name, Body); Paint(name, 0); continue; }
            Hang(name, FallenRock(isle, n, broke, level));
            Tell(name, "wet", broke is > 3 and < 40 ? 1 : 0);
            Tell(name, "lamps_on", 0);
            Tell(name, "cracks", 0);
        }
        float opens = isle.Act == 3 ? Mathf.SmoothStep(0.8f, 7.5f, turned) : 0;
        if (jumps && isle.Act == 3) opens = 1;
        for (int n = 0; n < Wedges; n++)
        {
            Vector3 way = new(Mathf.Sin(WedgeWay[n]), 0, Mathf.Cos(WedgeWay[n])), axis = Vector3.Up.Cross(way).Normalized(), root = PeakFoot + way * 26;
            var lean = new Basis(axis, 0.20f * opens);
            var open = new Transform3D(lean, root + lean * -root + way * 5.5f * opens + Vector3.Down * (n == 2 ? 15 : 21) * opens + Vector3.Up * opens * (1 - opens) * 2.5f * Mathf.Sin(_clock * 29 + n));
            Hang($"peak{n}", Body * open);
            Paint($"peak{n}", 0);
            Tell($"peak{n}", "cracks", Math.Max(cracks, opens));
        }
        if (fell > 22) Tell("peak2", "lamps_on", Mathf.SmoothStep(22, 24, fell) * (0.75f + 0.25f * Mathf.Sin(_clock * 0.9f)));

        // ---- The fortress ----
        Hang("core", Body);
        Paint("core", 0);
        float risen = opens * 21, spin = fell < 0 ? _clock * (0.25f + 0.9f * opens) : 0.25f * Mathf.Min(fell, 5);
        Transform3D heart = Body * At(HeartAt + Vector3.Up * risen);
        bool lives = fell is < 0 or < 60;
        float beat = 1 + 0.035f * Mathf.Sin(_clock * (2.2f + 3 * opens)) + (fell is > 0 and < 5 ? 0.12f * Part(fell, 0, 4.2f) : 0);
        Hang("heart", heart * new Transform3D(new Basis(Vector3.Up, spin).Scaled(Vector3.One * (fell > 4.2f ? 0.86f : beat)), Vector3.Zero), lives);
        Hang("cage", heart * new Transform3D(new Basis(new Vector3(0.2f, 1, 0.1f).Normalized(), -spin * 1.3f), Vector3.Zero));
        Hang("cradle", Body * At(new Vector3(0, Deck - 1.2f + Math.Max(0, risen - 5) * 1.0f, HeartAt.Z)), opens > 0.02f);
        foreach (string name in (string[])["heart", "cage", "cradle"]) Paint(name, 0); // no text
        Stand(IslePart.Hangar, 5, "hangar", At(new Vector3(0, Deck, 52)));
        Stand(IslePart.Yard, 6, "yard", At(new Vector3(-58, Deck, -24)));
        float yard = isle.Lost[6] != 0 ? Part((tick - isle.Lost[6]) / second, 0.3f, 2.2f) : 0;
        Hang("crane", Body * At(new Vector3(-52.8f, Deck + 17 - 9 * yard * yard, -19.8f)) * new Transform3D(new Basis(Vector3.Up, (yard > 0 ? 0.7f : 0.9f * Mathf.Sin(_clock * 0.13f) + 0.7f) + 2.2f) * new Basis(Vector3.Right, 0.55f * yard), Vector3.Zero));
        Paint("crane", yard > 0 ? 0.6f : 0);
        Stand(IslePart.Shield, 7, "shield", At(new Vector3(58, Deck, -24)));
        float ball = isle.Health[7] > 0 ? 1 : 0, full = Math.Max(0, isle.Shield);
        Hang("ball", Body * At(new Vector3(58, Deck + 9.6f + 0.4f * Mathf.Sin(_clock * 1.7f), -24), _clock * (0.4f + 2.2f * full)), ball > 0);
        Paint("ball", 0);
        Tell("ball", "lamps_on", (0.12f + 1.1f * full) * wakes * lamps);
        for (int n = 0; n < 5; n++)
        {
            var foot = new Vector3(IslePlan.Parts[n].Side / 1000f, Deck, IslePlan.Parts[n].Ahead / 1000f);
            Hang($"gunbase{n}", Body * At(foot));
            float rest = Mathf.Atan2(foot.X * 0.8f, n == 4 ? -60 : 60 + foot.Z), dead = isle.Lost[n] != 0 ? Part((tick - isle.Lost[n]) / second, 0, 1.4f) : 0;
            float to = dead == 0 && aims(n) is { } world ? Mathf.Wrap(world - heading, -Mathf.Pi, Mathf.Pi) : rest;
            _turrets[n] = jumps ? to : Mathf.RotateToward(_turrets[n], to, 0.7f * delta * (1 - dead));
            Hang($"guntop{n}", Body * At(foot + new Vector3(0, 2.7f - 1.4f * dead, 0)) * new Transform3D(new Basis(Vector3.Up, _turrets[n]) * new Basis(Vector3.Right, 0.13f * dead) * new Basis(Vector3.Back, (n % 2 == 0 ? 0.22f : -0.17f) * dead), Vector3.Zero));
            Paint($"gunbase{n}", dead * 0.5f);
            Paint($"guntop{n}", dead * 0.8f, n);
        }

        // ---- Its eyes, under the sill of the hangar ----
        float awake = fell >= 0 ? lamps : isle.State is IsleState.Sleeps ? 0 : isle.Act == 1 ? wakes * 0.72f : 1;
        _lids = jumps ? awake : Mathf.MoveToward(_lids, awake, delta * 0.6f);
        // They grow bright before it gets up, and before they burn a line.
        bool moves = isle.State is IsleState.Shakes or IsleState.Rises || isle.Marks.Any(m => m.IsLine);
        _stares = jumps ? moves ? 1 : 0 : Mathf.MoveToward(_stares, moves ? 1 : 0, delta * 0.7f);
        for (int n = 0; n < 2; n++)
        {
            float back = broke >= 0 ? -5.5f : 0;
            Vector3 at = Eyes[n] + new Vector3(0, 0, back), aim = Body.AffineInverse() * Look - at;
            float yaw = Mathf.Clamp(Mathf.Atan2(aim.X, Math.Max(1, aim.Z)), -0.6f, 0.6f), pitch = Mathf.Clamp(Mathf.Atan2(-aim.Y, Math.Max(20, aim.Z)), -0.1f, 0.6f);
            Hang($"eye{n}", Body * At(at) * new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, pitch), Vector3.Zero));
            Hang($"lid{n}", Body * At(at + new Vector3(0, 10.5f * _lids, 2.6f - 3.5f * Mathf.SmoothStep(0.5f, 1, _lids))), _lids < 0.98f);
            Paint($"eye{n}", 0);
            Tell($"eye{n}", "lamps_on", _lids * lamps * (isle.Act > 1 ? 1.2f : 0.9f));
            Tell($"eye{n}", "stares", _stares);
            Paint($"lid{n}", 0);
        }

        // ---- The ramps: they come out from under the deck while it goes down, and lie on the mud ----
        float outer = isle.State switch { IsleState.Sits => 1, IsleState.Kneels => Part((tick - isle.Since) / IslePlan.KneelsFor, 0.45f, 0.98f), IsleState.Shakes => 1 - Part((tick - isle.Since) / IslePlan.ShakesFor, 0.75f, 1), _ => 0 };
        if (fell > 0) outer = 0;
        for (int n = 0; n < 4; n++)
        {
            bool front = n < 2;
            float hand = n % 2 == 0 ? 1 : -1, way = front ? 0 : hand * Mathf.Pi / 2;
            float slide = Mathf.SmoothStep(0, 0.62f, outer), tip = Mathf.SmoothStep(0.55f, 1, outer);
            Vector3 root = front ? new(hand * IslePlan.RampSide / 1000f, Deck, IslePlan.RampTop / 1000f) : new(hand * IslePlan.SideRampTop / 1000f, Deck, IslePlan.SideRampAhead / 1000f);
            Vector3 ahead = new(Mathf.Sin(way), 0, Mathf.Cos(way)), end = Body * (root + ahead * 52);
            float slope = Mathf.Atan2(Deck - (Math.Max(_land.HeightAt(end.X, end.Z), _floor) - Body.Origin.Y), 52);
            Hang($"ramp{n}", Body * At(root + ahead * -46 * (1 - slide) + Vector3.Down * 5 * (1 - Mathf.SmoothStep(0.6f, 0.9f, outer))) * new Transform3D(new Basis(Vector3.Up, way) * new Basis(Vector3.Right, slope * tip), Vector3.Zero));
            Paint($"ramp{n}", 0);
        }

        for (int n = 0; n < 6; n++) DrawLeg(isle, n, tick, heading, fell, level);

        for (int n = 0; n < 15; n++)
        {
            _hurt[n] = isle.Health[n] < _before[n] ? 1 : Mathf.MoveToward(_hurt[n], 0, delta * 5);
            _before[n] = isle.Health[n];
        }

        void Paint(string piece, float broken, int part = -1)
        {
            Tell(piece, "lamps_on", lamps * (piece[0] == 'p' ? 1 : wakes)); // the village never sleeps
            Tell(piece, "burns", burns * Math.Max(wakes, 0.0f));
            Tell(piece, "cracks", cracks);
            Tell(piece, "broken", broken);
            Tell(piece, "wet", _wet);
            if (part >= 0) Tell(piece, "hurt", _hurt[part]);
            _paints[piece].SetShaderParameter("team", new Vector3(team.R, team.G, team.B));
        }
        void Stand(IslePart kind, int part, string piece, Transform3D where)
        {
            float dead = isle.Lost[part] != 0 ? Mathf.SmoothStep(0, 1, Part((tick - isle.Lost[part]) / second, 0.2f, 2.4f)) : 0;
            Hang(piece, Body * where);
            Paint(piece, dead, part);
        }
    }

    /// <summary>A leg bends so that its foot stands where the rules say. One that was shot off falls over and stays in the mud.</summary>
    private void DrawLeg(IsleView isle, int n, float tick, float heading, float fell, float level)
    {
        int part = IslePlan.FirstLeg + n, lost = isle.Lost[part];
        float hand = Math.Sign(IslePlan.Hips[n].Side), glow = 1;
        // Until it has stood up for the first time, nobody knows of them: they lie folded under it.
        float hides = isle.State == IsleState.Sleeps ? 1 : isle.State == IsleState.Rises && isle.Turned == 0 && isle.Walked == 0 ? 1 - Mathf.SmoothStep(0.10f, 0.62f, (tick - isle.Since) / IslePlan.RisesFor) : 0;
        foreach (string piece in (ReadOnlySpan<string>)[$"thigh{n}", $"shin{n}", $"foot{n}"]) _pieces[piece].Visible = hides < 1;
        if (hides >= 1) return;
        Vector3 hip = Body * new Vector3(IslePlan.Hips[n].Side / 1000f, HipHigh, IslePlan.Hips[n].Ahead / 1000f), foot = _feet[n];
        if (lost != 0 && isle.FellAt != lost)
        {
            // It lies beside the place where it was lost, half in the ground.
            float since = (tick - lost) / Tide.TicksPerSecond, over = Mathf.Pow(Mathf.Clamp(since / 3.6f, 0, 1), 2.2f);
            Vector3 lies = isle.LostAt[part], away = new Vector3(foot.X - hip.X, 0, foot.Z - hip.Z);
            var luck = new Vector3(Mathf.Sin(n * 2.4f + lost), 0, Mathf.Cos(n * 2.4f + lost));
            lies.Y = _land.HeightAt(lies.X, lies.Z);
            var flat = new Basis(Vector3.Up, n * 1.7f + lost * 0.01f) * new Basis(Vector3.Right, 0.06f) * new Basis(Vector3.Back, 0.7f);
            var up = new Basis(Vector3.Up, Mathf.Atan2(luck.X, luck.Z)) * new Basis(Vector3.Right, 1.2f);
            Quaternion way = up.GetRotationQuaternion().Slerp(flat.GetRotationQuaternion(), over);
            Vector3 heart = (lies + Vector3.Up * Mathf.Lerp(26, 0.6f, over)) - Vector3.Down * 0;
            Hang($"shin{n}", new Transform3D(new Basis(way), heart - new Basis(way) * new Vector3(0, 0, Shin * 0.45f)));
            Hang($"foot{n}", new Transform3D(new Basis(way) * new Basis(Vector3.Right, -1.3f), heart + new Basis(way) * new Vector3(0, 0, Shin * 0.55f)));
            // A stump of it still hangs from the hip.
            float drop = Mathf.SmoothStep(0, 1.2f, since);
            Vector3 out_ = (away.Normalized() * Mathf.Lerp(0.6f, 0.35f, drop) + Vector3.Up * Mathf.Lerp(0.7f, -0.9f, drop)).Normalized();
            Hang($"thigh{n}", Along(hip, out_, away));
            glow = 0;
        }
        else
        {
            Vector3 way = foot - hip, flat = new Vector3(way.X, 0, way.Z).Normalized();
            float far = Mathf.Clamp(way.Length(), 24, Thigh + Shin - 0.5f), cos = Mathf.Clamp((Thigh * Thigh + far * far - Shin * Shin) / (2 * Thigh * far), -1, 1);
            float pitch = Mathf.Asin(Mathf.Clamp(way.Y / Math.Max(0.1f, way.Length()), -1, 1)) + Mathf.Acos(cos);
            if (fell > 0) pitch = Mathf.Lerp(pitch, 0.35f, Mathf.SmoothStep(5, 9, fell) * 0.8f);
            pitch = Mathf.Lerp(pitch, -0.95f, hides);
            Vector3 up = flat * Mathf.Cos(pitch) + Vector3.Up * Mathf.Sin(pitch), knee = hip + up * Thigh;
            _knees[n] = knee;
            Hang($"thigh{n}", Along(hip, up, flat, back: true));
            Hang($"shin{n}", Along(knee, (foot - knee).Normalized(), flat));
            Hang($"foot{n}", new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(flat.X, flat.Z)), foot + Vector3.Up * 0.3f));
            if (fell > 1) glow = Math.Max(0, 1 - fell / 6);
        }
        float awake = isle.State == IsleState.Sleeps ? 0 : 1, broken = lost != 0 ? 0.25f : 0;
        foreach (string piece in (ReadOnlySpan<string>)[$"thigh{n}", $"shin{n}", $"foot{n}"])
        {
            Tell(piece, "burns", glow * awake * (0.15f + 0.5f * Mathf.Max(0, isle.Health[part])) * (isle.Lost[part] == 0 && isle.Health[part] < 0.35f ? 0.7f + 0.6f * Mathf.Sin(_clock * 17) : 1));
            Tell(piece, "lamps_on", glow * awake);
            Tell(piece, "broken", broken);
            Tell(piece, "wet", _wet);
            Tell(piece, "hurt", _hurt[part]);
        }

        // z runs along the leg, y points to the outside of its bend.
        static Transform3D Along(Vector3 from, Vector3 way, Vector3 outward, bool back = false)
        {
            Vector3 z = way.Normalized(), side = Vector3.Up.Cross(outward).Normalized();
            Vector3 y = z.Cross(side).Normalized();
            if (y.Y < 0 && back || !back && y.Dot(outward) < 0) y = -y;
            return new Transform3D(new Basis(y.Cross(z).Normalized(), y, z), from);
        }
    }

    /// <summary>A piece of the coast breaks off, turns over the edge, falls into the sea and sinks into the mud, where only its top looks out.</summary>
    private Transform3D FallenRock(IsleView isle, int n, float since, float level)
    {
        float waits = 0.35f + 0.31f * ((n * 7) % Rocks), t = Math.Max(0, since - waits);
        var start = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(isle.BrokeFace.X, isle.BrokeFace.Y)), new Vector3(isle.BrokeAt.X, IsleView.FloorAt(_land, isle.BrokeAt.X, isle.BrokeAt.Y) + Stands * isle.BrokeLift, isle.BrokeAt.Y));
        Vector3 heart = _rockHeart[n], out_ = new Vector3(heart.X, 0, heart.Z).Normalized(), way = start.Basis * out_, middle = start * heart;
        if (t <= 0) return isle.FellAt == 0 && since < waits ? Body : start;
        float speed = 5 + n % 3, bed = _land.HeightAt(middle.X + way.X * 26, middle.Z + way.Z * 26), rests = bed - 6.5f, falls = Math.Max(1, middle.Y - rests);
        // It slides first, and then nothing holds it.
        float hits = 0.7f + Mathf.Sqrt(2 * falls / 9.5f), air = Math.Min(t, hits), drop = 0.5f * 9.5f * Mathf.Pow(Math.Max(0, air - 0.7f), 2) + 0.6f * Math.Min(air, 0.7f);
        float after = Math.Max(0, t - hits), roll = (0.16f * Math.Min(air, 0.7f) + 0.30f * Math.Max(0, air - 0.7f)) + 0.10f * (1 - Mathf.Exp(-after * 1.5f));
        Vector3 place = middle + way * (speed * air + 2.5f * (1 - Mathf.Exp(-after))) + Vector3.Down * Math.Min(drop, falls);
        // The mud takes the rest of it, slowly.
        place += Vector3.Down * 6 * Mathf.SmoothStep(0, 1, Mathf.Clamp(after / 50, 0, 1));
        var turn = new Basis(Vector3.Up.Cross(way).Normalized(), roll) * new Basis(way, 0.10f * Mathf.Sin(n * 2.1f) * Math.Min(1, air));
        Basis basis = turn * start.Basis;
        return new Transform3D(basis, place - basis * heart);
    }

    /// <summary>When a piece of the rock hits the sea, in seconds after it broke, and where.</summary>
    public (float When, Vector3 Where) RockHits(IsleView isle, int n)
    {
        float waits = 0.35f + 0.31f * ((n * 7) % Rocks);
        var start = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(isle.BrokeFace.X, isle.BrokeFace.Y)), new Vector3(isle.BrokeAt.X, IsleView.FloorAt(_land, isle.BrokeAt.X, isle.BrokeAt.Y) + Stands * isle.BrokeLift, isle.BrokeAt.Y));
        Vector3 heart = _rockHeart[n], way = start.Basis * new Vector3(heart.X, 0, heart.Z).Normalized(), middle = start * heart;
        return (waits + 0.7f + Mathf.Sqrt(2 * Math.Max(1, middle.Y - 4) / 9.5f), middle + way * 20);
    }
    public const int RockCount = Rocks;

    /// <summary>Its eyes follow somebody.</summary>
    public void LookAt(Vector3 place, float delta) => Look = Look == Vector3.Zero || delta == 0 ? place : Look.Lerp(place, 1 - Mathf.Exp(-1.6f * delta));
}
