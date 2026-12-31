using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The middle of a bridge that falls: it sags, breaks from the middle outwards, and its pieces tip and fall into the water,
/// where they lie until the bridge is built up again. It follows the clock of the match.
/// </summary>
public sealed partial class BridgeFall : Node3D
{
    private const float Span = 8, Sags = 0.95f, Pulls = 8, PierFoot = -9; // m, seconds, m/s², m under the road
    private enum State { Whole, Loose, Sinks, Lies }

    private sealed class Piece
    {
        public required MeshInstance3D Body;
        public required Vector3 Home, Rest, Heart;   // where it belongs, how it is turned at the end, its middle in its own model
        public required float Breaks;
        public required bool Stays, Leans;    // its place is taken by the broken end; it leans on what stands and looks out of the water
        public State State;
        public Vector3 Place, Way, Turned, Turning;
        public float Sunk;
    }
    private sealed record Pier(MeshInstance3D Body, float Along, float Tips, float Side);

    private readonly List<Piece> _pieces = [];
    private readonly List<Pier> _piers = [];
    private readonly List<(Node3D Body, float Breaks, float Side)> _ends = [];
    private readonly Landscape _land;
    private readonly float _middle, _half;
    private static readonly ArrayMesh?[] _parts = new ArrayMesh?[6];
    private float _age = -1;

    /// <param name="start">Where the first span that falls begins, in m along the bridge.</param>
    /// <param name="spans">How many fall.</param>
    public BridgeFall(Landscape land, float start, int spans, int seed)
    {
        (_land, _half, _middle, Visible) = (land, spans * Span / 2, start + spans * Span / 2, false);
        var dice = new Random(seed * 71 + 3);
        float Off(float reach) => (dice.NextSingle() * 2 - 1) * reach;
        for (int n = 0; n < spans; n++)
        {
            float middle = start + Span * (n + 0.5f);
            // The spans at both ends are cut across too, because half of each goes on hanging there.
            bool edge = n == 0 || n == spans - 1;
            for (int part = edge ? 0 : 4; part < (edge ? 4 : 6); part++)
            {
                float x = edge ? part % 2 == 0 ? -2 : 2 : 0, z = part is 0 or 1 or 4 ? -4 : 4, off = middle + x - _middle, away = Math.Abs(off) / _half;
                bool stays = n == 0 && x < 0 || n == spans - 1 && x > 0;
                // The end towards the middle goes down first, and the other one points out of the water.
                float side = Math.Abs(off) > 0.5f ? -Math.Sign(off) : z > 0 ? 1 : -1;
                var piece = new Piece
                {
                    Body = new MeshInstance3D { Mesh = Part(part), MaterialOverride = Scenery.Paint("bridge-span") }, Home = new Vector3(middle, 0, 0), Heart = new Vector3(x, -0.8f, z),
                    Breaks = stays ? Sags + 1.1f : Sags + 1.0f * away + 0.30f * dice.NextSingle(), Stays = stays, Leans = edge,
                    Rest = new Vector3(Off(0.30f) + (edge ? Math.Sign(z) * 0.35f : 0), Off(0.25f), -side * (edge ? 0.75f + 0.25f * dice.NextSingle() : 1.05f + 0.25f * dice.NextSingle())),
                };
                piece.Turning = new Vector3(Off(0.25f), Off(0.15f), -side * (0.65f + 0.35f * dice.NextSingle()));
                AddChild(piece.Body);
                _pieces.Add(piece);
            }
        }
        for (int n = 1; n < spans; n++)
        {
            var body = Model("bridge-pier");
            AddChild(body);
            float along = start + Span * n;
            _piers.Add(new Pier(body, along, Sags + 0.7f + 0.9f * Math.Abs(along - _middle) / _half, along < _middle - 0.1f ? 1 : along > _middle + 0.1f ? -1 : dice.Next(2) * 2 - 1));
        }
        foreach (int side in (ReadOnlySpan<int>)[1, -1])
        {
            var hinge = new Node3D { Position = new Vector3(_middle - side * _half, 0, 0) }; // the broken end hangs on the part that stands
            MeshInstance3D body = Model("bridge-broken");
            body.Transform = new Transform3D(side > 0 ? Basis.Identity : new Basis(Vector3.Up, Mathf.Pi), new Vector3(side * Span / 2, 0, 0));
            hinge.AddChild(body);
            AddChild(hinge);
            _ends.Add((hinge, Sags + 1.1f, side));
        }
    }

    private static MeshInstance3D Model(string name) => new() { Mesh = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[1], MaterialOverride = Scenery.Paint(name) };

