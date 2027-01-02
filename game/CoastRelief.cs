using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The land of a coast for <see cref="CoastRelief"/>: its colours and its heights in one picture, a point for each cell of 2 m. It is made beside the drawing, and the last three stay.
/// </summary>
internal sealed class ReliefLand
{
    public string Id { get; private init; } = "";
    public int Wide { get; private init; }
    public int High { get; private init; }
    /// <summary>In 1/16 m from 8 m below the lowest sea on, a little out of focus: steps of whole numbers would be stairs on a slope.</summary>
    private byte[] _heights = [];
    private Image? _picture, _ice;
    private ImageTexture? _land, _frost;

    public float Shape => High / (float)Wide;
    /// <summary>The highest point in m.</summary>
    public float Top { get; private init; }

    public ImageTexture Land { get { Give(); return _land!; } }
    public ImageTexture? Ice { get { Give(); return _frost; } }

    // The textures are made where they are first drawn.
    private void Give()
    {
        if (_land != null) return;
        _land = Handed.Texture(_picture!);
        if (_ice != null) _frost = Handed.Texture(_ice);
        (_picture, _ice) = (null, null);
    }

    /// <param name="at">A place on it, from 0 to 1.</param>
    /// <returns>Its height in m. Beyond its edges is the floor of the sea.</returns>
    public float HeightAt(Vector2 at)
    {
        float x = at.X * Wide - 0.5f, y = at.Y * High - 0.5f;
        if (at.X < 0 || at.Y < 0 || at.X >= 1 || at.Y >= 1) return -8;
        int left = Math.Clamp((int)x, 0, Wide - 2), up = Math.Clamp((int)y, 0, High - 2), from = up * Wide + left;
        float a = Math.Clamp(x - left, 0, 1), b = Math.Clamp(y - up, 0, 1);
        return (Mathf.Lerp(Mathf.Lerp(_heights[from], _heights[from + 1], a), Mathf.Lerp(_heights[from + Wide], _heights[from + Wide + 1], a), b)) / 16 - 8;
    }

    /// <param name="most">Points of its longer side, for a small one.</param>
    public static ReliefLand Make(string id, int most = 0)
    {
        (Image Colour, Image Height, Image Ice) card = MapCard.Of(id);
        (Image colour, Image height, Image ice) = card;
        float scale = most / (float)Math.Max(colour.GetWidth(), colour.GetHeight());
        if (most > 0 && scale < 1)
        {
            int w = (int)(colour.GetWidth() * scale), h = (int)(colour.GetHeight() * scale);
            Image Less(Image of) { var copy = (Image)of.Duplicate(); copy.Resize(w, h, Image.Interpolation.Trilinear); return copy; }
            (colour, height, ice) = (Less(colour), Less(height), Less(ice));
        }
        int wide = colour.GetWidth(), high = colour.GetHeight();
        byte[] paint = colour.GetData(), heights = height.GetData(), frost = ice.GetData(), soft = new byte[wide * high], all = new byte[wide * high * 4];
        int top = 0;
        bool freezes = false;
        for (int y = 0; y < high; y++)
        {
            int up = Math.Max(0, y - 1) * wide, here = y * wide, down = Math.Min(high - 1, y + 1) * wide;
            for (int x = 0; x < wide; x++)
            {
                int left = Math.Max(0, x - 1), right = Math.Min(wide - 1, x + 1), at = here + x;
                int mean = (heights[(up + left) * 3] + 2 * heights[(up + x) * 3] + heights[(up + right) * 3] + 2 * heights[(here + left) * 3] + 4 * heights[at * 3] + 2 * heights[(here + right) * 3] + heights[(down + left) * 3] + 2 * heights[(down + x) * 3] + heights[(down + right) * 3] + 8) / 16;
                soft[at] = all[at * 4 + 3] = (byte)mean;
                (all[at * 4], all[at * 4 + 1], all[at * 4 + 2]) = (paint[at * 3], paint[at * 3 + 1], paint[at * 3 + 2]);
                top = Math.Max(top, mean);
                freezes |= frost[at * 3] > 127;
            }
        }
        return new()
        {
            Id = id, Wide = wide, High = high, _heights = soft, Top = top / 16f - 8,
            _picture = Image.CreateFromData(wide, high, false, Image.Format.Rgba8, all), _ice = freezes ? ice : null,
        };
    }

    // ---- The last ones ----

    private static readonly List<ReliefLand> _kept = [];
    private static readonly Dictionary<string, Task<ReliefLand>> _made = [];

