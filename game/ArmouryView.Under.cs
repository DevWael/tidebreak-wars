using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The range from below: who tries a submarine sees its first attack from under the water. The camera goes down with it, runs with the torpedo and looks up
// at the hull that it breaks. After that one is free down there, and one key leads up again. See docs/under-sea.md.
public sealed partial class ArmouryView
{
    private enum Part { None, Down, Run, Hit, Free }
    private Part _part;
    private double _partSince;
    private Vector3 _hit;
    private bool _fires;
    private bool _wasLow;                                   // the player had low water before the camera went down
    private int _start;
    private readonly HashSet<string> _shown = [];           // whose attack has been seen in this visit
    private (Vector3 At, float Yaw, float Pitch, float Far) _air; // where the camera was before it went down

    /// <summary>The camera is under water, or on its way.</summary>
    public bool Below => _part != Part.None;
    /// <summary>The scene goes on by itself: the camera belongs to nobody now.</summary>
    public bool Directed => _part is Part.Down or Part.Run or Part.Hit;
    /// <summary>There is something to see from below: a ship is tried, or fought against.</summary>
    public bool CanGoBelow => Battle.CanDive && _type is { } type && (type.Mover == Mover.Ship || _foe?.Type.Mover == Mover.Ship);

    /// <summary>For tests: whether the attack of this one counts as seen.</summary>
    internal void Seen(string type, bool seen) { if (seen) _shown.Add(type); else _shown.Remove(type); }

    /// <summary>For everybody who tries a submarine for the first time.</summary>
    private void BeginBelow()
    {
        _part = Part.None;
        Eye.Pace = 1;
        GiveSeaBack();
        if (!CanGoBelow || _type is not { Dives: > 0 } type || !_shown.Add(type.Id)) return;
        GoBelow(true);
    }

    public void SetBelow(bool below)
    {
        if (below && !Below) GoBelow(false);
        else if (!below && Below) GoUp();
    }

    /// <summary>The boat waits until the camera is down and the sea stands high.</summary>
    private bool HoldsFire => _part == Part.Down && (Eye.Clock - _partSince < 3.4 || SeaMoves);

    /// <summary>In the scene the first hit is the last one.</summary>
    private void Weaken() { foreach (Tried one in _tried) if (one.Player == 1 && Stands(one) && one.Type.Mover == Mover.Ship) World.Health[one.Unit] = Math.Min(World.Health[one.Unit], 150); }

    private void Fires(bool free) { foreach (int unit in Own) Give(0, OrderKind.SetStance, (int)(free || _foe != null ? Stance.Aggressive : Stance.HoldFire), -1, unit); }

    private void GoBelow(bool film)
    {
        if (film) Fires(false);
        _air = (WantedAt, WantedYaw, WantedPitch, WantedFar);
        _wasLow = !High;
        SetSea(true); // low water leaves no room for a camera
        (_part, _partSince, _fires) = (film ? Part.Down : Part.Free, Eye.Clock, !film);
        if (!film) LookBelow();
    }

    /// <summary>Whoever takes the camera himself ends the scene, and stays under water.</summary>
    public void TakeOver()
    {
        if (!Directed) return;
        if (!_fires) { Fires(true); _fires = true; }
        (_part, Eye.Pace) = (Part.Free, 1);
        LookBelow();
    }

    private void GoUp()
    {
        (_part, Eye.Pace) = (Part.None, 1);
        (WantedAt, WantedYaw, WantedPitch, WantedFar) = _air;
        GiveSeaBack();
    }

    /// <summary>The player himself wants the sea like this.</summary>
    public void ChooseSea(bool high) { _wasLow = false; SetSea(high); }

    /// <summary>The sea was only high for the camera: whoever is tried next finds it as the player left it.</summary>
    private void GiveSeaBack()
    {
        if (_wasLow) SetSea(false);
        _wasLow = false;
    }

