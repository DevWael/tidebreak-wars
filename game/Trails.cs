using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Marks that units leave behind, kept in pictures of the map: tracks in the sand and foam on the water. The ground and the
/// water read them: see trails.gdshaderinc. The sea washes tracks away.
/// <para>
/// The map is cut into squares, each a picture of its own, and only those with marks on them cost work. Each square has a
/// border of one point with what its neighbours have there, so nobody sees where one ends.
/// </para>
/// </summary>
public sealed class Trails
{
    private const int Fine = 2; // points for each m
    public const int Square = 160; // m
    private const int Inner = Square * Fine, Side = Inner + 2, Bands = 4;

    public Texture2DArray Texture { get; }
    /// <summary>Squares from west to east.</summary>
    public int Across { get; }
    private readonly Landscape _land;
    private readonly int _wide, _high; // of the whole, in points
    private readonly byte[]?[] _marks;  // for each square: tracks, foam
    private readonly byte[]?[] _depth;  // height of the ground above -10 m, in 1/10 m
    private readonly bool[] _alive, _changed; // it has marks that fade; it has to be sent to the graphics card
    private readonly Vector3[] _last = new Vector3[Snapshot.Capacity * 2];
    private int _band;

    public Trails(Landscape land)
    {
        _land = land;
        (_wide, _high) = (land.MapWide * Fine, land.MapHigh * Fine);
        Across = (_wide + Inner - 1) / Inner;
        int all = Across * ((_high + Inner - 1) / Inner);
        (_marks, _depth, _alive, _changed) = (new byte[]?[all], new byte[]?[all], new bool[all], new bool[all]);
        Image empty = Image.CreateEmpty(Side, Side, false, Image.Format.Rg8);
        Texture = new Texture2DArray();
        Texture.CreateFromImages([.. Enumerable.Repeat(empty, all)]);
    }

    /// <summary>Everything is as if nobody had ever been there.</summary>
    public void Clear()
    {
        Finish();
        for (int n = 0; n < _marks.Length; n++) if (_marks[n] is { } marks) { Array.Clear(marks); _changed[n] = true; }
        Array.Clear(_last);
    }

    /// <summary>The marks of a square. The first mark on it makes them.</summary>
    private byte[] Marks(int square)
    {
        if (_marks[square] is { } known) return known;
        // How deep it is there decides only how fast a mark fades: that can come a moment later, and the picture does not wait.
        Beside.Run(() =>
        {
            var depth = new byte[Side * Side];
            int left = square % Across * Inner - 1, top = square / Across * Inner - 1;
            for (int row = 0; row < Side; row++)
                for (int column = 0; column < Side; column++) depth[row * Side + column] = (byte)Math.Clamp((_land.HeightAt((left + column + 0.5f) / Fine, (top + row + 0.5f) / Fine) + 10) * 10, 0, 255);
            Volatile.Write(ref _depth[square], depth);
        });
        return _marks[square] = new byte[Side * Side * 2];
    }

    /// <summary>Leaves a mark at a point where there is no stronger one, also in the borders of the squares beside it.</summary>
    private void Mark(int column, int row, int channel, int mark)
    {
        if (mark <= 0) return;
        int x = column / Inner, y = row / Inner, inX = column % Inner + 1, inY = row % Inner + 1;
        if (inX > 1 && inX < Inner && inY > 1 && inY < Inner && column < _wide - 1 && row < _high - 1)
        {
            int square = y * Across + x, at = (inY * Side + inX) * 2 + channel;
            byte[] marks = _marks[square] ?? Marks(square);
            if (mark <= marks[at]) return;
            (marks[at], _alive[square], _changed[square]) = ((byte)mark, true, true);
            return;
        }
        Put(x, y, inX, inY);
        int besideX = inX == 1 ? -1 : inX == Inner || column == _wide - 1 ? 1 : 0, besideY = inY == 1 ? -1 : inY == Inner || row == _high - 1 ? 1 : 0;
        if (besideX != 0) Border(besideX, 0);
        if (besideY != 0) Border(0, besideY);
        if (besideX != 0 && besideY != 0) Border(besideX, besideY);

        void Border(int dx, int dy)
        {
            // At the edge of the map the last point goes on.
            bool offX = (uint)(x + dx) >= Across || (x + dx) * Inner >= _wide, offY = (uint)(y + dy) * Across >= _marks.Length || (y + dy) * Inner >= _high;
            Put(offX ? x : x + dx, offY ? y : y + dy, offX ? inX + dx : inX - dx * Inner, offY ? inY + dy : inY - dy * Inner);
        }

        void Put(int squareX, int squareY, int px, int py)
        {
            int square = squareY * Across + squareX, at = (py * Side + px) * 2 + channel;
            byte[] marks = Marks(square);
            if (mark <= marks[at]) return;
            marks[at] = (byte)mark;
            _alive[square] = _changed[square] = true;
        }
    }

