using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a special ability looks and sounds like, from its first moment to its last, for everybody who sees the unit. The player's own
// key and a crew that decides by itself show the same. What has a picture of its own elsewhere (copies, a storm, a flare, a crate, the
// might of a giant) is not here. docs/abilities.md has a picture of each.
public partial class Battle
{
    private enum Trick : byte { None, Surge, Ram, Quick, Salvo, Over, Jam, Sweep, Jink, Burner, Steam, Head, Bay, Lock, Dig, Silent, Wipe, Magazine, Lunge, Mend, Sit }

    private static Trick TrickOf(Ability ability) => ability.Id switch
    {
        "surge-boost" => Trick.Surge, "ram-speed" => Trick.Ram, "quick-load" => Trick.Quick, "rapid-salvo" => Trick.Salvo, "overcharge" => Trick.Over, "full-power" => Trick.Jam,
        "sweep" or "sonar-ping" => Trick.Sweep, "jink" => Trick.Jink, "afterburner" => Trick.Burner, "full-steam" => Trick.Steam, "head-on" => Trick.Head, "wide-drop" => Trick.Bay,
        "lock-down" => Trick.Lock, "dig-in" => Trick.Dig, "silent-running" => Trick.Silent, "cover-tracks" => Trick.Wipe, "second-magazine" => Trick.Magazine, "set-down" => Trick.Sit, "lunge" => Trick.Lunge, "field-workshop" => Trick.Mend,
        _ => Trick.None,
    };

    private static string SoundOf(Trick trick) => trick switch
    {
        Trick.Lunge => "leap", Trick.Sit => "ability_lock", Trick.None or Trick.Mend => "", _ => "ability_" + trick.ToString().ToLowerInvariant(),
    };

    /// <summary>For pictures of before and now.</summary>
    internal static bool WithoutTricks;
    private Trick[]? _tricks;
    private struct Working { public int Id; public bool On; public double Since, Beat; public float Feet; public int Spades; }
    private readonly Working[] _working = new Working[Snapshot.Capacity];
    private static readonly Color Strut = new(0.30f, 0.31f, 0.32f, 1), Hazard = new(1.0f, 0.68f, 0.10f, 1), SandOne = new(0.80f, 0.69f, 0.46f, 1), SandTwo = new(0.66f, 0.56f, 0.36f, 1);
    private const float AbilitiesEnd = 300; // m: from further away nobody could tell one from the other