    /// <summary>It, or nothing as long as it is made.</summary>
    public static ReliefLand? Of(string id)
    {
        if (_kept.FindIndex(l => l.Id == id) is >= 0 and var at) { ReliefLand known = _kept[at]; _kept.RemoveAt(at); _kept.Add(known); return known; }
        ReliefLand land;
        if (Soft.AtOnce) land = Make(id);
        else if (!_made.TryGetValue(id, out Task<ReliefLand>? work)) { _made[id] = Beside.Run(() => Make(id)); return null; }
        else if (!work.IsCompleted) return null;
        else { _made.Remove(id); land = work.Result; }
        Lay(land);
        return land;
    }

    /// <summary>For the first screen, which has it made beside the drawing: then it is there when the page opens.</summary>
    public static void Lay(ReliefLand land)
    {
        if (_kept.Any(l => l.Id == land.Id)) return;
        _kept.Add(land);
        if (_kept.Count > 3) _kept.RemoveAt(0);
    }
}

/// <summary>
/// A coast as land that stands out of the sea, seen from the south and from above, with the tide on it. Nothing of it is a model: the heights of the map are followed for each point of the
/// picture (docs/skirmish.md). That costs the graphics card something, so it is painted only when the sea has moved by a hand's breadth, and shown as a picture in between.
/// </summary>
public sealed partial class CoastRelief : Control
{
    private const float Rise = 7; // so many times higher than it is: from this far away a hill of 30 m is nothing
    private const float Pitch = 54 * Mathf.Pi / 180, Fov = 46 * Mathf.Pi / 180;
    /// <summary>A picture of the self-test is calculated by the processor: there it is rough, and the sea moves in large steps.</summary>
    private static readonly bool _rough = OS.GetCmdlineUserArgs().Contains("--rough"); // no text
    internal static float SeaStep => _rough ? 0.5f : 0.1f;

    private readonly SubViewport _view = new() { Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, GuiDisableInput = true };
    private readonly ColorRect _paint = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly ShaderMaterial _look = new() { Shader = _march };
    private ReliefLand? _land;
    private float _level = -1;
    private DayChoice _day;
    private Rect2 _room;
    private Vector3 _eye;
    private bool _old = true; // what is painted is not what is so

