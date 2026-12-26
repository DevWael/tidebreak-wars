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
        if (Battle.GoldAt(cell) is not (>= 0 and var field)) return ("unload here", Gold);
        return Amount(now, field) is var left && left < 60 ? ("nothing left: it grows again slowly", Quiet) : ($"fetch gold here: {left:N0} left", Gold);
    }

    private int Amount(Snapshot now, int field) => (int)(now.Gold[field] * Battle.Match.Gold[field].Full);

    /// <summary>For a mouse that rests on a field without trucks.</summary>
    private string RuleOfGold(Snapshot now, int cell) => Battle.GoldAt(cell) is >= 0 and var field ? $"{Battle.Match.Gold[field].Size switch { GoldSize.Small => "Small", GoldSize.Large => "Large", _ => "Great" }} gold field: {Amount(now, field):N0} left. Gold trucks fetch it by themselves" : "";
}
