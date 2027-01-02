using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Ships that live: smoke, water out of the side, lamps that talk, birds, wet hulls. ShipLife.cs draws it, and here it learns what each ship does now. docs/ships.md
public partial class Battle
{
    private const float NearShips = 170, LowDraught = 0.34f; // m: within this one sees water run; and so much deeper than its keel line a large hull lies

    /// <summary>How much deeper a hull lies in the water than its model stands, in m: the dark line of its keel is then half under.</summary>
    private static float Draught(UnitType type, float over) => Dressing.Shows && !type.IsSnare && !type.Foils && type.Role != Role.Transport ? LowDraught * Math.Clamp(UnitModels.LengthOf(type) / 22, 0.25f, 1) * Mathf.SmoothStep(-0.8f, -1.15f, over) : 0;

    /// <summary>A boat on wheels or rubber sinks into deep water as far as a boat does, and glides over the beach on top of it.</summary>
    private float Settles(UnitType type, Vector3 place, float level) => Dressing.Shows && type.Id == "sea-tigers" ? 0.55f * Mathf.SmoothStep(0.5f, 1.6f, level - _terrain.Land.HeightAt(place.X, place.Z)) : 0; // no text

    // By themselves, so that they are only made for a ship that needs them, and not for each unit in each picture.
    private Func<Vector3, float> SeaOrLand(float level) => at => Math.Max(level, _terrain.Land.HeightAt(at.X, at.Z));
    private static Func<Vector3, float> Everywhere(float level) => _ => level;

    private void DrawShipLife(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        if (!Dressing.Shows) return; // in a pause too: what stands in the picture stays there
        float away = Camera.GlobalPosition.DistanceTo(place);
        bool under = _sunk[i] > 0.4f && Now.Depths[i] != Depth.None;
        float wet = _sailing.Soaks(i, type, Now.Id[i], level - place.Y, delta);
        _units.Soil(i, under ? default : new Dirt { Wet = wet, High = _sailing.WetUpTo(i) });
        if (under || type.IsSnare || away > 420 || !_units.Sees(place, UnitModels.LengthOf(type))) return;
        Transform3D pose = _units.PoseOf(i);
        bool fights = Now.Aim[i] >= 0;
        ShipLife life = _sailing.Life;
        _sailing.Calms(i, fights);
        if (away < NearShips)
        {
            float sheds = _sailing.ShedsOf(i);
            if (sheds > 0.02f) life.Sheds(i, pose, life.RimOf(type), sheds, SeaOrLand(level));
        }
        if (type.Settles > 0) Beaches(i, type, pose, level, delta);
        if (!ShipLife.Ways.TryGetValue(type.Model, out ShipWays? ways)) return;
        float pace = _sailing.PaceOf(i), pulls = Math.Clamp(3.2f * _sailing.StartsOf(i), 0, 1);
        if (ways.Funnels is { } funnels)
            foreach (Vector4 funnel in funnels)
                _effects.Funnel(pose * new Vector3(funnel.X, funnel.Y, funnel.Z), funnel.W * (away > 190 ? 1.25f : 1), ways.Coal, Math.Max(pulls, 0.35f * pace), new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * pace * type.Speed * Tide.TicksPerSecond / 1000f, delta);
        if (away > NearShips) return;
        life.Drains(i, type, ways, pose, level);
        if (ways.Sheds != null) life.Sheds(i, pose, ways.Sheds, 0.55f, Everywhere(level));
        if (ways.Birds > 0) life.Circle(i, ways.Birds, pose.Origin + Vector3.Up * UnitModels.HeightOf(type) * 0.8f, type.Model == "dovecote" ? 0.62f : 0.95f, _sailing.CalmOf(i), type.Model == "dovecote" ? new Color(1.1f, 1.1f, 1.1f) : Colors.White);
        if (ways.Talks is { } lamp && !fights && !Now.Jammed[i]) Talk(i, pose * lamp);
        if (BuildingWork.Has(type.Model)) _work.Draw(i, type.Model, pose, Paint.Of(Now.Team[i], Now.Player[i]), false, false, delta);
        Own(i, type, pose, level, delta);
    }

