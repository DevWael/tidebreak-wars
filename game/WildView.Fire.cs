using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A wood in autumn burns down: a thread of smoke, then a front of flames that runs from tree to tree, and black ground behind it.
public sealed partial class WildView
{
    private sealed class FireLook
    {
        public (Vector3 Place, float When)[] Trees = [];
        public OmniLight3D[] Lights = [];
        public Vector3 Middle;
        public float Wide, Burnt = -1, Cracked = -10;
    }

    private void DrawFire(Seen seen, float now)
    {
        FireLook look = seen.Fire ??= MakeFire(seen);
        float since = now - seen.From, before = Mathf.SmoothStep(seen.Told + 2, seen.From, now);
        Vector3 wind = seen.Wind;
        if (now < seen.Until + 90 && look.Trees.Length > 0)
        {
            // First a thread of smoke where it will begin, and a glow under the trees.
            if (since < 8)
                for (int n = 0, all = Some(60); n < all; n++)
                {
                    float age = (now / 11 + Chance(n, 3)) % 1, born = now - age * 11;
                    if (born < seen.Told || Chance(n, 8) > 0.3f + 0.7f * before) continue;
                    Vector3 at = seen.Peak + new Vector3((Chance(n, 1) - 0.5f) * 14 * before, 3 + 46 * age * (0.6f + 0.4f * before), (Chance(n, 2) - 0.5f) * 14 * before) + wind * 26 * age * age;
                    _ash.Cloud(at, (1.6f + 6.5f * age) * (0.7f + 0.8f * before), new Color(0.62f, 0.61f, 0.60f).Lerp(new Color(0.22f, 0.20f, 0.19f), before) with { A = 0.5f * Mathf.SmoothStep(0, 0.1f, age) * Mathf.SmoothStep(1, 0.3f, age) }, Chance(n, 5), n, 0.6f * before * Mathf.Exp(-age * 7), 0.7f);
                }
            if (since < 2) _puffs.Put(WildPuffs.Kind.Light, seen.Peak + Vector3.Up * 4, 6 + 12 * before, new Color(1.2f, 0.42f, 0.08f) * before * (0.7f + 0.3f * Mathf.Sin(now * 9)), 0, 0);

            // Each of these trees speaks for some around it.
            var heart = Vector3.Zero;
            int burning = 0, every = Math.Max(1, look.Trees.Length / Some(330));
            for (int n = 0; n < look.Trees.Length; n += every)
            {
                (Vector3 place, float when) = look.Trees[n];
                float age = since - when, stays = WildPlan.FireStays * (0.75f + 0.5f * Chance(n, 11));
                if (age < -1) continue;
                float strong = Mathf.SmoothStep(-0.5f, 2.2f, age) * Mathf.SmoothStep(stays, stays * 0.55f, age);
                if (strong > 0.02f)
                {
                    burning++;
                    heart += place;
                    // Tongues that lick up, tall in the front of the fire and small behind it.
                    float tall = strong * (0.55f + 0.9f * Mathf.Exp(-Math.Max(0, age - 2) / 4));
                    for (int k = 0; k < 3; k++)
                    {
                        float part = (now * (1.0f + 0.5f * Chance(n, 20 + k)) + Chance(n, 30 + k)) % 1;
                        Vector3 at = place + new Vector3((Chance(n, 40 + k) - 0.5f) * 7, 1.5f + 13 * part * tall, (Chance(n, 50 + k) - 0.5f) * 7) + wind * 5 * part;
                        _puffs.Put(WildPuffs.Kind.Fire, at, (2.5f - 1.7f * part) * (0.45f + 0.6f * tall), new Color(1.02f, 0.62f, 0.40f), 0.10f + 0.75f * part, Chance(n, 60 + k), n + k * 2 + now * 0.6f);
                    }
                    if (n / every % 4 == 0) _puffs.Put(WildPuffs.Kind.Light, place + Vector3.Up * 6, 14 * tall, new Color(0.40f, 0.115f, 0.015f) * strong, 0, 0);
                    // Embers fly ahead of it.
                    float fly = (now / 2.6f + Chance(n, 70)) % 1;
                    Vector3 way = wind * (9 + 9 * Chance(n, 71)) + new Vector3(4 * (Chance(n, 72) - 0.5f), 11 - 9 * fly, 4 * (Chance(n, 73) - 0.5f));
                    _puffs.Put(WildPuffs.Kind.Spark, place + Vector3.Up * 5 + way * fly * 2.2f, 0.17f, new Color(2.4f, 0.95f, 0.22f) * strong, fly, 0, 0, way * 0.05f);
                }
                // Smoke: black over the flames, thin and grey from what is left.
                float smokes = Math.Max(strong, 0.20f * Mathf.SmoothStep(0, 3, age) * Mathf.SmoothStep(stays + 75, stays, age));
                if (smokes < 0.03f || n / every % 3 != 0 && strong < 0.02f) continue;
                float life = 7 + 3 * Chance(n, 80), old = (now / life + Chance(n, 81)) % 1;
                if (since - old * life < when - 1) continue;
                Vector3 up = place + new Vector3((Chance(n, 82) - 0.5f) * 9, 7 * strong + (20 + 58 * strong) * old, (Chance(n, 83) - 0.5f) * 9) + wind * (14 + 60 * old) * old;
                Color dark = new Color(0.075f, 0.062f, 0.055f).Lerp(new Color(0.36f, 0.34f, 0.33f), Mathf.Clamp(old * 0.9f + 0.6f * (1 - strong), 0, 1));
                _ash.Cloud(up, 4.0f + 15 * old * (0.35f + 0.65f * strong), dark with { A = 0.93f * smokes * Mathf.SmoothStep(0, 0.07f, old) * Mathf.SmoothStep(1, 0.45f, old) }, Chance(n, 84), n + now * 0.1f, strong * Mathf.Exp(-old * 5), 0.75f);
            }
            if (burning > 0) seen.Heart = heart / burning;
            // The light of the front on the trees that still stand.
            for (int k = 0; k < look.Lights.Length; k++)
            {
                float there = burning > 0 ? Math.Min(1, burning / 12f) : since < 0 ? 0.25f * before : 0;
                look.Lights[k].Visible = there > 0.01f;
                if (there <= 0.01f) continue;
                Vector3 to = burning > 0 ? seen.Heart : seen.Peak;
                look.Lights[k].Position = to + new Vector3(wind.Z, 0, -wind.X) * (k - 0.5f) * 52 + Vector3.Up * 13;
                look.Lights[k].LightEnergy = 5.5f * there * (0.84f + 0.16f * Mathf.Sin(now * 8.1f + k * 3) * Mathf.Sin(now * 4.7f + k));
            }
            if (burning > 0 && now - look.Cracked is > 2.3f or < -1) { look.Cracked = now; Heard?.Invoke("flame", seen.Heart); }
        }
        // Somebody loads a match in which it is long over: the wood lies there already.
        if (since > WildPlan.FireRuns + 12 && look.Burnt < 0)
        {
            foreach ((Vector3 place, float _) in look.Trees) if (Chance((int)(place.X * 31 + place.Z), 5) < 0.35f) _terrain.Scenery?.Lay(place, 5.5f);
            look.Burnt = since;
        }
        // The trees fall one after the other, a little after the flames have got to them.
        if (since < 0 || look.Burnt > WildPlan.FireRuns + 6) return;
        foreach ((Vector3 place, float when) in look.Trees)
            if (when + 4 <= since && when + 4 > look.Burnt && Chance((int)(place.X * 31 + place.Z), 5) < 0.35f) _terrain.Scenery?.Fell(place, 5.5f, true, 1.5f);
        look.Burnt = since;
    }

    private FireLook MakeFire(Seen seen)
    {
        Upheaval one = seen.One;
        Vector3 Ground(float x, float z) => new(x, _terrain.Land.HeightAt(x, z), z);
        var look = new FireLook { Trees = [.. one.Cells.Select((c, n) => (Ground(c % _map.Width * 2 + 1, c / _map.Width * 2 + 1), one.When[n] / (float)Tide.TicksPerSecond)).OrderBy(t => Chance((int)(t.Item1.X * 7 + t.Item1.Z * 1999), 1))] };
        look.Middle = look.Trees.Length == 0 ? seen.Peak : look.Trees.Aggregate(Vector3.Zero, (sum, t) => sum + t.Place) / look.Trees.Length;
        look.Wide = look.Trees.Length == 0 ? 0 : look.Trees.Max(t => t.Place.DistanceTo(look.Middle));
        look.Lights = [.. Enumerable.Range(0, 2).Select(_ => new OmniLight3D { OmniRange = 78, OmniAttenuation = 1.1f, LightColor = new Color(1, 0.42f, 0.11f), LightEnergy = 0, Visible = false })];
        foreach (OmniLight3D light in look.Lights) AddChild(light);
        return look;
    }
}
