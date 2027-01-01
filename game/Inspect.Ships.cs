using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --inspect=FOLDER --who=ID,ID --sail=day|night|storm|shore takes each ship while it lies there, starts, turns, stops and turns on the spot, from near
// and from 205 m, always from the same places. tools/ships.py puts them on sheets. docs/ships.md
public partial class Inspect
{
    private async Task Sail(UnitType type, Vector2 sea)
    {
        Map map = World.Map;
        if (Option("sail", "") == "shore") { await Land(type); return; } // no text
        string hour = Option("sail", "day"), coat = type.Army is "nato" or "all" or "none" ? "usa" : type.Army == "soviet" ? "russia" : type.Army;
        bool red = Country.Find(coat)!.Union == Union.Soviet;
        Paint.Wear(red ? "usa" : coat, red ? coat : "russia");
        byte player = red ? (byte)1 : (byte)0;
        float sun = Mathf.RadToDeg(_battle.Ground.Sun.GlobalRotation.Y), heads = sun + 68, size = UnitModels.LengthOf(type), tall = UnitModels.HeightOf(type);
        Vector3 ahead = new Vector3(0, 0, 1).Rotated(Vector3.Up, Mathf.DegToRad(heads)), aside = new Vector3(0, 0, 1).Rotated(Vector3.Up, Mathf.DegToRad(heads - 90));
        Vector3 middle = new(sea.X, 0, sea.Y);
        int CellAt(Vector3 at) => map.CellAt((int)(at.X * 1000), (int)(at.Z * 1000));
        int one = Put(type, player, CellAt(middle - ahead * 20));
        while (one >= _battle.Now.Count || !_battle.Now.Alive[one]) await Frame();
        (World.FaceX[one], World.FaceY[one]) = ((int)(ahead.X * 1000), (int)(ahead.Z * 1000));
        Vector3 At() => _battle.PlaceOf(one);
        void Look(float far, float yaw, float steep, float fov)
        {
            UnitModels.Close = far is > 0 and < 60;
            _eye = (() => At() + Vector3.Up * (far == 0 ? 0 : tall * 0.35f), far, Mathf.DegToRad(yaw), Mathf.DegToRad(steep), fov);
            _battle.Camera.Fov = fov;
            _battle.Cameraman = far == 0 ? null : Hold;
            if (far == 0) _battle.LookFrom(new Vector2(At().X, At().Z), High, 0);
        }
        // From near the whole hull with the water around it; from high up as many points for each metre as on a screen with 1440 lines.
        void Near_(float turn, float steep = 20) { float far = size / 2 + Near; Look(far, turn, steep, Math.Clamp(Mathf.RadToDeg(2 * Mathf.Atan(size * 0.40f / far)), 12, 75)); }
        void Above() => Look(0, 0, 0, Mathf.RadToDeg(2 * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(20)) * GetWindow().Size.Y / 1440f)));
        async Task Both(string name, float turn)
        {
            Near_(turn); await Frame(); _fresh = true; Say(name); await Take($"{type.Id}-{hour}-{name}"); Say("taken");
            Above(); await Frame(); await Frame(); await Take($"{type.Id}-{hour}-{name}-high");
        }
        void Say(string what) => GD.Print($"inspect: {type.Id} {what} at {Time.GetTicksMsec() / 1000f:F1} s, tick {World.Tick}, moves {_battle.Now.Moving[one]}, {At()}");
        void Go(Vector3 to) => World.Give(new Command(player, OrderKind.Move, CellAt(to), -1, [World.IdOf(one)]));
        if (hour == "night") _battle.ForceNight(true); // no text
        if (hour == "storm") WeatherView.Forced = (WeatherKind.Rain, 90, false); // no text
        Near_(sun + 30);
        await Wait(type.Dives > 0 ? 6 : 3);
        await Both("rest", sun + 30);
        if (hour == "day") { Near_(heads - 142, 26); await Frame(); await Take($"{type.Id}-{hour}-behind"); } // no text
        Go(middle + ahead * 34);
        for (int n = 0; n < 4 * Fps && !_battle.Now.Moving[one]; n++) await Frame();
        await Wait(0.7f);
        if (hour == "day") await Both("start", sun + 30); // no text
        await Wait(2.2f);
        await Both("sails", sun + 30);
        Go(At() + aside * 30 + ahead * 6);
        await Wait(1.3f);
        if (hour == "day") await Both("curve", sun + 30); // no text
        World.Give(new Command(player, OrderKind.None, -1, -1, [World.IdOf(one)]));
        await Wait(0.7f);
        if (hour == "day") // no text
        {
            await Both("stop", sun + 30);
            await Wait(2);
            float way = _battle.Now.Heading[one];
            Go(At() - new Vector3(Mathf.Sin(way), 0, Mathf.Cos(way)) * 30);
            await Wait(1.2f);
            await Both("turn", sun + 30);
        }
        await Remove(one);
        if (hour == "night") _battle.ForceNight(false); // no text
    }

    /// <summary>It comes ashore and goes back: taken just before the line, on it, just after it, some seconds later, and on its way out. A landing ship runs up as far as it can.</summary>
    private async Task Land(UnitType type)
    {
        Map map = World.Map;
        bool ship = type.Mover == Mover.Ship;
        string coat = type.Army is "nato" or "all" or "none" ? "usa" : type.Army == "soviet" ? "russia" : type.Army;
        bool red = Country.Find(coat)!.Union == Union.Soviet;
        Paint.Wear(red ? "usa" : coat, red ? coat : "russia");
        byte player = red ? (byte)1 : (byte)0;
        float level = map.Clock.Level(World.Tick) / 1000f, sun = Mathf.RadToDeg(_battle.Ground.Sun.GlobalRotation.Y), size = UnitModels.LengthOf(type), tall = UnitModels.HeightOf(type);
        // A straight shore: 26 m out deep water, 26 m in dry ground, and free of everything.
        float Ground(Vector2 at) => _battle.Ground.Land.HeightAt(at.X, at.Y);
        int CellAt(Vector2 at) => map.CellAt((int)(at.X * 1000), (int)(at.Y * 1000));
        bool Goes(Vector2 at) => at.X > 20 && at.Y > 20 && at.X < map.Wide * 2 - 20 && at.Y < map.High * 2 - 20 && map.CanPark(type.Mover, CellAt(at));
        (float best, Vector2 line, Vector2 inland, float side) = (float.MaxValue, default, default, 62);
        // Nothing may stand between the eye and the shore.
        bool Clear(Vector2 at, Vector2 way, float turn)
        {
            float yaw = Mathf.Atan2(way.X, way.Y) + Mathf.DegToRad(turn);
            var to = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            foreach (float from in new[] { -size * 1.2f, -size * 0.6f, 0, 8, 16 })
                for (float m = 4; m < size / 2 + 34; m += 3)
                    if (Ground(at + way * from + to * m) > level + 0.6f + m * 0.08f) return false;
            return _battle.Ground.Land.Things.All(t => { Vector2 off = new Vector2(t.X, t.Z) - at; float m = off.Dot(to); return m < 2 || m > size / 2 + 28 || (off - to * m).Length() > 12; });
        }
        for (float z = 60; z < map.High * 2 - 60; z += 9)
            for (float x = 60; x < map.Wide * 2 - 60; x += 9)
            {
                var at = new Vector2(x, z);
                if (Math.Abs(Ground(at) - level) > 0.25f) continue;
                for (int n = 0; n < 8; n++)
                {
                    Vector2 way = Vector2.FromAngle(n * Mathf.Pi / 4);
                    float deep = level - Ground(at - way * 30), high = Ground(at + way * 30) - level;
                    if (deep < 2.6f || high is < 0.3f or > 4 || !Goes(at - way * 30) || Enumerable.Range(0, 12).Any(k => Ground(at - way * 12 + Vector2.FromAngle(k * Mathf.Pi / 6) * 30) > level + 3) || !ship && !Enumerable.Range(-6, 13).All(k => Goes(at + way * k * 5))) continue;
                    float bad = Enumerable.Range(1, 5).Sum(k => Math.Max(0, Ground(at - way * k * 6) - Ground(at - way * (k - 1) * 6)) + Math.Max(0, Ground(at + way * (k - 1) * 6) - Ground(at + way * k * 6))) + 0.2f * Math.Abs(high - 1.5f) + 0.3f * Math.Abs(way.AngleTo(Vector2.FromAngle(Mathf.DegToRad(90 - sun - 75)))) + 4f / (1 + _battle.Ground.Land.Things.Min(t => new Vector2(t.X, t.Z).DistanceTo(at)));
                    if (bad >= best) continue;
                    foreach (float turn in new[] { 62f, -62f })
                        if (Clear(at, way, turn)) { (best, line, inland, side) = (bad, at, way, turn); break; }
                }
            }
        if (best == float.MaxValue) { GD.PrintErr($"inspect: no shore for {type.Id}"); return; }
        Vector2 From(float m) => line + inland * m;
        int one = Put(type, player, CellAt(From(-30)));
        while (one >= _battle.Now.Count || !_battle.Now.Alive[one]) await Frame();
        (World.FaceX[one], World.FaceY[one]) = ((int)(inland.X * 1000), (int)(inland.Y * 1000));
        float heads = Mathf.RadToDeg(Mathf.Atan2(inland.X, inland.Y)), yaw = heads + side;
        float far = size / 2 + 20;
        void Look(float more) { UnitModels.Close = true; _eye = (() => _battle.PlaceOf(one) + Vector3.Up * tall * 0.3f, far + more, Mathf.DegToRad(yaw), Mathf.DegToRad(22), Math.Clamp(Mathf.RadToDeg(2 * Mathf.Atan(size * 0.48f / far)), 14, 75)); _battle.Camera.Fov = _eye.Value.Fov; _battle.Cameraman = Hold; }
        float Past() => new Vector2(_battle.PlaceOf(one).X - line.X, _battle.PlaceOf(one).Z - line.Y).Dot(inland);
        Look(0);
        await Wait(1.5f);
        GD.Print($"inspect: {type.Id} at the shore {line}, the sea at {level:F1}");
        int shot = 0;
        async Task Snap(string name) { _fresh = true; shot++; await Take($"{type.Id}-shore-{name}"); GD.Print($"inspect: {name} {Past():F1} m past the line"); }
        int goal = Enumerable.Range(0, 60).Select(k => 30 - k).Select(k => CellAt(From(k))).First(c => map.CanPark(type.Mover, c) && !map.IsClosed(type.Mover, c, World.Tick));
        World.Give(new Command(player, OrderKind.Move, goal, -1, [World.IdOf(one)]));
        for (int n = 0; n < 14 * Fps && Past() < (ship ? -size * 0.62f : -2.5f) && (n < Fps * 2 || _battle.Now.Moving[one]); n++) await Frame();
        await Snap("in-1");
        await Wait(0.5f); await Snap("in-2");
        await Wait(0.9f); await Snap("in-3");
        await Wait(3.5f); await Snap("in-4");
        World.Give(new Command(player, OrderKind.Move, CellAt(From(-32)), -1, [World.IdOf(one)]));
        for (int n = 0; n < 14 * Fps && Past() > (ship ? -size * 0.7f : 2.5f); n++) await Frame();
        await Snap("out-1");
        await Wait(0.8f); await Snap("out-2");
        await Remove(one);
    }
}
