using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The floor of the sea and the way under its surface. Only for the eye: docs/under-sea.md.
public partial class Battle
{
    private SeaFloorView? _seaFloor;
    private DiveView? _dive;
    private Shoals? _shoals;
    private readonly List<Vector3> _shipsNow = [];
    private int _standing = -1; // so many buildings stood when somebody last looked what must stay free
    /// <summary>For tests and measurements.</summary>
    internal SeaFloorView? SeaFloor => _seaFloor;
    internal DiveView? Diving => _dive;
    internal bool SeaShown => _terrain.Sea.Visible;
    internal SeaFloor? FloorOfSea => _terrain.Land.Floor.Value?.Result;
    internal Vector3 SunWay => _terrain.LightOfDive().Way;

    /// <summary>The simple way of drawing knows too little of the depth of a picture: there the camera stays above.</summary>
    internal static bool CanDive => DivesForTest || RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility";

    /// <summary>The self-test draws in the simple way, and still has to try where the camera goes. How it looks there does not count.</summary>
    internal static bool DivesForTest;

    private void SetUpUnder()
    {
        if (_terrain.Scenery == null || OS.GetCmdlineUserArgs().Contains("--no-floor")) return;
        AddChild(_seaFloor = new SeaFloorView(_terrain.Land));
        AddChild(_shoals = new Shoals(_terrain.Land));
    }

