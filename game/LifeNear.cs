using Godot;

namespace TidebreakWars.Game;

/// <summary>The units and buildings of the armies by where they are, so that somebody of the land only looks at those around him and not at whole armies.</summary>
public sealed class LifeNear(float wide, float high)
{
    private const float Piece = 32, Slack = 20; // m; how far a unit may reach, or drive until the list is made again
    private readonly int _across = Mathf.CeilToInt(wide / Piece), _down = Mathf.CeilToInt(high / Piece);
    private readonly List<(int Unit, float Reach)>?[] _pieces = new List<(int, float)>?[Mathf.CeilToInt(wide / Piece) * Mathf.CeilToInt(high / Piece)];
    private readonly List<int> _used = [];
    private readonly List<(int Unit, float Reach)> _found = [];

    public void Clear()
    {
        foreach (int piece in _used) _pieces[piece]!.Clear();
        _used.Clear();
    }

    /// <param name="reach">How large it is, in m.</param>
    public void Add(int unit, Vector3 place, float reach)
    {
        int at = Math.Clamp((int)(place.Z / Piece), 0, _down - 1) * _across + Math.Clamp((int)(place.X / Piece), 0, _across - 1);
        List<(int, float)> piece = _pieces[at] ??= [];
        if (piece.Count == 0) _used.Add(at);
        piece.Add((unit, reach));
    }

    /// <summary>All that can be so near to a place, and some more. The list is the same one each time.</summary>
    public List<(int Unit, float Reach)> Around(Vector3 place, float reach)
    {
        _found.Clear();
        reach += Slack;
        int left = Math.Max(0, (int)((place.X - reach) / Piece)), right = Math.Min(_across - 1, (int)((place.X + reach) / Piece));
        for (int z = Math.Max(0, (int)((place.Z - reach) / Piece)); z <= Math.Min(_down - 1, (int)((place.Z + reach) / Piece)); z++)
            for (int x = left; x <= right; x++)
                if (_pieces[z * _across + x] is { Count: > 0 } piece) _found.AddRange(piece);
        return _found;
    }
}
