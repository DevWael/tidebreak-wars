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
