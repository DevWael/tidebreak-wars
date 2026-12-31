using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a weapon leaves on a building.</summary>
public enum Scar : byte { None, Shell, Blast, Flame, Cut, Branch, Frost, Pocks }

/// <summary>
/// The marks of shots on buildings: a crater, a burn, a cut, a frozen patch, each where it was hit. They stay until somebody repairs the building.
/// A small picture has a row for each marked building with the newest eight, and building.gdshader reads it; which row, stands
/// in the colour of the instance. Only for the eye, and never saved.
/// </summary>
public sealed class HitMarks
{
    public const int Rows = 31, Each = 8, Step = 1024; // Step: the row lies so many times over the number of the country in the colour
    private struct Mark { public Vector3 Place; public float Size, Angle, Heat, Luck; public Scar Kind; public double Born; }
    private sealed class Row { public int Slot = -1, Id; public float Health; public double Last; public readonly List<Mark> Marks = []; }

    private readonly Row[] _rows = [.. Enumerable.Range(0, Rows).Select(_ => new Row())];
    private readonly Dictionary<int, int> _of = []; // the row of a building, by slot
    private readonly float[] _list = new float[(Rows + 1) * Each * 2 * 4];
    private readonly byte[] _bytes = new byte[(Rows + 1) * Each * 2 * 16];
    private readonly Image _image = Image.CreateEmpty(Each * 2, Rows + 1, false, Image.Format.Rgbaf);
    private readonly ImageTexture _picture;
    private readonly Random _dice = new(7);
    private bool _changed;
    private double _told;

    public HitMarks() => _picture = ImageTexture.CreateFromImage(_image);
    public Texture2D Picture => _picture;
    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();

    public static Scar Of(Weapon gun) => gun.Puts?.Look is ConditionLook.Frost or ConditionLook.Ice ? Scar.Frost : gun.Flight switch
    {
        Flight.Instant => Scar.Pocks,
        Flight.Beam => Scar.Cut,
        Flight.Lightning => Scar.Branch,
        Flight.Flame => gun.DamageType == DamageType.Fire ? Scar.Flame : Scar.Frost,
        _ => gun.DamageType switch { DamageType.Fire => Scar.Flame, DamageType.Energy => Scar.Branch, DamageType.Bullet => Scar.Pocks, _ => gun.Blast >= 2500 || gun.Flight is Flight.Rocket or Flight.Missile or Flight.Bomb or Flight.Lob ? Scar.Blast : Scar.Shell },
    };

    /// <summary>What to add to the A of the colour of a building, so that its shader finds the marks.</summary>
    public int CodeOf(int slot, int id) => _of.TryGetValue(slot, out int row) && _rows[row].Id == id ? (row + 1) * Step : 0;

