using Godot;

namespace TidebreakWars.Game;

// The small railway and the cable car.
public sealed partial class LifeView
{
    private float _train, _trainPace, _trainRests = 12, _trainRoll, _cabin, _cabinRests = 10;
    private bool _trainBack, _cabinBack;

    private ShaderMaterial Iron() { var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://life.gdshader") }; paint.SetShaderParameter("stays", 1f); return paint; }

    private void BeginRails()
    {
        if (_plan!.Rails is { } rails)
        {
            ShaderMaterial iron = Iron();
            // In pieces, so that each comes out of the clouds when somebody finds it, and only those in view are drawn.
            for (float from = 0; from < rails.Way.Length - 1; from += 48)
            {
                Vector3 middle = rails.Way.At(from + 24, out _);
                var shape = new LifeShape(4);
                float to = Math.Min(rails.Way.Length, from + 48);
                shape.Paint("8b8272");
                for (float s = from; s < to; s += 4) // gravel
                {
                    (Vector3 a, Vector3 sideA) = Rail(s, 1.15f);
                    (Vector3 b, Vector3 sideB) = Rail(Math.Min(s + 4, to), 1.15f);
                    Vector3 up = Vector3.Up * 0.10f;
                    shape.Quad(a - sideA + up, b - sideB + up, b + sideB + up, a + sideA + up);
                }
                shape.Paint("5e4a38");
                for (float s = from + 0.6f; s < to; s += 1.3f)
                {
                    Vector3 at = rails.Way.At(s, out float heading) - middle;
                    shape.In(at + Vector3.Up * 0.12f, heading).Box(Vector3.Zero, new Vector3(1.7f, 0.12f, 0.26f));
                }
                shape.Out().Paint("77736c");
                for (float s = from; s < to; s += 2)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        (Vector3 a, Vector3 sideA) = Rail(s, 0.5f);
                        (Vector3 b, Vector3 sideB) = Rail(Math.Min(s + 2, to), 0.5f);
                        Vector3 low = Vector3.Up * 0.17f, top = Vector3.Up * 0.29f, p = a + sideA * side, q = b + sideB * side, wide = sideA.Normalized() * 0.05f;
                        shape.Quad(p - wide + top, q - wide + top, q + wide + top, p + wide + top).Quad(p - wide + low, q - wide + low, q - wide + top, p - wide + top).Quad(p + wide + top, q + wide + top, q + wide + low, p + wide + low);
                    }
                AddChild(new MeshInstance3D { Mesh = shape.Done(), MaterialOverride = iron, Position = middle, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 620 });

                (Vector3, Vector3) Rail(float s, float half) { Vector3 at = rails.Way.At(s, out float heading) - middle; return (at, new Vector3(Mathf.Cos(heading), 0, -Mathf.Sin(heading)) * half); }
            }
            _train = Any(0.2f, 0.8f) * rails.Way.Length;
            _trainRests = 0;
        }
        if (_plan.Rope is { } rope)
        {
            var shape = new LifeShape(4);
            (Vector3 a, Vector3 b) = (Hang(rope, 0, 0), Hang(rope, 1, 0));
            Vector3 middle = (a + b) / 2;
            shape.Paint("3a3d40");
            foreach (float side in (ReadOnlySpan<float>)[-1.6f, 1.6f])
                for (int n = 0; n < 24; n++) shape.Bar(Hang(rope, n / 24f, side) - middle, Hang(rope, (n + 1) / 24f, side) - middle, 0.06f, 0.06f, 1, 3);
            AddChild(new MeshInstance3D { Mesh = shape.Done(), MaterialOverride = Iron(), Position = middle, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    /// <summary>A place on the cable.</summary>
    private static Vector3 Hang(LifePlan.Ropeway rope, float part, float side)
    {
        (Vector3 from, float size) = rope.Masts[0];
        (Vector3 to, _) = rope.Masts[1];
        Vector3 way = ((to - from) with { Y = 0 }).Normalized();
        return from.Lerp(to, part) + Vector3.Up * (12 * size - LifePlan.Sag(rope.Length) * 4 * part * (1 - part)) + new Vector3(way.Z, 0, -way.X) * side;
    }

    private void ShowRails(float delta)
    {
        if (_plan!.Rails is { } rails) Roll(rails, delta);
        if (_plan.Rope is not { } rope) return;
        foreach ((Vector3 foot, float size) in rope.Masts)
        {
            float heading = Mathf.Atan2(rope.Masts[1].Foot.X - rope.Masts[0].Foot.X, rope.Masts[1].Foot.Z - rope.Masts[0].Foot.Z);
            _crowd.Put(LifeKind.Pylon, new Transform3D(Turned(heading, size), foot), Colors.White);
        }
        bool afraid = _fear.Quiet(rope.Masts[0].Foot, _time) < Calm || _fear.Quiet(rope.Masts[1].Foot, _time) < Calm;
        if (_cabinRests > 0) { if (!afraid && !_moment.Wet) _cabinRests -= delta; }
        else
        {
            float left = _cabinBack ? _cabin : 1 - _cabin;
            _cabin = Math.Clamp(_cabin + (_cabinBack ? -1 : 1) * delta * Math.Min(afraid ? 7 : 4.5f, 0.4f + left * rope.Length * 0.4f) / rope.Length, 0, 1);
            if (_cabin is <= 0.001f or >= 0.999f) (_cabinBack, _cabinRests) = (_cabin > 0.5f, 14);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float part = 0.03f + 0.94f * (side < 0 ? _cabin : 1 - _cabin);
            Vector3 at = Hang(rope, part, 1.6f * side), ahead = Hang(rope, part + 0.01f, 1.6f * side) - at;
            float swing = _cabinRests > 0 ? 0.01f : 0.035f;
            _crowd.Put(LifeKind.CableCar, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(ahead.X, ahead.Z)) * new Basis(Vector3.Back, swing * Mathf.Sin(_time * 1.1f + side)), at), _plan.Style.Cloth[side < 0 ? 0 : 1], 0, 0, _moment.Dark > 0.1f && !afraid ? 1 : 0);
            if (_moment.Dark > 0.2f && !afraid) _battle.Night?.Glow(at, 9, Lantern * 0.4f);
        }
    }

    private void Roll(LifePlan.Railway rails, float delta)
    {
        LifeWay way = rails.Way;
        float length = way.Length, first = 5.5f + 4.6f * rails.Wagons.Length;
        // The halts stand beside its ends.
        for (int end = 0; end < 2; end++)
        {
            Vector3 at = way.At(end == 0 ? first * 0.6f : length - first * 0.6f, out float turn);
            at += new Vector3(Mathf.Cos(turn), 0, -Mathf.Sin(turn)) * 2.9f;
            at.Y = _land.HeightAt(at.X, at.Z);
            _crowd.Put(LifeKind.Halt, new Transform3D(Turned(turn + Mathf.Pi), at), Colors.White);
        }
        // _train is where the engine is. It pulls out and pushes back.
        Vector3 place = way.At(_train, out _), next = way.At(_train + (_trainBack ? -90 : 90), out _);
        bool hot = _fear.Quiet(place, _time) < Calm, ahead = _fear.Quiet(next, _time) < Calm;
        if (ahead && !hot && _trainRests <= 0) _trainBack = !_trainBack && _train > first + 4 || _trainBack && _train > length - 4;
        float left = _trainBack ? _train - first : length - 1 - _train, wanted = _trainRests > 0 || hot && left < 1 ? 0 : Math.Min(hot ? 10 : 6.5f, 0.4f + Math.Max(0, left) * 0.22f);
        if (Blocks(place, 0, 0) || _trainPace != 0 && Blocks(way.At(_train + (_trainBack ? -first - 6 : 7), out _), 0, 0)) wanted = 0;
        _trainPace = Mathf.MoveToward(_trainPace, wanted * (_trainBack ? -1 : 1), delta * 1.3f);
        _train = Math.Clamp(_train + _trainPace * delta, first, length - 1);
        _trainRoll = (_trainRoll + _trainPace * delta / LifeModels.WheelOf(LifeKind.Engine)) % Mathf.Tau;
        if (_trainRests > 0) { if (!hot) _trainRests -= delta; }
        else if (left < 0.4f) (_trainBack, _trainRests, _trainPace) = (!_trainBack, 22, 0);
        float lamp = _moment.Dark > 0.1f && !hot ? 1 : 0;
        for (int n = 0; n <= rails.Wagons.Length; n++)
        {
            float at = _train - (n == 0 ? 0 : 0.6f + 4.6f * n);
            Vector3 front = way.At(at + 1.4f, out _), rear = way.At(at - 1.4f, out _), body = (front + rear) / 2 + Vector3.Up * 0.29f;
            if (!_crowd.Sees(body, 8)) continue;
            Vector3 along = (front - rear).Normalized(), side = Vector3.Up.Cross(along).Normalized();
            _crowd.Put(n == 0 ? LifeKind.Engine : rails.Wagons[n - 1], new Transform3D(new Basis(side, along.Cross(side), along), body), n == 0 ? rails.Dye : _plan!.Style.Cloth[n % _plan.Style.Cloth.Length], 0, _trainRoll, lamp);
            if (n > 0) continue;
            if (Math.Abs(_trainPace) > 0.3f || Mathf.Sin(_time) > 0.8f) _effects.Vapour(body + along * 1.4f + Vector3.Up * 2.6f, delta, Math.Abs(_trainPace) > 0.3f ? 1.5f : 0.6f);
            if (lamp > 0) _battle.Night?.Cone(body + along * 2.4f, Mathf.Atan2(along.X, along.Z), 26, 9, new Color(1f, 0.88f, 0.66f) * 0.8f);
        }
    }
}
