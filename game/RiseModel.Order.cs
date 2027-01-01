using Godot;

namespace TidebreakWars.Game;

// What is put on a new building waits until something holds it, and what turns on a roof comes up before the roof is closed. Once the order came from the height alone: lamps and the
// caps of chimneys stood in the air until the house had grown up to them, and dishes and guns rose through a roof that was shut. docs/open-mistakes.md.
public sealed partial class RiseModel
{
    private const float Ends = 0.94f, Reach = 0.22f; // the last moment at which something may come, and how far apart two parts are that touch each other, in m

    /// <summary>How many parts would come to their place before anything that holds them: before the order was mended, and after.</summary>
    public (int Before, int After, int Parts) Loose { get; private set; }

    private static float Lands(Plate p) => p.Kind is Rises.Grow or Rises.Push or Rises.Spread ? p.Start + 0.6f * p.Lasts : p.Start + 0.92f * p.Lasts;
    private static bool Meets(Vector3 least, Vector3 most, Plate other) => least.X - Reach < other.Most.X && most.X + Reach > other.Least.X && least.Y - Reach < other.Most.Y && most.Y + Reach > other.Least.Y && least.Z - Reach < other.Most.Z && most.Z + Reach > other.Least.Z;

    /// <param name="all">Each part, whether it turns, and whether it is a piece of a roof.</param>
    private void Settle((Plate Part, bool Turns, bool Roof)[] all)
    {
        float ground = Box.Position.Y + 0.6f;
        Plate[] parts = [.. all.Select(a => a.Part).OrderBy(p => p.Least.Y)];
        // Who holds whom: what touches its foot, or, when nothing does, whatever touches it at all.
        var holds = new Dictionary<Plate, Plate[]>();
        foreach (Plate part in parts)
        {
            if (part.Least.Y < ground || part.Kind == Rises.Spread) continue;
            Vector3 foot = part.Most with { Y = Math.Min(part.Most.Y, part.Least.Y + 0.35f) };
            Plate[] below = [.. parts.Where(o => o != part && o.Least.Y < part.Least.Y + 0.05f && Meets(part.Least, foot, o))];
            if (below.Length == 0) below = [.. parts.Where(o => o != part && Meets(part.Least, part.Most, o))];
            if (below.Length > 0) holds[part] = below;
        }
        int Early() => holds.Count(h => Lands(h.Key) < h.Value.Min(Lands) - 0.03f);
        int before = Early();

        // What turns on a roof comes up on a lift, and the roof closes around it.
        foreach ((Plate turret, _, _) in all.Where(a => a.Turns && a.Part.Kind == Rises.Push && a.Part.Least.Y > ground))
        {
            Plate[] lids = [.. all.Where(a => a.Roof && a.Part.Most.Y < turret.Least.Y + 0.6f && a.Part.Least.X < turret.Most.X && a.Part.Most.X > turret.Least.X && a.Part.Least.Z < turret.Most.Z && a.Part.Most.Z > turret.Least.Z).Select(a => a.Part)];
            if (lids.Length == 0) continue;
            turret.Start = Math.Clamp(lids.Min(l => l.Start), 0.30f, turret.Start);
            foreach (Plate lid in lids) lid.Start = Math.Clamp(turret.Start + 0.7f * turret.Lasts, lid.Start, Math.Max(lid.Start, Ends - lid.Lasts));
        }

        // From below to above, so that one waits for the other. A few times, because what holds something can also hang from above.
        for (int round = 0; round < 3; round++)
            foreach (Plate part in parts)
            {
                if (!holds.TryGetValue(part, out Plate[]? by)) continue;
                float late = by.Min(Lands) - Lands(part);
                if (late <= 0) continue;
                part.Start = Math.Min(part.Start + late + 0.01f, Ends - 0.07f);
                part.Lasts = Math.Min(part.Lasts, Ends - part.Start);
            }
        Loose = (before, Early(), holds.Count);
    }
}
