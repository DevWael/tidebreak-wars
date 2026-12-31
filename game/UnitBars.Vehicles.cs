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
        int seconds = Mathf.CeilToInt(hold.Ticks / (float)Tide.TicksPerSecond);
        SaidOfVehicle = hold.Ours ? T($"Held {seconds} s: hit it now") : T($"Held {seconds} s: destroy the crane");
        Banner(Battle.PlaceOf(hold.Unit) + Vector3.Up * (UnitModels.HeightOf(TypeOf(now, hold.Unit)) + 5), "link", SaidOfVehicle, hold.Ours ? Good : Danger, true, hold.Part);
        if (!hold.Ours && hold.By >= 0) Banner(Battle.PlaceOf(hold.By) + Vector3.Up * 12, "attack", hold.By == Battle.HoverUnit ? TypeOf(now, hold.By).Name : "", Danger, false, 0);
    }

    /// <summary>Only for whoever is aimed at. Who aims sees his line. A building cannot move aside: there it only says who aims.</summary>
    private void PaintCharge(Snapshot now, ChargeView charge)
    {
        if (charge.Ours || charge.At < 0) return;
        SaidOfVehicle = TypeOf(now, charge.At).IsBuilding ? T(TypeOf(now, charge.By).Name) : charge.Pulls ? T($"{TypeOf(now, charge.By).Name} pulls: drive away") : T($"{TypeOf(now, charge.By).Name} aims: move aside");
        Banner(Battle.PlaceOf(charge.At) + Vector3.Up * (UnitModels.HeightOf(TypeOf(now, charge.At)) + 5), "attack", SaidOfVehicle, Danger, false, charge.Part);
    }
}
