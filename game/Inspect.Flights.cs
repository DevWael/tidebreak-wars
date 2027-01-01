using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// --flights=yes: an aircraft from its start to its landing, in rows of six pictures. What needs a field gets one, and comes home to it.
/// --falls=yes: how it goes down. tools/flights.py puts them together. docs/sky-alive.md
/// </summary>
public partial class Inspect
{
    private async Task Flights(UnitType type, int one, byte player, float size, float sun)
    {
        if (GetWindow() is { Size.X: > 500 } window) (window.MinSize, window.Size) = (Vector2I.Zero, new Vector2I(480, 270));
        Vector3 At() => _battle.PlaceOf(one);
        async Task Ticks(float seconds) { int until = World.Tick + Math.Max(1, Mathf.RoundToInt(seconds * Tide.TicksPerSecond)); while (World.Tick < until) await Frame(); }
        int CellAt(Vector3 place) => World.Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));
        void Give(OrderKind what, int cell = -1) => World.Give(new Command(player, what, cell, -1, [World.IdOf(one)]));
        // The camera keeps its direction, so that one sees the aircraft turn in the picture.
        void Watch(float yaw, float steep, float wider, float lift = 0)
        {
            float far = size + 16, fov = Mathf.RadToDeg(2 * Mathf.Atan(size * 0.62f * 9 / 16 * wider / far));
            UnitModels.Close = true;
            _eye = (() => At() + Vector3.Up * lift, far, Mathf.DegToRad(yaw), Mathf.DegToRad(steep), fov);
            _battle.Camera.Fov = fov;
            _battle.Cameraman = Hold;
        }
        async Task Six(string name, float every)
        {
            for (int n = 0; n < 6; n++)
            {
                await Take($"{type.Id}-{name}-{n + 1}");
                GD.Print($"flight {type.Id} {name} {n + 1}: {At()} heading {_battle.Now.Heading[one]:F2} sits {_battle.Now.Sits[one]:F2} landed {_battle.Now.Landed[one]}");
                await Ticks(every);
            }
        }
        float Side(float more) => Mathf.RadToDeg(_battle.Now.Heading[one]) + more;
        _fresh = true;
        Vector3 home = At();
        bool pads = type.NeedsPad || type.Jet && World.FieldOf(one) >= 0;
        if (Option("falls", "") != "")
        {
            Give(OrderKind.Move, CellAt(home + new Vector3(Mathf.Sin(_battle.Now.Heading[one]), 0, Mathf.Cos(_battle.Now.Heading[one])) * 90));
            await Ticks(1.5f);
            Watch(Side(70), 14, 2.6f, -2);
            World.Health[one] = type.Health * 30;
            await Ticks(0.8f);
            await Take($"{type.Id}-fall-1");
            Vector3 last = At(), way = (last - home) with { Y = 0 };
            way = way.LengthSquared() > 1 ? way.Normalized() : Vector3.Zero;
            float began = World.Tick, goes = type.Jet && !World.FallsHard(type) ? 24 : 5;
            // The camera goes with its largest piece, or with where it would be when it does not break.
            float Age() => (World.Tick - began) / Tide.TicksPerSecond;
            _eye = (() => _battle.Breaking.All.LastOrDefault(b => !b.Lives && b.Way != null) is { Way: { } falls } ? falls.PlaceOf(falls.Heart, Age()) : last + way * goes * Age() + Vector3.Down * Math.Min(last.Y - 6, 7 * Mathf.Pow(Age(), 1.6f)), _eye!.Value.Far * 1.5f, _eye.Value.Yaw, _eye.Value.Steep, _eye.Value.Fov);
            _battle.Wreck(one);
            for (int n = 2; n <= 6; n++) { await Ticks(n < 5 ? 0.35f : 0.5f); await Take($"{type.Id}-fall-{n}"); }
            return;
        }
        if (pads)
        {
            Give(OrderKind.Retreat);
            for (int n = 0; n < 60 * Fps && !_battle.Now.Landed[one]; n++) await Frame();
            await Ticks(1.5f);
        }
        else await Ticks(2);
        float heads = _battle.Now.Heading[one];
        Vector3 ahead = new(Mathf.Sin(heads), 0, Mathf.Cos(heads)), aside = new(ahead.Z, 0, -ahead.X);
        Watch(Side(-62), 13, 1.7f, 0.5f);
        await Frame();
        Give(OrderKind.Move, CellAt(At() + ahead * 130));
        for (int n = 0; n < 4 * Fps && !_battle.Now.Moving[one]; n++) await Frame();
        await Six("start", pads ? 0.3f : 0.2f);
        await Ticks(1);
        Give(OrderKind.Move, CellAt(At() + aside * 120 - ahead * 40));
        await Ticks(0.1f);
        Watch(Side(-25), 20, 1.9f);
        await Six("curve", 0.25f);
        if (pads)
        {
            Give(OrderKind.Retreat);
            (int px, int py) = World.PadPlace(one)!.Value;
            float Left() => new Vector2(World.X[one] - px, World.Y[one] - py).Length() / 1000;
            for (int n = 0; n < 60 * Fps && Left() > 62; n++) await Frame();
            // From before the field, or its hall would stand in the picture.
            while (!_battle.Now.Landed[one] && Left() > 40) await Frame();
            Watch(Side(66), 14, 2.1f); // from its side, or nobody sees its nose come up
            float[] at = [30, 17, 8, 2.5f, 0];
            for (int n = 0; n < 5; n++) { while (!_battle.Now.Landed[one] && Left() > at[n]) await Frame(); await Take($"{type.Id}-land-{n + 1}"); GD.Print($"flight {type.Id} land {n + 1}: {At()} {Left():F1} m"); }
            await Ticks(0.5f);
            await Take($"{type.Id}-land-6");
            return;
        }
        await Ticks(0.6f);
        heads = _battle.Now.Heading[one];
        Give(OrderKind.Move, CellAt(At() + new Vector3(Mathf.Sin(heads), 0, Mathf.Cos(heads)) * 60));
        await Ticks(1.2f);
        Watch(Side(-62), 13, 1.8f);
        Give(OrderKind.None);
        await Six("stop", 0.2f);
        if (type.Grounded < 0) return;
        Give(OrderKind.Ability);
        await Six("land", 0.5f);
    }
}
