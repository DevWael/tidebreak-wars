using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=life: the people of the land live, hide from the war, come back, and follow the tide.
public partial class SelfTest
{
    private async Task CheckLife()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Bay of the Mount" }); // nobody else gives orders
        Video.Set(Setting.Scenery, 2, save: false);
        await Frames(4);
        World world = battle.Match.World;
        LifeView life = battle.Life!;
        life.Settle();
        LifePlan plan = life.Plan!;
        LifePlan.Village village = plan.Villages.MaxBy(v => v.Homes.Length)!;
        Vector3 middle = village.Middle;
        battle.LookFrom(new Vector2(middle.X, middle.Z), 110, 0);
        // A second and a quarter of the match at a time: life goes no faster.
        async Task Play(Func<bool> done, int seconds) { for (float s = 0; s < seconds && !done() && battle.Match.Winner < 0; s += 1.25f) { battle.SkipTo(battle.Now.Tick + 25); await Frames(2); } }

        Check("people, boats, animals and things are on the map", plan.People.Count > 30 && plan.Boats.Count > 2 && plan.Herds.Count > 0 && plan.Props.Count > 10, $"{plan.People.Count} {plan.Boats.Count} {plan.Herds.Count} {plan.Props.Count}");
        Check("nobody lives in the sea", plan.Homes.All(h => h.Door.Y > Landscape.FloodLine) && plan.People.Where(p => p.Task != LifeTask.Pick).All(p => p.Way.Lowest > Landscape.FloodLine - 0.05f), "");
        Check("everybody begins and ends his way at a house", plan.People.All(p => new Vector2(p.Way.Start.X - plan.Homes[p.Home].Place.X, p.Way.Start.Z - plan.Homes[p.Home].Place.Z).Length() < 16));
        await Play(() => false, 6);
        int outside = life.Outside, drawn = life.Crowd.Drawn, calls = life.Crowd.Calls;
        Check("many are outside in peace", outside > plan.People.Count / 4, $"{outside} of {plan.People.Count}");
        Check("they are drawn in few calls", drawn > 12 && calls < 45 && life.Crowd.Triangles < 90_000, $"{drawn} in {calls} calls with {life.Crowd.Triangles} triangles");
        Shoot("life-peace");

        // Far away nothing of it is drawn.
        battle.LookFrom(new Vector2(60, 60), 60, 0);
        await Frames(2);
        int far = life.Crowd.Drawn;
        battle.LookFrom(new Vector2(middle.X, middle.Z), 110, 0);
        await Frames(2);
        Check("nothing is drawn where nobody looks", far < drawn / 2, $"{far} {drawn}");

        Video.Set(Setting.Scenery, 0, save: false);
        await Frames(2);
        int few = life.Crowd.Drawn;
        Video.Set(Setting.Scenery, 2, save: false);
        await Frames(2);
        Check("the Scenery setting thins them", few < drawn * 0.7f && life.Crowd.Drawn > few, $"{few} {life.Crowd.Drawn}");

        // ---- The war comes ----

        int ajar = life.DoorsOpen(village.Number);
        int bells = 0, cell = plan.Homes[village.Homes[0]].Cell;
        life.Alarmed += place => { if (place == village.Middle) bells++; };
        int tank = world.Add(world.Types.Find("bulwark"), 1, cell);
        world.Stances[tank] = Stance.HoldFire;
        await Play(() => battle.Now.Tick > 0 && life.IsDark(village.Number), 6);
        Check("an enemy whom the player does not see frightens nobody", !battle.Now.Alive[tank] && !life.IsDark(village.Number) && bells == 0, $"{battle.Now.Alive[tank]} {life.IsDark(village.Number)}");
        int eye = world.Add(world.Types.Find("gull"), 0, cell);
        await Play(() => life.IsDark(village.Number), 6);
        int ran = life.Running;
        Shoot("life-alarm");
        Check("they run when it is seen, and the bell rings once", battle.Now.Alive[tank] && life.IsDark(village.Number) && ran > 3 && bells == 1, $"{ran} {bells}");
        bool Empty() => Enumerable.Range(0, plan.People.Count).All(n => plan.People[n].Village != village.Number || life.IsInside(n));
        await Play(Empty, 45);
        Check("half a minute later the street is empty, and its lamps are out", Empty() && village.Homes.All(h => life.IsDarkAt(plan.Homes[h].Place)));
        Check("its doors stood open in peace, and now all of them are shut", ajar > 0 && life.DoorsOpen(village.Number) == 0, $"{ajar} {life.DoorsOpen(village.Number)}");
        int home = battle.Map.Home(1, Mover.Land);
        (world.X[tank], world.Y[tank]) = (battle.Map.CentreX(home), battle.Map.CentreY(home)); // it is gone
        await Play(() => !life.IsDark(village.Number), 30);
        Check("they do not come back at once", life.IsDark(village.Number));
        await Play(() => !Empty(), 200);
        Check("when it has been quiet for a while they do", !Empty() && !life.IsDark(village.Number));
        await Play(() => life.Sweeping(village.Number) > 0, 120);
        Check("and somebody sweeps before a door", life.Sweeping(village.Number) > 0, $"{plan.People.Count(p => p.Task == LifeTask.Sweep && p.Village == village.Number)}");

