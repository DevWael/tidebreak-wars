using Godot;

namespace TidebreakWars.Game;

// Nothing on a building with holes hangs in the air. Once the hole took the roof from under a dish, a lamp or a gun, and they stayed where they were. What turns keeps what it stands on,
// down to the ground, because it still works. A mast or a chimney on a roof comes down with the roof. docs/open-mistakes.md.
public sealed partial class Collapse
{
    /// <summary>How much of the foot of a piece each other piece holds, from 0 to 1. Measured on the whole model with the boxes of both.</summary>
    private IEnumerable<(int By, float Share)> Under(int piece)
    {
        CutModel.Cut one = _model.Pieces[piece];
        float foot = one.Middle.Y - one.Half.Y, reach = 0.35f + 0.03f * _model.Box.Size.Y, all = Math.Max(0.04f, 4 * Math.Min(one.Half.X, 3) * Math.Min(one.Half.Z, 3));
        for (int n = 0; n < _model.Pieces.Length; n++)
        {
            CutModel.Cut by = _model.Pieces[n];
            if (n == piece || by.Kind is Piece.Rubble or Piece.Frame || by.Part > 0 && by.Part == one.Part) continue;
            if (by.Middle.Y >= one.Middle.Y || by.Middle.Y + by.Half.Y < foot - reach || by.Middle.Y - by.Half.Y > foot + reach) continue;
            // Only the middle of a wide piece counts: a dish stands on its foot and not on its rim.
            float wide = Math.Min(one.Half.X, 3), deep = Math.Min(one.Half.Z, 3);
            float x = Math.Min(one.Middle.X + wide, by.Middle.X + by.Half.X) - Math.Max(one.Middle.X - wide, by.Middle.X - by.Half.X), z = Math.Min(one.Middle.Z + deep, by.Middle.Z + by.Half.Z) - Math.Max(one.Middle.Z - deep, by.Middle.Z - by.Half.Z);
            if (x > 0 && z > 0) yield return (n, x * z / all);
        }
    }

    /// <summary>For tests: the pieces that still stand although what they stood on is gone.</summary>
    internal IEnumerable<int> Unheld => Enumerable.Range(0, _model.Pieces.Length).Where(n => !IsOff(n) && _model.Pieces[n].Kind is not (Piece.Wall or Piece.Roof or Piece.Frame or Piece.Rubble) && !OnGround(n) && Under(n).ToArray() is { Length: > 0 } under && under.Where(u => !IsOff(u.By)).Sum(u => u.Share) < 0.35f * under.Sum(u => u.Share)).Union(Joined([]) is var were && Joined([.. Enumerable.Range(0, _model.Pieces.Length).Where(IsOff)]) is var are ? Enumerable.Range(0, are.Length).Where(n => were[n] && !are[n] && !IsOff(n) && _model.Pieces[n].Kind is not (Piece.Frame or Piece.Rubble)) : []);

    private bool OnGround(int piece) => _model.Pieces[piece] is var p && p.Middle.Y - p.Half.Y < _model.Box.Position.Y + 0.5f;

    /// <summary>The walls and roofs that hold what turns, down to the ground: no hole takes them.</summary>
    private HashSet<int> Carries()
    {
        int walls = _model.Pieces.Count(p => p.Kind is Piece.Wall or Piece.Roof);
        HashSet<int> all = [];
        // Under a high gun a thinner and thinner pillar stays, until enough of the tower can be shot away.
        foreach (float much in (ReadOnlySpan<float>)[0.5f, 0.25f, 0.02f])
            if ((all = Pillar(much)).Count(n => _model.Pieces[n].Kind is Piece.Wall or Piece.Roof) <= 0.55f * walls) return all;
        if (_model.Box.Size.Y > 9 && _model.Box.Size.Y > 0.9f * Math.Min(_model.Box.Size.X, _model.Box.Size.Z)) return all;
        // A small tower can be all foot. Then it may still be hit, or it would never show a hole.
        all = Pillar(0.5f);
        all.RemoveWhere(n => !_model.Pieces.Where((p, m) => p.Part > 0 && !OnGround(m) && Under(m).Any(u => u.By == n)).Any());
        return all;
    }

    /// <param name="much">How much of the foot of each piece has to stay.</param>
    private HashSet<int> Pillar(float much)
    {
        var all = new HashSet<int>();
        var ask = new Queue<int>(Enumerable.Range(0, _model.Pieces.Length).Where(n => _model.Pieces[n].Part > 0 && !OnGround(n)));
        while (ask.TryDequeue(out int piece))
        {
            (int By, float Share)[] under = [.. Under(piece).OrderByDescending(u => u.Share)];
            float held = 0, enough = much * under.Sum(u => u.Share);
            foreach ((int by, float share) in under)
            {
                if (all.Add(by) && !OnGround(by)) ask.Enqueue(by);
                held += share;
                if (held >= enough) break;
            }
        }
        return all;
    }

    /// <summary>Masts, chimneys and small things whose foot is gone, and whether it was gone the first time already.</summary>
    /// <param name="order">The pieces that a hole takes, and how many of them it has taken before and now.</param>
    private List<(int Piece, bool First)> LeftAlone(int[] order, int before, int now)
    {
        var lost = new HashSet<int>(order[..now]);
        var first = new HashSet<int>(order[..before]);
        var found = new List<(int, bool)>();
        foreach (int n in Enumerable.Range(0, _model.Pieces.Length).Where(n => _model.Pieces[n] is { Part: 0, Kind: not (Piece.Wall or Piece.Roof or Piece.Frame or Piece.Rubble) } && !OnGround(n)).OrderBy(n => _model.Pieces[n].Middle.Y))
        {
            (int By, float Share)[] under = [.. Under(n)];
            float whole = under.Sum(u => u.Share);
            if (under.Length == 0 || under.Where(u => !lost.Contains(u.By)).Sum(u => u.Share) >= 0.35f * whole) continue;
            bool early = under.Where(u => !first.Contains(u.By)).Sum(u => u.Share) < 0.35f * whole;
            found.Add((n, early));
            lost.Add(n); // and what stands on it
            if (early) first.Add(n);
        }
        // Whatever no longer hangs together with the ground falls too: the muzzle of a long gun whose barrel is gone, the end of a beam.
        bool[] were = Joined([]), firstly = Joined(first), lastly = Joined(lost);
        for (int n = 0; n < _model.Pieces.Length; n++)
            if (were[n] && !lastly[n] && !lost.Contains(n) && _model.Pieces[n].Kind is not (Piece.Frame or Piece.Rubble)) found.Add((n, !firstly[n]));
        return found;
    }

    /// <summary>Which pieces hang together with the ground when these are gone.</summary>
    private bool[] Joined(HashSet<int> without)
    {
        CutModel.Cut[] all = _model.Pieces;
        var joined = new bool[all.Length];
        var ask = new Queue<int>(Enumerable.Range(0, all.Length).Where(n => !without.Contains(n) && all[n].Kind != Piece.Rubble && (OnGround(n) || all[n].Kind == Piece.Frame)));
        foreach (int n in ask) joined[n] = true;
        while (ask.TryDequeue(out int one))
            for (int n = 0; n < all.Length; n++)
                if (!joined[n] && !without.Contains(n) && all[n].Kind != Piece.Rubble && ((all[n].Middle - all[one].Middle).Abs() - all[n].Half - all[one].Half) is { X: < 0.15f, Y: < 0.15f, Z: < 0.15f }) { joined[n] = true; ask.Enqueue(n); }
        return joined;
    }
}
