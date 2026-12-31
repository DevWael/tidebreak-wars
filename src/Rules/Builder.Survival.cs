namespace TidebreakWars.Rules;

// What a computer does for the others in survival of several persons: it takes the part that comes for it, agrees with those who
// are there when it plays for somebody who is away, and brings back a friend who has lost his base.
public sealed partial class Builder
{
    private const int LooksFirst = 12 * Second;     // persons share the work first
    private const int WaitsToSave = 15 * Second;
    private int _plannedFor, _plannedAt;            // the wave it knows of, and since when
    private int _fallen = -1, _fellAt;              // the first friend without a base, and since when

    private void AnswerWave()
    {
        if (!_match.IsShared || _match.Survival is not { } waves) return;
        (bool call, bool stop) = _match.MayAgree(_player);
        if (call) _match.Give(new Command(_player, OrderKind.CallWave, 1, -1, []));
        if (stop) _match.Give(new Command(_player, OrderKind.EndSurvival, 1, -1, []));
        if (waves.Wave != _plannedFor) (_plannedFor, _plannedAt) = (waves.Wave, _world.Tick);
        if (waves.Fights || _world.Tick < _plannedAt + LooksFirst) return;
        for (int g = 0; g < waves.Groups.Count && g < waves.Taken.Length; g++)
            if (waves.Groups[g].Against == _player && waves.Taken[g] == 0) _match.Give(new Command(_player, OrderKind.TakeSide, g, -1, [], Type: waves.Wave));
    }

    /// <summary>A friend has no base any more: the first computer that can sends him a vehicle for a new one.</summary>
    /// <returns>Whether it is at work on that, so that it keeps the vehicle for nothing else.</returns>
    private bool SaveFallen()
    {
        if (!_match.IsShared && !_match.HasFriends) return false;
        int fallen = -1;
        for (int p = 0; p < _match.Players.Length && fallen < 0; p++) if (_match.IsDown(p) && p != _player && _match.CanGive(_player, p)) fallen = p;
        if (fallen != _fallen) (_fallen, _fellAt) = (fallen, _world.Tick);
        if (fallen < 0 || _world.Tick < _fellAt + WaitsToSave) return false;
        if (Count(_hangar) == 0) return false;
        // Somebody before me does it, or has not begun after a while because he is poor.
        bool late = _world.Tick > _fellAt + 3 * WaitsToSave;
        for (int p = 0; p < _player; p++) if (_match.BuilderOf(p) is { } other && (!late && other.Count(other._hangar) > 0 || other.Me.Queue.Any(j => _world.Types[j.Type].Role == Role.BaseVehicle && j.Paid > 0))) return false;
        if (_mine.FirstOrDefault(i => _world.TypeOf(i).Role == Role.BaseVehicle && _match.CanBeGiven(i), -1) is >= 0 and var vehicle)
        {
            _match.Give(new Command(_player, OrderKind.GiveUnits, -1, -1, [_world.IdOf(vehicle)], Type: fallen));
            _settler = -1;
            return true;
        }
        if (!Me.Queue.Any(j => _world.Types[j.Type].Role == Role.BaseVehicle)) OrderVehicle();
        return true;
    }
}
