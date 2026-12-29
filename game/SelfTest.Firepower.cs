using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=firepower: every weapon shows itself at the barrel and where it lands, in the moment that the rules say, and a great battle has a limit.
public partial class SelfTest
{
    private async Task CheckFirepower()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(Seed), open: true);
        HideWorld(battle);
        World world = battle.Match.World;
        int home = world.Map.Home(0, Mover.Land);
        var middle = new Vector2(world.Map.CentreX(home) / 1000f, world.Map.CentreY(home) / 1000f);
        battle.LookFrom(middle, 205, 0);
        await Frames(6);
        battle.Paused = true;
        int target = world.Add(world.Types.Find("bulwark"), 1, home + 12), number = 0;
        var silent = new List<string>();
        var late = new List<string>();
        var lost = new List<string>();
        foreach (Weapon gun in world.Types.Weapons)
        {
            if (world.Types.All.FirstOrDefault(t => t.Guns.Contains(gun)) is not { IsGiant: false } owner || gun.Id == "snare-hold") continue; // a net only closes
            battle.SkipTo(world.Tick);
            int unit = world.Add(owner.Index, 0, home - 6);
            world.Health[target] = world.TypeOf(target).Health * 100;
            battle.ReadForShow();
            await Frames(1); // buildings know their barrel when they have been drawn
            int before = battle.BornOfShots;
            battle.FireForShow(gun, unit, target, 4);
            // Bombs only fall: they have nothing at the barrel.
            if (battle.BornOfShots == before && gun.Flight != Flight.Bomb) silent.Add($"{gun.Id} at the barrel");
            before = battle.BornOfShots;
            battle.HitForShow(gun, target);
            if (battle.BornOfShots == before && gun.Flight is not (Flight.Beam or Flight.Lightning or Flight.Flame) && gun.Id != "light-blade") silent.Add($"{gun.Id} at the target");
            // What flies is at the target in the tick in which the rules let it land. The unit may have fired by itself too.
            int[] times = [.. world.Shots.Where(s => s.Gun == gun.Index).Select(s => s.Land - s.Start)];
            if (gun.Flight is Flight.Bolt or Flight.Shell or Flight.Missile or Flight.Rocket && !times.Any(t => Math.Abs(battle.LastFlight - t) < 0.01f)) late.Add($"{gun.Id}: {battle.LastFlight:F1} ticks, not {string.Join(" or ", times)}");
            // A fast aircraft is no longer where it fired, and all its shots leave the barrel in this moment.
            if (gun.Flight is Flight.Bolt or Flight.Shell or Flight.Missile or Flight.Rocket && (battle.LastVolley.Rounds != Math.Clamp(gun.Volley, 1, 16) || Math.Abs(battle.LastVolley.Wait) > 0.001f)) lost.Add($"{gun.Id}: {battle.LastVolley.Rounds} of {gun.Volley}, after {battle.LastVolley.Wait:F2} s");
            if (gun.Id == "rocket-rack")
            {
                // The match stands still: nothing new may come out of an engine.
                int still = battle.BornOfShots;
                await Frames(5);
                Check("rockets do not burn brighter while the match stands still", battle.BornOfShots == still, $"{battle.BornOfShots - still} new");
            }
            world.Shots.Clear();
            world.Health[unit] = 1;
            world.Alive[unit] = false;
            number++;
            if (battle.Match.Winner >= 0) break;
        }
        Check("every weapon shows its shot and its hit", number > 90 && silent.Count == 0, $"{number} weapons; {string.Join("; ", silent.Take(8))}");
        Check("a shot lands in the picture when it lands in the rules", late.Count == 0, string.Join("; ", late.Take(8)));

        Check("every shot of a volley is found, however fast the unit is", lost.Count == 0, string.Join("; ", lost.Take(8)));

        // Four hundred great shots in one moment.
        Weapon great = world.Types.Weapons.First(w => w.Id == "rocket-rack");
        battle.ReadForShow();
        ulong began = Time.GetTicksUsec();
        for (int n = 0; n < 400; n++) battle.HitForShow(great, target);
        double cost = (Time.GetTicksUsec() - began) / 1000.0;
        (int haze, int glow) = battle.LoadOfShots;
        GD.Print($"     400 hits of rockets in one moment: {cost:F1} ms, {haze} of {Effects.MostHaze} that cover, {glow} of {Effects.MostGlow} that shine");
        Check("a great battle has a limit", haze <= Effects.MostHaze && glow <= Effects.MostGlow);
        // Smoke is thin over whoever lives, and thick again where he fell.
        world.Health[target] = world.TypeOf(target).Health * 100;
        battle.ReadForShow();
        await Frames(2);
        Clearings living = battle.Smoke.Living;
        Vector3 there = battle.Now.Place[target];
        float over = living.At(there), beside = living.At(there + new Vector3(0, 0, 60));
        world.Alive[target] = false;
        battle.ReadForShow();
        await Frames(2);
        Check("smoke is thin over the living, and only there", over > 0.9f && beside < 0.1f && living.At(there) < 0.1f, $"{over:F2} over it, {beside:F2} beside it, {living.At(there):F2} when it is gone");
        began = Time.GetTicksUsec();
        for (int n = 0; n < 50; n++) living.Show(battle.Now, world.Types, new Rect2(there.X - 200, there.Z - 200, 400, 400), new Vector3(n * 5, 150, 0), 0);
        GD.Print($"     where the living stand, {battle.Now.Alive.Take(battle.Now.Count).Count(a => a)} units: {(Time.GetTicksUsec() - began) / 50000.0:F2} ms each time");
        await Frames(4);
    }
}
