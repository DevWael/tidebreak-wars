using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Voices
{
    /// <summary>In the armoury the crew of a piece says one line whenever somebody chooses it, however short ago another one spoke.</summary>
    internal void Greet(UnitType type)
    {
        _crew.Stop();
        _crewStarted = -BetweenCrews;
        Answer(type, "select"); // no text
    }
}
