using Godot;

namespace TidebreakWars.Game;

/// <summary>Who serves on ships, guns, tanks and in bases. The bodies are made by tools/soldiers/crews.py, one file each in assets/crews.</summary>
public enum CrewKind { Sailor, Gunner, Matros, Kanonier, Worker, Smith, Driver, Tankist, Medic, Guard, Conscript }

/// <summary>
/// Draws all who serve at a post: they have the bodies, the faces and the cloth of soldiers, wear the coat of their country and the colour of their side, and
/// go through the shader of the soldiers. What they do are the movements of tools/soldiers/posts.py. One drawing for each kind and level of detail, whatever
/// the number of men. Only for the eye: they are no targets and block nothing. docs/crews.md
/// </summary>
public sealed class Posts
{
    private const int Levels = 4;
    private const string Folder = "res://assets/crews/";
    private static readonly string[] _files = [.. Enum.GetValues<CrewKind>().Select(k => k switch { CrewKind.Guard => "res://assets/units/riflemen", CrewKind.Conscript => "res://assets/units/conscripts", _ => Folder + "crew-" + k.ToString().ToLowerInvariant() })]; // no text
    private static readonly Mesh[]?[] _shapes = new Mesh[]?[_files.Length];
    private static readonly ShaderMaterial?[] _paints = new ShaderMaterial?[_files.Length];

    /// <summary>The files of all but the two that are soldiers, for whoever loads them before a match.</summary>
    public static IEnumerable<string> AllFiles => _files.Where(f => f.StartsWith(Folder)).SelectMany(f => (string[])[f + ".glb", f + "_colour.webp", f + "_detail.webp"]); // no text

    /// <summary>What has to be worked out once for each file, so that nothing of it is left when the match begins.</summary>
    public static IEnumerable<(string File, Action Make)> Work => Enumerable.Range(0, _files.Length).Where(k => _files[k].StartsWith(Folder)).Select(k => (_files[k] + ".glb", (Action)(() => ShapesOf(k))));

    private static string StyleOf(int kind) => (CrewKind)kind switch { CrewKind.Guard => "rifle", CrewKind.Conscript => "old", _ => "crew" }; // no text

    private static readonly SoldierMoves?[] _moves = new SoldierMoves?[_files.Length];
    private static SoldierMoves MovesOf(int kind) => _moves[kind] ??= SoldierMoves.Of(StyleOf(kind)); // asked for each man in each picture

    private static Mesh[] ShapesOf(int kind)
    {
        if (_shapes[kind] is { } known && known.All(GodotObject.IsInstanceValid)) return known;
        string file = _files[kind] + ".glb"; // no text
        if (!file.StartsWith(Folder)) return [.. UnitModels.LoadLevels(file)[..3], UnitModels.LoadLevels(file)[4]]; // not kept: they may be given back
        var found = new Mesh?[Levels];
        Node scene = Ahead.Load<PackedScene>(file).Instantiate();
        foreach (Node part in scene.GetChildren()) if (part is MeshInstance3D shape) found[part.Name.ToString()[^1] - '0'] = shape.Mesh;
        scene.Free();
        for (int level = Levels - 2; level >= 0; level--) found[level] ??= found[level + 1];
        found[3] = Coarser.Man((ArrayMesh)found[2]!, 220, serves: true);
        return _shapes[kind] = found!;
    }

    private static ShaderMaterial PaintOf(int kind)
    {
        if (_paints[kind] is { } known && GodotObject.IsInstanceValid(known)) return known;
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://soldier.gdshader") };
        paint.SetShaderParameter("colour_map", Ahead.Load<Texture2D>(_files[kind] + "_colour.webp")); // no text
        paint.SetShaderParameter("detail_map", Ahead.Load<Texture2D>(_files[kind] + "_detail.webp")); // no text
        paint.SetShaderParameter("moves", MovesOf(kind).Picture);
        paint.SetShaderParameter("sign_", new Vector4(0.10f, 0.05f, 0, 0)); // from afar a head hardly grows here: many look out of something
        if ((CrewKind)kind is CrewKind.Matros or CrewKind.Kanonier or CrewKind.Smith or CrewKind.Tankist or CrewKind.Conscript) paint.SetShaderParameter("plain", new Color("9c8a66"));
        paint.SetShaderParameter("own_head", 1f);
        UnitModels.TellSkin(paint);
        return _paints[kind] = paint;
    }

