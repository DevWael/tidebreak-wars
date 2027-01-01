using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=rising: every building can be put together, a loaded match goes on in the middle of it, and a sold one goes the way back.
public partial class SelfTest
{
    private async Task CheckRising()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed));
        HideWorld(battle);
        await Frames(6);
        World world = battle.Match.World;
        int home = world.Map.Home(0, Mover.Land);

        // Each model comes apart into plates that all reach their places in time.
        var wrong = new List<string>();
        UnitType[] all = [.. Enumerable.Range(0, world.Types.Count).Select(t => world.Types[t]).Where(t => t.IsBuilding && battle.Buildings.Has(t)).DistinctBy(t => t.Model)];
        var clock = Stopwatch.StartNew();
        int most = 0, loose = 0, early = 0;
        var took = new List<double>();
        foreach (UnitType type in all)
        {
            battle.Buildings.ReadParts(type);
            for (int n = 0; n < 200 && battle.Buildings.RisingOf(type) == null; n++) await Task.Delay(10);
            if (battle.Buildings.RisingOf(type) is not { } parts) { wrong.Add($"{type.Model} is not cut"); continue; }
            most = Math.Max(most, parts.Triangles);
            (loose, early) = (loose + parts.Loose.Before, early + parts.Loose.After);
            if (parts.Loose.After > 0) GD.Print($"     {type.Model}: {parts.Loose.After} of {parts.Loose.Parts} parts come before what holds them ({parts.Loose.Before} by height alone)");
            if (parts.Triangles is < 30 or > 24_000) wrong.Add($"{type.Model} has {parts.Triangles} triangles");
            if (parts.Beats.Any(b => b.At is < 0 or > 1)) wrong.Add($"{type.Model}: a plate comes too late");
            if (BuildingModels.SpanOf(type) is < 1.4f or > 5) wrong.Add($"{type.Model} takes {BuildingModels.SpanOf(type)} s");
            var hand = Stopwatch.StartNew();
            _ = parts.Shape;
            took.Add(hand.Elapsed.TotalMilliseconds);
        }
        // Now and then the computer itself stops for about 20 ms, in about every fifth run. So the slowest one alone says nothing, and the second counts.
        took.Sort();
        (double slowest, double second) = (took[^1], took[^2]);
        GD.Print($"     {all.Length} buildings cut in {clock.Elapsed.TotalMilliseconds / all.Length:F0} ms each beside the drawing, up to {most} triangles; handed over in {slowest:F1} ms at most, the next in {second:F1}; {loose} parts would come before what holds them by height alone, {early} do");
        Check("every building can be put together", all.Length > 40 && wrong.Count == 0, string.Join("; ", wrong.Take(8)));
        Check("nothing on a new building hangs in the air before something holds it", early <= loose / 50, $"{early} parts, {loose} by height alone");
        Check("handing one over does not stop the picture", second < 10, $"{slowest:F1} and {second:F1} ms");

        battle.Paused = true;
        await Frames(3);
        UnitType kind = world.Types[world.Types.Find("war-hangar")];
        int house = world.Add(kind.Index, 0, home + 16 * world.Map.Width);
        battle.Paused = false;
        await Until(() => battle.Now.Count > house && battle.Now.Alive[house] && battle.Buildings.IsRising(house), 200);
        Check("a new building is put together", battle.Buildings.IsRising(house));
        await Until(() => (world.Tick - world.Born[house]) / (float)Tide.TicksPerSecond > BuildingModels.SpanOf(kind) * 0.4f, 400);
        // A save in the middle of it.
        int born = world.Born[house];
        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() is { Trouble: TidebreakWars.Saves.SaveTrouble.None }, 600);
        Battle old = battle;
        await Tap(Key.O, ctrl: true);
        await Done(() => main.GetChildren().OfType<Battle>().Any(n => n != old && !n.IsQueuedForDeletion() && !n.Paused) && !main.HasScreen);
        battle = main.GetChildren().OfType<Battle>().Single(n => !n.IsQueuedForDeletion());
        world = battle.Match.World;
        HideWorld(battle);
        await Until(() => battle.Now.Count > house && battle.Now.Alive[house], 100);
        await Frames(2);
        float age = (world.Tick - world.Born[house]) / (float)Tide.TicksPerSecond;
        Check("a loaded match goes on in the middle of it", battle != old && world.Born[house] == born && (battle.Buildings.IsRising(house) || age >= BuildingModels.SpanOf(kind)) && Battle.Forgotten() is { Length: 0 }, $"{age:F1} s old, {string.Join("; ", Battle.Forgotten())}");
        await Until(() => !battle.Buildings.IsRising(house), 400);
        Check("it stands in time", !battle.Buildings.IsRising(house) && (world.Tick - born) / (float)Tide.TicksPerSecond < BuildingModels.SpanOf(kind) + 1);

        // Sold: it is gone for the rules at once, and for the eye it goes the way back.
        battle.Match.Give(new Command(0, OrderKind.Sell, -1, -1, [world.IdOf(house)]));
        await Until(() => battle.LeavingNow > 0, 200);
        Check("a sold building is taken apart", battle.LeavingNow == 1 && !world.Alive[house], $"{battle.LeavingNow}");
        await Until(() => battle.LeavingNow == 0, 400);
        Check("and is gone after that", battle.LeavingNow == 0);

        // Somebody orders many at once, each of another kind: no picture waits for them.
        battle.Paused = true;
        await Frames(3);
        UnitType[] many = [.. all.Where(t => !t.OnWater && !t.OnVent && !t.IsOfPlace && t.Life == 0).Take(20)];
        for (int n = 0; n < many.Length; n++) world.Add(many[n].Index, (byte)(n % 2), home + (n % 5 - 2) * 16 + (n / 5 + 2) * 16 * world.Map.Width);
        battle.Paused = false;
        Spent.Keep();
        double[] spent = new double[Spent.Names.Length];
        double Took() { Spent.Sum(spent); return spent[(int)Spent.Part.Buildings] + spent[(int)Spent.Part.Effects]; }
        double worst = 0, next = 0, sum = 0, last = Took();
        int pictures = 0;
        for (; pictures < 90; pictures++)
        {
            await Frames(1);
            double all_ = Took(), took_ = all_ - last;
            last = all_;
            (worst, next, sum) = (Math.Max(worst, took_), took_ > worst ? worst : Math.Max(next, took_), sum + took_);
        }
        GD.Print($"     {many.Length} buildings put down at once: {sum / pictures:F2} ms of a picture for buildings and effects, {worst:F1} ms at most, then {next:F1}");
        Check("twenty at once stop no picture", next < 10, $"{worst:F1} and {next:F1} ms");
    }
}
