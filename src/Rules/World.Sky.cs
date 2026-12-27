namespace TidebreakWars.Rules;

// What the weather does to units. When it comes and goes is in WeatherClock.
public sealed partial class World
{
    /// <summary>The weather of the match. Set it before the first tick.</summary>
    public WeatherClock Sky { get; internal set; } = new(WeatherChoice.None, 0, "");
    /// <summary>What the weather leaves now.</summary>
    public Toll Toll { get; private set; } = Toll.None;
    private Spell _spell;                       // the weather that lasts, or the last one
    private const int EyesTake = 3 * Tide.TicksPerSecond; // so long until all eyes have noticed: all in one tick would make that tick slow

    private void FeelWeather()
    {
        if (Sky.Spells.Length == 0) return;
        Spell now = Sky.At(Tick);
        if (now.Kind != WeatherKind.Clear) _spell = now;
        Toll = Toll.Of(now.Kind);
    }

    /// <summary>How far one sees in the weather, of what he sees without it. One after the other notices that it begins or ends.</summary>
    internal int InWeather(int i, int sight)
    {
        if (_spell.Kind == WeatherKind.Clear) return sight;
        int late = i * 7 % EyesTake;
        return Tick - late >= _spell.From && Tick - late < _spell.Until ? sight * Toll.Of(_spell.Kind).Sight / 100 : sight;
    }

    /// <summary>How far a type of a player sees now, for the screen.</summary>
    public int SightNow(int player, int type) => SightOf(player, type) * Toll.Sight / 100;

    // For a group that keeps together: the weather may be over long before it is there.
    private int DrySpeed(int i) => _edge[Player[i]].Speed[Type[i]];

    private int OnGround(Mover kind, int speed) => Toll.Speed == 100 || kind is Mover.Ship or Mover.Air ? speed : speed * Toll.Speed / 100;
}
