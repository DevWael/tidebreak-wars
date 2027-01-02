using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: every special ability on a stage, as the player sees it. tools/abilities.py calls it and makes sheets of the pictures.
/// --abilities=FOLDER [--only=ID,ID] (abilities or units) [--moments=-0.5,0.3,2] (seconds from the key) [--zoom=205] [--night] [--count=3] [--plain] [--unit] [--where] (before the key the mouse rests on it)   with --unit every unit, without it one for each ability
/// </summary>
public partial class AbilityStage(Main main, string folder) : Node
{
    private const int Fps = 30;
    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal;
    private static bool Said(string word) => OS.GetCmdlineUserArgs().Contains(word);

    public override async void _Ready()
    {
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); }
        Beside.Quit(GetTree());
    }

    private async Task Run()
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(3, null, BotLevel.Easy) with { Hour = Said("--night") ? DayChoice.Night : DayChoice.Day }, open: true);
        World world = battle.Match.World;
        battle.HideHud();
        Battle.WithoutTricks = Said("--plain");
        world.KeepEvents = true;
        for (int i = 0; i < world.Count; i++) if (world.Alive[i] && !world.TypeOf(i).IsBuilding) world.Alive[i] = false; // those of the match
        foreach (VentModel vent in battle.GetChildren().OfType<VentModel>()) vent.Visible = false;
        string[] only = Option("only", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        UnitType[] types = [.. world.Types.All.Where(t => t.Ability.Use != AbilityUse.None && !t.IsBuilding && (only.Length == 0 || only.Contains(t.Id) || only.Contains(t.Ability.Id)))];
        if (!Said("--unit")) types = [.. types.GroupBy(t => t.Ability.Id).Select(g => g.FirstOrDefault(t => only.Contains(t.Id)) ?? g.First())];
        string said = Option("moments", "");
        float zoom = Option("zoom", "205").ToFloat();
        int count = Option("count", "3").ToInt();
        Vector2 land = Range.Place(world.Map, false, 130, 60), sea = Range.Place(world.Map, true, 130, 60);
        foreach (UnitType type in types)
        {
            Ability art = type.Ability;
            Vector2 middle = type.Mover == Mover.Ship ? sea : land;
            float lasts = art.Holds ? 4 : art.Effect is Effect.Raise or Effect.LetGo or Effect.Crate ? 3 : Math.Min(art.Lasts / 20f, 12);
            float[] moments = said != "" ? [.. said.Split(',').Select(m => m.ToFloat())] : [-0.4f, 0.25f, Math.Min(art.Effect == Effect.Flare ? 3 : art.Effect == Effect.LetGo ? 0.8f : art.Effect == Effect.SetDown ? 1.5f : 2.2f, lasts * 0.5f), lasts + 0.6f];
            var mine = new List<int>();
            var all = new List<int>();
            bool runs = art.Speed > 100 && art.Effect == Effect.None, big = type.IsGiant;
            int many = big ? 1 : count;
            for (int n = 0; n < many; n++) mine.Add(Add(type, 0, middle.X - (runs ? 42 : 18), middle.Y + (n - (many - 1) / 2f) * (type.Mover == Mover.Ship || type.Mover == Mover.Air ? 20 : type.Mover == Mover.Foot ? 9 : 12), 1));
            if (art.Effect == Effect.SetDown) foreach (int i in mine) world.Health[i] = world.TypeOf(i).Health * 55;
            bool helps = art.Effect is Effect.Mend or Effect.Decoys or Effect.Storm or Effect.Crate || type.Jams > 0;
            if (helps) for (int n = 0; n < 4; n++) { int friend = Add(Of(type.Mover == Mover.Ship ? "lamplighter" : "halberd"), 0, middle.X - 6 + n % 2 * 10, middle.Y + (n < 2 ? -7 : 7), 1); if (art.Effect == Effect.Mend) world.Health[friend] = world.TypeOf(friend).Health * 35; }
            // Somebody to fight against: in reach, and he never falls.
            string prey = type.Role == Role.Spy ? "fusion-plant" : type.Blows(world, "bulwark") ? type.Mover == Mover.Ship ? "pike" : "bulwark" : type.Blows(world, "boar") ? "boar" : "bulwark";
            float far = Math.Clamp(type.Range / 1000f * 0.75f, 12, 44);
            var foes = new List<int>();
            bool lights = art.Effect == Effect.Flare; // it needs a building, and nobody else
            if (lights) foes.Add(Add(Of("dry-dock"), 1, middle.X + 24, middle.Y, -1));
            else if (type.Ability.Effect != Effect.Mend) for (int n = 0; n < Math.Max(1, many); n++) foes.Add(Add(Of(prey), 1, middle.X - 18 + (type.Jet ? 60 : runs ? 75 : helps ? 62 : far), middle.Y + (n - (many - 1) / 2f) * 12, -1));
            world.OpenEyes(mapKnown: true, light: true);
            Give(1, OrderKind.SetStance, (int)Stance.HoldFire, foes);
            Give(0, OrderKind.SetAuto, 0, mine);
            if (lights) Give(0, OrderKind.SetStance, (int)Stance.HoldFire, mine);
            if (!helps && !lights && type.Damage > 0 && !runs || type.Jet) foreach (int i in mine) battle.Match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(foes[0]), [world.IdOf(i)]));
            if (type.Lifts > 0) { int load = Add(Of("gun-truck"), 0, middle.X - 12, middle.Y, 1); all.Add(load); battle.Match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(load), [world.IdOf(mine[0])])); }
            if (runs && !type.Jet) foreach (int i in mine) Give(0, OrderKind.Move, world.Map.CellAt((int)((middle.X + 62) * 1000), world.Y[i]), [i]);
            battle.LookFrom(middle, big ? 200 : zoom, 0);
            GetViewport().Disable3D = true;
            float begins = type.Lifts > 0 ? 9 : type.Jet ? 2.5f : lights ? 8 : big ? World.Wakes / 20f + 2 : 2.5f, age = -begins;
            bool used = false;
            for (int next = 0; next < moments.Length; age += 1f / Fps)
            {
                foreach (int i in foes.Concat(mine)) if (world.Alive[i]) world.Health[i] = Math.Max(world.Health[i], world.TypeOf(i).Health * (art.Effect == Effect.SetDown ? 50 : 90));
                if (!used && age >= 0) { used = true; Give(0, OrderKind.Ability, -1, mine); GD.Print($"{art.Id} {type.Id}: ready {mine.Count(i => world.AbilityReady[i] <= world.Tick)} of {mine.Count}"); }
                bool takes = moments[next] <= age + 1.5f / Fps;
                int[] live = [.. mine.Where(i => world.Alive[i])];
                if (live.Length > 0 && (runs || type.Mover == Mover.Air)) battle.LookFrom(new Vector2((float)live.Average(i => world.X[i]) / 1000, (float)live.Average(i => world.Y[i]) / 1000), zoom, 0);
                if (Said("--where") && !used) battle.AskWhere([.. live]);
                GetViewport().Disable3D = !takes;
                await Frame();
                if (age + 0.5f / Fps < moments[next]) continue;
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{art.Id}-{type.Id}-{next}.png");
                next++;
            }
            GD.Print($"{Time.GetTicksMsec() / 1000} s: {art.Id} {type.Id} used {mine.Count(i => world.AbilityReady[i] > world.Tick - 20 || world.Locked[i])}");
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && (new Vector2(world.X[i], world.Y[i]) / 1000f).DistanceTo(middle) < 190) world.Health[i] = 0;
            battle.SkipTo(world.Tick);
            foreach (int i in all.Concat(mine).Concat(foes)) world.Alive[i] = false;
            world.Shots.Clear();
            GetViewport().Disable3D = true;
            for (int n = 0; n < Fps * 4; n++) await Frame();

            int Add(UnitType what, byte player, float x, float z, int face)
            {
                int unit = world.Add(what.Index, player, world.Map.CellAt((int)(x * 1000), (int)(z * 1000)), quietly: true);
                (world.FaceX[unit], world.FaceY[unit]) = (face * 1000, 0);
                world.Charge(unit);
                all.Add(unit);
                return unit;
            }
        }
        UnitType Of(string id) => world.Types[world.Types.Find(id)];
        void Give(byte player, OrderKind kind, int cell, IEnumerable<int> units) => battle.Match.Give(new Command(player, kind, cell, -1, [.. units.Select(world.IdOf)]));
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}

internal static class StageWords
{
    public static bool Blows(this UnitType type, World world, string foe) => world.Types.Blow(type.Index, world.Types.Find(foe)) > 0;
}
