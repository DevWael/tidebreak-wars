namespace TidebreakWars.Rules;

// What the computer does about the weather. It knows what every player knows: what lasts now and, a minute before, what comes
// (World.Sky.Known, never a later spell). Nothing here asks which weather it is: Toll says how much is left of sight, speed, aircraft
// and lasers, so a new kind needs no line here. In a match without weather all of it is skipped.
public sealed partial class Builder
{
    /// <summary>In a test of one computer against another: who does not look at the sky.</summary>
    internal static Func<Match, byte, bool>? Skyless;

    private const int TooRough = 80;                // percent of the damage of aircraft: with less they stay at home
    private const int OverTarget = 20 * Second;     // so long a raid needs at its target. It is not begun when a storm comes before that
    private const int LastRun = 100_000;            // mm: who is this near drops what he has before he turns round
    private const long AtDoor = 110_000L * 110_000; // what is this near to the base is fought in any weather
    private int _airLeft, _lasersLeft;              // what this map leaves of both on average, in percent, or 0 as long as nobody has asked

    private bool Watches => _world.Sky.Choice != WeatherChoice.None && Skyless?.Invoke(_match, _player) != true;

    /// <summary>What the weather leaves at a tick, as far as everybody knows now.</summary>
    private Toll TollAt(int tick) => _world.Sky.Known(_world.Tick) is { Kind: not WeatherKind.Clear } spell && spell.From <= tick && tick < spell.Until ? Toll.Of(spell.Kind) : Toll.None;

    // ---- Aircraft ----

    private int ArrivesAt(int i, int cell) => _world.Tick + Numbers.Sqrt(Far(_world.CellOf(i), cell)) / Math.Max(1, _world.SpeedOf(i));

    /// <summary>Whether an aircraft would do too little at a place when it gets there. Whoever is still at home also asks for the time that he needs there. What is at its own door is fought in any case.</summary>
    private bool IsTooRough(int i, int cell, bool away = false)
    {
        if (_world.Kind[i] != Mover.Air || Far(cell, Base) < AtDoor) return false;
        // In a wall of sand they see and hit next to nothing.
        if (_match.Wild.Known(_world.Tick) is { Kind: WildKind.Sand } wall && ArrivesAt(i, cell) is var arrives && arrives >= wall.From && wall.InSand(Map.CentreX(cell), Map.CentreY(cell), arrives) is > 0 and < Upheaval.SandDeep) return true;
        if (!Watches) return false;
        int there = ArrivesAt(i, cell);
        return TollAt(there).Aircraft < TooRough || !away && TollAt(there + OverTarget).Aircraft < TooRough;
    }

    /// <summary>What is left of the harm of aircraft at a place when they get there, in percent.</summary>
    private int LeftInAir(int i, int cell) => Watches ? TollAt(ArrivesAt(i, cell)).Aircraft : 100;

    /// <summary>Bombers that are on their way come home when a storm is faster than they are, and those on the ground do not start again. When it clears they look for a target anew.</summary>
    private void CallBack()
    {
        if (!Watches) return;
        foreach (int i in _mine)
        {
            if (_world.Order[i] != OrderKind.Attack || !Strikes(_world.TypeOf(i)) || _world.TargetOf(i) is not (>= 0 and var prey)) continue;
            // It goes to where its side saw it last, and so does this.
            int at = View.CanSee(prey) ? _world.CellOf(prey) : Map.CellAt(View.LastSeen(prey).X, View.LastSeen(prey).Y);
            bool landed = _world.Air[i] == AirState.Landed;
            if (!IsTooRough(i, at, away: !landed) || !landed && Far(_world.CellOf(i), at) < (long)LastRun * LastRun) continue;
            Give(landed ? OrderKind.None : OrderKind.Retreat, -1, [i]);
        }
    }

    // ---- The army ----

    /// <summary>
    /// The strength it needs for an attack. Whoever defends sees less in fog and shoots later, his guns stand still, and those who come
    /// choose where: so half of what is missing of the sight is taken off. Easy does not think of it. Nobody waits for fog that is told: nearly every way
    /// takes longer than the minute of the warning, so an army that goes at once gets there in the fog as well.
    /// </summary>
    /// <param name="goal">Where it goes. What counts is the weather when it gets there.</param>
    private int InCover(int needed, int goal, IReadOnlyCollection<int> units)
    {
        needed = InTheDark(needed, goal, units);
        if (_level == BotLevel.Easy || units.Count == 0 || !Watches) return needed;
        return needed * (100 + TollAt(_world.Tick + TimeFor(Base, goal, units)).Sight) / 200;
    }

    /// <summary>How long a way takes when bad ground comes in the middle of it.</summary>
    /// <param name="time">With the speed of now.</param>
    private int Slowed(int time)
    {
        if (!Watches || _world.Sky.Known(_world.Tick) is not { Kind: not WeatherKind.Clear } spell || spell.From - _world.Tick is not (> 0 and var before) || time <= before) return time;
        return before + (time - before) * 100 / Toll.Of(spell.Kind).Speed;
    }

    // ---- What is worth its money ----

    /// <summary>What is left of a blow in a whole match, in percent: by how often this map has weather, and what that does to aircraft and lasers on average.</summary>
    private int LeftOverAll(UnitType from, Weapon gun)
    {
        if (_airLeft == 0)
        {
            WeatherKind[] climate = WeatherClock.ClimateOf(Map.Plan.Id);
            int air = 0, lasers = 0, share = _world.Sky.Share;
            foreach (WeatherKind kind in climate) (air, lasers) = (air + 100 - Toll.Of(kind).Aircraft, lasers + 100 - Toll.Of(kind).Lasers);
            (_airLeft, _lasersLeft) = (100 - air * share / climate.Length / 100, 100 - lasers * share / climate.Length / 100);
        }
        return (from.Mover == Mover.Air ? _airLeft : 100) * (gun.IsLaser ? _lasersLeft : 100) / 100;
    }
}
