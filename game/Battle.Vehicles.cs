using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the vehicles of the big arsenal show on the battlefield. Nothing here makes news: whoever is pulled, fooled or thrown
// back at sees it at the place itself, with a word that says what to do (UnitBars.Vehicles.cs).
public partial class Battle
{
    private static readonly Color Cold = new(0.45f, 0.95f, 1f), Warned = new(1f, 0.32f, 0.20f), Iron = new(0.62f, 0.58f, 1f), Welded = new(0.55f, 1f, 0.75f);
    private readonly VehicleModels _vehicles;
    private double _mirrorSaid = -10; // when the words over a mirror were last seen
    private readonly double[] _mended = new double[Snapshot.Capacity];

    /// <summary>What a vehicle does besides driving and shooting. Call it for each in sight, in every frame.</summary>
    private void DrawVehicle(int i, UnitType type, Vector3 place, float level, float delta)
    {
        if (Now.Crosses[i] == Crossing.Climb && _zoom < 200 && Random.Shared.NextSingle() < delta * 6) _effects.Whirl(place + Vector3.Up * 0.3f);
        if (type.Stilts && Now.Moving[i] && place.Y < level && _zoom < 200) _effects.Bubble(new Vector3(place.X, level, place.Z), 2.6f, delta);
        if (Now.Afloat[i] && Now.Moving[i] && _zoom < 220) _effects.Bubble(new Vector3(place.X, level, place.Z), 3.4f, delta * 1.5f);
        if (type.Paves && Now.Moving[i] && _zoom < 220) _effects.Freeze(place + Vector3.Up * 1.5f, 1.4f, delta);
        if (_zoom < 190 && Random.Shared.NextSingle() < delta * 5 && _units.ArcOf(i, type, Random.Shared.Next(8)) is var (from, to)) _effects.Arc(from, to);
        if (type.Tends > 0) DrawTending(i, type, place, delta);
        if (Now.Joined[i] > 0) DrawRing(i, type, place, level);
        // His own player sees that nobody knows it: a quiet ring, like that of a submarine.
        if (type.Still > 0 && Now.Lies[i] && Now.Team[i] == Side) Dots(place, level, 2.6f + type.Reach / 1000f, new Color(0.45f, 1f, 0.8f, 0.6f));
        if (!Selected.Contains(i)) return;
        foreach (float radius in HelpsWithin(type)) Dots(place, level, radius, new Color(0.35f, 0.8f, 1f, 0.7f));
    }

    private readonly Dictionary<int, bool> _poses = []; // whether it was a tree in the last picture

    /// <summary>An own tank that looks like a tree now. An enemy one is not in the snapshot at all: only its tree is.</summary>
    private bool DrawPose(int i, UnitType type, Vector3 place, float heading)
    {
        if (!type.Poses) return false;
        bool poses = Now.Lies[i] && Now.Team[i] == Side;
        if (poses != _poses.GetValueOrDefault(Now.Id[i], poses)) _effects.Changes(place, UnitModels.HeightOf(type)); // one sees the picture jump from the one to the other
        _poses[Now.Id[i]] = poses;
        if (!poses) return false;
        _vehicles.Prop(place, heading, Now.Id[i], IsWet(place));
        return true;
    }

    private bool IsWet(Vector3 place) => HeightAt(place.X, place.Z) < Tide.FloodLevel / 1000f;

    /// <summary>A workshop at work: sparks at what it repairs.</summary>
    private void DrawTending(int i, UnitType type, Vector3 place, float delta)
    {
        if (_zoom > 240) return;
        for (int other = 0; other < Now.Count; other++)
        {
            if (!Now.Alive[other] || other == i || Now.Team[other] != Now.Team[i] || Now.Health[other] > 0.995f || Now.Kind[other] is Mover.Fixed or Mover.Foot || Now.Place[other].DistanceTo(place) > type.Tends / 1000f) continue;
            Vector3 there = PlaceOf(other);
            _effects.Weld(there, 2.2f, delta);
            _vehicles.Line(place + Vector3.Up * 5.4f, there + Vector3.Up * 1.6f, 0.05f, Welded with { A = 0.25f + 0.2f * Mathf.Sin((float)_clock * 9 + other) });
            if (_clock < _mended[i]) continue;
            _mended[i] = _clock + 1.6;
            _sounds.PlayAt("weld", there);
        }
    }

    /// <summary>Wagons that have joined their armour: chains of light from one to the next, seen by both sides.</summary>
    private void DrawRing(int i, UnitType type, Vector3 place, float level)
    {
        Color colour = (Now.Team[i] == Side ? Shielded : Foreign) with { A = 0.75f };
        if (Points(i)) Ring(new Vector3(place.X, Math.Max(place.Y, level) + 0.5f, place.Z), Vector3.Up, type.Reach / 1000f, 0.16f, colour with { A = 0.5f });
        for (int other = i + 1; other < Now.Count; other++)
        {
            if (!Now.Alive[other] || Now.Type[other] != Now.Type[i] || Now.Team[other] != Now.Team[i] || Now.Joined[other] == 0) continue;
            Vector3 there = PlaceOf(other);
            if (there.DistanceTo(place) * 1000 > type.Joins + 500) continue;
            for (int n = 0; n < 2; n++) _vehicles.Line(place + Vector3.Up * (1.3f + n * 1.2f), there + Vector3.Up * (1.3f + n * 1.2f), 0.10f, colour);
        }
    }