    /// <summary>A lamp on the bridge talks to the others: long and short, for a few seconds, then it waits for the answer.</summary>
    private void Talk(int i, Vector3 at)
    {
        double now = _clock + i * 5.3;
        if (now % 17 > 4.5) return;
        int beat = (int)(now / 0.16), word = beat / 6;
        float luck = Mathf.PosMod(Mathf.Sin(word * 12.99f + i * 7.1f) * 43758.5f, 1);
        bool burns = luck < 0.5f ? beat % 6 is 0 or 1 or 2 or 4 : beat % 6 is 0 or 2 or 4;
        if (burns) _units.Shine(at, 0.62f);
    }

    /// <summary>A hull that glides or swims goes over the line between sea and land: water is pressed out to both sides, and on land it runs off for a while.</summary>
    private void DrawShore(int i, UnitType type, Vector3 place, float level)
    {
        if (!Dressing.Shows) return;
        float delta = Paused ? 0 : (float)GetProcessDeltaTime();
        float ground = LandAt(place), sheds = _sailing.Leaves(i, Now.Id[i], ground < level - 0.25f, delta);
        if (ground < level - 0.25f && place.Y < level + 0.6f && _zoom < 300 && !type.Stilts && !type.Paves)
        {
            bool same = i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i];
            _sailing.Glides(i, type, same ? new Vector2(Now.Place[i].X - _before.Place[i].X, Now.Place[i].Z - _before.Place[i].Z).Length() : 0, same ? Mathf.AngleDifference(_before.Heading[i], Now.Heading[i]) : 0);
            _sailing.Line(i, type, place, Now.Heading[i], level, 0);
            _sailing.Wave(i, type, place, Now.Heading[i], level, 0.9f);
        }
        bool crosses = Now.Moving[i] && Math.Abs(ground - level) < 0.75f;
        if (sheds <= 0.02f && !crosses || _zoom > 260 || Camera.GlobalPosition.DistanceTo(place) > 260 || !_units.Sees(place, 12)) return;
        Transform3D pose = _units.PoseOf(i);
        if (crosses) PressOut(pose, type, level, ground < level ? 1 : 0.8f * sheds, ground, delta);
        if (ground >= level - 0.25f && Camera.GlobalPosition.DistanceTo(place) < NearShips) _sailing.Life.Sheds(i, pose, _sailing.Life.RimOf(type), sheds, SeaOrLand(level));
    }

    /// <summary>Water, and on the beach wet sand, that a hull throws up in front of it and to both sides.</summary>
    private void PressOut(in Transform3D pose, UnitType type, float level, float much, float ground, float delta, float reach = 1)
    {
        float half = UnitModels.LengthOf(type) / 2 * reach, wide = half * 0.42f, size = Math.Clamp(half / 7, 0.55f, 1.2f);
        Vector3 ahead = pose.Basis.Z with { Y = 0 }, aside = pose.Basis.X with { Y = 0 };
        for (float left = delta * 170 * much; left > 0; left--)
        {
            if (Random.Shared.NextSingle() > left) break;
            float side = Random.Shared.Next(2) * 2 - 1, along = Random.Shared.NextSingle() * 1.5f - 0.5f;
            Vector3 at = pose.Origin with { Y = Math.Max(level, ground) + 0.1f } + ahead * half * along + aside * side * wide;
            _effects.Sheet(at, (aside * side + ahead * 0.35f).Normalized(), size);
            if (ground > level - 0.5f && Random.Shared.NextSingle() < 0.2f) _effects.WetSand(at, (aside * side + ahead * 0.5f).Normalized(), size);
        }
    }

    /// <summary>A landing ship runs up on the beach, or backs off it.</summary>
    private void Beaches(int i, UnitType type, in Transform3D pose, float level, float delta)
    {
        if (!Now.Moving[i] || _zoom > 260) return;
        Vector3 bow = pose * new Vector3(0, 1, _sailing.HullOf(type).Stem - 1);
        float ground = _terrain.Land.HeightAt(bow.X, bow.Z);
        if (ground < level - 1.5f || ground > level + 1) return;
        PressOut(new Transform3D(pose.Basis, pose.Origin + pose.Basis.Z * _sailing.HullOf(type).Stem * 0.7f), type, level, 0.7f, ground, delta, 0.3f);
    }

    /// <summary>What only this ship does.</summary>
    private void Own(int i, UnitType type, in Transform3D pose, float level, float delta)
    {
        double now = _clock + i * 1.37;
        Vector3 ahead = pose.Basis.Z;
        switch (type.Model)
        {
            case "beeline":
                // Light runs along the coils to the bow, slowly and faintly: they are kept warm.
                float runs = (float)(now / 3.1 % 1) * 1.6f;
                if (runs < 1) for (int side = -1; side <= 1; side += 2) _units.Glimmer(pose * new Vector3(0.95f * side, 6.55f, Mathf.Lerp(-10, 11, runs)), 0.55f * Mathf.Sin(runs * Mathf.Pi), new Color(0.25f, 0.9f, 1.4f));
                break;
            case "hearthlight":
                if (Random.Shared.NextSingle() < delta * 6) _effects.Ash(pose * new Vector3(0, 5.4f, -0.6f), 0.7f);
                break;
            case "black-ice":
                // Cold air falls down along the hull.
                if (Random.Shared.NextSingle() < delta * 5)
                {
                    float side = Random.Shared.Next(2) * 2 - 1;
                    _effects.Vapour(pose * new Vector3(3.9f * side, 3.6f, Random.Shared.NextSingle() * 14 - 6), pose.Basis.X * side * 0.5f + Vector3.Down * 1.1f, 1.5f, 0.9f, -0.35f);
                }
                break;
            case "ninelink":
                // The dragon breathes out through its nose.
                if (now % 6.5 < 1.1 && Random.Shared.NextSingle() < delta * 16)
                    for (int side = -1; side <= 1; side += 2) _effects.Vapour(pose * new Vector3(0.42f * side, 4.7f, 13.2f), ahead * 2.2f + pose.Basis.X * side * 0.9f, 0.8f, 1.3f, 0.5f);
                break;
            case "oxcart":
                if (now % 7.5 < 0.8 && Random.Shared.NextSingle() < delta * 18)
                    for (int side = -1; side <= 1; side += 2) _effects.Vapour(pose * new Vector3(0.9f * side, 3.6f, 12.1f), ahead * 1.9f + pose.Basis.X * side * 0.8f, 0.6f, 0.8f, 0.5f);
                break;
            case "noonday":
                // The sun runs over the mirror.
                float glint = (float)(now / 5.3 % 1);
                if (glint < 0.16f && _night == null) _units.Glimmer(pose * new Vector3(Mathf.Lerp(-2.6f, 2.6f, glint / 0.16f), 10.2f, -2.3f), 1.5f * Mathf.Sin(glint / 0.16f * Mathf.Pi), new Color(1.5f, 1.15f, 0.55f));
                break;
            case "seawall":
                float beats = 0.5f + 0.5f * Mathf.Sin((float)(now * 1.6 % Math.Tau));
                _units.Glimmer(pose * new Vector3(0, 7.4f, -2.6f), 1.5f + 0.5f * beats, new Color(0.10f, 0.36f, 0.45f) * (0.4f + 0.6f * beats));
                break;
            case "bristler":
                // It sweats steam out of the cracks of its dome.
                if (now % 4.7 < 0.7 && Random.Shared.NextSingle() < delta * 20)
                {
                    float round = (int)(now / 4.7) * 2.4f;
                    Vector3 way = pose.Basis * new Vector3(Mathf.Sin(round), 0.35f, Mathf.Cos(round));
                    _effects.Vapour(pose * new Vector3(0, 3.6f, 1.2f) + way * 2.3f, way * 2.4f, 0.8f, 1.2f, 0.6f);
                }
                break;
        }
    }
}
