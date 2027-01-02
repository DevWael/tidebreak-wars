using Godot;
using TidebreakWars.Rules;
using Part = TidebreakWars.Game.WallShapes.Part;

namespace TidebreakWars.Game;

/// <summary>
/// Draws walls and gates with one list for each shape and union, and what is left of a piece that was shot down. The lists
/// are only written when something about them has changed, so walls that just stand there cost the processor nothing.
/// </summary>
public partial class WallModels : Node3D
{
    /// <summary>In m: how high a wall is, and where a shot at it lands.</summary>
    public const float Top = 3.3f, Middle = 1.9f;
    private const int Parts = 7, Post = 3;          // shapes of a union; every third piece of a long run has a post
    private const float Hidden = 4.8f;              // m below its place: nothing of a new piece is seen
    private const float RiseTime = 0.8f, GateTime = 1.3f; // seconds
    private const int GateReach = 13, MostStones = 440, StonesOfPiece = 20, MostSmoke = 24;
    private const float RubbleStays = 60, RubbleSinks = 3;

    /// <summary>A piece that does not stand there yet, or light on one that does.</summary>
    /// <param name="Over">It lies around a piece that stands.</param>
    public readonly record struct Ghost(int Cell, bool Gate, Color Colour, bool Over);

    /// <summary>What the screen knows of a piece from one picture to the next.</summary>
    private sealed class Piece
    {
        public WallView View;
        public int Joined = -1;                     // which neighbours it had when its parts were laid: see Neighbours
        public int Torn;                            // neighbours that were shot down: it ends there without a post, until somebody repairs it
        public float Up, Open;                      // how far it has come up, and how far a gate is open
        public Vector3 Hit;                         // where the last shot struck it, from its middle. Nothing: nobody saw it
        public bool Wanted;                         // somebody wants to go through the gate
        public Vector3 Place;                       // the middle on the ground
        public readonly List<(Part Part, Transform3D Where, float Lamp)> Laid = [];
    }

    private readonly Battle _battle;
    private readonly Landscape _land;
    private readonly MultiMesh[] _groups = new MultiMesh[2 * Parts], _ghosts = new MultiMesh[Parts];
    private readonly Dictionary<MultiMesh, Node3D> _draws = [];
    private readonly int[] _next = new int[2 * Parts], _nextGhost = new int[Parts];
    private readonly Dictionary<int, Piece> _pieces = []; // by the north-west cell
    private readonly List<int> _gone = [];
    private readonly Random _random = new(11);
    private int _tick = -1, _shown;
    private bool _changed;
    private readonly WallShapes.Coast _coast;
    private readonly WallGuards _guards; // who stands on the towers of the gates

    public WallModels(Battle battle, Landscape land)
    {
        (_battle, _land) = (battle, land);
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        Union own = battle.Match.Setup.Players[Battle.Player].Union;
        _coast = land.Air.Snow > 0.3f ? WallShapes.Coast.Ice : land.Id is "salt-coast" or "nile-delta" ? WallShapes.Coast.Sand : WallShapes.Coast.Stone;
        AddChild(_guards = new WallGuards(field));
        for (int union = 0; union < 2; union++)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://wall.gdshader") };
            paint.SetShaderParameter("walls_map", Ahead.Load<Texture2D>(BuildingModels.WallsFile));
            for (int part = 0; part < Parts; part++)
            {
                ArrayMesh mesh = WallShapes.Of((Union)union, (Part)part, _coast);
                _groups[union * Parts + part] = Group(mesh, paint, (Part)part is Part.Sill ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On);
                if (union == (int)own) _ghosts[part] = Group(mesh, new ShaderMaterial { Shader = GD.Load<Shader>("res://wall_ghost.gdshader"), RenderPriority = 2 }, GeometryInstance3D.ShadowCastingSetting.Off);
            }
        }