    /// <summary>Call it for each in sight, in every frame, after it is drawn.</summary>
    private void DrawAbility(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        if (WithoutTricks) return;
        _tricks ??= [.. Match.World.Types.All.Select(t => t.IsGiant || t.IsBuilding ? Trick.None : TrickOf(t.Ability))];
        Trick trick = _tricks[type.Index];
        if (trick == Trick.None || Now.CopyLeft[i] > 0) return;
        ref Working it = ref _working[i];
        bool on = trick is Trick.Lock or Trick.Dig or Trick.Sit ? Now.Locked[i] : Now.Active[i];
        if (it.Id != Now.Id[i] + 1) it = new Working { Id = Now.Id[i] + 1, On = on, Since = _clock, Feet = on ? 1 : 0 };
        bool begins = on && !it.On, hides = trick is Trick.Silent or Trick.Wipe && Now.Team[i] != Side;
        if (begins) { it.Since = _clock; it.Beat = 0; it.Spades = 0; if (!hides && trick != Trick.Mend) _sounds.PlayAt(SoundOf(trick), place); }
        it.On = on;
        float was = it.Feet;
        if (trick is Trick.Lock or Trick.Dig) it.Feet = Mathf.MoveToward(it.Feet, on ? 1 : 0, delta * 1.1f);
        if (!on && it.Feet <= 0 || hides || _zoom > AbilitiesEnd) return;
        Vector3 ahead = (_units.PlaceOn(i, Vector3.Back) - _units.PlaceOn(i, Vector3.Zero)).Normalized(), side = new(ahead.Z, 0, -ahead.X);
        float half = type.Reach / 1000f, age = (float)(_clock - it.Since);
        Vector3 ground = new(place.X, Math.Max(HeightAt(place.X, place.Z), level) + 0.3f, place.Z);
        bool east = Match.World.Types[Now.Type[i]].Army == "soviet" || Country.Find(type.Army)?.Union == Union.Soviet;
        switch (trick)
        {
            case Trick.Surge:
                foreach (Pipe pipe in UnitModels.PipesOf(type)) _effects.Thrust(_units.PlaceOn(i, pipe.Place), -ahead, 1, east ? Effects.Coal : Effects.Turbine, delta);
                if (Now.Moving[i]) _effects.Rushes(place, ahead, half * 0.5f, 9, east ? Effects.Coal : Effects.Turbine, delta);
                break;
            case Trick.Ram:
                foreach (Pipe pipe in UnitModels.PipesOf(type)) _effects.Thrust(_units.PlaceOn(i, pipe.Place), (Vector3.Up * 1.2f - ahead).Normalized(), 0.9f, Effects.Coal, delta);
                if (Now.Moving[i]) _effects.Prow(place + ahead * (half + 0.8f), ahead, half * 0.55f, delta);
                break;
            case Trick.Quick or Trick.Magazine:
                foreach (Vector3 back in type.Mover == Mover.Foot ? _units.BacksOf(i, type, Now.Figures[i]) : [_units.PlaceOn(i, new Vector3(0, UnitModels.HeightOf(type) * 0.7f, 0))]) _effects.Cases(back + Vector3.Up * 0.5f, side * (Random.Shared.NextSingle() < 0.5f ? 1 : -1), type.Mover == Mover.Foot ? 0.75f : 1.5f, trick == Trick.Quick ? 15 : 22, delta);
                if (trick == Trick.Magazine) { Vector3 tip = _units.TipOf(i, type); _effects.Hot(tip.Lerp(place + Vector3.Up * 2, 0.5f), tip, 1.1f, Effects.Coal, delta); }
                break;
            case Trick.Salvo:
                Vector3 mouth = _units.TipOf(i, type);
                _effects.Hot(mouth.Lerp(place + Vector3.Up * UnitModels.HeightOf(type) * 0.6f, 0.7f), mouth, type.Mover == Mover.Air ? 1.3f : 1.7f, Effects.Coal, delta);
                _effects.Cases(place + Vector3.Up * (type.Mover == Mover.Air ? -0.4f : 2.4f), side * (Random.Shared.NextSingle() < 0.5f ? 1 : -1), 1.9f, 20, delta);
                break;
            case Trick.Over: _effects.Overcharged(place + Vector3.Up * 0.4f, UnitModels.HeightOf(type), half * 0.7f, _clock, delta); break;
            case Trick.Jam:
                if (_clock >= it.Beat) { it.Beat = _clock + 0.8; _effects.Wave(ground, type.Jams * type.Ability.Range / 100_000f, Effects.Spoiled, 0.95f); }
                _effects.Jammed(place + Vector3.Up * UnitModels.HeightOf(type), delta * 2);
                break;
            case Trick.Jink:
                if (_clock >= it.Beat && age < 2.2f) { it.Beat = _clock + 0.55; _effects.Flares(place - ahead * 1.5f, ahead); }
                _effects.Rushes(place, ahead, half * 0.9f, 7, new Color(1.1f, 1.2f, 1.4f), delta);
                break;
            case Trick.Burner:
                foreach (Vector3 jet in UnitModels.JetsOf(type)) _effects.Thrust(_units.PlaceOn(i, jet), -ahead, 1.7f, type.Army is "soviet" ? Effects.Coal : Effects.Turbine, delta);
                break;
            case Trick.Steam:
                Vector3[] jets = UnitModels.JetsOf(type);
                if (jets.Length == 0) jets = [new Vector3(half * 0.3f, 0, -half * 0.7f), new Vector3(-half * 0.3f, 0, -half * 0.7f)];
                foreach (Vector3 jet in jets) _effects.FullSteam(_units.PlaceOn(i, jet), -ahead, Math.Clamp(half / 9, 0.8f, 1.8f), delta);
                break;
            case Trick.Head: _effects.Shell(place + ahead * (half + 0.6f), ahead, Math.Clamp(half * 0.55f, 2, 4), _clock, delta); break;
            case Trick.Bay: _effects.OpenBay(place - Vector3.Up * 1.1f, ahead, Math.Max(2.5f, UnitModels.TipOf(type)), _clock, delta); break;
            case Trick.Lock: Stands(i, type, place, ahead, side, level, was, it.Feet); break;
            case Trick.Dig:
                // The squad digs for as long as it takes, then the edge of its hole stays.
                Bags(ground with { Y = 0 }, ahead, side, level, it.Feet);
                if (!on) break;
                int due = (int)(Math.Min(age, type.Ability.Setup * TickLength) / 0.22f);
                if (due > it.Spades) { it.Spades = due; foreach (Vector3 back in _units.BacksOf(i, type, Now.Figures[i])) _effects.Spade(back with { Y = ground.Y }, side * (due % 2 * 2 - 1)); }
                break;
            case Trick.Silent: if (begins) _effects.GoesQuiet(new Vector3(place.X, level + 0.1f, place.Z), half); break;
            case Trick.Mend:
                if (_clock >= it.Beat) { it.Beat = _clock + 1.6; _effects.Wave(ground, type.Ability.Radius / 1000f, Effects.Mended, 1); }
                for (int other = 0; other < Now.Count; other++)
                    if (Now.Alive[other] && other != i && Now.Team[other] == Now.Team[i] && Now.Health[other] < 0.995f && Now.Kind[other] != Mover.Foot && Now.Place[other].DistanceTo(place) < type.Ability.Radius / 1000f) _effects.Welded(PlaceOf(other), Match.World.Types[Now.Type[other]].Reach / 1000f, delta);
                break;
            case Trick.Sit:
                if (it.Spades == 0 && Now.Sits[i] > 0.8f) { it.Spades = 1; _effects.SetsDown(ground, half); }
                if (Now.Sits[i] > 0.9f && Now.Health[i] < 0.995f) { _effects.Welded(place, half, delta); _effects.Heals(place, half, delta); }
                break;
            case Trick.Wipe: if (begins) _effects.Wave(ground, 7, Effects.Mended, 0.8f); _effects.Wiped(place, delta); break;
            case Trick.Lunge:
                foreach (Vector3 back in _units.BacksOf(i, type, Now.Figures[i])) _effects.Dashes(back with { Y = ground.Y }, ahead, new Color(2.0f, 0.35f, 0.45f), delta);
                break;
        }
    }

