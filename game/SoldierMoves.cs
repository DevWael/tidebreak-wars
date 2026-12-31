using System.Text.Json;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The movements of soldiers who hold their weapon in one way, from tools/soldiers/moves.py. The file is a picture for the
/// graphics card: one row for each moment, two points for each bone (a turn, a place). The shader mixes the rows. The same numbers
/// stay here, because a shot has to leave the barrel and a pack has to sit on a back.
/// </summary>
public sealed class SoldierMoves
{
    public const int Chest = 2;

    /// <param name="First">Its first row.</param>
    /// <param name="Rows">How many it has. One that goes round has one more, the same as the first.</param>
    /// <param name="Stride">How far one round of it goes, in m of the model.</param>
    public readonly record struct Move(int First, int Rows, float Seconds, bool Loops, float Stride)
    {
        /// <summary>The row at a part of it from 0 to 1.</summary>
        public float At(float part) => First + (Loops ? Mathf.PosMod(part, 1) * Rows : Mathf.Clamp(part, 0, 1) * (Rows - 1));
    }

    private static readonly Dictionary<string, SoldierMoves> _all = [];

    public readonly ImageTexture Picture;
    public readonly Vector3 Muzzle; // where the shots leave, on the model as it was made
    public readonly int MuzzleOn;   // and the bone that moves it
    private readonly Dictionary<string, Move> _moves = [];
    /// <summary>He lies when nobody tells him anything.</summary>
    public readonly bool Waits;
    private readonly Vector4[] _points;
    private readonly int _wide, _rows;

    public static SoldierMoves Of(string style)
    {
        if (!_all.TryGetValue(style, out SoldierMoves? moves)) _all[style] = moves = new SoldierMoves(style);
        return moves;
    }

    private SoldierMoves(string style)
    {
        Waits = style == "long"; // no text
        byte[] file = Godot.FileAccess.GetFileAsBytes($"res://assets/units/moves/{style}.bin");
        int head = BitConverter.ToInt32(file, 4);
        using JsonDocument about = JsonDocument.Parse(file.AsMemory(8, head));
        JsonElement root = about.RootElement;
        (_wide, _rows) = (root.GetProperty("bones").GetInt32() * 2, root.GetProperty("rows").GetInt32());
        float[] muzzle = [.. root.GetProperty("muzzle").EnumerateArray().Select(n => n.GetSingle())];
        (Muzzle, MuzzleOn) = (new Vector3(muzzle[0], muzzle[1], muzzle[2]), root.GetProperty("muzzle_on").GetInt32());
        foreach (JsonProperty move in root.GetProperty("moves").EnumerateObject())
            _moves[move.Name] = new Move(move.Value.GetProperty("first").GetInt32(), move.Value.GetProperty("rows").GetInt32(), move.Value.GetProperty("seconds").GetSingle(), move.Value.GetProperty("loops").GetBoolean(),
                move.Value.TryGetProperty("stride", out JsonElement stride) ? stride.GetSingle() : 0);
        byte[] rows = file[(8 + head)..];
        Picture = Handed.Texture(Image.CreateFromData(_wide, _rows, false, Image.Format.Rgbah, rows));
        _points = new Vector4[_wide * _rows];
        for (int n = 0; n < _points.Length; n++) _points[n] = new Vector4(Number(n * 8), Number(n * 8 + 2), Number(n * 8 + 4), Number(n * 8 + 6));
        float Number(int at) => (float)BitConverter.ToHalf(rows, at);
    }

    /// <summary>A movement, or the first of the others that this style has.</summary>
    public string Has(params ReadOnlySpan<string> names)
    {
        foreach (string name in names) if (Knows(name)) return name;
        return "idle";
    }

    public bool Knows(string name) => Find(name) != null;
    public Move this[string name] => Find(name) is { } move ? move.Is : throw new KeyNotFoundException(name);

    // Each man asks several times in each picture. The names stand in the code, so the same name is the same object, and nobody has to read it again.
    private sealed record Known(Move Is);
    private readonly Dictionary<string, Known?> _asked = new(ReferenceEqualityComparer.Instance);

    private Known? Find(string name)
    {
        if (_asked.TryGetValue(name, out Known? known)) return known;
        return _asked[name] = _moves.TryGetValue(name, out Move move) ? new Known(move) : null;
    }

    /// <summary>Where a bone is: it takes a place on the model, as it was made, to where it is now. In m of the model.</summary>
    public Transform3D Bone(int bone, float row)
    {
        int low = Math.Clamp((int)row, 0, _rows - 1), high = Math.Min(low + 1, _rows - 1);
        float part = row - low;
        Vector4 turn = _points[low * _wide + bone * 2].Lerp(_points[high * _wide + bone * 2], part), place = _points[low * _wide + bone * 2 + 1].Lerp(_points[high * _wide + bone * 2 + 1], part);
        return new Transform3D(new Basis(new Quaternion(turn.X, turn.Y, turn.Z, turn.W).Normalized()), new Vector3(place.X, place.Y, place.Z));
    }
}
