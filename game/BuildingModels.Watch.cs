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
        if (model.Moves != 0 || model.Ring.Y <= 0 || model.Muzzle == default) return null;
        return (_pose[slot] * (model.Ring + new Basis(Vector3.Up, _turret[slot]) * Searchlights.GetValueOrDefault(model.File, new Vector3(model.Muzzle.X + 0.55f, model.Muzzle.Y + 0.35f, model.Muzzle.Z * 0.3f))), way);
    }

    private void Dress(int slot, UnitType type, Model model, in Transform3D where, Color colour, Color pose, float burnt, bool lit)
    {
        if (lit && burnt < 0.6f && type.Role is Role.Turret or Role.AntiAir or Role.Defence && LightOn(slot, type) is var (lamp, _)) _dress.Shine(lamp, 0.7f);
        if (Dressing.Has(model.File)) _dress.Wear(model.File, slot, where, colour, model.Ring, model.Moves is 0 or 4 ? pose.R : 0, lit ? 1 : 0, burnt > 0.75f ? burnt : 0, lit, since: (float)(_clock - _fired[slot]));
    }
}
