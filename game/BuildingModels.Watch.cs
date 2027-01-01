using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Guns that look around, and what stands and shines on defences: docs/air-sea-guns.md, Dressing.cs.
public partial class BuildingModels
{
    private readonly Dressing _dress;
    internal int Hands => _dress.Hands;

    /// <summary>Where a gun looks that has nobody to shoot at. A large one goes slowly over the land, one against aircraft sweeps the sky.</summary>
    private float LooksFor(int slot, UnitType type, Model model, bool asleep) => model.File == "thunder-gun" && BuildingLife.Shows && !asleep ? UnitModels.Watches(slot, _clock, 0.35f) :
        !Dressing.Shows || asleep || type.Guns.Length == 0 || model.Moves != 0 || model.Muzzle == default ? 0 : UnitModels.Watches(slot, _clock, type.Role == Role.AntiAir ? 1.5f : model.Muzzle.Z > 8 ? 0.3f : 0.7f);

    /// <summary>The searchlight of a gun: beside its barrel, and it looks where the gun looks. Null when it has none. The gun that hides has it on its rim.</summary>
    public (Vector3 At, float Way)? LightOn(int slot, UnitType type)
    {
        if (!Dressing.Shows || !Has(type)) return null;
        Model model = Models[_models[type.Model]];
        float way = _pose[slot].Basis.GetEuler().Y + _turret[slot];
        if (model.Moves == 4) return (_pose[slot] * new Vector3(0, 1.7f, 4.4f), _pose[slot].Basis.GetEuler().Y);
        if (model.Moves != 0 || model.Ring.Y <= 0 || model.Muzzle == default) return null;
        return (_pose[slot] * (model.Ring + new Basis(Vector3.Up, _turret[slot]) * new Vector3(model.Muzzle.X + 0.55f, model.Muzzle.Y + 0.35f, model.Muzzle.Z * 0.3f)), way);
    }

    private void Dress(int slot, UnitType type, Model model, in Transform3D where, Color colour, Color pose, float burnt, bool lit)
    {
        if (lit && burnt < 0.6f && type.Role is Role.Turret or Role.AntiAir or Role.Defence && LightOn(slot, type) is var (lamp, _)) _dress.Shine(lamp, 0.7f);
        if (Dressing.Has(model.File)) _dress.Wear(model.File, slot, where, colour, model.Ring, model.Moves is 0 or 4 ? pose.R : 0, lit ? 1 : 0, burnt > 0.75f ? burnt : 0, lit, since: (float)(_clock - _fired[slot]));
    }
}
