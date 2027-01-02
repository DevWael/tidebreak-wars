using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Guns that look around, and what stands and shines on defences: docs/air-sea-guns.md, Dressing.cs.
public partial class BuildingModels
{
    private readonly Dressing _dress;
    internal int Hands => _dress.Hands;

    /// <summary>Where a gun looks that has nobody to shoot at. A large one goes slowly over the land, one against aircraft sweeps the sky.</summary>
    private float LooksFor(int slot, UnitType type, Model model, bool asleep) => model.Own.Lives == 11 && !asleep ? UnitModels.Watches(slot, _clock, 0.35f) :
        !Dressing.Shows || asleep || type.Guns.Length == 0 || model.Moves != 0 || model.Muzzle == default ? 0 : UnitModels.Watches(slot, _clock, type.Role == Role.AntiAir ? 1.5f : model.Muzzle.Z > 8 ? 0.3f : 0.7f);

    // Where the searchlight is screwed on, from the ring of the gun, in m. Each lies on the metal of its model: a rule for all let some hang in the air.
    private static readonly Dictionary<string, Vector3> Searchlights = new()
    {
        ["concord-skyguard"] = new(2.05f, 1.21f, 0.58f), ["concord-sentinel"] = new(1.04f, 1.15f, 1.52f), ["ironward-pillbox"] = new(0.55f, 0.92f, 1.33f), ["ironward-flak"] = new(1.19f, 1.34f, 1.36f), // no text
        ["lens-tower"] = new(1.22f, 0.94f, 1.32f), ["harpoon-pier"] = new(0.55f, 2.01f, 1.95f), ["pulse-array"] = new(1.2f, 1, 2.19f), ["vanishing-gun"] = new(0, 1.25f, 4.4f), // no text
        ["iron-watch"] = new(3.1f, 1.45f, 1.68f), ["siege-mortar"] = new(1.81f, 1.68f, 1.2f), ["fire-gate"] = new(1.22f, 0.24f, 2.34f), ["winter-tower"] = new(1.18f, 0.92f, 2.4f), // no text
        ["firework-battery"] = new(1.72f, 0.93f, 0.07f), ["pharos"] = new(1.2f, 1.1f, 1.25f), ["tunnel-gun"] = new(0.53f, 1.17f, 1.86f), ["fort-gun"] = new(0.73f, 1.9f, 1.42f), // no text
    };

    /// <summary>The searchlight of a gun: beside its barrel, and it looks where the gun looks. Null when it has none. The gun that hides has it on its rim.</summary>
    public (Vector3 At, float Way)? LightOn(int slot, UnitType type)
    {
        if (!Dressing.Shows || !Has(type)) return null;
        Model model = Models[_models[type.Model]];
        float way = _pose[slot].Basis.GetEuler().Y + _turret[slot];
        if (model.Moves == 4) return (_pose[slot] * Searchlights[model.File], _pose[slot].Basis.GetEuler().Y);
        if (model.Moves != 0 || model.Ring.Y <= 0 || model.Muzzle == default || !Searchlights.TryGetValue(model.File, out Vector3 screwed)) return null;
        return (_pose[slot] * (model.Ring + new Basis(Vector3.Up, _turret[slot]) * screwed), way);
    }

    /// <summary>Where the beam of a building without a searchlight of its own begins: at the highest of its lamps, the second beam at the next one away from it. Null when nothing shines up there, and then there is no beam.</summary>
    /// <returns>And where it looks, for the great lamp that turns on the Airship Mast.</returns>
    public (Vector3 At, float? Way)? LampFor(int slot, UnitType type, int which)
    {
        if (!Has(type)) return null;
        string model = type.Model;
        if (!_highest.TryGetValue(model, out Vector3[]? lamps))
        {
            BuildingLamps.Lamp[] all = [.. BuildingLamps.Of(model).Where(l => !l.Fire).OrderByDescending(l => l.Place.Y)];
            lamps = all.Length == 0 || all[0].Place.Y < 2.5f ? [] : [all[0].Place, all.Where(l => l.Place.Y > all[0].Place.Y * 0.8f).MaxBy(l => l.Place.DistanceSquaredTo(all[0].Place)).Place];
            _highest[model] = lamps;
        }
        if (lamps.Length == 0) return null;
        if (model != "ironward-mast") return (_pose[slot] * lamps[which % 2], null); // no text
        var turned = new Basis(Vector3.Up, 0.42f * Mathf.Sin(_moves[slot].B)); // as in building_life.gdshaderinc
        return (_pose[slot] * (turned * lamps[0]), _pose[slot].Basis.GetEuler().Y + turned.GetEuler().Y);
    }
    private readonly Dictionary<string, Vector3[]> _highest = [];

    private void Dress(int slot, UnitType type, Model model, in Transform3D where, Color colour, Color pose, float burnt, bool lit)
    {
        if (lit && burnt < 0.6f && type.Role is Role.Turret or Role.AntiAir or Role.Defence && LightOn(slot, type) is var (lamp, _)) _dress.Shine(lamp, 0.7f);
        if (Dressing.Has(model.File)) _dress.Wear(model.File, slot, where, colour, model.Ring, model.Moves is 0 or 4 ? pose.R : 0, lit ? 1 : 0, burnt > 0.75f ? burnt : 0, lit, since: (float)(_clock - _fired[slot]), mans: _gunners[slot].Mans, lift: MannerOf(model) is { } manner ? _gunners[slot].Lift - manner.Built : 0, joint: MannerOf(model) is { } how ? new Vector3(0, how.Y, how.Z) : default);
    }
}
