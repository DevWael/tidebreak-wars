using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A great ship without a crew comes out of the fog, goes its way through everything, and runs up the shore. There it stays.
public sealed partial class WildView
{
    private const float Draught = 5.6f, Rests = -3.4f;           // m: how deep it swims, and where its keel is when it lies on the shore
    private const float Slows = 7;                              // seconds in which it runs up
    private static readonly Color _ghost = new(0.30f, 0.95f, 0.55f);

    private sealed class ShipLook
    {
        public Node3D Body = null!;
        public OmniLight3D Bridge = null!;
        public MultiMeshInstance3D Boxes = null!;
        public (Vector3 From, Vector3 To, float When, float Turn)[] Falls = [];
        public bool Struck;
        public float Called = -100, Foamed;
        public Vector3 Ahead;
    }

    /// <summary>Something that is heard at a place: the horn, and the moment in which it strikes.</summary>
    public event Action<string, Vector3>? Heard;

    /// <summary>White water at a place: how wide, and for how many seconds.</summary>
    public event Action<Vector3, float, float>? Foams;

    private void DrawShip(Seen seen, float now, float level)
    {
        ShipLook look = seen.Ship ??= MakeShip(seen);
        float since = now - seen.From, sails = WildPlan.HullSails, comes = Mathf.SmoothStep(seen.Told + 1, seen.From - 20, now);
        // Before it begins it drifts nearer from outside of the map, slowly.
        float tick = now * Tide.TicksPerSecond;
        (Vector3 bow, Vector3 stern) = HullAt(seen.One, tick);
        Vector3 ahead = bow - stern;
        ahead.Y = 0;
        ahead = ahead.Normalized();
        if (since < 0) { Vector3 back = ahead * since * 2.1f; bow += back; stern += back; }
        look.Ahead = look.Ahead == default || Math.Abs(since - sails) < 0.1f ? ahead : look.Ahead.Slerp(ahead, 0.08f).Normalized();
        float up = Mathf.SmoothStep(sails - Slows, sails + 0.6f, since), roll = Mathf.Sin(now * 0.55f) * 0.045f, pitch = Mathf.Sin(now * 0.41f + 1) * 0.016f;
        float shudder = since > sails ? Mathf.Exp(-(since - sails) / 1.6f) * Mathf.Sin(since * 17) : 0;
        Vector3 middle = (bow + stern) / 2;
        middle.Y = Mathf.Lerp(level - Draught + 0.35f * Mathf.Sin(now * 0.7f), Rests, up);
        var turned = Basis.LookingAt(-look.Ahead, Vector3.Up) * new Basis(Vector3.Forward, Mathf.Lerp(roll, 0.105f, up) + 0.012f * shudder) * new Basis(Vector3.Right, Mathf.Lerp(pitch, -0.026f, up) + 0.006f * shudder);
        look.Body.Transform = new Transform3D(turned, middle);
        seen.Heart = middle with { Y = level };
        bool gone = since > sails + 40;
        Vector3 Of(float x, float y, float z) => look.Body.Transform * new Vector3(x, y, z);

        // Nobody is on the bridge, but there is light.
        float flickers = Luck((int)(now * 9), 0.37f) < 0.12f ? 0.25f : 1, glows = (gone ? 0.35f : 1) * flickers * comes;
        look.Bridge.LightEnergy = 4.5f * glows;
        _puffs.Put(WildPuffs.Kind.Light, Of(-2, 26, -30), 11, _ghost * 0.55f * glows, 0, 0);
        if (since < sails + 6 && now % 2.4f < 0.5f) _puffs.Put(WildPuffs.Kind.Light, Of(0.7f, 34, -36.6f), 6, new Color(1.7f, 0.12f, 0.06f) * comes, 0, 0);
        // Fog goes with it, and lies thick before it shows itself.
        float fog = comes * Mathf.SmoothStep(sails + 25, sails - 6, since), thick = 0.17f + 0.38f * Mathf.SmoothStep(22, -14, since);
        for (int n = 0, all = Some(210); n < all && fog > 0.01f; n++)
        {
            float life = 13 + 6 * Chance(n, 20), age = (now / life + Chance(n, 61)) % 1, side = (Chance(n, 35) - 0.5f) * 2, along = Chance(n, 83) * 170 - 95 - 26 * age;
            Vector3 at = middle + look.Ahead * along + new Vector3(look.Ahead.Z, 0, -look.Ahead.X) * side * (22 + 34 * Math.Abs(side)) * (0.8f + 0.5f * age);
            at.Y = level + 1 + 6 * Chance(n, 47) * (0.4f + age);
            Color grey = new Color(0.66f, 0.72f, 0.71f).Lerp(_ghost * 0.75f, 0.16f + 0.12f * Chance(n, 10));
            _ash.Cloud(at, 9 + 15 * age, grey with { A = thick * fog * Mathf.SmoothStep(0, 0.2f, age) * Mathf.SmoothStep(1, 0.5f, age) }, Chance(n, 40), n + now * 0.05f, 0, 0.06f);
        }
        float speed = since < 0 ? 0.35f : 1 - up;
        // The water that the bow throws aside, and later the sand and the stones.
        for (int n = 0, all = Some(150); n < all && speed > 0.02f; n++)
        {
            float life = 1.7f + 1.2f * Chance(n, 30), age = (now / life + Chance(n, 17)) % 1, side = n % 2 == 0 ? 1 : -1;
            Vector3 at = Of(side * (1.5f + 13 * age), 0, 55 - 26 * age * (0.6f + Chance(n, 90)));
            float bed = _terrain.Land.HeightAt(at.X, at.Z), dry = Mathf.SmoothStep(level - 0.4f, level + 0.3f, bed);
            at.Y = Math.Max(bed, level) + 0.6f + 7 * age * (1 - age) * (0.6f + Chance(n, 70)) * (1 + dry);
            _ash.Cloud(at, 1.6f + 4.2f * age, new Color(0.86f, 0.91f, 0.92f).Lerp(new Color(0.42f, 0.36f, 0.27f), dry) with { A = 0.72f * speed * Mathf.SmoothStep(0, 0.12f, age) * Mathf.SmoothStep(1, 0.3f, age) }, Chance(n, 50), n, 0, 0.5f);
        }
        if (since < sails && now - look.Foamed is > 0.22f or < -1)
        {
            look.Foamed = now;
            Vector3 tail = Of(0, 0, -52);
            if (_terrain.Land.HeightAt(tail.X, tail.Z) < level - 0.5f) { Foams?.Invoke(tail with { Y = level }, 7.5f, 7); Foams?.Invoke(Of(0, 0, 40) with { Y = level }, 8, 3); }
        }
        // It strikes: sand and spray stand higher than its deck, plates spark, and the boxes go over the side.
        float struck = since - sails;
        if (struck is > 0 and < 9)
        {
            for (int n = 0, all = Some(190); n < all; n++)
            {
                float when = 1.6f * Chance(n, 31), age = (struck - when) / (2.6f + 3.5f * Chance(n, 53));
                if (age is <= 0 or >= 1) continue;
                float side = n % 2 == 0 ? 1 : -1, rise = (10 + 20 * Chance(n, 71)) * (1 - (1 - age) * (1 - age));
                Vector3 at = Of(side * (6 + 22 * age * Chance(n, 13)), 0, 58 - 62 * Chance(n, 97) + 12 * age);
                at.Y = Math.Max(_terrain.Land.HeightAt(at.X, at.Z), level) + 1 + rise * (1 - 0.6f * age);
                _ash.Cloud(at, 3 + 10 * age, new Color(0.45f, 0.39f, 0.30f).Lerp(new Color(0.85f, 0.89f, 0.90f), n % 3 == 0 ? 0.9f : 0.1f * Chance(n, 20)) with { A = 0.72f * Mathf.SmoothStep(0, 0.05f, age) * Mathf.SmoothStep(1, 0.2f, age) }, Chance(n, 40), n, 0, 0.7f);
            }
            for (int n = 0, all = Some(120); n < all && struck < 3; n++)
            {
                float life = 0.5f + 0.6f * Chance(n, 40), age = (struck / life + Chance(n, 90)) % 1, side = n % 2 == 0 ? 1 : -1;
                Vector3 way = turned * new Vector3(side * (4 + 8 * Chance(n, 60)), 7 * Chance(n, 80), -9), at = Of(side * 9.4f, 6.5f + 2 * Chance(n, 20), 46 - 60 * Chance(n, 70)) + way * age * life + Vector3.Down * 7 * age * age;
                _puffs.Put(WildPuffs.Kind.Spark, at, 0.2f, new Color(2.3f, 1.3f, 0.45f), age, 0, 0, way * 0.05f);
            }
        }
        if (struck > 0 && !look.Struck)
        {
            look.Struck = true;
            foreach (int cell in seen.One.Cells.Where((_, n) => n % 9 == 0)) _terrain.Scenery?.Fell(new Vector3(cell % _map.Width * 2 + 1, 0, cell / _map.Width * 2 + 1), 7, false, 0.4f);
            if (struck < 2) Heard?.Invoke("aground", bow);
        }
        // Its boiler smokes on for the rest of the match.
        for (int n = 0, all = Some(26); n < all; n++)
        {
            float age = (now / 9 + Chance(n, 70)) % 1;
            Vector3 at = Of(0, 26, -51.5f) + new Vector3(16 * age * age, 17 * age, 7 * age * age);
            _ash.Cloud(at, 1.6f + 5.5f * age, new Color(0.16f, 0.17f, 0.16f, 0.55f * comes * Mathf.SmoothStep(0, 0.1f, age) * Mathf.SmoothStep(1, 0.3f, age)), Chance(n, 40), n, 0, 0.6f);
        }
        Tumble(look, struck);
        // The horn: far away at first, and for the last time shortly before it strikes.
        if (since < sails - 4 && now - look.Called is > 17 or < -1) { look.Called = now; if (now < seen.Told + 3 || now > seen.Told + 4) Heard?.Invoke("foghorn", bow); }
    }

