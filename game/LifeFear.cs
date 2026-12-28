using Godot;

namespace TidebreakWars.Game;

/// <summary>Where the war is, as the people of the land hear and see it: for each piece of 32 m the last moment of trouble near it, in seconds of the match.</summary>
public sealed class LifeFear(float wide, float high)
{
    private const float Piece = 32;
    private const float Never = -100_000;
    private readonly int _across = Mathf.CeilToInt(wide / Piece), _down = Mathf.CeilToInt(high / Piece);
    private readonly float[] _last = [.. Enumerable.Repeat(Never, Mathf.CeilToInt(wide / Piece) * Mathf.CeilToInt(high / Piece))];

    /// <summary>Something happens at a place, and everybody around it runs.</summary>
    public void Stir(Vector3 place, float reach, float now)
    {
        int from = Math.Max(0, (int)((place.X - reach) / Piece)), to = Math.Min(_across - 1, (int)((place.X + reach) / Piece));
        for (int z = Math.Max(0, (int)((place.Z - reach) / Piece)); z <= Math.Min(_down - 1, (int)((place.Z + reach) / Piece)); z++)
            for (int x = from; x <= to; x++)
                if (new Vector2((x + 0.5f) * Piece - place.X, (z + 0.5f) * Piece - place.Z).Length() < reach + Piece * 0.5f) _last[z * _across + x] = now;
    }

    /// <summary>For how many seconds it has been quiet there.</summary>
    public float Quiet(Vector3 place, float now) => now - _last[Math.Clamp((int)(place.Z / Piece), 0, _down - 1) * _across + Math.Clamp((int)(place.X / Piece), 0, _across - 1)];

    public void Forget() => Array.Fill(_last, Never);
}