    /// <summary>Who shot out of an ambush, and whether at the player's side.</summary>
    private readonly List<(int Unit, bool AtUs, double Since)> _ambushes = [];

    private void TellAmbushes()
    {
        foreach ((int unit, bool us, double since) in _ambushes)
        {
            if (!Now.Alive[unit]) continue;
            UnitType type = Match.World.Types[Now.Type[unit]];
            _effects.Leaves(Now.Place[unit] + Vector3.Up * 2, type.Reach / 1000f);
            _sounds.PlayAt("ambush", Now.Place[unit]);
            if (us) Floats.Add((Now.Place[unit] + Vector3.Up * 3, T($"Ambush: it was a {type.Name}"), _clock));
        }
        _ambushes.RemoveAll(a => Now.Alive[a.Unit] || _clock - a.Since > 3);
    }

    private void DrawVehicleViews(float level, float delta)
    {
        if (_ambushes.Count > 0) TellAmbushes();
        foreach (PoseView pose in Now.Poses) _vehicles.Prop(pose.Place, pose.Heading, pose.Look, IsWet(pose.Place));
        foreach ((Vector3 place, float left) in Now.Roads) _vehicles.Road(place with { Y = level }, left, (float)_clock * 1.1f);
        if (Now.Fires.Count == 0) _singed.Clear();
        // Where several lie on each other they burn as one.
        for (int n = 0; n < Now.Fires.Count; n++)
        {
            int others = 1;
            for (int k = 0; k < Now.Fires.Count; k++) if (k != n && Now.Fires[k].Place.DistanceSquaredTo(Now.Fires[n].Place) < 25) others++;
            if (_singed.Add(((int)(Now.Fires[n].Place.X / 3), (int)(Now.Fires[n].Place.Z / 3))) && BedAt(Now.Fires[n].Place.X, Now.Fires[n].Place.Z) > WaterLevel) Scars.Burn(Now.Fires[n].Place, World.EmberReach / 1000f * 1.1f, 40);
            _effects.Embers(Now.Fires[n].Place, World.EmberReach / 1000f, Now.Fires[n].Left, delta / others);
        }
        foreach (ChargeView charge in Now.Charges) DrawCharge(charge, delta);
        foreach (HoldView hold in Now.Holds) DrawHold(hold, level, delta);
    }

    private readonly HashSet<(int, int)> _singed = []; // where the ground under a fire is black already

    /// <summary>A shot that charges: a thin line that gets thicker, all the way that the shot will go.</summary>
    private void DrawCharge(ChargeView charge, float delta)
    {
        Vector3 from = PlaceOf(charge.By) + Vector3.Up * (charge.Pulls ? 4 : 2.1f), at = charge.At >= 0 ? PlaceOf(charge.At) : charge.To;
        // It goes with the one at whom it is aimed between two ticks.
        Vector3 to = charge.To + (charge.At >= 0 ? at - Now.Place[charge.At] : Vector3.Zero) + Vector3.Up * 1.6f;
        Color colour = charge.Ours ? charge.Pulls ? Iron : Cold : Warned;
        bool blinks = charge.Part > 0.6f && Mathf.PosMod((float)_clock * 9, 1) < 0.4f;
        _vehicles.Line(from, to, 0.06f + 0.15f * charge.Part, colour with { A = blinks ? 0.35f : 0.55f + 0.4f * charge.Part });
        _effects.Gather(from + (to - from).Normalized() * 3.5f, charge.Part, colour, delta);
        if (charge.At >= 0) Ring(at with { Y = Math.Max(at.Y, WaterLevel) + 0.6f }, Vector3.Up, Math.Clamp(Match.World.Types[Now.Type[charge.At]].Reach / 1000f, 1.6f, 11) + 3 * (1 - charge.Part), 0.28f, colour with { A = 0.85f });
    }

