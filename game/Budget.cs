using System.Text.RegularExpressions;
using Godot;
using TidebreakWars.Rules;
using Match = System.Text.RegularExpressions.Match;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, --budget: fails when a shader or a map asks more of the graphics card than it may. It counts, so it needs
/// no graphics card and says the same on every computer. The numbers and what to do when one is too high: docs/speed.md.
/// </summary>
public static class Budget
{
    /// <summary>How often one point may look into a picture at most, with every branch taken. What is not named here may do it 12 times.</summary>
    private static readonly Dictionary<string, int> Looks = new() { ["ground"] = 45, ["water"] = 32, ["wave"] = 18, ["unit"] = 9, ["building"] = 9, ["scenery"] = 3, ["effect"] = 2 };
    /// <summary>Triangles of the ground of a whole map, and of all plants, rocks and houses in the fullest view from the normal height.</summary>
    public const int Ground = 330_000, Scenery = 800_000;

    public static List<string> Check()
    {
        var wrong = new List<string>();
        foreach (string file in DirAccess.GetFilesAt("res://").Where(f => f.EndsWith(".gdshader")).Order())
        {
            string name = file[..^9], code = Whole(Godot.FileAccess.GetFileAsString("res://" + file));
            int looks = CountLooks(code), most = Looks.GetValueOrDefault(name, 12);
            GD.Print($"     {name}: {looks} of {most} looks");
            if (looks > most) wrong.Add($"{file} looks {looks} times into pictures for one point, {most} are allowed");
            if (Regex.IsMatch(code, @"^\s+[A-Z]\w*\s+\w+\[\d+\]", RegexOptions.Multiline)) wrong.Add($"{file} keeps a list of structs in memory for each point, which slows all points down");
            if (code.Contains("textureGrad")) wrong.Add($"{file} uses textureGrad, which is several times slower than textureLod");
        }
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice))
        {
            Landscape land = Landscape.Of(new Map(plan.Title));
            var shape = new GroundShape(land);
            int ground = shape.Triangles(shape.Bend(GroundShape.Allowed)), full = Game.Scenery.Fullest(land, out Vector2 where);
            GD.Print($"     {plan.Title}: ground {ground:N0} of {Ground:N0} triangles, fullest view {full:N0} of {Scenery:N0} at {where.X:F0}, {where.Y:F0}");
            if (ground > Ground) wrong.Add($"the ground of {plan.Title} has {ground:N0} triangles, {Ground:N0} are allowed");
            if (full > Scenery) wrong.Add($"plants, rocks and houses of {plan.Title} have {full:N0} triangles around {where.X:F0}, {where.Y:F0}, {Scenery:N0} are allowed");
        }
        return wrong;
    }

    private static string Whole(string code)
    {
        code = Regex.Replace(code, "#include \"(.+?)\"", m => Whole(Godot.FileAccess.GetFileAsString(m.Groups[1].Value)));
        code = Regex.Replace(code, @"#ifdef WITHOUT_.*?#endif", "", RegexOptions.Singleline); // only for the speed test
        return Regex.Replace(code, "//.*", "");
    }

    /// <summary>Counts through all functions that fragment() calls. A loop counts as often as it runs.</summary>
    private static int CountLooks(string code)
    {
        var bodies = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(code, @"^\w+ (\w+)\([^;{]*\)\s*\{", RegexOptions.Multiline))
        {
            int open = m.Index + m.Length, end = open, deep = 1;
            for (; deep > 0; end++) deep += code[end] == '{' ? 1 : code[end] == '}' ? -1 : 0;
            bodies[m.Groups[1].Value] = code[open..(end - 1)];
        }
        var known = new Dictionary<string, int>();
        return Of("fragment");

        int Of(string name)
        {
            if (known.TryGetValue(name, out int count)) return count;
            string body = bodies[name];
            foreach (Match m in Regex.Matches(body, @"\b(\w+)\("))
                count += (m.Groups[1].Value is "texture" or "textureLod" or "textureGrad" ? 1 : bodies.ContainsKey(m.Groups[1].Value) ? Of(m.Groups[1].Value) : 0) * Loops(body, m.Index);
            return known[name] = count;
        }

        static int Loops(string body, int at)
        {
            int times = 1;
            foreach (Match m in Regex.Matches(body, @"for \(int \w+ = 0; \w+ < (\d+); \w+\+\+\)\s*(\{?)"))
            {
                int end = m.Index + m.Length, deep = 1;
                if (m.Groups[2].Value == "") end = body.IndexOf(';', end);
                else for (; deep > 0; end++) deep += body[end] == '{' ? 1 : body[end] == '}' ? -1 : 0;
                if (at > m.Index && at < end) times *= int.Parse(m.Groups[1].Value);
            }
            return times;
        }
    }
}