    /// <summary>Who stands there when the other union has taken it: its own people.</summary>
    /// <param name="coat">The paint of its side, as Paint.Of gives it. Nobody's keeps those it was made for.</param>
    public static CrewKind Under(CrewKind kind, Color coat)
    {
        int country = (int)(coat.A / 2);
        if (country > 9) return kind;
        bool soviet = country > 4;
        return kind switch
        {
            CrewKind.Sailor or CrewKind.Matros => soviet ? CrewKind.Matros : CrewKind.Sailor,
            CrewKind.Gunner or CrewKind.Kanonier => soviet ? CrewKind.Kanonier : CrewKind.Gunner,
            CrewKind.Worker or CrewKind.Smith => soviet ? CrewKind.Smith : CrewKind.Worker,
            CrewKind.Guard or CrewKind.Conscript => soviet ? CrewKind.Conscript : CrewKind.Guard,
            _ => kind,
        };
    }

    // ---- What each one did in the last picture ----

    private struct Did { public string? Move; public double Since, Seen; public float Row, Was; }

    private readonly Dictionary<int, Did> _did = [];
    private readonly Throng?[] _lists = new Throng?[_files.Length * Levels];
    private readonly Node _parent;
    private readonly Aabb _field;
    private Vector3 _eye;
    private float _points;
    private double _clock, _swept;

    /// <summary>How many are drawn now: for the self-test.</summary>
    internal int Count => _lists.Sum(list => list?.Count ?? 0);

    /// <param name="parent">Whoever shows them: the lists are its children.</param>
    /// <param name="kinds">Those who can come. All others cost nothing.</param>
    public Posts(Node parent, Aabb field, params ReadOnlySpan<CrewKind> kinds)
    {
        (_parent, _field) = (parent, field);
        foreach (CrewKind kind in kinds) Load((int)kind);
    }

    public bool Knows(CrewKind kind) => _lists[(int)kind * Levels] != null;

    private void Load(int kind)
    {
        Mesh[] shapes = ShapesOf(kind);
        ShaderMaterial paint = PaintOf(kind);
        for (int level = 0; level < Levels; level++)
            _lists[kind * Levels + level] = Throng.Under(_parent, shapes[level], paint, _field, level < 3 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
    }

    public void Begin(Vector3 eye, float points, double clock)
    {
        foreach (Throng? list in _lists) list?.Begin();
        (_eye, _points, _clock) = (eye, points, clock);
        if (_clock < _swept - 1) { _did.Clear(); _swept = _clock; } // the clock begins anew with a match
        else if (_clock > _swept + 20)
        {
            _swept = _clock;
            foreach ((int key, Did one) in _did) if (one.Seen < _clock - 5) _did.Remove(key);
        }
    }

    public void End() { foreach (Throng? list in _lists) list?.End(); }

    /// <summary>How long one round of a movement takes, in s, and how far it goes, in m of a man who is not drawn larger.</summary>
    public static (float Seconds, float Stride) Of(CrewKind kind, string move) { SoldierMoves.Move one = MovesOf((int)kind)[move]; return (one.Seconds, one.Stride); }

    /// <summary>Development only, --does=carry: all do this, so that one can look at it.</summary>
    private static readonly string? Does = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--does="))?[7..]; // no text

    /// <summary>One man.</summary>
    /// <param name="key">His own number, always the same: from one movement he goes over to the next, and does not jump.</param>
    /// <param name="move">What he does, by its name in posts.py (or in moves.py for the two kinds of soldiers).</param>
    /// <param name="part">How far he is with it: 1 is a whole round.</param>
    /// <param name="coat">The paint of his side, as Paint.Of gives it.</param>
    public void Put(CrewKind kind, int key, in Transform3D where, string move, float part, Color coat, float twist = 0)
    {
        if (Does is { } wish && MovesOf((int)kind).Knows(wish)) (move, part) = (wish, (float)(_clock / MovesOf((int)kind)[wish].Seconds % 1));
        float high = _points / Math.Max(1, (where.Origin - _eye).Length()) * where.Basis.Y.Length() * 1.85f; // points of the picture
        if (high < 7) return;
        int level = high > 300 ? 0 : high > 110 ? 1 : high > 42 ? 2 : 3;
        float row = MovesOf((int)kind)[move].At(part), changed = 1, was = row;
        if (level < 3) // from afar nobody sees him jump
        {
            _did.TryGetValue(key, out Did did);
            if (!ReferenceEquals(did.Move, move)) did = new Did { Move = move, Was = did.Move == null || did.Seen < _clock - 0.5 ? -1 : did.Row, Since = _clock };
            (did.Seen, did.Row) = (_clock, row);
            if (did.Was >= 0) (was, changed) = (did.Was, Mathf.SmoothStep(0, 0.45f, (float)(_clock - did.Since)));
            _did[key] = did;
        }
        int man = key % 3 + 1, who = (key / 3 % 16 + 16) % 16;
        _lists[(int)kind * Levels + level]!.Put(where, coat, new Color(4 * who + Math.Clamp(twist, -1.4f, 1.4f), row, was, Math.Min(changed, 0.999f) + 4 * man));
    }
}