    /// <summary>From 0 to 1, always the same for the same two numbers, and without any pattern.</summary>
    private static float Chance(int n, int salt)
    {
        uint h = (uint)n * 374761393u ^ (uint)salt * 668265263u;
        h = (h ^ h >> 13) * 1274126177u;
        return ((h ^ h >> 16) & 0xFFFF) / 65536f;
    }

    /// <summary>Bow and stern between two ticks.</summary>
    private static (Vector3 Bow, Vector3 Stern) HullAt(Upheaval one, float tick)
    {
        (int ax, int ay, int bx, int by) = one.Hull((int)tick);
        (int cx, int cy, int dx, int dy) = one.Hull((int)tick + 1);
        float part = tick - (int)tick;
        return (new Vector3(Mathf.Lerp(ax, cx, part), 0, Mathf.Lerp(ay, cy, part)) / 1000, new Vector3(Mathf.Lerp(bx, dx, part), 0, Mathf.Lerp(by, dy, part)) / 1000);
    }

    /// <summary>Containers slide from the deck when it strikes, fall, and lie beside the hull.</summary>
    private static void Tumble(ShipLook look, float struck)
    {
        look.Boxes.Visible = struck > 0;
        if (struck <= 0) return;
        for (int n = 0; n < look.Falls.Length; n++)
        {
            (Vector3 from, Vector3 to, float when, float turn) = look.Falls[n];
            float part = Mathf.Clamp((struck - when) / 1.5f, 0, 1);
            Vector3 at = from.Lerp(to, part);
            at.Y = Mathf.Lerp(from.Y, to.Y, part * part) + 1.5f * Mathf.Sin(part * Mathf.Pi);
            var basis = new Basis(new Vector3(0.7f, 0.2f, 0.7f).Normalized(), part * (Mathf.Pi * (1 + n % 2))) * new Basis(Vector3.Up, turn);
            if (part >= 1) basis = new Basis(Vector3.Up, turn) * new Basis(Vector3.Forward, 0.12f * (n % 3 - 1));
            look.Boxes.Multimesh.SetInstanceTransform(n, new Transform3D(basis, at));
        }
    }

