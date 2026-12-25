using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Ash Storm: volcanic ash as high as a tower turns around itself and wanders over the map. Nobody sees into it.</summary>
public sealed partial class AshStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private readonly PuffCloud _cloud = new(260, 11, terrain.Land);
    private float _blown;

    public override void _Ready() => AddChild(_cloud);

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = 0;
        Opens = !over;
        if (over && strike.Done == 0) return false;
        Power power = strike.Power;
        float since = at.Now - Seconds(strike.Start + power.Warning), lasts = Seconds(power.Lasts), length = power.Length / 1000f, wide = power.Outer / 1000f;
        float run = Mathf.Clamp(since * power.Speed * Tide.TicksPerSecond / 1000f, 0, length), risen = Mathf.SmoothStep(-6, 1, since), thick = Mathf.SmoothStep(-6, -1, since) * Mathf.SmoothStep(lasts + 5, lasts - 1, since);
        Vector3 from = strike.Places[0], way = ((strike.Places[1] - from) with { Y = 0 }).Normalized(), middle = from + way * run;
        float ground = Math.Max(Terrain.Land.HeightAt(middle.X, middle.Z), at.Level), high = 34 * risen;
        float now = at.Now;
        _cloud.Show(at.Camera.GlobalPosition, now * 1.6f, p =>
        {
            // More of it near the ground and at the edge. It leans forward, and its foot is a rolling wall.
            float up = p.C * p.C, reach = wide * (0.25f + 0.75f * Mathf.Sqrt(p.B)) * (0.82f + 0.30f * up), turn = p.A * Mathf.Tau + now * (0.9f - 0.35f * p.B);
            Vector3 place = new Vector3(middle.X + Mathf.Cos(turn) * reach, ground + 2.5f + up * high + 1.8f * Mathf.Sin(now * 1.3f + p.D * 20), middle.Z + Mathf.Sin(turn) * reach) + way * up * 9;
            Color ash = new Color(0.030f, 0.027f, 0.026f).Lerp(new Color(0.150f, 0.138f, 0.132f), Mathf.Clamp(0.25f + up * 0.9f + 0.3f * (p.D - 0.5f), 0, 1));
            return (place, (9.5f + 7 * p.D) * (0.6f + 0.4f * risen), ash with { A = 0.52f * thick });
        });
        // Ash runs over the ground in front of it.
        if (thick > 0.3f)
            for (_blown += at.Delta * 45; _blown > 1; _blown--)
            {
                float turn = GD.Randf() * Mathf.Tau;
                Vector3 place = middle + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * wide * (0.9f + 0.25f * GD.Randf());
                place.Y = Math.Max(Terrain.Land.HeightAt(place.X, place.Z), at.Level) + 0.8f;
                Effects.Blow(place, new Vector3(-Mathf.Sin(turn), 0.05f, Mathf.Cos(turn)) * 16 + way * 9);
            }
        float inside = Mathf.Clamp(1.3f - (at.Focus with { Y = 0 }).DistanceTo(middle with { Y = 0 }) / wide, 0, 1) * thick;
        Shake = 0.25f * inside;
        Hush = 0.5f * inside;
        Hum("sandstorm", middle with { Y = ground + 4 }, thick, 4, at);
        return !over || since < lasts + 5;
    }
}
