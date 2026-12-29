using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A sharp battle that all friends play at the same time: Main.Race.cs.
public partial class Battle
{
    /// <summary>The table whose people play the same battle now, or null. It gives no orders and no turns: this battle is played alone.</summary>
    public Session? Race { get; internal set; }
}
