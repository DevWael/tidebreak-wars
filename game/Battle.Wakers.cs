using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The first thing that a giant does when it stands: the lighthouse sends its light once around over land and sea, and the furnace throws glowing slag
// far around itself, which burns where it falls. Neither hurts anybody: the rules know nothing of it. docs/great-moments.md.
public partial class Battle
{
    private const float Turns = 3.6f, Lights = 125; // seconds for one turn of the light, and how far it reaches, in m
    private readonly List<(Vector3 From, Vector3 To, double When, float Flies)> _slag = [];
    private (int Unit, double From)? _sweep;
    private Shaft[]? _rays;

    private readonly List<(Vector3 Place, float Size, Color Colour, double From, float Lasts)> _embers = [];

    /// <summary>Glowing ground lights what is around it in the dark, less and less.</summary>
    private void Glimmers(Vector3 place, float size, Color colour, float lasts) { if (_embers.Count < 24) _embers.Add((place, size, colour, _clock, lasts)); }

    private void LightEmbers(NightView night)
    {
        _embers.RemoveAll(e => _clock - e.From is var age && (age > e.Lasts || age < -1));
        foreach ((Vector3 place, float size, Color colour, double from, float lasts) in _embers)
        {
            float age = (float)(_clock - from), now = Mathf.SmoothStep(0, 3, age) * Mathf.Exp(-2.5f * age / lasts) * (0.92f + 0.08f * Mathf.Sin(age * 5 + place.X));
            if (night.Shows(place, size)) night.Glow(place, size, colour * now);
        }
    }

    private void Sweeps(int unit) => _sweep = (unit, _clock);

    /// <summary>Slag that is thrown out of its chimneys. Each piece falls somewhere else, the far ones last.</summary>
    private void Throws(Vector3 top, Vector3 foot)
    {
        // A tree of fire stands over it, higher than itself.
        for (int n = 0; n < 9; n++)
        {
            float wide = n < 6 ? 0 : 9;
            _plumes.Puff(Plumes.Of.Blast, top + new Vector3(wide * Mathf.Sin(n * 2.1f), 3 + 5.5f * Math.Min(n, 6), wide * Mathf.Cos(n * 2.1f)), Vector3.Up * (10 + 4 * n), 6.5f + 1.1f * n, 2, 2.6f + 0.25f * n, Plumes.Soot with { A = 1 }, 2, 0.09f * n);
        }
        for (int n = 0; n < 11; n++)
        {
            float turn = n * 2.4f + _plumes.Any(-0.2f, 0.2f), far = 24 + 3.6f * n;
            Vector3 to = On(foot + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far);
            _slag.Add((top, to, _clock + 0.10 * n, 1.9f + 0.05f * n));
        }
        LetAshFall(foot, 85, 3, 46, 1);
    }

