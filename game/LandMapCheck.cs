using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: --landmap=FOLDER draws where the fields and small things of every map lie (or of one with --map=NAME), and counts them.</summary>
public static class LandMapCheck
{
    public static int Run(string folder)
    {
        string? only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map="))?[6..];
        foreach (MapPlan one in MapFile.All.Where(m => !m.Practice && (only == null || m.Title == only || m.Id == only)))
        {
            Landscape land = Landscape.Of(one.Title);
            long start = Stopwatch.GetTimestamp();
            LandPlan plan = land.Worked;
            GD.Print($"{one.Title}: {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms, {plan.Fields.Count} fields, {plan.Homes.Count} homes, {plan.Wires.Count} wires, {plan.Things.Count} things: {string.Join(", ", plan.Things.GroupBy(t => t.Shape).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"))}");
            GD.Print($"     {string.Join(", ", plan.Fields.GroupBy(f => f.Crop).Select(g => $"{g.Key} {g.Count()}"))}; homes {string.Join(", ", plan.Homes.GroupBy(h => h.Shape).Select(g => $"{g.Key} {g.Count()}"))}");
            GD.Print($"     fingerprint {Print(land)}");
            foreach (var v in plan.Homes.GroupBy(h => h.Village).OrderByDescending(v => v.Count()).Take(5)) GD.Print($"     village of {v.Count()} at {v.Average(h => h.Place.X):F0}, {v.Average(h => h.Place.Y):F0}");
            foreach (var known in LandStyle.Of(one.Id).Known) GD.Print($"     {known.Shape}: {string.Join("; ", plan.Things.Where(t => t.Shape == known.Shape && t.X > -65 && t.Z > -65 && t.X < land.MapWide + 65 && t.Z < land.MapHigh + 65).Take(6).Select(t => $"{t.X:F0}, {t.Z:F0}"))}"); // no text
            if (only != null) GD.Print($"     each home: {string.Join("; ", plan.Homes.Select(h => $"{h.Shape} {h.Place.X:F0}, {h.Place.Y:F0} turned {Mathf.RadToDeg(h.Turn):F0}"))}"); // no text
            if (only != null) GD.Print($"     beds: {string.Join("; ", plan.Things.Where(t => t.Shape == "plot").Take(60).Select(t => $"{t.X:F0}, {t.Z:F0}"))}"); // no text
            if (only != null) GD.Print($"     ground inside the map: {plan.Grounds()}"); // no text
            using Image picture = Image.CreateEmpty(land.MapWide, land.MapHigh, false, Image.Format.Rgb8);
            for (int y = 0; y < land.MapHigh; y++)
                for (int x = 0; x < land.MapWide; x++)
                {
                    int at = ((y + Landscape.Beyond) / 2 * plan.PaintWide + (x + Landscape.Beyond) / 2) * 4;
                    float high = land.HeightAt(x, y);
                    Color colour = high < 0.5f ? new Color(0.1f, 0.2f, 0.3f) : high < 3 ? new Color(0.55f, 0.5f, 0.4f) : new Color(0.28f, 0.34f, 0.2f);
                    int crop = plan.Paint[at] / 16;
                    if (crop > 0 && plan.Paint[at + 2] >= 128) colour = Color.FromHsv(crop / 14f, 0.55f, 0.75f);
                    picture.SetPixel(x, y, colour.Lerp(new Color(0.6f, 0.4f, 0.2f), plan.Paint[at + 3] / 400f));
                }
            foreach (LandPlan.Put t in plan.Things) Dot(t.X, t.Z, 1, t.Shape is "hedge" or "wall" or "fence" ? new Color(0.05f, 0.15f, 0.05f) : t.Shape == "pole" ? Colors.Black : new Color(1, 0.3f, 1));
            foreach (LandPlan.Home h in plan.Homes) Dot(h.Place.X, h.Place.Y, 3, Colors.White);
            foreach (StartPlace s in one.Starts) Dot(s.Land[0] / 1000f, s.Land[1] / 1000f, 6, Colors.Red);
            picture.SavePng($"{folder}/{one.Id}-land.png");

            void Dot(float x, float z, int size, Color colour)
            {
                for (int dy = -size; dy <= size; dy++) for (int dx = -size; dx <= size; dx++) if (x + dx >= 0 && z + dy >= 0 && x + dx < land.MapWide && z + dy < land.MapHigh) picture.SetPixel((int)x + dx, (int)z + dy, colour);
            }
        }
        return 0;
    }

    /// <summary>One number for all that a land works out for the eye, to see that a change of the work changes nothing of it.</summary>
    private static string Print(Landscape land)
    {
        const System.Reflection.BindingFlags inside = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        land.Prepare();
        return string.Join(" ", new (object From, string[] Names)[] { (land, ["Shape", "_form", "_parts"]), (land.Worked, ["Paint", "_ground", "_road", "_way", "_sea", "_plot", "_edge", "_torn", "_taken", "Things", "Fields", "Trees", "Homes"]), (land.Swell.Value.Result, ["_waves", "_ways", "_low", "_strong", "_late", "Steep"]) } // no text
            .SelectMany(o => o.Names.Select(name => { using var sum = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256); Add(sum, o.From.GetType().GetField(name, inside)!.GetValue(o.From)); return $"{name}:{Convert.ToHexStringLower(sum.GetHashAndReset())[..8]}"; }))); // no text

        static void Add(System.Security.Cryptography.IncrementalHash sum, object? what)
        {
            if (what is Array { Rank: 1 } list && list.GetType().GetElementType()!.IsPrimitive) { var bytes = new byte[Buffer.ByteLength(list)]; Buffer.BlockCopy(list, 0, bytes, 0, bytes.Length); sum.AppendData(bytes); }
            else if (what is Half[] halves) sum.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(halves.AsSpan()));
            else if (what is Vector3[] places) sum.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(places.AsSpan()));
            else if (what is System.Collections.IEnumerable all and not string) foreach (object? one in all) Add(sum, one);
            else if (what?.GetType() is { } type && (type.Name is "Ready" or "Part")) foreach (var field in type.GetProperties()) Add(sum, field.GetValue(what)); // no text
            else sum.AppendData(System.Text.Encoding.UTF8.GetBytes($"{what}"));
        }
    }
}
