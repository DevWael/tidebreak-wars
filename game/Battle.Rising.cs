using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What one sees and hears around a building that is put together or taken apart: dust, sparks, locks. How its parts move: BuildingModels.Rising.cs.
// Only for the eye. How far a building is follows from the tick in which it was placed, so a loaded match goes on in the middle of it.
public partial class Battle
{
    private const float ApartIn = 0.62f; // selling takes this part of the time of building

    /// <summary>A sold building on its way into the ground.</summary>
    private sealed record Leaving(UnitType Type, int Team, int Player, Transform3D Where, float Span) { public double Born; public float Was = 1; }

    private readonly List<Leaving> _leaving = [];
    private readonly (int Id, float Part)[] _rose = new (int, float)[Snapshot.Capacity]; // how far each building was in the last picture
    /// <summary>For tests: how many sold buildings are still on their way.</summary>
    internal int LeavingNow => _leaving.Count;

    private static readonly Color SiteDust = new(0.44f, 0.37f, 0.28f, 0.42f), SparkOf = new(1f, 0.62f, 0.24f), LockOf = new(0.62f, 0.84f, 1f);

    /// <summary>What happens around a building that is not finished yet. Call it after it was drawn.</summary>
    private void Raises(int i, UnitType type, Vector3 place, float age, float delta)
    {
        float part = age / BuildingModels.SpanOf(type);
        (int id, float was) = _rose[i];
        if (Now.Unfolded[i] < 1) (part, was) = (Now.FoldsUp[i] ? 1 : Now.Unfolded[i], id == Now.Id[i] ? was : 0);
        else if (id != Now.Id[i]) was = part < 0.2f ? 0 : part;
        _rose[i] = (Now.Id[i], part);
        if (part >= 1 && was >= 1 || part <= was || !Now.Alive[i]) return;
        bool brick = BuildingModels.IsBrick(type), wet = _terrain.Land.HeightAt(place.X, place.Z) < WaterLevel - 0.3f;
        float wide = type.Wide * Map.CellSize / 2000f, deep = type.Deep * Map.CellSize / 2000f, size = Math.Max(wide, deep);
        var turn = new Basis(Vector3.Up, Now.Heading[i]);
        if (was <= 0)
        {
            _sounds.PlayAt(brick ? "wall_up" : "raise", place);
            if (wet) _effects.Splash(place, 1 + size * 0.12f);
        }
        if (!OnView(place, size + 12)) { if (part >= 1) _sounds.PlayAt("settles", place); return; }
        // Dust creeps out at its feet as long as it grows, more of it at the start.
        if (!wet && Random.Shared.NextSingle() < delta * (4 + size * 1.4f) * (part < 0.3f ? 1.6f : 0.8f)) Foot(place, turn, wide, deep);
        if (_buildings.RisingOf(type) is { } parts)
            foreach (RiseModel.Beat beat in parts.Beats)
            {
                if (beat.At <= was) continue;
                if (beat.At > part) break;
                Vector3 at = place + turn * beat.Place;
                if (brick) Slammed(at, beat.Size, i);
                else if (beat.Size > 2.4f && Random.Shared.NextSingle() < 0.35f) { _effects.Glow(at, Math.Min(1.3f, 0.3f * beat.Size), LockOf * 0.8f, 0.14f); _sounds.PlayAt("lock", at, softer: 11); }
            }
        if (part < 1) return;
        // Done: it settles with its whole weight.
        _sounds.PlayAt(brick ? "drop" : "settles", place, softer: brick ? 3 : 0);
        if (wet) { _effects.Splash(place, 1 + size * 0.1f); return; }
        _plumes.Roll(place, size * 0.62f, SiteDust with { A = brick ? 0.40f : 0.30f }, count: (int)(9 + size));
        if (brick) foreach (Vector3 chimney in _buildings.ChimneysOf(type)) for (int n = 0; n < 5; n++) _effects.Vapour(place + turn * chimney);
    }

    /// <summary>A plate has been put on: sparks fly, and dust falls out of the joint.</summary>
    private void Slammed(Vector3 at, float size, int who)
    {
        _effects.Slam(at, Math.Clamp(size * 0.22f, 0.5f, 1.5f), SparkOf);
        _sounds.PlayAt("hit", at, softer: 9);
        if (Random.Shared.NextSingle() < 0.3f) _sounds.PlayAt("weld", at, softer: 3);
    }

    private void Foot(Vector3 place, Basis turn, float wide, float deep)
    {
        float round = Random.Shared.NextSingle() * 4, along = (round % 1) * 2 - 1;
        Vector3 rim = (int)round switch { 0 => new(along * wide, 0.4f, deep), 1 => new(along * wide, 0.4f, -deep), 2 => new(wide, 0.4f, along * deep), _ => new(-wide, 0.4f, along * deep) };
        _effects.Billows(place + turn * rim, (turn * rim with { Y = 0 }).Normalized());
    }

    private bool OnView(Vector3 place, float reach) => _buildings.Sees(place, reach);

    /// <summary>A building was sold, or its place was cleared: it goes the way back.</summary>
    private void TakeApart(int unit)
    {
        UnitType type = Match.World.Types[Now.Type[unit]];
        if (!type.IsBuilding || !_buildings.Has(type) || _leaving.Count > 40) return;
        (Transform3D where, _) = _buildings.LastOf(unit);
        if (where.Basis.Determinant() == 0 || where.Origin.DistanceTo(Now.Place[unit]) > 14 || _buildings.InPieces.Contains(unit)) return;
        // It only turned into another one, or was put on legs.
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && Now.Place[i].DistanceSquaredTo(Now.Place[unit]) < 4) return;
        _leaving.Add(new Leaving(type, Now.Team[unit], Now.Player[unit], where, Math.Max(1.1f, BuildingModels.SpanOf(type) * ApartIn)) { Born = _clock });
        _rose[unit] = default;
        _sounds.PlayAt("raise", where.Origin);
    }

    private void DrawLeaving(float delta)
    {
        // What the player has ordered is cut while it is made: so it is there at once when he puts it down.
        if (Base != null) foreach (JobView job in Base.Jobs) if (Match.World.Types[job.Type] is { IsBuilding: true } ordered) _buildings.RisingOf(ordered);
        for (int n = _leaving.Count - 1; n >= 0; n--)
        {
            Leaving one = _leaving[n];
            float part = 1 - (float)(_clock - one.Born) / one.Span;
            if (part <= 0 || part > 1.001f) { _leaving.RemoveAt(n); if (part <= 0) End(one); continue; }
            _buildings.TakeApart(one.Type, one.Team, one.Player, one.Where, part);
            float wide = one.Type.Wide * Map.CellSize / 2000f, deep = one.Type.Deep * Map.CellSize / 2000f;
            if (Random.Shared.NextSingle() < delta * (4 + wide * 1.4f) && !one.Type.OnWater) Foot(one.Where.Origin, one.Where.Basis, wide, deep);
        }

        void End(Leaving one)
        {
            _sounds.PlayAt("settles", one.Where.Origin, softer: 4);
            if (!one.Type.OnWater) _plumes.Roll(one.Where.Origin, Math.Max(one.Type.Wide, one.Type.Deep) * 0.45f, SiteDust with { A = 0.26f }, count: 10);
        }
    }
}
