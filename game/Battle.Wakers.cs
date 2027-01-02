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
            Smoulders(from, way * length, dry, heavy: false);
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
        Smoulders(from, way * length, dry, heavy: true);
    }

    /// <summary>A giant that has fallen is seen from far away for a minute and a half: the furnace burns on under a black column, and out of the hull of the lighthouse comes thin white smoke.</summary>
    private void Smoulders(Vector3 from, Vector3 along, bool dry, bool heavy)
    {
        Vector3 At(float part, float up) => (from + along * part) with { Y = Math.Max(BedAt(from.X + along.X * part, from.Z + along.Z * part), WaterLevel) + up };
        if (heavy)
        {
            _plumes.Pillar(At(0.5f, 9), 7.5f, 95, 0.95f, 3.5f, 12);
            for (int n = 0; n < 4; n++) _plumes.Pillar(At(0.15f + 0.24f * n, 5), 2.8f, 75, 0.9f, 3 + 0.7f * n, 6);
            if (dry) for (int n = 0; n < 5; n++) _plumes.Fire(At(0.1f + 0.2f * n, 4) + along.Cross(Vector3.Up).Normalized() * (n % 2 * 14 - 7), 3.4f, 70, 0, 2 + 0.4f * n);
            return;
        }
        for (int n = 0; n < 4; n++) _plumes.Pillar(At(0.1f + 0.27f * n, 4), 3.2f - 0.4f * n, 75, 0.7f, 3 + 0.8f * n, 7, new Color(0.62f, 0.66f, 0.72f));
        if (dry) for (int n = 0; n < 2; n++) _plumes.Fire(At(0.25f + 0.4f * n, 3), 2.2f, 45, 0.3f, 2.5f);
    }

    /// <summary>Its weight stays in the ground for a while, and the joint above the foot lets off steam.</summary>
    private void Presses(int unit, Vector3 foot, bool heavy, bool wet)
    {
        if (!wet) Strikes.Marks.Burn(StrikeMarks.Kind.Print, foot, heavy ? 5.2f : 3.8f, Now.Tick / (float)Tide.TicksPerSecond, 55);
        Vector3 body = Giants.PlaceOn(unit, Vector3.Zero), joint = foot.Lerp(body, 0.5f) with { Y = Mathf.Lerp(foot.Y, body.Y, 0.75f) }, away = ((foot - body) with { Y = 0 }).Normalized();
        for (int n = 0; n < 3; n++) _effects.Hiss(joint, away * (7 + 3 * n) + Vector3.Up * (2 + n), heavy ? 1.3f : 0.9f);
        // Every step of the heavy one shakes glowing cinders out of the furnace.
        if (heavy) for (int n = 0; n < 4; n++) _effects.Cinder(Giants.PlaceOn(unit, new Vector3(_plumes.Any(-5, 5), 4, 11)), new Vector3(_plumes.Any(-3, 3), _plumes.Any(0, 5), _plumes.Any(-3, 3)), 0.16f, _plumes.Any(0.8f, 1.5f));
    }

    private float _bleeds;

    /// <summary>Below half of its health one sees what is inside: slag runs out of the furnace and burns where it falls, and the ring of the lighthouse throws lightning.</summary>
    private void Bleeds(int unit, bool slender, Vector3 place, float delta)
    {
        float bad = 1 - Now.Health[unit] / 0.5f;
        if (bad <= 0 || delta <= 0 || place.DistanceTo(_focus) > 300) return;
        for (_bleeds += delta * (slender ? 0.6f + 1.8f * bad : 4 + 11 * bad); _bleeds > 1; _bleeds--)
        {
            float turn = _plumes.Any(0, Mathf.Tau);
            if (slender)
            {
                Vector3 ring = Giants.PlaceOn(unit, new Vector3(7 * Mathf.Sin(turn), 17, 7 * Mathf.Cos(turn)));
                bool down = _plumes.Any(0, 1) < 0.35f;
                _effects.Lightning(ring, down ? On(place + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * 15) + Vector3.Up * 0.5f : Giants.PlaceOn(unit, new Vector3(7 * Mathf.Sin(turn + 1.7f), 16, 7 * Mathf.Cos(turn + 1.7f))), 0.55f, 2);
                continue;
            }
            Vector3 wound = Giants.PlaceOn(unit, new Vector3(5 * Mathf.Sin(turn), -2, 9 * Mathf.Cos(turn))), falls = On(wound);
            _effects.Cinder(wound, new Vector3(_plumes.Any(-1, 1), -1, _plumes.Any(-1, 1)), 0.34f, Mathf.Sqrt(Math.Max(0.1f, wound.Y - falls.Y) / 7));
            if (_plumes.Any(0, 1) > 0.3f) continue;
            if (BedAt(falls.X, falls.Z) < WaterLevel - 0.2f) { _effects.Hiss(falls, Vector3.Up * 5, 1.2f); continue; }
            Strikes.Marks.Burn(StrikeMarks.Kind.Heat, falls, _plumes.Any(1.6f, 3), Now.Tick / (float)Tide.TicksPerSecond + 0.7f, 16);
            if (_plumes.Any(0, 1) < 0.25f) KeepBurning(falls + Vector3.Up * 0.5f, 0.8f, 7, 0.7);
        }
    }

    private void DrawWakers(float delta)
    {
        for (int n = _slag.Count - 1; n >= 0; n--)
        {
            (Vector3 from, Vector3 to, double when, float flies) = _slag[n];
            float part = (float)(_clock - when) / flies;
            if (part < 0) { if (part < -9) _slag.RemoveAt(n); continue; }
            if (part < 1) { Rock(from.Lerp(to, part) + Vector3.Up * 88 * part * (1 - part), (to - from) / flies + Vector3.Up * 88 * (1 - 2 * part) / flies, 1.9f, to.X * 0.31f % 1, part * flies, delta); continue; }
            _slag.RemoveAt(n);
            if (part > 1.6f) continue; // a jump in a replay
            bool wet = BedAt(to.X, to.Z) < WaterLevel - 0.3f;
            _effects.Explode(to, 1.5f);
            Quake(to, 0.25f);
            Splashes(to, 0.6f, wet);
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