        // ---- The tide ----

        int wrong = 0;
        async Task At(int moment) { battle.SkipTo(battle.Now.Tick + battle.Tides.Until(moment, battle.Now.Tick)); await Frames(3); }
        await At(Tide.FloodAt + 60 * Tide.TicksPerSecond);
        int flood = life.AtSea;
        // An alarm at Flood that lasts until the water has gone: nobody may come home over dry sand.
        (world.X[tank], world.Y[tank]) = (battle.Map.CentreX(cell), battle.Map.CentreY(cell));
        int again = world.Add(world.Types.Find("gull"), 0, cell);
        await Play(() => { wrong += life.BoatsWrong; return false; }, 20);
        await At(0);
        (world.X[tank], world.Y[tank]) = (battle.Map.CentreX(home), battle.Map.CentreY(home));
        await Play(() => { wrong += life.BoatsWrong; return false; }, 60);
        await At(Tide.RisingAt - 20 * Tide.TicksPerSecond);
        int ebb = life.AtSea;
        Check("the boats are out at Flood, and fewer at Ebb", flood > ebb, $"{flood} at Flood, {ebb} at Ebb");
        Check("none lies with its keel in the ground at sea, and none floats over the sand", wrong + life.BoatsWrong == 0, $"{wrong} {life.BoatsWrong}");

        LifeWay[] roads = [.. life.Plan!.Trips.Where(t => !t.Farm).Select(t => t.Way)];
        Check("no car stands in the sea when it rests", roads.Length > 0 && life.CarsWet == 0 && roads.All(w => Math.Min(w.Start.Y, w.End.Y) > Landscape.FloodLine + 0.3f), $"{roads.Length} roads, {life.CarsWet} wet, lowest end {roads.Min(w => Math.Min(w.Start.Y, w.End.Y)):F2}");

        // ---- What one finds by chance ----

        Check("somebody paints or flies a kite now and then, and a village has its fire", plan.People.Any(p => p.Task is LifeTask.Kite or LifeTask.Paint) && plan.Fires.Count > 0 && plan.Fires.All(f => f.Place.Y > Landscape.FloodLine), $"{plan.Fires.Count} fires");
        foreach (string title in (string[])["Coral Isles", "Ember Island"])
        {
            var map = new Map(title);
            LifePlan other = LifePlan.Of(map, Landscape.Of(map));
            Vector3[] rare = [.. other.Sights.Select(s => s.Place), .. other.People.Where(p => p.Task is LifeTask.Kite or LifeTask.Paint).Select(p => p.Way.End), .. other.Boats.Where(b => b.Kind == LifeKind.WeddingBoat).Select(b => b.Way.Start)];
            Check($"{title}: rare things are rare", rare.Length is > 3 and < 14 && other.Sights.Count > 0, $"{rare.Length}");
            Check($"{title}: whales and dolphins have deep water all around", other.Sights.All(s => Enumerable.Range(0, 24).All(r => Landscape.Of(map).HeightAt(s.Place.X + LifePlan.Wide * Mathf.Sin(r * 0.262f), s.Place.Z + LifePlan.Wide * Mathf.Cos(r * 0.262f)) < -2.5f)));
        }

        // ---- It stands still with the match ----

        battle.Freeze();
        await Frames(3);
        float before = life.Shown;
        await Frames(6);
        Check("life stands still while the match does", life.Shown == before);
        battle.Freeze();
        Check("one picture of it takes little time", life.Cost < 3, $"{life.Cost:F2} ms");
        await CheckBaseLife();
    }
}