    /// <summary>A shot has hit a building.</summary>
    /// <param name="skin">Places on its walls and roofs, and where they look.</param>
    /// <param name="way">How the shot flew, seen from the model.</param>
    public void Hit(int slot, int id, float health, (Vector3 At, Vector3 Looks)[] skin, Vector3 way, Scar kind, float size, double clock)
    {
        if (kind == Scar.None || skin.Length == 0) return;
        if (!_of.TryGetValue(slot, out int number))
        {
            number = 0;
            for (int n = 1; n < Rows; n++) if (_rows[n].Slot < 0 && _rows[number].Slot >= 0 || _rows[n].Slot < 0 == _rows[number].Slot < 0 && _rows[n].Last < _rows[number].Last) number = n;
            if (_rows[number].Slot >= 0) _of.Remove(_rows[number].Slot);
            _rows[number].Marks.Clear();
            _of[slot] = number;
            (_rows[number].Slot, _rows[number].Id) = (slot, id);
        }
        Row row = _rows[number];
        if (row.Id != id) { row.Marks.Clear(); row.Id = id; }
        (row.Health, row.Last, _changed) = (health, clock, true);
        List<Mark> marks = row.Marks;
        // What burns or freezes in one place makes one large mark and not eight.
        bool stays = kind is Scar.Flame or Scar.Frost or Scar.Cut or Scar.Branch;
        for (int n = 0; stays && n < marks.Count; n++)
            if (marks[n] is var before && before.Kind == kind && clock - before.Born < (kind is Scar.Flame or Scar.Frost ? 5 : 0.7)) { before.Born = clock; before.Heat = 1; before.Size = Math.Min(before.Size * (kind is Scar.Flame or Scar.Frost ? 1.03f : 1), size * 1.8f); marks[n] = before; return; }
        // The first place on the way of the shot that looks towards it, or up: there one sees it too.
        float reach = 0;
        foreach ((Vector3 at, _) in skin) reach = Math.Max(reach, at.Length());
        Vector3 aim = skin[_dice.Next(skin.Length)].At * new Vector3(0.62f, 0.95f, 0.62f), best = skin[0].At;
        float least = float.MaxValue;
        foreach ((Vector3 at, Vector3 looks) in skin)
        {
            if (looks.Dot(-way) + 0.55f * looks.Y < 0.2f) continue;
            Vector3 to = at - aim;
            float deep = to.Dot(way), beside = (to - way * deep).Length() + 0.22f * (deep + reach);
            foreach (Mark other in marks) if (other.Place.DistanceTo(at) < 0.8f * size) beside += size;
            if (beside < least) (least, best) = (beside, at);
        }
        if (marks.Count == Each) marks.RemoveAt(marks.Take(Each - 2).Select((m, n) => (m.Size, n)).Min().n); // the smallest makes place
        marks.Add(new Mark { Place = best, Size = size * Any(0.85f, 1.2f), Angle = Any(0, Mathf.Tau), Heat = 1, Luck = Any(0, 0.9f), Kind = kind, Born = clock });
    }

    /// <summary>A building in this picture: while it is repaired the marks go, the oldest first.</summary>
    public void Look(int slot, int id, float health, bool alive)
    {
        if (!_of.TryGetValue(slot, out int number)) return;
        Row row = _rows[number];
        if (row.Id != id || !alive || health > 0.985f) { _of.Remove(slot); (row.Slot, _changed) = (-1, true); row.Marks.Clear(); return; }
        if (health < row.Health) row.Health = health;
        if (health > row.Health + 0.06f && row.Marks.Count > 0) { row.Marks.RemoveAt(0); (row.Health, _changed) = (health, true); }
    }

    /// <summary>Writes the picture, 20 times a second as long as something still glows.</summary>
    public void Draw(double clock)
    {
        bool hot = false;
        foreach (Row row in _rows) if (row.Slot >= 0 && clock - row.Last < 9) { hot = true; break; }
        if (!_changed && !(hot && Math.Abs(clock - _told) > 0.05)) return;
        (_changed, _told) = (false, clock);
        Array.Clear(_list);
        for (int r = 0; r < Rows; r++)
        {
            int n = 0;
            foreach (Mark mark in _rows[r].Marks)
            {
                int at = ((r + 1) * Each * 2 + n++ * 2) * 4;
                float age = (float)Math.Max(0, clock - mark.Born), heat = MathF.Exp(-age / (mark.Kind switch { Scar.Flame => 3.2f, Scar.Cut => 2.2f, Scar.Frost => 40, Scar.Branch => 0.9f, _ => 1.6f }));
                (_list[at], _list[at + 1], _list[at + 2], _list[at + 3]) = (mark.Place.X, mark.Place.Y, mark.Place.Z, mark.Size);
                (_list[at + 4], _list[at + 5], _list[at + 6], _list[at + 7]) = ((float)mark.Kind, heat, mark.Angle, mark.Luck);
            }
        }
        Buffer.BlockCopy(_list, 0, _bytes, 0, _bytes.Length);
        _image.SetData(Each * 2, Rows + 1, false, Image.Format.Rgbaf, _bytes);
        _picture.Update(_image);
    }
}
