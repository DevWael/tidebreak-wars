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
    private static readonly Dictionary<string, int> Looks = new() { ["ground"] = 50 /* 2 of them for what the wind drives in rain, sand and snow, in place of 4 for banks of fog, and never beside them except where the unknown land begins; the same in the pages and in the water. Counted as it runs, a storm takes 4 to 5 % fewer than before they came: docs/storms.md. And: worked out for each point: the simple renderer, and a camera under water. One of them stands beside the four of the fog and is taken in place of them, never as well: a point has 43, or 46 with the simple renderer */, ["ground_pages"] = 27, ["water"] = 34 /* the same: 29 or 32 for a point in fog */, ["dive_light"] = 17 /* only while a camera is in the water: 14 steps through the shafts of light */, ["wave"] = 18, ["unit"] = 14 /* 5 of them only on what is hit or burnt out, and 4 only on what is dirty, 3 of these only from near. What is burnt out has no dirt: 12 at most for a point, and 6 to 9 of a sound machine */, ["building"] = 26 /* 19 of them only on one that is hit, and 16 of those read a row of its table of marks and no picture */, ["scenery"] = 3, ["effect"] = 4, ["own_paper"] = 50 /* a page of the menu, with no battle behind it */ };
    /// <summary>Triangles of the ground of a whole map, and of all plants, rocks and houses in the fullest view from the normal height.</summary>
    public const int Ground = 330_000, GroundShadow = 120_000, Scenery = 650_000;
    /// <summary>Triangles of one unit, squad member or building from near, and seen from far, when hundreds are on the screen.</summary>
    public const int Near = 37_000, Far = 1_800;
    /// <summary>The same for people, animals, boats and carts: there are many of them.</summary>
    public const int LifeNear = 1_800, LifeFar = 420;

    /// <summary>
    /// What the program asks the memory for in one picture of a battle of 300, in KB, ticks of the rules and all. Time cannot be a limit: it is up to 15 % longer or shorter by chance.
    /// This is the same to 1 % in each run (143, without the rehearsal beside the menu), and it is what brings clean-ups, which are long pictures.
    /// </summary>
    public const int Kilobytes = 160;
    /// <summary>--battle: it needs --headless --fixed-fps 60 too, because only with the same time for each picture each has the same work.</summary>
    public static bool CountsPictures => OS.GetCmdlineUserArgs().Contains("--battle"); // no text

    public static List<string> Check(double kilobytes)
    {
        GD.Print($"     a picture of a battle of 300 asks the memory for {kilobytes:F0} of {Kilobytes} KB");
        return kilobytes > Kilobytes ? [$"a picture of a battle of 300 asks the memory for {kilobytes:F0} KB, {Kilobytes} are allowed"] : [];
    }

    /// <summary>The parts of the game that .NET was told not to make quick. Players and whoever starts the game from the repository should have none.</summary>
    public static string[] SlowCode() => [.. AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name!.StartsWith("Tidebreak") && a.IsDefined(typeof(System.Diagnostics.DebuggableAttribute), false)
        && a.GetCustomAttributes(typeof(System.Diagnostics.DebuggableAttribute), false).Cast<System.Diagnostics.DebuggableAttribute>().Any(d => d.IsJITOptimizerDisabled)).Select(a => a.GetName().Name!)]; // no text

    public static List<string> Check()
    {
        var wrong = new List<string>();
        foreach (string slow in SlowCode()) wrong.Add($"{slow} is built as for a debugger and several times slower: see src/Directory.Build.props");
        foreach (string file in DirAccess.GetFilesAt("res://").Where(f => f.EndsWith(".gdshader")).Order())
        {
            string name = file[..^9], code = Whole(Godot.FileAccess.GetFileAsString("res://" + file));
            int looks = CountLooks(code), most = Looks.GetValueOrDefault(name, 12);
            GD.Print($"     {name}: {looks} of {most} looks");
            if (looks > most) wrong.Add($"{file} looks {looks} times into pictures for one point, {most} are allowed");
            // Inside of functions; lists of the whole shader (const, uniform) lie elsewhere.
            if (Regex.IsMatch(code, @"^\s+(?!const |uniform |return )[A-Za-z]\w*(\[\w+\]\s+\w+|\s+\w+\[\w+\])\s*[;=,]", RegexOptions.Multiline)) wrong.Add($"{file} keeps a list in memory for each point, which slows all points down");
            if (code.Contains("textureGrad")) wrong.Add($"{file} uses textureGrad, which is several times slower than textureLod");
        }
        foreach (string file in (string[])["unit", "soldier"]) // no text
            if (UnitModels.WithoutGrain(Whole(Godot.FileAccess.GetFileAsString($"res://{file}.gdshader"))).Contains("discard")) wrong.Add($"{file}.gdshader throws points away in another line than the one that UnitModels.Solid.cs leaves out: an Apple card then draws all that is hidden too");
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice || m.Starts.Length > 2)) // and the plain map of 2 km, as long as no other is as large
        {
            Landscape land = Landscape.Of(plan.Title);
            var shape = new GroundShape(land);
            float[] fine = shape.Bend(GroundShape.Allowed), coarse = shape.Bend(GroundShape.ForShadows);
            float more = shape.Fit(fine, Ground), moreShadow = shape.Fit(coarse, GroundShadow); // both 1 on a small map, or it asks too much
            bool small = land.MapWide * land.MapHigh <= 640 * 640;
            if (small) more = moreShadow = 1;
            int ground = shape.Triangles(fine, more), shadow = shape.Triangles(coarse, moreShadow), full = Game.Scenery.Fullest(land, out Vector2 where);
            GD.Print($"     {plan.Title}: ground {ground:N0} of {Ground:N0} triangles, its shadow {shadow:N0} of {GroundShadow:N0}, {(small ? "" : $"{more:F2} and {moreShadow:F2} times coarser than on a small map, ")}fullest view {full:N0} of {Scenery:N0} at {where.X:F0}, {where.Y:F0}");
            if (ground > Ground) wrong.Add($"the ground of {plan.Title} has {ground:N0} triangles, {Ground:N0} are allowed");
            if (shadow > GroundShadow) wrong.Add($"the ground of {plan.Title} throws shadows with {shadow:N0} triangles, {GroundShadow:N0} are allowed");
            if (full > Scenery) wrong.Add($"plants, rocks and houses of {plan.Title} have {full:N0} triangles around {where.X:F0}, {where.Y:F0}, {Scenery:N0} are allowed");
            var things = new Scenery(land, false);
            wrong.AddRange(Gaps(things).Select(gap => $"{plan.Title}: {gap}"));
            things.Free();
        }
        var ship = new Node3D();
        ShipModel.Put(ship);
        wrong.AddRange(Gaps(ship).Select(gap => $"the ghost ship: {gap}"));
        ship.Free();
        int near = 0, far = 0;
        foreach (string file in UnitModels.Files.Concat(BuildingModels.Files).Concat(GiantModels.All))
        {
            int[] triangles = [.. UnitModels.LoadLevels(file).Take(4).Select(m => ((ArrayMesh)m).SurfaceGetArrayIndexLen(0) / 3)];
            (near, far) = (Math.Max(near, triangles[0]), Math.Max(far, triangles[3]));
            if (triangles[0] > Near || triangles[3] > Far || triangles.Zip(triangles.Skip(1)).Any(t => t.Second > t.First)) wrong.Add($"{file} has {string.Join(", ", triangles)} triangles; {Near:N0} from near and {Far:N0} from far are allowed, and no level may have more than the one before");
        }
        int alive = 0, tiny = 0;
        foreach (LifeKind kind in Enum.GetValues<LifeKind>())
        {
            (int fine, int coarse) = (LifeModels.TrianglesOf(kind, true), LifeModels.TrianglesOf(kind, false));
            (alive, tiny) = (Math.Max(alive, fine), Math.Max(tiny, coarse));
            if (fine > LifeNear || coarse > LifeFar || coarse > fine) wrong.Add($"{kind} of the living world has {fine} triangles from near and {coarse} from far; {LifeNear:N0} and {LifeFar} are allowed");
        }
        GD.Print($"     life: up to {alive:N0} of {LifeNear:N0} triangles from near, {tiny} of {LifeFar} from far");
        GD.Print($"     models: up to {near:N0} of {Near:N0} triangles from near, {far:N0} of {Far:N0} from far");
        return wrong;
    }

    /// <summary>
    /// Where a shape gives way to a coarser one, the engine measures the distance to the middle of the box of each. When those are not the same,
    /// there is a distance at which neither is drawn, and a wall is gone for a moment.
    /// </summary>
    private static IEnumerable<string> Gaps(Node parent)
    {
        var parts = parent.GetChildren().OfType<GeometryInstance3D>().Where(p => p.VisibilityRangeBegin > 0 || p.VisibilityRangeEnd > 0).ToLookup(p => p.Position);
        var found = new HashSet<string>();
        foreach (var here in parts)
            foreach (GeometryInstance3D near in here.Where(p => p.VisibilityRangeEnd > 0))
                foreach (GeometryInstance3D far in here.Where(p => p.VisibilityRangeBegin == near.VisibilityRangeEnd))
                    if (Middle(near) is not { } a || Middle(far) is not { } b || a.DistanceTo(b) > 0.01f) found.Add($"at {near.VisibilityRangeEnd:F0} m a shape is gone before the coarser one is there: give both the same CustomAabb");
        return found;
        static Vector3? Middle(GeometryInstance3D part) => part.CustomAabb.HasVolume() ? part.Transform * part.CustomAabb.GetCenter() : part is MeshInstance3D { Mesh: { } mesh } ? part.Transform * mesh.GetAabb().GetCenter() : null;
    }

    private const string Loop = @"for \(int \w+ = 0; \w+ < (\d+); \w+\+\+\)\s*(\{?)";

    private static string Whole(string code, bool whole = true)
    {
        code = Regex.Replace(code, "#include \"(.+?)\"", m => Whole(Godot.FileAccess.GetFileAsString(m.Groups[1].Value), false));
        code = Regex.Replace(code, @"#ifdef WITHOUT_.*?#endif", "", RegexOptions.Singleline); // only for the speed test
        if (whole) { bool signs = code.Contains("#define SIGNS"); code = Regex.Replace(code, @"#ifdef SIGNS(.*?)(?:#else(.*?))?#endif", m => m.Groups[signs ? 1 : 2].Value, RegexOptions.Singleline); } // UnitModels.Skin.cs
        // The ground has two ways: the pages, or all of it for each point.
        if (whole)
        {
            bool pages = code.Contains("#define PAGES");
            code = Regex.Replace(code, @"#(ifdef|ifndef) PAGES(.*?)(?:#else(.*?))?#endif", m => pages == (m.Groups[1].Value == "ifdef") ? m.Groups[2].Value : m.Groups[3].Value, RegexOptions.Singleline);
        }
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
            bodies[m.Groups[1].Value] = bodies.GetValueOrDefault(m.Groups[1].Value, "") + code[open..(end - 1)]; // two of one name count together
        }
        var known = new Dictionary<string, int>();
        return Of("fragment");

        int Of(string name)
        {
            if (known.TryGetValue(name, out int count)) return count;
            string body = bodies[name];
            foreach (Match m in Regex.Matches(body, @"\b(\w+)\("))
                count += (m.Groups[1].Value is not "textureSize" and not "textureQueryLod" && Regex.IsMatch(m.Groups[1].Value, "^(texture|texelFetch)") ? 1 : bodies.ContainsKey(m.Groups[1].Value) ? Of(m.Groups[1].Value) : 0) * Loops(body, m.Index);
            return known[name] = count;
        }

        static int Loops(string body, int at)
        {
            if (Regex.Matches(body, @"\b(for|while)\b").Count != Regex.Matches(body, Loop).Count) throw new FormatException("the budget can only count loops like: for (int n = 0; n < 8; n++)");
            int times = 1;
            foreach (Match m in Regex.Matches(body, Loop))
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
