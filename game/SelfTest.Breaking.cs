using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=breaking: every model falls apart, nothing hangs in the air, and there is never more of it than there is room for.
public partial class SelfTest
{
    private async Task CheckBreaking()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed));
        HideWorld(battle);
        await Frames(6);
        World world = battle.Match.World;
        int home = world.Map.Home(0, Mover.Land);

        // Each model: cut, and once broken in each way that it can break.
        var wrong = new List<string>();
        var clock = new Stopwatch();
        double cut = 0, slowest = 0, fall = 0, slowestFall = 0;
        int models = 0, most = 0, done = 0;
        foreach (UnitType type in Enumerable.Range(0, world.Types.Count).Select(t => world.Types[t]).DistinctBy(t => t.Model))
        {
            if (battle.SkinToBreak(type) is not { } skin) continue;
            CutModel.Raw raw = CutModel.Read(skin.Levels, skin.Triangles);
            models++;
            clock.Restart();
            CutModel model = await Beside.Run(() => new CutModel(raw, skin.Manner));
            (cut, slowest, most) = (cut + clock.Elapsed.TotalMilliseconds, Math.Max(slowest, clock.Elapsed.TotalMilliseconds), Math.Max(most, model.Triangles));
            if (model.Pieces.Length is < 2 or > CutModel.Most) wrong.Add($"{type.Model} has {model.Pieces.Length} pieces");
            if (!type.IsBuilding && model.Pieces.Any(p => p.Kind is Piece.Frame or Piece.Rubble)) wrong.Add($"{type.Model} has the floors and stones of a house in it");
            if (model.Triangles > 16_000) wrong.Add($"{type.Model} has {model.Triangles} triangles in pieces");
            Ruin[] ways = type.Mover switch { Mover.Fixed => [Ruin.Fold, Ruin.Topple, Ruin.Burst, Ruin.Wound], Mover.Ship => [Ruin.Ship], Mover.Air => [Ruin.Crash, Ruin.Fold], _ => [Ruin.Vehicle] };
            for (int n = 0; n < ways.Length * 2; n++)
            {
                Ruin how = ways[n % ways.Length];
                float level = how == Ruin.Ship ? n * 9 : -20;
                var stands = new Transform3D(new Basis(Vector3.Up, n * 1.3f), new Vector3(100, how == Ruin.Crash ? 14 : how == Ruin.Ship ? level : 0, 100));
                clock.Restart();
                var way = new Collapse(model, new Collapse.Scene(how, stands, default, (_, at) => at, (_, _) => 0, level, new Vector3(80, 0, 90), n * 77 + models, how == Ruin.Crash ? new Vector3(12, 0, 9) : default, Harm: 1 + n / ways.Length, End: (n + models) % 3, Down: how == Ruin.Crash ? (FallKind)((n + models) % 7) : FallKind.Spiral));
                if (how == Ruin.Crash && way.Bang is < 0.9f or > 4.5f) wrong.Add($"{type.Model} needs {way.Bang:F1} s to come down");
                byte[] picture = way.ToPicture();
                (fall, slowestFall, done) = (fall + clock.Elapsed.TotalMilliseconds, Math.Max(slowestFall, clock.Elapsed.TotalMilliseconds), done + 1);
                foreach (Half value in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(picture)) if (!Half.IsFinite(value)) { wrong.Add($"{type.Model} breaks into nothing ({how})"); break; }
                // Everything that has come off lies on the ground at the end; the posts of a pier are below it from the beginning.
                if (how is Ruin.Fold or Ruin.Topple or Ruin.Burst or Ruin.Crash)
                    for (int p = 0; p < model.Pieces.Length; p++)
                    {
                        Vector3 at = way.PlaceOf(p, 99);
                        float half = model.Pieces[p].Half.Length();
                        // In a ruin an upper piece of a wall may stand on a lower one that stands.
                        bool carried = way.Stands(p) && Enumerable.Range(0, model.Pieces.Length).Any(q => q != p && way.Stands(q) && way.PlaceOf(q, 99) is var under && under.Y < at.Y && under.Y + model.Pieces[q].Half.Y > at.Y - model.Pieces[p].Half.Y - 0.12f * model.Box.Size.Y - 0.6f && new Vector2(under.X - at.X, under.Z - at.Z).Length() < model.Pieces[q].Half.Length() + 1);
                        if (at.Y > half + 2.6f && !carried || at.Y < Math.Min(0, model.Pieces[p].Middle.Y) - half - 1) { wrong.Add($"a piece of {type.Model} ends {at.Y:F1} m high ({how})"); break; }
                    }
            }
        }
        GD.Print($"     {models} models cut in {cut / models:F1} ms each, the slowest in {slowest:F0}, up to {most} triangles; {done} falls worked out in {fall / done:F1} ms each, the slowest in {slowestFall:F0}");
        Check("every model breaks into pieces that come to rest", models > 60 && wrong.Count == 0, string.Join("; ", wrong.Take(8)));

        // Ruins find these names in the paint of what is whole: see Breakage.Broke.
        string Code(string name) => battle.SkinShader(world.Types[world.Types.Find(name)]);
        Check("the paint of ruins knows the paint of units and buildings", Code("halberd").Contains("#define burnt ") && new[] { "burnt", "hurt", "unlit" }.All(w => Code("barracks").Contains($"varying flat float {w};")));

        // A building that is hit loses pieces, and is whole again when it was repaired.
        battle.Paused = true;
        await Frames(3);
        int house = world.Add(world.Types.Find("barracks"), 0, home + 14 * Map.Width);
        battle.Paused = false;
        await Until(() => battle.Now.Count > house && battle.Now.Alive[house] && battle.ReadyToBreak(world.TypeOf(house)), 400);
        world.Health[house] = world.TypeOf(house).Health * 38;
        await Until(() => battle.Breaking.All.Any(b => b.Lives && battle.Breaking.Shows(b)) && battle.Buildings.InPieces.Contains(house), 300);
        Check("a badly hit building stands with holes", battle.Buildings.InPieces.Contains(house));
        world.Health[house] = world.TypeOf(house).Health * 100;
        await Until(() => !battle.Buildings.InPieces.Contains(house), 200);
        Check("a repaired one is whole again", !battle.Buildings.InPieces.Contains(house) && battle.Breaking.All.All(b => !b.Lives));
        battle.Wreck(house);
        await Until(() => battle.Breaking.All.Any(b => battle.Breaking.Shows(b)), 200);
        Check("a lost one lies in pieces", battle.Breaking.All.Count(b => battle.Breaking.Shows(b)) == 1);

        // It stands still with the match.
        battle.Paused = true;
        await Frames(4);
        double now = battle.MatchClock;
        await Frames(20);
        Check("ruins stand still in a pause", battle.MatchClock == now && battle.Breaking.All.Count > 0);

        // Hundreds are lost in one moment: there is never more than there is room for, and the picture does not wait.
        string[] kinds = ["halberd", "bulwark", "mule", "panther", "gun-truck", "thunderhead"];
        int[] lost = [.. Enumerable.Range(0, 240).Select(n => world.Add(world.Types.Find(kinds[n % kinds.Length]), 0, home + (6 + n / 20 * 2) * Map.Width + n % 20 * 2 - 20))];
        battle.Paused = false;
        await Until(() => battle.Now.Count > lost[^1] && kinds.All(k => battle.ReadyToBreak(world.Types[world.Types.Find(k)])), 600);
        int before = battle.GetChildren().Count;
        foreach (int unit in lost) battle.Wreck(unit);
        double worst = 0;
        int all = 0;
        for (int n = 0; n < 40; n++)
        {
            await Frames(1);
            all = Math.Max(all, battle.Breaking.All.Count);
            worst = Math.Max(worst, battle.BreakingCost);
        }
        GD.Print($"     240 tanks lost at once: {all} of them in pieces, at most {worst:F1} ms of a picture for that");

        // Twelve buildings are badly hit in one moment, and then lost in one.
        string[] built = ["foundry", "war-hangar", "drill-hall", "bastion"];
        int[] town = [.. Enumerable.Range(0, 12).Select(n => world.Add(world.Types.Find(built[n % built.Length]), 0, home + (52 + n / 4 * 14) * Map.Width + n % 4 * 16 - 30))];
        await Until(() => battle.Now.Count > town[^1] && built.All(k => battle.ReadyToBreak(world.Types[world.Types.Find(k)])), 600);
        double hit = 0, fell = 0;
        foreach (int one in town) world.Health[one] = world.TypeOf(one).Health * 20;
        for (int n = 0; n < 60; n++) { await Frames(1); hit = Math.Max(hit, battle.BreakingCost); }
        foreach (int one in town) battle.Wreck(one);
        for (int n = 0; n < 200; n++) { await Frames(1); fell = Math.Max(fell, battle.BreakingCost); }
        GD.Print($"     12 buildings hit at once: at most {hit:F1} ms of a picture; lost at once: at most {fell:F1} ms");
        Check("there is a limit for what lies in pieces", all is > 10 and <= Breakage.Slots && battle.GetChildren().Count == before, $"{all}, {battle.GetChildren().Count - before} more things: {string.Join(" ", battle.GetChildren().TakeLast(3).Select(c => c.GetType().Name))}");
        Check("many losses at once hold up no picture", worst < 60, $"{worst:F1} ms");

        // More badly hit buildings than may have holes, and then some that were hit before anybody has ever drawn them.
        int seen = _errors.Seen.Length, power = battle.Match.Own(0, Role.Power);
        int[] free = [.. Enumerable.Range(0, Map.Cells).Where(c => c % world.Map.Width % 6 == 0 && c / world.Map.Width % 6 == 0).OrderBy(c => world.Map.Between(c, home)).Take(60)];
        foreach (int[] some in free.Chunk(40))
        {
            int[] hurt = [.. some.Select(c => world.Add(power, 0, c))];
            foreach (int slot in hurt) world.Health[slot] = world.TypeOf(slot).Health / 5;
            battle.SkipTo(battle.Now.Tick + 20);
            await Until(() => battle.Now.Count > hurt[^1] && battle.Now.Alive[hurt[^1]], 60);
            await Frames(90);
        }
        Check("buildings that are hit before their first picture burn and break like all others", free.Length == 60 && _errors.Seen.Length == seen, string.Join("; ", _errors.Seen[seen..]));
    }
}
