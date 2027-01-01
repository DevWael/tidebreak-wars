using System.Text.Json;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: a mixed battle of given units, for the question whether one knows them apart. docs/apart.md, tools/apart.py.
/// --apart=FOLDER --plan=FILE.json on --map=NAME: [{"name", "one": [ids], "two": [ids], "night", "weather", "seed", "zooms": [205, 130], "calm": before the first shot}]. For each it writes
/// NAME-ZOOM.png and NAME-ZOOM.json, where each unit stands in the picture, what it is and whose.
/// </summary>
public partial class KnownApart(Main main, string folder) : Node
{
    private sealed record Plan(string Name, string[] One, string[] Two, bool Night, string? Weather, int Seed, float[] Zooms, bool Calm);
    private sealed record Seen(int Id, string Kind, int Player, float X, float Y, float Left, float Top, float Right, float Bottom);

    private static readonly JsonSerializerOptions Way = new() { PropertyNameCaseInsensitive = true };

    public override async void _Ready()
    {
        AudioServer.SetBusMute(0, true);
        try
        {
            string file = OS.GetCmdlineUserArgs().First(a => a.StartsWith("--plan="))[7..]; // no text
            foreach (Plan plan in JsonSerializer.Deserialize<Plan[]>(System.IO.File.ReadAllText(file), Way)!) await Take(plan);
        }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
    }

    private async Task Frames(int count) { for (int n = 0; n < count; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    private async Task Take(Plan plan)
    {
        WeatherView.Forced = null;
        Battle battle = main.StartMatch(MatchSetup.Bases(3, null, BotLevel.Medium).With("france", "russia") with { Map = Main.WantedMap ?? Map.WaddenSea, PointsToWin = 1_000_000 }, open: true); // no text
        World world = battle.Match.World;
        Map map = world.Map;
        int tick = Tide.RisingAt + 22 * Tide.TicksPerSecond, most = Math.Max(plan.One.Length, plan.Two.Length);
        battle.SkipTo(tick);
        var luck = new Random(plan.Seed);
        float reach = 13 + 6.2f * MathF.Sqrt(2 * most);
        Vector2 middle = Open(world, reach, luck);
        List<Vector2> taken = [];
        string[][] sides = [plan.One, plan.Two];
        // One army on each side, and in the middle they are among each other already.
        for (byte player = 0; player < 2; player++)
            foreach (string id in sides[player])
            {
                UnitType type = world.Types[world.Types.Find(id)];
                Vector2 best = middle;
                float worst = float.MinValue;
                for (int n = 0; n < 60; n++)
                {
                    float turn = luck.NextSingle() * Mathf.Tau, far = reach * MathF.Sqrt(luck.NextSingle());
                    Vector2 at = middle + new Vector2(MathF.Cos(turn) * 1.35f, MathF.Sin(turn) * 0.85f) * far + new Vector2(player == 0 ? -0.32f : 0.32f, player == 0 ? 0.14f : -0.14f) * reach;
                    int cell = map.CellAt((int)(at.X * 1000), (int)(at.Y * 1000));
                    if (type.Mover != Mover.Air && (cell < 0 || !map.CanPark(type.Mover, cell) || map.IsClosed(type.Mover, cell, tick))) continue;
                    float room = Math.Min(taken.Select(t => t.DistanceTo(at)).DefaultIfEmpty(99).Min(), 11 + luck.NextSingle());
                    if (room > worst) (worst, best) = (room, at);
                }
                taken.Add(best);
                world.Add(type.Index, player, map.CellAt((int)(best.X * 1000), (int)(best.Y * 1000)), quietly: true);
            }
        for (byte player = 0; player < 2 && !plan.Calm; player++)
        {
            Vector2 to = middle + new Vector2(player == 0 ? 0.5f : -0.5f, 0) * reach;
            battle.Match.Give(new Command(player, OrderKind.AttackMove, map.CellAt((int)(to.X * 1000), (int)(to.Y * 1000)), -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && world.Kind[i] != Mover.Fixed).Select(world.IdOf)]));
        }
        battle.SkipTo(tick + 1);
        battle.HideHud();
        battle.LookFrom(middle, plan.Zooms[0], 0);
        if (plan.Night) battle.ForceNight(true);
        if (plan.Weather is { } weather) WeatherView.Forced = (Enum.Parse<WeatherKind>(weather), 60, false);
        // The fight has begun: guns have turned, there is smoke, and hardly anybody is dead.
        Viewport view = GetViewport();
        view.Disable3D = true;
        await Frames(plan.Calm ? 10 : 75);
        if (plan.Calm) battle.Paused = true; // not before the first frames: the units would not stand anywhere yet
        view.Disable3D = false;
        await Frames(12);
        battle.Paused = true;
        foreach (float zoom in plan.Zooms)
        {
            battle.LookFrom(middle, zoom, 0);
            await Frames(8);
            string name = $"{folder}/{plan.Name}-{zoom:F0}"; // no text
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            view.GetTexture().GetImage().SavePng(name + ".png"); // no text
            Camera3D camera = view.GetCamera3D();
            List<Seen> seen = [];
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.Kind[i] == Mover.Fixed) continue;
                UnitType type = world.Types[world.Type[i]];
                Vector3 place = battle.PlaceOf(i);
                Vector2 at = camera.UnprojectPosition(place + Vector3.Up);
                float half = Math.Max(type.Mover == Mover.Foot ? 2.2f : 3.5f, type.Radius / 1000f + 1);
                Vector2[] round = [.. new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back }.Select(w => camera.UnprojectPosition(place + w * half))];
                seen.Add(new Seen(i, type.Id, world.Player[i], at.X, at.Y, round.Min(p => p.X), round.Min(p => p.Y), round.Max(p => p.X), round.Max(p => p.Y)));
            }
            System.IO.File.WriteAllText(name + ".json", JsonSerializer.Serialize(seen)); // no text
            GD.Print($"APART {name}: {seen.Count} units"); // no text
        }
    }

    /// <summary>A dry open place, far from the bases.</summary>
    private static Vector2 Open(World world, float reach, Random luck)
    {
        Map map = world.Map;
        Vector2[] homes = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Kind[i] == Mover.Fixed).Select(i => new Vector2(world.X[i], world.Y[i]) / 1000)];
        Vector2 best = new Vector2(map.Wide, map.High);
        float most = float.MinValue;
        for (int n = 0; n < 500; n++)
        {
            Vector2 at = new((0.12f + 0.76f * luck.NextSingle()) * map.Wide * 2, (0.12f + 0.76f * luck.NextSingle()) * map.High * 2);
            float home = homes.Select(h => h.DistanceTo(at)).DefaultIfEmpty(999).Min();
            if (home < reach + 45) continue;
            int free = 0;
            for (int k = 0; k < 80; k++)
            {
                float turn = k * 2.4f, far = reach * 1.5f * MathF.Sqrt((k + 0.5f) / 80);
                int cell = map.CellAt((int)((at.X + MathF.Cos(turn) * far) * 1000), (int)((at.Y + MathF.Sin(turn) * far) * 1000));
                if (cell >= 0 && map.CanPark(Mover.Land, cell) && !map.IsClosed(Mover.Land, cell, world.Tick)) free++;
            }
            if (free + luck.NextSingle() > most) (most, best) = (free + luck.NextSingle(), at);
        }
        GD.Print($"open: {best}, {most:F0} of 80");
        return best;
    }
}
