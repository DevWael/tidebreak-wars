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
/// <para>
/// To paint them takes longer than to know them, so that is done beside the drawing. Who calls Follow, Stain, Track or Fade writes down what is to be done, and
/// a list of that is handed over whole, one after the other, in the order in which it was said. Only the work beside the drawing writes into the marks.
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
    private readonly byte[]?[] _worn;   // and what of the tracks never goes, because somebody has built there
    private readonly byte[]?[] _depth;  // height of the ground above -10 m, in 1/10 m
    private readonly byte[]?[] _soft;   // how deep a track stays in what grows there: corn that lies flat stays so, and grass nearly
    private readonly bool[] _alive, _changed; // it has marks that fade; it has to be sent to the graphics card
    private readonly Vector3[] _last = new Vector3[Snapshot.Capacity * 2];
    private int _band;

    public Trails(Landscape land)
    {
        _land = land;
        (_wide, _high) = (land.MapWide * Fine, land.MapHigh * Fine);
        Across = (_wide + Inner - 1) / Inner;
        int all = Across * ((_high + Inner - 1) / Inner);
        (_marks, _worn, _depth, _soft, _alive, _changed, _sentAt) = (new byte[]?[all], new byte[]?[all], new byte[]?[all], new byte[]?[all], new bool[all], new bool[all], new float[all]);
        Image empty = Image.CreateEmpty(Side, Side, false, Image.Format.Rg8);
        Texture = new Texture2DArray();
        Texture.CreateFromImages([.. Enumerable.Repeat(empty, all)]);
    }

    /// <summary>Everything is as if nobody had ever been there.</summary>
    public void Clear()
    {
        Finish();
        _said.Clear();
        for (int n = 0; n < _marks.Length; n++) if (_marks[n] is { } marks) { Array.Clear(marks); _changed[n] = true; }
        Array.Clear(_worn);
        Array.Clear(_built);
        Array.Clear(_last);
    }

    /// <summary>The marks of a square. The first mark on it makes them.</summary>
    private byte[] Marks(int square) => _marks[square] ?? NewMarks(square);

    // For itself: the function in it makes something at the start, also where it is not needed.
    private byte[] NewMarks(int square)
    {
        // How deep it is there decides only how fast a mark fades: that can come a moment later, and the picture does not wait.
        Beside.Run(() =>
        {
            var depth = new byte[Side * Side];
            var soft = new byte[Side * Side];
            int left = square % Across * Inner - 1, top = square / Across * Inner - 1;
            for (int row = 0; row < Side; row++)
                for (int column = 0; column < Side; column++) 
                {
                    float x = (left + column + 0.5f) / Fine, z = (top + row + 0.5f) / Fine;
                    depth[row * Side + column] = (byte)Math.Clamp((_land.HeightAt(x, z) + 10) * 10, 0, 255);
                    soft[row * Side + column] = _land.Worked.SoftAt(x, z);
                }
            Volatile.Write(ref _soft[square], soft);
            Volatile.Write(ref _depth[square], depth);
        });
        var made = new byte[Side * Side * 2];
        Volatile.Write(ref _marks[square], made);
        return made;
    }

    /// <summary>Leaves a mark at a point where there is no stronger one, also in the borders of the squares beside it.</summary>
    private void Mark(int column, int row, int channel, int mark, bool stays = false, bool ruts = false)
    {
        if (mark <= 0) return;
        int x = column / Inner, y = row / Inner, inX = column % Inner + 1, inY = row % Inner + 1;
        if (inX > 1 && inX < Inner && inY > 1 && inY < Inner && column < _wide - 1 && row < _high - 1)
        {
            int square = y * Across + x, at = (inY * Side + inX) * 2 + channel;
            byte[] marks = _marks[square] ?? Marks(square);
            if (stays) Stay(square, at / 2);
            else if (ruts) Rut(square, at / 2);
            if (mark <= marks[at]) return;
            (marks[at], _alive[square]) = ((byte)mark, true);
            Volatile.Write(ref _changed[square], true);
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
            if (stays) Stay(square, at / 2);
            else if (ruts) Rut(square, at / 2);
            if (mark <= marks[at]) return;
            marks[at] = (byte)mark;
            _alive[square] = true;
            Volatile.Write(ref _changed[square], true);
        }

        void Stay(int square, int point)
        {
            byte[] worn = _worn[square] ??= new byte[Side * Side];
            worn[point] = Math.Max(worn[point], (byte)mark);
        }

        // Every wheel and chain leaves a little for good, so the ways that an army takes again and again can be seen for the whole match. Below the highest water the sea takes it.
        void Rut(int square, int point)
        {
            if (mark < 120 || Volatile.Read(ref _depth[square]) is not { } depth || depth[point] <= Dry) return;
            byte[] worn = _worn[square] ??= new byte[Side * Side];
            if (_soft[square] is { } soft && worn[point] < soft[point]) worn[point] = soft[point];
            if (worn[point] < DeepestRut) worn[point] = (byte)Math.Min(DeepestRut, worn[point] + RutOfOne);
        }
    }

    private const int RutOfOne = 5, DeepestRut = 88; // for each tick in which something drives over a point, which is about four for a tank; and what it comes to at most
    private const int Dry = (int)((Landscape.FloodLine + 10) * 10) + 1; // in the measure of _depth
    private const int Pressed = 195; // a track is never deeper: what is above it is the trodden yard of a building, which ground.gdshader draws pale

    private readonly Vector3[] _built = new Vector3[Snapshot.Capacity * 2];

    /// <summary>The ground around a building is trodden bare. It is painted once and stays, so it costs nothing afterwards. Call it for each building after a tick.</summary>
    /// <param name="wide">In m, as it stands.</param>
    /// <returns>Whether it was not there before.</returns>
    public bool Wear(int unit, Vector3 place, float wide, float deep)
    {
        if (_built[unit] == place) return false;
        _built[unit] = place;
        _said.Add(new Work(What.Wear, new(place.X, place.Z), new(wide / 2, deep / 2), 7 + 0.28f * Math.Min(wide, deep), 0, 255));
        return true;
    }

    private void PaintWear(Vector2 place, Vector2 half, float reach, int strength)
    {
        float most = reach * 1.7f;
        for (int row = Math.Max(0, (int)((place.Y - half.Y - most) * Fine)); row <= Math.Min(_high - 1, (int)((place.Y + half.Y + most) * Fine)); row++)
            for (int column = Math.Max(0, (int)((place.X - half.X - most) * Fine)); column <= Math.Min(_wide - 1, (int)((place.X + half.X + most) * Fine)); column++)
            {
                float x = (column + 0.5f) / Fine - place.X, y = (row + 0.5f) / Fine - place.Y, offX = Math.Max(0, Math.Abs(x) - half.X), offY = Math.Max(0, Math.Abs(y) - half.Y), angle = Mathf.Atan2(y, x);
                float ragged = reach * (1 + 0.28f * Mathf.Sin(angle * 3 + place.X) + 0.22f * Mathf.Sin(angle * 5 + place.Y) + 0.14f * Mathf.Sin(angle * 11 + place.X)); // people go where the doors are
                Mark(column, row, 0, (int)(strength * Mathf.SmoothStep(1.05f, 0.1f, Mathf.Sqrt(offX * offX + offY * offY) / ragged)), stays: true);
            }
    }

    /// <summary>Call for each living unit after a tick, then Fade once.</summary>
    /// <param name="speed">Of this type of unit, in mm for each tick.</param>
    /// <param name="reach">Half its length, in m: a small boat draws a small wake.</param>
    /// <param name="apart">How far its wheels or belts are from its middle, in m, and how broad the track of each is: half of it.</param>
    /// <param name="rolls">It drives where there is no water, although it swims.</param>
    public void Follow(int unit, Mover kind, int speed, Vector3 place, float heading, float level, float reach = 11.5f, bool under = false, Sailing.Hull hull = default, float apart = 2.1f, float broad = 0.8f, bool rolls = false)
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
        if (kind == Mover.Tank || rolls && !floats)
        {
            bool wades = place.Y < level - 0.05f;
            if (!wades && _land.Worked.SoftAt(place.X, place.Z) >= LandPlan.Laid) broad = Math.Max(broad, apart * 0.62f); // between the belts the hull presses corn down too
            foreach (float edge in (ReadOnlySpan<float>)[-apart, apart]) Line(from + side * edge, to + side * edge, wades ? 0.9f : broad, wades ? 1 : 0, wades ? 150 : 255);
        }
        else if (under)
        {
            // Its tower cuts the water, and its screw stirs it from below.
            Line(from, to, 0.6f, 1, (int)(120 * pace));
            Line(from + back * -hull.Stern, to + back * -hull.Stern, 1.3f, 1, (int)(165 * pace));
        }
        else if (floats && kind == Mover.Ship)
        {
            // Boiling water behind the stern, as wide as this hull. The bow wave moves with the ship: Sailing.cs.
            float wide = hull.Wide > 0 ? hull.Wide : reach * 0.27f, stern = hull.Wide > 0 ? -hull.Stern : reach, size = Math.Clamp(wide / 3.4f, 0.45f, 1.3f);
            // A stream behind each screw and calmer water between them. A small boat has one.
            if (wide < 1.8f) Line(from + back * stern, to + back * stern, 1.9f * size, 1, (int)(205 * pace));
            else foreach (float edge in (ReadOnlySpan<float>)[-0.46f, 0, 0.46f]) Line(from + side * edge * wide + back * stern, to + side * edge * wide + back * stern, (edge == 0 ? 2.5f : 1.5f) * size, 1, (int)((edge == 0 ? 120 : 200) * pace));
        }
        else if (floats) Line(from + back * reach * 0.7f, to + back * reach * 0.7f, Math.Clamp(reach * 0.55f, 1.2f, 2.8f), 1, (int)(200 * pace)); // one broad ruffled way
        else Line(from, to, 1.5f, 0, 55); // a hovercraft only ruffles the sand
    }

    /// <summary>The white line that a torpedo draws.</summary>
    public void Track(Vector3 place) => Line(new Vector2(place.X, place.Z), new Vector2(place.X, place.Z), 0.8f, 1, 255);

    /// <summary>A round mark with a ragged edge: burnt ground after an explosion, or churned water.</summary>
    public void Stain(Vector3 place, float radius, bool foam, int strength) => _said.Add(new Work(What.Stain, new(place.X, place.Z), default, radius, foam ? 1 : 0, strength));

    private void PaintStain(Vector2 place, float radius, bool foam, int strength)
    {
        int middleX = (int)(place.X * Fine), middleY = (int)(place.Y * Fine), reach = (int)(radius * Fine * 1.3f);
        for (int row = Math.Max(0, middleY - reach); row <= Math.Min(_high - 1, middleY + reach); row++)
            for (int column = Math.Max(0, middleX - reach); column <= Math.Min(_wide - 1, middleX + reach); column++)
            {
                float dx = column - middleX, dy = row - middleY, angle = Mathf.Atan2(dy, dx);
                float edge = radius * Fine * (1 + 0.10f * Mathf.Sin(angle * 3 + place.X) + 0.08f * Mathf.Sin(angle * 7 + place.Y) + 0.07f * Mathf.Sin(angle * 13));
                int mark = (int)(strength * Math.Clamp(1.5f * (1 - Mathf.Sqrt(dx * dx + dy * dy) / edge), 0, 1));
                Mark(column, row, foam ? 1 : 0, mark);
            }
    }

    private void Line(Vector2 from, Vector2 to, float radius, int channel, int strength) => _said.Add(new Work(What.Line, from, to, radius, channel, strength));

    private void PaintLine(Vector2 from, Vector2 to, float radius, int channel, int strength)
    {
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
                Mark(column, row, channel, mark, ruts: channel == 0 && strength > Pressed / 2);
            }
    }

    /// <summary>A quarter of the squares fades in each tick, so the work stays small.</summary>
    public void Fade(float level)
    {
        _said.Add(new Work(What.Fade, default, default, 0, _band, (int)((level + 10) * 10)));
        _band = (_band + 1) % Bands;
        if (_said.Count > MostSaid) Finish(); // many ticks without a picture
        Begin();
    }

    private void PaintFade(int band, int water)
    {
        for (int square = band; square < _marks.Length; square += Bands) FadeSquare(square);

        void FadeSquare(int square)
        {
            if (!_alive[square] || Volatile.Read(ref _depth[square]) is not { } depth) return;
            byte[] marks = _marks[square]!;
            byte[]? worn = _worn[square];
            bool left = false;
            for (int at = 0; at < depth.Length; at++)
            {
                int track = marks[at * 2], foam = marks[at * 2 + 1], rest = worn?[at] ?? 0;
                if (track > rest) marks[at * 2] = (byte)Math.Max(rest, track - (depth[at] < water ? 14 : 1));
                if (foam > 0) marks[at * 2 + 1] = (byte)Math.Max(0, foam - 1 - foam / 34);
                left |= marks[at * 2] > rest || marks[at * 2 + 1] > 0;
            }
            _alive[square] = left;
            Volatile.Write(ref _changed[square], true);
        }
    }

    private enum What : byte { Line, Stain, Fade, Wear }
    private readonly record struct Work(What What, Vector2 From, Vector2 To, float Radius, int Channel, int Strength);

    private const int MostSaid = 20_000;
    private List<Work> _said = [], _done = []; // what is written down for the next time, and the list of the work that is under way
    private Task _painting = Task.CompletedTask;

    /// <summary>Hands over what was said, if the last list is done. A picture may show a square that is half done: it is sent once more.</summary>
    private void Begin()
    {
        if (_said.Count == 0 || !_painting.IsCompleted) return;
        _painting.GetAwaiter().GetResult(); // so that nobody misses that something went wrong
        (_said, _done) = (_done, _said);
        _said.Clear();
        List<Work> all = _done;
        _painting = Beside.Run(() =>
        {
            foreach (Work one in all)
                if (one.What == What.Line) PaintLine(one.From, one.To, one.Radius, one.Channel, one.Channel == 0 ? Math.Min(one.Strength, Pressed) : one.Strength);
                else if (one.What == What.Wear) PaintWear(one.From, one.To, one.Radius, one.Strength);
                else if (one.What == What.Stain) PaintStain(one.From, one.Radius, one.Channel == 1, one.Channel == 0 ? Math.Min(one.Strength, Pressed) : one.Strength);
                else PaintFade(one.Channel, one.Strength);
        });
    }

    private void Finish() { if (!_painting.IsCompleted) _painting.Wait(); }

    /// <summary>For the self-test: every square with marks knows how deep it is there.</summary>
    internal bool KnowsDepth => Enumerable.Range(0, _marks.Length).All(n => _marks[n] == null || Volatile.Read(ref _depth[n]) != null);

    /// <summary>For the self-test: how strong the track is at a place, of 255.</summary>
    internal int TrackAt(float x, float z) => _marks[(int)z / Square * Across + (int)x / Square] is { } marks ? marks[((int)(z * Fine) % Inner + 1) * Side * 2 + ((int)(x * Fine) % Inner + 1) * 2] : 0;

    /// <summary>For the self-test: everything that was said is painted now, and what the marks come to.</summary>
    internal ulong Settle()
    {
        while (_said.Count > 0 || !_painting.IsCompleted) { Finish(); Begin(); }
        ulong sum = 14695981039346656037;
        foreach (byte[]? marks in _marks) foreach (byte one in marks ?? []) sum = (sum ^ one) * 1099511628211;
        return sum;
    }

    private const int MostSent = 4;       // squares in one frame: each is 200 KB that are copied, and a wave of them after everything has faded a little was a long picture
    private const float Again = 0.1f;     // s: a track begins under the middle of a vehicle, so nobody sees that it comes a moment later
    private readonly float[] _sentAt;
    private float _now;
    private int _nextSent;

    /// <summary>Gives the graphics card what has changed near the view. Call it every frame.</summary>
    /// <param name="reach">How far around the middle of the view, in m.</param>
    /// <param name="passed">s since the last picture.</param>
    public void Send(Vector3 middle, float reach, float passed)
    {
        Begin();
        _now += passed;
        for (int n = 0, sent = 0; n < _changed.Length && sent < MostSent; n++)
        {
            int square = _nextSent = (_nextSent + 1) % _changed.Length;
            if (!Volatile.Read(ref _changed[square]) || _now < _sentAt[square]) continue;
            float x = (square % Across + 0.5f) * Square, z = (square / Across + 0.5f) * Square;
            if (Math.Abs(x - middle.X) > reach + Square / 2 || Math.Abs(z - middle.Z) > reach + Square / 2) continue;
            Interlocked.Exchange(ref _changed[square], false); // before the marks are read: what comes now is sent the next time
            sent++;
            _sentAt[square] = _now + Again;
            using Image image = Image.CreateFromData(Side, Side, false, Image.Format.Rg8, _marks[square]!);
            Texture.UpdateLayer(image, square);
        }
    }
}
