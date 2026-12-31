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

    private readonly List<(int Slot, int Id, UnitType Type, Vector3 Place, Basis Turn, double Born)> _proud = []; // buildings that have just been finished
    private int _sites, _sitesNow;                                      // buildings on their way in the last picture, and in this one
    private float Hushed => Math.Min(12, 1.7f * Math.Max(0, _sites - 1)); // in dB: ten at once are not ten times as loud

    private static readonly Color SparkOf = new(1f, 0.62f, 0.24f), LockOf = new(0.62f, 0.84f, 1f);

    /// <summary>What happens around a building that is not finished yet. Call it after it was drawn.</summary>
    private void Raises(int i, UnitType type, Vector3 place, float age, float delta)
    {
        float part = age / BuildingModels.SpanOf(type);
        (int id, float was) = _rose[i];
        if (Now.Unfolded[i] < 1) (part, was) = (Now.FoldsUp[i] ? 1 : Now.Unfolded[i], id == Now.Id[i] ? was : 0);
        else if (id != Now.Id[i]) was = part < 0.2f ? 0 : part;
        _rose[i] = (Now.Id[i], part);
        if (part >= 1 && was >= 1 || part <= was || !Now.Alive[i]) return;
        _sitesNow++;
        bool brick = BuildingModels.IsBrick(type), wet = _terrain.Land.HeightAt(place.X, place.Z) < WaterLevel - 0.3f;
        float wide = type.Wide * Map.CellSize / 2000f, deep = type.Deep * Map.CellSize / 2000f, size = Math.Max(wide, deep);
        var turn = new Basis(Vector3.Up, Now.Heading[i]);
        if (was <= 0)
        {
            _sounds.PlayAt(brick ? "site_steam" : "site_servo", place, softer: Hushed);
            if (wet) _effects.Splash(place, 1 + size * 0.12f);
        }
        if (!OnView(place, size + 12)) { return; }
        // Dust creeps out at its feet as long as it grows, more of it at the start.
        if (!wet && Random.Shared.NextSingle() < delta * (4 + size * 1.4f) * (part < 0.3f ? 1.6f : 0.8f)) Foot(place, turn, wide, deep);
        if (_buildings.RisingOf(type) is { } parts)
            foreach (RiseModel.Beat beat in parts.Beats)
            {
                if (beat.At <= was) continue;
                if (beat.At > part) break;
                Vector3 at = place + turn * beat.Place;
                if (brick) Slammed(at, beat.Size, i);
                else if (beat.Size > 2.4f && Random.Shared.NextSingle() < 0.35f) { _effects.Glow(at, Math.Min(1.3f, 0.3f * beat.Size), LockOf * 0.8f, 0.14f); _sounds.PlayAt("site_latch", at, softer: Hushed); }
            }
        if (part < 1) return;
        // Done: it settles with its whole weight.
        _sounds.PlayAt(brick ? "site_slam" : "site_latch", place, softer: Hushed - 4);
        if (brick) _sounds.PlayAt("site_steam", place, softer: Hushed);
        if (_proud.Count < 12) _proud.Add((i, Now.Id[i], type, place, turn, _clock));
        if (wet) { _effects.Splash(place, 1 + size * 0.1f); return; }
        // One short breath of dust to all sides. It must not lie over the new building.
        for (int n = 0; n < 8 + size; n++) Foot(place, turn, wide + 0.8f, deep + 0.8f);
    }

    /// <summary>A plate has been put on: sparks fly, and dust falls out of the joint.</summary>
    private void Slammed(Vector3 at, float size, int who)
    {
        _effects.Slam(at, Math.Clamp(size * 0.22f, 0.5f, 1.5f), SparkOf);
        _sounds.PlayAt("site_slam", at, softer: Hushed + 2);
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
        _sounds.PlayAt("site_servo", where.Origin, softer: Hushed);
    }

    private void DrawLeaving(float delta)
    {
        (_sites, _sitesNow) = (_sitesNow + _leaving.Count, 0);
        Pride(delta);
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
            _sounds.PlayAt("site_latch", one.Where.Origin);
            if (!one.Type.OnWater) for (int n = 0; n < 12; n++) Foot(one.Where.Origin, one.Where.Basis, one.Type.Wide * 0.6f, one.Type.Deep * 0.6f);
        }
    }

    /// <summary>One small proud moment at the end: NATO lights a row of lamps around the foot of the house, the Soviet Union lets off steam under a red star.</summary>
    private void Pride(float delta)
    {
        for (int n = _proud.Count - 1; n >= 0; n--)
        {
            (int slot, int id, UnitType type, Vector3 place, Basis turn, double born) = _proud[n];
            float age = (float)(_clock - born), was = age - delta;
            if (age is > 1.6f or < 0 || !Now.Alive[slot] || Now.Id[slot] != id) { _proud.RemoveAt(n); continue; }
            float wide = type.Wide * Map.CellSize / 2000f + 0.3f, deep = type.Deep * Map.CellSize / 2000f + 0.3f;
            if (!OnView(place, wide + 12)) continue;
            if (BuildingModels.IsBrick(type))
            {
                foreach (Vector3 chimney in _buildings.ChimneysOf(type)) if (age < 1.1f) _effects.Steaming(place + turn * chimney, delta);
                float size = Math.Clamp(wide * 0.26f, 1.1f, 3.4f), high = _buildings.RisingOf(type)?.Box.End.Y ?? 8;
                if (type.Wide > 5) _effects.Star(place + Vector3.Up * (high + size * 1.1f), Camera.GlobalBasis, size, Math.Clamp(was / 0.5f, 0, 1), Math.Clamp(age / 0.5f, 0, 1));
                continue;
            }
            // Two lights run around the house from behind and meet at its door.
            int lamps = Math.Clamp((int)((wide + deep) / 2.2f), 5, 16);
            for (int lamp = (int)Math.Max(0, was / 0.8f * lamps); lamp < Math.Min(lamps, (int)(age / 0.8f * lamps)); lamp++)
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    float way = (lamp + 0.5f) / lamps * (2 * wide + 2 * deep); // half of the way around
                    Vector3 at = way < wide ? new(way, 0, -deep) : way < wide + 2 * deep ? new(wide, 0, -deep + way - wide) : new(wide - (way - wide - 2 * deep), 0, deep);
                    _effects.Glow(place + turn * new Vector3(at.X * side, 0.6f, at.Z), Math.Clamp(_zoom / 200, 0.4f, 1.1f), LockOf * 1.5f, 1.7f - age);
                }
        }
    }
}
