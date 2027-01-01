using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The armoury stands in a battle of its own: the same models, sea, light and rules. Its pieces are no units; they are only drawn. See Armoury.cs.
public partial class Battle
{
    /// <summary>What else is drawn with the units of a picture. Only the armoury has something.</summary>
    internal Action<float, float>? DrawsMore { get; set; }

    internal Terrain Ground => _terrain;
    /// <summary>What is painted on this layer lies on the ground and not on who stands there.</summary>
    internal const uint OnlyGround = 1u << 17;
    internal void MarkGround() { foreach (MeshInstance3D part in _terrain.GetChildren().OfType<MeshInstance3D>()) part.Layers |= OnlyGround; }
    internal Effects Smoke => _effects;

    private GiantModels? _shownGiants;

    internal void BeginPieces(float delta) => _shownGiants?.Begin(Camera, delta);
    internal void EndPieces() => _shownGiants?.End();

    /// <summary>Draws one piece as a battle would draw it.</summary>
    internal void DrawPiece(ArmouryPiece piece, float level, float delta)
    {
        UnitType type = piece.Type;
        int coat = World.MostPlayers + (Country.Find(piece.Coat)?.Index ?? 0) + (piece.IsNato ? 0 : 16), i = piece.Slot;
        Vector3 place = piece.Place;
        if (type.IsGiant)
        {
            if (_shownGiants == null) AddChild(_shownGiants = new GiantModels(_terrain.Land));
            GiantPlan plan = GiantPlan.Of(type);
            var turn = new Basis(Vector3.Up, piece.Heading);
            (Vector3, Vector3, int)[] feet = [.. plan.Feet.Select(f => place + turn * new Vector3(f.Side, 0, f.Ahead) / 1000f).Select(f => (f, f, 0))];
            _shownGiants.Draw(new GiantView(i, type.Index, -1000, 0, Vector3.Zero, feet, [1, 1, 1, 1], -1, 1, -1000, -1000, Vector3.Zero, false), type, 0, coat, place, piece.Heading, level, Now.Tick, piece.Aim, BedAt);
            return;
        }
        if (type.IsBuilding)
        {
            if (!_buildings.Has(type)) return;
            bool floats = type.OnWater;
            float ground = floats ? BedAt(place.X, place.Z) : place.Y;
            if (floats) place.Y = BuildingModels.HeightOf(ground, level, false, true) + 0.05f * Mathf.Sin((float)_clock * 0.9f + i);
            _buildings.Draw(i, type, 0, coat, place, piece.Heading, ground, false, floats, piece.Aim, false, piece.Works, piece.Hurt * 0.75f, 100, 0, 1, dark: _night is { Dark: > 0.3f }, ready: true);
            if (piece.Hurt > 0.3f) _effects.Burn(place + new Vector3(type.Wide * 0.4f, 3.5f, type.Deep * 0.3f), piece.Hurt, delta, seat: LookOf(type) is { Cut.Hull: { } hull } ? new Pyre(hull, _buildings.LastOf(i).Where) : null);
            return;
        }
        Basis stands;
        if (type.Mover == Mover.Ship)
        {
            place.Y = level - 1.2f + 0.16f * Mathf.Sin((float)_clock * 1.6f + i); // as deep as in every match: see Snapshot
            stands = new Basis(Vector3.Up, piece.Heading) * Basis.FromEuler(new Vector3(0.012f * Mathf.Sin((float)_clock * 1.1f + i), 0, 0.02f * Mathf.Sin((float)_clock * 0.8f + i * 1.7f)));
        }
        else if (type.Mover == Mover.Air)
        {
            place.Y += 0.35f * Mathf.Sin((float)_clock * 0.9f + i * 1.3f);
            stands = new Basis(Vector3.Up, piece.Heading) * Basis.FromEuler(new Vector3(0.02f * Mathf.Sin((float)_clock * 0.7f + i), 0, piece.Bank + 0.035f * Mathf.Sin((float)_clock * 0.6f + i * 2.1f)));
        }
        else stands = new Basis(Vector3.Up, piece.Heading);
        _units.Rests(i, false);
        _units.Fired(i, type, type.Ammo);
        _units.Draw(i, type, 0, coat, place, stands, piece.Heading, piece.Aim, piece.Speed, 0, type.Figures, type.Mover == Mover.Foot ? (x, z) => Math.Abs(x - piece.Home.X) < 3 && Math.Abs(z - piece.Home.Z) < 3 ? piece.Home.Y : ArmouryPlan.Deck : null);
        if (type.Mover != Mover.Foot && piece.Hurt > 0.3f) _effects.Burn(_units.PlaceOn(i, UnitModels.SmokeOf(type)), piece.Hurt - 0.2f, delta, seat: SeatOf(i, type));
        if (type.Mover == Mover.Air && piece.Speed > 0) foreach (Vector3 jet in UnitModels.JetsOf(type)) _effects.Jet(_units.PlaceOn(i, jet), new Vector3(Mathf.Sin(piece.Heading), 0, Mathf.Cos(piece.Heading)), false, _zoom, delta);
    }

