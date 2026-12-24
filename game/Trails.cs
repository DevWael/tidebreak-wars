using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Marks that units leave behind, kept in one picture of the map: tracks in the sand and foam on the water.
/// The ground and the water read it. The sea washes tracks away.
/// </summary>
public sealed class Trails
{
    private const int Fine = 2; // points for each m
    private const int Wide = Landscape.MapWide * Fine, High = Landscape.MapHigh * Fine, Bands = 4;

    public ImageTexture Texture { get; }
    private readonly byte[] _marks = new byte[Wide * High * 2]; // tracks, foam
    private readonly byte[] _depth = new byte[Wide * High];     // height of the ground above -10 m, in 1/10 m
    private readonly Vector3[] _last = new Vector3[Snapshot.Capacity * 2];
    private readonly Image _image;
    private int _band;

    public Trails(Landscape land)
    {
        for (int row = 0; row < High; row++)
            for (int column = 0; column < Wide; column++)
                _depth[row * Wide + column] = (byte)Math.Clamp((land.HeightAt((column + 0.5f) / Fine, (row + 0.5f) / Fine) + 10) * 10, 0, 255);
        _image = Image.CreateFromData(Wide, High, false, Image.Format.Rg8, _marks);
        Texture = ImageTexture.CreateFromImage(_image);
    }

    /// <summary>Call for each living unit after a tick, then Fade once.</summary>
    /// <param name="speed">Of this type of unit, in mm for each tick.</param>
    public void Follow(int unit, Mover kind, int speed, Vector3 place, float heading, float level, bool under = false)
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
            foreach (float edge in (ReadOnlySpan<float>)[-2.6f, 0, 2.6f]) Line(from + side * edge + back * 11.5f, to + side * edge + back * 11.5f, edge == 0 ? 1.4f : 0.9f, 1, (int)(250 * pace));
            foreach (float edge in (ReadOnlySpan<float>)[-2.2f, 2.2f]) Line(from + side * edge - back * 9, to + side * edge - back * 9, 0.7f, 1, (int)(130 * pace * pace));
        }
        else if (floats) foreach (float edge in (ReadOnlySpan<float>)[-1.6f, 0, 1.6f]) Line(from + side * edge + back * 3, to + side * edge + back * 3, 0.8f, 1, (int)(235 * pace));
        else Line(from, to, 1.5f, 0, 55); // a hovercraft only ruffles the sand
    }

    /// <summary>The white line that a torpedo draws.</summary>
    public void Track(Vector3 place) => Line(new Vector2(place.X, place.Z), new Vector2(place.X, place.Z), 0.8f, 1, 255);

    /// <summary>A round mark with a ragged edge: burnt ground after an explosion, or churned water.</summary>
    public void Stain(Vector3 place, float radius, bool foam, int strength)
    {
        int middleX = (int)(place.X * Fine), middleY = (int)(place.Z * Fine), reach = (int)(radius * Fine * 1.3f);
        for (int row = Math.Max(0, middleY - reach); row <= Math.Min(High - 1, middleY + reach); row++)
            for (int column = Math.Max(0, middleX - reach); column <= Math.Min(Wide - 1, middleX + reach); column++)
            {
                float dx = column - middleX, dy = row - middleY, angle = Mathf.Atan2(dy, dx);
                float edge = radius * Fine * (1 + 0.10f * Mathf.Sin(angle * 3 + place.X) + 0.08f * Mathf.Sin(angle * 7 + place.Z) + 0.07f * Mathf.Sin(angle * 13));
                int mark = (int)(strength * Math.Clamp(1.5f * (1 - Mathf.Sqrt(dx * dx + dy * dy) / edge), 0, 1)), at = (row * Wide + column) * 2 + (foam ? 1 : 0);
                if (mark > _marks[at]) _marks[at] = (byte)mark;
            }
    }

    private void Line(Vector2 from, Vector2 to, float radius, int channel, int strength)
    {
        from *= Fine;
        to *= Fine;
        radius *= Fine;
        int left = Math.Max(0, (int)(Math.Min(from.X, to.X) - radius)), right = Math.Min(Wide - 1, (int)(Math.Max(from.X, to.X) + radius));
        int top = Math.Max(0, (int)(Math.Min(from.Y, to.Y) - radius)), bottom = Math.Min(High - 1, (int)(Math.Max(from.Y, to.Y) + radius));
        Vector2 way = to - from;
        float length = Math.Max(way.LengthSquared(), 0.0001f);
        for (int row = top; row <= bottom; row++)
            for (int column = left; column <= right; column++)
            {
                var point = new Vector2(column + 0.5f, row + 0.5f) - from;
                float far = (point - way * Math.Clamp(point.Dot(way) / length, 0, 1)).Length();
                int mark = (int)(strength * Math.Clamp((channel == 0 ? 1.7f : 1.25f) - far / radius, 0, 1)), at = (row * Wide + column) * 2 + channel;
                if (mark > _marks[at]) _marks[at] = (byte)mark;
            }
    }

    /// <summary>A quarter of the picture fades in each tick, so the work stays small.</summary>
    public void Fade(float level)
    {
        int water = (int)((level + 10) * 10), start = High * _band / Bands, end = High * (_band + 1) / Bands;
        _band = (_band + 1) % Bands;
        Parallel.For(start, end, row =>
        {
            for (int at = row * Wide, last = at + Wide; at < last; at++)
            {
                int track = _marks[at * 2], foam = _marks[at * 2 + 1];
                if (track > 0) _marks[at * 2] = (byte)Math.Max(0, track - (_depth[at] < water ? 14 : 1));
                if (foam > 0) _marks[at * 2 + 1] = (byte)Math.Max(0, foam - 2 - foam / 22);
            }
        });
        _image.SetData(Wide, High, false, Image.Format.Rg8, _marks);
        Texture.Update(_image);
    }
}
