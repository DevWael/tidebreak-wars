using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>Somebody in a scene of a film: where he is in every moment of it, known before the camera runs.</summary>
public sealed class Actor
{
    public required int Id { get; init; }
    public required UnitType Type { get; init; }
    public required int Team { get; init; }
    /// <summary>The first moment in which he is there, as a number of a step of the take.</summary>
    public required int Since { get; init; }
    public readonly List<Vector3> Places = [];
    public readonly List<float> Headings = [];
    /// <summary>The tick in which he is lost, or int.MaxValue.</summary>
    public int Falls { get; set; } = int.MaxValue;
    public readonly List<int> Fires = [];
    /// <summary>Of a giant that falls: the way it falls, one long, and the tick in which it hits the ground.</summary>
    public (Vector3 Way, int Down)? Topples { get; set; }
    private Vector3[]? _calm;

    public bool IsBuilding => Type.IsBuilding;
    /// <summary>From the middle to the bow, or half of a building, in m.</summary>
    public float Reach => Type.IsGiant ? 20 : IsBuilding ? Math.Max(Type.Wide, Type.Deep) : Math.Max(2, Type.Reach / 1000f);
    public int Shots(int from, int to) => Fires.Count(t => t >= from && t <= to);

    /// <summary>The way without its jolts: what a camera that drives beside him does.</summary>
    public Vector3 At(double step)
    {
        if (_calm == null)
        {
            _calm = [.. Places];
            const int reach = 5;
            for (int round = 0; round < 2 && !IsBuilding && _calm.Length > 2; round++)
            {
                var next = new Vector3[_calm.Length];
                for (int n = 0; n < next.Length; n++)
                {
                    Vector3 sum = Vector3.Zero;
                    for (int d = -reach; d <= reach; d++)
                    {
                        // Beyond an end the way goes on straight, so that the first and the last picture do not brake.
                        int at = n + d;
                        sum += at < 0 ? 2 * _calm[0] - _calm[Math.Min(-at, next.Length - 1)] : at >= next.Length ? 2 * _calm[^1] - _calm[Math.Max(0, 2 * next.Length - 2 - at)] : _calm[at];
                    }
                    next[n] = sum / (2 * reach + 1);
                }
                _calm = next;
            }
        }
        double own = Math.Clamp(step - Since, 0, _calm.Length - 1);
        int first = (int)own;
        return first + 1 < _calm.Length ? _calm[first].Lerp(_calm[first + 1], (float)(own - first)) : _calm[^1];
    }

    public float HeadingAt(double step) => Headings[Math.Clamp((int)(step - Since), 0, Headings.Count - 1)];
}

/// <summary>A missile, a rocket or a bomb that takes its time.</summary>
public readonly record struct Flying(Weapon Gun, Vector3 From, Vector3 To, int Start, int Land, int Team)
{
    public Vector3 At(double tick) => MissileModels.On(Gun, From, To, (float)Math.Clamp((tick - Start) / Math.Max(1, Land - Start), 0, 1));
}

/// <summary>
/// A scene, played once before it is filmed, beside the drawing. So the camera knows who will shoot, what will fall and when, and it is
/// there in time. The match itself is played again for the picture: this one is thrown away.
/// </summary>
public sealed partial class Take
{
    public const int Step = 4; // ticks
    /// <summary>What is further away than this nobody will see.</summary>
    public const float Around = 330;
    public readonly int From;
    public int Until { get; private set; }
    public readonly Vector3 Middle;
    public readonly List<Actor> Actors = [];
    public readonly List<Flying> Flights = [];
    public readonly List<(int Tick, Vector3 From, Vector3 To)> Fire = [];
    public readonly List<(int Tick, Vector3 Place, int Worth)> Falls = [];
    /// <summary>The height of the sea in the middle of the scene, in m.</summary>
    public float Level { get; private set; }
    public readonly (Vector3 Place, float Half)[] Walls;
    /// <summary>The lumps of gold: they are higher than a car.</summary>
    public readonly (float X, float Z, float Size)[] Gold;
    /// <summary>Giants that lie there already: where from, which way, and how long.</summary>
    public readonly (Vector2 Foot, Vector2 Way, float Long)[] Wrecks;

