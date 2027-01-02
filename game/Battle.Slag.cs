using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the Domna throws. Out of its ladle comes one great mass that drips fire on its way, bursts where it falls, and lies there as a pool that cools. Out of its
// chimneys come rocks that glow in their cracks. The rules know the place and the tick of each. docs/giants-two.md.
public partial class Battle
{
    private const float LeavesLadle = 0.22f;  // s: so long the mass is still in the ladle that swings forward
    private SlagView? _molten;
    private readonly List<(Vector3 Place, float Size)> _shining = []; // what flies now and lights the ground, for the night
    private readonly Dictionary<(int Shooter, int Start), Vector3> _thrown = []; // where each rock left
    private float _drips;

    private static bool IsSlag(Weapon gun) => gun.Id is "ladle-slag" or "eruption-rock";

    private SlagView Slag { get { if (_molten == null) AddChild(_molten = new SlagView(_terrain.Land, (x, z) => Math.Max(BedAt(x, z), WaterLevel))); return _molten; } }

    /// <summary>Before anything of it is drawn in this picture.</summary>
    private void BeginSlag() { _shining.Clear(); _molten?.Begin(_clock); }

    private void DrawSlag(float delta)
    {
        float tick = Now.Tick + Math.Clamp((float)(_sinceTick / TickLength), 0, 1);
        bool any = false;
        foreach (ShotView shot in Now.Shots)
        {
            Weapon gun = Match.World.Types.Weapons[shot.Gun];
            if (!IsSlag(gun) || tick < shot.Start) continue;
            any = true;
            if (gun.Id == "ladle-slag") ThrowMass(shot, tick, delta); else ThrowRock(shot, tick, delta);
        }
        if (!any && _thrown.Count > 0) _thrown.Clear();
        _molten?.End((at, size) =>
        {
            if (BedAt(at.X, at.Z) < WaterLevel - 0.2f) { _effects.Hiss(at, Vector3.Up * 6, 1 + size); return; }
            Strikes.Marks.Burn(StrikeMarks.Kind.Heat, at, 1.2f + 2.2f * size, Now.Tick / (float)Tide.TicksPerSecond, 14);
            _effects.Glow(at + Vector3.Up * 0.6f, 2.5f + 3 * size, new Color(1.3f, 0.5f, 0.12f), 0.35f);
            if (size > 0.45f) _plumes.Fire(at, 0.9f, 7, 0); // without smoke: the pool in the middle has one column for all of them
        });
    }

    private int WhoThrew(int id) { foreach (GiantView giant in Now.Giants) if (giant.Id == id) return giant.Slot; return -1; }

    private void ThrowMass(ShotView shot, float tick, float delta)
    {
        int giant = WhoThrew(shot.Shooter);
        var key = (shot.Shooter, shot.Start);
        float age = (tick - shot.Start) * (float)TickLength, all = Math.Max(0.4f, (shot.Land - shot.Start) * (float)TickLength);
        if (age < LeavesLadle || !_thrown.ContainsKey(key)) _thrown[key] = giant >= 0 ? Giants.LadleOf(giant) : shot.From + Vector3.Up * 24;
        Vector3 from = _thrown[key], to = shot.To;
        float far = new Vector2(to.X - from.X, to.Z - from.Z).Length(), part = Math.Clamp((age - LeavesLadle) / (all - LeavesLadle), 0, 1), own = shot.Start * 0.137f % 1;
        Vector3 At(float p) => from.Lerp(to, p) + Vector3.Up * far * 0.36f * 4 * p * (1 - p);
        Vector3 here = At(part), way = (At(Math.Min(1, part + 0.02f)) - At(Math.Max(0, part - 0.02f))) / (0.04f * (all - LeavesLadle));
        Slag.Put(here, way * 0.7f, 4.3f, 1, own, age, 0.34f);
        // What does not keep up with it hangs behind it like a rope and tears.
        for (int n = 1; n < 8; n++)
        {
            float late = part - n * 0.021f - 0.0012f * n * n;
            if (late <= 0) break;
            var aside = new Vector3(Mathf.Sin(n * 2.4f + own * 20 + age * 3), Mathf.Sin(n * 1.7f + age * 4), Mathf.Cos(n * 2.4f + own * 20 + age * 3)) * (0.35f + 0.16f * n);
            Slag.Put(At(late) + aside + Vector3.Down * 0.10f * n * n * part, way, 3.1f - 0.36f * n, 1 - 0.05f * n, (own + n * 0.31f) % 1, age + n, 0.25f + 0.06f * n);
        }
        _shining.Add((here, 46));
        _effects.Glow(here, 15, new Color(1.0f, 0.38f, 0.09f) * 0.55f, 0.07f);
        // It lights what it flies over.
        float over = here.Y - On(here).Y;
        _effects.Glow(On(here) + Vector3.Up * 0.6f, 16, new Color(0.9f, 0.34f, 0.08f) * Mathf.Clamp(1.15f - over / 34, 0, 1), 0.07f);
        if (delta <= 0) return;
        for (_drips += delta * 24; _drips > 1; _drips--)
        {
            bool large = _plumes.Any(0, 1) < 0.4f;
            Slag.Throw(here - way * 0.03f + _plumes.Around(1.6f), way * _plumes.Any(0.25f, 0.6f) + _plumes.Around(3), large ? _plumes.Any(0.45f, 0.8f) : _plumes.Any(0.2f, 0.4f), large);
            if (large) _plumes.Puff(Plumes.Of.Fire, here - way * 0.12f + _plumes.Around(1.4f), way * 0.3f, 1.9f, 1.6f, 0.45f, Colors.White, 2);
            if (large) _plumes.Puff(Plumes.Of.Smoke, here - way * 0.09f + _plumes.Around(1.5f), way * 0.12f, 1.7f, 2.4f, 1.8f, Plumes.Soot with { A = 0.35f }, 1.2f, 0.15f);
        }
    }

