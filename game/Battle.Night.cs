using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who carries a light at night: buildings with power, headlights, ships, aircraft, lighthouses, houses. NightView paints them.
public partial class Battle
{
    private NightView? _night;
    private BuildingLamps? _lamps;
    /// <summary>The dark, or null in a match by day.</summary>
    public NightView? Night => _night;
    private readonly int[] _blinked = new int[Snapshot.Capacity]; // the last flash of the lamps at the wings, so that each comes once
    /// <summary>For the self-test: how strong sun or moon is.</summary>
    internal float SunNow => _terrain.SunNow;
    internal Color SkyNow => _terrain.SkyNow;
    private (Vector3 Place, float Reach, bool Beacon, int House)[] _homes = []; // houses of the land, and lighthouses that belong to nobody

    private static readonly Color Warm = new(1f, 0.60f, 0.27f), White = new(1f, 0.90f, 0.72f), Cool = new(0.72f, 0.86f, 1f), Steam = new(1f, 0.42f, 0.14f), Molten = new(1.6f, 0.62f, 0.16f);

    /// <summary>For the speed test: night, whatever the match has, and day again.</summary>
    internal void ForceNight(bool on)
    {
        if (on) { SetUpNight(new NightView(_terrain, new DayClock(DayChoice.Night))); return; }
        _night?.Free();
        _night = null;
        _lamps?.Free();
        _lamps = null;
        _terrain.SetHour(0);
        _terrain.OwnLight = false;
        _weather.Night = Colors.White;
    }

    private void SetUpNight(NightView? night)
    {
        _night = night;
        if (_night == null) return;
        AddChild(_night);
        if (_lamps == null) AddChild(_lamps = new BuildingLamps(_terrain.Land));
        _homes = [.. _terrain.Land.Things.Where(t => Scenery.HasWindows(t.Name)).Select(t => (new Vector3(t.X, _terrain.Land.HeightAt(t.X, t.Z), t.Z), t.Name == "lighthouse" ? 1 : 9 + 5 * t.Size, t.Name == "lighthouse", Map.HouseAt(Map.CellAt((int)(t.X * 1000), (int)(t.Z * 1000)))))];
        SetUpTorches();
        Array.Fill(_blinked, -1);
    }

    /// <summary>Lights every lamp in view. Call it after everything is drawn.</summary>
    private void DrawNight(float level)
    {
        if (_night is not { } night) return;
        _lamps!.Begin();
        if (night.Dark > 0.12f)
        {
            float now = (float)_clock;
            for (int i = 0; i < Now.Count; i++)
            {
                if (!Now.Alive[i] || Now.Remembered[i] || Now.Within[i] >= 0 || Now.IsInside(i) || !night.Turn(i * 0.618034f % 1)) continue;
                Vector3 place = PlaceOf(i);
                UnitType type = Match.World.Types[Now.Type[i]];
                if (Now.Kind[i] == Mover.Fixed) { if (Now.Lamps[i]) LightBuilding(night, i, type, place, level, now); }
                else if (IsGiant(type)) LightGiant(night, i, type, place, level);
                else if (night.Shows(place, 40)) LightUnit(night, i, type, place, now);
            }
            night.TurnsEnd();
            LightIsle(night, level);
            LightTorches(night, now);
            foreach ((Vector3 place, float reach, bool beacon, int house) in _homes)
            {
                if (house >= 0 && house < _houseFell.Length && _houseFell[house] || !beacon && (_life?.IsDarkAt(place) == true || Sleeps(place) || _blackouts.Count > 0 && IsOut(place))) continue;
                if (!night.Shows(place, beacon ? 130 : reach) || Fog != null && !Fog.Bares(place)) continue;
                if (beacon) { night.TurnsEnd(); Turn(night, place + Vector3.Up * 19, now * 0.55f + place.X, 120, level); }
                else if (night.TurnHouse(place)) night.Glow(place, reach, _terrain.Palette.Lamp * 0.50f);
            }
            night.TurnsEnd();
            foreach (TentModel tent in _tents.Values) night.Glow(tent.Position + tent.Basis.Z * 7, 20, Warm * (0.9f * tent.Bright));
            if (_tower is { Visible: true, Bright: > 0 } tower) Turn(night, tower.Lamp, now * 0.55f, 120, level);
            foreach (LampModel lamp in _lampPosts.Values)
                if (lamp.Bright > 0 && night.Shows(lamp.Position, 90)) { night.Glow(lamp.Position, 62, lamp.Colour * (0.75f * lamp.Bright)); night.Glow(lamp.Position, 18, lamp.Colour * (0.9f * lamp.Bright)); }
            for (int n = 0; n < Places.Length; n++)
            {
                if (!Now.Places[n].Found) continue;
                Vector3 place = GroundOf(Places[n].Cell);
                if (Places[n].Kind == LandmarkKind.Lighthouse) Turn(night, place + Vector3.Up * 20, now * 0.55f + n, World.BeaconReach / 1000f, level);
                night.Glow(place, 24, Warm * 0.5f);
            }
            // The harbour lies in the colour of its holder. Everybody knows where it is, so no fog hides it.
            foreach (HarbourMark mark in _harbours)
                if (mark.Shines is { } colour && night.Shows(mark.Position, 60)) { night.Glow(mark.Position, 55, colour * 0.42f); night.Glow(mark.Position, 18, colour * 0.5f); }
            for (int v = 0; v < _vents.Length; v++) if (Fog == null || Fog.Bares(VentPlace(v))) night.Glow(VentPlace(v), 15, Steam * 0.55f);
            foreach ((_, Vector3 place, double born, float burns, float radius, _) in _flares)
                if (_clock - born is var age && age > FlareRises && age < burns) night.Glow(place, radius * 1.7f, new Color(1f, 0.90f, 0.70f) * (1.1f * Math.Min(1, (burns - (float)age) / 1.5f)));
            foreach ((UnitType type, Vector3 place, double born) in _ruins) night.Glow(place, 14 + type.Wide * 2, Steam * (0.8f * (1 - (float)(_clock - born) / 18) * (0.85f + 0.15f * Mathf.Sin(now * 13 + place.X))));
            LightHome(night);
            _effects.Shine(night);
            _plumes.Shine(night);
            LightEmbers(night);
            ShineSlag(night);
        }
        night.End();
        _lamps.End();
    }