        MultiMesh Group(Mesh mesh, Material paint, GeometryInstance3D.ShadowCastingSetting shadow)
        {
            var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = 16, VisibleInstanceCount = 0 };
            AddChild(_draws[group] = new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CastShadow = shadow, CustomAabb = field });
            return group;
        }
    }

    private Union UnionOf(int player) => _battle.Match.Setup.Players[player].Union;
    private Map Map => _battle.Map;
    private float Ground(float x, float z) => _land.HeightAt(x, z);
    private Vector3 MiddleOf(int cell) => new(cell % Map.Width * 2 + 2, 0, cell / Map.Width * 2 + 2);

    // ---- The shape of a line ----

    private static readonly Vector3[] Ways = [Vector3.Right, Vector3.Back, Vector3.Left, Vector3.Forward];
    private int Beside(int cell, int way) => way switch { 0 => cell + Wall.Wide, 1 => cell + Wall.Wide * Map.Width, 2 => cell - Wall.Wide, _ => cell - Wall.Wide * Map.Width };

    /// <summary>What stands on a cell: 0 nothing that belongs to it, 1 a wall, 2 a gate.</summary>
    private delegate int Stands(int cell);

    /// <summary>Two bits for each of the four sides: what stands there.</summary>
    private int Neighbours(int cell, Stands stands) { int all = 0; for (int way = 0; way < 4; way++) all |= stands(Beside(cell, way)) << way * 2; return all; }
    private static int At(int joined, int way) => joined >> way * 2 & 3;
    private static bool IsStraight(int joined) => At(joined, 0) > 0 && At(joined, 2) > 0 && At(joined, 1) + At(joined, 3) == 0 || At(joined, 1) > 0 && At(joined, 3) > 0 && At(joined, 0) + At(joined, 2) == 0;
    /// <summary>Along which way a gate or a piece at an end lies: 0 along x, 1 along z.</summary>
    private static int AlongOf(int joined, bool gate) => gate && (At(joined, 0) == 2 || At(joined, 2) == 2) ? 0 : gate && (At(joined, 1) == 2 || At(joined, 3) == 2) ? 1 : At(joined, 0) + At(joined, 2) > 0 || At(joined, 1) + At(joined, 3) == 0 ? 0 : 1;

    /// <summary>Lays the parts of a piece on the ground.</summary>
    private void Lay(int cell, bool gate, int joined, Stands stands, Action<Part, Transform3D, float> put)
    {
        Vector3 middle = MiddleOf(cell);
        middle.Y = Ground(middle.X, middle.Z);
        if (gate)
        {
            int along = AlongOf(joined, true);
            Vector3 way = Ways[along], a = Edge(way), b = Edge(-way);
            // From one edge to the other in one plane.
            var lean = new Basis(new Vector3(way.X, (a.Y - b.Y) / 4, way.Z), Vector3.Up, Across(way));
            Vector3 low = middle with { Y = (a.Y + b.Y) / 2 };
            put(Part.Sill, new Transform3D(lean, low), 0);
            put(Part.Leaf, new Transform3D(lean, low), 0);
            for (int end = along; end < 4; end += 2)
                if (At(joined, end) != 2) put(Part.Tower, new Transform3D(new Basis(Ways[end], Vector3.Up, Across(Ways[end])), (end == along ? a : b) + Ways[end] * 0.9f), 1);
            return;
        }
        int sides = 0;
        for (int way = 0; way < 4; way++) if (At(joined, way) > 0) { Arm(way); sides++; }
        if (sides < 2)
        {
            // An end, or a piece that stands alone: it fills its ground too, with a post where it stops.
            int along = AlongOf(joined, false);
            for (int way = along; way < 4; way += 2)
            {
                if (At(joined, way) > 0) continue;
                Arm(way);
                Tower(middle + Ways[way] * 1.2f);
            }
        }
        else if (!IsStraight(joined)) Tower(middle);
        else if ((cell % Map.Width + cell / Map.Width) / Wall.Wide % Post == 0 && Enumerable.Range(0, 4).All(w => At(joined, w) == 0 || At(joined, w) == 1 && Neighbours(Beside(cell, w), stands) is (1 | 1 << 4) or (1 << 2 | 1 << 6))) Tower(middle); // only between plain pieces, not close to a gate or a corner

        Vector3 Edge(Vector3 way) { Vector3 edge = middle + way * 2; edge.Y = Ground(edge.X, edge.Z); return edge; }
        // Each piece stands level, so on a slope the line goes down in steps. Here and there somebody has put sacks on it.
        void Arm(int way) => put((cell / Wall.Wide * 7 + cell / Map.Width * 5 + way / 2) % 11 is 1 or 4 or 7 && IsStraight(joined) ? Part.Armed : Part.Arm, new Transform3D(new Basis(Ways[way], Vector3.Up, Across(Ways[way])), middle), 0);
        void Tower(Vector3 at) => put(Part.Post, new Transform3D(Basis.Identity, at with { Y = Ground(at.X, at.Z) }), 0);
        static Vector3 Across(Vector3 way) => new(-way.Z, 0, way.X);
    }

    // ---- Every picture ----

    public void Show(Snapshot now, float level, float delta, Effects effects, Sounds sounds)
    {
        ShowStones(delta, level);
        if (_shown < 3) { Warm(); return; }
        if (now.Walls.Count == 0 && _pieces.Count == 0) return;
        if (now.Tick != _tick || _pieces.Count != now.Walls.Count) { _tick = now.Tick; Follow(now); }
        bool moves = false;
        int smokes = 0;
        foreach (Piece piece in _pieces.Values)
        {
            bool waits = piece.Up < 1 && piece.View.Rises > Wall.RisesFor;
            if (piece.Up < 1 && !waits)
            {
                piece.Up = Math.Min(1, piece.Up + delta / RiseTime);
                moves = true;
                if (piece.Place.Y > level - 0.3f) effects.WallRises(piece.Place, delta);
            }
            if (piece.View.Gate && piece.Open != (piece.Wanted ? 1 : 0))
            {
                if (piece.Open is 0 or 1) sounds.PlayAt("gate", piece.Place);
                piece.Open = Mathf.MoveToward(piece.Open, piece.Wanted ? 1 : 0, delta / GateTime);
                if (piece.Open is 0 or 1 && piece.Place.Y > level) effects.WallRises(piece.Place, 0.35f); // it comes down with its whole weight
                moves = true;
            }
            // Badly hit pieces smoke a little. Not all of a long line at the same time.
            if (piece.Up >= 1 && piece.View is { Rises: 0, Health: < 0.5f } && smokes < MostSmoke && now.Sees(piece.Place)) { smokes++; effects.Burn(piece.Place + new Vector3(Math.Clamp(piece.Hit.X, -1.2f, 1.2f), piece.View.Health < 0.25f ? 1.0f : Top - 1.6f, Math.Clamp(piece.Hit.Z, -0.6f, 0.6f)), piece.View.Health < 0.25f ? 0.26f : 0.12f, delta * (piece.View.Health < 0.25f ? 0.8f : 0.45f)); }
        }
        if (moves || _changed) Write();
        _changed = false;
        Guard(now, delta);
    }

    private void Guard(Snapshot now, float delta)
    {
        if (!Dressing.Shows) return;
        _guards.Begin(_battle.Camera, delta);
        foreach (Piece piece in _pieces.Values)
        {
            if (!piece.View.Gate || piece.Up < 1 || piece.View.Health < 0.45f || !now.Sees(piece.Place)) continue;
            foreach ((Part part, Transform3D where, _) in piece.Laid)
                if (part == Part.Tower) _guards.Put(piece.View.Cell * 4 + (where.Basis.X.X + where.Basis.X.Z > 0 ? 1 : 0), where, WallShapes.DeckOf(UnionOf(piece.View.Player)), Paint.Of(piece.View.Side, piece.View.Player), UnionOf(piece.View.Player), piece.Wanted);
        }
        _guards.End();
    }

    /// <summary>All shapes are drawn behind the loading screen, or the first wall would hold up a frame.</summary>
    private void Warm()
    {
        bool last = ++_shown == 3;
        foreach (MultiMesh group in _groups.Concat(_ghosts))
        {
            group.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50));
            Shown(group, last ? 0 : 1);
        }
    }

    // An empty list is not drawn at all.
    private void Shown(MultiMesh group, int count) { group.VisibleInstanceCount = count; _draws[group].Visible = count > 0; }

    /// <summary>Compares the pieces with what the player knows after a tick.</summary>
    // What a wall asks about its neighbours. It is one function for all walls, so that nothing is made for each of them in each tick.
    private Stands? _same;
    private Snapshot _looks = null!;
    private int _side;
    private int SameSide(int cell) => _looks.WallAt(cell) is { } next && next.Side == _side ? next.Gate ? 2 : 1 : 0;
    private void LayInto(Piece piece, WallView wall, int joined, Stands same) => Lay(wall.Cell, wall.Gate, joined, same, (part, where, lamp) => piece.Laid.Add((part, where, lamp)));

    private void Follow(Snapshot now)
    {
        _gone.Clear();
        foreach ((int cell, Piece piece) in _pieces) if (now.WallAt(cell) is not { } still || still.Number != piece.View.Number) _gone.Add(cell);
        foreach (int cell in _gone) _pieces.Remove(cell);
        _changed |= _gone.Count > 0;
        foreach (WallView wall in now.Walls)
        {
            if (!_pieces.TryGetValue(wall.Cell, out Piece? piece))
            {
                Vector3 place = MiddleOf(wall.Cell);
                // A new piece has as little health as time. One that is only repaired stands already.
                bool grows = wall.Rises > 0 && wall.Health < 1.02f - 0.9f * Math.Min(1, wall.Rises / (float)Wall.RisesFor);
                _pieces[wall.Cell] = piece = new Piece { View = wall, Up = grows ? Math.Clamp((Wall.RisesFor - wall.Rises) / (RiseTime * Tide.TicksPerSecond), 0, 1) : 1, Place = place with { Y = Ground(place.X, place.Z) } };
                _changed = true;
            }
            if (wall.Rises > 0 && piece.View.Rises == 0 && piece.Up >= 1) piece.Torn = 0;
            (_looks, _side) = (now, wall.Side);
            int joined = Neighbours(wall.Cell, _same ??= SameSide);
            for (int way = 0; way < 4; way++) if (At(joined, way) == 0) joined |= piece.Torn & 3 << way * 2;
            if (joined != piece.Joined || wall.Gate != piece.View.Gate)
            {
                piece.Laid.Clear();
                LayInto(piece, wall, joined, _same);
                (piece.Joined, _changed) = (joined, true);
            }
            _changed |= Math.Abs(wall.Health - piece.View.Health) > 0.004f || wall.Player != piece.View.Player;
            piece.View = wall;
            piece.Wanted = wall.Gate && IsWanted(now, piece);
        }
        // Both halves of a gate open together.
        for (int round = 0; round < 2; round++)
            foreach (Piece piece in _pieces.Values)
                if (piece.View.Gate && !piece.Wanted)
                    for (int way = 0; way < 4; way++) piece.Wanted |= At(piece.Joined, way) == 2 && _pieces.TryGetValue(Beside(piece.View.Cell, way), out Piece? other) && other.Wanted;
    }

    /// <summary>A friend is in the gate, or drives near it.</summary>
    private static bool IsWanted(Snapshot now, Piece gate)
    {
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Team[i] != gate.View.Side || now.Kind[i] is Mover.Fixed or Mover.Air) continue;
            float x = now.Place[i].X - gate.Place.X, z = now.Place[i].Z - gate.Place.Z, far = x * x + z * z;
            if (far < 14 || now.Moving[i] && far < GateReach * GateReach) return true;
        }
        return false;
    }

    /// <summary>A leaf is heavy: it starts slowly, and the three of a gate go one after the other. That of NATO is pressed down by oil, the one of the Soviet Union hangs on a chain and goes tooth by tooth.</summary>
    private float Goes(Piece piece)
    {
        int cell = piece.View.Cell, late = (cell % Map.Width + cell / Map.Width) / Wall.Wide % 3;
        float part = Math.Clamp(piece.Open * 1.3f - late * 0.15f, 0, 1);
        if (UnionOf(piece.View.Player) == Union.Nato) return Mathf.SmoothStep(0, 1, Mathf.SmoothStep(0, 1, part));
        float teeth = part * 7, tooth = MathF.Floor(teeth);
        return Math.Min(1, (tooth + Mathf.SmoothStep(0.15f, 0.85f, teeth - tooth)) / 7);
    }

    /// <summary>A shot lands on a piece: from there it breaks.</summary>
    public void Strikes(Vector3 place, Vector3 way)
    {
        // The rules name the piece. The shot itself may end a little before it.
        for (float on = 0; on < 3.1f; on += 1)
            if (On(place.X + way.X * on, place.Z + way.Z * on) is { } piece)
            {
                Vector3 to = (place - way * 1.5f - piece.Place) with { Y = 0 };
                if (piece.Hit != Vector3.Zero && piece.View.Health < 0.75f) to = piece.Hit.Lerp(to, 0.25f); // the gap grows and does not jump
                piece.Hit = to == Vector3.Zero ? Vector3.Back : to;
                _changed = true;
                return;
            }
    }

    /// <summary>A great gun fires near: dust falls out of the joints of up to six pieces.</summary>
    public void Trembles(Vector3 place, float reach, float much, Effects effects)
    {
        if (_pieces.Count == 0) return;
        int left = 6, cells = (int)(reach / 4);
        for (int z = -cells; z <= cells && left > 0; z++)
            for (int x = -cells; x <= cells && left > 0; x++)
                if (On(place.X + x * 4, place.Z + z * 4) is { Up: >= 1 } piece) { effects.Crumbs(piece.Place + Vector3.Up * (Top - 0.3f), much); left--; }
    }

    /// <summary>Where a part was hit, as wall.gdshader reads it.</summary>
    private static float Struck(Piece piece, Transform3D where, bool tower)
    {
        int own = piece.View.Cell * 31 % 17;
        Vector3 hit = piece.Hit == Vector3.Zero ? new Vector3(own % 5 - 2, 0, own % 2 * 2 - 1) * 0.6f : piece.Hit, on = where.Basis.Transposed() * (piece.Place + hit - where.Origin);
        return tower ? 60 + Mathf.Atan2(on.X, on.Z) : Math.Clamp(on.X, -4, 4) + (on.Z > 0 ? 20 : 0);
    }

    private void Write()
    {
        Array.Clear(_next);
        foreach (Piece piece in _pieces.Values)
        {
            if (piece.Up <= 0) continue;
            Vector3 down = Vector3.Down * Hidden * (1 - Mathf.SmoothStep(0, 1, piece.Up)), leaf = Vector3.Down * WallShapes.LeafHigh * Goes(piece); // it goes down into the ground
            Color colour = Paint.Of(piece.View.Side, piece.View.Player), look = new(piece.View.Rises > 0 && piece.Up < 1 ? 0 : 1 - piece.View.Health, 0, 0, 0);
            if (piece.View.Rises > 0 && piece.View.Health < 1.02f - 0.9f * Math.Min(1, piece.View.Rises / (float)Wall.RisesFor)) look.R = 0; // it is new, not hurt
            else if (piece.Torn != 0) look.R = Math.Max(look.R, 0.32f);
            int union = (int)UnionOf(piece.View.Player) * Parts;
            foreach ((Part part, Transform3D where, float lamp) in piece.Laid)
                Crowds.Put(_groups[union + (int)part], _next[union + (int)part]++, where with { Origin = where.Origin + down + (part == Part.Leaf ? leaf : Vector3.Zero) }, colour, look with { G = part is Part.Leaf or Part.Sill ? 0 : Struck(piece, where, part is Part.Post or Part.Tower), B = lamp });
        }
        for (int union = 0; union < 2; union++) for (int part = 0; part < Parts; part++) if ((Part)part != Part.Stone) Shown(_groups[union * Parts + part], _next[union * Parts + part]);
    }

    /// <summary>Shows pieces that are not built, or lights up some that are. An empty list hides them all.</summary>
    public void ShowGhosts(List<Ghost> ghosts, Snapshot now)
    {
        if (_shown < 3 || ghosts.Count == 0 && _nextGhost.Sum() == 0) return;
        Array.Clear(_nextGhost);
        var laid = new Dictionary<int, bool>();
        foreach (Ghost ghost in ghosts) laid[ghost.Cell] = ghost.Gate;
        foreach (Ghost ghost in ghosts)
        {
            Color colour = ghost.Colour.SrgbToLinear();
            // What lies over a wall is a little larger, so that it shines around it.
            Basis more = ghost.Over ? Basis.FromScale(new Vector3(1.0f, 1.02f, 1.12f)) : Basis.Identity;
            Lay(ghost.Cell, ghost.Gate, Neighbours(ghost.Cell, Same), Same, (part, where, _) => Crowds.Put(_ghosts[(int)part], _nextGhost[(int)part]++, where with { Basis = where.Basis * (part == Part.Post && ghost.Over ? Basis.FromScale(new Vector3(1.08f, 1.02f, 1.08f)) : more) }, colour, default));
        }
        for (int part = 0; part < Parts; part++) Shown(_ghosts[part], _nextGhost[part]);

        int Same(int cell) => laid.TryGetValue(cell, out bool gate) ? gate ? 2 : 1 : now.WallAt(cell) is { } wall && wall.Side == Sides.Own ? wall.Gate ? 2 : 1 : 0;
    }

    /// <summary>How many pieces and parts of gates are drawn as ghosts, for the self-test.</summary>
    public (int Arms, int Leaves) GhostsShown => (_nextGhost[(int)Part.Arm] + _nextGhost[(int)Part.Armed], _nextGhost[(int)Part.Leaf]);
    /// <summary>How far the gate on a cell is open, from 0 to 1, for the self-test.</summary>
    public float OpenAt(int cell) => _pieces.GetValueOrDefault(cell)?.Open ?? 0;
    /// <summary>How many stones lie or fly about, for the self-test.</summary>
    public int Stones => _stones.Count;

    // ---- On top of it and under the mouse ----

    /// <summary>How far a place is from the middle line of a piece, in m.</summary>
    private static float FarFrom(Piece piece, float x, float z)
    {
        x -= piece.Place.X; z -= piece.Place.Z;
        bool across = At(piece.Joined, 0) + At(piece.Joined, 2) > 0, along = At(piece.Joined, 1) + At(piece.Joined, 3) > 0;
        return Math.Min(along ? Math.Abs(x) : 9, across || !along ? Math.Abs(z) : 9);
    }

    private Piece? On(float x, float z) => _pieces.Count > 0 && x >= 0 && z >= 0 && x < Map.Wide * 2 && z < Map.High * 2 ? _pieces.GetValueOrDefault(Wall.Corner(Map.Width, Map.CellAt((int)(x * 1000), (int)(z * 1000)))) : null;

    /// <summary>How much higher than the ground a soldier stands who climbs over a wall here.</summary>
    public float TopAt(float x, float z) => On(x, z) is { } piece && piece.Open < 0.3f ? Top * piece.Up * Mathf.SmoothStep(1.7f, 0.8f, FarFrom(piece, x, z)) : 0;

    /// <summary>The cell of the piece that is drawn at a point in space, or -1.</summary>
    public int Under(Vector3 point) => On(point.X, point.Z) is { } piece && FarFrom(piece, point.X, point.Z) < 1.1f && point.Y < piece.Place.Y + Top + 0.3f ? piece.View.Cell : -1;

    // ---- Rubble ----

    /// <summary>What lies there when a piece has fallen.</summary>
    private static Mason.Made Rubble(int union, WallShapes.Coast coast, int n) => (union, coast) switch
    {
        (0, WallShapes.Coast.Sand) => n % 3 == 0 ? Mason.Made.Basket : Mason.Made.Earth, (1, WallShapes.Coast.Sand) => Mason.Made.Mud, (_, WallShapes.Coast.Ice) => n % 3 == 0 && union == 1 ? Mason.Made.Wood : Mason.Made.Ice,
        (1, _) => n % 2 == 0 ? Mason.Made.Stone : Mason.Made.Brick, _ => n % 3 == 0 ? Mason.Made.Core : Mason.Made.Cast,
    };

    private struct Stone { public Vector3 Place, Way, Axis; public Basis Turn; public float Spin, Size, Age; public int Union; public Color Colour; public bool Steel, Rests; }
    private readonly List<Stone> _stones = [];
    private bool _stonesShown;

    /// <summary>A piece is shot to bits: some stones fall where it stood, others fly. They lie there for a while.</summary>
    public void Burst(Vector3 place, int player)
    {
        if (_stones.Count > MostStones) _stones.RemoveRange(0, StonesOfPiece);
        int cell = Wall.Corner(Map.Width, Map.CellAt((int)(place.X * 1000) - 1, (int)(place.Z * 1000) - 1)), joined = 0;
        if (_pieces.GetValueOrDefault(cell) is { } fallen)
        {
            joined = fallen.Joined;
            for (int way = 0; way < 4; way++) if (_pieces.GetValueOrDefault(Beside(cell, way)) is { } beside && beside.View.Side == fallen.View.Side) beside.Torn |= (fallen.View.Gate ? 2 : 1) << (way + 2) % 4 * 2;
        }
        Vector3 along = Ways[AlongOf(joined, false)];
        Color colour = Paint.Of(_battle.Match.World.SideOf(player), player);
        for (int n = 0; n < StonesOfPiece; n++)
        {
            bool heavy = n < 13;
            float angle = Any(0, Mathf.Tau), speed = heavy ? Any(0.6f, 2.6f) : Any(4, 9.5f);
            _stones.Add(new Stone
            {
                Place = place + along * Any(-1.8f, 1.8f) + Vector3.Up * Any(0.4f, heavy ? 2.2f : 3.2f), Way = new Vector3(Mathf.Cos(angle) * speed, heavy ? Any(0, 3) : Any(5, 11), Mathf.Sin(angle) * speed),
                Axis = new Vector3(Any(-1, 1), Any(-1, 1), Any(-1, 1) + 0.01f).Normalized(), Turn = new Basis(Vector3.Up, angle), Spin = Any(2, 9), Size = heavy ? Any(0.9f, 2.1f) : Any(0.4f, 0.85f),
                Union = (int)UnionOf(player), Colour = colour, Steel = n % 5 == 4,
            });
        }

        float Any(float from, float to) => from + (to - from) * _random.NextSingle();
    }

    private void ShowStones(float delta, float level)
    {
        if (_stones.Count == 0 && !_stonesShown || _shown < 3) return;
        _stones.RemoveAll(s => s.Age > RubbleStays + RubbleSinks);
        int[] next = [0, 0];
        for (int n = 0; n < _stones.Count; n++)
        {
            Stone stone = _stones[n];
            stone.Age += delta;
            if (!stone.Rests && delta > 0)
            {
                float step = Math.Min(delta, 0.05f), slow = stone.Place.Y < level ? 0.90f : 1; // the sea holds it back
                stone.Way = (stone.Way + Vector3.Down * 19 * step) * slow;
                stone.Place += stone.Way * step;
                stone.Turn = stone.Turn.Rotated(stone.Axis, stone.Spin * step).Orthonormalized();
                float floor = Ground(stone.Place.X, stone.Place.Z) + stone.Size * 0.2f;
                if (stone.Place.Y < floor)
                {
                    stone.Place.Y = floor;
                    stone.Rests = Math.Abs(stone.Way.Y) < 2.6f;
                    stone.Way = new Vector3(stone.Way.X * 0.5f, -stone.Way.Y * 0.3f, stone.Way.Z * 0.5f);
                    stone.Spin *= 0.5f;
                }
            }
            _stones[n] = stone;
            Vector3 sinks = Vector3.Down * 1.6f * Math.Max(0, (stone.Age - RubbleStays) / RubbleSinks);
            Crowds.Put(_groups[stone.Union * Parts + (int)Part.Stone], next[stone.Union]++, new Transform3D(stone.Turn * Basis.FromScale(stone.Steel ? new Vector3(0.3f, 0.3f, 1.5f) * stone.Size : Vector3.One * stone.Size), stone.Place + sinks), stone.Colour, new Color(0, 0, 0, stone.Steel ? stone.Union == 1 ? 3 : 1 : (int)Rubble(stone.Union, _coast, n)));
        }
        for (int union = 0; union < 2; union++) Shown(_groups[union * Parts + (int)Part.Stone], next[union]);
        _stonesShown = _stones.Count > 0;
    }
}
