using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A small picture of the ground in view with everybody who lives and is seen. Smoke in front of them is thin and goes sooner: living.gdshaderinc and Effects.Engine.cs.
/// Trees in front of them get thin, calmly: for those there is a second number in each point that follows the first one in its own time (plant.gdshader).
/// It costs the graphics card no look for a point of the screen, only one for each corner of a puff.
/// </summary>
public sealed class Clearings(Landscape land)
{
    private const int Wide = 192; // points
    private readonly byte[] _points = new byte[Wide * Wide];
    private readonly Image _image = Image.CreateEmpty(Wide, Wide, false, Image.Format.Rg8);
    private byte[] _slow = new byte[Wide * Wide], _slowBefore = new byte[Wide * Wide];
    private readonly byte[] _both = new byte[2 * Wide * Wide];
    private const int Opens = 14, Closes = 7; // of 255 in a tick: a crown is thin after one second and whole again after two
    private ImageTexture? _picture;
    private Rect2 _area;
    private float _point = 1; // m
    private int _tick = -1;
    private Vector3 _eye;
    private bool _waits;

    // After a jump in a replay the new battle comes before the old one goes.
    private static Clearings? _shown;

    /// <summary>How near a living one is to a place, 0 to 1.</summary>
    public float At(Vector3 place)
    {
        int x = (int)((place.X - _area.Position.X) / _point), z = (int)((place.Z - _area.Position.Y) / _point);
        return x < 0 || z < 0 || x >= Wide || z >= Wide ? 0 : _points[z * Wide + x] / 255f;
    }

    /// <summary>Call it in every picture. It only works after a tick, or when the camera has left the picture.</summary>
    /// <param name="view">The ground in view, with a rim.</param>
    /// <param name="eye">The camera: who flies is marked where one sees him before the ground.</param>
    public void Show(Snapshot now, Catalogue types, Rect2 view, Vector3 eye, float level)
    {
        bool stays = _area.Encloses(view) && eye.DistanceSquaredTo(_eye) < 4;
        if (now.Tick == _tick && stays) return;
        // The picture after a tick has the most to do of all: this can wait for the next one.
        if (stays && !_waits) { _waits = true; return; }
        _waits = false;
        int ticks = _picture == null ? 255 : Math.Clamp(now.Tick - _tick, 0, 255);
        (_tick, _eye) = (now.Tick, eye);
        (Rect2 before, float point) = (_area, _point);
        // The size goes in steps and the corner by whole points, or the clearings would swim while the camera moves.
        float side = Mathf.Pow(1.25f, Mathf.Ceil(Mathf.Log(Math.Max(view.Size.X, view.Size.Y) * 1.1f) / Mathf.Log(1.25f)));
        _point = side / Wide;
        _area = new Rect2(((view.GetCenter() - Vector2.One * side / 2) / _point).Floor() * _point, Vector2.One * side);
        Array.Clear(_points);
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Remembered[i] || now.Within[i] >= 0 || now.IsInside(i) || now.Kind[i] == Mover.Fixed) continue;
            Vector3 place = now.Place[i];
            if (now.Kind[i] == Mover.Air && !now.Landed[i] && eye.Y > place.Y + 5) place = eye + (place - eye) * Math.Min(4, (eye.Y - Math.Max(level, land.HeightAt(place.X, place.Z)) - 1) / (eye.Y - place.Y));
            float x = (place.X - _area.Position.X) / _point - 0.5f, z = (place.Z - _area.Position.Y) / _point - 0.5f;
            if (x < 0 || z < 0 || x > Wide - 1 || z > Wide - 1) continue;
            float reach = Math.Max(1.2f, (UnitModels.LengthOf(types[now.Type[i]]) * 0.55f + 2) / _point);
            Mark(x, z, reach);
        }
        Follow(before, point, ticks);
        _image.SetData(Wide, Wide, false, Image.Format.Rg8, _both);
        if (_picture == null) _picture = ImageTexture.CreateFromImage(_image); else _picture.Update(_image);
        if (_shown != this) { _shown = this; RenderingServer.GlobalShaderParameterSet(Telling.Name("living_map"), _picture); }
        RenderingServer.GlobalShaderParameterSet(Telling.Name("living_area"), new Vector4(_area.Position.X, _area.Position.Y, 1 / side, 1));
    }

    /// <summary>The slow number of each point goes a step towards the quick one. When the picture has moved over the ground, it is taken along first.</summary>
    private void Follow(Rect2 before, float point, int ticks)
    {
        if (before != _area)
        {
            (_slow, _slowBefore) = (_slowBefore, _slow);
            Span<int> from = stackalloc int[Wide];
            for (int x = 0; x < Wide; x++) from[x] = Mathf.FloorToInt((_area.Position.X + (x + 0.5f) * _point - before.Position.X) / point);
            for (int z = 0; z < Wide; z++)
            {
                int row = Mathf.FloorToInt((_area.Position.Y + (z + 0.5f) * _point - before.Position.Y) / point);
                // What comes into the picture is as it will be: nobody has seen it otherwise.
                for (int x = 0; x < Wide; x++) _slow[z * Wide + x] = row < 0 || row >= Wide || from[x] < 0 || from[x] >= Wide ? _points[z * Wide + x] : _slowBefore[row * Wide + from[x]];
            }
        }
        int up = Math.Min(255, ticks * Opens), down = Math.Min(255, ticks * Closes);
        for (int n = 0; n < _points.Length; n++)
        {
            int now = _points[n], slow = _slow[n];
            slow = now > slow ? Math.Min(now, slow + up) : Math.Max(now, slow - down);
            _slow[n] = (byte)slow;
            (_both[2 * n], _both[2 * n + 1]) = ((byte)now, (byte)slow);
        }
    }

    private void Mark(float x, float z, float reach)
    {
        int left = Math.Max(0, (int)(x - reach)), right = Math.Min(Wide - 1, (int)(x + reach) + 1), low = Math.Min(Wide - 1, (int)(z + reach) + 1);
        float part = 1 / (reach * reach);
        for (int row = Math.Max(0, (int)(z - reach)); row <= low; row++)
        {
            float down = (row - z) * (row - z) * part;
            if (down >= 1) continue;
            Span<byte> line = _points.AsSpan(row * Wide + left, right - left + 1);
            for (int n = 0; n < line.Length; n++)
            {
                float across = left + n - x, far = across * across * part + down;
                if (far >= 1) continue;
                byte there = (byte)(255 * Math.Min(1, 1.7f * (1 - far)));
                if (line[n] < there) line[n] = there;
            }
        }
    }

    /// <summary>No battle: nobody looks into the picture.</summary>
    public void Leave()
    {
        if (_shown != this) return;
        _shown = null;
        RenderingServer.GlobalShaderParameterSet(Telling.Name("living_area"), new Vector4());
        RenderingServer.GlobalShaderParameterSet(Telling.Name("living_map"), default);
    }
}