    /// <summary>Call for each living unit after a tick, then Fade once.</summary>
    /// <param name="speed">Of this type of unit, in mm for each tick.</param>
    /// <param name="reach">Half its length, in m: a small boat draws a small wake.</param>
    public void Follow(int unit, Mover kind, int speed, Vector3 place, float heading, float level, float reach = 11.5f, bool under = false, Sailing.Hull hull = default)
    {
        Vector3 before = _last[unit];
        _last[unit] = place;
        float way = new Vector2(place.X - before.X, place.Z - before.Z).Length();
        if (way is < 0.05f or > 6) return;
        var side = new Vector2(Mathf.Cos(heading), -Mathf.Sin(heading));
        var back = new Vector2(-Mathf.Sin(heading), -Mathf.Cos(heading));
        Vector2 from = new(before.X, before.Z), to = new(place.X, place.Z);
        // A ship that only turns on the spot makes little foam; at full speed the streaks are thick and stay long.
        float pace = Math.Clamp(way / (speed * 0.0008f), 0, 1);
        bool floats = kind != Mover.Tank && place.Y <= level + 0.3f && place.Y >= level - 1.6f;
        if (kind == Mover.Tank)
        {
            bool wades = place.Y < level - 0.05f;
            foreach (float edge in (ReadOnlySpan<float>)[-2.1f, 2.1f]) Line(from + side * edge, to + side * edge, wades ? 0.9f : 0.8f, wades ? 1 : 0, wades ? 150 : 255);
        }
        else if (under) Line(from, to, 0.6f, 1, (int)(130 * pace)); // only its tower cuts the water
        else if (floats && kind == Mover.Ship)
        {
            // Boiling water behind the stern, as wide as this hull. The bow wave moves with the ship: Sailing.cs.
            float wide = hull.Wide > 0 ? hull.Wide : reach * 0.27f, stern = hull.Wide > 0 ? -hull.Stern : reach, size = Math.Clamp(wide / 3.4f, 0.45f, 1.3f);
            foreach (float edge in (ReadOnlySpan<float>)[-0.62f, 0, 0.62f]) Line(from + side * edge * wide + back * stern, to + side * edge * wide + back * stern, (edge == 0 ? 1.4f : 1.1f) * size, 1, (int)((edge == 0 ? 215 : 165) * pace));
        }
        else if (floats) foreach (float edge in (ReadOnlySpan<float>)[-1.6f, 0, 1.6f]) Line(from + side * edge + back * 3, to + side * edge + back * 3, 0.8f, 1, (int)(235 * pace));
        else Line(from, to, 1.5f, 0, 55); // a hovercraft only ruffles the sand
    }

    /// <summary>The white line that a torpedo draws.</summary>
    public void Track(Vector3 place) => Line(new Vector2(place.X, place.Z), new Vector2(place.X, place.Z), 0.8f, 1, 255);