    /// <summary>Everybody who swims there, from a little below and from the side.</summary>
    private void LookBelow()
    {
        int[] all = [.. Everybody.Where(u => World.Kind[u] == Mover.Ship)];
        if (all.Length == 0) return;
        Vector3 middle = all.Aggregate(Vector3.Zero, (sum, u) => sum + Battle.PlaceOf(u)) / all.Length;
        float wide = all.Max(u => Battle.PlaceOf(u).DistanceTo(middle));
        (WantedAt, WantedYaw, WantedPitch, WantedFar) = (middle with { Y = 1.2f }, 0.55f, 0.10f, Math.Clamp(wide * 1.5f + 12, 18, 60));
    }

    /// <summary>One step of the scene. The camera is told where to be, and glides there.</summary>
    private void RunBelow()
    {
        if (_part == Part.None) return;
        if (!CanGoBelow) { _part = Part.None; Eye.Pace = 1; return; }
        if (!Directed) return;
        double since = Eye.Clock - _partSince;
        if (_part == Part.Down && !HoldsFire && !_fires) { Fires(true); Weaken(); _fires = true; }
        int own = Own.FirstOrDefault(-1);
        if (own < 0 || since > 16) { TakeOver(); return; }
        switch (_part)
        {
            case Part.Down:
            {
                // Before the bow and under it, while the sea closes over the camera.
                Vector3 boat = Battle.PlaceOf(own);
                (WantedAt, WantedYaw, WantedPitch, WantedFar) = (boat + new Vector3(3, -1.4f, 0), 0.62f + 0.05f * (float)since, 0.12f, 17);
                if (_fires && Battle.TorpedoOnItsWay is { } left) (_part, _partSince, _start) = (Part.Run, Eye.Clock, left.Start);
                break;
            }
            case Part.Run:
            {
                if (Battle.TorpedoOnItsWay is { } torpedo && torpedo.Start == _start) // the second one of the salvo comes into the picture of the hit
                {
                    // Beside it and a little behind. The nearer it comes, the more of the hull is in the picture.
                    _hit = torpedo.To;
                    float turn = Mathf.Atan2(-torpedo.Way.X, -torpedo.Way.Z), gone = Math.Min(1, (float)since / 1.2f);
                    (WantedAt, WantedYaw, WantedPitch, WantedFar) = (torpedo.Place + torpedo.Way * (2 + 2 * gone), turn + Mathf.Lerp(0.75f, 0.42f, gone), 0.10f, 9.5f);
                    Eye.Pace = 0.6;
                    break;
                }
                (_part, _partSince) = (Part.Hit, Eye.Clock);
                Eye.Pace = 0.45;
                break;
            }
            case Part.Hit:
                (WantedAt, WantedPitch, WantedFar) = (_hit with { Y = Math.Min(_hit.Y, 1.6f) - (float)Math.Min(2.2, since * 0.35), }, 0.13f - 0.03f * (float)since, 21);
                WantedYaw += 0.0015f;
                if (since > 1.6) Eye.Pace = 1;
                if (since > 7) (_part, _partSince) = (Part.Free, Eye.Clock);
                break;
        }
    }

    /// <summary>Under water the camera stays between the floor and the waves, and in the air above both.</summary>
    private void KeepBelow()
    {
        float sea = Battle.WaterLevel;
        float floor = Battle.FloorBelow(Eye.Place with { Y = sea - 1 }) + 0.8f;
        if (!Below || sea - floor < 1.2f) { Eye.Place.Y = Math.Max(Eye.Place.Y, Battle.GroundBelow(Eye.Place) + 1.4f); return; }
        Eye.Place.Y = Math.Max(Eye.Place.Y, floor);
        if (Eye.Clock - _partSince > 1.2 || _part != Part.Down) Eye.Place.Y = Math.Min(Eye.Place.Y, Math.Max(floor, sea - 0.8f));
    }
}
