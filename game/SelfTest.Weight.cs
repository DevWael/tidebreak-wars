using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=weight: what is heavy moves like it, and comes to rest. No match is needed: units are driven up and down here.
public partial class SelfTest
{
    private async Task CheckWeight()
    {
        const float dt = 1 / 30f;
        Catalogue types = main.GetChildren().OfType<Battle>().FirstOrDefault()?.Match.World.Types ?? new Match(MatchSetup.Bases(3, null, BotLevel.Easy)).World.Types;
        var camera = new Camera3D { Position = new Vector3(0, 40, 40) };
        AddChild(camera);
        camera.LookAt(Vector3.Zero);
        var units = new UnitModels(only: []);
        AddChild(units);
        await Frames(2);
        UnitType[] drives = [.. types.All.Where(t => t.Mover is Mover.Tank or Mover.Hover && !t.IsGiant && t.Figures == 1 && !t.Chain && UnitModels.Has(t.Model))];
        var bad = new List<string>();
        float Nose(int unit) => units.TurnOf(unit).Z.Y; // above 0 the nose is up
        // Who stands on legs shifts his weight a little all the time.
        foreach (UnitType type in drives)
        {
            int unit = type.Index;
            float z = -14, speed = type.Speed * Tide.TicksPerSecond / 1000f, up = 0, down = 0, off = 0, last = 1;
            // One second it stands, two it drives, then it stands again.
            for (int n = 0; n < 30 * 8; n++)
            {
                if (n is >= 30 and < 60) z += speed * dt;
                units.Begin(camera, dt);
                units.Draw(unit, type, 0, 0, new Vector3(0, 0, z), Basis.Identity, 0, null, 0, 0);
                units.End();
                if (n is >= 30 and < 60) up = Math.Max(up, Nose(unit));
                if (n is >= 60 and < 100) down = Math.Min(down, Nose(unit));
                off = Math.Max(off, units.PlaceOn(unit, Vector3.Zero).DistanceTo(new Vector3(0, 0, z)));
                last = Math.Abs(Nose(unit));
            }
            if (up < 0.01f || down > -0.01f || up > 0.2f || down < -0.2f || off > 0.75f || last > (UnitModels.Walks(type) ? 0.02f : 0.004f)) bad.Add($"{type.Id}: up {up:F3}, down {down:F3}, off {off:F2} m, at rest {last:F4}");
        }
        Check($"each of {drives.Length} vehicles lifts its nose when it starts, dips when it brakes, comes to rest, and is never far from its place", drives.Length > 25 && bad.Count == 0, string.Join("\n     ", bad));

        UnitType tank = types.All.First(t => t.Id == "halberd");
        void Stand(float seconds, float? aim = null) { for (float t = 0; t < seconds; t += dt) { units.Begin(camera, dt); units.Draw(3, tank, 0, 0, Vector3.Zero, Basis.Identity, 0, aim, 0, 0); units.End(); } }
        // Only a kind of which one is leaving sight wears the paint that throws points away: see UnitModels.Solid.cs.
        UnitType men = types.All.First(t => t.Id == "riflemen");
        bool[] Wear(float seen)
        {
            units.Sight = _ => seen;
            units.Begin(camera, dt);
            foreach (UnitType type in (UnitType[])[tank, men]) units.Draw(type == tank ? 3 : 4, type, 1, 1, Vector3.Zero, Basis.Identity, 0, null, 0, 0);
            units.End();
            return [units.Dissolves(tank), units.Dissolves(men)];
        }
        bool[] before = Wear(1), leaving = Wear(0.3f), after = Wear(1);
        units.Sight = null;
        Check("tanks and men wear the paint that dissolves only while one of them leaves sight", before is [false, false] && leaving is [true, true] && after is [false, false], $"{string.Join(", ", before)}; {string.Join(", ", leaving)}; {string.Join(", ", after)}");
        Stand(1);
        Vector3 there = new(30, 0, 0);
        Vector3 muzzle = units.Fire(3, tank, Vector3.Zero, 0, there, false);
        Stand(0.13f, Mathf.Pi / 2);
        float rolled = units.TurnOf(3).X.Y, tip = Mathf.Atan2(units.TipOf(3, tank).X, units.TipOf(3, tank).Z);
        Check("a shot to the side leaves over the barrel, which is there a moment later, and rocks the tank", muzzle.X > 4 && Math.Abs(Mathf.AngleDifference(tip, Mathf.Pi / 2)) < 0.25f && Math.Abs(rolled) > 0.008f, $"muzzle {muzzle}, barrel {tip:F2}, rolled {rolled:F3}");
        Stand(5);
        units.Struck(3, tank, Vector3.Back, 150);
        Stand(0.12f);
        float struck = Nose(3);
        Stand(6);
        Check("a hit throws it to where the shot was going, and it stands still again", struck < -0.01f && Math.Abs(Nose(3)) < 0.003f, $"{struck:F3}, then {Nose(3):F4}");

        // What the shader is told has to come back the same: twice a whole number over what was there.
        float at = 0, pace = 0, most = 0;
        for (int n = 0; n < 200; n++) { UnitModels.Swing(ref at, ref pace, 2.5f, 3.5f, 11, dt); most = Math.Max(most, at); }
        Check("a turret stops where it should, without going past", Math.Abs(at - 2.5f) < 0.001f && most < 2.53f && pace == 0, $"{at:F3}, at most {most:F3}");
        (at, pace) = (0, 0);
        for (int n = 0; n < 30; n++) UnitModels.Swing(ref at, ref pace, 2.5f, 3.5f, 11, 0.267f);
        Check("it stops there at 16 times the speed too", Math.Abs(at - 2.5f) < 0.001f && pace == 0, $"{at:F3}");
        // A break falls on the pieces of the model: a wheel belongs to the hull and an aerial to what it stands on.
        Check("whoever breaks a tank knows its wheels, belts and aerials", UnitModels.PartOf(2) == 2 && UnitModels.PartOf(27) == 0 && UnitModels.PartOf(50) == 0 && UnitModels.PartOf(65.3f) == 0 && UnitModels.PartOf(81.2f) == 1 && UnitModels.PartOf(102) == 1);

        var air = new Soaring();
        UnitType flyer = types.All.First(t => t.Id == "hammerhead"), ship = types.All.First(t => t.Id == "pike");
        double clock = 1;
        float far = 0, heading = 0, curve = 0;
        Basis Fly(float sits) { clock += dt; return air.Lean(0, flyer, new Vector3(0, 12 * (1 - sits), far), heading, sits, false, clock, dt, out _); }
        for (int n = 0; n < 60; n++) Fly(0);
        float starts = 0, stops = 0;
        for (int n = 0; n < 60; n++) { far += flyer.Speed * Tide.TicksPerSecond / 1000f * dt; starts = Math.Min(starts, Fly(0).Z.Y); }
        for (int n = 0; n < 30; n++) stops = Math.Max(stops, Fly(0).Z.Y);
        for (int n = 0; n < 40; n++) { far += flyer.Speed * Tide.TicksPerSecond / 1000f * dt; heading += 1.5f * dt; curve = Math.Max(curve, Math.Abs(Fly(0).X.Y)); }
        float wobbles = 0, still = 1;
        for (int n = 0; n < 200; n++) { Basis now = Fly(Math.Min(1, n / 30f)); if (n is > 31 and < 50) wobbles = Math.Max(wobbles, Math.Abs(now.Z.Y)); still = Math.Abs(now.Z.Y) + Math.Abs(now.X.Y); }
        Check("an aircraft puts its nose down to start and up to stop, lies into a curve, and wobbles when it touches down", starts is < -0.08f and > -0.6f && stops > 0.03f && curve > 0.06f && wobbles > 0.01f && still < 0.004f, $"starts {starts:F2}, stops {stops:F2}, curve {curve:F2}, wobbles {wobbles:F3}, still {still:F4}");
        // Jets: first it rolls, and then its nose comes around. A fighter is there before a bomber has begun.
        float Rolls(string id)
        {
            UnitType jet = types.All.First(t => t.Id == id);
            (var sky, float way, float x, float z, int first, float most_) = (new Soaring(), 0, 0, 0, 0, 0);
            for (int n = 0; n < 90; n++)
            {
                clock += dt;
                if (n > 30) way += jet.Turn * Tide.TicksPerSecond / 1000f * dt;
                (x, z) = (x + Mathf.Sin(way) * jet.Speed * 0.02f * dt, z + Mathf.Cos(way) * jet.Speed * 0.02f * dt);
                Basis now = sky.Lean(3, jet, new Vector3(x, 20, z), way, 0, false, clock, dt, out _, 20);
                most_ = Math.Max(most_, Math.Abs(now.X.Y));
                if (first == 0 && Math.Abs(now.X.Y) > 0.3f) first = n - 30;
                if (Math.Abs(Mathf.AngleDifference(Mathf.Atan2(now.Z.X, now.Z.Z), way)) > 0.36f) first = 999;
            }
            return first == 0 || most_ < 0.3f ? 998 : first * dt;
        }
        (float quick, float slow) = (Rolls("kestrel"), Rolls("nightjar"));
        Check("a fighter snaps into its curve, a bomber takes its time, and both look where they fly", quick < 0.3f && slow > quick * 1.3f && slow < 2, $"{quick:F2} s and {slow:F2} s");
        string[] stiff_ = [.. UnitModels.WithoutTheirSurfaces()];
        Check("every aircraft has the flaps and rudders of the table in its file", stiff_.Length == 0, string.Join(" ", stiff_));
        Basis lies = Basis.Identity;
        for (int n = 0; n < 150; n++) lies = air.Lists(1, ship, true, false, dt);
        bool tilted = Math.Abs(lies.X.Y) > 0.06f;
        for (int n = 0; n < 150; n++) lies = air.Lists(1, ship, false, false, dt);
        Check("a ship on dry ground lies on one side, and comes up with the water", tilted && lies == Basis.Identity);
        CheckWays(units, types, camera, dt);
        units.QueueFree();
        camera.QueueFree();
    }
}
