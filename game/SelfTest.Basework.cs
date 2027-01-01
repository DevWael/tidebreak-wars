using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The second half of --only=life: the base works while one looks at it, a great weapon shows how far it is loaded, and nothing of it is worked out from far away.
public partial class SelfTest
{
    private async Task CheckBaseLife()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed).With("france", "russia") with { Map = Map.WaddenSea });
        int effects = Video.Get(Setting.Effects);
        Video.Set(Setting.Effects, 2, save: false); // the tests run with the least
        await Frames(4);
        World world = battle.Match.World;
        LifeView life = battle.Life!;
        int home = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.Kind[i] == Mover.Fixed);
        int from = world.Map.CellAt(world.X[home], world.Y[home]);
        int Put(string id)
        {
            int type = world.Types.Find(id);
            float Far(int c) => new Vector2(world.Map.CentreX(c) - world.X[home], world.Map.CentreY(c) - world.Y[home]).LengthSquared();
            int cell = Enumerable.Range(0, world.Map.Cells).Where(c => Far(c) is > 26_000f * 26_000 and < 110_000f * 110_000).OrderBy(Far).First(c => world.CanPlace(type, c));
            return world.Add(type, 0, cell, quietly: true);
        }
        Put("war-hangar");
        int flower = Put("sunflower");
        foreach (string id in (string[])["fusion-plant", "fusion-plant", "fusion-plant", "fusion-plant", "radar-uplink"]) Put(id);
        void Look(float zoom) => battle.LookFrom(new Vector2(world.X[home], world.Y[home]) / 1000, zoom, 0);
        Look(160);

        // ---- The lorry ----

        int most = 0, wrong = 0, gates = 0, unloads = 0;
        GetViewport().Disable3D = true; // nobody looks at the pictures
        for (int end = world.Tick + 150 * Tide.TicksPerSecond; world.Tick < end && (gates == 0 || unloads == 0);)
        {
            await Frames(1);
            most = Math.Max(most, life.Hauling);
            wrong += life.LorriesWrong;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Kind[i] == Mover.Fixed && life.NeedsGate(i)) gates++;
            unloads += life.Unloading;
        }
        Check("a lorry goes from the main building to the works", most is > 0 and <= 2, $"{most} at once");
        Check("a gate opens for it, and two men unload it", gates > 0 && unloads > 0, $"{gates} {unloads}");
        Check("it goes through no building", wrong == 0, $"{wrong}");

        // ---- The weapon ----

        PowerState power = battle.Now.Powers.First(p => p.Player == 0);
        float said = 1 - power.Left / (float)power.Needed, seen = battle.Buildings.LoadOf(flower);
        Check("a great weapon shows the countdown that everybody reads beside the clock", Math.Abs(said - seen) < 0.03f && seen < 0.9f, $"{said:F2} {seen:F2}");
        battle.SkipTo(world.Tick + 60 * Tide.TicksPerSecond);
        await Frames(3);
        Check("and later it shows more", battle.Buildings.LoadOf(flower) > seen + 0.02f, $"{seen:F2} {battle.Buildings.LoadOf(flower):F2}");

        // ---- Far away, and when the match stands still ----

        Look(160);
        int puffs = battle.Breaths;
        await Frames(90);
        int near = battle.Breaths - puffs;
        Look(900);
        await Frames(10);
        puffs = battle.Breaths;
        await Frames(90);
        Check("steam rises from the base, and from far away nobody works it out", near > 0 && battle.Breaths == puffs, $"{near} near, {battle.Breaths - puffs} far");
        Look(160);
        await Frames(5);
        battle.Freeze();
        await Frames(3);
        (float clock, _) = battle.Buildings.ClockOf(flower);
        puffs = battle.Breaths;
        await Frames(20);
        Check("the base stands still while the match does", battle.Buildings.ClockOf(flower).Now == clock && battle.Breaths == puffs, $"{clock:F3} {battle.Buildings.ClockOf(flower).Now:F3} {battle.Breaths - puffs}");
        battle.Freeze();
        Video.Set(Setting.Effects, 0, save: false);
        await Frames(5);
        puffs = battle.Breaths;
        await Frames(60);
        Check("with Effects on Low there is no steam and no lorry", battle.Breaths == puffs && life.Hauling == 0, $"{battle.Breaths - puffs} {life.Hauling}");
        Video.Set(Setting.Effects, effects, save: false);
        GetViewport().Disable3D = false;
    }
}
