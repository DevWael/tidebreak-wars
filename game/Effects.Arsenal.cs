using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The shots of the big arsenal: lightning, flames, cold, a mortar, fireworks, and what a condition looks like.
public partial class Effects
{
    private static readonly Color Violet = new(0.26f, 0.30f, 1.5f), Ice = new(0.62f, 0.84f, 1f, 0.55f), Azure = new(0.35f, 0.75f, 1.5f);
    private static readonly Color[] Festive = [new(1.9f, 0.35f, 0.25f), new(1.9f, 1.3f, 0.3f), new(0.3f, 1.7f, 0.6f), new(0.5f, 0.8f, 2f), new(1.6f, 0.5f, 1.7f)];

    /// <summary>What leaves the barrel, when the weapon is not one of the usual kinds.</summary>
    private bool ShotOfArsenal(Weapon gun, Vector3 from, Vector3 way, float length)
    {
        switch (gun.Flight)
        {
            case Flight.Lightning: Lightning(from, from + way * length, 1); return true;
            case Flight.Flame when gun.DamageType == DamageType.Fire: Jet(from, way, length, Kind.Fire, Colors.White); return true;
            case Flight.Flame: Jet(from, way, length, Kind.Smoke, Ice); return true;
            case Flight.Lob:
                // The whole pit goes up in smoke.
                Add(Kind.Light, from + Vector3.Up * 3, Vector3.Zero, 13, 0, 0.30f, Warm);
                Vector3 steep = (way + Vector3.Up * 2.4f).Normalized();
                Add(Kind.Flash, from, steep * 13, 3.2f, 0, 0.16f, Warm);
                for (int n = 0; n < 6; n++) Add(Kind.Fire, from + steep * n, steep * (9 + 3 * n) + Around(2), 1.2f, 2.2f, Any(0.25f, 0.5f), Colors.White);
                for (int n = 0; n < 9; n++) Add(Kind.Smoke, from + steep * n * 0.8f, steep * (5 + 2.4f * n) + Around(3), 1.4f, 2.6f, Any(1.6f, 3), Haze);
                for (int n = 0; n < 12; n++) Add(Kind.Smoke, from + Vector3.Down * 2, new Vector3(Mathf.Sin(n * Mathf.Tau / 12), 0.1f, Mathf.Cos(n * Mathf.Tau / 12)) * Any(11, 16), 1.2f, 2.4f, Any(0.8f, 1.4f), Dust);
                return true;
        }
        if (gun.Puts?.Look != ConditionLook.Sparks) return false;
        // A pulse has no shell: rings of light run along the way to where it lands.
        for (int n = 0; n < 3; n++) Add(Kind.Light, from, way * length * 2.4f, 1.8f + n * 0.7f, 3, 0.5f, Azure * 0.8f, n * 0.06f);
        Add(Kind.Light, from, Vector3.Zero, 6, 0, 0.3f, Azure);
        return true;
    }

    private bool ImpactOfArsenal(Weapon gun, Vector3 place, bool onWater)
    {
        if (gun.Puts?.Look == ConditionLook.Sparks)
        {
            float wide = gun.Blast / 1000f;
            Add(Kind.Light, place, Vector3.Zero, wide * 1.2f, 0, 0.35f, Azure);
            for (int n = 0; n < 26; n++) Add(Kind.Light, place, new Vector3(Mathf.Sin(n * Mathf.Tau / 26), 0.05f, Mathf.Cos(n * Mathf.Tau / 26)) * wide * 2.6f, 0.8f, 0.8f, 0.7f, Azure);
            for (int n = 0; n < 3; n++) Lightning(place, place + new Vector3(Any(-1, 1), Any(0, 0.3f), Any(-1, 1)) * wide, 0.5f);
            return true;
        }
        if (gun.Id != "firework-rockets") return false;
        Color colour = Festive[_random.Next(Festive.Length)];
        Vector3 high = place + Vector3.Up * Any(0.5f, 3);
        Add(Kind.Light, high, Vector3.Zero, 4.5f, 1, 0.3f, colour * 0.45f);
        for (int n = 0; n < 14; n++) Add(Kind.Spark, high, Around(1).Normalized() * Any(9, 15) + Vector3.Up * 5, 0.12f, 0, Any(0.5f, 1), colour);
        for (int n = 0; n < 9; n++) Add(Kind.Light, high, Around(1).Normalized() * Any(7, 11) + Vector3.Up * 3, 1.3f, 0.4f, Any(0.5f, 0.8f), colour);
        if (onWater) Splash(place, 0.7f); else Add(Kind.Smoke, place, Vector3.Up * 2, 0.8f, 1.5f, Any(0.7f, 1.3f), Haze with { A = 0.5f });
        return true;
    }

