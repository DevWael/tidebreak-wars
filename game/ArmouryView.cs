using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The armoury in the world: a battle in which nobody fights, the hall, its pieces, and the camera that goes around in it.</summary>
public sealed partial class ArmouryView : Node3D
{
    public readonly Battle Battle;
    public readonly ArmouryPlan Plan;
    public readonly PhotoEye Eye = new() { Pace = 1 };
    private readonly ArmourySet _set;

    // Where the camera looks, from where, and where it wants to be.
    public Vector3 At = new(377, 16, 214), WantedAt = new(377, 16, 214);
    public float Yaw, WantedYaw, Pitch = -0.12f, WantedPitch = -0.12f, Far = 110, WantedFar = 110;
    public float Hour { get; private set; } = Day;
    /// <summary>Day is the first light: the colours of the countries are true then, and the sun is low enough for shadows with a shape.</summary>
    public const float Day = 14.5f, Dusk = 18.8f, Night = 23;

    public ArmouryView(Battle battle)
    {
        Battle = battle;
        ProcessPriority = -40; // before the battle draws
        Plan = new ArmouryPlan(battle.Match.World.Types);
        float from = Plan.Reach.Values.Min(r => r.From) - 8, to = Plan.Reach.Values.Max(r => r.To) + 8;
        _set = new ArmourySet(Plan, from, to);
        battle.DrawsMore = Draw;
    }

    public override void _Ready()
    {
        AddChild(_set);
        AddChild(_key);
        Place(1);
        Battle.BeginPhoto(Eye);
        Battle.MarkGround();
        Battle.PhotoHour(Hour);
    }

    private readonly SpotLight3D _key = new() { LightColor = new Color("fff0dc"), SpotAngle = 32, SpotAttenuation = 0.6f, ShadowEnabled = false, Visible = false };

    /// <summary>A lamp over the shoulder of whoever looks, so that a piece never stands in its own shade.</summary>
    private void Lamp()
    {
        _key.Visible = Chosen != null && !OnRange;
        if (Chosen is not { } one) return;
        float far = 14 + Math.Max(one.Size, one.High) * 1.5f;
        Vector3 from = one.Middle + new Basis(Vector3.Up, Yaw - 0.75f) * new Vector3(0, 0.75f, 1).Normalized() * far;
        _key.LookAtFromPosition(from, one.Middle);
        (_key.SpotRange, _key.LightEnergy) = (far * 2, 1.7f + far * 0.03f);
    }

    public void SetHour(float hour) { Hour = hour; Battle.PhotoHour(hour); }

    public override void _Process(double delta)
    {
        Eye.Clock += delta;
        Place(1 - Mathf.Exp(-7 * (float)delta));
        RunShow((float)delta);
        RunSea((float)delta);
        RunRange();
        DrawWays();
        Lamp();
        if (!OnRange) Refine(); // there nobody of the hall is seen, and who is tried must keep his shapes
    }

    public void Jump() => Place(1);

    private void Place(float part)
    {
        // Whoever drives or flies away is followed.
        Vector3 to = Chosen is { } one && !OnRange ? WantedAt + (one.Place - one.Home) * (one.Kind == ArmouryKind.Aircraft ? 0.9f : 0.75f) : WantedAt;
        At = At.Lerp(to, part);
        Yaw = Mathf.LerpAngle(Yaw, WantedYaw, part);
        Pitch = Mathf.Lerp(Pitch, WantedPitch, part);
        Far = Mathf.Lerp(Far, WantedFar, part);
        (Eye.Yaw, Eye.Pitch, Eye.Sharp) = (Yaw, Pitch, At);
        Eye.Place = At - Eye.Ahead * Far;
        Eye.Place.Y = Math.Max(Eye.Place.Y, Battle.GroundBelow(Eye.Place) + 1.4f);
    }

