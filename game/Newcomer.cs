using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Somebody who has never played: he gets a first screen with one way in, and a first match in which something happens at once.
/// Nothing is locked, and whoever has played before never meets any of this. See docs/first-hour.md.
/// </summary>
public static class Newcomer
{
    /// <summary>The first match of all: an army, a castle and the sea.</summary>
    public const string First = "nine1";

    /// <summary>For tests and pictures. They are never new by themselves, or each of them would have another first screen.</summary>
    internal static bool? Pretends { get; set; }

    /// <summary>Nothing was ever played or chosen: no match that is over, saved or can be seen again, no mission, no war, and no choice of a match.</summary>
    public static bool IsNew => Pretends ?? (HasNoSkirmish && !Godot.FileAccess.FileExists("user://missions.cfg") && !Godot.FileAccess.FileExists("user://war.json")
        && Records.Book.Matches.Count == 0 && Saves.Shelf.List().Length == 0 && Replays.Shelf.List().Length == 0);

    /// <summary>He has won no match yet and has never changed the set-up: so what is chosen there is not his own choice.</summary>
    private static bool HasNoSkirmish => Records.IsOwn && !Godot.FileAccess.FileExists("user://match.cfg") && !Records.Book.Matches.Any(m => m.Won);

    /// <summary>
    /// The first match with a base, until one is won: three tanks more at the start, the ground is known, and no big weapons. It is on the
    /// south of Storm Coast, where the sea comes up to the base.
    /// </summary>
    internal static MatchSetup Ease(MatchSetup match)
    {
        if (!(Pretends ?? HasNoSkirmish) || match.Mode != MatchMode.Bases || match.Players.Length != 2 || match.Map != MatchChoice.FirstMap) return match;
        return match with { MapKnown = true, Weapons = MassWeapons.None, Players = [match.Players[0] with { Start = 3, Aids = [Aid.Tanks, Aid.Tanks, Aid.Tanks] }, match.Players[1]] };
    }

    /// <summary>Whether a match is such a first one. It can be read from the match itself, so a saved one still knows it.</summary>
    public static bool IsEased(MatchSetup match) => match is { War: 0, Mission: "" or null } && match.Players[0].Aids != null;
}
