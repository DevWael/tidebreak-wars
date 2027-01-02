using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Sunflower: thin rays from many mirrors in orbit stand around a place like petals and meet in one place, and then the whole beam burns where its player leads it.</summary>
public sealed partial class SunStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const int Mirrors = 7;
    private readonly Shaft[] _rays = [.. Enumerable.Range(0, Mirrors).Select(_ => new Shaft(new Color("ffc45a")))];
    private readonly Shaft _heart = new(new Color("fff0c0"), 0, 0.12f), _beam = new(new Color("ffae3c"), 0, 0.15f), _halo = new(new Color("ff7a1e"));
    private readonly OmniLight3D _light = new() { OmniRange = 90, OmniAttenuation = 0.9f, LightColor = new Color("ffb45c"), Visible = false };
    private Vector3? _here;
    private Vector3 _burnt, _lit;

    public override void _Ready()
    {
        foreach (Shaft ray in _rays) AddChild(ray);
        AddChild(_heart);
        AddChild(_beam);
        AddChild(_halo);
        AddChild(_light);
    }

    private Vector3? _flames, _cut; // where the last flames stood, and where the last piece of the glowing cut ends

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        Opens = !over;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(strike.Power.Warning), since = age - warning, lasts = Seconds(strike.Power.Lasts);
        // The rules move it twenty times in a second; the eye wants it smooth.
        Vector3 here = _here is { } old && old.DistanceTo(strike.At) < 40 ? old.Lerp(strike.At, 1 - Mathf.Exp(-at.Delta * 11)) : strike.At;
        here.Y = Math.Max(Terrain.Land.HeightAt(here.X, here.Z), at.Level);
        _here = here;
        bool wet = here.Y <= at.Level + 0.01f;
        float outer = strike.Power.Outer / 1000f, inner = strike.Power.Inner / 1000f, meet = Mathf.SmoothStep(1, warning, age), fade = over ? 0 : Mathf.SmoothStep(lasts, lasts - 0.6f, since);
        for (int n = 0; n < Mirrors; n++)
        {
            float angle = n * Mathf.Tau / Mirrors + age * 0.18f, wide = (1 - meet) * 55;
            Vector3 foot = here + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * wide;
            foot.Y = Math.Max(Terrain.Land.HeightAt(foot.X, foot.Z), at.Level);
            Vector3 sky = here + new Vector3(Mathf.Cos(angle) * 170, 420, Mathf.Sin(angle) * 170);
            float shine = Mathf.Clamp(age - n * 0.8f, 0, 1) * (since < 0 ? 0.55f + 0.4f * meet : 0.55f) * (since < 0 ? 1 : fade);
            _rays[n].Show(sky, foot, 0.5f + 0.5f * meet, shine);
            if (since < 0 && shine > 0.2f) Effects.Glow(foot + Vector3.Up * 0.6f, 3.5f + 3 * meet, new Color(1.2f, 0.75f, 0.3f) * shine, 0.05f);
        }
        float power = since < 0 ? 0 : Mathf.Clamp(since / 0.4f, 0, 1) * fade, flicker = 0.93f + 0.07f * Mathf.Sin(at.Now * 31);
        Vector3 above = here + new Vector3(20, 420, -30);
        _heart.Show(above, here, inner * 0.45f * power, 2.2f * power * flicker);
        _beam.Show(above, here, inner * power, 0.85f * power * flicker);
        _halo.Show(above, here, outer * 0.95f * power, 0.20f * power);
        (_light.Visible, _light.LightEnergy, _light.Position) = (power > 0.02f, 9 * power * flicker, here + Vector3.Up * 14);
        if (power > 0.05f)
        {
            Effects.Scorch(here, inner, wet, at.Delta);
            if (!wet && here.DistanceTo(_burnt) > 2.5f) { Terrain.Trails.Stain(here, inner * 0.9f, false, 240); Marks.Burn(StrikeMarks.Kind.Glass, here, inner * 1.75f, at.Now, 170); Terrain.Scenery?.Fell(here, inner * 1.5f, true, 0.2f); _burnt = here; }
            if (_flames is not { } last || here.DistanceTo(last) > 60) _flames = here;
            else if (here.DistanceTo(last) > 6)
            {
                // It goes through the land like a blade: a wall of flame stands up on both sides of its way and falls behind it, and the cut goes on glowing.
                Vector3 way = ((here - last) with { Y = 0 }).Normalized(), side = new Vector3(-way.Z, 0, way.X);
                for (int n = 0; n < 6; n++) Plumes.Puff(wet ? Plumes.Of.Spray : Plumes.Of.Fire, here + side * (n < 3 ? 1 : -1) * inner * 0.8f + way * (n % 3 - 1) * 3, side * (n < 3 ? 1 : -1) * (6 + 4 * GD.Randf()) + Vector3.Up * (14 + 14 * GD.Randf()), 6.5f, 8, 1.6f + 0.6f * GD.Randf(), Colors.White, 3, 0.05f * n, brake: 1.4f);
                Shock.Send(here, 0.06f);
                _flames = here;
                if (_cut is not { } from) _cut = last;
                else if (here.DistanceTo(from) > 20) { if (!wet) Marks.Tear(from, here, 12, at.Now, 0.4f, 150); _cut = here; }
            }
            if (!wet && here.DistanceTo(_lit) > BurntList.Between) { BurnFor(strike, here, at.Now); Plumes.Fire(here + new Vector3(3 - GD.Randf() * 6, 0, 3 - GD.Randf() * 6), 2.4f, 30, wait: 0.8f); Plumes.Pillar(here + Vector3.Up, 2.5f, 60, 0.85f, 1.5f, 5, new Color(0.66f, 0.47f, 0.18f)); _lit = here; } // threads of yellow smoke stand along its way
            float near = Nearness(here, at.Focus, 260);
            Shake = 0.35f * near * power;
            Flash = 0.10f * near * power + 0.4f * near * Mathf.Exp(-since / 0.15f);
        }
        // Beside it the day looks dark: first a little, while the rays come together, and then as long as it burns.
        Dazzle = Nearness(here, at.Focus, 260) * (since < 0 ? 0.35f * meet : 0.52f * power);
        Hum("sunbeam", here, power, 4, at);
        return !over || fade > 0;
    }
}