    /// <summary>A magnet that holds somebody: waves of iron run to it, and a ring stands around the one who pulls.</summary>
    private void DrawHold(HoldView hold, float level, float delta)
    {
        Vector3 to = PlaceOf(hold.Unit) + Vector3.Up * 1.4f;
        float size = Math.Clamp(Match.World.Types[Now.Type[hold.Unit]].Reach / 1000f, 1.8f, 11);
        Ring(to with { Y = Math.Max(to.Y - 1, level + 0.4f) }, Vector3.Up, size + 0.4f * Mathf.Sin((float)_clock * 8), 0.3f, Iron with { A = 0.9f });
        if (hold.By < 0) return;
        Vector3 from = _units.TipOf(hold.By, Match.World.Types[Now.Type[hold.By]]), way = to - from;
        for (int n = 0; n < 3; n++)
        {
            Vector3 aside = new Vector3(way.Z, 0, -way.X).Normalized() * 0.5f * Mathf.Sin((float)_clock * 5 + n * 2.1f) + Vector3.Up * 0.4f * Mathf.Cos((float)_clock * 5 + n * 2.1f);
            _vehicles.Line(from + aside * 0.4f, to + aside, 0.09f, Iron with { A = 0.6f });
        }
        for (int n = 0; n < 5; n++)
        {
            float part = 1 - (n + Mathf.PosMod((float)_clock * 1.6f, 1)) / 5;
            Ring(from.Lerp(to, part), way.Normalized(), 0.5f + 1.1f * part, 0.16f, Iron with { A = 0.85f });
        }
        if (!hold.Ours) Ring(PlaceOf(hold.By) + Vector3.Up * 0.6f, Vector3.Up, 6.2f + 0.5f * Mathf.Sin((float)_clock * 7), 0.4f, Warned with { A = 0.95f });
    }

    /// <summary>The shots that look like nobody else's.</summary>
    private bool LaunchOfVehicles(Weapon gun, Vector3 from, Vector3 to, bool ours)
    {
        Color colour = ours ? new Color("8fd8ff") : new Color("ffb27a");
        if (gun.Pierces)
        {
            Vector3 end = from + (to - from) * (gun.Range / 1000f / Math.Max(1, from.DistanceTo(to)));
            _effects.Rail(from, end, colour);
            if (gun.Range > 100_000) _effects.Rail(from + Vector3.Up * 0.35f, end + Vector3.Up * 0.35f, colour); // the gun of a ship
            return true;
        }
        if (gun.Around) { _effects.FlameRing(new Vector3(from.X, Math.Max(from.Y - 0.6f, WaterLevel + 0.6f), from.Z), gun.Range / 1000f); return true; }
        if (gun.Pulls) { _effects.Beam(from, to, new Color("9c92ff"), 1.4f, 0.5f); _effects.Drags(to, from); return true; }
        if (gun.Embers > 0) { _effects.Sunray(from, to, 0.9f, 0.4f, 0.62f); return true; }
        return false;
    }

    private void ReactToVehicles(Event happened)
    {
        int unit = happened.Unit, other = happened.Other;
        Vector3 place = (Now.Alive[unit] ? Now : _before).Place[unit];
        float size = Math.Clamp(Match.World.Types[Now.Type[unit]].Reach / 1000f, 1.4f, 9);
        switch (happened.Kind)
        {
            case EventKind.Charging: _sounds.PlayAt("charge", place); return;
            case EventKind.Hauled:
                _effects.Magnet(place + Vector3.Up * 1.2f, size);
                _sounds.PlayAt("magnet", place);
                return;
            case EventKind.LetGo:
                _effects.Enchant(place + Vector3.Up, size, false);
                _sounds.PlayAt("magnet_off", place);
                if (Now.Player[unit] == Player && !Watching) Floats.Add((place, T("Free again"), _clock));
                return;
            case EventKind.ThrownBack:
                if (!Now.Alive[other] && !_before.Alive[other]) return;
                Vector3 to = (Now.Alive[other] ? Now : _before).Place[other] + Vector3.Up * 1.8f, from = place + Vector3.Up * 2.6f;
                if (Match.World.Types.Weapons[happened.X].Flight == Flight.Lightning) _effects.Lightning(from, to, 0.75f);
                else _effects.Beam(from, to, new Color("d8f4ff"), 1.3f, SplitBeamLasts);
                _effects.Glint(from, size);
                _sounds.PlayAt("mirror", place);
                // Said over who shot, where his player looks, and not after each shot.
                if (Now.Player[other] != Player || Watching || _clock < _mirrorSaid + 5) return;
                _mirrorSaid = _clock;
                Floats.Add((to, T("Thrown back: use shells"), _clock));
                return;
            case EventKind.Raised:
                if (!Now.Alive[other]) return; // the ship was seen, but not what it laid
                if (!Match.World.Types[Now.Type[other]].IsSnare) _effects.Stamp(Now.Place[other], false);
                if (Match.World.Types[Now.Type[other]].IsSnare) _effects.Splash(Now.Place[other] with { Y = WaterLevel }, 2.2f);
                else if (!WithoutTricks) _effects.PutTogether(Now.Place[other]);
                _sounds.PlayAt("raise", Now.Place[other]);
                return;
            case EventKind.FromAmbush:
                // A moment ago it was only a tree. What it is, the player learns when it shows itself.
                _ambushes.Add((unit, other >= 0 && !IsEnemy(other) && !Watching, _clock));
                return;
        }
    }
}