    /// <summary>The coast that is seen, or nothing yet.</summary>
    public string Shown => _land?.Id ?? ""; // no text
    /// <summary>How large the coast is, in points of its card.</summary>
    internal Vector2 Points => _land == null ? Vector2.Zero : new(_land.Wide, _land.High);
    /// <summary>Another coast, or the same one in another place.</summary>
    public event Action? Moved;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_view);
        _view.AddChild(_paint);
        _paint.Material = _look;
        Material = new ShaderMaterial { Shader = _seen };
        Resized += () => _old = true;
    }

    /// <summary>What is seen: call it in every picture. It costs nothing as long as nothing changes.</summary>
    /// <param name="sea">The height of the sea in m.</param>
    /// <param name="starts">The start places from 0 to 1: all of them are seen, and room for a sign above each.</param>
    /// <param name="room">Where on this part of the page the coast lies. The sea goes on around it.</param>
    internal void Look_(ReliefLand land, float sea, DayChoice day, Vector2[] starts, Rect2 room)
    {
        if (land == _land && Mathf.IsEqualApprox(sea, _level) && day == _day && room == _room && !_old || Size.X < 8 || room.Size.X < 8) return;
        bool moves = land != _land || room != _room || _old;
        (_land, _level, _day, _room, _old) = (land, sea, day, room, false);
        if (moves) Frame(starts);
        Vector2 grain = GetGlobalTransformWithCanvas().Scale * GetViewport().GetScreenTransform().Scale;
        var points = (Vector2I)(Size * Math.Clamp(Math.Max(grain.X, grain.Y), 0.5f, 2) * (_rough ? 0.4f : 1)).Round();
        if (_view.Size != points) _view.Size = points;
        (_paint.Size, _paint.Position) = (points, Vector2.Zero);
        float unit = Rise / (2 * land.Wide);
        foreach ((string name, Variant value) in (ReadOnlySpan<(string, Variant)>)[("land", land.Land), ("ice", land.Ice!), ("freezes", land.Ice != null && sea < 0.5f), ("size", Size), ("middle", Middle), ("focal", Focal), ("shape", land.Shape), ("unit", unit), ("level", sea), ("top", Math.Max(land.Top, sea)), ("eye", _eye), ("steps", _rough ? 20 : 56), // no text
            ("light", day switch { DayChoice.Night => new Vector3(0.34f, 0.46f, 0.68f), DayChoice.Dusk => new Vector3(1.02f, 0.80f, 0.66f), _ => Vector3.One })]) // no text
            _look.SetShaderParameter(name, value);
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        QueueRedraw();
        if (moves) Moved?.Invoke();
    }

    public override void _Draw()
    {
        if (_land != null) DrawTextureRect(_view.GetTexture(), new Rect2(Vector2.Zero, Size), false);
    }

    // ---- Where everything is seen ----

    private float Focal => Size.Y / 2 / MathF.Tan(Fov / 2);
    private Vector2 Middle => Size / 2;
    private static readonly Vector3 Ahead = new(0, -MathF.Cos(Pitch), -MathF.Sin(Pitch)), Up = new(0, -MathF.Sin(Pitch), MathF.Cos(Pitch));

    /// <summary>As near as possible: the far edge at the top of its room, all start places in it, and little of the near edge cut off.</summary>
    private void Frame(Vector2[] starts)
    {
        float shape = _land!.Shape, low = 0.5f, far = 5;
        for (int n = 0; n < 24; n++) { float way = (low + far) / 2; Stand(way); if (Fits()) far = way; else low = way; }
        Stand(far);

        // So far away the far edge lies at the top of the room when the camera looks at the right point of the coast.
        void Stand(float way)
        {
            float north = -3, south = 4;
            for (int n = 0; n < 24; n++) { float at = (north + south) / 2; _eye = new Vector3(0.5f, at, 0) - Ahead * way; if (Flat(new(0.5f, 0.03f)).Y > _room.Position.Y) north = at; else south = at; }
        }

        bool Fits()
        {
            if (Flat(new(0.04f, 0.06f)).X < _room.Position.X || Flat(new(0.96f, 0.06f)).X > _room.End.X || Flat(new(0.5f, 0.88f)).Y > _room.End.Y) return false;
            foreach (Vector2 one in starts) { Vector2 at = Flat(one); if (at.X < _room.Position.X + 40 || at.X > _room.End.X - 40 || at.Y > _room.End.Y - 36) return false; }
            return true;
        }

        Vector2 Flat(Vector2 at) => Seen(new Vector3(at.X, at.Y * shape, _level * Rise / (2 * _land.Wide)));
    }

    private Vector2 Seen(Vector3 at)
    {
        Vector3 from = at - _eye;
        float deep = Math.Max(0.01f, from.Dot(Ahead));
        return Middle + new Vector2(from.X, -from.Dot(Up)) / deep * Focal;
    }

    /// <summary>Where a place of the coast is seen on this part of the page.</summary>
    /// <param name="at">From 0 to 1.</param>
    internal Vector2 On(Vector2 at) => _land == null ? Middle : Seen(new Vector3(at.X, at.Y * _land.Shape, Math.Max(_land.HeightAt(at), _level) * Rise / (2 * _land.Wide)));

    /// <summary>How much larger something is there than in the middle of the picture.</summary>
    internal float Near(Vector2 at) => _land == null ? 1 : (Middle.Y / Focal + 1.1f) / Math.Max(0.1f, (new Vector3(at.X, at.Y * _land.Shape, 0) - _eye).Dot(Ahead));

    /// <summary>The other way: which place of the coast lies under a point of the page.</summary>
    internal Vector2 Under(Vector2 seen)
    {
        if (_land == null) return Vector2.Zero;
        Vector2 off = (seen - Middle) / Focal;
        Vector3 way = Ahead + new Vector3(off.X, 0, 0) - Up * off.Y;
        float unit = Rise / (2 * _land.Wide), from = (_eye.Z - Math.Max(_land.Top, _level) * unit) / -way.Z, to = (_eye.Z - _level * unit) / -way.Z;
        for (int n = 0; n <= 64; n++)
        {
            Vector3 at = _eye + way * Mathf.Lerp(from, to, n / 64f);
            var place = new Vector2(at.X, at.Y / _land.Shape);
            if (n == 64 || at.Z <= Math.Max(_land.HeightAt(place), _level) * unit) return place.Clamp(Vector2.Zero, Vector2.One);
        }
        return Vector2.Zero;
    }

    // ---- How it is painted ----

    // The colours of the sea are those of MapCard.Paint. Around the coast the sea goes on, and no edge of the map is seen.
    private static readonly Shader _march = new() { Code = """
        shader_type canvas_item;
        uniform sampler2D land : filter_linear, repeat_disable;
        uniform sampler2D ice : filter_linear, repeat_disable, hint_default_black;
        uniform bool freezes;
        uniform vec2 size;
        uniform vec2 middle;
        uniform float focal;
        uniform float shape;
        uniform float unit;
        uniform float level;
        uniform float top;
        uniform vec3 eye;
        uniform int steps;
        uniform vec3 light;
        const float PITCH = 0.942478;
        float ground(vec2 at) {
            vec2 place = vec2(at.x, at.y / shape);
            return any(lessThan(place, vec2(0.0))) || any(greaterThan(place, vec2(1.0))) ? level : max(textureLod(land, place, 0.0).a * 255.0 / 16.0 - 8.0, level);
        }
        void fragment() {
            vec2 off = (UV * size - middle) / focal;
            vec3 ahead = vec3(0.0, -cos(PITCH), -sin(PITCH)), up = vec3(0.0, -sin(PITCH), cos(PITCH)), way = ahead + vec3(off.x, 0.0, 0.0) - up * off.y;
            float from = (eye.z - top * unit) / -way.z, to = (eye.z - level * unit) / -way.z, step_ = (to - from) / float(steps), t = from;
            for (int n = 0; n < steps; n++) {
                vec3 at = eye + way * t;
                if (at.z <= ground(at.xy) * unit) break;
                t += step_;
            }
            // Between the last two steps the slope is found exactly, or every hill would have terraces.
            float near = max(from, t - step_), far = t;
            for (int n = 0; n < 6; n++) {
                float half_ = (near + far) * 0.5;
                vec3 at = eye + way * half_;
                if (at.z <= ground(at.xy) * unit) far = half_; else near = half_;
            }
            vec2 at = (eye + way * far).xy, place = vec2(at.x, at.y / shape);
            vec4 here = textureLod(land, clamp(place, vec2(0.0), vec2(1.0)), 0.0);
            vec3 c = here.rgb;
            float depth = level - (here.a * 255.0 / 16.0 - 8.0);
            vec3 deep = vec3(0.047, 0.184, 0.298);
            if (depth > 0.0) {
                vec3 sail = mix(vec3(0.122, 0.435, 0.541), deep, clamp((depth - 1.2) / 4.0, 0.0, 1.0)), wade = mix(vec3(0.435, 0.702, 0.682), c, 0.35), foam = mix(vec3(0.835, 0.922, 0.902), c, 0.5);
                c = freezes && textureLod(ice, place, 0.0).r > 0.5 ? vec3(0.737, 0.816, 0.859) : mix(mix(foam, wade, smoothstep(0.06, 0.16, depth)), sail, smoothstep(1.0, 1.4, depth));
            }
            vec2 edge = min(at, vec2(1.0, shape) - at);
            c = mix(deep * 0.9, c, smoothstep(0.0, 0.1, min(edge.x, edge.y)));
            // The far sea is darker: there the name of the coast stands.
            c *= mix(0.62, 1.0, smoothstep(0.0, 0.2, UV.y));
            COLOR = vec4(c * light, 1.0);
        }
        """ }; // no text

    /// <summary>What was painted, for a tile.</summary>
    internal Texture2D Seen_ => _view.GetTexture();

    private static readonly Shader _seen = new() { Code = "shader_type canvas_item;\n#include \"res://flat_light.gdshaderinc\"\nvoid fragment() { COLOR = as_shown(vec4(textureLod(TEXTURE, UV, 0.0).rgb, 1.0)); }" }; // no text
}

