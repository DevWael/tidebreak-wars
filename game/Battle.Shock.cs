using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What large blasts do to trees and to the sea: see Shock.cs and Scenery.Trees.cs.
public partial class Battle
{
    private void DrawShock(float delta)
    {
        DrawNature();
        DrawFelt(delta);
        Shock.Show(delta);
        _terrain.Scenery?.Show(delta, Camera.GlobalPosition, _effects);
    }

    /// <summary>A large shot of a unit lands: it throws down the trees beside it, and the largest bombs push the sea.</summary>
    private void FeelBlast(Weapon gun, Vector3 place, bool wet)
    {
        float reach = gun.Blast / 1000f;
        if (!wet) _terrain.Scenery?.Fell(place, reach * 0.75f, gun.DamageType == DamageType.Fire || reach >= 9, 0.3f);
        if (reach >= 9) Shock.Send(place, 0.004f * reach);
    }
}
