using TidebreakWars.Rules;

namespace TidebreakWars.Record;

/// <summary>
/// Watches a match for one player and counts what the end no longer shows. It only reads, so a match goes the same way with
/// and without it. It has to see every tick from the first one: whoever saves a match in the middle has to save its witness too.
/// </summary>
public sealed class Witness(int me)
{
    private PlayedDeeds _deeds = new();
    private int _tick;                  // the last one it has seen
    private bool _missed;               // it was not there all the time, so it knows nothing for certain
    private int[] _owner = [];          // of each vent, a tick ago
    private readonly HashSet<int> _held = []; // vents that the own team has had since this Flood began
    private bool _flood;
    private int _raid;                  // enemy buildings destroyed in this Flood

    /// <summary>What it has seen, or null when it missed a part of the match.</summary>
    public PlayedDeeds? Deeds => _missed || _tick == 0 ? null : _deeds;

    /// <summary>To be called after every tick, while the rules rest and before the events of that tick are cleared.</summary>
    public void Note(Match match)
    {
        World world = match.World;
        if (world.Tick == _tick || _missed) return;
        if (world.Tick != _tick + 1 || !world.KeepEvents) { _missed = true; return; }
        _tick = world.Tick;
        byte team = match.Setup.Players[me].Side;
        TidePhase phase = world.Map.Clock.Phase(_tick);
        NoteVents(match, team, phase);
        NoteEvents(match, team, phase);
        if (!match.HasBases)
        {
            int most = 0;
            for (int t = 0; t < match.Points.Length; t++) if (t != team) most = Math.Max(most, match.Score(t));
            _deeds = _deeds with { Behind = Math.Max(_deeds.Behind, most - match.Score(team)) };
        }
        else if (phase == TidePhase.Flood && _tick % Tide.TicksPerSecond == 0) NoteBuildings(world);
    }

    private void NoteVents(Match match, int team, TidePhase phase)
    {
        if (_owner.Length != match.Owner.Length) { _owner = new int[match.Owner.Length]; Array.Fill(_owner, -1); }
        int taken = 0;
        for (int v = 0; v < _owner.Length; v++)
        {
            if (match.Owner[v] == team && _owner[v] != team) taken++;
            _owner[v] = match.Owner[v];
        }
        if (taken > 0 && phase == TidePhase.Ebb) _deeds = _deeds with { EbbVents = _deeds.EbbVents + taken };
        if (taken > 0 && phase == TidePhase.Flood) _deeds = _deeds with { FloodVents = _deeds.FloodVents + taken };

        bool flood = phase == TidePhase.Flood;
        if (flood && !_flood)
        {
            (_flood, _raid) = (true, 0);
            _held.Clear();
            for (int v = 0; v < _owner.Length; v++) if (_owner[v] == team) _held.Add(v);
        }
        else if (flood) _held.RemoveWhere(v => _owner[v] != team);
        else if (_flood)
        {
            _flood = false;
            _deeds = _deeds with { HeldFlood = Math.Max(_deeds.HeldFlood, _held.Count) };
        }
    }

    private void NoteEvents(Match match, int team, TidePhase phase)
    {
        World world = match.World;
        bool two = match.Setup.Players.All(p => p.Side < 2); // then every loss of the enemy counts, whatever it was. With more teams only what the own one did
        bool Ours(in Event e) => two || e.Other >= 0 && match.Setup.Players[e.Other].Side == team;
        foreach (Event happened in world.Events)
            switch (happened.Kind)
            {
                // The place of a lost unit is not used again for ten seconds, so it still says what it was.
                case EventKind.Destroyed or EventKind.Captured when world.Kind[happened.Unit] == Mover.Fixed:
                    if (world.TypeOf(happened.Unit).IsOfPlace) break; // the gun of a fort comes back
                    bool taken = happened.Kind == EventKind.Captured;
                    if (world.Player[happened.Unit] == me) _deeds = _deeds with { BuildingsLost = _deeds.BuildingsLost + 1 };
                    else if (world.Team[happened.Unit] == team) break;
                    else if (taken && happened.Other == me) _deeds = _deeds with { Captured = _deeds.Captured + 1 };
                    else if (!taken && phase == TidePhase.Flood && Ours(happened)) _deeds = _deeds with { FloodRaid = Math.Max(_deeds.FloodRaid, ++_raid) };
                    break;
                case EventKind.Destroyed when Ours(happened) && world.Team[happened.Unit] != team && world.TypeOf(happened.Unit) is { OneWay: false, Life: 0 }:
                    if (phase == TidePhase.Ebb) _deeds = _deeds with { EbbKills = _deeds.EbbKills + 1 };
                    if (phase == TidePhase.Flood) _deeds = _deeds with { FloodKills = _deeds.FloodKills + 1 };
                    break;
                case EventKind.Salvaged when happened.Unit == me: _deeds = _deeds with { Wrecks = _deeds.Wrecks + 1 }; break;
                case EventKind.Promoted when world.Player[happened.Unit] == me && happened.Other > _deeds.TopRank: _deeds = _deeds with { TopRank = happened.Other }; break;
            }
    }

    private void NoteBuildings(World world)
    {
        int wet = 0;
        for (int i = 0; i < world.Count; i++)
            if (world.Alive[i] && world.Player[i] == me && world.Kind[i] == Mover.Fixed && !world.IsStopped(i) && !world.NoPower[i] && world.Map.IsClosed(Mover.Land, world.CellOf(i), world.Tick)) wet++;
        if (wet > _deeds.AtSea) _deeds = _deeds with { AtSea = wet };
    }
}
