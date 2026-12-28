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
        string about = won ? Menu.Facts(T(mission.Title), mission.IsSharp ? "" : MatchChoice.NameOf(battle.Match.MissionLevel), Look.Minutes(battle.Now.Tick)) : battle.WhyLost;
        into.AddChild(new Banner(won, battle.Nation, won ? battle.Nation : Sides.NationsOf(1).FirstOrDefault(), about) { CustomMinimumSize = new Vector2(wide, tight ? 268 : 312) });
        into.AddChild(new Control { CustomMinimumSize = new Vector2(0, 30) });
        if (mission.IsSharp) AddStars(mission, into, wide);
        HBoxContainer row = Menu.Row(into, 14);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Next(T("Main menu"), () => Home?.Invoke(), 250, "back", "Home"); // no text
        Next(T("Missions"), () => Missions?.Invoke(), 250, "flag", "Missions"); // no text
        if (Film != null) Next(T("Film"), () => Film(), 210, "film", "Film"); // no text
        bool onward = won && mission.Next != null; // the last of a campaign has none
        if (battle.CanRetry) Next(AsIs($"{(won ? T("Play again") : T("Try again"))}  [{Keys.Short(Act.Support)}]"), () => Again?.Invoke(), 330, "again", "Again", !onward); // no text
        else Next(won ? T("Play again") : T("Try again"), () => Again?.Invoke(), 290, "again", "Again", !onward); // no text
        if (onward) Next(mission.IsSharp ? T("Next battle") : T("Next mission"), () => Onward?.Invoke(), 350, "play", "Onward", true); // no text

        void Next(string name, Action press, float width, string icon, string node, bool main = false) => Menu.Key(row, name, press, width, 64, main ? Menu.Kind.Main : Menu.Kind.Plain, 25, icon).Name = node;
    }

    /// <summary>The three stars, with what each is for. The new ones come one after the other.</summary>
    private void AddStars(MissionPlan mission, VBoxContainer into, float wide)
    {
        HBoxContainer row = Menu.Row(into, 14);
        row.CustomMinimumSize = new Vector2(wide, 0);
        int had = Campaign.StarsOf(mission), news = Campaign.NewStars;
        for (int n = 0, late = 0; n < 3; n++)
        {
            bool isNew = (news >> n & 1) != 0;
            row.AddChild(new MissionScreen.StarPlate(mission, n, (had >> n & 1) != 0, isNew ? late++ : -1, true) { SizeFlagsHorizontal = SizeFlags.ExpandFill, Name = $"Star{n}" }); // no text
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