    /// <summary>A crooked line that is there at once, twice, each time another one.</summary>
    /// <param name="strength">1 for a strike, less for a small one.</param>
    public void Lightning(Vector3 from, Vector3 to, float strength, int times = 2)
    {
        Vector3 way = to - from;
        float length = way.Length();
        if (length < 0.2f) return;
        int parts = Math.Clamp((int)(length / 3.2f), 3, 18);
        for (int time = 0; time < times; time++)
        {
            Vector3 last = from;
            for (int n = 1; n <= parts; n++)
            {
                float part = n / (float)parts, loose = Math.Min(2.4f, length * 0.07f) * 4 * part * (1 - part) + 0.25f;
                Vector3 next = n == parts ? to : from + way * part + new Vector3(Any(-1, 1), Any(-1, 1), Any(-1, 1)) * loose;
                Add(Kind.Bolt, last, (next - last) * 1.02f, 0.85f * strength, -1, 0.14f, Violet, time * 0.11f);
                // Side branches that end in the air.
                if (strength > 0.8f && n < parts && _random.NextSingle() < 0.22f) Add(Kind.Bolt, next, way / length * Any(1, 3) + Around(2.4f), 0.4f, -1, 0.10f, Violet, time * 0.10f);
                last = next;
            }
        }
        Add(Kind.Light, from, Vector3.Zero, 4 * strength, 0, 0.22f, Violet * 0.7f);
        Add(Kind.Light, to, Vector3.Zero, 4.5f * strength, 0, 0.26f, Violet * 0.8f);
        Sparks(to, (int)(6 * strength), 8, new Color(0.9f, 1, 1.9f));
    }

    /// <summary>Fire or cold out of a nozzle, for half a second.</summary>
    private void Jet(Vector3 from, Vector3 way, float length, Kind kind, Color colour)
    {
        const float life = 0.75f;
        float speed = length * 1.6f / (1 - Mathf.Exp(-1.6f * life));
        for (int n = 0; n < 26; n++)
        {
            float wait = n * 0.0195f;
            Vector3 aim = (way + new Vector3(Any(-0.05f, 0.05f), Any(-0.02f, 0.05f), Any(-0.05f, 0.05f))) * speed * Any(0.75f, 1.02f);
            Add(kind, from + way * Any(0, 1.5f), aim, kind == Kind.Fire ? 0.7f : 0.6f, 3.4f, life * Any(0.8f, 1.1f), colour, wait);
        }
        Add(Kind.Light, from + way * length * 0.4f, way * length * 0.6f, kind == Kind.Fire ? 6 : 4, 0, 0.5f, kind == Kind.Fire ? Warm * 0.7f : Azure * 0.35f);
        if (kind != Kind.Fire) for (int n = 0; n < 5; n++) Add(Kind.Spark, from, way * speed * 0.7f + Around(3), 0.06f, 0, Any(0.4f, 0.8f), new Color(1.2f, 1.6f, 2f), n * 0.1f);
    }

    /// <summary>Cold air that falls from something that freezes. Call it every frame.</summary>
    public void Freeze(Vector3 place, float amount, float delta)
    {
        if (_random.NextSingle() < delta * 9 * amount) Add(Kind.Smoke, place + Around(1.8f), Vector3.Down * 1.5f, 0.6f, 1.1f, Any(0.6f, 1.1f), Ice with { A = 0.45f });
    }

    /// <summary>Salt in the air. Call it every frame.</summary>
    public void Salted(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 5) Add(Kind.Smoke, place + Around(1.6f), Around(1), 0.5f, 1, Any(0.6f, 1), new Color(0.72f, 0.66f, 0.70f, 0.4f));
    }

    /// <summary>The ice breaks off.</summary>
    public void Thaw(Vector3 place)
    {
        Sparks(place, 10, 7, new Color(0.9f, 1.4f, 1.9f));
        for (int n = 0; n < 4; n++) Add(Kind.Smoke, place + Around(1.5f), Around(2), 0.8f, 1.4f, Any(0.6f, 1), Ice);
    }

    /// <summary>A dome takes a shot.</summary>
    public void Swallow(Vector3 place)
    {
        Add(Kind.Light, place, Vector3.Zero, 4.5f, 2, 0.35f, Azure);
        Sparks(place, 5, 6, new Color(0.7f, 1.2f, 2f));
    }

    /// <summary>A dome breaks: its light runs down all sides.</summary>
    public void Break(Vector3 place, float radius)
    {
        for (int n = 0; n < 70; n++)
        {
            float round = n * 2.4f, high = n / 70f, flat = Mathf.Sqrt(1 - high * high);
            Vector3 way = new(Mathf.Sin(round) * flat, high * DomeModels.Flat, Mathf.Cos(round) * flat);
            Add(Kind.Spark, place + way * radius, way * 3, 0.16f, 0, Any(0.7f, 1.3f), Azure, high * 0.15f);
            if (n % 3 == 0) Add(Kind.Light, place + way * radius, way * 2, 2.5f, 0, 0.5f, Azure * 0.7f);
        }
    }
}
