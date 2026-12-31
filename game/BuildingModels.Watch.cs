using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Guns that look around, and what stands and shines on defences: docs/air-sea-guns.md, Dressing.cs.
public partial class BuildingModels
{
    private readonly Dressing _dress;
    internal int Hands => _dress.Hands;

    /// <summary>Where a gun looks that has nobody to shoot at. A large one goes slowly over the land, one against aircraft sweeps the sky.</summary>
    private float LooksFor(int slot, UnitType type, Model model, bool asleep) =>
        !Dressing.Shows || asleep || type.Guns.Length == 0 || model.Moves != 0 || model.Muzzle == default ? 0 : UnitModels.Watches(slot, _clock, type.Role == Role.AntiAir ? 1.5f : model.Muzzle.Z > 8 ? 0.3f : 0.7f);

    private void Dress(int slot, Model model, in Transform3D where, Color colour, Color pose, float burnt, bool lit)
    {
        if (Dressing.Has(model.File)) _dress.Wear(model.File, slot, where, colour, model.Ring, model.Moves is 0 or 4 ? pose.R : 0, lit ? 1 : 0, burnt > 0.75f ? burnt : 0, lit);
    }
}
