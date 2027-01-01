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
        void Say(string what) => GD.Print($"inspect: {type.Id} {what} at {Time.GetTicksMsec() / 1000f:F1} s");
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
}
