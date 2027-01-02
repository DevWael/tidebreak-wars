using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What one sees of a strike at the building that fires it: the base around it shows that it has fired, and with what.
/// Only who has the building in sight sees it: it must not betray where it stands. The missiles, the rockets, the bomber and the gun have a launch of their own. Only for the eye: docs/giants-two.md.
/// </summary>
public sealed partial class LaunchLook : Node3D
{
    private static readonly Color Cold = new("4f9dff"), Gold = new("ffb43c"), Cloud = new(0.10f, 0.12f, 0.16f, 0.95f), Black = new(0.035f, 0.030f, 0.030f, 0.95f);
    private readonly Shaft _beam, _core;
    private float _next;  // s: when the next piece comes
    private bool _begun;

    public LaunchLook(Power power)
    {
        Color colour = power.Works == Works.Beam ? Gold : Cold;
        (_beam, _core) = (new Shaft(colour, 0, 0.25f), new Shaft(colour.Lerp(Colors.White, 0.6f)));
        AddChild(_beam);
        AddChild(_core);
    }

    /// <summary>Whether a weapon needs one.</summary>
    public static bool Is(Power power) => power.Works is Works.Beam or Works.Bolts or Works.Wave or Works.Storm or Works.Swarm || power.Aim == Aim.Line;

    public void Draw(StrikeState strike, bool over, in Moment at, Plumes plumes, Effects effects)
    {
        Power power = strike.Power;
        float age = at.Now - strike.Start / (float)Tide.TicksPerSecond, until = (power.Warning + power.Lasts) / (float)Tide.TicksPerSecond;
        if (over || age < 0 || age > until || strike.Source is not { } home || !at.World.Alive[strike.From] || !at.World.Sees(home)) { _beam.Hide(); _core.Hide(); return; }
        float warning = power.Warning / (float)Tide.TicksPerSecond, left = warning - age;
        home.Y = Math.Max(home.Y, at.Level);
        if (!_begun) Begin(power.Works, home, until - age, age < 1, plumes);
        // All of them come faster as the blow comes nearer.
        bool beats = age >= _next;
        if (beats) _next = age + (left > 0 ? 0.35f + 0.10f * left : 0.9f);
        switch (power.Works)
        {
            case Works.Hits: // the dish calls its satellite
                float calls = Mathf.Clamp(age * 2, 0, 1) * Mathf.Clamp(left + 1, 0, 1) * (0.6f + 0.4f * Mathf.Cos(age * age * 0.9f));
                Beam(home + Vector3.Up * 14, 0.8f, 2.6f, calls);
                effects.Glow(home + Vector3.Up * 15, 15, new Color(0.35f, 0.7f, 1.7f) * calls, 0.05f);
                if (beats && left > 0) effects.Lightning(home + Round(plumes, 13) + Vector3.Up, home + Vector3.Up * 14, 0.7f);
                break;
            case Works.Beam: // it throws its light up to the mirrors
                float shines = Mathf.Clamp(age / 2, 0, 1) * Mathf.Clamp((until - age) / 1.5f, 0, 1) * (left > 0 ? 0.75f : 1);
                Beam(home + Vector3.Up * 24, 1.4f, 4.6f, shines);
                effects.Glow(home + Vector3.Up * 24, 26, new Color(1.7f, 1.0f, 0.3f) * shines, 0.05f);
                break;
            case Works.Bolts: // the tower feeds the cloud
                if (!beats) break;
                effects.Lightning(home + Vector3.Up * 21, home + Round(plumes, 16) + Vector3.Up * plumes.Any(48, 64), 1, 2);
                effects.Glow(home + Vector3.Up * 22, 24, new Color(0.7f, 0.9f, 1.7f), 0.25f);
                break;
            case Works.Storm: // it still burns in the smoke
                if (beats) plumes.Scatter(home + Vector3.Up * 20, 2, 11, 5, new Color(0.25f, 0.1f, 0.05f), 0.4f, 1);
                break;
        }
    }

    private void Beam(Vector3 from, float thin, float wide, float strength)
    {
        Vector3 sky = from + Vector3.Up * 420;
        _beam.Show(sky, from, wide, 0.55f * strength);
        _core.Show(sky, from, thin, 1.6f * strength);
    }

    private static Vector3 Round(Plumes plumes, float far) => new Vector3(far, 0, 0).Rotated(Vector3.Up, plumes.Any(0, Mathf.Tau));

    /// <param name="fresh">It has just been ordered. In a loaded match there is only what goes on.</param>
    private void Begin(Works works, Vector3 home, float seconds, bool fresh, Plumes plumes)
    {
        _begun = true;
        if (fresh) Shock.Send(home, 0.10f, hot: false);
        switch (works)
        {
            case Works.Bolts:
                plumes.Pillar(home + Vector3.Up * 22, 4.2f, seconds, 1, 0, 10, Cloud);
                break;
            case Works.Storm:
                plumes.Pillar(home + Vector3.Up * 20, 5.5f, seconds, 1, 0, 14, Black);
                break;
            case Works.Wave: // the gates open, and the dam stands in its own spray
                plumes.Pillar(home + Vector3.Up * 2, 4, seconds, 0.36f, 0.8f, 7, Plumes.Foam);
                if (fresh) for (int n = 0; n < 4; n++) plumes.Column(home + Round(plumes, 9), 3.4f, 0.8f + 0.25f * n);
                break;
            case Works.Swarm: // everything in it starts at once
                if (!fresh) break;
                plumes.Roll(home, 11, Plumes.Dust);
                plumes.Billow(home, 9, 9, Plumes.Dust, 0.5f);
                plumes.Roll(home, 8, Plumes.Dust, 2.5f, 18);
                break;
            case Works.Hits or Works.Beam:
                if (fresh) plumes.Roll(home, 8, Plumes.Dust with { A = 0.45f }, 0, 20);
                break;
        }
    }
}