    private void LightBuilding(NightView night, int i, UnitType type, Vector3 place, float level, float now)
    {
        if (_buildings.IsRising(i) || Now.Asleep[i]) return;
        float reach = type.Reach / 1000f;
        if (type.Id == "lighthouse") Turn(night, place + Vector3.Up * 18, now * 0.55f + place.X, 90, level);
        if (type.Id == "pharos") { Turn(night, place + Vector3.Up * 17, now * 0.55f, World.TowerReach / 1000f, level); night.Glow(place, 24, Warm * 0.5f); return; }
        // A little light over the whole yard, and pools below its windows, lamps and fires.
        (Transform3D where, _) = _buildings.LastOf(i);
        bool lit = BuildingLamps.Of(type.Model).Length > 0;
        (Color mix, float much) = BuildingLamps.MixOf(type.Model);
        night.Glow(place, reach * 1.5f + 10, !lit ? Warm * 0.40f : BuildingModels.IsBrick(type) ? mix.Lerp(Steam, 0.45f) * (0.40f + 0.65f * much) : mix.Lerp(Warm, 0.2f) * (0.30f + 0.42f * much));
        if (lit && night.Shows(place, reach + 14)) _lamps!.Light(night, type.Model, where, Now.Works[i], now, (int)((_zoom > 330 ? 4 : _zoom > 150 ? 7 : 12) * Math.Clamp(Now.Health[i] * 1.5f, 0.2f, 1)), _zoom < 180);
        if (night.Shows(place, reach + 14)) LightTurning(night, i, type, now, _zoom > 260 ? 2 : 6);
        if (type.Role is not (Role.Command or Role.Turret or Role.AntiAir or Role.Defence or Role.Tech or Role.Airfield)) return;
        if (type.Role == Role.Airfield) LightPads(night, i, type, (float)GetProcessDeltaTime());
        if (type.Model == "crystal-spire") { night.Glow(place, 26, new Color(1, 0.42f, 0.16f) * (0.55f + 0.22f * Mathf.Sin(now * 1.1f + i))); return; } // it is a lamp itself, and breathes
        // Its searchlight follows what it aims at, and looks around when there is nothing.
        int target = Now.Aim[i];
        bool aims = target >= 0 && target < Now.Count && Now.Alive[target];
        (Vector3 At, float Way)? own = type.Role is Role.Turret or Role.AntiAir or Role.Defence ? _buildings.LightOn(i, type) : null;
        for (int n = 0; n < (type.Role == Role.Command && !aims ? 2 : 1); n++)
        {
            float heading = aims ? Mathf.Atan2(Now.Place[target].X - place.X, Now.Place[target].Z - place.Z) : own is { } mounted ? mounted.Way + 0.12f * Mathf.Sin(now * 0.4f + i) : i * 2.4f + n * Mathf.Pi + 1.1f * Mathf.Sin(now * 0.33f + i * 1.7f + n), far = aims ? Math.Min(90, place.DistanceTo(Now.Place[target]) + 14) : 46 + 6 * Mathf.Sin(now * 0.21f + i);
            var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
            Vector3 foot = place + way * reach * 0.6f, lamp = foot, end = foot + way * far * 0.75f;
            bool shines = own != null;
            if (own is { } carried) lamp = carried.At;
            else if (_buildings.LampFor(i, type, n) is { } real)
            {
                // A beam begins at a lamp that one sees, and the great one of a mast shines where it looks.
                (lamp, shines) = (real.At, true);
                if (real.Way is { } looks && !aims) (heading, way, foot) = (looks, new Vector3(Mathf.Sin(looks), 0, Mathf.Cos(looks)), place + new Vector3(Mathf.Sin(looks), 0, Mathf.Cos(looks)) * reach * 0.6f);
                end = foot + way * far * 0.75f;
            }
            night.Cone(foot, heading, far, far * 0.42f, White * 1.0f);
            if (aims && Now.Kind[target] == Mover.Air) end = Now.Place[target];
            else end.Y = Math.Max(_terrain.Land.HeightAt(end.X, end.Z), level);
            if (shines) night.Beam(lamp, end, 0.5f, far * 0.13f, White * 0.17f);
        }
    }

