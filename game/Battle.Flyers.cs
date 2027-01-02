using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the aircraft of the big arsenal show: a vehicle on a hook, ice and crates on the ground, the light of the great mirror,
// how each kind falls. Nothing here makes news: whoever is lifted, blinded or fooled sees it at the place itself, with a word
// that says what to do (UnitBars.Flyers.cs).
public partial class Battle
{
    private readonly double[] _flashAt = new double[Snapshot.Capacity];
    private readonly int[] _links = new int[Snapshot.Capacity];

    /// <summary>What an aircraft shows besides itself. Call it for each in sight, in every frame.</summary>
    private void DrawFlyer(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        var ahead = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        if (Now.Slung[i] is >= 0 and var load && Now.Alive[load]) DrawHook(i, load, place, delta);
        float under = Math.Max(HeightAt(place.X, place.Z), level);
        DrawWind(i, type, place, heading, under, level, delta);
        if (type.Photo > 0 && Now.Moving[i] && _clock >= _flashAt[i])
        {
            _flashAt[i] = _clock + 0.55;
            if (Now.Team[i] == Side) _effects.Photo(new Vector3(place.X, under + 1, place.Z), type.Photo / 1000f);
        }
        if (type.Aura != null && type.Aura.Look == ConditionLook.Light) DrawSunlight(i, type, place, level, delta);
        if (_zoom < 190 && Random.Shared.NextSingle() < delta * 6 && _units.ArcOf(i, type, Random.Shared.Next(8)) is var (from, to)) _effects.Arc(from, to);
        // The smallest of all: from the usual height a light in its breast says where it is, and a short thread behind it where it goes.
        if (type.Id == "fledgling" && _zoom > 100) _effects.Firefly(place, ahead, Mathf.SmoothStep(100, 190, _zoom), delta);
        if (type.Dodges > 0 && Now.Moving[i]) _effects.FastTrail(place - ahead * type.Reach / 1000f, ahead, delta);
        if (type.Chain && _links[i] > Now.Figures[i] && _before.Alive[i]) _effects.Explode(place - ahead * 8 + Vector3.Down, 0.45f);
        _links[i] = Now.Figures[i];
        if (!Selected.Contains(i)) return;
        if (type.Brood >= 0) Dots(place, level, type.BroodReach / 1000f, new Color(0.35f, 0.8f, 1f, 0.7f));
        if (type.Serves > 0) Dots(place, level, type.Serves / 1000f, new Color(0.45f, 1f, 0.6f, 0.7f));
        if (type.Aura != null) Dots(place, level, type.AuraReach / 1000f, new Color(1f, 0.85f, 0.35f, 0.7f));
    }

    /// <summary>The cable grows down to somebody, and then he hangs on it.</summary>
    private void DrawHook(int i, int load, Vector3 place, float delta)
    {
        float part = Now.Hook[i];
        if (part <= 0) return;
        UnitType type = Match.World.Types[Now.Type[load]];
        Vector3 top = place + Vector3.Down * 1.2f, eye = PlaceOf(load) + Vector3.Up * UnitModels.HeightOf(type) * 0.8f;
        _domes.Cable(top, top.Lerp(eye, part));
        if (part >= 1) return;
        float size = Math.Clamp(type.Reach / 1000f, 1.8f, 6) + 1;
        Color colour = Now.Team[load] == Side && Now.Team[i] != Side ? new Color(1f, 0.35f, 0.22f, 0.95f) : new Color(1f, 0.82f, 0.35f, 0.9f);
        Vector3 at = PlaceOf(load) + Vector3.Up * 0.5f;
        for (int n = 0; n < 10; n++)
            if (n < part * 10) Ring(at + new Vector3(Mathf.Sin(n * Mathf.Tau / 10), 0, Mathf.Cos(n * Mathf.Tau / 10)) * size, Vector3.Up, 0.5f, 0.7f, colour);
        _effects.Downwash(at, size, false);
    }

    /// <summary>A soft beam from the mirror to the ground, and a round of light that wanders there.</summary>
    private void DrawSunlight(int i, UnitType type, Vector3 place, float level, float delta)
    {
        if (_zoom > 260 || Random.Shared.NextSingle() > delta * 14) return;
        float round = (float)_clock * 0.5f + Random.Shared.NextSingle() * Mathf.Tau, far = type.AuraReach / 1000f * Mathf.Sqrt(Random.Shared.NextSingle()) * 0.9f;
        var at = new Vector3(place.X + far * Mathf.Sin(round), 0, place.Z + far * Mathf.Cos(round));
        at.Y = Math.Max(HeightAt(at.X, at.Z), level) + 0.6f;
        _effects.Sunbeam(place + Vector3.Down, at);
    }

