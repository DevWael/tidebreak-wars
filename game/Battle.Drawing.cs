using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Draws the units, wrecks, rings and vents of the battle.
public partial class Battle
{
    private VentModel[] _vents = [];
    private readonly List<(int Unit, UnitType Type, int Team, Vector3 Place, float Heading, double Born, bool Drowned)> _wrecks = [];
    private readonly UnitModels _units = new(Snapshot.Capacity);
    private readonly Effects _effects = new();
    private readonly MissileModels _missiles = new();
    private MultiMeshInstance3D _ringDraw = null!;
    private readonly Vector3[] _up = new Vector3[Snapshot.Capacity];
    private int _rings;
    private Vector3 _mark;
    private Color _markColour;
    private Terrain _terrain = null!;

    public float WaterLevel => Tide.Level(Now.Tick) / 1000f;

    private void LeaveTrails()
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Kind[i] is not (Mover.Fixed or Mover.Foot)) _terrain.Trails.Follow(i, Now.Kind[i], Match.World.Types[Now.Type[i]].Speed, Now.Place[i], Now.Heading[i], WaterLevel);
        // The water boils over what just sank.
        foreach ((_, UnitType type, _, Vector3 place, _, double born, bool drowned) in _wrecks)
            if (drowned || place.Y < WaterLevel - 0.3f) _terrain.Trails.Stain(place, (type.Mover == Mover.Ship ? 11 : 6) * (1 - 0.6f * (float)(_clock - born) / Stays(type.Mover, drowned)), true, 210);
        _terrain.Trails.Fade(WaterLevel);
    }

    /// <summary>How a unit stands: tanks and hovercraft follow the ground, ships and floating hovercraft rock on the waves.</summary>
    private Basis Stand(int i, Vector3 place, float heading, float level, float delta)
    {
        if (Now.Kind[i] == Mover.Foot) { _up[i] = Vector3.Up; return new Basis(Vector3.Up, heading); }
        bool ship = Now.Kind[i] == Mover.Ship, floats = ship ? place.Y < level - 0.8f : Now.Kind[i] == Mover.Hover && place.Y < level + 0.4f; // a stranded ship lies still
        Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading)), side = new(ahead.Z, 0, -ahead.X), up = Vector3.Up;
        if (!floats && !ship)
        {
            ahead.Y = Lean(place, ahead, 3.4f);
            side.Y = Lean(place, side, 2.2f);
            up = ahead.Cross(side).Normalized();
        }
        // A heavy machine tips over an edge, it does not jump.
        up = _up[i] == Vector3.Zero ? up : _up[i].Lerp(up, 1 - Mathf.Exp(-4 * delta)).Normalized();
        _up[i] = up;
        Basis turn = Upright(up, heading);
        float swell = (float)_clock * 1.1f + i * 1.7f;
        return floats ? turn * Basis.FromEuler(new Vector3(0.018f * Mathf.Sin(swell), 0, 0.03f * Mathf.Sin(swell * 0.8f))) : turn;
    }

    private static Basis Upright(Vector3 up, float heading)
    {
        Vector3 across = up.Cross(new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading))).Normalized();
        return new Basis(across, up, across.Cross(up));
    }

    /// <summary>The slope of the ground under a unit in one direction. Beside a cliff it goes by the side that a unit
    /// can stand on, and it is never more than 18 degrees.</summary>
    private float Lean(Vector3 place, Vector3 way, float reach)
    {
        Landscape land = _terrain.Land;
        float here = land.HeightAt(place.X, place.Z);
        float front = (land.HeightAt(place.X + way.X * reach, place.Z + way.Z * reach) - here) / reach, back = (here - land.HeightAt(place.X - way.X * reach, place.Z - way.Z * reach)) / reach;
        const float cliff = 0.42f;
        float slope = Math.Max(Math.Abs(front), Math.Abs(back)) < cliff ? (front + back) / 2 : Math.Abs(front) < Math.Abs(back) ? front : back;
        return Mathf.Clamp(slope, -0.26f, 0.26f);
    }

    private readonly List<(UnitType Type, Vector3 Place, double Born)> _ruins = [];

    private void DrawWrecks(float level, float delta)
    {
        // Where a building stood it burns and smokes for a while.
        _ruins.RemoveAll(r => _clock - r.Born > 18);
        foreach ((UnitType type, Vector3 place, double born) in _ruins)
            for (int n = 0; n < 1 + type.Wide / 4; n++)
                _effects.Burn(new Vector3(place.X + type.Wide * 0.8f * Mathf.Sin(n * 2.4f), Math.Max(place.Y, level) + 0.6f, place.Z + type.Deep * 0.8f * Mathf.Cos(n * 1.9f)), 1 - (float)(_clock - born) / 18, delta);
        // A lost unit burns for a while and then sinks into the sand or the sea. A drowned tank stays on the seabed
        // under foam and bubbles for longer, so that the player sees what the tide did.
        _wrecks.RemoveAll(w => _clock - w.Born > Stays(w.Type.Mover, w.Drowned));
        foreach ((int unit, UnitType type, int team, Vector3 place, float heading, double born, bool drowned) in _wrecks)
        {
            bool ship = type.Mover == Mover.Ship, wet = drowned || place.Y < level - 0.3f;
            float stays = Stays(type.Mover, drowned), age = (float)(_clock - born), gone = Mathf.SmoothStep(ship ? 0.5f : stays - 4, stays, age);
            float tilt = Mathf.SmoothStep(0, ship ? 6 : 1.5f, age);
            Basis turn = Upright(_up[unit] == Vector3.Zero ? Vector3.Up : _up[unit], heading) * (ship ? Basis.FromEuler(new Vector3(-0.22f * tilt, 0, 0.45f * tilt)) : drowned ? Basis.FromEuler(new Vector3(0.10f * tilt, 0, 0.22f * tilt)) : Basis.Identity);
            _units.Draw(unit, type, team, place + Vector3.Down * gone * (ship ? 11 : 5), turn, heading, null, 0, drowned ? Math.Min(0.75f, age * 0.4f) : Math.Min(1, age * 4));
            var above = new Vector3(place.X, level, place.Z);
            if (wet && gone < 0.9f)
                _effects.Bubble(above, ship ? 5 : 2.5f, delta);
            if (!drowned && gone < 0.6f) _effects.Burn((ship || !wet ? place : above) + Vector3.Up * (ship ? 4 : 1.8f), wet && !ship ? 0.35f : 1 - 0.6f * age / stays, delta);
        }
    }

    private SalvageModels? _salvage;
    private float[] _fieldSeen = []; // what was left in each salvage field when the player last saw it
    private readonly BuildingModels _buildings = new();
    /// <summary>The models of buildings, with the preview of a new one: see BuildingModels.Ghost.</summary>
    public BuildingModels Buildings => _buildings;

    private void DrawBuilding(int i, Vector3 place, float level, float delta)
    {
        UnitType type = Match.World.Types[Now.Type[i]];
        if (!_buildings.Has(type)) return;
        float ground = Snapshot.GroundAt(Match.World.Map, (int)(place.X * 1000), (int)(place.Z * 1000)), age = Now.Born[i] == 0 ? 100 : (Now.Tick - Now.Born[i]) / (float)Tide.TicksPerSecond;
        place.Y = BuildingModels.HeightOf(ground, level, Now.Legs[i], Now.Floats[i]) + (Now.Floats[i] ? 0.05f * Mathf.Sin((float)_clock * 0.9f + i) : 0);
        int target = Now.Aim[i];
        float? aim = target >= 0 && target < Now.Count && Now.Alive[target] ? Mathf.Atan2(Now.Place[target].X - place.X, Now.Place[target].Z - place.Z) : null;
        _buildings.Draw(i, type, Now.Team[i], place, Now.Heading[i], ground, Now.Legs[i], Now.Floats[i], aim, Now.Asleep[i], Now.Works[i], Math.Max(0, 0.45f - Now.Health[i]), age);
        if (Now.Health[i] < 0.5f && Now.Alive[i])
        {
            // The worse it is, the more places burn.
            float wide = type.Wide * 0.55f, deep = type.Deep * 0.55f;
            for (int n = 0; n < (Now.Health[i] < 0.25f ? 3 : 1); n++)
                _effects.Burn(place + new Vector3(wide * Mathf.Sin(i + n * 2.4f), 3.5f, deep * Mathf.Cos(i * 1.7f + n * 2.1f)), 0.75f - Now.Health[i], delta);
        }
        if (age is > 1.3f and < 1.9f && GD.Randf() < delta * 40) _effects.Whirl(place + new Vector3((GD.Randf() - 0.5f) * type.Wide * 2.2f, 0.3f, (GD.Randf() - 0.5f) * type.Deep * 2.2f));
        if (Selected.Contains(i)) Ring(new Vector3(place.X, Math.Max(place.Y, level) + 0.6f, place.Z), Vector3.Up, type.Reach / 1000f, 0.3f, new Color(0.62f, 1f, 0.60f));
    }

    private static readonly Color Gold = new("ffcf6a");

    /// <summary>The salvage on the seabed. A thin golden ring says that it lies dry and can be collected.</summary>
    private void ShowSalvage(float level)
    {
        if (_salvage == null) return;
        for (int f = 0; f < _fieldSeen.Length; f++)
        {
            if (Now.Fields[f] >= 0) _fieldSeen[f] = Now.Fields[f];
            Vector3 place = _salvage.PlaceOf(f);
            if (_fieldSeen[f] > 0 && level - place.Y < Map.WadeDepth / 1000f && Now.Knows(place)) Ring(place + Vector3.Up * 0.7f, Vector3.Up, Match.SalvageRadius / 1000f, 0.25f, Gold with { A = 0.55f });
        }
        foreach (Vector3 wreck in Now.Wrecks)
        {
            float ground = _terrain.Land.HeightAt(wreck.X, wreck.Z);
            if (level - ground < Map.WadeDepth / 1000f) Ring(new Vector3(wreck.X, ground + 0.5f, wreck.Z), Vector3.Up, 3.2f, 0.2f, Gold with { A = 0.5f });
        }
        _salvage.Show(_fieldSeen, Now.Wrecks);
    }

    private static float Stays(Mover kind, bool drowned) => drowned ? 14 : kind == Mover.Ship ? 9 : 13;

    private void Draw(float delta)
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1), tick = Now.Tick - 1 + blend;
        float level = Mathf.Lerp(Tide.Level(Math.Max(0, Now.Tick - 1)), Tide.Level(Now.Tick), blend) / 1000f;
        float left = Tide.TicksToNextPhase(Now.Tick) / (float)Tide.TicksPerSecond;
        float warning = Tide.Phase(Now.Tick) == TidePhase.Ebb && left < 25 ? 0.55f + 0.45f * Mathf.Sin((float)_clock * 5) : 0;
        _terrain.Show(level, tick, ShowTide ? 1 : 0, warning, _zoom);
        Fog?.Fade(delta);
        _units.Begin(Camera, delta);
        _buildings.Begin(Camera, delta);
        _rings = 0;
        for (int i = 0; i < Now.Count; i++)
        {
            if (Now.Remembered[i]) DrawBuilding(i, Now.Place[i], level, delta);
            if (!Now.Alive[i]) continue;
            Vector3 place = PlaceOf(i);
            float heading = i < _before.Count && _before.Alive[i] ? Mathf.LerpAngle(_before.Heading[i], Now.Heading[i], blend) : Now.Heading[i];
            Mover kind = Now.Kind[i];
            if (kind == Mover.Fixed) { DrawBuilding(i, place, level, delta); continue; }
            if (kind is not (Mover.Tank or Mover.Foot)) place.Y += kind == Mover.Ship ? place.Y > level - 0.8f ? 0 : 0.16f * Mathf.Sin((float)_clock * 1.6f + i) : 0.1f + 0.1f * Mathf.Sin((float)_clock * 2.3f + i);
            int target = Now.Aim[i];
            float? aim = target >= 0 && target < Now.Count && Now.Alive[target] ? Mathf.Atan2(Now.Place[target].X - place.X, Now.Place[target].Z - place.Z) : null;
            UnitType type = Match.World.Types[Now.Type[i]];
            _units.Draw(i, type, Now.Team[i], place, Stand(i, place, heading, level, delta), heading, aim, Now.Moving[i] ? 1 : 0, 0, Now.Figures[i], kind == Mover.Foot ? FootAt : null);
            if (kind == Mover.Foot)
            {
                if (Now.Swims[i] && GD.Randf() < delta * 2) _effects.Bubble(new Vector3(place.X, level, place.Z), 1.6f, 0.2f);
                if (type.Ability.Effect == Effect.Mend && Now.Active[i]) _effects.Weld(place, type.Ability.Radius / 1000f, delta);
            }
            else if (Now.Health[i] < 0.6f) _effects.Burn(_units.PlaceOn(i, UnitModels.SmokeOf(type)), 0.7f - Now.Health[i], delta);
            if (kind == Mover.Tank && Now.Moving[i] && place.Y > level && _zoom < 160 && GD.Randf() < delta * 3) _effects.Whirl(_units.PlaceOn(i, new Vector3(GD.Randf() < 0.5f ? 2 : -2, 0.4f, -4)));
            if (Selected.Contains(i)) Choose(new Vector3(place.X, Math.Max(place.Y, level), place.Z), _up[i], UnitModels.CircleOf(type));
        }
        DrawWrecks(level, delta);
        _units.End();
        _buildings.End();

        double age = _time - _markTime;
        if (age < 0.7) Mark(_mark, (float)(6 - age * 7), new Color(_markColour, (float)(1 - age / 0.7)));
        if (_formation is { } lineStart && _formationEnd is { } lineEnd)
            for (int n = 0; n < Math.Min(Selected.Count, 40); n++)
                Mark(lineStart.Lerp(lineEnd, Selected.Count == 1 ? 0.5f : n / (Selected.Count - 1f)), 3, new Color("8ff0a8"));
        ShowSalvage(level);
        _ringDraw.Multimesh.VisibleInstanceCount = Math.Max(1, _rings); // always one, or the first ring would hold up a frame

        for (int v = 0; v < _vents.Length; v++)
        {
            // All are drawn once behind the loading screen, so that finding one does not hold up a frame.
            bool shown = _vents[v].Visible = Fog == null || _clock == 0 || Fog.FoundAt(VentPlace(v)) > 0.6f;
            if (!shown) continue;
            _vents[v].Show(Now.Owner[v], Now.Capture[v], Now.Contested[v], level, _clock);
            _effects.Smoulder(VentPlace(v) + Vector3.Up * Math.Max(3.4f, level - VentPlace(v).Y + 0.5f), delta);
        }
        DrawShots(tick, delta);
        _effects.Draw(delta);

        // The ring of a selected unit is flat, so it goes up to where no bump of the ground hides a part of it.
        void Choose(Vector3 place, Vector3 up, float radius)
        {
            float bump = 0;
            for (int n = 0; n < 8; n++)
            {
                float x = radius * Mathf.Sin(n * Mathf.Tau / 8), z = radius * Mathf.Cos(n * Mathf.Tau / 8);
                bump = Math.Max(bump, _terrain.Land.HeightAt(place.X + x, place.Z + z) - (place.Y - (up.X * x + up.Z * z) / up.Y));
            }
            Ring(place + Vector3.Up * (0.35f + Math.Min(bump, 1.2f)), up, radius, 0.22f, new Color(0.62f, 1f, 0.60f));
        }

        void Mark(Vector3 place, float radius, Color colour) => Ring(place + Vector3.Up * 0.6f, Vector3.Up, radius, 0.45f, colour);
    }

    /// <summary>The height at which a soldier stands, or swims.</summary>
    private float FootAt(float x, float z) => Math.Max(_terrain.Land.HeightAt(x, z), WaterLevel - 1.9f);

    /// <summary>Shots that take their time: missiles and rockets with their smoke. Quick ones are streaks: see Effects.Shot.</summary>
    private void DrawShots(float tick, float delta)
    {
        _missiles.Begin();
        foreach (ShotView shot in Now.Shots)
        {
            Weapon gun = Match.World.Types.Weapons[shot.Gun];
            if (!MissileModels.Shows(gun.Flight) || tick < shot.Start) continue;
            float all = Math.Max(1, shot.Land - shot.Start), part = Math.Clamp((tick - shot.Start) / all, 0, 1);
            Vector3 here = MissileModels.On(gun, shot.From, shot.To, part), next = MissileModels.On(gun, shot.From, shot.To, part + 0.02f);
            _missiles.Draw(gun, here, next - here, shot.Team);
            _effects.Trail(gun.Flight, here, (next - here).Normalized(), delta);
        }
        _missiles.End();
    }

    private void Ring(Vector3 place, Vector3 up, float radius, float line, Color colour)
    {
        // The picture is 1 m larger than the ring on each side, so that a line of any width fits.
        Vector3 across = up.Cross(Vector3.Back).Normalized();
        _ringDraw.Multimesh.SetInstanceTransform(_rings, new Transform3D(new Basis(across * (radius + 1), up, across.Cross(up) * (radius + 1)), place));
        _ringDraw.Multimesh.SetInstanceColor(_rings, colour.SrgbToLinear());
        _ringDraw.Multimesh.SetInstanceCustomData(_rings++, new Color(radius, line, 0, 0));
    }
}
