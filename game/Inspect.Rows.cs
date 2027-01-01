using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// --rows=yes: what two stills cannot show. Six pictures in four seconds while a piece does nothing, and six in one second when it starts, turns and stops;
/// of a building six while it is put up. Each picture at rest is taken a second time with nothing but the piece before one plain colour
/// (rest-N-bare), so that tools/inspect_rows.py can count which points of it change.
/// </summary>
public partial class Inspect
{
    private const uint Bare = 1u << 18;
    private const float Patience = 6; // s: so long it has stood there before the first picture
    private static readonly string[] Pieces = ["_units", "_buildings", "_effects", "_plumes", "_work", "_breakage", "_alive", "_giants", "_walls", "_domes", "_pontoons", "_sailing", "_lamps", "_missiles"];
    private static readonly Godot.Environment Plain = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(1, 0, 1), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.8f, 0.85f, 0.9f), AmbientLightEnergy = 0.7f,
    };

    private static void Mark(Node node)
    {
        if (node is GeometryInstance3D { Layers: not 0 } shape) shape.Layers |= Bare;
        foreach (Node child in node.GetChildren()) Mark(child);
    }

    /// <summary>The same moment twice: as it is, and the piece alone. What is farther away than the piece is cut off.</summary>
    private async Task TakeBoth(string name, float far)
    {
        await Take(name);
        foreach (string part in Pieces)
            if (typeof(Battle).GetField(part, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(_battle) is Node node) Mark(node);
        Camera3D eye = _battle.Camera;
        (uint sees, float end, Godot.Environment? air) = (eye.CullMask, eye.Far, eye.Environment);
        _bareFar = far;
        (eye.CullMask, eye.Environment) = (Bare, Plain);
        await Take(name + "-bare");
        _bareFar = 0;
        (eye.CullMask, eye.Far, eye.Environment) = (sees, end, air);
    }

    private float _bareFar;

    /// <param name="at">Where the piece is now.</param>
    private async Task Rows(UnitType type, int one, byte player, Func<Vector3> at, Action<float, float, float> see, float size, float front, float side, Vector3 ahead, Vector3 aside, float span)
    {
        bool still = type.IsBuilding, flies = type.Mover == Mover.Air || type.Crosses == Crossing.Leap;
        if (GetWindow() is { Size.X: > 500 } window) (window.MinSize, window.Size) = (Vector2I.Zero, new Vector2I(480, 270)); // small pictures are enough, and take a quarter of the time
        int CellAt(Vector3 place) => World.Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));
        // By the time of the rules, which lag behind the pictures on a slow computer. So a fifth of a second is one everywhere.
        async Task Wait(float seconds) { int until = World.Tick + Mathf.RoundToInt(seconds * Tide.TicksPerSecond); while (World.Tick < until) await Frame(); }
        float Age() => (World.Tick - World.Born[one]) / (float)Tide.TicksPerSecond;
        if (still)
        {
            see(front, 12, 1.15f);
            for (int n = 0; n < 6; n++)
            {
                while (Age() < span * (0.06f + 0.18f * n)) await Frame();
                await Take($"{type.Id}-up-{n + 1}");
            }
        }
        see(side, 14, 1);
        bool only = Option("moves", "") != "" && !still; // --moves: without the pictures at rest
        await Wait(only ? 1 : still ? 1 : type.Dives > 0 ? 5 : Patience);
        while (still && Age() < span + Patience) await Frame();
        for (int n = 0; n < 6 && !only; n++)
        {
            await TakeBoth($"{type.Id}-rest-{n + 1}", size * 1.5f + Near + 6);
            await Wait(0.8f);
        }
        if (still) return;

        // The camera stands still and the piece goes through its picture, so that one sees how far it comes. What flies or leaps is followed.
        void Hold(Vector3 centre) => _eye = (() => centre, _eye!.Value.Far, _eye.Value.Yaw, _eye.Value.Steep, _eye.Value.Fov);
        async Task Six(string name)
        {
            for (int n = 0; n < 6; n++)
            {
                await Take($"{type.Id}-{name}-{n + 1}");
                GD.Print($"row {type.Id} {name} {n + 1}: {at()} tick {World.Tick} moves {_battle.Now.Moving[one]} heading {_battle.Now.Heading[one]:F2} does {string.Join(" ", Enumerable.Range(0, type.Mover == Mover.Foot ? type.Figures : 0).Select(n => _battle.DoesNow(one, n)))}");
                await Wait(0.2f);
            }
        }
        void Go(Vector3 to) => World.Give(new Command(player, OrderKind.Move, CellAt(to), -1, [World.IdOf(one)]));
        float lift = _eye!.Value.At().Y - at().Y;
        async Task<Vector3> Flow() { Vector3 was = at(); await Wait(0.2f); return (at() - was) * 5; }

        see(front, 14, 1.7f);
        if (!flies) Hold(at() + ahead * Math.Min(3, size * 0.3f) + Vector3.Up * lift);
        Go(at() + ahead * 60);
        for (int n = 0; n < 4 * Fps && !_battle.Now.Moving[one]; n++) await Frame();
        await Six("start");
        await Wait(1.2f);
        // Around the corner: first the order, then the pictures, when the hull has begun to turn.
        Go(at() + aside * 40 + ahead * 6);
        await Wait(0.15f);
        Vector3 flow = await Flow();
        see(front, 16, 1.9f);
        if (!flies) Hold(at() + flow * 0.4f + Vector3.Up * lift);
        await Six("curve");
        // What is fast was there already, and nobody saw it stop. So it gets a way that is long enough.
        flow = await Flow();
        if (flow.Length() > 1) Go(at() + flow.Normalized() * Math.Clamp(flow.Length() * 3.5f, 20, 70));
        await Wait(1.5f);
        flow = await Flow();
        see(front, 16, 1.7f);
        if (!flies) Hold(at() + flow * 0.3f + Vector3.Up * lift);
        World.Give(new Command(player, OrderKind.None, -1, -1, [World.IdOf(one)]));
        await Six("stop");
    }
}
