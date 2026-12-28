using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What soldiers do besides walking and shooting, for the eye alone: see UnitModels.Soldiers.cs.
public partial class Battle
{
    /// <summary>Tells the drawing what a squad does now. Before it is drawn.</summary>
    private void SayDeed(int i, UnitType type, Vector3 place, int target)
    {
        bool still = !Now.Moving[i];
        int work = still && type.Repairs ? Match.World.HandsOn(i) : -1;
        Deed deed = Now.Crosses[i] == Crossing.Leap ? Deed.Flies
            : Now.Swims[i] && !Now.OnIce[i] ? Deed.Swims
            : Now.Winner >= 0 && Now.Winner == Now.Team[i] && still ? Deed.Cheers
            : type.Repairs ? still && (Now.Active[i] || work >= 0 || Match.World.Order[i] == OrderKind.LayMines) ? Deed.Works : Deed.None
            : Now.Locked[i] || Now.Lies[i] && type.Still > 0 ? Deed.LiesLow
            : Now.Active[i] || type.Hacks > 0 && Now.Hacks.Any(h => h.Hacker == i) || type.Charms > 0 && Now.Charms.Any(c => c.By == i) ? Deed.Special
            : Deed.None;
        float rise = 0;
        if (target >= 0 && target < Now.Count && Now.Alive[target])
        {
            Vector3 to = Now.Place[target];
            rise = Mathf.Atan2(to.Y - place.Y, Math.Max(1, new Vector2(to.X - place.X, to.Z - place.Z).Length()));
        }
        _units.Say(i, deed, rise, deed == Deed.Works && work >= 0 ? Now.Place[work] : null);
    }
}