    /// <summary>Ice that a bomb left, and crates of ammunition.</summary>
    private void DrawFields(float level, float delta)
    {
        foreach (FieldView field in Now.Grounds)
        {
            Vector3 place = field.Place with { Y = Math.Max(field.Place.Y, level) };
            float strong = Math.Min(1, Math.Min((Now.Tick - field.Since + 4) / 12f, field.Left / 40f));
            if (field.Helps)
            {
                _domes.Crate(place, (float)_clock * 0.4f);
                if (!field.Ours || PointsAt(place, field.Radius)) Dots(place, level, field.Radius, field.Ours ? new Color(1f, 0.82f, 0.35f, 0.85f * strong) : new Color(1f, 0.42f, 0.25f, 0.8f * strong));
                _effects.Supplies(place, field.Radius, delta);
                continue;
            }
            // A plate of ice with a pale edge: who drives into it knows why he slows down.
            for (int n = 0; n < 19; n++)
            {
                float far = n == 0 ? 0 : n < 7 ? 0.45f : 0.82f, turn = n * 2.4f + field.Since, size = field.Radius * (0.30f + 0.06f * Mathf.Sin(n * 5.3f + field.Since)) * strong;
                float x = place.X + field.Radius * far * Mathf.Sin(turn), z = place.Z + field.Radius * far * Mathf.Cos(turn);
                Ring(new Vector3(x, Math.Max(HeightAt(x, z), level) + 0.16f, z), Vector3.Up, Math.Max(0.1f, size * 0.5f), size, IcePlate with { A = 0.5f * strong });
            }
            Dots(place, level, field.Radius, field.Ours ? new Color(0.75f, 0.95f, 1f, 0.8f * strong) : new Color(1f, 0.45f, 0.3f, 0.85f * strong));
            _effects.ColdGround(place, field.Radius, delta);
        }
    }

    /// <summary>Whether a building of the player stands within so many metres of a place.</summary>
    public bool HasBuildingAt(Vector3 place, float radius)
    {
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && Now.Player[i] == Player && new Vector2(Now.Place[i].X - place.X, Now.Place[i].Z - place.Z).LengthSquared() < radius * radius) return true;
        return false;
    }

    /// <summary>How a lost aircraft turns while it falls: rotors spin it around, large ones go down slowly with the nose first, the rest rolls over.</summary>
    private static Basis Tumble(UnitType type, float heading, float age)
    {
        if (World.FallsHard(type)) return new Basis(Vector3.Up, heading + age * 0.25f) * new Basis(Vector3.Right, Math.Min(0.5f, age * 0.28f)) * new Basis(Vector3.Back, 0.35f * Mathf.Sin(age * 1.3f));
        if (!type.Jet && type.Role == Role.Flyer) return new Basis(Vector3.Up, heading + age * age * 3.2f) * new Basis(Vector3.Right, 0.3f) * new Basis(Vector3.Back, 0.3f * Mathf.Sin(age * 5));
        return new Basis(Vector3.Up, heading) * new Basis(Vector3.Right, Math.Min(0.9f, age * 0.6f)) * new Basis(Vector3.Back, age * 2.2f);
    }

    private void ReactToFlyers(Event happened)
    {
        int unit = happened.Unit;
        Vector3 place = (Now.Alive[unit] ? Now : _before).Place[unit];
        switch (happened.Kind)
        {
            case EventKind.Lifting: _sounds.PlayAt("hook", place); return;
            case EventKind.Lifted:
                _sounds.PlayAt("lift", place);
                _effects.Stamp(place, false);
                return;
            case EventKind.Dropped:
                _effects.Stamp(place, false);
                if (!WithoutTricks) _effects.SetsDown(place with { Y = Math.Max(HeightAt(place.X, place.Z), WaterLevel) + 0.3f }, 3.5f);
                _sounds.PlayAt("drop", place);
                if (Now.Player[unit] == Player && Now.Alive[unit] && !Watching && happened.Other >= 0 && _before.Team[happened.Other] != Side) Floats.Add((place, T("Free again"), _clock));
                return;
        }
    }
}
