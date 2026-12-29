using TidebreakWars.Rules;

namespace TidebreakWars.Film;

// The way of the walking island: it is what such a match is about, and no army and no building. Everybody sees it, so there is nothing to hide.
public sealed partial class Chart
{
    /// <summary>The walking island at one moment, in mm, with where its front looks, 1000 long.</summary>
    public readonly record struct Walk(int Tick, float X, float Y, float FaceX, float FaceY, int Side, int Act, bool Fell);

    private readonly List<Walk> _walks = []; // one for each second

    private void Follow(Match match)
    {
        if (match.Isle is { } isle) _walks.Add(new Walk(match.World.Tick, isle.X, isle.Y, isle.FaceX, isle.FaceY, match.World.SideOf(isle.Player), isle.Act, isle.FellAt != 0));
    }

    /// <summary>Where it was, or null in every other match.</summary>
    public Walk? IsleAt(double tick)
    {
        lock (_lock)
        {
            if (_walks.Count == 0) return null;
            double at = Math.Clamp(tick / Second - 1, 0, _walks.Count - 1);
            Walk one = _walks[(int)at], next = _walks[Math.Min((int)at + 1, _walks.Count - 1)];
            float part = (float)(at - (int)at);
            return one with { X = one.X + (next.X - one.X) * part, Y = one.Y + (next.Y - one.Y) * part, FaceX = one.FaceX + (next.FaceX - one.FaceX) * part, FaceY = one.FaceY + (next.FaceY - one.FaceY) * part };
        }
    }
}
