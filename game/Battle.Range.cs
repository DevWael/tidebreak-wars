using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Battle
{
    /// <summary>Development only, for the shooting range: a volley leaves as in a match, and the rules let it land.</summary>
    /// <param name="moved">How far the unit has gone since it fired, in m, as a fast aircraft has.</param>
    /// <param name="past">All of it goes past the target, so that one sees what the ground or the water does.</param>
    internal void FireForShow(Weapon gun, int unit, int target, float moved = 0, bool past = false)
    {
        SkipTo(Match.World.Tick); // waits for the rules
        World world = Match.World;
        _alive.Raise(unit);
        Vector3 to = Now.Place[target] + Vector3.Up * 1.8f, from = FireOf(unit, to);
        long dx = world.X[target] - world.X[unit], dy = world.Y[target] - world.Y[unit];
        int time = gun.FlightTicks((int)Math.Sqrt(dx * dx + dy * dy)), begins = Now.Tick - 1; // as in a match: the picture shows the tick before
        // The rules can be a step ahead. The shot has to begin where the picture has it, or it would not be known again in the next one.
        int fromX = Mathf.RoundToInt(Now.Place[unit].X * 1000), fromY = Mathf.RoundToInt(Now.Place[unit].Z * 1000);
        for (int n = 0; n < gun.Volley; n++)
        {
            // Every third one of a volley misses, so that both hits can be seen.
            bool hits = !past && (gun.Volley < 3 || n % 3 != 2);
            int start = begins + n * gun.Spacing, off = hits ? 0 : past ? 5500 : 3500;
            world.Shots.Add(new Shot(gun.Index, world.IdOf(unit), world.Team[unit], 100, target, world.IdOf(target), fromX, fromY, world.X[target] + off, world.Y[target] + off, start, start + time, hits));
            Now.Shots.Add(new ShotView(gun.Index, Now.Team[unit], Now.Place[unit] + Vector3.Left * moved, Now.Place[target] + new Vector3(off, 0, off) / 1000, start, start + time, world.IdOf(unit)));
        }
        Launch(gun, unit, target, from, to, Now.Team[unit]);
        TingeShot(unit, gun, from, to);
    }

    /// <summary>What there is to draw in this moment, for measurements.</summary>
    internal string WorkOfShots => _effects.Count;
    /// <summary>The picture knows whom somebody has just put there.</summary>
    internal void ReadForShow() { SkipTo(Match.World.Tick + 1); Now.Read(Match); }
    internal int MissilesGone(int unit) => _units.Gone(unit);
    internal int RocketsGone(int unit) => _units.Lacks(unit, Match.World.TypeOf(unit));
    internal void ShootForTest(int unit) => _units.Fire(unit, Match.World.TypeOf(unit), Now.Place[unit], Now.Heading[unit], Now.Place[unit] + new Vector3(0, 1, 40), false);
    internal int BornOfShots => _effects.Born;
    internal (int Haze, int Glow) LoadOfShots => _effects.Load;

    internal void HitForShow(Weapon gun, int target) => ShowHit(gun, target, Now.Place[target] + Vector3.Up * 1.8f, false, false);

    /// <summary>How long the last shot that was drawn takes to its target, in ticks.</summary>
    internal float LastFlight => _effects.LastFlight / (float)TickLength;
    internal (int Rounds, float Wait) LastVolley => _effects.LastVolley;
}