    /// <summary>The ids of the units about whose ability the mouse asks: it rests on their key.</summary>
    internal static volatile int[]? AsksWhere;

    private double _whereAt;
    public void AskWhere(int[] units) { if (units.Length > 0) (AsksWhere, _whereAt) = ([.. units.Take(12).Select(i => Now.Id[i])], _clock); else AsksWhere = null; }

    /// <summary>Where it will work, as long as the mouse rests on the key.</summary>
    private void DrawWhere(float level)
    {
        if (AsksWhere != null && _clock - _whereAt > 0.3) AsksWhere = null; // the panel is gone
        if (AsksWhere == null) return;
        foreach ((int x, int y, int radius) in Now.WorksAt) Dots(new Vector3(x / 1000f, 0, y / 1000f), level, radius / 1000f, radius <= World.EmberReach ? new Color(1f, 0.55f, 0.18f, 0.95f) : new Color(0.35f, 0.8f, 1f, 0.8f));
    }

    /// <summary>A bow of sandbags in front of a squad, two rows high: it grows while they dig.</summary>
    private void Bags(Vector3 place, Vector3 ahead, Vector3 side, float level, float part)
    {
        const int all = 11;
        for (int row = 0; row < 2; row++)
            for (int n = 0; n < all - row; n++)
            {
                if ((n + row * all) / (2f * all) > part) return;
                float turn = ((n + row * 0.5f) / (all - 1) - 0.5f) * 3.3f;
                Vector3 out_ = ahead * Mathf.Cos(turn) + side * Mathf.Sin(turn), along = side * Mathf.Cos(turn) - ahead * Mathf.Sin(turn), at = place + out_ * 3.6f;
                at.Y = Math.Max(HeightAt(at.X, at.Z), level) + 0.35f + row * 0.55f;
                _vehicles.Line(at - along * 0.5f, at + along * 0.5f, 0.75f, n % 2 == row ? SandOne : SandTwo);
            }
    }

    /// <summary>A tank on its four feet: arms of steel go out at its corners and down into the ground.</summary>
    private void Stands(int i, UnitType type, Vector3 place, Vector3 ahead, Vector3 side, float level, float was, float feet)
    {
        float half = type.Reach / 1000f, out_ = Mathf.SmoothStep(0, 0.6f, feet), down = Mathf.SmoothStep(0.55f, 1, feet);
        for (int n = 0; n < 4; n++)
        {
            float front = n < 2 ? 0.62f : -0.62f, wing = n % 2 == 0 ? 1 : -1;
            Vector3 joint = place + ahead * half * front + side * wing * half * 0.22f + Vector3.Up * 1.3f, elbow = joint + side * wing * half * 0.76f * out_ + ahead * front * 1.5f * out_ + Vector3.Up * 0.5f * out_;
            float bed = Math.Max(HeightAt(elbow.X, elbow.Z), level - 3);
            Vector3 foot = elbow with { Y = Mathf.Lerp(elbow.Y, bed, down) };
            _vehicles.Line(joint, elbow, 1.0f, Strut);
            _vehicles.Line(joint + Vector3.Up * 0.45f, elbow + Vector3.Up * 0.3f, 0.5f, Hazard);
            if (down <= 0) continue;
            _vehicles.Line(elbow, foot, 0.5f, Hazard);
            _vehicles.Line(foot + side * 0.9f + Vector3.Up * 0.25f, foot - side * 0.9f + Vector3.Up * 0.25f, 1.0f, Hazard);
            if (was < 0.93f && feet >= 0.93f) _effects.Foot(foot);
        }
    }
}
