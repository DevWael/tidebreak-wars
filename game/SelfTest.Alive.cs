using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=alive: a machine lives when nobody tells it anything, and remembers where it was. Seconds are only counted here, so a minute takes no time.
public partial class SelfTest
{
    private async Task CheckAlive()
    {
        const float dt = 1 / 30f;
        var match = new Match(MatchSetup.Bases(3, null, BotLevel.Easy));
        Map map = match.World.Map;
        Landscape land = Landscape.Of(map);
        var camera = new Camera3D();
        AddChild(camera);
        var units = new UnitModels(land, only: []);
        AddChild(units);
        var effects = new Effects(land) { Ground = map };
        AddChild(effects);
        var alive = new Alive(land, map, units, effects, match.World.Types.All.Count);
        AddChild(alive);
        await Frames(2);
        double clock = 0;
        Vector3 at = new(map.CentreX(map.Home(0, Mover.Land)) / 1000f, 0, map.CentreY(map.Home(0, Mover.Land)) / 1000f);
        at.Y = land.HeightAt(at.X, at.Z);
        UnitType Type(string id) => match.World.Types.All.First(t => t.Id == id);
        void Pass(UnitType type, float seconds, float speed = 0, bool aims = false, float level = -5, float health = 1)
        {
            for (float t = 0; t < seconds; t += dt)
            {
                clock += dt;
                at.X += speed * dt;
                camera.LookAtFromPosition(at + new Vector3(0, 12, 20), at);
                units.Begin(camera, dt);
                alive.Begin(camera.GlobalPosition, clock, level, dt, 0, 0);
                units.Draw(5, type, 0, 0, at, Basis.Identity, 0, aims ? 1f : null, 0, 0);
                alive.One(5, type, at, null, Basis.Identity, new Doing(9, speed != 0, aims, false, false, health, false, Colors.White));
                alive.End();
                units.End();
            }
        }
        // Who stands below an airship: seen through it only when somebody asks. UnitModels.Beneath.cs
        int Below(int chosen, int pointed)
        {
            (units.Chosen, units.Pointed) = (chosen < 0 ? new HashSet<int>() : [chosen], pointed);
            for (int n = 0; n < 3; n++)
            {
                camera.LookAtFromPosition(at + new Vector3(0, 170, 100), at);
                units.Begin(camera, dt);
                units.Draw(5, Type("halberd"), 0, 0, at, Basis.Identity, 0, null, 0, 0);
                units.Draw(6, Type("bulwark"), 1, 1, at + Vector3.Right * 5, Basis.Identity, 0, null, 0, 0);
                units.Draw(7, Type("zeppelin"), 0, 0, at + new Vector3(0, 16, 9), Basis.Identity, 0, null, 0, 0);
                units.End();
            }
            return units.Shining();
        }
        Check("below an airship nobody shines through it until he is chosen or under the mouse, and all do while the mouse is on the airship",
            (Below(-1, -1), Below(5, -1), Below(-1, 6), Below(-1, 7), Below(7, -1), Below(-1, -1)) == (0, 1, 1, 2, 0, 0), $"{Below(-1, -1)} {Below(5, -1)} {Below(-1, 6)} {Below(-1, 7)} {Below(7, -1)}");
        (units.Chosen, units.Pointed) = (null, -1);
        foreach (string id in new[] { "halberd", "bulwark" })
        {
            UnitType tank = Type(id);
            Pass(tank, 0.1f);
            (float man, float look) = (0, 0);
            for (int n = 0; n < 60; n++) { Pass(tank, 0.5f); man = Math.Max(man, alive.Of(5).Man); look = Math.Max(look, Math.Abs(alive.Of(5).Look)); }
            Check($"{id}: somebody looks out of the hatch, and the turret looks around, not far", man > 0.99f && look is > 0.2f and < 0.7f, $"{man:F2} out, {look:F2} to the side");
            for (int n = 0; n < 200 && alive.Of(5).Man < 0.99f; n++) Pass(tank, 0.5f);
            Pass(tank, 0.35f, aims: true);
            Check($"{id}: with an enemy he is inside at once, and the turret is his", alive.Of(5) is { Man: 0, Look: 0 }, $"{alive.Of(5)}");
            Pass(tank, 1);
            for (int n = 0; n < 200 && alive.Of(5).Man < 0.99f; n++) Pass(tank, 0.5f);
            Pass(tank, 0.35f, health: 0.9f);
            Check($"{id}: a hit sends him inside too", alive.Of(5).Man == 0, $"{alive.Of(5)}");
        }
        UnitType one = Type("halberd");
        Pass(one, 4, 6, level: at.Y + 0.9f);
        Dirt wet = alive.Of(5).Dirt;
        Pass(one, 60);
        Dirt dry = alive.Of(5).Dirt;
        Check("out of the water it is wet up to where the water stood, and dries within a minute", wet is { Wet: 1, High: > 0.95f and < 1.1f } && dry is { Wet: 0 } && wet.Mud < 0.2f, $"{wet.Wet:F2} up to {wet.High:F2} m, then {dry.Wet:F2}; mud {wet.Mud:F2}");
        Pass(one, 12, 6, level: at.Y - 0.2f);
        Check("on the shore it gets muddy", alive.Of(5).Dirt.Mud > 0.4f, $"{alive.Of(5).Dirt.Mud:F2}");
        string[] stiff = [.. UnitModels.WithoutTheirWheels()];
        Check("the file of every model that has wheels says which corners are theirs", stiff.Length == 0, stiff.Length == 0 ? "" : $"run tools/blender/rolls.py and then limbs.py for {string.Join(", ", stiff)}");
        foreach (Node node in new Node[] { alive, effects, units, camera }) node.QueueFree();
    }
}