    private void DrawUnder(float level, float tick, float delta)
    {
        _wet = tick / Tide.TicksPerSecond;
        bool allowed = CanDive && (Photo != null || Filmed || InScene || InDive);
        if (allowed && _dive == null && Camera.GlobalPosition.Y < level + 0.9f) AddChild(_dive = new DiveView(_terrain, Camera.Far));
        bool was = _dive is { Near: true };
        _dive?.Show(Camera, level, allowed, _wet);
        // Spray, smoke and bow waves lie on the other side of the surface. They are drawn a little towards the eye, so they would hang under it.
        bool deep = _dive is { Near: true } && Camera.GlobalPosition.Y < level - 0.7f;
        if (_effects.Visible == deep) foreach (Node3D one in (ReadOnlySpan<Node3D>)[_effects, _sailing, _plumes, _seaLife, WaterMarks]) one.Visible = !deep;
        if (_dive is { Near: true } dive) { Foam(dive, level, delta, fresh: !was); dive.Machines.End(); }
        if (_seaFloor == null) return;
        _seaFloor.Paint.Tell("blast_age", _blast.Might > 0 ? (float)(_wet - _blast.Born) : -1);
        KeepFree();
        bool dives = _dive is { Near: true };
        _seaFloor.Show(Camera, level, dives);
        // Fish only flee from what the player sees: they must not tell of a submarine that nobody has found.
        _shipsNow.Clear();
        if (Camera.GlobalPosition.Y < 130) for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Kind[i] is Mover.Ship or Mover.Hover && Now.Alive[i] && Now.Place[i].DistanceSquaredTo(Camera.GlobalPosition) < 170 * 170) _shipsNow.Add(Now.Place[i]);
        _shoals!.Show(Camera, level, tick / Tide.TicksPerSecond, delta, dives, _shipsNow);
    }

    /// <summary>Nothing grows on vents, salvage and under buildings.</summary>
    private void KeepFree()
    {
        int standing = 0;
        for (int i = 0; i < Now.Count; i++) if (Now.Kind[i] == Mover.Fixed && (Now.Alive[i] || Now.Remembered[i])) standing += 1 + Now.Id[i] * 31;
        if (standing == _standing) return;
        _standing = standing;
        List<Vector3> free = _seaFloor!.Clear;
        free.Clear();
        foreach (Vent vent in Map.Vents) Add(GroundOf(vent.Cell), 11);
        foreach (int field in Map.Salvage) Add(GroundOf(field), Match.SalvageRadius / 1000f + 3);
        for (int i = 0; i < Now.Count; i++) if (Now.Kind[i] == Mover.Fixed && (Now.Alive[i] || Now.Remembered[i])) Add(Now.Place[i], Math.Max(Match.World.Types[Now.Type[i]].Wide, Match.World.Types[Now.Type[i]].Deep) * 1.3f + 1);
        _seaFloor.Freed();
        void Add(Vector3 at, float wide) => free.Add(new Vector3(at.X, at.Z, wide));
    }

    // ---- Foam and air ----

    /// <summary>What went off under water, or ran through it, in the last seconds: the camera may go down after it has happened.</summary>
    private readonly record struct Stirred(double Born, Vector3 From, Vector3 To, float Might);
    private readonly Queue<Stirred> _foaming = [];
    /// <summary>The time of the match in s: foam and fire stand still with it, as everything else does in a photo.</summary>
    private double _wet;
    private Stirred _blast;
    private const double Remembers = 9; // s

    private void Stir(Vector3 from, Vector3 to, float might)
    {
        var now = new Stirred(_wet, from, to, might);
        while (_foaming.Count > 0 && (_foaming.Peek().Born < now.Born - Remembers || _foaming.Peek().Born > now.Born)) _foaming.Dequeue();
        _foaming.Enqueue(now);
        if (might > 0) { _blast = now; _seaFloor?.Paint.Tell("blast", new Vector4(to.X, to.Y, to.Z, might)); } // weed is pressed aside
        if (_dive is { Near: true } dive) Pour(dive.Bubbles, now);
    }

    private void Pour(Bubbles bubbles, Stirred one)
    {
        if (one.Might > 0) bubbles.Burst(one.Born, one.To, one.Might, _terrain.Land.HeightAt(one.To.X, one.To.Z));
        else bubbles.Wake(one.Born, one.From, one.To, (one.From - one.To).Normalized() * 0.8f, 0.42f);
    }

    /// <summary>Something goes off in the water, some metres under the surface, but over the ground.</summary>
    private void GoesOff(Weapon gun, int slot, Vector3 spot)
    {
        bool deep = gun.Flight == Flight.Torpedo || gun.Id == "depth-charges" || slot >= 0 && Now.Depths[slot] == Depth.Under;
        if (_terrain.Land.HeightAt(spot.X, spot.Z) > WaterLevel - 1.2f || !deep && gun.Blast < 2000) return;
        float lies = slot >= 0 && Now.Depths[slot] == Depth.Under ? _sunk[slot] : deep ? 1.6f : 0.8f;
        Stir(spot, spot with { Y = Math.Max(_terrain.Land.HeightAt(spot.X, spot.Z) + 0.6f, WaterLevel - lies) }, Math.Clamp(Effects.Might(gun) * (deep ? 0.9f : 0.55f), 0.4f, 1.6f));
    }

    /// <summary>The wakes of the screws, and what the water still holds when the camera comes down.</summary>
    private void Foam(DiveView dive, float level, float delta, bool fresh)
    {
        double now = _wet;
        Bubbles bubbles = dive.Bubbles;
        if (fresh) foreach (Stirred one in _foaming) if (one.Born <= now && one.Born > now - Remembers) Pour(bubbles, one);
        // Ships that go down breathe out all the way to the ground, and for a while there.
        if (delta > 0)
            foreach (Sunk one in _sunken)
            {
                float age = (Now.Tick - one.Tick) / (float)Tide.TicksPerSecond, x = one.X / 1000f, z = one.Y / 1000f;
                if (age is < 0 or > 26 || new Vector2(x - Camera.GlobalPosition.X, z - Camera.GlobalPosition.Z).LengthSquared() > 90 * 90) continue;
                float half = Match.World.Types[one.Type].Reach / 1000f * 0.6f, ground = _terrain.Land.HeightAt(x, z), at = Math.Max(ground + 0.7f, level - 1 - age * 0.8f);
                for (float left = delta * (age < 12 ? 70 : 70 * (26 - age) / 14); left > 0 && (left >= 1 || Random.Shared.NextSingle() < left); left--)
                    bubbles.Breath(now, new Vector3(x, at, z) + new Vector3(one.FaceX, 0, one.FaceY) / 1000f * half * (Random.Shared.NextSingle() * 2 - 1), 1.1f, 0.11f);
            }
        for (int i = 0; i < Now.Count; i++)
        {
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Ship || Now.Place[i].DistanceSquaredTo(Camera.GlobalPosition) > 120 * 120) continue;
            UnitType type = Match.World.Types[Now.Type[i]];
            float pace = _sailing.PaceOf(i);
            if (type.IsSnare) continue;
            (Vector3 screw, Vector3 ahead, float wide) = ScrewOf(i, type);
            if (Now.Place[i].Y > level - 0.8f) continue; // it lies on the ground
            dive.Machines.Turn(screw, ahead, wide, (float)(now * (1.5 + 9 * pace) % Math.Tau), true);
            if (delta <= 0 && !fresh || pace < 0.15f) continue;
            float speed = type.Speed / 1000f * Tide.TicksPerSecond * pace;
            // Five seconds of its way when the camera has just come down, else what this picture adds.
            for (float back = fresh ? 5 : 0; back >= 0; back -= 0.2f)
            {
                if (!fresh && _random01() > delta * 16 * pace) break;
                Vector3 at = screw - ahead * back * speed;
                bubbles.Wake(now - back, at, at - ahead * 0.5f, -ahead * (1.5f + 2.5f * pace), wide);
            }
        }
        static float _random01() => Random.Shared.NextSingle();
    }

    private readonly Dictionary<string, Vector2> _sterns = []; // of each model: how far behind the middle its hull ends under water, and how high above the keel

    /// <summary>Read from the model itself: a ship is square behind and its screw turns near the keel, a boat that dives ends in a point.</summary>
    private Vector2 SternOf(UnitType type)
    {
        if (_sterns.TryGetValue(type.Model, out Vector2 known)) return known;
        var stern = new Vector2(_sailing.HullOf(type).Stern, 0.5f);
        string file = $"res://assets/units/{type.Model}.glb"; // no text
        if (ResourceLoader.Exists(file) && UnitModels.LoadLevels(file)[2] is ArrayMesh shape)
        {
            Vector3[] all = [.. shape.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array().Where(p => p.Y < 1.9f && Math.Abs(p.X) < 1.2f)];
            if (all.Length > 0)
            {
                float end = all.Min(p => p.Z);
                Vector3[] last = [.. all.Where(p => p.Z < end + 0.8f)];
                stern = new Vector2(end, type.Dives > 0 ? last.Average(p => p.Y) : Math.Max(0.35f, last.Min(p => p.Y) + 0.1f));
            }
        }
        return _sterns[type.Model] = stern;
    }

    /// <summary>Where the screw of a ship turns, and which way it looks.</summary>
    private (Vector3 Place, Vector3 Ahead, float Wide) ScrewOf(int i, UnitType type)
    {
        Vector3 place = PlaceOf(i), ahead = new(Mathf.Sin(Now.Heading[i]), 0, Mathf.Cos(Now.Heading[i]));
        Vector2 stern = SternOf(type);
        float wide = type.Dives > 0 ? 0.75f : Math.Clamp(_sailing.HullOf(type).Wide * 0.22f, 0.35f, 0.8f);
        return (place + Vector3.Up * (stern.Y - (Now.Depths[i] == Depth.None ? 0 : _sunk[i])) + ahead * (stern.X - 0.25f * wide), ahead, wide);
    }
}
