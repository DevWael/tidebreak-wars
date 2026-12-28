using Godot;
using TidebreakWars.Rules;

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

    private void SetUpUnder()
    {
        if (_terrain.Scenery == null || OS.GetCmdlineUserArgs().Contains("--no-floor")) return;
        AddChild(_seaFloor = new SeaFloorView(_terrain.Land));
        AddChild(_shoals = new Shoals(_terrain.Land));
    }

    private void DrawUnder(float level, float tick, float delta)
    {
        bool allowed = Photo != null || Filmed || InScene;
        if (allowed && _dive == null && Camera.GlobalPosition.Y < level + 0.9f) AddChild(_dive = new DiveView(_terrain, Camera.Far));
        _dive?.Show(Camera, level, allowed);
        if (_seaFloor == null) return;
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
}