    /// <summary>The two arms of a lighthouse.</summary>
    private static void Turn(NightView night, Vector3 lamp, float heading, float far, float level, bool sails = false)
    {
        for (int n = 0; n < 2; n++)
        {
            float at = heading + n * Mathf.Pi;
            var way = new Vector3(Mathf.Sin(at), 0, Mathf.Cos(at));
            night.Cone(lamp + way * 4, at, far, far * 0.30f, sails ? Cool * 0.34f : White * 0.80f); // on the sea warm light would be brown
            Vector3 end = lamp + way * far * 0.8f + Vector3.Down * (lamp.Y - level) * 0.35f;
            if (sails) night.BeamAmong(lamp, end, 0.6f, far * 0.055f, Cool * 0.34f); else night.Beam(lamp, end, 0.7f, far * 0.10f, White * 0.42f);
        }
    }

    private void LightUnit(NightView night, int i, UnitType type, Vector3 place, float now)
    {
        // Who hides shows no lamp.
        if (type.Stealth > 0 || type.Dives > 0 || type.Still > 0 && Now.Lies[i] || type.Role == Role.Spy || Now.Jammed[i]) return;
        // A small pool of light in the colour of its side, before which the hull stands out.
        if (Now.Kind[i] is Mover.Land or Mover.Hover or Mover.Ship) night.Glow(place, UnitModels.LengthOf(type) * 0.75f + 2.5f, Sides.LightOf(Now.Player[i]) * 0.30f);
        float half = type.Reach / 1000f, heading = Now.Heading[i];
        var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        switch (Now.Kind[i])
        {
            case Mover.Foot:
                LightSoldier(night, i, type, place, way, heading, now);
                break;
            case Mover.Ship:
                night.Glow(place, half * 1.25f + 5, Warm * 0.42f);
                if (night.HasRoom) LightShip(night, type, place, way, half);
                if (night.HasRoom) LightLamps(night, i, type, now);
                if (type.Model == "lamplighter") Turn(night, place + Vector3.Up * 9, now * 0.55f + i, 70, _terrain.Land.HeightAt(place.X, place.Z) > WaterLevel ? place.Y : WaterLevel, true); // it is a lighthouse that sails
                night.Cone(place + way * half * 0.8f, heading + 0.25f * Mathf.Sin(now * 0.5f + i), 34, 17, Cool * 0.75f);
                break;
            case Mover.Air:
                if (Now.Landed[i]) break;
                bool jet = type.Jet;
                if (!(night.HasRoom && LightLamps(night, i, type, now)) && !jet) night.Cone(place + way * 2, heading + 0.3f * Mathf.Sin(now * 0.7f + i), 20, 13, Cool * 0.62f);
                // The lamps at the wings blink, red on the left and green on the right. Most models have their own, which lean with them (Dressing.Places.cs).
                float beat = now * 0.9f + i * 0.37f;
                if (_zoom < 260 && !(Dressing.Shows && Dressing.HasLamps(type.Model)) && (int)beat != _blinked[i]) { _blinked[i] = (int)beat;  var side = new Vector3(way.Z, 0, -way.X) * half * 0.7f; _effects.Blink(place + side + Vector3.Up, new Color(1.6f, 0.12f, 0.08f)); _effects.Blink(place - side + Vector3.Up, new Color(0.10f, 1.4f, 0.35f)); }
                break;
            default:
                if (night.HasRoom && LightLamps(night, i, type, now)) break;
                // Dimmed while it stands.
                float bright = Now.Moving[i] ? 1 : 0.5f;
                night.Cone(place + way * half * 0.75f, heading, Now.Moving[i] ? 27 : 19, 14, White * (1.05f * bright));
                night.Glow(place - way * half, 5, new Color(1f, 0.14f, 0.06f) * 0.35f);
                break;
        }
    }
}
