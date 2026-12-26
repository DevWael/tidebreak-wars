using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Eight players in chosen colours in front of the own base: to judge paint, bars and small map, near and far, with the switch off and on.
public partial class Screens
{
    private async Task Colours()
    {
        if (!Wants("colours") && !Wants("colours-all")) return;
        string[] countries = ["egypt", "usa", "russia", "france", "china", "germany", "iran", "ukraine"];
        int[] colours = [2, 3, 6, 0, 1, 7, 5, 4];
        GetViewport().Disable3D = true;
        _battle = main.StartMatch(new MatchSetup(3, [.. countries.Select((c, n) => new PlayerSetup((byte)(n / 2), n == 0 ? null : BotLevel.Easy, Country: c, Colour: colours[n], Start: (n + 1) % 8))], Map: "Salt Coast", Mode: MatchMode.Bases, MapKnown: true));
        await Settle();
        World world = _battle.Match.World;
        Map map = world.Map;
        int home = map.Home(world.StartOf(0), Mover.Land);
        for (int n = 0; n < 8; n++)
        {
            bool nato = Nation.Find(countries[n])!.Union == Union.Nato;
            int column = home + (n % 4 * 15 - 22) + (n / 4 * 24 + 24) * map.Width;
            foreach ((string id, int x, int y) in (ReadOnlySpan<(string, int, int)>)[(nato ? "war-hangar" : "foundry", 0, 0), (nato ? "halberd" : "bulwark", -4, 9), (nato ? "skiff-lancer" : "mule", 0, 9), (nato ? "riflemen" : "conscripts", 4, 9)])
            {
                int type = world.Types.Find(id) is >= 0 and var known ? known : Enumerable.Range(0, world.Types.Count).First(t => world.Types[t].Role == Role.Rifles);
                int slot = world.Add(type, (byte)n, column + x + y * map.Width);
                if (slot >= 0) world.Health[slot] = world.Health[slot] * 7 / 10;
            }
        }
        // For the small map: a troop of each player at a vent far away, with an own tank that sees it.
        for (int n = 0; n < 8; n++)
        {
            int vent = map.Vents[(n * 6 + 2) % map.Vents.Length].Cell;
            for (int k = 0; k < 7; k++)
            {
                int cell = vent + k % 3 * 7 - 7 + (k / 3 * 7 + 4) * map.Width;
                if (map.NeverCloses(Mover.Land, cell)) world.Add(world.Types.Find(k == 6 ? "halberd" : "bulwark"), (byte)(k == 6 ? 0 : n), cell);
            }
        }
        for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire;
        await Frames(8);
        _battle.Paused = true;
        foreach (bool plain in new[] { false, true })
        {
            if (plain) Settings.Pretend(Habit.PlainSides);
            foreach ((string name, float zoom, float x, float y) in ((string, float, float, float)[])[("near", 105, -14, 58), ("usual", 235, 0, 62), ("far", 330, 0, 62)])
            {
                if (name != "usual" && !Wants("colours-all")) continue;
                _battle.LookFrom(new Vector2(map.CentreX(home), map.CentreY(home)) / 1000 + new Vector2(x, y), zoom, 0);
                await Mouse(960, 1060);
                await Save($"colours-{name}{(plain ? "-plain" : "")}");
            }
        }
    }
}
