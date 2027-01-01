using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Development only: --inspect=FOLDER --who=ID,ID --eyes=ID:NAME,X,Y,Z,FAR,YAW,STEEP;... looks at single places of a model from very near: at the crew of a gun, at a
// wall. X, Y, Z in m of the model, YAW 0 from its front, in degrees. --moments=3 takes each three times, two seconds apart. tools/crew_looks.py writes the command. docs/crews.md
public partial class Inspect
{
    private async Task Eyes(UnitType type, int one, Func<Vector3> at)
    {
        int moments = Option("moments", "1").ToInt(); // no text
        foreach (string eye in Option("eyes", "").Split(';', StringSplitOptions.RemoveEmptyEntries)) // no text
        {
            if (!eye.StartsWith(type.Id + ":")) continue;
            string[] told = eye[(type.Id.Length + 1)..].Split(',');
            float Is(int n) => told[n].ToFloat();
            UnitModels.Close = true;
            float heading = _battle.Now.Heading[one];
            _eye = (() => at() + new Basis(Vector3.Up, _battle.Now.Heading[one]) * new Vector3(Is(1), Is(2), Is(3)), Is(4), heading + Mathf.DegToRad(Is(5)), Mathf.DegToRad(Is(6)), 30);
            _battle.Camera.Fov = 30;
            _battle.Cameraman = Hold;
            for (int n = 0; n < moments; n++) { if (n > 0) await Wait(2); await Frame(); await Frame(); await Take($"{type.Id}-{told[0]}{(moments > 1 ? $"-{n + 1}" : "")}"); } // no text
        }
    }

    /// <summary>--town=1 --folk=1: the people before each building of a base, from near.</summary>
    private async Task Folk()
    {
        await Wait(12);
        for (int i = 0; i < World.Count; i++)
        {
            if (!World.Alive[i] || World.Player[i] != 0 || World.Kind[i] != Mover.Fixed) continue;
            UnitType type = World.TypeOf(i);
            (int one, float heading) = (i, _battle.Now.Heading[i]);
            _eye = (() => _battle.PlaceOf(one) + new Basis(Vector3.Up, heading) * new Vector3(0, 0.6f, Math.Max(type.Deep, type.Wide * 0.6f) + 2.5f), 17, heading + 0.35f, 0.42f, 42);
            _battle.Cameraman = Hold;
            UnitModels.Close = true;
            _battle.WorksForShow = i;
            await Wait(1);
            _fresh = true;
            await Take($"folk-{type.Id}"); // no text
        }
    }
}
