using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the warriors of the big arsenal show on the battlefield. Nothing here makes news: whoever is taken over, fooled or
// blinded sees it at the place itself, with a word that says what to do (UnitBars.Warriors.cs).
public partial class Battle
{
    private static readonly Color Spell = new("ff8fc4"), IcePlate = new(0.80f, 0.94f, 1f, 0.9f), Shaken = new("ffb35c");
    private readonly List<(Vector3 Place, float Size, double Born)> _plates = []; // ice where somebody walked over the sea
    private readonly Vector3[] _lastPlate = new Vector3[Snapshot.Capacity];
    private readonly double[] _beatAt = new double[Snapshot.Capacity];
    private const float PlateLasts = 7;

    /// <summary>What a soldier does besides walking and shooting. Call it for each in sight, in every frame.</summary>
    private void DrawWarrior(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        bool chosen = Selected.Contains(i);
        if (type.Model == "wind-rider") DrawBikeDust(i, type, level, delta); // no text
        if (Now.Crosses[i] == Crossing.Leap)
        {
            foreach (Vector3 back in _units.BacksOf(i, type, Now.Figures[i])) _effects.Pack(back, delta);
            Ring(new Vector3(Now.Landing[i].X, Math.Max(Now.Landing[i].Y, level) + 0.5f, Now.Landing[i].Z), Vector3.Up, 2.6f, 0.25f, (IsEnemy(i) ? Shaken : new Color(0.55f, 0.95f, 1f)) with { A = 0.75f });
        }
        if (Now.OnIce[i])
        {
            if (_lastPlate[i].DistanceTo(place) > 2.1f && _plates.Count < 600)
            {
                _lastPlate[i] = place;
                _plates.Add((place, 1.5f + 0.5f * Random.Shared.NextSingle(), _clock));
                if (Random.Shared.NextSingle() < 0.3f) _sounds.PlayAt("ice_step", place);
            }
            _effects.IceStep(place, delta);
        }
        if (Now.CopyLeft[i] > 0) DrawCopy(i, type, place, level, delta);
        if (type.Cheer != null && _clock >= _beatAt[i])
        {
            _beatAt[i] = _clock + 1;
            if (_zoom < 220) _effects.Beat(place + Vector3.Up * 0.8f, type.CheerReach / 1000f * 0.6f);
            _sounds.PlayAt("drums", place, again: true);
        }
        // His own player sees that he is hidden: a quiet ring, like that of a submarine.
        if (Now.Lies[i] && Now.Team[i] == Side) Dots(place, level, 2.6f + type.Reach / 1000f, new Color(0.45f, 1f, 0.8f, 0.6f));
        if (!chosen) return;
        foreach (float radius in HelpsWithin(type)) Dots(place, level, radius, new Color(0.35f, 0.8f, 1f, 0.7f));
    }

    /// <summary>How far a unit works on others besides shooting, in m.</summary>
    public static IEnumerable<float> HelpsWithin(UnitType type)
    {
        if (type.Charms > 0) yield return type.Charms / 1000f;
        if (type.Cheer != null) yield return type.CheerReach / 1000f;
        if (type.Screen > 0) yield return type.Screen / 1000f;
        if (type.Tends > 0) yield return type.Tends / 1000f;
        if (type.Joins > 0) yield return type.Joins / 1000f;
        if (type.Ability.Effect is Effect.Decoys or Effect.Storm) yield return type.Ability.Radius / 1000f;
    }

    /// <summary>An own copy glitters. For the enemy it looks like any other unit: Snapshot does not even know.</summary>
    private void DrawCopy(int i, UnitType type, Vector3 place, float level, float delta)
    {
        float size = Math.Clamp(type.Reach / 1000f, 1.2f, 9);
        _effects.Glitter(place + Vector3.Up * 1.2f, size, delta);
        if (Points(i)) Ring(new Vector3(place.X, Math.Max(place.Y, level) + 0.4f, place.Z), Vector3.Up, size + 0.6f, 0.2f, new Color(0.45f, 0.95f, 1f, 0.35f + 0.25f * Mathf.Sin((float)_clock * 7 + i)));
    }

    /// <summary>Who digs is a furrow that runs over the ground. In the last seconds the earth shakes where he comes up.</summary>
    private void DrawDigger(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        bool near = Now.DownIn[i] <= World.Shakes;
        place.Y = HeightAt(place.X, place.Z);
        _effects.Furrow(place, near && Now.DownIn[i] < 20, delta);
        _terrain.Trails.Stain(place, 1.6f, false, 150);
        if (Selected.Contains(i)) Ring(place + Vector3.Up * 0.5f, Vector3.Up, 3, ChosenLine, new Color(0.55f, 1f, 0.45f, 1f));
        else if (Now.Team[i] == Side) Ring(place + Vector3.Up * 0.5f, Vector3.Up, 2.2f, 0.2f, new Color(0.45f, 1f, 0.8f, 0.6f));
        if (!near && Now.Team[i] != Side) return;
        Vector3 up = Now.Landing[i];
        if (near) _effects.Furrow(up, true, delta);
        Ring(up + Vector3.Up * 0.5f, Vector3.Up, 3 + (near ? 1.2f * Mathf.Sin((float)_clock * 9) : 0), 0.35f, IsEnemy(i) ? new Color(1f, 0.35f, 0.22f, 0.95f) : new Color(0.62f, 1f, 0.58f, 0.7f));
    }