    /// <summary>A model has other shapes and paint now: see Standins.</summary>
    internal void RenewPiece(UnitType type, string model)
    {
        if (type.IsGiant) _shownGiants?.Renew(model); else if (type.IsBuilding) _buildings.Renew(model); else _units.Renew(model);
    }

    internal void FlyFlag(string country, Vector3 place, float size) => _flags.Draw(Nation.Find(country), place, size);

    internal static float? RayHits(Vector3 from, Vector3 way, Vector3 middle, Vector3 half) => HitsBox(from, way, middle, half, 0);
    /// <summary>The sea is so many ticks further.</summary>
    internal void TurnSea(int ticks) { _step.Wait(); Tides.Shift(ticks); }
    internal void ShowRings(bool on) => _ringDraw.Visible = on;
    /// <summary>Whom a click on the range means: an enemy, or -1.</summary>
    internal int FoeAt(Vector2 screen) => UnitAt(screen, team => team != Side);
    internal void MarkForShow(Vector3 place, bool attack) { Mark(place, attack ? new Color("ff6b57") : new Color("8ff0a8")); _sounds.Play(attack ? "attack" : "order"); } // no text

    /// <summary>A piece of the hall fires out over the water. It is only for the eye.</summary>
    internal void FirePiece(ArmouryPiece piece, Weapon gun, Vector3 to, bool other)
    {
        UnitType type = piece.Type;
        Vector3 from = type.IsGiant ? _shownGiants?.Fire(piece.Slot, to) ?? piece.Middle : type.IsBuilding ? _buildings.Fire(piece.Slot, type, to, other) : _units.Fire(piece.Slot, type, piece.Place, piece.Heading, to, other);
        if (gun.Flight == Flight.Beam && gun.Arcs > 0) _effects.Beam(from, to, new Color("8fd8ff"), 2, SplitBeamLasts);
        else if (!LaunchOfGiants(gun, from, to, piece.IsNato) && !LaunchOfVehicles(gun, from, to, piece.IsNato))
        {
            Span<Effects.Round> rounds = stackalloc Effects.Round[Math.Clamp(gun.Volley, 1, 16)];
            float flies = Math.Max(0.05f, gun.FlightTicks((int)(from.DistanceTo(to) * 1000)) * (float)TickLength);
            for (int n = 0; n < rounds.Length; n++) rounds[n] = new Effects.Round(to + new Vector3(3 * Mathf.Sin(n * 2.4f), 0, 3 * Mathf.Cos(n * 2.4f)), n * gun.Spacing * (float)TickLength, flies);
            _effects.Barrels = type.Mover == Mover.Foot && !type.IsGiant ? _units.Barrels : null;
            _effects.Shot(gun, DressOf(type.Army), from, to, rounds);
        }
        _sounds.PlayAt(_sounds.ShotOf(gun), from);
    }

    internal void HitWater(Vector3 place, float size) { _effects.Splash(place with { Y = WaterLevel }, size); _sounds.PlayAt("splash", place); } // no text
}
