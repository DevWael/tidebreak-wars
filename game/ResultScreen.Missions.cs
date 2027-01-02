using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The end of a mission: the word, one line about it, and the way on. No table: nobody counts here.
public sealed partial class ResultScreen
{
    public event Action? Onward, Missions;

    private void BuildMission(MissionPlan mission, bool won, Control root, VBoxContainer into)
    {
        if (battle.LastWord != null) AddLastWord(Table(into));
        if (mission.IsSharp) AddStars(mission, into, WideTable);
        if (battle.Race != null) into.AddChild(new RaceBoard(battle.Race) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        // The same order as after every match: out and what few people need, at the right what comes next.
        SlabFoot steel = Steel(root, battle.Race != null ? T("Back to the table") : T("Main menu"), 0);
        if (Film != null) steel.Small(T("Film"), "film", () => Film()).Name = "Film"; // no text
        if (battle.Together == null && battle.Race == null && mission.Order == null) steel.Small(T("Missions"), "flag", () => Missions?.Invoke()).Name = "Missions"; // no text
        Menu.Gap(steel.Keys);
        bool onward = won && (battle.Together != null ? mission.Next : mission.Onward) != null && battle.Race == null; // the very last has none
        if (battle.Together != null)
        {
            // All go back to the table. After a victory the next mission lies there.
            Button table = steel.Begin(onward ? T("Next mission") : T("Play again"), () => Again?.Invoke());
            ShowAwaited(table);
            table.Name = "Again"; // no text
            return;
        }
        // Somebody who has done an order finds three new ones, and the same number is still the same order.
        if (mission.Order != null)
        {
            steel.Small(T("Play again"), "again", () => Again?.Invoke()).Name = "Again"; // no text
            steel.Begin(T("New orders"), () => Missions?.Invoke()).Name = "Onward"; // no text
            return;
        }
        if (!onward) { steel.Begin(T("Play again"), () => Again?.Invoke()).Name = "Again"; return; } // no text
        steel.Small(T("Play again"), "again", () => Again?.Invoke()).Name = "Again"; // no text
        steel.Begin(mission.IsSharp ? T("Next battle") : T("Next mission"), () => Onward?.Invoke()).Name = "Onward"; // no text
    }

    /// <summary>The three stars, with what each is for. Those of this try are gold and the new ones come one after the other; one from an earlier try is only an edge.</summary>
    private void AddStars(MissionPlan mission, VBoxContainer into, float wide)
    {
        HBoxContainer row = Menu.Row(into, 12);
        row.CustomMinimumSize = new Vector2(wide, 0);
        int had = Campaign.StarsOf(mission), news = Campaign.NewStars, now = battle.Match.Stars;
        for (int n = 0, late = 0; n < 3; n++)
        {
            bool isNew = (news >> n & 1) != 0;
            row.AddChild(new MissionScreen.StarPlate(mission, n, (had >> n & 1) != 0, isNew ? late++ : -1, true, (had & ~now) >> n & 1) { SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = $"Star{n}" }); // no text
        }
    }

    /// <summary>The key that begins a sharp battle anew works here too.</summary>
    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key || !battle.IsRetry(key)) return;
        GetViewport().SetInputAsHandled();
        Again?.Invoke();
    }
}