    /// <summary>A quarter of a span, or a half (4 and 5): the triangles whose middle lies in it, so that the edges are ragged.</summary>
    private static ArrayMesh Part(int part)
    {
        if (_parts[part] is { } known && IsInstanceValid(known)) return known;
        Godot.Collections.Array data = ((ArrayMesh)UnitModels.LoadLevels("res://assets/scenery/bridge-span.glb")[1]).SurfaceGetArrays(0);
        Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var cut = Shards.Cut(data, points, p => part >= 4 ? p.Z < 0 == (part == 4) : (p.X < 0 ? 0 : 1) + (p.Z < 0 ? 0 : 2) == part);
        return _parts[part] = cut;
    }

    /// <summary>The bridge falls now.</summary>
    public void Begin() { Stand(); _age = 0; Visible = true; }

    /// <summary>It fell long ago.</summary>
    public void Lie(float level)
    {
        Begin();
        _age = 100;
        foreach (Piece piece in _pieces) { piece.State = State.Lies; piece.Sunk = 100; piece.Turned = Lying(piece); piece.Place = piece.Home + piece.Heart; piece.Place.Y = Bed(piece); }
        Place(level);
    }

    /// <summary>The bridge stands again.</summary>
    public void Stand()
    {
        (_age, Visible) = (-1, false);
        _harm = -1;
        foreach (Piece piece in _pieces) (piece.State, piece.Place, piece.Way, piece.Turned, piece.Sunk) = (State.Whole, piece.Home + piece.Heart, Vector3.Zero, Vector3.Zero, 0);
    }

    public bool Fallen => _age >= 0;

    private int _harm = -1;

    /// <summary>It still stands, but it is hit: 0 not badly, 1 it sags and is black in places, 2 it sags deep, its pieces stand askew and some are gone.</summary>
    /// <returns>Whether it is drawn here and not whole.</returns>
    public bool Hurts(int harm)
    {
        if (Fallen) { _harm = -1; return false; }
        if (harm == _harm) return harm > 0;
        _harm = harm;
        if (!(Visible = harm > 0)) return false;
        foreach ((Node3D body, _, _) in _ends) body.Visible = false;
        foreach (Pier pier in _piers) pier.Body.Transform = new Transform3D(Basis.Identity, new Vector3(pier.Along, 0, 0));
        for (int n = 0; n < _pieces.Count; n++)
        {
            Piece piece = _pieces[n];
            float off = (piece.Home.X + piece.Heart.X - _middle) / _half, sag = (harm > 1 ? 0.75f : 0.28f) * (1 - off * off), luck = (n * 0.618f + 0.3f) % 1;
            var turned = Basis.FromEuler(new Vector3((luck - 0.5f) * 0.10f * harm, 0, 2 * sag * off / _half + (luck - 0.5f) * 0.05f * harm));
            piece.Body.Transform = new Transform3D(turned, piece.Home + piece.Heart + Vector3.Down * (sag + 0.12f * harm * luck) - turned * piece.Heart);
            piece.Body.Visible = harm < 2 || piece.Stays || n % 5 != 2;
            piece.Body.MaterialOverride = luck < 0.3f * harm + 0.15f ? Burnt : Scenery.Paint("bridge-span");
        }
        return true;
    }

    private static ShaderMaterial? _burnt;
    private static ShaderMaterial Burnt { get { if (_burnt == null) { _burnt = (ShaderMaterial)Scenery.Paint("bridge-span").Duplicate(); _burnt.Tell("tint", new Vector3(0.30f, 0.27f, 0.25f)); } return _burnt; } }

    // Everything in here is measured from the road at the beginning of the bridge.
    private Vector3 InWorld(Vector3 at) => GetParent<Node3D>().Transform * at;
    private float Bed(Piece piece) { Vector3 there = InWorld(piece.Place); return _land.HeightAt(there.X, there.Z) - GetParent<Node3D>().Position.Y is var bed && piece.Leans ? Math.Max(bed + 2.6f, -3.5f) : bed + 0.7f; }
    /// <summary>In the middle it lies down flat at last, so that ships can go over it.</summary>
    private static Vector3 Lying(Piece piece) => piece.Leans ? piece.Rest : piece.Rest * new Vector3(1, 1, Mathf.Lerp(1, 0.15f, Mathf.SmoothStep(2.6f, 5.5f, piece.Sunk)));

