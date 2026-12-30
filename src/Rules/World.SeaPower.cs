namespace TidebreakWars.Rules;

// The sea lifts whatever floats: at high water the guns of ships and piers look over the shore and reach further.
// docs/sea-power.md says why.
public sealed partial class World
{
    /// <summary>How much further the weapons of whatever floats reach at high water, in percent.</summary>
    public const int Lift = 25;

    /// <summary>For the match tool only: sides whose ships shoot no further at high water, one bit for each. 0 in the game.</summary>
    internal int Unlifted;

    private int _highAt = -1;
    private bool _isHigh;

    /// <summary>High water: the guns of all ships reach further now.</summary>
    public bool IsHighWater
    {
        get
        {
            // Asked for each shot, so once in a tick is enough.
            if (_highAt != Tick) (_isHigh, _highAt) = (Map.Clock.Phase(Tick) == TidePhase.Flood, Tick);
            return _isHigh;
        }
    }

    /// <summary>What becomes of a range at high water, for a ship of a player.</summary>
    internal int AtHighWater(int player, int range) => (Unlifted >> SideOf(player) & 1) != 0 ? range : range * (100 + Lift) / 100;

    /// <summary>What shoots over the shore: ships and piers. Submarines do not, their torpedoes run in the water.</summary>
    public static bool IsAfloat(UnitType type) => type.Dives == 0 && (type.Mover == Mover.Ship || type.OnWater);

    /// <summary>How far the first weapon of a type of a player reaches at high water: for a ship or a pier further than usual.</summary>
    public int RangeAtHighWater(int player, int type) => IsAfloat(Types[type]) ? AtHighWater(player, RangeOf(player, type)) : RangeOf(player, type);

    private int Lifted(int i, int range) => IsHighWater && IsAfloat(TypeOf(i)) ? AtHighWater(Player[i], range) : range;
}