    /// <summary>The last thing that a giant does. The furnace bursts: what was molten in it runs out over the ground, and a tower of fire stands on its back.
    /// The great lamp breaks: one white flash, lightning that crawls away from it, and glass over everything.</summary>
    private void Ends(bool slender, Vector3 from, Vector3 way, float length)
    {
        Vector3 heart = On(from + way * length * (slender ? 0.86f : 0.5f));
        bool dry = BedAt(heart.X, heart.Z) > WaterLevel - 0.5f;
        float now = Now.Tick / (float)Tide.TicksPerSecond;
        if (slender)
        {
            Soon(0.35, () =>
            {
                _effects.GreatLight(heart + Vector3.Up * 5, heart, 62, 0.45f);
                for (int n = 0; n < 9; n++)
                {
                    float turn = n * 0.7f + from.X;
                    _effects.Lightning(heart + Vector3.Up * 4, On(heart + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * (15 + 6 * (n % 3))) + Vector3.Up * 0.8f, 1, 3);
                }
                _plumes.Glass(heart + Vector3.Up * 6, 6, 24, 40);
                Quake(heart, 1);
            });
            if (dry) Strikes.Marks.Burn(StrikeMarks.Kind.Frost, heart, 40, now, 80);
            return;
        }
        Soon(0.55, () =>
        {
            for (int n = 0; n < 8; n++) _plumes.Puff(Plumes.Of.Blast, heart + new Vector3(4 * Mathf.Sin(n * 2.4f), 4 + 5 * n, 4 * Mathf.Cos(n * 2.4f)), Vector3.Up * (9 + 4.5f * n), 11 - 0.5f * n, 2, 2.7f + 0.3f * n, Plumes.Soot with { A = 1 }, 2, 0.06f * n);
            _effects.Glow(heart + Vector3.Up * 6, 40, new Color(1.2f, 0.52f, 0.16f), 0.7f);
            for (int n = 0; n < 9; n++)
            {
                float turn = n * 2.4f + from.X, far = 24 + 4 * n;
                _slag.Add((heart + Vector3.Up * 8, On(heart + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far), _clock + 0.06 * n, 1.7f + 0.06f * n));
            }
            _sounds.PlayAt("giant_erupts", heart, softer: 2);
            Shock.Send(heart, 0.6f);
            Quake(heart, 1.8f);
        });
        if (dry) Strikes.Marks.Burn(StrikeMarks.Kind.Rift, heart, 46, now, 170);
        Glimmers(heart, 56, Steam * 1.1f, 80);
        LetAshFall(heart, 80, 4, 45, 1);
    }

    private void DrawWakers(float delta)
    {
        for (int n = _slag.Count - 1; n >= 0; n--)
        {
            (Vector3 from, Vector3 to, double when, float flies) = _slag[n];
            float part = (float)(_clock - when) / flies;
            if (part < 0) { if (part < -9) _slag.RemoveAt(n); continue; }
            if (part < 1) { _effects.Glowing(from.Lerp(to, part) + Vector3.Up * 88 * part * (1 - part), 1.5f, delta); continue; }
            _slag.RemoveAt(n);
            if (part > 1.6f) continue; // a jump in a replay
            bool wet = BedAt(to.X, to.Z) < WaterLevel - 0.3f;
            _effects.Explode(to, 1.5f);
            Quake(to, 0.25f);
            if (wet) { _plumes.Column(to, 3); continue; }
            Scars.Burn(to, 4.5f, 90);
            Strikes.Marks.Burn(StrikeMarks.Kind.Heat, to, 5.5f, Now.Tick / (float)Tide.TicksPerSecond, 40);
            KeepBurning(to + Vector3.Up * 0.8f, 1.5f, 22);
            LightField(to);
        }
        if (_sweep is not var (unit, since)) return;
        float age = (float)(_clock - since), strong = Mathf.SmoothStep(0, 0.35f, age) * Mathf.SmoothStep(Turns + 0.5f, Turns - 0.3f, age);
        if (age < 0 || age > Turns + 0.5f || unit >= Now.Count || !Now.Alive[unit]) { _sweep = null; if (_rays != null) foreach (Shaft ray in _rays) ray.Hide(); return; }
        if (_rays == null) foreach (Shaft ray in _rays = [new Shaft(new Color("a9d8ff"), 0.92f), new Shaft(new Color("a9d8ff"), 0.92f)]) AddChild(ray);
        Vector3 lamp = Giants.MuzzleOf(unit);
        for (int n = 0; n < 2; n++)
        {
            float turn = Now.Heading[unit] + age / Turns * Mathf.Tau * 1.02f + n * Mathf.Pi;
            Vector3 end = On(lamp + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * Lights);
            _rays[n].Show(end, lamp, 3.4f, 1.1f * strong * (Settings.Has(Habit.BrightFlashes) ? 1 : 0.35f));
            for (int k = 1; k < 5; k++) _effects.Glow(On(lamp.Lerp(end, 0.36f + 0.16f * k)) + Vector3.Up * 2, 8 + 3 * k, new Color(0.30f, 0.44f, 0.60f) * strong, 0.09f);
        }
    }
}
