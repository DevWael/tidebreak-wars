using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Words over what warriors do to others. They stand where it happens, say what it is and what helps, and make no sound.
public partial class UnitBars
{
    /// <summary>The last words over a unit that somebody takes over or leads, for the self-test.</summary>
    public string SaidOfCharm { get; private set; } = "";

    private void PaintCharm(Snapshot now, CharmView charm)
    {
        UnitType type = Battle.Match.World.Types[now.Type[charm.Unit]];
        bool caller = charm.By >= 0 && Battle.Match.World.Types[now.Type[charm.By]].Calls, lost = now.Lent[charm.Unit];
        string them = caller ? "her" : "him", who = charm.By < 0 ? "somebody" : Battle.Match.World.Types[now.Type[charm.By]].Name;
        SaidOfCharm = (charm.Ours, charm.Done) switch
        {
            (true, true) => "Obeys you",
            (true, false) => caller ? "Is called" : "Looks into his eyes",
            (false, true) => lost ? $"Taken by a {who}: hit {them} to free it" : $"Obeys a {who}",
            (false, false) => $"A {who} takes it over: hit {them} or drive away",
        };
        Banner(Battle.PlaceOf(charm.Unit) + Vector3.Up * (UnitModels.HeightOf(type) + 5), "link", SaidOfCharm, charm.Ours ? Good : Danger, charm.Done, charm.Part);
        // Over the one who does it, so that he is found among many soldiers.
        if (!charm.Ours && charm.By >= 0) Banner(Battle.PlaceOf(charm.By) + Vector3.Up * 7, "attack", who, Danger, false, 0);
    }

    private void PaintStorm(StormView storm)
    {
        int seconds = Mathf.CeilToInt(storm.Ticks / (float)Tide.TicksPerSecond);
        Banner(storm.Place + Vector3.Up * 9, "scatter", storm.Ours ? $"Hides you for {seconds} s" : $"Sandstorm {seconds} s: seen only from {World.StormSight / 1000} m", storm.Ours ? Good : Gold, true, storm.Ticks / (float)Math.Max(1, Battle.Now.Tick - storm.Since + storm.Ticks));
    }
}
