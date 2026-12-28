using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The end of a mission: the word, one line about it, and the way on. No table: nobody counts here.
public sealed partial class ResultScreen
{
    public event Action? Onward, Missions;

    private void BuildMission(MissionPlan mission, bool won, VBoxContainer into, bool tight)
    {
        const int wide = 1440;
        string about = won ? Menu.Facts(T(mission.Title), MatchChoice.NameOf(battle.Match.MissionLevel), Look.Minutes(battle.Now.Tick)) : battle.WhyLost;
        into.AddChild(new Banner(won, battle.Nation, won ? battle.Nation : Sides.NationsOf(1).FirstOrDefault(), about) { CustomMinimumSize = new Vector2(wide, tight ? 268 : 312) });
        into.AddChild(new Control { CustomMinimumSize = new Vector2(0, 30) });
        HBoxContainer row = Menu.Row(into, 14);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Next(T("Main menu"), () => Home?.Invoke(), 250, "back", "Home"); // no text
        Next(T("Missions"), () => Missions?.Invoke(), 250, "flag", "Missions"); // no text
        if (Film != null) Next(T("Film"), () => Film(), 210, "film", "Film"); // no text
        bool onward = won && mission.Next != null;
        Next(won ? T("Play again") : T("Try again"), () => Again?.Invoke(), 290, "again", "Again", !onward); // no text
        if (onward) Next(T("Next mission"), () => Onward?.Invoke(), 350, "play", "Onward", true); // no text

        void Next(string name, Action press, float width, string icon, string node, bool main = false) => Menu.Key(row, name, press, width, 64, main ? Menu.Kind.Main : Menu.Kind.Plain, 25, icon).Name = node;
    }
}
