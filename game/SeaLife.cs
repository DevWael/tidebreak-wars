using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What lives and moves at the edge of the sea, for the eye only: spray where the swell hits a steep shore, rings and small waves around
/// everybody who wades, and gulls that rest on the beach and fly up when guns fire near. The rules know nothing of it.
/// </summary>
public sealed partial class SeaLife : Node3D
{
    private const int Tile = 256;   // m: the spray is drawn in squares, and only those in view
    private const int FlockSize = 7;
    private static readonly float[] Share = [0.35f, 0.7f, 1]; // of the spray, for each step of the setting Effects

    private readonly Terrain _terrain;
    /// <summary>Seconds since the sea was full and broke on every shore. Below 0: not now.</summary>
    internal float Breaks { get; set; } = -1;
    private readonly ShaderMaterial _surf = new() { Shader = GD.Load<Shader>("res://surf.gdshader"), RenderPriority = 2 };
    private readonly List<MultiMeshInstance3D> _tiles = [];
    private bool _made;
    private readonly Throng _wades;
    private readonly MultiMesh _gulls;
    private readonly Throng.Row[] _birds; // all of them go to the graphics card in one piece
    private int _told;
    private readonly List<Flock> _flocks = [];
    private double _clock, _flown;

    /// <summary>Some gulls that stay together.</summary>
    private sealed class Flock
    {
        public Vector3 Home, Middle;  // where they rest, and around what they fly
        public Vector3? Flees;        // where they go as long as guns fire below them
        public double Up = double.NegativeInfinity, Down = double.NegativeInfinity; // when they flew up, and when they come back
        public float Wild, Rise;      // Rise: 0 on the ground, 1 in the air
        public required Bird[] Birds;
    }

    private readonly record struct Bird(Vector3 Place, float Turn, float Radius, float High, float Speed, float Phase, float Late);

    /// <summary>For the self-test: how many wade, and how many gulls are drawn and in the air.</summary>
    internal int Wading => _wades.Count;
    internal int Gulls => _gulls.VisibleInstanceCount;
    internal int Aloft { get; private set; }
    internal int SprayPlaces { get; private set; }
    internal Vector3[] Homes => [.. _flocks.Select(f => f.Home)];

    public SeaLife(Terrain terrain)
    {
        _terrain = terrain;
        Landscape land = terrain.Land;
        var foam = GD.Load<Texture2D>("res://assets/terrain/foam.webp");
        var wade = new ShaderMaterial { Shader = GD.Load<Shader>("res://wade.gdshader"), RenderPriority = 1 };
        wade.Tell("foam_map", foam);
        _surf.Tell("sea_foam", GD.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
        terrain.Teach(_surf);
        _wades = new Throng(Throng.Empty(new PlaneMesh { Size = Vector2.One }));
        Aabb all = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(740, 180, 676));
        AddChild(new MultiMeshInstance3D { Multimesh = _wades.Draw, MaterialOverride = wade, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = all });
        Settle(land);
        _gulls = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = GullShape(), InstanceCount = Math.Max(1, _flocks.Count * FlockSize), VisibleInstanceCount = 0 };
        _birds = new Throng.Row[_gulls.InstanceCount];
        AddChild(new MultiMeshInstance3D { Multimesh = _gulls, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://gull.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, CustomAabb = all });
    }

    // ---- Spray ----

    private Queue<IGrouping<(int X, int Z), SeaField.Shore>>? _toPlace;

    /// <summary>The sea is known: a few squares of the coast get their spray with each picture.</summary>
    private void PlaceSpray(SeaField swell)
    {
        _toPlace ??= new(swell.Steep.GroupBy(s => ((int)MathF.Floor(s.X / Tile), (int)MathF.Floor(s.Z / Tile))));
        for (int n = 0; n < (Graphics.Adapts ? 3 : int.MaxValue) && _toPlace.TryDequeue(out var square); n++)
        {
            SeaField.Shore[] shores = [.. square];
            var spray = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new QuadMesh { Size = new Vector2(2, 2) }, InstanceCount = shores.Length };
            spray.Buffer = [.. shores.SelectMany(s => (float[])[1, 0, 0, s.X, 0, 1, 0, s.Height, 0, 0, 1, s.Z, s.Hit, s.Luck, s.Away.X * 0.5f + 0.5f, s.Away.Y * 0.5f + 0.5f])];
            var corner = new Vector3(square.Key.X * Tile - 4, -3, square.Key.Z * Tile - 4);
            var tile = new MultiMeshInstance3D { Multimesh = spray, MaterialOverride = _surf, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(corner, new Vector3(Tile + 8, 18, Tile + 8)) };
            AddChild(tile);
            _tiles.Add(tile);
            SprayPlaces += shores.Length;
        }
        _made = _toPlace.Count == 0;
    }

