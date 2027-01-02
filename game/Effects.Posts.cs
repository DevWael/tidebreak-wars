using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a gun of a base does besides its shot: dust out of the ground and the walls, its light on them, cases, and smoke out of a hot barrel. docs/strongholds.md
public partial class Effects
{
    /// <param name="half">Half of its ground along x, in m, and along z.</param>
    /// <param name="breech">Where the empty case comes out.</param>
    public void Thunder(Vector3 place, float half, float deep, Vector3 muzzle, Vector3 way, float might, Weapon gun, bool brass, Vector3 breech)
    {
        if (!InView(place)) return;
        bool wet = Wet(place);
        Color hot = Dress.Of(brass ? "soviet" : "nato").Hot; // no text
        // Its light falls on the ground before it and on its own walls.
        Add(Kind.Glow, (place + way with { Y = 0 } * (half + 3)) with { Y = Bottom(place) + 0.3f }, Vector3.Zero, 9 + 5 * might, 0, 0.18f, hot * 0.34f);
        Add(Kind.Light, muzzle - way * 2.2f, Vector3.Zero, 4.6f * might, 0, 0.14f, hot * 0.28f);
        if (gun.Flight is Flight.Shell or Flight.Lob or Flight.Rocket or Flight.Missile && !wet)
        {
            // The blow goes through the house into the ground: dust jumps up along all of its foot, most of it behind.
            Color dust = DustOf(place) with { A = 0.42f };
            for (int n = 0, all = Some((int)(7 + 5 * might)); n < all; n++)
            {
                float angle = (n + _random.NextSingle()) * Mathf.Tau / all;
                var out_ = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 foot = place + out_ * new Vector3(half + 0.3f, 0, deep + 0.3f);
                foot.Y = Bottom(foot);
                Add(Kind.Smoke, foot + Vector3.Up * 0.3f, out_ * Any(2.2f, 4.2f) * might + Vector3.Up * Any(0.3f, 1.1f) - way with { Y = 0 } * 1.3f, 0.55f * might, 1.9f * might, Any(0.7f, 1.3f), dust, 0.03f, foot.Y, 3, 0.25f);
            }
        }
        if (gun.Flight is Flight.Shell && gun.DamageType != DamageType.Energy || gun.Flight == Flight.Bolt && gun.DamageType != DamageType.Energy)
        {
            Vector3 side = new Vector3(way.Z, 0, -way.X).Normalized();
            float gap = gun.Spacing / (float)Tide.TicksPerSecond;
            for (int n = 0; n < Math.Min(4, gun.Volley); n++) Case(breech - way * 0.4f, side * (n % 2 == 0 ? 1 : -1), 0.17f + 0.20f * might, n * gap + (gun.Volley > 1 ? 0.05f : 0.45f));
            // Smoke comes out of the breech too, when it is opened.
            if (gun.Volley == 1) for (int n = 0; n < Some(3); n++) Add(Kind.Smoke, breech - way, -way * Any(0.8f, 2) + Vector3.Up * Any(0.6f, 1.4f), 0.35f, 1.1f, Any(0.8f, 1.4f), new Color(0.72f, 0.72f, 0.70f, 0.34f), 0.42f, brake: 2.6f);
        }
    }

    /// <summary>A thin thread out of a hot barrel.</summary>
    public void BarrelSmoke(Vector3 mouth, float heat, float delta)
    {
        if (_random.NextSingle() > delta * (2 + 9 * heat)) return;
        Add(Kind.Smoke, mouth + Around(0.08f), Vector3.Up * Any(0.7f, 1.3f) + Around(0.15f), 0.16f, 0.50f + 0.5f * heat, Any(1.0f, 1.9f), new Color(0.74f, 0.74f, 0.73f, 0.16f + 0.22f * heat), brake: 0.6f);
    }

    /// <summary>Dust falls out of the joints of a wall when a great gun fires beside it.</summary>
    public void Crumbs(Vector3 place, float much)
    {
        for (int n = 0, all = Some(2); n < all; n++) Add(Kind.Smoke, place + new Vector3(Any(-1.8f, 1.8f), Any(-0.8f, 0.3f), Any(-0.9f, 0.9f)), Vector3.Down * Any(0.5f, 1.4f) + Around(0.5f), 0.35f, 1.0f * much, Any(0.6f, 1.1f), Dust with { A = 0.30f }, 0.05f);
    }
}
