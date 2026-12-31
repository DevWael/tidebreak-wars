using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Ash Storm: volcanic ash as high as a tower turns around itself and wanders over the map. Nobody sees into it.</summary>
public sealed partial class AshStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private readonly PuffCloud _cloud = new(260, 11, terrain.Land);
    private float _blown, _strewn, _sparked;
    private int _burst = -1;
    private float _jolt = -100;

    public override void _Ready() => AddChild(_cloud);

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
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
            // Three arms wind into an open eye, so that one sees it turn. It is a funnel: wide above, narrow below.
            float up = p.C * p.C, far = 0.16f + 0.84f * Mathf.Sqrt(p.B), reach = wide * far * (0.78f + 0.36f * up), arm = Mathf.Floor(p.A * 3) / 3, loose = p.A * 3 % 1 - 0.5f;
            float turn = (arm + loose * loose * loose * 1.25f) * Mathf.Tau - far * 3.4f + now * 1.05f, inArm = 1 - 2 * Math.Abs(loose);
            Vector3 place = new Vector3(middle.X + Mathf.Cos(turn) * reach, ground + 2.5f + up * high + 1.8f * Mathf.Sin(now * 1.3f + p.D * 20), middle.Z + Mathf.Sin(turn) * reach) + way * up * 9;
            Color ash = new Color(0.030f, 0.027f, 0.026f).Lerp(new Color(0.150f, 0.138f, 0.132f), Mathf.Clamp(0.25f + up * 0.9f + 0.3f * (p.D - 0.5f), 0, 1));
            // The arms are pale, the gaps between them black, and in the depth of the eye it still burns.
            ash = ash * (0.45f + 1.35f * inArm);
            float glow = Mathf.SmoothStep(0.62f, 0.12f, far) * (1 - 0.8f * up) + 0.35f * Mathf.SmoothStep(0.5f, 0.1f, p.C) * (1 - inArm);
            ash += new Color(1.15f, 0.27f, 0.045f) * glow * (0.75f + 0.25f * Mathf.Sin(now * 1.1f + p.D * 12));
            return (place, (9.5f + 7 * p.D) * (0.6f + 0.4f * risen), ash with { A = (0.47f + 0.17f * inArm) * thick });
        });
        // Embers fly around in it, and what falls out of it lies grey on the land behind.
        if (thick > 0.3f)
            for (_sparked += at.Delta * 26; _sparked > 1; _sparked--)
            {
                float turn = GD.Randf() * Mathf.Tau, reach = wide * (0.15f + 0.8f * GD.Randf());
                Effects.Cinder(new Vector3(middle.X + Mathf.Cos(turn) * reach, ground + 6 + GD.Randf() * high, middle.Z + Mathf.Sin(turn) * reach), new Vector3(-Mathf.Sin(turn) * 20, 7, Mathf.Cos(turn) * 20) + way * 9, 0.16f, 1.1f + GD.Randf());
            }
        if (since > 0 && !over)
            for (; _strewn < run; _strewn += 2.6f)
            {
                Vector3 place = from + way * _strewn + new Vector3(-way.Z, 0, way.X) * wide * 0.82f * (2 * GD.Randf() - 1);
                if (Terrain.Land.HeightAt(place.X, place.Z) > at.Level - 0.2f) Marks.Burn(StrikeMarks.Kind.Ash, place, 14 + 8 * GD.Randf(), at.Now, 110);
            }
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
        // Down in it something bursts again and again: the whole funnel glows red from inside, and the ground jumps.
        if (thick > 0.5f && since > 0 && !over && (int)(since / 1.9f) is var burst && burst != _burst)
        {
            (_burst, _jolt) = (burst, at.Now);
            Vector3 heart = middle + new Vector3(GD.Randf() - 0.5f, 0, GD.Randf() - 0.5f) * wide * 0.7f;
            heart.Y = Math.Max(Terrain.Land.HeightAt(heart.X, heart.Z), at.Level);
            Effects.Glow(heart + Vector3.Up * 14, 46, new Color(1.8f, 0.42f, 0.08f), 0.55f);
            Effects.Hammer(heart, 1.0f, heart.Y <= at.Level + 0.01f);
            Shock.Send(heart, burst == 0 ? 0.30f : 0.10f);
            // Its own lightning: from the rim of the funnel down to where it burst, and out over the land.
            for (int k = 0; k < 4; k++)
            {
                float turn = GD.Randf() * Mathf.Tau;
                Vector3 rim = middle + new Vector3(Mathf.Cos(turn) * wide, 0, Mathf.Sin(turn) * wide), foot = middle + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * wide * (1.15f + 0.4f * GD.Randf());
                foot.Y = Math.Max(Terrain.Land.HeightAt(foot.X, foot.Z), at.Level);
                Effects.Lightning(rim with { Y = ground + high * 0.95f }, foot + Vector3.Up * 0.5f, 1.5f, 3);
            }
            if (heart.Y > at.Level + 0.3f) Marks.Burn(StrikeMarks.Kind.Rift, heart, 24, at.Now - 3, 90);
            if (heart.Y > at.Level + 0.3f) Plumes.Fire(heart, 2.2f, 30);
        }
        Dazzle = 0.35f * inside;
        Shake = 0.25f * inside + 1.0f * inside * Mathf.Exp((_jolt - at.Now) / 0.25f);
        Hush = 0.5f * inside;
        Hum("sandstorm", middle with { Y = ground + 4 }, thick, 4, at);
        return !over || since < lasts + 5;
    }
}
