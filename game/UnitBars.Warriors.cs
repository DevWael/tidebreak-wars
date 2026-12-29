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
        string who = charm.By < 0 ? T("somebody") : Battle.Match.World.Types[now.Type[charm.By]].Name;
        SaidOfCharm = (charm.Ours, charm.Done) switch
        {
            (true, true) => T("Obeys you"),
            (true, false) => caller ? T("Is called") : T("Taking control"),
            (false, true) => lost ? caller ? T($"Taken by {who}: shoot her!") : T($"Taken by {who}: shoot him!") : T($"Obeys a {who}"),
            (false, false) => caller ? T($"{who} takes it over: shoot her!") : T($"{who} takes it over: shoot him!"),
        };
        Banner(Battle.PlaceOf(charm.Unit) + Vector3.Up * (UnitModels.HeightOf(type) + 5), "link", SaidOfCharm, charm.Ours ? Good : Danger, charm.Done, charm.Part);
        // Over the one who does it, so that he is found among many soldiers.
        if (!charm.Ours && charm.By >= 0) Banner(Battle.PlaceOf(charm.By) + Vector3.Up * 7, "attack", charm.By == Battle.HoverUnit ? who : "", Danger, false, 0);
    }

    private void PaintStorm(StormView storm)
    {
        int seconds = Mathf.CeilToInt(storm.Ticks / (float)Tide.TicksPerSecond);
        Banner(storm.Place + Vector3.Up * 9, "scatter", storm.Ours ? T($"Hides you for {seconds} s") : T($"Sandstorm {seconds} s"), storm.Ours ? Good : Gold, true, storm.Ticks / (float)Math.Max(1, Battle.Now.Tick - storm.Since + storm.Ticks));
    }
}
