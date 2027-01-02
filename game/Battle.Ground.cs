using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the ground and the sea keep of the battle, and the shaking of the camera. Only for the eye.
public partial class Battle
{
    /// <summary>Craters and burnt earth.</summary>
    public Scars Scars { get; private set; } = null!;
    /// <summary>Rings, foam and burning oil on the sea.</summary>
    public WaterMarks WaterMarks { get; private set; } = null!;
    private float _jolt; // how much the camera shakes from ordinary explosions

    private void SetUpGround()
    {
        AddChild(Scars = new Scars(_terrain, _effects));
        AddChild(WaterMarks = new WaterMarks(_terrain, _effects));
    }

    /// <summary>Development only, for pictures: --marks="KIND,X,Z,SIZE,LASTS,SECONDS[,AGE];..." leaves a Crater, Burn, Ring, Foam, Oil, a Shell that hits a wood or a Blaze in it so many seconds after the first picture, as if it were AGE seconds old.</summary>
    private static readonly List<string[]> _marks = [.. (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--marks="))?[8..] ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(m => m.Split(','))];

    private void LeaveMarks(float level)
    {
        // The oldest first: while it ages the others are not there yet.
        string[][] due = [.. _marks.Where(m => m[5].ToFloat() <= _clock).OrderByDescending(Age)];
        for (int n = 0; n < due.Length; n++)
        {
            string[] mark = due[n];
            _marks.Remove(mark);
            (Vector3 place, float size, float lasts) = (new Vector3(mark[1].ToFloat(), level, mark[2].ToFloat()), mark[3].ToFloat(), mark[4].ToFloat());
            switch (mark[0]) { case "Crater": Scars.Crater(place, size); break; case "Burn": Scars.Burn(place, size, lasts); break; case "Ring": WaterMarks.Ring(place, size); break; case "Foam": WaterMarks.Foam(place, size, lasts); break; case "Oil": WaterMarks.Oil(place, size, lasts); break; case "Shell": Scars.Crater(place, size); _terrain.Scenery?.Fell(place, size, false); break; case "Blaze": Scars.Burn(place, size, lasts); _terrain.Scenery?.Fell(place, size, true); break; } // no text
            for (float left = Age(mark) - (n + 1 < due.Length ? Age(due[n + 1]) : 0); left > 0; left -= 0.1f) { Scars.Draw(level, place, 0, 0.1f); WaterMarks.Draw(level, place, 0, null, 0.1f); }
        }

        static float Age(string[] mark) => mark.Length > 6 ? mark[6].ToFloat() : 0;
    }

    /// <summary>Before the night, which wants to know what burns.</summary>
    private void DrawGround(float level, float delta)
    {
        if (_marks.Count > 0) LeaveMarks(level);
        Scars.Draw(level, _focus, _zoom, delta);
        if (Math.Abs(_terrain.Race) > 0.05f)
            for (int i = 0; i < Now.Count; i++)
            {
                // The tide runs past whatever stands in the sea: the piles of a building, or a ship that lies still.
                if (!Now.Alive[i] || Now.Kind[i] is not (Mover.Fixed or Mover.Ship) || !Now.Knows(Now.Place[i])) continue;
                bool stands = i < _before.Count && _before.Id[i] == Now.Id[i] && _before.Place[i].DistanceSquaredTo(Now.Place[i]) < 0.001f;
                if (stands) WaterMarks.Whirl(Now.Place[i], Math.Min(12, Match.World.Types[Now.Type[i]].Reach / 1000f), Now.Id[i] * 0.37f % 1);
            }
        WaterMarks.Draw(level, _focus, _zoom, _night, delta);
        _jolt = _jolt < 0.01f ? 0 : _jolt * Mathf.Exp(-(float)GetProcessDeltaTime() / 0.13f); // gone after 0.4 s, whatever the speed of the match
    }

    /// <summary>Where a shot has landed.</summary>
    /// <param name="struck">Something was hit, and not the ground.</param>
    private void MarkImpact(Weapon gun, Vector3 place, bool wet, bool struck)
    {
        if (gun.Flight is Flight.Beam or Flight.Lightning or Flight.Flame || gun.Flight == Flight.Instant && gun.Blast == 0 || gun.Id == "wreck-fire") return;
        float blast = gun.Blast / 1000f;
        if (wet) { if (!struck || blast > 3) WaterMarks.Ring(place, Math.Clamp(0.8f + blast * 0.32f, 0.8f, 6)); if (blast > 6) WaterMarks.Foam(place, blast * 0.45f, 3.5f); }
        else if (!Holds(place)) { }
        else if (blast > 3) Scars.Crater(place, Math.Clamp(blast * 0.42f, 1.5f, 6));
        else if (!struck && gun.Flight is Flight.Lob or Flight.Bomb or Flight.Rocket or Flight.Missile or Flight.Shell) Scars.Crater(place, 0.75f + blast * 0.12f);
        if (blast >= 6) Jolt(place, blast / 5);
    }

    /// <summary>The hole of a big weapon.</summary>
    private void MarkStrike(Power power, Vector3 place)
    {
        if (power.Works is not (Works.Hits or Works.Shells or Works.Bolts)) return;
        float inner = power.Inner / 1000f;
        if (_terrain.Land.HeightAt(place.X, place.Z) < WaterLevel - 0.3f) { WaterMarks.Ring(place, Math.Clamp(inner * 0.6f, 2, 9)); WaterMarks.Foam(place, Math.Clamp(inner * 1.2f, 4, 30), 6 + inner * 0.3f); return; }
        if (!Holds(place)) return;
        Scars.Burn(place, inner * 1.15f + 1, 150);
        Scars.Crater(place, power.Works == Works.Bolts ? 1.6f : Math.Clamp(1.2f + inner * 0.45f, 2.5f, 14));
    }

    /// <summary>Open ground, and not the road of a bridge or a building.</summary>
    private bool Holds(Vector3 place)
    {
        if (Math.Abs(HeightAt(place.X, place.Z) - _terrain.Land.HeightAt(place.X, place.Z)) > 1.2f) return false;
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && (Now.Place[i] - place) with { Y = 0 } is var way && Math.Max(Math.Abs(way.X), Math.Abs(way.Z)) < Match.World.Types[Now.Type[i]].Reach / 1000f) return false;
        return true;
    }

    /// <summary>The camera shakes a little and only for a moment.</summary>
    /// <param name="size">As for Effects.Explode: 1 a tank, which nobody feels, 2 a ship, 3 and more a large building.</param>
    public void Jolt(Vector3 place, float size)
    {
        float far = (place with { Y = 0 } - _focus).Length(), near = Mathf.SmoothStep(_zoom * 0.85f + 20, _zoom * 0.25f, far) * Mathf.SmoothStep(330, 90, _zoom);
        _jolt = Math.Max(_jolt, Math.Min(0.75f, (size - 1) * 0.28f) * near);
    }

    /// <summary>Two swings that never fit together, for each direction: no jumps from picture to picture.</summary>
    private Vector3 Sway(float strength)
    {
        if (strength <= 0.001f || Paused || !Settings.Has(Habit.CameraShake)) return Vector3.Zero;
        float t = (float)(_time % 1000);
        return new Vector3(Swing(47, 71), Swing(53, 83) * 0.6f, Swing(43, 67)) * strength * _zoom / 160;

        float Swing(float a, float b) => 0.32f * Mathf.Sin(t * a) + 0.18f * Mathf.Sin(t * b + 1);
    }
}