    private void ThrowRock(ShotView shot, float tick, float delta)
    {
        int giant = WhoThrew(shot.Shooter);
        var key = (shot.Shooter, shot.Start);
        if (!_thrown.TryGetValue(key, out Vector3 from)) _thrown[key] = from = giant >= 0 ? Giants.PlaceOn(giant, new Vector3(0, 35, -7)) : shot.From + Vector3.Up * 46;
        float age = (tick - shot.Start) * (float)TickLength, all = Math.Max(0.4f, (shot.Land - shot.Start) * (float)TickLength), part = Math.Clamp(age / all, 0, 1), own = (shot.Start * 0.137f + shot.To.X * 0.71f) % 1;
        Vector3 At(float p) => from.Lerp(shot.To, p) + Vector3.Up * (30 + 0.22f * from.DistanceTo(shot.To)) * 4 * p * (1 - p);
        Vector3 here = At(part), way = (At(part + 0.01f) - At(part - 0.01f)) / (0.02f * all);
        Rock(here, way, 2.1f, own, age, delta);
    }

    /// <summary>A rock out of the chimneys on its way: fire behind it, and a black line of smoke that stays for a while.</summary>
    private void Rock(Vector3 here, Vector3 way, float size, float own, float age, float delta)
    {
        Slag.Put(here, way, size, 1 - 0.12f * age, Math.Abs(own), age, 0.72f);
        _shining.Add((here, 30));
        _effects.Glow(here, 4.5f * size, new Color(0.9f, 0.32f, 0.08f) * 0.5f, 0.07f);
        if (delta <= 0) return;
        for (float rate = delta * 26; rate > 0; rate--)
        {
            if (rate < 1 && _plumes.Any(0, 1) > rate) break;
            Vector3 behind = here - way * _plumes.Any(0, delta);
            _plumes.Puff(Plumes.Of.Fire, behind, way * 0.15f, 1.5f * size, 1.2f, 0.5f, Colors.White, 1);
            _plumes.Puff(Plumes.Of.Smoke, behind, way * 0.06f, 0.9f * size, 1.3f, 2.8f, Plumes.Soot with { A = 0.6f }, 0.8f, 0.10f);
        }
    }

    /// <summary>A mass or a rock falls. On land it bursts into drops and lies there as a pool, in the sea it turns to steam.</summary>
    private void SlagLands(Weapon gun, Vector3 place, bool wet)
    {
        if (!IsSlag(gun)) return;
        bool mass = gun.Id == "ladle-slag";
        Splashes(place, mass ? 1 : 0.62f, wet);
        if (!mass) return;
        Shock.Send(place, 0.10f);
        Quake(place, 0.5f);
    }

    /// <param name="size">1 for the mass out of the ladle.</param>
    private void Splashes(Vector3 place, float size, bool wet)
    {
        float now = Now.Tick / (float)Tide.TicksPerSecond;
        if (wet)
        {
            var steam = new Color(0.86f, 0.88f, 0.90f, 0.75f);
            _plumes.Billow(place, 11 * size, 15 * size, steam);
            _plumes.Roll(place, 9 * size, steam with { A = 0.5f }, 0.1f);
            for (int n = 0; n < 7; n++) _plumes.Puff(Plumes.Of.Smoke, place, Vector3.Up * (9 + 5 * n) * size + _plumes.Around(2), 2.6f * size, 3.4f * size, 3.2f + 0.3f * n, steam, 2, 0.04f * n);
            for (int n = 0; n < 8 * size; n++) Slag.Throw(place + Vector3.Up, new Vector3(_plumes.Any(-9, 9), _plumes.Any(9, 17), _plumes.Any(-9, 9)), _plumes.Any(0.25f, 0.5f) * size, false);
            return;
        }
        // A crown of it flies up and out, the far pieces flat and the near ones high.
        int all = (int)(26 * size);
        for (int n = 0; n < all; n++)
        {
            float turn = n * 2.4f, flat = (n + 0.5f) / all;
            Slag.Throw(place + Vector3.Up * 1.2f, new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * Mathf.Lerp(3, 13, flat) * (0.5f + 0.5f * size) + Vector3.Up * Mathf.Lerp(17, 7, flat) * _plumes.Any(0.7f, 1.1f), (n % 3 == 0 ? _plumes.Any(0.6f, 1.0f) : _plumes.Any(0.25f, 0.5f)) * (0.4f + 0.6f * size), n % 3 == 0);
        }
        _effects.Glow(place + Vector3.Up * 3, 30 * size, new Color(1.5f, 0.6f, 0.16f), 0.4f);
        Strikes.Marks.Burn(StrikeMarks.Kind.Glass, place, 9.5f * size, now, 48);
        Strikes.Marks.Burn(StrikeMarks.Kind.Heat, place, 7.5f * size, now, 24);
        Scars.Burn(place, 7 * size, 90);
        for (int n = 0; n < (size > 0.8f ? 4 : 2); n++) _plumes.Fire(place + new Vector3(Mathf.Sin(n * 2.1f), 0, Mathf.Cos(n * 2.1f)) * 4.2f * size * (n > 0 ? 1 : 0), (2.5f - 0.3f * n) * size, 11 - 2 * n, n == 0 ? 0.55f : 0, 0.1f * n);
        Glimmers(place, 32 * size, new Color(1.0f, 0.38f, 0.09f), 22);
        LightField(place);
    }

    private void ShineSlag(NightView night) { foreach ((Vector3 place, float size) in _shining) if (night.Shows(place, size)) night.Glow(On(place), size, Molten * 0.9f); }
}
