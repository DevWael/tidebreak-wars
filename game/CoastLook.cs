using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: pictures of the coast without a panel. --coast=FOLDER, with --coast-at=NAME,HOUR[,REGION[,SEED]];... HOUR is 0 by day to 1 at night. A name of Main.Previews shows that screen, SECONDS after it was opened.</summary>
public sealed partial class CoastLook(Main main, string folder) : Node
{
    public override async void _Ready()
    {
        string wanted = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--coast-at="))?[11..] ?? "day,0;dusk,0.42;night,1";
        foreach (string[] shot in wanted.Split(';').Select(s => s.Split(',')))
        {
            if (Main.Previews.Contains(shot[0]) || shot[0] == "coast-won") // no text
            {
                main.Preview(shot[0]);
                await Wait(shot.Length > 1 ? (int)(shot[1].ToFloat() * 15) : 45); // SECONDS after it opened, and the name of the picture
                Save(shot.Length > 2 ? shot[2] : shot[0]);
                continue;
            }
            War war = War.Begin(shot.Length > 3 ? ulong.Parse(shot[3]) : 7, "usa", BotLevel.Medium); // no text
            ulong start = Time.GetTicksMsec();
            var view = new CoastView(war) { Dark = shot[1].ToFloat() };
            AddChild(view);
            GD.Print($"{shot[0]}: made in {Time.GetTicksMsec() - start} ms");
            if (shot.Length > 2 && Array.FindIndex(Coast.Regions, r => r.Id == shot[2]) is >= 0 and var region) view.Look(region, 0, true);
            await Wait(40);
            Save(shot[0]);
            view.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Beside.Quit(GetTree());
    }

    private void Save(string name)
    {
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        GD.Print($"{name}: {Time.GetTicksMsec()} ms");
    }

    /// <summary>Nobody looks at the pictures in between, and without a graphics card each takes seconds, so the world is not drawn then.</summary>
    private async Task Wait(int frames)
    {
        GetViewport().Disable3D = true;
        for (int n = 0; n < frames; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetViewport().Disable3D = false;
        for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