/// <summary>A coast in relief, as small as a tile: the same land and the same light as the large one, painted once. For a coast that is made by hand and for one that the game has drawn.</summary>
internal static class ReliefTile
{
    private const int Most = 384, MostKept = 24;
    private static readonly Dictionary<string, CoastRelief> _all = [];
    private static readonly Dictionary<string, Task<ReliefLand>> _made = [];

    /// <summary>The picture, or nothing as long as it is made beside the drawing.</summary>
    /// <param name="plan">Of a map that needs not be drawn first: see <see cref="CoastWork.IsReady"/>.</param>
    public static Texture2D? Of(MapPlan plan)
    {
        if (_all.TryGetValue(plan.Id, out CoastRelief? ready) && GodotObject.IsInstanceValid(ready))
        {
            if (ready.Shown != "") return ready.Seen_;
            if (!ready.IsNodeReady()) return null;
            ready.Look_(_lands[plan.Id], 1.2f, DayChoice.Day, [], new Rect2(6, 12, 318, 168));
            _lands.Remove(plan.Id);
            return ready.Seen_;
        }
        ReliefLand land;
        if (Soft.AtOnce) land = ReliefLand.Make(plan.Id, Most);
        else if (!_made.TryGetValue(plan.Id, out Task<ReliefLand>? work)) { _made[plan.Id] = Beside.Run(() => ReliefLand.Make(plan.Id, Most)); return null; }
        else if (!work.IsCompleted) return null;
        else { _made.Remove(plan.Id); land = work.Result; }
        if (_all.Count >= MostKept) { string first = _all.Keys.First(); _all[first].QueueFree(); _all.Remove(first); _lands.Remove(first); }
        _lands[plan.Id] = land;
        var view = _all[plan.Id] = new CoastRelief { Visible = false, Size = new Vector2(330, 150), Name = $"Tile{plan.Id}" }; // no text
        ((SceneTree)Engine.GetMainLoop()).Root.CallDeferred(Node.MethodName.AddChild, view); // a page can be under construction just now
        return null;
    }
    private static readonly Dictionary<string, ReliefLand> _lands = [];
}