    /// <param name="play">Plays one tick.</param>
    /// <param name="eyes">Whose sight the film has, or -1 for everything.</param>
    public Take(Match match, Action<Match> play, int until, Vector3 middle, int eyes)
    {
        World world = match.World;
        (From, Middle) = (world.Tick, middle);
        world.KeepEvents = true;
        world.Events.Clear();
        var now = new Snapshot(match);
        now.ShowReplay(eyes);
        Wrecks = [.. world.GiantWrecks.Select(w => (new Vector2(w.X, w.Y) / 1000, new Vector2(w.FallX, w.FallY).Normalized(), GiantPlan.Of(world.Types[w.Type]).Long / 1000f))];
        var known = new Dictionary<int, Actor>();
        for (int step = 0; ; step++)
        {
            Read(step);
            if (world.Tick >= until) break;
            for (int n = 0; n < Step; n++)
            {
                int tick = world.Tick;
                play(match);
                if (world.Tick == tick) break; // the match is over
                foreach (Event happened in world.Events) Note(happened);
                world.Events.Clear();
            }
            if (world.Tick < From + (step + 1) * Step) { Read(step + 1); break; }
        }
        Until = world.Tick;
        Level = world.Map.Clock.Level((From + Until) / 2) / 1000f;
        Walls = [.. world.Walls.Select(w => (Snapshot.OnGround(world.Map, w.Cell), 1.6f)).Where(w => w.Item1.DistanceSquaredTo(middle) < Around * Around)];
        Gold = [.. match.Gold.SelectMany(GoldModels.Lumps)];

        void Read(int step)
        {
            now.Read(match);
            NoteIsle(now, world.Map, step);
            for (int i = 0; i < now.Count; i++)
            {
                if (world.Types[now.Type[i]].IsOfIsle) continue; // see FilmTake.Isle.cs
                if (!now.Alive[i] || (now.Place[i] - middle).LengthSquared() > Around * Around) continue;
                if (!known.TryGetValue(now.Id[i], out Actor? actor))
                {
                    known[now.Id[i]] = actor = new Actor { Id = now.Id[i], Type = world.Types[now.Type[i]], Team = now.Team[i], Since = step };
                    Actors.Add(actor);
                }
                // Who was out of the circle for a while stands still in between.
                while (actor.Places.Count < step - actor.Since) { actor.Places.Add(actor.Places[^1]); actor.Headings.Add(actor.Headings[^1]); }
                actor.Places.Add(now.Place[i]);
                actor.Headings.Add(now.Heading[i]);
            }
            foreach (UsedBoonView used in now.UsedBoons)
                if (used.Kind == BoonKind.Smoke) _smoke[used.Number] = (used.Place, used.Radius * 0.9f, _smoke.TryGetValue(used.Number, out var before) ? before.From : world.Tick - Math.Max(0, used.Works), world.Tick + 100);
            foreach (Shot shot in world.Shots)
            {
                Weapon gun = world.Types.Weapons[shot.Gun];
                if (!MissileModels.Shows(gun.Flight) || shot.Start < world.Tick - Step || !known.ContainsKey(shot.Shooter)) continue;
                float water = world.Map.Clock.Level(world.Tick) / 1000f;
                Flights.Add(new Flying(gun, On(shot.FromX, shot.FromY, water), On(shot.ToX, shot.ToY, water), shot.Start, shot.Land, shot.Team));
            }
        }

        Vector3 On(int x, int y, float water) => new(x / 1000f, Math.Max(Snapshot.GroundAt(world.Map, x, y), water), y / 1000f);

        void Note(Event happened)
        {
            switch (happened.Kind)
            {
                case EventKind.Shot or EventKind.Miss or EventKind.GroundShot when known.TryGetValue(world.IdOf(happened.Unit), out Actor? shooter):
                    shooter.Fires.Add(world.Tick);
                    Vector3 to = happened.Kind != EventKind.GroundShot && happened.Other >= 0 && known.TryGetValue(world.IdOf(happened.Other), out Actor? target) ? target.Places[^1] : On(happened.X, happened.Y, 0);
                    Fire.Add((world.Tick, shooter.Places[^1], to));
                    break;
                case EventKind.GiantFalls when known.TryGetValue(world.IdOf(happened.Unit), out Actor? giant) && world.Giants.Find(g => g.Unit == giant.Id) is { } fell:
                    giant.Topples = (new Vector3(fell.FallX, 0, fell.FallY).Normalized(), world.Tick + World.HitsGround);
                    break;
                case EventKind.Destroyed or EventKind.Drowned when known.TryGetValue(world.IdOf(happened.Unit), out Actor? lost):
                    lost.Falls = world.Tick;
                    Falls.Add((world.Tick, lost.Places[^1], Math.Max(100, lost.Type.Cost)));
                    break;
            }
        }
    }