    /// <summary>Call it for every picture.</summary>
    public void Show(float level, float delta, Effects effects)
    {
        if (_age is < 0 or > 14 || delta <= 0) return;
        float before = _age, sea = level - GetParent<Node3D>().Position.Y;
        _age += delta;
        if (before < 0.02f) for (int n = -1; n <= 1; n++) effects.Explode(InWorld(new Vector3(_middle + n * 5, 0, n * 4)), n == 0 ? 1.7f : 1.0f);
        foreach (Piece piece in _pieces)
        {
            switch (piece.State)
            {
                case State.Whole:
                    // The road sags like a rope, and its pieces lean with it.
                    float off = (piece.Home.X + piece.Heart.X - _middle) / _half, sag = Mathf.Pow(Math.Min(1.3f, _age / Sags), 2) * Mathf.Clamp(-sea * 0.45f, 0.35f, 1.25f);
                    piece.Place = piece.Home + piece.Heart + Vector3.Down * sag * (1 - off * off);
                    piece.Turned = new Vector3(0, 0, 2 * sag * off / _half);
                    if (_age < piece.Breaks) break;
                    effects.Crumbles(InWorld(piece.Place), 1);
                    piece.State = piece.Stays ? State.Lies : State.Loose;
                    piece.Way = new Vector3(-off * 1.2f, 1.2f, Math.Sign(piece.Heart.Z) * 0.8f);
                    break;
                case State.Loose:
                    piece.Way += Vector3.Down * Pulls * delta;
                    piece.Place += piece.Way * delta;
                    piece.Turned += piece.Turning * delta;
                    float bed = Bed(piece);
                    if (sea > bed + 0.2f && piece.Place.Y < sea - 0.2f)
                    {
                        piece.State = State.Sinks;
                        Vector3 splash = InWorld(piece.Place with { Y = sea });
                        effects.Plunge(splash, piece.Leans ? 1.5f : 2.2f);
                        if (piece.Heart.Z > 0) Shock.Send(splash, piece.Leans ? 0.02f : 0.03f);
                    }
                    else if (piece.Place.Y < bed) { piece.State = State.Sinks; for (int n = 0; n < 3; n++) effects.Snap(InWorld(piece.Place), 1.8f); }
                    break;
                case State.Sinks:
                    // The water holds it up. It comes to rest as it will lie.
                    piece.Sunk += delta;
                    piece.Way = piece.Way.Lerp(Vector3.Down * (piece.Sunk < 1.4f ? 0.45f : 1.5f), 1 - Mathf.Exp(-delta * 5));
                    piece.Place += piece.Way * delta;
                    piece.Turned = piece.Turned.Lerp(Lying(piece), 1 - Mathf.Exp(-delta * 1.6f));
                    piece.Place.Y = Math.Max(piece.Place.Y, Bed(piece));
                    if (piece.Sunk is > 1 and < 6 && piece.Place.Y < sea) effects.Bubble(InWorld(piece.Place with { Y = sea + 0.1f }), 2.6f, delta * 0.13f);
                    break;
            }
        }
        foreach ((_, float breaks, float side) in _ends) if (before < breaks && _age >= breaks) for (int n = -1; n <= 1; n++) effects.Crumbles(InWorld(new Vector3(_middle - side * (_half - 4), -1, n * 5)), 1.2f);
        foreach (Pier pier in _piers) if (before < pier.Tips + 0.8f && _age >= pier.Tips + 0.8f && sea > PierFoot + 2) effects.Plunge(InWorld(new Vector3(pier.Along + pier.Side * 3, sea, 0)), 1.0f);
        Place(level);
    }

    private void Place(float level)
    {
        foreach (Piece piece in _pieces)
        {
            piece.Body.Visible = !piece.Stays || piece.State == State.Whole;
            Basis turned = Basis.FromEuler(piece.Turned);
            piece.Body.Transform = new Transform3D(turned, piece.Place - turned * piece.Heart);
        }
        foreach (Pier pier in _piers)
        {
            // It turns over its foot, first slowly, and the water stops it.
            float part = Mathf.Clamp((_age - pier.Tips) / 2.4f, 0, 1), lean = part * part * (3 - 2 * part) * 1.30f * -pier.Side;
            var turned = new Basis(Vector3.Back, lean);
            pier.Body.Transform = new Transform3D(turned, new Vector3(pier.Along, PierFoot, 0) + turned * new Vector3(0, -PierFoot, 0));
        }
        foreach ((Node3D body, float breaks, float side) in _ends)
        {
            float after = _age - breaks;
            body.Visible = after >= 0;
            // It drops into its place and nods once.
            body.Rotation = new Vector3(0, 0, side * (after < 0.45f ? 0.17f * (1 - after * after / 0.2025f) : 0.035f * Mathf.Exp(-(after - 0.45f) * 4) * Mathf.Sin((after - 0.45f) * 11)));
        }
    }
}