    // ---- Who wades ----

    public void Begin(float delta)
    {
        _wades.Begin();
        _clock += delta;
    }

    /// <summary>Somebody stands or drives in shallow water.</summary>
    /// <param name="deep">How deep, in m.</param>
    /// <param name="pace">0 to 1.</param>
    public void Wade(Vector3 place, float heading, float level, float deep, float wide, float half, float pace, float luck)
    {
        float across = 2 * (wide + 3.2f + wide * 0.6f + 2.5f * pace), along = 2 * (half + 3.2f + wide * 0.6f + 4 * pace);
        Vector3 way = new(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        Transform3D where = new(new Basis(Vector3.Up, heading) * Basis.FromScale(new Vector3(across, 1, along)), new Vector3(place.X, level + 0.10f, place.Z) - way * (0.35f * pace * (along / 2 - half)));
        _wades.Put(where, new Color(Math.Clamp(deep / 0.9f, 0, 1), 0, 0), new Color(pace, wide, half, luck));
    }

    // ---- Gulls ----

    // They rest where the beach is flat and near the water. The same places in every match on a map.
    private void Settle(Landscape land)
    {
        var dice = new Random(land.MapWide * 31 + land.MapHigh);
        int wanted = Math.Clamp(land.MapWide * land.MapHigh / 26_000, 8, 60);
        for (int tries = 0; tries < wanted * 60 && _flocks.Count < wanted; tries++)
        {
            float x = 12 + dice.NextSingle() * (land.MapWide - 24), z = 12 + dice.NextSingle() * (land.MapHigh - 24), high = land.HeightAt(x, z);
            if (high is < 0.3f or > 4.2f || land.NormalAt(x, z).Y < 0.97f) continue;
            bool sea = false;
            for (int n = 0; n < 8 && !sea; n++) sea = land.HeightAt(x + 22 * MathF.Cos(n * 0.785f), z + 22 * MathF.Sin(n * 0.785f)) < -0.2f;
            if (!sea || _flocks.Any(f => f.Home.DistanceSquaredTo(new Vector3(x, high, z)) < 60 * 60)) continue;
            var birds = new Bird[FlockSize];
            for (int n = 0; n < FlockSize; n++)
            {
                float angle = dice.NextSingle() * Mathf.Tau, far = 1.5f + dice.NextSingle() * 6;
                birds[n] = new Bird(new Vector3(MathF.Cos(angle) * far, 0, MathF.Sin(angle) * far), dice.NextSingle() * Mathf.Tau, 8 + dice.NextSingle() * 13, 9 + dice.NextSingle() * 11, (dice.NextSingle() < 0.8f ? 1 : -1) * (6.5f + 3 * dice.NextSingle()), dice.NextSingle() * Mathf.Tau, dice.NextSingle() * 1.1f);
            }
            _flocks.Add(new Flock { Home = new Vector3(x, high, z), Birds = birds });
            if (Telling.Began("--times")) GD.Print($"gulls rest at {x:F0}, {z:F0}");
        }
    }

    /// <summary>The end of a match: the nearest gulls come and circle over a place.</summary>
    public void Gather(Vector3 place, int flocks)
    {
        foreach (Flock flock in _flocks.OrderBy(f => f.Home.DistanceSquaredTo(place)).Take(flocks))
        {
            if (flock.Home.DistanceTo(place) > 320) break;
            if (flock.Rise <= 0) (flock.Up, flock.Wild) = (_clock, 0.4f);
            flock.Middle = place + new Vector3(flock.Birds[0].Place.X, 0, flock.Birds[0].Place.Z) * 5;
            flock.Down = _clock + 600;
        }
    }

    private const float FarFromGuns = 130; // m

    /// <summary>A gun fired, or something blew up: gulls near it fly up, and stay in the air for a while.</summary>
    public void Scare(Vector3 place, float reach = 75)
    {
        foreach (Flock flock in _flocks)
        {
            float far = new Vector2(flock.Home.X - place.X, flock.Home.Z - place.Z).Length();
            if (far > reach) continue;
            if (flock.Rise <= 0 && _clock > flock.Down)
            {
                Vector3 away = (flock.Home - place) with { Y = 0 };
                flock.Middle = flock.Home + (away.Length() > 1 ? away.Normalized() : Vector3.Right) * 14;
                (flock.Up, flock.Wild) = (_clock + far / 300, 1);
            }
            // White birds over a fight look like missiles: who hears more shots flies out of it.
            else if (flock.Rise > 0.5f && _clock - flock.Up > 3)
            {
                Vector3 off = (flock.Middle - place) with { Y = 0 };
                if (off.Length() < FarFromGuns) flock.Flees = place + (off.Length() > 1 ? off.Normalized() : Vector3.Right) * FarFromGuns;
            }
            flock.Down = _clock + 24 + flock.Birds[0].Phase * 3;
        }
    }

    private void Fly(Vector3 focus, float zoom, float level, bool calm)
    {
        int shown = Aloft = 0;
        float seen = zoom * 1.7f + 50, size = 1.45f * Math.Clamp(zoom / 110, 0.8f, 2); // from far above a gull of the right size is a speck
        for (int f = 0; f < _flocks.Count; f++)
        {
            Flock flock = _flocks[f];
            bool flies = _clock >= flock.Up && _clock < flock.Down;
            flock.Rise = Mathf.MoveToward(flock.Rise, flies ? 1 : 0, (float)(_clock - _flown) / (flies ? 4 : 9));
            if (flock.Flees is { } far)
            {
                flock.Middle = flock.Middle.MoveToward(flies ? far : flock.Home, (float)(_clock - _flown) * 14);
                if (!flies && flock.Rise <= 0) flock.Flees = null;
            }
            if (new Vector2(flock.Home.X - focus.X, flock.Home.Z - focus.Z).LengthSquared() > seen * seen) continue;
            // Now and then they take a turn over the water, just so.
            double own = (_clock + f * 23.7) % 95;
            if (calm && own < 0.1 && flock.Rise <= 0 && _clock > flock.Down + 12) (flock.Up, flock.Down, flock.Middle, flock.Wild) = (_clock, _clock + 26, flock.Home, 0.4f);
            foreach (Bird bird in flock.Birds)
            {
                float since = flock.Rise > 0 ? (float)(_clock - flock.Up) : 0, up = Mathf.SmoothStep(bird.Late * 0.25f, bird.Late * 0.25f + 0.7f, flock.Rise);
                float x = flock.Home.X + bird.Place.X, z = flock.Home.Z + bird.Place.Z;
                Vector3 rest = new(x, Math.Max(_terrain.Land.HeightAt(x, z), level - 0.05f) + 0.10f * size, z);
                Vector3 at = rest, ahead = new(Mathf.Sin(bird.Turn), 0, Mathf.Cos(bird.Turn));
                float lean = 0;
                if (up > 0)
                {
                    float angle = bird.Phase + since * bird.Speed / bird.Radius;
                    (float sin, float cos) = MathF.SinCos(angle);
                    var round = new Vector3(flock.Middle.X + cos * bird.Radius, Math.Max(level, 3) + bird.High + 1.2f * MathF.Sin(since * 0.7f + bird.Phase), flock.Middle.Z + sin * bird.Radius * 0.8f);
                    at = rest.Lerp(round, up);
                    ahead = ahead.Lerp(new Vector3(-sin, 0, cos) * Math.Sign(bird.Speed), Math.Min(1, up * 3)).Normalized();
                    lean = 0.42f * up * Math.Sign(bird.Speed);
                    Aloft++;
                }
                Basis turn = Basis.LookingAt(-ahead, Vector3.Up) * new Basis(Vector3.Back, -lean);
                // They beat hard while they climb, and glide in between when they are up.
                float glide = up >= 1 ? Mathf.SmoothStep(-0.2f, 0.5f, MathF.Sin(since * 0.9f + bird.Phase * 3)) : 0, hard = up > 0 ? Mathf.Lerp(1, 0.12f, glide) : 0;
                _birds[shown++].Be(new Transform3D(turn.Scaled(Vector3.One * size), at), new Color(hard, ((float)_clock * 14 + bird.Phase * 7) % Mathf.Tau, 1 - Math.Min(1, up * 6), 0));
            }
        }
        _flown = _clock;
        if (shown > 0) RenderingServer.MultimeshSetBuffer(_gulls.GetRid(), System.Runtime.InteropServices.MemoryMarshal.Cast<Throng.Row, float>(_birds.AsSpan()));
        if (shown != _told) _gulls.VisibleInstanceCount = _told = shown;
    }

    /// <summary>A body, a tail, a beak and two wings with a joint, flying towards +Z, 2.4 m from tip to tip.</summary>
    internal static ArrayMesh GullShape()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Color white = new(0.86f, 0.87f, 0.86f), grey = new(0.52f, 0.57f, 0.62f), black = new(0.05f, 0.05f, 0.06f), beak = new(0.85f, 0.48f, 0.08f);
        void Corner(Vector3 at, Color colour, float wing) { tool.SetColor(colour.SrgbToLinear()); tool.SetUV2(new Vector2(wing, 0)); tool.AddVertex(at); }
        void Side(Vector3 a, Vector3 b, Vector3 c, Color colour) { Corner(a, colour, 0); Corner(b, colour, 0); Corner(c, colour, 0); }
        Vector3 head = new(0, 0.10f, 0.50f), tail = new(0, 0.05f, -0.62f), top = new(0, 0.17f, 0.06f), keel = new(0, -0.10f, 0.08f), left = new(-0.13f, 0.03f, 0.08f), right = new(0.13f, 0.03f, 0.08f);
        foreach ((Vector3 a, Vector3 b) in (ReadOnlySpan<(Vector3, Vector3)>)[(top, left), (left, keel), (keel, right), (right, top)]) { Side(head, a, b, white); Side(tail, b, a, white); }
        Side(new(-0.04f, 0.10f, 0.48f), new(0.04f, 0.10f, 0.48f), new(0, 0.06f, 0.64f), beak);
        Side(tail + new Vector3(0, 0, 0.12f), tail + new Vector3(-0.14f, 0, -0.12f), tail + new Vector3(0.14f, 0, -0.12f), white);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 a = new(s * 0.08f, 0.08f, 0.24f), b = new(s * 0.08f, 0.08f, -0.14f), c = new(s * 0.62f, 0.08f, 0.32f), d = new(s * 0.62f, 0.08f, -0.06f), e = new(s * 1.20f, 0.08f, 0.02f), g = new(s * 1.02f, 0.08f, -0.10f);
            Corner(a, grey, 0); Corner(c, grey, 1); Corner(b, grey, 0);
            Corner(c, grey, 1); Corner(d, white, 1); Corner(b, grey, 0);
            Corner(c, grey, 1); Corner(e, black, 2); Corner(d, white, 1);
            Corner(e, black, 2); Corner(g, black, 2); Corner(d, white, 1);
        }
        tool.GenerateNormals();
        return tool.Commit();
    }

    /// <summary>Call it when all who wade are known.</summary>
    /// <param name="calm">No storm, and it is not night.</param>
    public void End(Vector3 focus, float zoom, float level, bool calm)
    {
        _wades.End();
        if (!_made && _terrain.Swell is { } swell) PlaceSpray(swell);
        if (_tiles.Count > 0)
        {
            _terrain.TeachSwell(_surf, level);
            _surf.Tell("rush", _terrain.Rush);
            _surf.Tell("breaks", Breaks);
            float part = Share[Video.Get(Setting.Effects)];
            foreach (MultiMeshInstance3D tile in _tiles) tile.Multimesh.VisibleInstanceCount = (int)(tile.Multimesh.InstanceCount * part);
        }
        Fly(focus, zoom, level, calm);
    }
}
