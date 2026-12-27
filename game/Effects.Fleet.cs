using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the weapons of the ships look like.
public partial class Effects
{
    private static readonly Color Magnesium = new(1.9f, 1.75f, 1.35f);

    /// <summary>Weapons of ships that look like no other. Returns whether it has drawn the shot.</summary>
    private bool ShotOfFleet(Weapon gun, Vector3 from, Vector3 way, float length)
    {
        Vector3 side = new Vector3(way.Z, 0, -way.X).Normalized();
        switch (gun.Id)
        {
            case "bristle-guns":
                // Many barrels at once, from all over the dome, and they meet at the target.
                for (int n = 0; n < 12; n++)
                {
                    Vector3 start = from + side * Any(-2.6f, 2.6f) + Vector3.Up * Any(-1.4f, 0.8f), end = from + way * length + Around(2.6f);
                    float wait = Any(0, 0.7f);
                    Add(Kind.Tracer, start, end - start, 0.07f, 0, TracerLife * 0.9f, new Color(1.2f, 0.75f, 0.28f), wait);
                    Add(Kind.Flash, start, (end - start).Normalized() * 1.5f, 0.35f, 0, 0.06f, Warm, wait);
                }
                Add(Kind.Light, from, Vector3.Zero, 4.5f, 0, 0.7f, Warm * 0.35f);
                return true;
            case "swell-guns":
                // Four long guns, one after another. The smoke rolls over the bow.
                for (int n = 0; n < gun.Volley; n++)
                {
                    float wait = n * gun.Spacing / 20f;
                    Vector3 end = from + side * (n - (gun.Volley - 1) / 2f) * 1.2f;
                    Add(Kind.Flash, end, way * 7, 2.1f, 0, 0.13f, Warm, wait);
                    Add(Kind.Light, end + way * 2, Vector3.Zero, 10, 0, 0.16f, Warm * 0.5f, wait);
                    for (int puff = 0; puff < 6; puff++) Add(Kind.Smoke, end + way * puff, way * (4 + 5 * puff) + Around(1.2f), 0.9f + 0.3f * puff, 2.2f, Any(1.1f, 2), Haze, wait);
                }
                return true;
            case "depth-charges":
                Add(Kind.Flash, from, Vector3.Up * 2 + way, 0.8f, 0, 0.1f, Warm);
                for (int n = 0; n < 4; n++) Add(Kind.Smoke, from, way * Any(1, 4) + Vector3.Up * Any(1, 3), 0.6f, 1.4f, Any(0.6f, 1.1f), Haze);
                return true;
        }
        return false;
    }

    /// <summary>A charge goes off under water: the sea rises in one white column.</summary>
    private bool ImpactOfFleet(Weapon gun, Vector3 place, bool onWater)
    {
        if (gun.Id != "depth-charges" || !onWater) return false;
        Splash(place, 2.2f);
        for (int n = 0; n < 10; n++) Add(Kind.Spray, place + Around(0.8f), Vector3.Up * Any(9, 19) + Around(1.5f), Any(0.8f, 1.4f), 1.3f, Any(0.8f, 1.5f), Foam);
        return true;
    }

    /// <summary>A star shell on its way up. Call it every frame.</summary>
    public void FlareRises(Vector3 place, float delta)
    {
        Add(Kind.Light, place, Vector3.Zero, 2, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * 0.7f);
        if (_random.NextSingle() < delta * 40) Add(Kind.Smoke, place, Around(0.4f), 0.35f, 1, Any(0.8f, 1.5f), Haze with { A = 0.5f });
    }

    /// <summary>It burns in the air and makes the ground below bright. Call it every frame.</summary>
    public void FlareBurns(Vector3 lamp, Vector3 ground, float strength, float delta)
    {
        float flickers = strength * Any(0.85f, 1.1f);
        Add(Kind.Light, lamp, Vector3.Zero, 3.2f, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * flickers);
        Add(Kind.Light, lamp, Vector3.Zero, 12, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * 0.22f * flickers);
        Add(Kind.Light, ground + Vector3.Up * 2, Vector3.Zero, 24, 0, Math.Max(0.05f, delta * 1.5f), Magnesium * 0.07f * flickers);
        if (_random.NextSingle() < delta * 9) Add(Kind.Smoke, lamp + Vector3.Up, Vector3.Up * 2 + Around(0.5f), 0.5f, 1.2f, Any(1.2f, 2), Haze with { A = 0.35f });
        if (_random.NextSingle() < delta * 14) Add(Kind.Spark, lamp, Vector3.Down * 3 + Around(1.5f), 0.08f, 0, Any(0.4f, 0.9f), Magnesium);
    }
}
