using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: a shooting range. Every weapon fires at what it is good against, in lanes beside each other, and pictures
/// are taken from the muzzle to the hit. tools/range.py calls it and puts the pictures together.
/// --range=FOLDER --guns=ID,ID,... [--moments=0.05,0.2,...] [--lanes=4] [--far=METRES] [--zoom=82] [--gap=14] [--at-sea] [--upgrades=ID] [--prey=ID] [--past] [--night]
/// </summary>
public partial class Range(Main main, string folder) : Node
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
        foreach (VentModel vent in battle.GetChildren().OfType<VentModel>()) vent.Visible = false;
        if (Option("upgrades", "") is { Length: > 0 } better) foreach (Upgrade upgrade in world.Types.Upgrades.Where(u => better.Split(',').Contains(u.Id))) world.Grant(0, upgrade);
        float[] moments = [.. Option("moments", "0.04,0.1,0.2,0.3,0.6,1.2").Split(',').Select(m => m.ToFloat())];
        int lanes = Option("lanes", "4").ToInt();
        float zoom = Option("zoom", "82").ToFloat(), wanted = Option("far", "44").ToFloat();
        float gap = Option("gap", "14").ToFloat();
        bool sea = Said("--at-sea");
        Vector2 middle = Place(world.Map, sea, 76, lanes * gap + 10);
        GD.Print($"{Time.GetTicksMsec() / 1000} s: range at {middle}");
        Weapon[] guns = [.. Option("guns", "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(id => world.Types.Weapons.First(w => w.Id == id))];
        foreach (Weapon[] row in guns.Chunk(lanes))
        {
            var pairs = new List<(Weapon Gun, int Unit, int Target, int Next)>();
            foreach ((Weapon gun, int n) in row.Select((g, n) => (g, n)))
            {
                UnitType? owner = world.Types.All.FirstOrDefault(t => t.Guns.Contains(gun));
                if (owner == null) { GD.Print($"nobody has {gun.Id}"); continue; }
                string prey = gun.Prefers[(int)Armour.Hull] > 0 && gun.Prefers[(int)Armour.Heavy] == 0 ? "pike" : gun.Prefers[(int)Armour.Air] > 0 && gun.Prefers[(int)Armour.Heavy] == 0 ? "boar" : sea ? "pike" : gun.Prefers[(int)Armour.Infantry] > gun.Prefers[(int)Armour.Heavy] + 30 ? "conscripts" : "bulwark";
                prey = Option("prey", prey);
                float z = middle.Y + (n - (row.Length - 1) / 2f) * gap, half = Math.Min(wanted, Math.Max(3, gun.Range / 1000f * 0.9f)) / 2;
                pairs.Add((gun, Add(owner, 0, middle.X - half, z, 1), Add(world.Types[world.Types.Find(prey)], 1, middle.X + half, z, -1), 0));
            }
            if (pairs.Count == 0) continue;
            battle.Match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, [.. pairs.Select(p => world.IdOf(p.Unit))]));
            battle.Match.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldFire, -1, [.. pairs.Select(p => world.IdOf(p.Target))]));
            battle.LookFrom(middle, zoom, 0);
            GetViewport().Disable3D = true;
            for (int n = pairs.Any(p => world.TypeOf(p.Unit).IsBuilding) ? -6 * Fps : 0; n < Fps; n++) await Frame(); // a building is put up first
            int begins = world.Tick;
            float age = 0;
            for (int next = 0; next < moments.Length; age += 1f / Fps)
            {
                for (int p = 0; p < pairs.Count; p++)
                {
                    (Weapon gun, int unit, int target, int due) = pairs[p];
                    if (!world.Alive[unit] || !world.Alive[target] || age * Tide.TicksPerSecond < due) continue;
                    world.Health[target] = world.TypeOf(target).Health * 100;
                    battle.FireForShow(gun, unit, target, past: Said("--past"));
                    pairs[p] = (gun, unit, target, due + Math.Max(2, gun.Reload));
                }
                GetViewport().Disable3D = next >= moments.Length || moments[next] > age + 1.01f / Fps;
                await Frame();
                if (age + 0.5f / Fps < moments[next]) continue;
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{row[0].Id}-{next}.png");
                next++;
            }
            GD.Print($"{Time.GetTicksMsec() / 1000} s: range {string.Join(' ', row.Select(g => g.Id))}: {battle.WorkOfShots}");
            foreach ((_, int unit, int target, _) in pairs) foreach (int one in (int[])[unit, target]) if (world.Alive[one]) world.Health[one] = 0;
            battle.SkipTo(world.Tick);
            foreach ((_, int unit, int target, _) in pairs) foreach (int one in (int[])[unit, target]) world.Alive[one] = false;
            world.Shots.Clear();
            GetViewport().Disable3D = true;
            for (int n = 0; n < Fps * 4; n++) await Frame();
        }

        int Add(UnitType type, byte player, float x, float z, int face)
        {
            int unit = world.Add(type.Index, player, world.Map.CellAt((int)(x * 1000), (int)(z * 1000)));
            (world.FaceX[unit], world.FaceY[unit]) = (face * 1000, 0);
            world.Charge(unit);
            return unit;
        }
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    /// <summary>The flattest dry place, or the most even deep one, far from both bases.</summary>
    internal static Vector2 Place(Map map, bool sea, float wide, float deep)
    {
        (float best, Vector2 place) = (float.MaxValue, Vector2.Zero);
        for (float z = deep / 2 + 30; z < map.Height * 2f - deep / 2 - 30; z += 8)
            for (float x = wide / 2 + 60; x < map.Width * 2f - wide / 2 - 60; x += 8)
            {
                (float low, float high) = (float.MaxValue, float.MinValue);
                for (float dz = -deep / 2; dz <= deep / 2; dz += 6)
                    for (float dx = -wide / 2; dx <= wide / 2; dx += 6)
                    {
                        float ground = Snapshot.GroundAt(map, (int)((x + dx) * 1000), (int)((z + dz) * 1000));
                        if (!sea && map.HouseAt(map.CellAt((int)((x + dx) * 1000), (int)((z + dz) * 1000))) >= 0) ground = 50;
                        (low, high) = (Math.Min(low, ground), Math.Max(high, ground));
                    }
                float bad = high - low + (sea ? Math.Max(0, high + 5) * 20 : Math.Max(0, 2.5f - low) * 20);
                foreach (int side in (ReadOnlySpan<int>)[0, 1]) if (new Vector2(map.CentreX(map.Home(side, Mover.Land)) / 1000f - x, map.CentreY(map.Home(side, Mover.Land)) / 1000f - z).Length() < 110) bad += 30;
                if (bad < best) (best, place) = (bad, new Vector2(x, z));
            }
        return place;
    }
}
