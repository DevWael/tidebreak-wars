namespace TidebreakWars.Rules;

// What the computer does about the night. The hour is known to everybody (DayClock), so it may look ahead. Whether a target
// has light it only knows when it sees it; of a building that it remembers it takes for granted that its lamps burn.
public sealed partial class Builder
{
    private bool MindsNight => _world.Day.Choice != DayChoice.Day && _level != BotLevel.Easy && Skyless?.Invoke(_match, _player) != true;

    private Gloom GloomAt(int tick) => MindsNight ? Gloom.Of(_world.Day.At(tick)) : Gloom.None;

    /// <summary>What the dark leaves of the harm of an aircraft at a target when it gets there, in percent.</summary>
    private int LeftInDark(int i, int enemy, int cell)
    {
        if (!MindsNight || _world.Kind[enemy] == Mover.Air || (View.CanSee(enemy) ? _world.IsLit(enemy) : _world.TypeOf(enemy).IsBuilding)) return 100;
        return GloomAt(ArrivesAt(i, cell)).Aircraft;
    }

    /// <summary>Bombers look for a target with light on it. What is at the own door is fought in the dark too.</summary>
    private bool IsTooDark(int i, int enemy, int cell) => LeftInDark(i, enemy, cell) < TooRough && Far(cell, Base) >= AtDoor;

    /// <summary>At night the raiders go out at low water too: they are seen late.</summary>
    private bool IsNightForRaids => MindsNight && _world.Day.At(_world.Tick) == Daylight.Night;

    /// <summary>
    /// The strength for an attack in the dark. Units of the defender see less, his buildings with lamps do not: so only a quarter of what is
    /// missing of the sight is taken off.
    /// </summary>
    private int InTheDark(int needed, int goal, IReadOnlyCollection<int> units) => MindsNight && units.Count > 0 ? needed * (300 + GloomAt(_world.Tick + TimeFor(Base, goal, units)).Sight) / 400 : needed;

    /// <summary>What a whole match in this light leaves of a blow from the air: about half of what aircraft strike has light on it.</summary>
    private int LeftOverNights(UnitType from) => from.Mover == Mover.Air && MindsNight ? (100 + _world.Day.AircraftOnAverage) / 2 : 100;
}
