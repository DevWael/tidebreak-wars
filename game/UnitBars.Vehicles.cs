using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Words over what vehicles do to others. They stand where it happens, say what it is and what helps, and make no sound.
public partial class UnitBars
{
    /// <summary>The last words over a unit that is aimed at or held, for the self-test.</summary>
    public string SaidOfVehicle { get; private set; } = "";

    /// <summary>In ticks: long enough to get off the ice, and short enough to be true.</summary>
    private const int MeltsSoon = 20 * Tide.TicksPerSecond;

    private UnitType TypeOf(Snapshot now, int i) => Battle.Match.World.Types[now.Type[i]];

    private void PaintHold(Snapshot now, HoldView hold)
    {
        string who = hold.By < 0 ? "magnet" : TypeOf(now, hold.By).Name;
        int seconds = Mathf.CeilToInt(hold.Ticks / (float)Tide.TicksPerSecond);
        SaidOfVehicle = hold.Ours ? $"Held by you for {seconds} s: hit it now" : $"Held by a {who} for {seconds} s: destroy the {(hold.By < 0 ? "one who pulls" : "crane")} to free it";
        Banner(Battle.PlaceOf(hold.Unit) + Vector3.Up * (UnitModels.HeightOf(TypeOf(now, hold.Unit)) + 5), "link", SaidOfVehicle, hold.Ours ? Good : Danger, true, hold.Part);
        if (!hold.Ours && hold.By >= 0) Banner(Battle.PlaceOf(hold.By) + Vector3.Up * 12, "attack", who, Danger, false, 0);
    }

    /// <summary>Only for whoever is aimed at. Who aims sees his line.</summary>
    private void PaintCharge(Snapshot now, ChargeView charge)
    {
        if (charge.Ours || charge.At < 0) return;
        SaidOfVehicle = charge.Pulls ? $"A {TypeOf(now, charge.By).Name} reaches for it: destroy the crane or drive away" : $"A {TypeOf(now, charge.By).Name} aims: step out of its line";
        Banner(Battle.PlaceOf(charge.At) + Vector3.Up * (UnitModels.HeightOf(TypeOf(now, charge.At)) + 5), "attack", SaidOfVehicle, Danger, false, charge.Part);
    }
}