    private readonly Dictionary<int, (Vector3 Place, float Reach, int From, int Until)> _smoke = [];

    /// <summary>Whether a wall of smoke lies between two places at a tick.</summary>
    public bool IsVeiled(Vector3 eye, Vector3 place, double tick)
    {
        foreach ((Vector3 middle, float reach, int from, int until) in _smoke.Values)
        {
            if (tick < from || tick > until) continue;
            Vector2 a = new(eye.X - middle.X, eye.Z - middle.Z), way = new(place.X - eye.X, place.Z - eye.Z);
            float at = Math.Clamp(-a.Dot(way) / Math.Max(0.01f, way.LengthSquared()), 0, 1);
            if ((a + way * at).Length() < reach && Mathf.Lerp(eye.Y, place.Y, at) < middle.Y + 20) return true;
        }
        return false;
    }

    public double StepOf(double tick) => (tick - From) / Step;
}

/// <summary>
/// How high everything is around a scene: ground, buildings, trees, houses and walls, one number for each two metres. A camera above
/// that number is in nothing, and a line above it has a clear view.
/// </summary>
public sealed class FilmSet
{
    private const float Cell = 2;
    private readonly float[] _top;
    private readonly int _side;
    private readonly Vector2 _corner;
    private readonly Landscape _land;
    public readonly float Level;

    private static readonly Dictionary<string, Vector3> _sizes = [];

    /// <summary>The sizes of the models, which only the main thread may look up. Call it before the first set is built.</summary>
    public static void Measure(Landscape land)
    {
        MeasureLand(land);
        foreach (string file in BuildingModels.Files) Measure(file);
    }

    private static void Measure(string file) { if (!_sizes.ContainsKey(file)) _sizes[file] = UnitModels.LoadLevels(file)[3].GetAabb().Size; }

    /// <summary>Only what stands on this land. Its models are loaded already when a match shows it.</summary>
    public static void MeasureLand(Landscape land)
    {
        foreach (string name in land.Things.Select(t => t.Name).Where(n => !Flora.IsPlant(n)).Distinct())
            if (!_sizes.ContainsKey(name)) _sizes[name] = name == "stone" ? Vector3.One : UnitModels.LoadLevels($"res://assets/scenery/{name}.glb")[3].GetAabb().Size;
    }

    /// <summary>How wide, high and deep something of the land is, in m. Of a tree only its trunk is in the way.</summary>
    public static Vector3 SizeOf(Landscape land, Landscape.Thing thing) =>
        Flora.Of(land.Id, thing) is (string kind, float large) ? new Vector3(1.2f, PlantShapes.Of(kind).High * large, 1.2f) : _sizes.GetValueOrDefault(thing.Name, Vector3.One) * thing.Size;

    /// <summary>The same for a building that is in the match now.</summary>
    public static float Measured(UnitType type) { if (ResourceLoader.Exists($"res://assets/buildings/{type.Model}.glb")) Measure($"res://assets/buildings/{type.Model}.glb"); return HeightOf(type); }

    /// <summary>How high a building is, in m.</summary>
    public static float HeightOf(UnitType type) => _sizes.GetValueOrDefault($"res://assets/buildings/{type.Model}.glb", Vector3.One * 9).Y;

