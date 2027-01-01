using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=lightfire: every flame on every model stands on its hull, every jet has a shot of its own, and what shines lights the ground. docs/light-and-fire.md
public partial class SelfTest
{
    private readonly List<string> _hanging = [];

    private async Task CheckLightFire()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Hour = DayChoice.Night }, open: true);
        HideWorld(battle);
        await Frames(6);
        World world = battle.Match.World;

        // How far the foot of a flame is from what burns: as it was, at one height for the whole model, and as it is now.
        var far = new List<string>();
        int models = 0, flames = 0, hungBefore = 0, hangNow = 0;
        double build = 0, slowest = 0;
        int housesBefore = 0, housesNow = 0, housesAll = 0;
        foreach (UnitType type in Enumerable.Range(0, world.Types.Count).Select(t => world.Types[t]).DistinctBy(t => t.Model))
        {
            if (battle.SkinToBreak(type) is not { } skin) continue;
            CutModel.Raw raw = CutModel.Read(skin.Levels, skin.Triangles);
            models++;
            (int before, int now, int all, double ms) = await Beside.Run(() => Hangs(type, raw, skin.Manner, _hanging));
            (flames, hungBefore, hangNow, build, slowest) = (flames + all, hungBefore + before, hangNow + now, build + ms, Math.Max(slowest, ms));
            if (type.IsBuilding) (housesBefore, housesNow, housesAll) = (housesBefore + before, housesNow + now, housesAll + all);
            if (now * 20 > all) far.Add($"{type.Model} {now} of {all}");
        }
        GD.Print($"     {models} models, {flames} flames: {100f * hungBefore / flames:F1} % hung more than 1 m from the hull, now {100f * hangNow / flames:F1} % (of buildings {100f * housesBefore / housesAll:F1} and {100f * housesNow / housesAll:F1}); the height of a model is read in {build / models:F1} ms beside the drawing, the slowest in {slowest:F0}");
        Check("fire stands on what burns, on every model", models > 120 && far.Count == 0, string.Join("; ", far.Take(12)));

        GD.Print($"     {_hanging.Count} pieces of damaged buildings stand on nothing"); foreach (string one in _hanging.Take(60)) GD.Print("       " + one);
        Check("nothing on a building with holes hangs in the air", _hanging.Count == 0, string.Join("; ", _hanging.Take(8)));

        string[] jets = ["wren", "kestrel", "ghost", "comet", "nightjar", "simurgh", "blizzard", "dragon-kite", "arrow", "swallow", "night-owl", "night-crane"];
        Wing[] wings = [.. jets.Select(j => world.Types[world.Types.Find(j)]).Select(t => Effects.WingOf(t, t.Guns[0]))];
        Check("each jet has a shot of its own", wings.All(w => w != Wing.None) && wings.Distinct().Count() == jets.Length);

        // Under each wing hang as many as the jet has shots, and the model knows which one leaves with which.
        var wrong = new List<string>();
        foreach (UnitType type in world.Types.All.Where(t => UnitModels.StoresOf(t) > 0))
        {
            Vector2[] uv = UnitModels.LoadLevels($"res://assets/units/{type.Model}.glb")[0].SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            int[] told = [.. uv.Where(u => u.X > 129.5f).Select(u => Mathf.RoundToInt(u.X) - 130).Distinct().Order()];
            if (UnitModels.StoresOf(type) != type.Ammo || !told.SequenceEqual(Enumerable.Range(0, type.Ammo))) wrong.Add($"{type.Id}: {type.Ammo} shots, {string.Join(" ", told)}");
        }
        int home = world.Map.Home(0, Mover.Land), jet = world.Add(world.Types.Find("kestrel"), 0, home);
        world.Ammo[jet] = 2;
        battle.LookFrom(new Vector2(world.Map.CentreX(home) / 1000f, world.Map.CentreY(home) / 1000f), 120, 0);
        battle.ReadForShow();
        await Frames(3);
        Check("what it has fired is gone from under its wing", battle.MissilesGone(jet) == world.TypeOf(jet).Ammo - 2, $"{battle.MissilesGone(jet)}");
        Check("a jet carries as many missiles as it has shots", world.Types.All.Count(t => UnitModels.StoresOf(t) > 0) >= 6 && wrong.Count == 0, string.Join("; ", wrong));

        // A rocket that lies open is gone after its shot, and back before the next one.
        int raider = world.Add(world.Types.Find("steppe-raider"), 0, home);
        battle.ReadForShow();
        await Frames(3);
        int full = battle.RocketsGone(raider);
        battle.ShootForTest(raider);
        await Frames(2);
        int fired = battle.RocketsGone(raider);
        await Frames(80);
        Check("a rocket that lies open is gone after its shot, and back before the next one", full == 0 && fired > 0 && battle.RocketsGone(raider) == 0, $"{full} {fired} {battle.RocketsGone(raider)}");

        string[] lit = ["lightkeeper", "sun-chariot", "mule", "lamplighter", "engineers", "sappers", "stoker", "hush", "refractor", "coil-crawler"];
        string[] dark = [.. lit.Where(u => UnitLamps.Of(world.Types[world.Types.Find(u)].Model).Length == 0)];
        Check("the lamps of the models are found", dark.Length == 0 && UnitLamps.TurningOn("lens-tower").Length > 0, string.Join(" ", dark));
    }

    /// <summary>The flames of one model, half broken and nearly gone: how many are more than a metre from its skin.</summary>
    private static (int Before, int Now, int All, double Ms) Hangs(UnitType type, CutModel.Raw raw, CutModel.Manner manner, List<string> hanging)
    {
        var model = new CutModel(raw, manner);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var seen = new Hull(model.Box, raw.Points, Enumerable.Range(0, raw.Corners.Length / 3).Select(n => (raw.Corners[n * 3], raw.Corners[n * 3 + 1], raw.Corners[n * 3 + 2], 0)));
        seen.Of(_ => true);
        double ms = clock.Elapsed.TotalMilliseconds;
        float scale = type.IsBuilding ? 1 : UnitModels.ScaleOf(type), reach = type.Reach / 1000f, wide = Math.Clamp(reach / 4.2f, 0.45f, 1.9f);
        var stands = new Transform3D(Basis.FromScale(Vector3.One * scale), Vector3.Zero);
        var dice = new Random(7);
        float Any(float from, float to) => from + (to - from) * dice.NextSingle();
        var places = new List<(Vector3 Was, Vector3 Spot, float Wide, Pyre Seat, (Vector3 A, Vector3 B, Vector3 C)[] Skin)>();
        (Vector3 A, Vector3 B, Vector3 C)[] Skin(Func<int, bool> off) => [.. model.Faces.Where(f => !off(f.Piece)).Select(f => (f.A, f.B, f.C))];
        if (!type.IsBuilding)
        {
            var seat = new Pyre(model.Hull!, stands, model.Turret, UnitModels.Unturned(type, default));
            Vector3 spot = UnitModels.SmokeOf(type);
            (Vector3, Vector3, Vector3)[] whole = Skin(_ => false);
            places.Add((spot, spot, wide, seat, whole));
            for (int n = 0; n < (reach < 5.5f ? 1 : 2); n++) places.Add((spot + new Vector3((n == 0 ? 0.25f : -0.2f) * wide, -0.3f, (n == 0 ? 1 : -1) * reach * 0.42f * (spot.Z > 0 ? -1 : 1)), spot + new Vector3((n == 0 ? 0.25f : -0.2f) * wide, -0.3f, (n == 0 ? 1 : -1) * reach * 0.42f * (spot.Z > 0 ? -1 : 1)), wide * 0.85f, seat, whole));
        }
        else
            for (int harm = 2; harm < 4; harm++)
            {
                var way = new Collapse(model, new Collapse.Scene(Ruin.Wound, stands, default, (_, at) => at, (_, _) => 0, -20, new Vector3(20, 0, 60), 77, Harm: harm));
                hanging.AddRange(way.Unheld.Select(n => $"{type.Model} {model.Pieces[n].Kind} at {model.Pieces[n].Middle} harm {harm}"));
                if (way.Left is not { } left) continue;
                (Vector3, Vector3, Vector3)[] rest = Skin(way.IsOff);
                for (int n = 0; n < Math.Min(way.Open.Count, harm == 2 ? 2 : 5); n++) places.Add((way.Holes[n], way.Open[n], Math.Clamp(reach / 9, 0.6f, 2) * (1.25f + 0.25f * harm), new Pyre(left, stands, Most: 1.2f), rest));
            }
        int before = 0, now = 0, all = 0;
        foreach ((Vector3 was, Vector3 spot, float size, Pyre seat, (Vector3, Vector3, Vector3)[] skin) in places)
            for (int n = 0; n < 24; n++)
            {
                Vector3 aside = new Vector3(Any(-0.8f, 0.8f), -0.3f, Any(-0.8f, 0.8f)) * size;
                all++;
                if (From(skin, was + aside) > 1) before++;
                if (From(skin, seat.On(seat.On(spot) + aside, seat.On(spot))) > 1) now++;
            }
        return (before, now, all, ms);

        float From((Vector3 A, Vector3 B, Vector3 C)[] skin, Vector3 at)
        {
            at /= scale;
            float best = float.MaxValue;
            foreach ((Vector3 a, Vector3 b, Vector3 c) in skin) best = Math.Min(best, at.DistanceSquaredTo(Nearest(at, a, b, c)));
            return Mathf.Sqrt(best) * scale;
        }

        static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, face = ab.Cross(ac);
            if (face.LengthSquared() > 1e-10f)
            {
                Vector3 on = p - face * ((p - a).Dot(face) / face.LengthSquared());
                if (ab.Cross(on - a).Dot(face) >= 0 && (c - b).Cross(on - b).Dot(face) >= 0 && (a - c).Cross(on - c).Dot(face) >= 0) return on;
            }
            Vector3 x = Geometry3D.GetClosestPointToSegment(p, a, b), y = Geometry3D.GetClosestPointToSegment(p, b, c), z = Geometry3D.GetClosestPointToSegment(p, c, a);
            return p.DistanceSquaredTo(x) < p.DistanceSquaredTo(y) ? p.DistanceSquaredTo(x) < p.DistanceSquaredTo(z) ? x : z : p.DistanceSquaredTo(y) < p.DistanceSquaredTo(z) ? y : z;
        }
    }
}
