using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=guns: how the guns of a base look round, aim, fire and rest. docs/strongholds.md
public partial class SelfTest
{
    private async Task CheckGuns()
    {
        const float dt = 1 / 30f;
        var match = new Match(MatchSetup.Bases(3, null, BotLevel.Easy));
        Map map = match.World.Map;
        Landscape land = Landscape.Of(map);
        var camera = new Camera3D();
        AddChild(camera);
        var guns = new BuildingModels(land, only: []);
        AddChild(guns);
        await Frames(2);
        Vector3 at = new(map.CentreX(map.Home(0, Mover.Land)) / 1000f, 0, map.CentreY(map.Home(0, Mover.Land)) / 1000f);
        at.Y = land.HeightAt(at.X, at.Z);
        camera.LookAtFromPosition(at + new Vector3(0, 7, 12), at);
        void Pass(UnitType type, float seconds, BuildingModels.Sight? sees)
        {
            for (float t = 0; t < seconds; t += dt) { guns.Begin(camera, dt, seen: 30); guns.Look(5, sees); guns.Draw(5, type, 0, 0, at, 0, at.Y, false, false); guns.End(); }
        }
        List<string> early = [], low = [], stays = [], crooked = [], alone = [], outside = [];
        int count = 0;
        foreach (UnitType type in match.World.Types.All.Where(t => t.IsBuilding && guns.Aims(t)))
        {
            count++;
            guns.Forget(5);
            Pass(type, 4, null);
            float rest = guns.LiftOf(5), way = 1.1f;
            Pass(type, 6, new(way, 0.2f, 1.4f, false));
            if (Math.Abs(guns.LiftOf(5) - rest) > 0.02f || Math.Abs(Mathf.AngleDifference(guns.TurnOf(5), way)) > 0.05f) early.Add(type.Id);
            Pass(type, 6, new(way, type.Role == Role.AntiAir ? 0.5f : 0.02f, 0.5f, true));
            float up = guns.LiftOf(5);
            if (Math.Abs(up - rest) < 0.05f) low.Add(type.Id);
            if (Math.Abs(BuildingModels.LiftIn(guns.LastOf(5).Where.Basis)) is < 0.02f or > 2) low.Add($"{type.Id} is not told to the shader");
            Vector3 to = at + new Vector3(Mathf.Sin(way), 0.1f, Mathf.Cos(way)) * 40, mouth = guns.Fire(5, type, to, false);
            if (new Vector2(mouth.X - at.X, mouth.Z - at.Z).Length() > 10 || mouth.Y < at.Y + 0.8f || mouth.Y > at.Y + 20 || !mouth.IsFinite()) crooked.Add($"{type.Id} {mouth - at}");
            float most = guns.Stores.Furthest(5, type, at);
            if (guns.Stores.Count == 0 && !type.OnWater && type.Id != "pharos") // it fills its whole ground
                 alone.Add(type.Id);
            if (most > 0.05f) outside.Add($"{type.Id} {most:F2} m");
            Pass(type, 24, null);
            if (Math.Abs(guns.LiftOf(5) - rest) > 0.03f) stays.Add(type.Id);
        }
        Check("each gun only follows who is too far away, with its barrel at rest", count > 12 && early.Count == 0, $"{count}: {string.Join(", ", early)}");
        Check("and brings its barrel up for who is near enough", low.Count == 0, string.Join(", ", low));
        Check("its shot leaves from the end of its barrel", crooked.Count == 0, string.Join(", ", crooked));
        Check("after the fight the barrel goes back to its rest", stays.Count == 0, string.Join(", ", stays));
        Check("rounds and boxes lie beside each gun on land", alone.Count == 0, string.Join(", ", alone));
        Check("and all of it on its own ground, so nobody drives through it", outside.Count == 0, string.Join(", ", outside));
        guns.QueueFree();
        camera.QueueFree();
        await Frames(2);
    }
}