    /// <summary>The plates of ice that somebody left on the sea melt again.</summary>
    private void DrawIce(float level)
    {
        _plates.RemoveAll(p => _clock - p.Born > PlateLasts);
        foreach ((Vector3 place, float size, double born) in _plates)
        {
            float age = (float)(_clock - born) / PlateLasts, wide = size * Mathf.SmoothStep(0, 0.06f, age) * (1 - 0.5f * age);
            Ring(new Vector3(place.X, level + 0.12f, place.Z), Vector3.Up, Math.Max(0.1f, wide * 0.5f), wide, IcePlate with { A = 0.36f * (1 - age * age) });
        }
    }

    /// <summary>The eyes that hold a crew: beads of light that run from the one who leads to the one who is led, seen by both sides.</summary>
    private void DrawCharm(CharmView charm, float delta)
    {
        UnitType type = Match.World.Types[Now.Type[charm.Unit]];
        Vector3 to = PlaceOf(charm.Unit) + Vector3.Up * 2;
        float size = Math.Clamp(type.Reach / 1000f, 1.8f, 9) + 0.8f, turn = (float)_clock * (charm.Done ? 1.2f : 3);
        for (int n = 0; n < 7; n++)
            if (charm.Done || n < charm.Part * 7) Ring(new Vector3(to.X + size * Mathf.Sin(turn + n * Mathf.Tau / 7), Math.Max(to.Y - 1.4f, WaterLevel + 0.4f), to.Z + size * Mathf.Cos(turn + n * Mathf.Tau / 7)), Vector3.Up, 0.45f, 0.7f, Spell);
        if (charm.By < 0) return;
        Vector3 from = PlaceOf(charm.By) + Vector3.Up * 3.6f;
        int count = Math.Clamp((int)(from.DistanceTo(to) / 3), 4, 26);
        for (int n = 0; n < count; n++)
        {
            float part = (n + (float)(_clock * (charm.Done ? 1.2 : 2.4) % 1)) / count;
            if (!charm.Done && part > charm.Part) break;
            Ring(from.Lerp(to, part) + Vector3.Up * 2 * Mathf.Sin(part * Mathf.Pi), Vector3.Up, 0.22f + 0.16f * Mathf.Sin(part * 20 + (float)_clock * 6), 0.5f, Spell);
        }
        // Whoever has lost a unit has to find the one who holds it.
        if (!charm.Ours) Ring(PlaceOf(charm.By) + Vector3.Up * 0.6f, Vector3.Up, 2.6f + 0.5f * Mathf.Sin((float)_clock * 7), 0.35f, new Color(1f, 0.35f, 0.22f, 0.95f));
    }

    private void DrawStorms(float level, float delta)
    {
        foreach (StormView storm in Now.Storms)
        {
            Vector3 place = storm.Place with { Y = Math.Max(storm.Place.Y, level) };
            float thick = Math.Min(1, Math.Min((Now.Tick - storm.Since + 6) / 20f, storm.Ticks / 30f));
            _effects.Sandstorm(place, storm.Radius, thick, storm.Ours, delta);
            Dots(place, level, storm.Radius, storm.Ours ? new Color(1f, 0.85f, 0.45f, 0.8f) : new Color(1f, 0.45f, 0.25f, 0.85f));
            _sounds.PlayAt("storm", place, again: true);
        }
    }

    /// <summary>Four corners that turn around a marked enemy.</summary>
    private void Target(Vector3 place, float size, float delta)
    {
        place.Y = Math.Max(place.Y, WaterLevel + 0.4f);
        for (int n = 0; n < 4; n++)
        {
            float turn = (float)_clock * 1.5f + n * Mathf.Pi / 2;
            Ring(place + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * size, Vector3.Up, 0.6f, 0.5f, new Color(1f, 0.55f, 0.15f, 0.95f));
        }
        Ring(place, Vector3.Up, size, 0.16f, new Color(1f, 0.55f, 0.15f, 0.6f));
    }

    private void ReactToWarriors(Event happened)
    {
        int unit = happened.Unit;
        Vector3 place = (Now.Alive[unit] ? Now : _before).Place[unit];
        float size = Math.Clamp(Match.World.Types[Now.Type[unit]].Reach / 1000f, 1.4f, 9);
        switch (happened.Kind)
        {
            case EventKind.SetOff or EventKind.Landed:
                bool sets = happened.Kind == EventKind.SetOff;
                if ((Crossing)happened.Other == Crossing.Dig) { _effects.Dig(place, !sets); _sounds.PlayAt(sets ? "dig" : "dig_up", place); }
                else if ((Crossing)happened.Other == Crossing.Leap) { _effects.Stamp(place, sets); if (sets) _sounds.PlayAt("leap", place); }
                return;
            case EventKind.Copied:
                _effects.Shimmer(place + Vector3.Up * 1.5f, size, false);
                _sounds.PlayAt("copy", place);
                return;
            case EventKind.CopyGone:
                _effects.Shimmer(place + Vector3.Up * 1.5f, size, true);
                _sounds.PlayAt("copy_gone", place);
                // Who shot at it learns now that it was nothing.
                if (IsEnemy(unit) && !Watching) Floats.Add((place, T("Only a copy"), _clock));
                return;
            case EventKind.StormRaised: _sounds.PlayAt("storm", place); return;
            case EventKind.Charming: _sounds.PlayAt("charm", place); return;
            case EventKind.Charmed:
                _effects.Enchant(place + Vector3.Up, size, true);
                _sounds.PlayAt("charm", place);
                return;
            case EventKind.Freed:
                _effects.Enchant(place + Vector3.Up, size, false);
                _sounds.PlayAt("charm_off", place);
                if (Now.Player[unit] == Player && !Watching) Floats.Add((place, T("Yours again"), _clock));
                return;
        }
    }
}
