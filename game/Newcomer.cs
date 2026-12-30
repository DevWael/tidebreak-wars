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

    /// <summary>Nothing was ever played or chosen: no match that is over, can go on or can be seen again, no mission won, no war, and no choice of a match.</summary>
    public static bool IsNew => Pretends ?? (HasNoSkirmish && !Campaign.HasWon && !Godot.FileAccess.FileExists("user://war.json")
        && Records.Book.Matches.Count == 0 && !Saves.Shelf.List().Any(s => s.Trouble == TidebreakWars.Saves.SaveTrouble.None) && Replays.Shelf.List().Length == 0);

    /// <summary>He has won no match yet and has never changed the set-up: so what is chosen there is not his own choice.</summary>
    private static bool HasNoSkirmish => HasNoWin && !Godot.FileAccess.FileExists("user://match.cfg");
    private static bool HasNoWin => Records.IsOwn && !Records.Book.Matches.Any(m => m.Won);

    /// <summary>
    /// The first match with a base, until one is won: two tanks more at the start, the ground is known, no big weapons, giants or powers to choose, no weather and no wild land (fog, a ghost ship, the first tank and the first sea came within one minute), and an enemy that is poorer. It is on the
    /// south of Storm Coast, where the sea comes up to the base. One of the enemy comes at once: see Visit. What counts is what was chosen, and not whether there is a file with
    /// it: the page behind PLAY writes one as it opens, and so only QUICK MATCH ever gave this match (docs/second-stranger.md). His country is his own choice, the rules are not.
    /// </summary>
    internal static MatchSetup Ease(MatchSetup match)
    {
        if (!(Pretends ?? HasNoWin) || !MatchChoice.IsUsual || match.Mode != MatchMode.Bases || match.Players.Length != 2 || match.Map != MatchChoice.FirstMap || match.Players[1].Computer != BotLevel.Easy) return match;
        return match with { MapKnown = true, Weapons = MassWeapons.None, Boons = false, Giants = false, Weather = WeatherChoice.None, Wild = false, SeaFrom = SeaLeaves, Players = [match.Players[0] with { Start = 3, Aids = [Aid.Tanks, Aid.Tanks] }, match.Players[1] with { Start = 4, Bonus = Weakened(match.Players[1].Country) }] };
    }

    /// <summary>
    /// The enemy of a beginner earns half, builds at 60% and shoots at 80%. Measured with a whole Easy computer that wakes up after five minutes
    /// in the place of the player: without this it lost 3 of 3 after 17 to 24 minutes, with it 0 of 6.
    /// </summary>
    private static Bonus Weakened(string? country)
    {
        Bonus own = Country.Find(country)?.Bonus ?? Bonus.None;
        return own with { Income = own.Income / 2, Speed = own.Speed * 60 / 100, Damage = own.Damage * 80 / 100 };
    }

    // The sea goes at once, which is the first thing that he sees, and the way to the enemy falls dry as the first tank is ready. It is dry for five minutes then.
    private const int SeaLeaves = 392;

    private const int Leaves = 5 * Tide.TicksPerSecond, Again = 10 * Tide.TicksPerSecond, Arrived = 130 * Tide.TicksPerSecond;
    private const long Near = 35_000L * 35_000;

    /// <summary>
    /// A light vehicle of the enemy comes to the tanks of a beginner as the match begins, over the water, and is there within a minute. Easy would send nobody
    /// before minute ten. It goes to the tanks and not to the base, because it took the smelter of whoever had his tanks elsewhere. It is told several times,
    /// because its own commander has other plans. These are orders like every other, in the log of the match, so a replay has them by itself, and the rules know nothing of it.
    /// </summary>
    internal static Command? Visit(Match match)
    {
        World world = match.World;
        int tick = world.Tick;
        if (tick >= Arrived || tick % Again != Leaves || !IsEased(match.Setup)) return null;
        int guest = First(1, Mover.Hover), tank = First(0, Mover.Tank);
        if (guest < 0 || tank < 0 || world.Map.Between(world.CellOf(guest), world.CellOf(tank)) < Near) return null; // there it does what it wants
        return new Command(1, OrderKind.Move, world.CellOf(tank), -1, [world.IdOf(guest)]);

        int First(int player, Mover kind) => Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Player[i] == player && world.Kind[i] == kind && world.TypeOf(i).Damage > 0, -1);
    }

    // ---- The page of the set-up ----

    private const string Page = "user://setup.cfg";
    private static bool? _short;

    /// <summary>
    /// The set-up page shows him only what most matches need, until he opens the rest. Whoever began before there was a short page has no such file and is
    /// not new: he keeps the page that he knows. It is a file of its own, because a saved choice of a match would end the easier first one.
    /// </summary>
    internal static bool HasShortSetup => _short ??= Pretends ?? (Records.IsOwn && Read());

    private static bool Read()
    {
        var file = new ConfigFile();
        return file.LoadWhole(Page) ? file.GetValue("page", "short", false).AsBool() : IsNew;
    }

    /// <summary>He sees the first screen of somebody new. It is written down, so that he still counts as one after his first match.</summary>
    internal static void Meet() { if (_short != false && !Godot.FileAccess.FileExists(Page)) Keep(true); }
    /// <summary>He has opened the whole page, and keeps it.</summary>
    internal static void OpenSetup() => Keep(false);

    private static void Keep(bool isShort)
    {
        _short = isShort;
        if (Pretends != null || !Records.IsOwn) return;
        var file = new ConfigFile();
        file.SetValue("page", "short", isShort);
        if (!file.SaveWhole(Page)) GD.PushWarning("The page of the set-up could not be saved.");
    }

    internal static void Forget() => _short = null; // for the self-test

    /// <summary>Whether a match is such a first one. It can be read from the match itself, so a saved one still knows it.</summary>
    public static bool IsEased(MatchSetup match) => match is { War: 0, Mission: "" or null } && match.Players[0].Aids != null;
}
