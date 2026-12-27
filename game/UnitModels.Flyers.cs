using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Aircraft that are more than one body: one made of many that follow each other, and those that carry small ones on their back.
public partial class UnitModels
{
    private const float Link = 4.7f;                    // m from one to the next
    private readonly Dictionary<int, List<Vector3>> _trails = []; // where the first one was, the newest at the end
    private readonly Dictionary<int, float> _curled = [];

    /// <summary>How high the deck of an aircraft is over its middle, in m.</summary>
    public static float DeckOf(UnitType type) => _models.TryGetValue(type.Model, out int m) ? Models[m].Deck : 1;

    /// <summary>A chain: the head goes ahead, and each of the others flies where it was a moment ago. On its field it curls up.</summary>
    private void PutChain(int unit, int m, Vector3 place, Basis turn, float heading, Color colour, int links, float speed, float burnt)
    {
        if (!_trails.TryGetValue(unit, out List<Vector3>? trail)) _trails[unit] = trail = [];
        if (trail.Count > 0 && trail[^1].DistanceTo(place) > 30) trail.Clear(); // another one has the slot
        if (trail.Count == 0) for (int n = 24; n >= 0; n--) trail.Add(place - new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * n * 1.6f);
        if (trail[^1].DistanceTo(place) > 0.8f) trail.Add(place);
        if (trail.Count > 90) trail.RemoveRange(0, 30);
        float curl = Mathf.MoveToward(_curled.GetValueOrDefault(unit, speed > 0 ? 0 : 1), speed > 0 ? 0 : 1, _delta * 0.7f);
        _curled[unit] = curl;
        float scale = Models[m].Scale, round = Mathf.SmoothStep(0, 1, curl);
        Put(m, new Transform3D(turn * Basis.FromScale(Vector3.One * scale), place), colour, new Color(0, 0, _spin[unit], burnt));
        if (!_models.TryGetValue(Models[m].Follower, out int body)) return;
        Vector3 last = place;
        for (int n = 1; n < links; n++)
        {
            float wave = Mathf.Sin((float)_clock * 3.4f - n * 0.9f);
            Vector3 at = Along(trail, place, n * Link) + new Vector3(0, 0.55f * wave * Math.Min(1, n * 0.4f), 0);
            float angle = heading + Mathf.Pi + n * 1.02f;
            at = at.Lerp(place + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 4.6f, round);
            Vector3 way = last - at;
            if (way.LengthSquared() < 0.01f) way = Vector3.Forward;
            var body1 = Basis.LookingAt(-way.Normalized(), Vector3.Up) * new Basis(Vector3.Back, 0.16f * wave);
            Put(body, new Transform3D(body1 * Basis.FromScale(Vector3.One * scale), at), colour, new Color(0, 0, _spin[unit] + n, burnt));
            last = at;
        }
    }

    /// <summary>The place that lies so far back on the way.</summary>
    private static Vector3 Along(List<Vector3> trail, Vector3 from, float far)
    {
        for (int n = trail.Count - 1; n >= 0; n--)
        {
            float step = from.DistanceTo(trail[n]);
            if (step >= far) return from.Lerp(trail[n], far / Math.Max(step, 0.001f));
            far -= step;
            from = trail[n];
        }
        return from;
    }
}
