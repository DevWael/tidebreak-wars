using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the mouse says about gold: how much lies there, and what a click with trucks does.
public sealed partial class PointerAdvice
{
    private (string Text, Color Colour)? GoldAdvice(Snapshot now)
    {
        (OrderKind kind, int cell, _) = Battle.Intent();
        if (kind != OrderKind.Harvest) return null;
        if (Battle.GoldAt(cell) is not (>= 0 and var field)) return (T("unload here"), Gold);
        int left = Amount(now, field), at = Battle.Match.Gold[field].Cell;
        // Then they look for other gold, so it says why.
        if (left < 60) return (T("no gold now, it grows again"), Quiet);
        if (IsHeld(now, field)) return (T("enemies there, trucks go elsewhere"), Danger);
        if (Battle.Match.World.Map.IsClosed(Mover.Land, at, now.Tick)) return (T("under water, trucks go elsewhere"), Sea);
        return (T($"get gold here: {left:N0} left"), Gold);
    }

    /// <summary>The same question that a truck asks: see IsHeldByEnemy.</summary>
    private bool IsHeld(Snapshot now, int field)
    {
        GoldField gold = Battle.Match.Gold[field];
        float reach = gold.Radius / 1000f + 55;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Remembered[i] || now.Team[i] == Battle.Side || now.Kind[i] == Mover.Ship || Battle.Match.World.Types[now.Type[i]] is not { Damage: > 0, Role: not Role.GoldTruck }) continue;
            float dx = now.Place[i].X - gold.X / 1000f, dz = now.Place[i].Z - gold.Y / 1000f;
            if (dx * dx + dz * dz < reach * reach) return true;
        }
        return false;
    }

    private int Amount(Snapshot now, int field) => (int)(now.Gold[field] * Battle.Match.Gold[field].Full);

    /// <summary>For a mouse that rests on a field without trucks.</summary>
    private string RuleOfGold(Snapshot now, int cell) => Battle.GoldAt(cell) is >= 0 and var field ? Battle.Match.Gold[field].Size switch
    {
        GoldSize.Small => T($"Small gold field: {Amount(now, field):N0} left"), GoldSize.Large => T($"Large gold field: {Amount(now, field):N0} left"), _ => T($"Very large gold field: {Amount(now, field):N0} left"),
    } : "";
}
