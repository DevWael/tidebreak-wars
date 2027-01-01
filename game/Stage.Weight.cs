using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --strip=weight --who=TYPE,TYPE lets each one start, turn, brake, shoot, be hit and die, and takes a picture at chosen moments.
// tools/weight.sh puts them side by side. --moments="PART:SECONDS,..." says which: PART is rest, go, bend, brake, shot, hit, fall.
public partial class Stage
{
    private async Task Weigh_(Battle battle, string type, int field, float far, float turn, float steep)
    {
        World world = battle.Match.World;
        Map map = world.Map;
        UnitType kind = world.Types.All[world.Types.Find(type)];
        async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        void Give(int unit, OrderKind order, int cell = -1, int target = -1) => world.Give(new Command(world.Player[unit], order, cell, target, [world.IdOf(unit)]));
        if (kind.Mover == Mover.Ship)
        {
            // The middle of the widest deep water.
            bool Deep(int cell) => cell >= 0 && cell < map.Cells && map.Has(cell) && map.CanPark(Mover.Ship, cell) && map.NeverCloses(Mover.Ship, cell);
            field = Enumerable.Range(0, map.Cells).Where(c => c % 7 == 0 && Deep(c) && Enumerable.Range(-4, 26).All(x => Deep(c + x * 2) && Deep(c + x * 2 + 10 * map.Width) && Deep(c + x * 2 - 10 * map.Width))).DefaultIfEmpty(map.Harbour(0)).First();
        }
        int one = world.Add(world.Types.Find(type), 0, field), foe = world.Add(world.Types.Find(Option("foe", kind.Mover == Mover.Ship ? "pike" : "bulwark")), 1, field + 12 - 8 * map.Width);
        (world.FaceX[one], world.FaceY[one]) = (1000, 0);
        Give(one, OrderKind.SetStance, (int)Stance.HoldFire);
        Give(foe, OrderKind.SetStance, (int)Stance.HoldFire);
        (string Part, float At)[] moments = [.. Option("moments", "go:0,go:0.2,go:0.5,bend:0.5,brake:0,brake:0.2,brake:0.5,shot:0.05,shot:0.15,shot:0.4,hit:0.05,hit:0.2").Split(',').Select(m => (m.Split(':')[0], m.Split(':')[1].ToFloat()))];
        int taken = 0;
        float fps = Option("fps", "60").ToFloat();
        Vector3 where = battle.PlaceOf(one);
        async Task Play(string part, Func<bool> done, float seconds)
        {
            var left = moments.Select((m, n) => (m.Part, m.At, n)).Where(m => m.Part == part).OrderBy(m => m.At).ToList();
            float most = left.Count > 0 ? left[^1].At : 0;
            for (int f = 0; f <= seconds * fps && (f <= most * fps || !done()); f++)
            {
                bool now = left.Count > 0 && f >= left[0].At * fps - 0.5f;
                if (battle.Now.Alive[one]) where = battle.PlaceOf(one);
                _follow = (battle, () => where, far, turn, steep);
                battle.LookFrom(new Vector2(where.X, where.Z), Math.Max(40, far), 0);
                if (OS.GetCmdlineUserArgs().Contains("--tell")) GD.Print($"{part} {f}: {where} heading {battle.Now.Heading[one]:0.00}");
                await Frame();
                if (!now) continue;
                // This one is drawn, and the clock stands still for it.
                GetViewport().Disable3D = false;
                battle.Paused = true;
                for (int n = 0; n < 2; n++) await Frame();
                GetViewport().GetTexture().GetImage().SavePng($"{folder}/{type}-{left[0].n:00}.png");
                battle.Paused = false;
                GetViewport().Disable3D = true;
                taken++;
                left.RemoveAt(0);
            }
            GD.Print($"weight: {type} {part}, {taken} pictures at {world.Tick}");
        }
        bool Seen(EventKind a, int unit) => battle.Now.Events.Any(e => (e.Kind == a || a == EventKind.Shot && e.Kind == EventKind.Miss) && e.Unit == unit);
        GetViewport().Disable3D = true;
        for (int n = 0; n < fps; n++) { battle.LookFrom(new Vector2(where.X, where.Z), Math.Max(40, far), 0); await Frame(); }
        await Play("rest", () => true, 20);
        Give(one, OrderKind.Move, field + 9);
        await Play("wait", () => battle.Now.Moving[one], 4);
        await Play("go", () => world.X[one] > map.CentreX(field + 6), 6);
        Give(one, OrderKind.Move, field + 14 + 7 * map.Width);
        await Play("bend", () => map.Between(world.CellOf(one), field + 14 + 7 * map.Width) < 1_500L * 1_500 || !battle.Now.Moving[one], 7);
        Give(one, OrderKind.None);
        await Play("stop", () => !battle.Now.Moving[one], 3);
        await Play("brake", () => false, 1.6f);
        Give(one, OrderKind.Attack, -1, world.IdOf(foe));
        await Play("aim", () => Seen(EventKind.Shot, one), 12);
        await Play("shot", () => false, 1.6f);
        Give(one, OrderKind.None);
        Give(foe, OrderKind.Attack, -1, world.IdOf(one));
        int health = world.Health[one];
        await Play("wound", () => world.Health[one] < health, 12);
        await Play("hit", () => false, 1.5f);
        world.Health[one] = 1;
        await Play("last", () => !world.Alive[one], 12);
        await Play("fall", () => true, 9);
        foreach (int gone in new[] { one, foe }) if (world.Alive[gone]) battle.Wreck(gone);
        for (int n = 0; n < 30; n++) await Frame();
    }
}
