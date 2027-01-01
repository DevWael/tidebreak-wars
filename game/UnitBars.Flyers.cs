using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Words over what the new aircraft do to others. They say what happens and what helps, and make no sound.
public partial class UnitBars
{
    /// <summary>The last words over somebody on a hook, for the self-test.</summary>
    public string SaidOfLift { get; private set; } = "";

    private void PaintLift(Snapshot now, int by)
    {
        int load = now.Slung[by];
        if (load < 0 || !now.Alive[load] || now.Hook[by] <= 0) return;
        bool mine = now.Team[load] == Sides.Own, ours = now.Team[by] == Sides.Own, held = now.Hook[by] >= 1;
        if (mine && ours && held) return;                   // a friend is on his way: that needs no words
        string who = Battle.Match.World.Types[now.Type[by]].Name;
        SaidOfLift = mine && !ours ? held ? T($"Shoot down the {who}") : T($"{who}: drive away") : held ? T("Hangs on the hook") : T("Lifts it");
        Banner(Battle.PlaceOf(load) + Vector3.Up * (UnitModels.HeightOf(Battle.Match.World.Types[now.Type[load]]) + (held ? 12 : 5)), "link", SaidOfLift, mine && !ours ? Danger : Good, held, now.Hook[by]);
    }

    private void PaintField(FieldView field)
    {
        if (field.Ours || field.Helps) return;              // his own ice needs no words, and a crate is easy to see
        if (Battle.HasBuildingAt(field.Place, field.Radius)) return; // nobody drives there, and the building that is hit has to be seen
        Banner(field.Place + new Vector3(0, 1, field.Radius * 0.75f), "scatter", T($"Ice {Mathf.CeilToInt(field.Left / (float)Tide.TicksPerSecond)} s: drive around"), Gold, true, field.Left / (float)Math.Max(1, Battle.Now.Tick - field.Since + field.Left));
    }
}
