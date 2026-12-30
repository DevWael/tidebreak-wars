using Godot;
using TidebreakWars.Rules;
using static TidebreakWars.Game.Look;

namespace TidebreakWars.Game;

public partial class UnitBars
{
    /// <summary>What was stolen stands over the building as long as it works, and what a watched enemy builds.</summary>
    private void PaintSpies(Snapshot now)
    {
        foreach (TheftView theft in now.Thefts)
        {
            if (theft.Building < 0 || theft.What is Loot.Money or Loot.Clock) continue;
            Color colour = theft.Ours ? Good : Danger;
            Banner(Over(now, theft.Building), Battle.SignOf(theft.What), T($"{Mathf.CeilToInt(theft.Left / (float)Tide.TicksPerSecond)} s"), colour, true, theft.Part);
        }
        foreach (SecretView secret in now.Secrets)
            if (!now.Thefts.Exists(t => t.Building == secret.Maker)) Banner(Over(now, secret.Maker), Icons.Of(Battle.Match.World.Types[secret.Type]), T(Battle.Match.World.Types[secret.Type].Name), Good, true, secret.Part);
        foreach ((string sign, Vector3 place, float part) in Battle.FlyingLoot)
        {
            if (!Hud.Sight.See(place, out Vector2 at)) continue;
            float size = Mathf.Lerp(46, 20, part);
            Disc(this, at, size * 0.62f, new Color(Dark, 0.8f));
            Icon(this, sign, at, size, Gold);
        }
        foreach ((int unit, bool ours) in Battle.JustStolen) Banner(Battle.PlaceOf(unit) + Vector3.Up * 7, "mask", "", ours ? Good : Danger, false, 1);
        for (int i = 0; i < now.Count; i++)
            if (now.Alive[i] && now.Robbery[i] > 0) Banner(Battle.PlaceOf(i) + Vector3.Up * 6, "mask", "", now.Team[i] == Sides.Own ? Good : Danger, true, now.Robbery[i]);
    }

    private Vector3 Over(Snapshot now, int building) => now.Place[building] + Vector3.Up * (5 + Battle.Match.World.Types[now.Type[building]].Wide * 0.5f);
}