    public FilmSet(Landscape land, Take take)
    {
        (_land, Level, _side) = (land, take.Level, (int)(2 * Take.Around / Cell));
        _corner = new Vector2(take.Middle.X - Take.Around, take.Middle.Z - Take.Around);
        _top = new float[_side * _side];
        for (int row = 0; row < _side; row++)
            for (int column = 0; column < _side; column++) _top[row * _side + column] = land.HeightAt(_corner.X + (column + 0.5f) * Cell, _corner.Y + (row + 0.5f) * Cell);
        foreach (Landscape.Thing thing in land.Things)
        {
            Vector3 size = Flora.Of(land.Id, thing) is (string kind, float large) ? new Vector3(PlantShapes.Of(kind).Wide, PlantShapes.Of(kind).High, 0) * large * 1.16f : // the largest of its kind, and not the usual one
                _sizes.GetValueOrDefault(thing.Name, Vector3.One) * thing.Size;
            if (size.Y > 1.2f) Stand(thing.X, thing.Z, Math.Max(size.X, size.Z) / 2, land.HeightAt(thing.X, thing.Z) - thing.Sink + size.Y);
        }
        foreach (Actor building in take.Actors.Where(a => a.IsBuilding))
            Stand(building.Places[0].X, building.Places[0].Z, building.Reach + 0.5f, building.Places[0].Y + HeightOf(building.Type));
        foreach ((Vector3 place, float half) in take.Walls) Stand(place.X, place.Z, half, place.Y + WallModels.Top + 0.4f);
        foreach ((Vector2 foot, Vector2 way, float length) in take.Wrecks)
            for (float far = -8; far < length + 6; far += 5) Stand(foot.X + way.X * far, foot.Y + way.Y * far, 13, land.HeightAt(foot.X + way.X * far, foot.Y + way.Y * far) + 17);
        foreach ((float x, float z, float size) in take.Gold) Stand(x, z, size, land.HeightAt(x, z) + size * 1.6f);
    }

    private void Stand(float x, float z, float half, float top)
    {
        int left = (int)((x - half - _corner.X) / Cell), right = (int)((x + half - _corner.X) / Cell), first = (int)((z - half - _corner.Y) / Cell), last = (int)((z + half - _corner.Y) / Cell);
        for (int row = Math.Max(0, first); row <= Math.Min(_side - 1, last); row++)
            for (int column = Math.Max(0, left); column <= Math.Min(_side - 1, right); column++) _top[row * _side + column] = Math.Max(_top[row * _side + column], top);
    }

    /// <summary>The top of what stands or lies at a place, or of the sea.</summary>
    /// <param name="under">For a camera in the water: the sea does not count.</param>
    public float TopAt(float x, float z, bool under = false)
    {
        int column = (int)((x - _corner.X) / Cell), row = (int)((z - _corner.Y) / Cell);
        return Math.Max(under ? -99 : Level, column < 0 || row < 0 || column >= _side || row >= _side ? _land.HeightAt(x, z) : Math.Max(_top[row * _side + column], _land.HeightAt(x, z)));
    }

    /// <summary>Whether something stands close before the lens: a trunk there fills the picture, even when one can see past it a moment later.</summary>
    /// <param name="aside">How far to the side of the view, in radians.</param>
    public bool IsClose(Vector3 eye, Vector3 target, float aside)
    {
        Vector3 way = (target - eye).Rotated(Vector3.Up, aside).Normalized();
        for (float at = 1.5f; at < 16; at += 1.4f) if (eye + way * at is var here && here.Y < TopAt(here.X, here.Z)) return true;
        return false;
    }

    /// <summary>Whether nothing stands in front of a place.</summary>
    /// <param name="spare">How near to the place it no longer matters, in m: the thing itself stands there.</param>
    public bool Sees(Vector3 eye, Vector3 place, float spare, bool under = false)
    {
        Vector3 way = place - eye;
        float far = way.Length(), end = far - spare;
        for (float at = 2.5f; at < end; at += 1.6f)
        {
            Vector3 here = eye + way * (at / far);
            if (here.Y < TopAt(here.X, here.Z, under)) return false;
        }
        return true;
    }
}
