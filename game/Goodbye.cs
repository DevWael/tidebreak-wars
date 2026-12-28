using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, for tools/goodbye.sh: closes the window as a player does, SECONDS after the menu or a match has begun. --goodbye=menu,1.5 or
/// --goodbye=match,3 or --goodbye=loading,0.5, which does not wait until the match is there. --hasty ends the program at once, as before Beside.cs.
/// </summary>
public partial class Goodbye(Main main, string when) : Node
{
    public override async void _Ready()
    {
        string[] parts = when.Split(',');
        Rehearsal.Begin();
        if (parts[0] != "menu") // no text
        {
            main.LoadMatch(MatchSetup.Teams(Time.GetTicksUsec(), WantedMap(), "1v1", BotLevel.Hard, true));
            if (parts[0] == "match") while (!main.GetChildren().OfType<Battle>().Any(b => !b.Paused)) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // no text
        }
        ulong at = Time.GetTicksMsec() + (ulong)(parts[1].ToFloat() * 1000);
        while (Time.GetTicksMsec() < at) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GD.Print($"GOODBYE with {Beside.Busy} under way ({Beside.Names})");
        main.Notification((int)NotificationWMCloseRequest);
    }

    private static string WantedMap() => Main.WantedMap ?? Map.WaddenSea;
}
