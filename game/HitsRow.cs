using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the fixed row of scenes of docs/hits-units.md, for a judge. --hits=FOLDER --scene=NAME[,NAME], --ages=SECONDS,... Eight pictures close in time for each.
///   state, state-near, hit, hit-near, lost, lost-near, lost-night, ships, ships-near, air, air-near, men, giant, battle, battle-night
/// Use it with --fixed-fps 15: tools/hits.sh. --preset=0 is Low.
/// </summary>
public sealed partial class HitsRow(Main main, string folder) : Node
{
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private Battle _battle = null!;
    private World World => _battle.Match.World;
    private Map Map => World.Map;
    private readonly List<int> _set = [];

    public override async void _Ready()
    {
        try { foreach (string scene in Option("scene")!.Split(',')) await Run(scene); }
        catch (Exception problem) { GD.PrintErr(problem); }
        System.Environment.Exit(0); // it only takes pictures, so nothing has to be put away
    }

    private int CellAt(Vector2 at) => Map.CellAt((int)(at.X * 1000), (int)(at.Y * 1000));

    /// <summary>The nearest open place for so many meters around.</summary>
    private Vector2 Open(Mover mover, float wide, float high, Vector2 near)
    {
        float least = mover == Mover.Ship ? -99 : Tide.FloodLevel / 1000f + 0.4f, most = mover == Mover.Ship ? -4.5f : 99;
        Vector2 best = near;
        float score = float.MaxValue;
        for (float x = wide + 20; x < Map.Wide * 2 - wide - 20; x += 6)
            for (float z = high + 20; z < Map.High * 2 - high - 20; z += 6)
            {
                var at = new Vector2(x, z);
                if (at.DistanceTo(near) is var far && far >= score) continue;
                bool free = true;
                if (mover != Mover.Ship) for (float dx = -wide; free && dx <= wide; dx += 8) for (float dz = -high; free && dz <= high; dz += 8) free = _battle.TreesAt(x + dx, z + dz) != true;
                for (float dx = -wide; free && dx <= wide; dx += 4)
                    for (float dz = -high; free && dz <= high; dz += 4)
                    {
                        int cell = CellAt(at + new Vector2(dx, dz));
                        float ground = Map.Ground[cell] / 1000f;
                        free = Map.CanPark(mover, cell) && ground > least && ground < most && Map.HouseAt(cell) < 0;
                    }
                if (free) (best, score) = (at, far);
            }
        if (score == float.MaxValue) throw new InvalidOperationException($"no open place for {mover}"); // no text
        return best;
    }

    private int Add(string type, int player, Vector2 at, float turn, int percent = 100, bool calm = true)
    {
        int unit = World.Add(World.Types.Find(type), (byte)player, CellAt(at));
        World.Health[unit] = World.TypeOf(unit).Health * percent;
        (World.FaceX[unit], World.FaceY[unit]) = ((int)(1000 * Mathf.Cos(turn)), (int)(1000 * Mathf.Sin(turn)));
        World.Charge(unit);
        if (calm) World.Give(new Command((byte)player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [World.IdOf(unit)]));
        _set.Add(unit);
        return unit;
    }

