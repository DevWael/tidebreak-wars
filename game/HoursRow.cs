using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: one moment of a battle in the light of every hour, for docs/night-and-colour.md and tools/hours.py. The match stands still while the hour changes, so all pictures show the same.
/// --hours-row=FOLDER --map=NAME, --hours=morning,noon,evening,night,storm,stormnight or a number from 0 to 1, how dark it is, --spots=base,fight,near,sea. --bare keeps every picture once more without units: tools/land_contrast.py
/// measures with both how well they stand out. --seconds=N how long the two sides have fought. --preset=0 is Low.
/// </summary>
public sealed partial class HoursRow(Main main, string folder) : Node
{
    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal; // no text
    private Battle _battle = null!;
    private World World => _battle.Match.World;
    private Map Map => World.Map;

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        System.Environment.Exit(0); // it only takes pictures, so nothing has to be put away
    }

    private static void Told(string what) => GD.Print($"HOURS {Time.GetTicksMsec() / 1000.0:F1} s: {what}"); // no text

    private async Task Frames(int count) { for (int n = 0; n < count; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    /// <summary>Somebody as near to a place as they can stand.</summary>
    private int Put(string type, int player, Vector2 near)
    {
        int kind = World.Types.Find(type), middle = Map.CellAt((int)(near.X * 1000), (int)(near.Y * 1000));
        for (int ring = 0; ring < 60; ring++)
            for (int turn = 0; turn < 24; turn++)
            {
                int cell = middle + (int)(ring * Mathf.Cos(turn * Mathf.Tau / 24)) + (int)(ring * Mathf.Sin(turn * Mathf.Tau / 24)) * Map.Width;
                if (cell > 0 && cell < Map.Cells && Map.Has(cell) && World.CanPlace(kind, cell)) return World.Add(kind, (byte)player, cell);
            }
        return -1;
    }

    // no text: what fights, in a row from the sea to the land
    private static readonly string[] Land = ["halberd", "riflemen", "thunderhead", "halberd", "missile-team", "bulwark", "riflemen", "panther", "halberd", "riflemen"];
    private static readonly string[] Sea = ["skiff-lancer", "lamplighter", "static", "skiff-lancer"];

    private async Task Run()
    {
        MatchSetup setup = (MatchSetup.Bases(3, BotLevel.Medium, BotLevel.Medium) with { Map = Main.WantedMap ?? "Storm Coast", PointsToWin = 1_000_000 }).With("france", "russia"); // no text
        Told("begins");
        _battle = main.StartMatch(setup, open: true); // no text
        Told("loaded"); // no text
        GetViewport().Disable3D = true;
        _battle.SkipTo((int)(Option("minute", "5").ToFloat() * 60 * Tide.TicksPerSecond));
        Told("played"); // no text
        int home = Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).Role == Role.Command);
        Vector2 baseAt = new(World.X[home] / 1000f, World.Y[home] / 1000f);
        // Where ships and tanks can meet: the harbour of this home.
        StartPlace plan = Map.Plan.Starts.OrderBy(s => new Vector2(s.Land[0] / 1000f, s.Land[1] / 1000f).DistanceSquaredTo(baseAt)).First();
        Vector2 harbour = new(plan.Harbour[0] / 1000f, plan.Harbour[1] / 1000f), land = (harbour - baseAt).Normalized(), middle = baseAt + land * (baseAt.DistanceTo(harbour) - 34), across = land.Orthogonal();
        var armies = new List<int>[2] { [], [] };
        for (int player = 0; player < 2; player++)
        {
            float side = player * 2 - 1;
            for (int n = 0; n < Land.Length * 2; n++) armies[player].Add(Put(Land[n % Land.Length], player, middle + across * side * (20 + n / 5 * 8) + land * (n % 5 - 2.5f) * 9));
            for (int n = 0; n < Sea.Length; n++) armies[player].Add(Put(Sea[n], player, harbour + across * side * (26 + n % 2 * 16) + land * (n / 2 * 22 + 8)));
            for (int n = 0; n < 2; n++) armies[player].Add(Put(n == 0 ? "hammerhead" : "kestrel", player, middle + across * side * (40 + n * 10) - land * 14)); // no text
        }
        _battle.ForceNight(true); // shots keep their light for the dark only when it is dark
        for (int player = 0; player < 2; player++)
        {
            int[] own = [.. armies[player].Where(i => i >= 0)];
            _battle.Match.Give(new Command((byte)player, OrderKind.AttackMove, Map.CellAt((int)((middle + across * (1 - player * 2) * 12).X * 1000), (int)((middle + across * (1 - player * 2) * 12).Y * 1000)), -1, [.. own.Select(World.IdOf)]));
        }
        _battle.HideHud();
        if (Option("preset", "") is { Length: > 0 } level) Video.SetPreset(level.ToInt(), save: false); // no text
        int now = World.Tick, wait = (int)(Option("seconds", "5").ToFloat() * Tide.TicksPerSecond);
        _battle.LookFrom(middle, 75, 0);
        Told("placed"); // no text
        _battle.ReadForShow();
        await Frames(1);
        _battle.LookFrom(middle, 75, 0);
        while (World.Tick < now + wait) _battle.RunTo(_battle.TickNow + 1); // many times quicker than whole frames of the engine
        _battle.Paused = true;
        Told("fought"); // no text
        bool dark = true;
        WeatherKind[] kinds = WeatherClock.ClimateOf(Map.Plan.Id);
        WeatherKind storm = kinds.Contains(WeatherKind.Snow) ? WeatherKind.Snow : kinds.Contains(WeatherKind.Sand) && !kinds.Contains(WeatherKind.Rain) ? WeatherKind.Sand : WeatherKind.Rain;
        foreach (string spot in Option("spots", "base,fight,near").Split(',')) // no text
        {
            (Vector2 at, float zoom) = spot switch { "base" => (baseAt + land * 14, 205f), "near" => (middle, 75f), "sea" => (harbour + land * 14, 110f), _ => (middle + land * 16, 205f) }; // no text
            foreach (string hour in Option("hours", "morning,noon,evening,night,storm,stormnight").Split(',')) // no text
            {
                bool day = hour is "morning" or "noon" or "storm"; // no text
                if (day == dark) _battle.ForceNight(dark = !day);
                NightView.Held = day ? null : hour switch { "evening" => 0.5f, "night" or "stormnight" => 1, _ => hour.ToFloat() }; // no text
                Terrain.HeldMinute = hour == "morning" ? 0.8f : 12; // no text
                WeatherView.Forced = hour.StartsWith("storm") ? (storm, 60, false) : null; // no text
                _battle.LookFrom(at, zoom, 0);
                await Frames(12); // pages of the ground, lamps and the light of the sky
                Told("waited"); // no text
                GetViewport().Disable3D = false;
                await Frames(3);
                Save($"{spot}-{hour}"); // no text
                Told($"{spot}-{hour}"); // no text
                if (OS.GetCmdlineUserArgs().Contains("--bare")) // no text
                {
                    Node3D[] hidden = [.. _battle.GetChildren().OfType<Node3D>().Where(c => c.Visible && c is not (Terrain or NightView or WeatherView or Camera3D or BuildingLamps))];
                    foreach (Node3D one in hidden) one.Visible = false;
                    await Frames(2);
                    Save($"{spot}-{hour}-bare"); // no text
                    foreach (Node3D one in hidden) one.Visible = true;
                }
                GetViewport().Disable3D = true;
            }
        }
        GD.Print("HOURS done"); // no text
    }

    private void Save(string name)
    {
        Image image = GetViewport().GetTexture().GetImage();
        if (Hdr.HasLight(image)) { image.Convert(Image.Format.Rgbh); System.IO.File.WriteAllBytes($"{folder}/{name}.half", image.GetData()); } // the light itself, for tools/light.py
        Hdr.Plain(image).SavePng($"{folder}/{name}.png");
    }
}
