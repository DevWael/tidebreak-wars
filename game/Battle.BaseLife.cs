using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The base works: what each building breathes, and how far a great weapon is loaded, so that one sees it. docs/bases-work.md.
public partial class Battle
{
    /// <summary>Development only: the slot of a building that works for a picture, or -1.</summary>
    internal int WorksForShow { get; set; } = -1;
    /// <summary>For tests: how many puffs and sparks the buildings gave until now.</summary>
    internal int Breaths { get; private set; }
    private int _breathed, _breathTurn; // the last building that was asked, and the picture
    private BuildingLife.Vent[]?[]? _breathing; // by type: what each building breathes
    private const float BreathSeen = 300; // m: from farther away nobody sees it, so it is not worked out

    /// <summary>
    /// How far a great weapon is loaded, from 0 to 1. Everybody reads this countdown beside the clock, of friend and enemy, so the building tells nothing new.
    /// A building that is only remembered stays as it was.
    /// </summary>
    private float LoadOf(int i, UnitType type, bool busy)
    {
        if (!BuildingLife.Shows) return 0;
        if (BuildingLife.Forced >= 0) return BuildingLife.Forced;
        if (Now.Remembered[i]) return _buildings.LoadOf(i);
        if (type.Role == Role.GiantDock) return busy ? 1 : 0;
        if (type.Role is not (Role.Silo or Role.NationalWeapon)) return 0;
        if (Strikes.Open.Contains(i)) return 1;
        foreach (PowerState power in Now.Powers) if (power.Player == Now.Player[i] && power.Types.Contains(Now.Type[i])) return power.Left <= 0 ? 1 : 1 - power.Left / (float)Math.Max(1, power.Needed);
        return 0;
    }

    /// <summary>What is ready drives out of the gate, and the warm air of the hall comes out with it. Only from the player's own works.</summary>
    private void LetOut()
    {
        foreach ((int gone, double until) in _out) if (_clock > until) _out.Remove(gone);
        if (!BuildingLife.Rich) return;
        foreach (Event e in Now.Events)
        {
            if (e.Kind != EventKind.Arrived || e.Other != Player || Now.Kind[e.Unit] == Mover.Fixed) continue;
            for (int i = 0; i < Now.Count; i++)
                if (Now.Alive[i] && Now.Kind[i] == Mover.Fixed && Now.Player[i] == Player && Match.World.Types[Now.Type[i]].Role == Role.Factory && Now.Place[i].DistanceSquaredTo(Now.Place[e.Unit]) < 9) { _out[i] = _clock + GateBreath; break; }
        }
    }

    private const double GateBreath = 2.6; // s
    private readonly Dictionary<int, double> _out = []; // by building: until when its gate breathes

    /// <summary>Steam, foam and sparks of one building in view.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] // the loop over all buildings stays small
    private void BreatheBase(int i, UnitType type, bool busy, float delta)
    {
        // Each building has its turn in every fourth picture. Only what comes on a stroke is looked at in each.
        if (i <= _breathed) _breathTurn++;
        _breathed = i;
        bool turn = (i + _breathTurn) % 4 == 0;
        if (!turn && type.Role != Role.Extractor && _out.Count == 0) return;
        if (_zoom > BreathSeen || Now.Asleep[i] || Now.Unpowered[i] || !BuildingLife.Rich) return;
        BuildingLife.Vent[] vents = (_breathing ??= new BuildingLife.Vent[]?[Match.World.Types.All.Count])[type.Index] ??= BuildingLife.VentsOf(type.Model);
        if (vents.Length == 0 && _out.Count == 0) return;
        float load = type.Role is Role.Silo or Role.NationalWeapon ? _buildings.LoadOf(i) : busy ? 1 : 0;
        (float clock, float before) = _buildings.ClockOf(i);
        Transform3D where = _buildings.LastOf(i).Where;
        foreach (BuildingLife.Vent vent in vents)
        {
            float much = Mathf.Lerp(vent.Calm, vent.Busy, load);
            if (vent.Stroke > 0) { float at = vent.Stroke * Mathf.Tau; if (!(before < at && clock >= at)) continue; }
            else if (turn) much *= delta * 4; else continue;
            float grown = vent.Kind == BuildingLife.Breath.Ash ? 0.45f + 0.75f * load : 1; // the cloud over the mouth is the larger, the more it is loaded
            for (; much > 0 && (much >= 1 || Random.Shared.NextSingle() < much); much--, Breaths++) _effects.Breathes(vent.Kind, where * vent.At, where.Basis * vent.Way * grown, vent.Size * grown, vent.Wide);
        }
        if (_out.TryGetValue(i, out double until) && !type.OnWater)
        {
            if (_clock > until) _out.Remove(i);
            else if (Random.Shared.NextSingle() < delta * 16) _effects.Breathes(BuildingLife.Breath.Steam, where * (BuildingLife.GateOf(type) + new Vector3((Random.Shared.NextSingle() - 0.5f) * 4.5f, 0.5f, -0.6f)), where.Basis * new Vector3(0, 0.5f, 2.2f), 1.0f, 0.4f);
        }
        // The dragon breathes out through its nose, when its mouth closes.
        if (turn && type.Model == "dragon-battery" && Mathf.Sin(clock * 2) < 0.2f)
            for (int side = -1; side <= 1; side += 2)
                if (Random.Shared.NextSingle() < delta * 4 * (2.5f + 7 * load)) { (Vector3 at, Vector3 way) = BuildingLife.NoseOf(clock, load, side); _effects.Breathes(load > 0.6f && Random.Shared.NextSingle() < load - 0.5f ? BuildingLife.Breath.Ember : BuildingLife.Breath.Steam, where * at, where.Basis * way, load > 0.6f ? 0.45f : 0.4f, 0.1f); }
    }
}