    private ShipLook MakeShip(Seen seen)
    {
        var look = new ShipLook { Body = new Node3D(), Bridge = new OmniLight3D { Position = new Vector3(-2, 27, -24), OmniRange = 46, OmniAttenuation = 1.2f, LightColor = _ghost, LightEnergy = 0 } };
        AddChild(look.Body);
        ShipModel.Put(look.Body);
        look.Body.AddChild(look.Bridge);
        (Vector3 bow, Vector3 stern) = HullAt(seen.One, seen.One.Until);
        Vector3 ahead = (bow - stern).Normalized(), aside = new(ahead.Z, 0, -ahead.X);
        look.Falls = [.. Enumerable.Range(0, 11).Select(n =>
        {
            float side = n % 3 == 0 ? -1 : 1, along = 14 + 6.5f * n % 47 + 3 * Chance(n, 40), off = 12.2f + 4.5f * Chance(n, 70);
            Vector3 from = bow - ahead * along + aside * side * 7, to = bow - ahead * (along - 3 * Chance(n, 20)) + aside * side * off;
            from.Y = 13;
            to.Y = _terrain.Land.HeightAt(to.X, to.Z) + 0.9f;
            return (from, to, 0.2f + 1.7f * Chance(n, 90), Mathf.Tau * Chance(n, 55));
        })];
        Color[] colours = [new("8c3b26"), new("b98a2f"), new("3f6b58"), new("39556e"), new("b9b19a")];
        var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new BoxMesh { Size = new Vector3(6.1f, 2.6f, 2.5f) }, InstanceCount = look.Falls.Length };
        for (int n = 0; n < look.Falls.Length; n++) many.SetInstanceColor(n, colours[n % colours.Length]);
        AddChild(look.Boxes = new MultiMeshInstance3D { Multimesh = many, MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.85f }, Visible = false });
        return look;
    }
}