    private void Draw(float level, float delta)
    {
        Battle.BeginPieces(delta);
        foreach (ArmouryPiece piece in Plan.Pieces) Battle.DrawPiece(piece, level, delta);
        Battle.EndPieces();
        foreach ((string bay, (float from, float to)) in Plan.Reach)
            if (Nation.Find(bay) != null) Battle.FlyFlag(bay, new Vector3((from + to) / 2 - 4, ArmouryPlan.Deck, 119), 1.9f);
        _set.Shine(Battle.Night);
        _set.Ground(Plan);
        _set.StepAside(Eye.Place, Eye.Ahead);
    }

    // ---- Shapes and paint: only what is near has its own ----

    private const int Most = 72, AtOnce = 5;        // models with their own shapes, and how many come from the disk at the same time
    private readonly HashSet<string> _own = [], _coming = [];

    /// <summary>All files of a piece: the models it is made of.</summary>
    private static string[] ModelsOf(UnitType type) => type.IsGiant ? GiantModels.PartsOf(type.Model) : type.IsBuilding ? BuildingModels.PartsOf(type.Model) : [type.Model];
    private static IEnumerable<string> FilesOf(UnitType type) =>
        ModelsOf(type).Select(m => $"res://assets/{(type.IsBuilding ? "buildings" : "units")}/{m}").SelectMany(m => (string[])[m + ".glb", m + "_colour.webp", m + "_detail.webp"]); // no text

    /// <summary>How many points of the screen a piece is long now.</summary>
    private float Seen(ArmouryPiece piece)
    {
        Vector3 off = piece.Middle - Eye.Place;
        float far = Math.Max(3, off.Length() - piece.Size / 2), points = Math.Max(piece.Size, piece.High) / far * 900 / (2 * Mathf.Tan(Mathf.DegToRad(Eye.Lens / 2)));
        return Eye.Ahead.Dot(off) < -piece.Size ? points * 0.15f : points;
    }

    /// <summary>Whoever is large on the screen gets its own shapes and paint, one in each picture, and the smallest give theirs back.</summary>
    private void Refine()
    {
        foreach (UnitType type in _coming.Select(id => Battle.Match.World.Types[Battle.Match.World.Types.Find(id)]).ToArray())
        {
            if (!Ahead.Has(FilesOf(type))) continue;
            _coming.Remove(type.Id);
            Give(type, true);
            break;
        }
        if (_coming.Count >= AtOnce) return;
        (ArmouryPiece Piece, float Seen)[] all = [.. Plan.Pieces.Select(p => (p, Seen(p))).OrderByDescending(p => p.Item2)];
        foreach ((ArmouryPiece piece, float seen) in all.Take(Most))
        {
            if (seen < 46 || _coming.Count >= AtOnce) break;
            if (_own.Contains(piece.Type.Id) || !_coming.Add(piece.Type.Id)) continue;
            Ahead.Ask(FilesOf(piece.Type));
        }
        if (_own.Count > Most && all.Reverse().FirstOrDefault(p => _own.Contains(p.Piece.Type.Id)).Piece is { } least) Give(least.Type, false);
    }

    /// <summary>At once, for whoever is wanted on the range.</summary>
    public void Need(UnitType type)
    {
        if (_own.Contains(type.Id)) return;
        _coming.Remove(type.Id);
        Give(type, true);
    }

    private void Give(UnitType type, bool own)
    {
        if (own) _own.Add(type.Id); else _own.Remove(type.Id);
        foreach (string model in ModelsOf(type))
        {
            // A few share their model with somebody else.
            if (!own && Plan.Pieces.Any(p => p.Type != type && _own.Contains(p.Type.Id) && ModelsOf(p.Type).Contains(model))) continue;
            Standins.Set(model, own);
            Battle.RenewPiece(type, model);
        }
        if (own) return;
        // A few files belong to two of them.
        string[] free = [.. FilesOf(type).Where(f => !Plan.Pieces.Any(p => (_own.Contains(p.Type.Id) || _coming.Contains(p.Type.Id)) && FilesOf(p.Type).Contains(f)))];
        foreach (string file in free.Where(f => f.EndsWith(".glb"))) UnitModels.Forget(file); // no text
        Ahead.Drop(free);
    }

    public bool IsReady => _coming.Count == 0;
}
