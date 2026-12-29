using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>What a scene of a film is about.</summary>
/// <remarks>
/// Opening: a base or a fleet before the fighting. Landing: a side stands before the enemy's door for the first time. FirstFight. Clash: much is
/// lost in a small place. BaseFalls: a building goes down. Strike: a big weapon hits. Tide: the sea takes many. Escape: many get out of its way at the last
/// moment. Hero: one unit beats many. Bridge: a bridge falls. Wave: a great wave of survival.
/// GiantWakes: one stands up in its dock. GiantFalls: one hits the ground. End: the last blow, or the last picture of a match that nobody won.
/// </remarks>
public enum SceneKind : byte { Opening, Landing, FirstFight, Clash, BaseFalls, Strike, Tide, Escape, Hero, Bridge, Wave, GiantWakes, GiantFalls, End, IsleRises, IsleBreaks }

/// <summary>A moment that is worth a place in the film.</summary>
/// <param name="Tick">When it is at its height: the shot that hits, the tower that falls.</param>
/// <param name="X">The place, in mm.</param>
/// <param name="Worth">What was destroyed there, in money, and more for what one tells a friend about.</param>
public sealed record Scene(SceneKind Kind, int Tick, int X, int Y, long Worth)
{
    /// <summary>Who it is about, as an id (see World.IdOf): the building that falls, the unit that beats many. Or -1.</summary>
    public int Unit { get; init; } = -1;
    /// <summary>The side that did it, or -1.</summary>
    public int Side { get; init; } = -1;
    /// <summary>Of a strike: the building it came from, as a number in the catalogue.</summary>
    public int Weapon { get; init; } = -1;
    /// <summary>Of a strike: where it was launched, in mm, and when.</summary>
    public (int X, int Y, int Tick) From { get; init; }
    /// <summary>It is about the walking island: it stands up, breaks or falls, and nothing else is worth a look.</summary>
    public bool Isle { get; init; }
    /// <summary>The match turned here: before it one side was the stronger one, and after it another.</summary>
    public bool Turn { get; init; }
}

/// <summary>Which name a battle gets. The game puts the name of the map into it.</summary>
public enum BattleName : byte { Battle, Night, Dusk, Fire, Tide, Fleet, Siege, Storm, Turn, LastStand, Harbour, Alliance, Skirmish, Quiet, Giant, Isle }

/// <summary>The plan of a film: its scenes in the order of the match, the first one the opening and the last one the end.</summary>
public sealed record Script(Scene[] Scenes, BattleName Name, int Ticks, int Winner)
{
    /// <summary>The number of the scene with the great moment: slow motion, and the most shots.</summary>
    public int Climax { get; init; }
}
