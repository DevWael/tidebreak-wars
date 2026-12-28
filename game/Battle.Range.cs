using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Battle
{
    /// <summary>Development only, for the shooting range: a volley leaves as in a match, and the rules let it land.</summary>
    internal void FireForShow(Weapon gun, int unit, int target)
    {
        SkipTo(Match.World.Tick); // waits for the rules
        World world = Match.World;
        Vector3 to = Now.Place[target] + Vector3.Up * 1.8f, from = FireOf(unit, to);
        long dx = world.X[target] - world.X[unit], dy = world.Y[target] - world.Y[unit];
        int time = gun.FlightTicks((int)Math.Sqrt(dx * dx + dy * dy)), begins = Now.Tick;
        for (int n = 0; n < gun.Volley; n++)
        {
            // Every third one of a volley misses, so that both hits can be seen.
            bool hits = gun.Volley < 3 || n % 3 != 2;
            int start = begins + n * gun.Spacing, off = hits ? 0 : 3500;
            world.Shots.Add(new Shot(gun.Index, world.IdOf(unit), world.Team[unit], 100, target, world.IdOf(target), world.X[unit], world.Y[unit], world.X[target] + off, world.Y[target] + off, start, start + time, hits));
            Now.Shots.Add(new ShotView(gun.Index, Now.Team[unit], Now.Place[unit], Now.Place[target] + new Vector3(off, 0, off) / 1000, start, start + time));
        }
        Launch(gun, unit, target, from, to, Now.Team[unit]);
        TingeShot(unit, gun, from, to);
    }

    /// <summary>What there is to draw in this moment, for measurements.</summary>
    internal string WorkOfShots => _effects.Count;
}
