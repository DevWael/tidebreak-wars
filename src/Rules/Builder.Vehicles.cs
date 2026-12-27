namespace TidebreakWars.Rules;

// Vehicles with a trick, as the computer sees them. All of it asks for traits, so a new row in units.csv needs no line here.
public sealed partial class Builder
{
    /// <summary>What a mirror takes from a duel, and what it adds to it for the other side: a part of the light goes back to where it came from.</summary>
    private void Mirrored(UnitType unit, UnitType enemy, ref long gain, ref long loss)
    {
        if ((unit.Mirrors | enemy.Mirrors) == 0) return;
        if (unit.Mirrors > 0 && _world.Types.GunFor(enemy.Index, unit.Index) is { IsLight: true } theirs) (gain, loss) = (gain + Returned(enemy, theirs, unit), loss * (100 - unit.Mirrors) / 100);
        if (enemy.Mirrors > 0 && _world.Types.GunFor(unit.Index, enemy.Index) is { IsLight: true } ours) (loss, gain) = (loss + Returned(unit, ours, enemy), gain * (100 - enemy.Mirrors) / 100);

        // The price of what somebody loses by his own light in a minute, for each brine-fire that the mirror costs, in 1/1000.
        long Returned(UnitType who, Weapon gun, UnitType mirror) =>
            _world.Types.Harm(gun, who.Index) * (long)gun.Volley * mirror.Mirrors / 100 * 60 * Second / gun.Reload * who.Cost / who.Health * 10 / mirror.Cost;
    }

    /// <summary>A magnet holds one of its units: whoever is near goes for the magnet, for then it is free.</summary>
    private void FreeHeld()
    {
        if (_level == BotLevel.Easy) return;
        foreach (Hold hold in _world.Holdings)
            if (_world.SlotOf(hold.Unit) is >= 0 and var held && _world.Player[held] == _player && _world.SlotOf(hold.By) is >= 0 and var by && View.CanSee(by)) Catch(by, 80_000, 4, attackers: true);
    }
}
