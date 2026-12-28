using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a condition looks like, and domes. The shots of the big arsenal: see Effects.Special.cs.
public partial class Effects
{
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
