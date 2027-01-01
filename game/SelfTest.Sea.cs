using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=sea: the swell of every map, who wades, the gulls, and the light of the morning. How it looks is for eyes: see docs/sea-sky.md.
public partial class SelfTest
{
    private async Task CheckSea()
    {
        // The swell: later at the beach than far out, strong where the sea is open, nearly nothing behind the land.
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice))
        {
            Landscape land = Landscape.Of(plan.Title);
            SeaField sea = await SeaField.Of(land);
            var all = new List<float>();
            for (float z = 10; z < land.MapHigh; z += 20) for (float x = 10; x < land.MapWide; x += 20) if (land.HeightAt(x, z) < 2.5f) all.Add(sea.At(x, z, 3).Strong);
            all.Sort();
            float calm = all[all.Count / 10], open = all[all.Count * 19 / 20];
            Check($"{plan.Title}: waves do not run backwards while the sea falls", sea.LargestStep < 20, $"{sea.LargestStep:F1} s of 30");
            (int wrong, int wound) = sea.ShelvesWrong();
            Check($"{plan.Title}: the edge of the shallows winds, but no way for tanks looks deep", wrong == 0 && wound > 0, $"{wrong} cells wrong, {wound} drawn otherwise than they are");
            int pools = sea.PoolsAbove(Landscape.FloodLine + 0.5f);
            Check($"{plan.Title}: open sea and calm places, and no pool on high ground", open > 0.35f && calm < open - 0.25f && pools == 0, $"calm {calm:F2}, open {open:F2}, pools {pools}");
        }

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = "Wadden Sea" });
        await Frames(4);
        Check("a match by day begins with a low sun and mist on the water", battle.Dawn > 0.2f && battle.Night == null, $"{battle.Dawn}");
        SeaLife life = battle.SeaLife;
        Check("the spray has its places", life.SprayPlaces > 100, $"{life.SprayPlaces}");

        World world = battle.Match.World;
        Map map = world.Map;
        int wet = Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.CanPark(Mover.Tank, c) && map.Ground[c] is > 1200 and < 1900).OrderBy(c => Math.Abs(c % map.Width - map.Wide / 2) + Math.Abs(c / map.Width - map.High / 2)).First();
        int tank = world.Add(world.Types.Find("halberd"), Battle.Player, wet);
        (world.X[tank], world.Y[tank], world.Stances[tank]) = (Map.CentreX(wet), Map.CentreY(wet), Stance.HoldGround);
        battle.LookFrom(new Vector2(Map.CentreX(wet), Map.CentreY(wet)) / 1000, 60, 0);
        battle.SkipTo(100 * Tide.TicksPerSecond);
        await Frames(4);
        bool dry = life.Wading == 0;
        int shallow = Enumerable.Range(0, Tide.Cycle).First(t => map.Clock.Level(t) - map.Ground[wet] > 500);
        battle.SkipTo(shallow);
        await Frames(4);
        Check("a tank has rings around it in shallow water, and none on dry sand", dry && world.Alive[tank] && life.Wading > 0, $"dry {dry}, wading {life.Wading}");
        Shoot("sea-wade");

        Vector3 home = life.Homes.MinBy(h => h.DistanceTo(new Vector3(map.Wide, 0, map.High)));
        battle.LookFrom(new Vector2(home.X, home.Z), 60, 0);
        await Frames(3);
        Check("gulls rest near the water", life.Gulls > 0, $"{life.Gulls}");
        life.Scare(home);
        await Until(() => life.Aloft > 0, 10);
        Check("they fly up when a gun fires near", life.Aloft > 0);
        Shoot("sea-gulls");

        battle.SkipTo(8 * 60 * Tide.TicksPerSecond);
        await Frames(4);
        Check("after some minutes the mist is gone", battle.Dawn == 0, $"{battle.Dawn}");
        Shoot("sea-day");

        int water = Video.Get(Setting.Water);
        Video.Set(Setting.Water, 1, save: false);
        await Frames(2);
        Vector4 clear = battle.CloudShade;
        WeatherView.Forced = (WeatherKind.Rain, 60, false);
        await Until(() => battle.Weather.Now.Strength > 0.9f, 20);
        await Frames(3);
        Check("in the rain shadows of clouds cross the land too, and no weaker ones", clear.Z > 0.2f && battle.CloudShade.Z > clear.Z && battle.CloudShade.Z < 0.6f, $"{clear.Z} {battle.CloudShade.Z}");
        WeatherView.Forced = null;
        Video.Set(Setting.Water, water, save: false);
    }
}