    private async Task Run(string scene)
    {
        _set.Clear();
        string[] name = scene.Split('-');
        bool near = name[^1] == "near", night = name[^1] == "night"; // no text
        _battle = main.StartMatch((MatchSetup.Bases(3, null, BotLevel.Easy) with { Map = Main.WantedMap ?? "Storm Coast" }).With("france", "russia"), open: true); // no text
        RenderingServer.RenderLoopEnabled = false;
        _battle.SkipTo(40);
        var home = new Vector2(_battle.StartView.X, _battle.StartView.Z);
        Vector2 middle = new Vector2(Map.Wide, Map.High), at;
        float zoom = near ? 62 : Battle.NormalZoom;
        string normal = "-0.2,0.1,0.35,0.8,1.6,3,8,18"; // no text
        Action<float> act = _ => { };
        var done = new HashSet<int>();
        void Once(int n, float when, float now, Action what) { if (now >= when && done.Add(n)) what(); }
        switch (name[0])
        {
            case "state": // the same six in four states: whole, scarred, badly hit, nearly gone
                string[] kinds = near ? ["halberd", "bulwark", "thunderhead"] : ["halberd", "bulwark", "thunderhead", "gun-truck", "panther", "mule"];
                int[] left = [100, 66, 42, 16];
                at = Open(Mover.Tank, 44, 26, middle);
                for (int k = 0; k < kinds.Length; k++) for (int n = 0; n < 4; n++) Add(kinds[k], k % 2, at + (near ? new Vector2(-19.5f + 13 * n, -11 + 11 * k) : new Vector2(-33 + 22 * n, -25 + 10 * k)), 0.35f + 0.3f * n + k, left[n]);
                normal = "0,0.4,0.8,1.2,1.6,2,4,8";
                break;
            case "hit": // one tank for each kind of weapon: shell, rocket, flame, laser, lightning, cold
                string[] guns = ["panther", "missile-team", "stoker", "refractor", "coil-crawler", "frost-walker"];
                at = Open(Mover.Tank, 44, 26, middle);
                if (near) zoom = 95;
                for (int n = 0; n < 6; n++)
                {
                    Vector2 spot = at + (near ? new Vector2(-24 + 24 * (n % 3), -16 + 27 * (n / 3)) : new Vector2(-33 + 33 * (n % 3), -20 + 36 * (n / 3)));
                    Add("bulwark", 1, spot, 1 + n);
                    int gun = Add(guns[n], 0, spot + new Vector2(-5, near ? 11 : 15), -0.4f, calm: false);
                    World.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(_set[^2]), [World.IdOf(gun)]));
                }
                act = _ => { for (int n = 0; n < 12; n += 2) World.Health[_set[n]] = Math.Max(World.Health[_set[n]], World.TypeOf(_set[n]).Health * 55); };
                normal = "2.2,2.35,2.5,2.7,3,3.6,5,8";
                break;
            case "lost": // eight at once, no two alike
                string[] lost = near ? ["halberd", "bulwark", "bulwark", "thunderhead", "gun-truck", "gold-crawler"] : ["halberd", "bulwark", "bulwark", "halberd", "thunderhead", "gun-truck", "gold-crawler", "panther", "mule", "skiff-lancer"];
                at = Open(Mover.Tank, 44, 26, middle);
                int row = near ? 3 : 5;
                for (int n = 0; n < lost.Length; n++) Add(lost[n], n % 2, at + (near ? new Vector2(-17 + 17 * (n % 3), -8 + 16 * (n / 3)) : new Vector2(-40 + 20 * (n % 5), -13 + 26 * (n / 5))), 1.3f * n, 20);
                act = age => { for (int n = 0; n < lost.Length; n++) { int unit = n; Once(n, 0, age, () => { if (World.Alive[_set[unit]]) _battle.Wreck(_set[unit]); }); } };
                break;
            case "ships": // four states in front, three that are lost behind
                at = Open(Mover.Ship, near ? 34 : 52, near ? 26 : 40, middle);
                string hull = "pike"; // no text
                if (near) zoom = 105;
                if (!near) for (int n = 0; n < 4; n++) Add(n % 2 == 0 ? hull : "lamplighter", n % 2, at + new Vector2(-45 + 30 * n, 24), -1.3f + 0.2f * n, new[] { 100, 66, 42, 16 }[n]);
                else for (int n = 0; n < 3; n++) Add("lamplighter", 0, at + new Vector2(-28 + 28 * n, 17), -0.4f + 0.2f * n, new[] { 66, 42, 16 }[n]);
                int first = _set.Count;
                foreach ((string who, float x) in new[] { ("lamplighter", -1f), ("pike", 0f), ("saltkeep", 1f) }) Add(who, 1, at + new Vector2(x * (near ? 32 : 40), -15), 0.3f + x, 20);
                act = age => { for (int n = first; n < _set.Count; n++) { int unit = n; Once(n, 0.4f * (n - first), age, () => _battle.Wreck(_set[unit])); } };
                normal = "-0.2,0.15,0.6,1.3,2.5,5,9,16";
                break;
            case "air":
                at = Open(Mover.Tank, 44, 26, middle);
                if (near) zoom = 95;
                string[] flyers = ["hammerhead", "hammerhead", "wren", "hammerhead"];
                for (int n = 0; n < 4; n++) Add(flyers[n], n % 2, at + new Vector2((near ? -26 : -36) + (near ? 17 : 24) * n, near ? 23 : 24), -1.5f, new[] { 100, 66, 42, 16 }[n]);
                foreach ((string who, float x) in new[] { ("hammerhead", -1f), ("kestrel", 0f), ("zeppelin", 1f) }) Add(who, 1, at + new Vector2(x * (near ? 18 : 34), near ? 4 : -4), 0.3f + x, 20);
                act = age => { for (int n = 4; n < 7; n++) { int unit = n; Once(n, 0.3f * (n - 4), age, () => _battle.Wreck(_set[unit])); } };
                normal = "-0.2,0.2,0.6,1.1,1.7,2.4,4,10";
                break;
            case "men": // squads under fire, and one that is lost
                at = Open(Mover.Tank, 44, 26, middle);
                zoom = 80;
                for (int n = 0; n < 4; n++) Add(n % 2 == 0 ? "conscripts" : "grenadiers", 1, at + new Vector2(-18 + 12 * n, -9), 1.5f, 60);
                foreach ((string who, float x) in new[] { ("riflemen", -18f), ("panther", -6f), ("stoker", 6f), ("volt-trooper", 18f) }) Add(who, 0, at + new Vector2(x, 10), -1.5f, calm: false);
                normal = "0.15,0.35,0.6,1,1.6,2.6,4.5,9";
                break;
            case "giant":
                at = Open(Mover.Tank, 50, 30, middle);
                for (int n = 0; n < 2; n++) { int giant = Add(n == 0 ? "longlight" : "domna", n, at + new Vector2(-34 + 68 * n, 0), 1.2f, n == 0 ? 45 : 14); typeof(Giant).GetProperty("WakesAt")!.SetValue(World.GiantOf(giant), 0); }
                normal = "0,0.3,0.6,1,1.5,2,4,8";
                break;
            default: // two hundred who fight
                at = Open(Mover.Tank, 60, 40, middle);
                string[] ours = ["halberd", "riflemen", "panther", "halberd", "missile-team", "steppe-raider", "gun-truck", "riflemen"], theirs = ["bulwark", "conscripts", "thunderhead", "bulwark", "grenadiers", "bulwark", "mule", "conscripts"];
                for (int n = 0; n < 200; n++) Add((n % 2 == 0 ? ours : theirs)[n / 2 % 8], n % 2, at + new Vector2((n % 2 == 0 ? -1 : 1) * (22 + 7 * (n / 2 / 12)), -38 + 7 * (n / 2 % 12)), n % 2 == 0 ? 0 : Mathf.Pi, calm: false);
                for (byte player = 0; player < 2; player++) { byte who = player; _battle.Match.Give(new Command(who, OrderKind.AttackMove, CellAt(at), -1, [.. _set.Where(i => World.Player[i] == who).Select(World.IdOf)])); }
                for (byte player = 0; player < 2; player++) _battle.Match.Players[player].Money = 0;
                normal = "4,4.2,4.5,5,6,8,11,15";
                break;
        }
        if (night) _battle.ForceNight(true);
        float[] ages = [.. (Option("ages") ?? normal).Split(',').Select(a => a.ToFloat())];
        _battle.ReadForShow();
        _battle.HideHud();
        Input.WarpMouse(new Vector2(90, 840)); // a wreck under the pointer has a ring
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _battle.LookFrom(at, zoom, 0);
        if (Option("preset") is { } level) Video.SetPreset(level.ToInt(), save: false); // 0 is Low
        // Everybody stands there for some seconds, so that who smokes has his smoke, and the models that will break are cut.
        double zero = _battle.TickNow + (name[0] is "hit" or "men" or "battle" ? 0 : 90);
        for (int n = 0; n < ages.Length; n++)
        {
            while (_battle.TickNow < zero + ages[n] * 20 - 0.01)
            {
                act((float)((_battle.TickNow - zero) / 20));
                _battle.RunTo(Math.Min(_battle.TickNow + 1, zero + ages[n] * 20));
                if (_battle.TickNow < zero) _battle.Breaking.Settle();
            }
            RenderingServer.RenderLoopEnabled = true;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{scene}-{n:00}.png");
            RenderingServer.RenderLoopEnabled = false;
        }
        GD.Print($"{scene}: done, {_battle.Breaking.All.Count} broken"); // no text
    }
}
