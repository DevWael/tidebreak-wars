using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// Ships that were sunk in this match stay where they went down, and the sea begins to live on them. Only for the eye: docs/under-sea.md.
public partial class Battle
{
    private readonly List<Sunk> _sunken = [];       // in the order in which they went down: a save keeps it
    private List<Sunk>? _toLay;                     // those that lie there already when a loaded match or a moment of a replay begins
    private const int MostSunken = Breakage.Kept;

    /// <summary>For tests.</summary>
    internal IReadOnlyList<Sunk> SunkShips => _sunken;

    /// <summary>These lay there before this battle began: for a match that goes on from a moment of its story. To be told before the first picture.</summary>
    internal void KnowSunken(IEnumerable<Sunk> before) => _sunken.AddRange(before);

    /// <summary>A ship has gone down before the eyes of the player.</summary>
    private void Remember(int unit, UnitType type, Vector3 spot, int seed)
    {
        float heading = _before.Heading[unit];
        _sunken.Add(new Sunk(type.Index, (byte)Now.Team[unit], (byte)Now.Player[unit], (int)(spot.X * 1000), (int)(spot.Z * 1000), (int)(1000 * Mathf.Sin(heading)), (int)(1000 * Mathf.Cos(heading)), seed, unit, Now.Tick, -1));
        if (_sunken.Count > MostSunken) _sunken.RemoveAt(0);
    }

    /// <summary>In a replay each side knows only the wrecks that it saw go down.</summary>
    private void LayAgain()
    {
        _breakage.FreeSunken();
        _sunken.Clear();
        _toLay = null;
    }

    /// <summary>One wreck in each picture, when its model is cut: nothing waits for it.</summary>
    private void LaySunken(float level)
    {
        (_breakage.Level, _breakage.Dived, _breakage.Tick) = (level, _dive is { Near: true }, Now.Tick);
        if (_toLay == null)
        {
            // One that goes down in this very picture breaks before the eyes of the player and is known already.
            if (Replay is { } show) _sunken.InsertRange(0, show.Sunken.Until(Now.Tick).Where(s => (show.Eyes < 0 || (s.Known >> show.Eyes & 1) != 0) && !_sunken.Exists(k => k.Unit == s.Unit && Math.Abs(k.Tick - s.Tick) <= 2)).TakeLast(MostSunken));
            _toLay = [.. _sunken.Where(s => !_breakage.All.Any(b => b.Keeps && b.Sank == s.Tick)).TakeLast(MostSunken)];
        }
        if (_toLay.Count == 0) return;
        Sunk next = _toLay[0];
        UnitType type = Match.World.Types[next.Type];
        if (LookOf(type) is not { Failed: false } look) { _toLay.RemoveAt(0); return; }
        if (look.Cut == null) return;
        _toLay.RemoveAt(0);
        float x = next.X / 1000f, z = next.Y / 1000f, sea = Tides.Level(next.Tick) / 1000f;
        var spot = new Vector3(x, Math.Max(HeightAt(x, z), sea - Map.ShipDraft / 1000f), z);
        Landscape land = _terrain.Land;
        var scene = new Collapse.Scene(Ruin.Ship, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(next.FaceX, next.FaceY)), spot), default, (part, at) => UnitModels.Moved(type, default, part, at), land.HeightAt, sea, spot, next.Seed,
            Quiet: type.Role is Role.GoldTruck or Role.Transport, End: next.Unit % 3);
        if (_breakage.Break(look, scene, Paint.Of(next.Team, next.Player), float.MaxValue, 3, tag: new Remains(type, scene, true) { Banged = true }, old: true, keeps: true) is { } wreck) wreck.Sank = next.Tick;
    }
}
