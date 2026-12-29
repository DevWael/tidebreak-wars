using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The end of a mission: the word, one line about it, and the way on. No table: nobody counts here.
public sealed partial class ResultScreen
{
    public event Action? Onward, Missions;

    private void BuildMission(MissionPlan mission, bool won, VBoxContainer into)
    {
        if (mission.IsSharp) AddStars(mission, into, WideTable);
        if (battle.Race != null) into.AddChild(new RaceBoard(battle.Race) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        // The same order as after every match: out, in quiet letters what few people need, and at the right what comes next.
        HBoxContainer row = Menu.Row(into, 14);
        ComeUp(row, 0);
        Next(battle.Race != null ? T("Back to the table") : T("Main menu"), () => Home?.Invoke(), battle.Race != null ? 290 : 230, "back", "Home"); // no text
        if (Film != null) Menu.Link(row, T("Film"), () => Film(), 21).Name = "Film"; // no text
        if (battle.Together == null && battle.Race == null) Menu.Link(row, T("Missions"), () => Missions?.Invoke(), 21).Name = "Missions"; // no text
        Menu.Gap(row);
        bool onward = won && mission.Next != null && battle.Race == null; // the last of a campaign has none
        if (battle.Together != null)
        {
            // All go back to the table. After a victory the next mission lies there.
            Next(onward ? T("Next mission") : won ? T("Play again") : T("Try again"), () => Again?.Invoke(), 350, onward ? "play" : "again", "Again", true); // no text
            return;
        }
        string again = won ? T("Play again") : T("Try again");
        Next(battle.CanRetry ? AsIs($"{again}  [{Keys.Short(Act.Support)}]") : again, () => Again?.Invoke(), 310, "again", "Again", !onward); // no text
        if (onward) Next(mission.IsSharp ? T("Next battle") : T("Next mission"), () => Onward?.Invoke(), 350, "play", "Onward", true); // no text

        void Next(string name, Action press, float width, string icon, string node, bool main = false) => Menu.Key(row, name, press, width, 60, main ? Menu.Kind.Main : Menu.Kind.Plain, 24, icon).Name = node;
    }

    /// <summary>The three stars, with what each is for. Those of this try are gold and the new ones come one after the other; one from an earlier try is only an edge.</summary>
    private void AddStars(MissionPlan mission, VBoxContainer into, float wide)
    {
        HBoxContainer row = Menu.Row(into, 14);
        row.CustomMinimumSize = new Vector2(wide, 0);
        int had = Campaign.StarsOf(mission), news = Campaign.NewStars, now = battle.Match.Stars;
        for (int n = 0, late = 0; n < 3; n++)
        {
            bool isNew = (news >> n & 1) != 0;
            row.AddChild(new MissionScreen.StarPlate(mission, n, (had >> n & 1) != 0, isNew ? late++ : -1, true, (had & ~now) >> n & 1) { SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = $"Star{n}" }); // no text
        }
        into.AddChild(new Control { CustomMinimumSize = new Vector2(0, 22) });
    }

    /// <summary>The key that begins a sharp battle anew works here too.</summary>
    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key || !battle.IsRetry(key)) return;
        GetViewport().SetInputAsHandled();
        Again?.Invoke();
    }
}