    /// <summary>A round mark with a ragged edge: burnt ground after an explosion, or churned water.</summary>
    public void Stain(Vector3 place, float radius, bool foam, int strength)
    {
        Finish();
        int middleX = (int)(place.X * Fine), middleY = (int)(place.Z * Fine), reach = (int)(radius * Fine * 1.3f);
        for (int row = Math.Max(0, middleY - reach); row <= Math.Min(_high - 1, middleY + reach); row++)
            for (int column = Math.Max(0, middleX - reach); column <= Math.Min(_wide - 1, middleX + reach); column++)
            {
                float dx = column - middleX, dy = row - middleY, angle = Mathf.Atan2(dy, dx);
                float edge = radius * Fine * (1 + 0.10f * Mathf.Sin(angle * 3 + place.X) + 0.08f * Mathf.Sin(angle * 7 + place.Z) + 0.07f * Mathf.Sin(angle * 13));
                int mark = (int)(strength * Math.Clamp(1.5f * (1 - Mathf.Sqrt(dx * dx + dy * dy) / edge), 0, 1));
                Mark(column, row, foam ? 1 : 0, mark);
            }
    }

    private void Line(Vector2 from, Vector2 to, float radius, int channel, int strength)
    {
        Finish();
        from *= Fine;
        to *= Fine;
        radius *= Fine;
        int left = Math.Max(0, (int)(Math.Min(from.X, to.X) - radius)), right = Math.Min(_wide - 1, (int)(Math.Max(from.X, to.X) + radius));
        int top = Math.Max(0, (int)(Math.Min(from.Y, to.Y) - radius)), bottom = Math.Min(_high - 1, (int)(Math.Max(from.Y, to.Y) + radius));
        Vector2 way = to - from;
        float length = Math.Max(way.LengthSquared(), 0.0001f);
        for (int row = top; row <= bottom; row++)
            for (int column = left; column <= right; column++)
            {
                var point = new Vector2(column + 0.5f, row + 0.5f) - from;
                float far = (point - way * Math.Clamp(point.Dot(way) / length, 0, 1)).Length();
                int mark = (int)(strength * Math.Clamp((channel == 0 ? 1.7f : 1.25f) - far / radius, 0, 1));
                Mark(column, row, channel, mark);
            }
    }

    /// <summary>A quarter of the squares fades in each tick, so the work stays small.</summary>
    public void Fade(float level)
    {
        Finish();
        int water = (int)((level + 10) * 10), band = _band;
        _band = (_band + 1) % Bands;
        _fading = Beside.Run(() => { for (int square = band; square < _marks.Length; square += Bands) FadeSquare(square); });

        void FadeSquare(int square)
        {
            if (!_alive[square] || Volatile.Read(ref _depth[square]) is not { } depth) return;
            byte[] marks = _marks[square]!;
            bool left = false;
            for (int at = 0; at < depth.Length; at++)
            {
                int track = marks[at * 2], foam = marks[at * 2 + 1];
                if (track > 0) marks[at * 2] = (byte)Math.Max(0, track - (depth[at] < water ? 14 : 1));
                if (foam > 0) marks[at * 2 + 1] = (byte)Math.Max(0, foam - 2 - foam / 22);
                left |= marks[at * 2] > 0 || marks[at * 2 + 1] > 0;
            }
            (_alive[square], _changed[square]) = (left, true);
        }
    }

    // It goes on beside the drawing until the next marks come, which is nearly a whole tick. A picture may show a square that is half done: it is sent once more.
    private Task _fading = Task.CompletedTask;
    private void Finish() { if (!_fading.IsCompleted) _fading.Wait(); }

    private const int MostSent = 16; // squares in one frame: as many as a map of 640 m has
    private int _nextSent;

    /// <summary>Gives the graphics card what has changed near the view. Call it every frame.</summary>
    /// <param name="reach">How far around the middle of the view, in m.</param>
    public void Send(Vector3 middle, float reach)
    {
        for (int n = 0, sent = 0; n < _changed.Length && sent < MostSent; n++)
        {
            int square = _nextSent = (_nextSent + 1) % _changed.Length;
            if (!_changed[square]) continue;
            float x = (square % Across + 0.5f) * Square, z = (square / Across + 0.5f) * Square;
            if (Math.Abs(x - middle.X) > reach + Square / 2 || Math.Abs(z - middle.Z) > reach + Square / 2) continue;
            _changed[square] = false;
            sent++;
            using Image image = Image.CreateFromData(Side, Side, false, Image.Format.Rg8, _marks[square]!);
            Texture.UpdateLayer(image, square);
        }
    }
}
