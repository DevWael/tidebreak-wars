using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: puts chosen units on the map, lets them fight and saves pictures of it, for looking at units and
/// weapons. --stage=FOLDER --units="TYPE,PLAYER,X,Z[,COUNT[,HEALTH%[,LEVEL]]];..." --at="SECONDS,X,Z,ZOOM,NAME[,TURN];..."
/// The clock starts when they are set up; --tide=SECONDS is the time of the match at which that is. Both sides attack
/// each other, unless --calm is given. --countries=ID,ID gives them the coats of two countries. --panels shows the screen as in a match, with the units of the player selected.
/// </summary>
public partial class Stage(Main main, string folder) : Node
{
    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        GetTree().Quit();
    }

    private async Task Run()
    {
        // Who stands for a country wears its coat, as in the matches that people play.
        string countries = Option("countries", "");
        Battle battle = countries != "" ? main.StartMatch(MatchSetup.Bases(3, null, BotLevel.Easy).With(countries.Split(',')), open: true)
            : main.StartMatch(BotLevel.Easy, open: true, bases: !OS.GetCmdlineUserArgs().Contains("--vents"));
        World world = battle.Match.World;
        int start = (int)(Option("tide", "0").ToFloat() * Tide.TicksPerSecond);
        battle.SkipTo(start);
        var units = new List<int>();
        foreach (string[] wanted in Option("units", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Split(',')))
            for (int n = 0, count = wanted.Length > 4 ? wanted[4].ToInt() : 1; n < count; n++)
            {
                int type = world.Types.Find(wanted[0]);
                int unit = world.Add(type, (byte)wanted[1].ToInt(), Map.CellAt((int)(wanted[2].ToFloat() * 1000), (int)(wanted[3].ToFloat() * 1000)));
                if (wanted.Length > 5) world.Health[unit] = world.TypeOf(unit).Health * wanted[5].ToInt();
                if (wanted.Length > 6) world.Rank[unit] = wanted[6].ToInt();
                units.Add(unit);
            }
        if (!OS.GetCmdlineUserArgs().Contains("--calm"))
            for (byte player = 0; player < 2; player++)
            {
                int[] own = [.. units.Where(i => world.Player[i] == player)], other = [.. units.Where(i => world.Player[i] != player)];
                if (own.Length == 0 || other.Length == 0) continue;
                int there = Map.CellAt((int)other.Average(i => world.X[i]), (int)other.Average(i => world.Y[i]));
                battle.Match.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. own.Select(world.IdOf)]));
            }
        if (OS.GetCmdlineUserArgs().Contains("--panels")) battle.SelectOnly(units.Contains); else battle.HideHud();
        foreach (string[] view in Option("at", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(v => v.Split(',')))
        {
            // The last two seconds are played in real time without the 3D picture, so that smoke and wrecks are there.
            GetViewport().Disable3D = true;
            int tick = start + (int)(view[0].ToFloat() * Tide.TicksPerSecond);
            battle.SkipTo(tick - 40);
            battle.LookFrom(new Vector2(view[1].ToFloat(), view[2].ToFloat()), view[3].ToFloat(), view.Length > 5 ? view[5].ToFloat() : 0);
            while (world.Tick < tick) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (OS.GetCmdlineUserArgs().Contains("--panels") && battle.Selected.Count == 0 && units.FirstOrDefault(i => world.Player[i] == 0 && world.Alive[i], -1) is >= 0 and var first) battle.SelectOnly(first); // they were not on the screen before
            GetViewport().Disable3D = false;
            for (int n = 0; n < 3; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{view[4]}.png");
        }
    }
}
