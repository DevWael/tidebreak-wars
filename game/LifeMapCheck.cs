using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: --lifemap=FOLDER draws a plan of every map with all who live there (or of one with --map=NAME), and counts them.
/// Houses are white, ways of people yellow, roads that somebody drives orange, boats light blue, herds green, birds pink, things violet.
/// </summary>
public static class LifeMapCheck
{
    public static int Run(string folder)
    {
        string? only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map="))?[6..];
        foreach (MapPlan one in MapFile.All.Where(m => !m.Practice && (only == null || m.Title == only || m.Id == only)))
        {
            var map = new Map(one.Title);
            Landscape land = Landscape.Of(map);
            long start = Stopwatch.GetTimestamp(), asked = GC.GetTotalAllocatedBytes(true);
            LifePlan plan = LifePlan.Of(map, land);
            GD.Print($"{one.Title}: {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms, {(GC.GetTotalAllocatedBytes(true) - asked) / 1048576.0:F0} MB asked for, {map.Cells} cells, {plan.Villages.Count} villages, {plan.Homes.Count} homes, {plan.People.Count} people ({string.Join(", ", plan.People.GroupBy(p => p.Task).Select(g => $"{g.Key} {g.Count()}"))}), boats {plan.Boats.Count(b => b.Way.Length > 5)} of {plan.Boats.Count}, trips {plan.Trips.Count(t => !t.Farm)} + {plan.Trips.Count(t => t.Farm)}, herds {plan.Herds.Count} with {plan.Herds.Sum(h => h.Places.Length)}, birds {plan.Birds.Count}, things {plan.Props.Count}");
            foreach (LifePlan.Village v in plan.Villages.OrderByDescending(v => v.Homes.Length).Take(4)) GD.Print($"     village {v.Number} at {v.Middle.X:F0}, {v.Middle.Z:F0}: {v.Homes.Length} homes, reach {v.Reach:F0}, boats {plan.Boats.Count(b => b.Village == v.Number)}, trips {plan.Trips.Count(t => t.Village == v.Number)}, herds {plan.Herds.Count(h => h.Village == v.Number)}");
            GD.Print($"     brooms: {string.Join("; ", plan.People.Where(p => p.Task == LifeTask.Sweep).Take(12).Select(p => $"{p.Way.End.X:F0}, {p.Way.End.Z:F0}"))}"); // no text
            GD.Print($"     scenes: {string.Join(", ", [.. plan.Sights.Select(s => $"{s.Kind} {s.Place.X:F0} {s.Place.Z:F0} luck {s.Luck:F4}"), .. plan.Boats.Where(b => b.Kind == LifeKind.WeddingBoat).Select(b => $"wedding {b.Way.Start.X:F0} {b.Way.Start.Z:F0} to {b.Way.End.X:F0} {b.Way.End.Z:F0} luck {b.Luck:F4}"), .. plan.People.Where(p => p.Task is LifeTask.Kite or LifeTask.Paint).Select(p => $"{p.Task} {p.Way.End.X:F0} {p.Way.End.Z:F0} luck {p.Luck:F4}"), .. plan.Fires.Select(f => $"fire {f.Place.X:F0} {f.Place.Z:F0}"), .. plan.Birds.Where(b => b.Kind == LifeKind.Seal).Take(3).Select(b => $"seals {b.Way.Start.X:F0} {b.Way.Start.Z:F0} to {b.Way.End.X:F0} {b.Way.End.Z:F0}")])}");
            foreach (LifePlan.Boat b in plan.Boats.Where(b => b.Way.Length <= 5)) GD.Print($"     lies for ever: {b.Model ?? b.Kind.ToString()} at {b.Way.Start.X:F0}, {b.Way.Start.Z:F0}, bed {b.Bed:F1}, village {b.Village}, {map.KindAt(map.CellAt((int)(b.Way.Start.X * 1000), (int)(b.Way.Start.Z * 1000))).Id}");
            if (plan.Villages.Count == 0) foreach (LifePlan.Boat b in plan.Boats) GD.Print($"     boat {b.Kind} at {b.Way.Start.X:F0}, {b.Way.Start.Z:F0}, bed {b.Bed:F1}, out to {b.Way.End.X:F0}, {b.Way.End.Z:F0}");
            using Image picture = Image.CreateEmpty(land.MapWide, land.MapHigh, false, Image.Format.Rgb8);
            for (int y = 0; y < land.MapHigh; y++)
                for (int x = 0; x < land.MapWide; x++)
                {
                    int cell = map.CellAt(x * 1000, y * 1000);
                    float high = land.HeightAt(x, y);
                    string kind = map.KindAt(cell).Id; // no text
                    picture.SetPixel(x, y, kind == "road" ? new Color(0.45f, 0.42f, 0.40f) : high < 0 ? new Color(0.08f, 0.15f, 0.25f) : high < 3 ? new Color(0.30f, 0.28f, 0.20f) : kind is "field" or "farm" ? new Color(0.22f, 0.25f, 0.10f) : map.IsBlocked(cell) ? new Color(0.05f, 0.06f, 0.05f) : new Color(0.13f, 0.17f, 0.12f));
                }
            foreach (LifePlan.Trip t in plan.Trips) Line(t.Way, new Color(1, 0.5f, 0.1f));
            if (plan.Rails is { } rails) { Line(rails.Way, new Color(1, 0, 0)); GD.Print($"     railway of {rails.Way.Length:F0} m from {rails.Way.Start} to {rails.Way.End}"); }
            if (plan.Rope is { } rope) { Line(new LifeWay([rope.Masts[0].Foot, rope.Masts[1].Foot], 0, 0), new Color(1, 0, 0)); GD.Print($"     cable of {rope.Length:F0} m from {rope.Masts[0].Foot} to {rope.Masts[1].Foot}"); }
            foreach (LifePlan.Boat b in plan.Boats) { Line(b.Way, new Color(0.3f, 0.7f, 1)); Dot(b.Way.Start, 2, new Color(0.6f, 0.9f, 1)); }
            foreach (LifePlan.Person p in plan.People) { Line(p.Way, new Color(0.8f, 0.75f, 0.2f)); Dot(p.Way.End, 1, new Color(1, 1, 0.3f)); }
            foreach (LifePlan.Herd h in plan.Herds) foreach (Vector3 p in h.Places) Dot(p, 1, new Color(0.3f, 1, 0.3f));
            foreach (LifePlan.Shorebirds b in plan.Birds) Line(b.Way, new Color(1, 0.4f, 0.8f));
            foreach (LifePlan.Prop p in plan.Props) Dot(p.Place, 1, new Color(0.7f, 0.4f, 1));
            foreach (LifePlan.Home h in plan.Homes) Dot(h.Place, 2, Colors.White);
            foreach (StartPlace s in one.Starts) Dot(new Vector3(s.Land[0] / 1000f, 0, s.Land[1] / 1000f), 8, Colors.Red);
            picture.SavePng($"{folder}/{one.Id}.png");

            void Line(LifeWay way, Color colour) { for (float s = 0; s < way.Length; s += 0.7f) Dot(way.At(s, out _), 0, colour); }
            void Dot(Vector3 at, int size, Color colour)
            {
                for (int dy = -size; dy <= size; dy++) for (int dx = -size; dx <= size; dx++) if (at.X + dx >= 0 && at.Z + dy >= 0 && at.X + dx < land.MapWide && at.Z + dy < land.MapHigh) picture.SetPixel((int)at.X + dx, (int)at.Z + dy, colour);
            }
        }
        return 0;
    }
}
