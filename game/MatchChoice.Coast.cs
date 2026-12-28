using TidebreakWars.NewCoast;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// "New coast" among the maps: land that the game draws from a number. docs/new-coast.md.
// Drawing takes some seconds, so nothing in here may wait for it: CoastWork does it beside the menu.
public static partial class MatchChoice
{
    /// <summary>The number of the coast that was chosen last. It stays while the player looks at other maps.</summary>
    public static int CoastNumber { get; private set; } = 1;
    /// <summary>The next match is on a coast that the game draws.</summary>
    public static bool OnCoast => Coast.NumberOf(Map) != null;

    /// <summary>The coast of this number, also when it has less room than there are players: whoever types it in wants to have this one.</summary>
    public static void SetCoast(int number) { _typedCoast = true; SetMap(Coast.TitleOf(Math.Clamp(number, 1, Coast.MostNumber))); }
    private static bool _typedCoast; // whoever typed a number in keeps it, whoever plays

    private static void TakeCoast(int number) { _typedCoast = false; SetMap(Coast.TitleOf(number)); }

    /// <summary>The coast that was there last. When it has too little room for everybody, or does not suit the match, it is one near it.</summary>
    /// <param name="teams">The team of everybody who plays, or nothing for the players of the set-up.</param>
    public static void ChooseCoast(int[]? teams = null)
    {
        teams ??= OwnTeams;
        int number = _typedCoast ? Coast.Suited(CoastNumber, teams.Length, alone: false) : Suited(CoastNumber, teams);
        if (number == CoastNumber && _typedCoast) SetCoast(number); else TakeCoast(number);
    }

    /// <summary>Another coast, by chance.</summary>
    public static void DrawCoast(int[]? teams = null)
    {
        teams ??= OwnTeams;
        int next = SomeNumber();
        while (Suited(next, teams) == CoastNumber) next = SomeNumber();
        TakeCoast(Suited(next, teams));
    }

    /// <summary>Other players, or other teams: a coast that chance has drawn and that does not suit them gives way to another one.</summary>
    /// <returns>Whether it did.</returns>
    public static bool SuitCoast(int[]? teams = null)
    {
        if (!OnCoast || _typedCoast) return false;
        int number = Suited(CoastNumber, teams ?? OwnTeams);
        if (number == CoastNumber) return false;
        TakeCoast(number);
        return true;
    }

    private static readonly Random _same = new(11); // so that the self-test always does the same
    private static int SomeNumber() => (SelfTest.Started ? _same : Random.Shared).Next(1, Coast.MostNumber + 1);

    private static int[] OwnTeams => Survival || !_several || _seats.Count(s => s.Level != null) == 1 ? [0, 1] : [0, .. _seats.Where(s => s.Level != null).Select(s => s.Team)];
    /// <summary>A coast for the match as it is chosen now: see <see cref="Coast.Suited"/>.</summary>
    private static int Suited(int number, int[] teams) => Coast.Suited(number, teams.Length, alone: teams.Distinct().Count() == teams.Length);

    /// <summary>Until a coast is drawn: as many start places as it will have, in a ring. Where they lie is not shown, and nobody plays on this.</summary>
    public static MapPlan PlanOf(string title) => MapFile.PlanIfReady(title) ?? Undrawn(title);
    private static MapPlan Undrawn(string title)
    {
        int places = MapFile.PlacesOf(title);
        int[] On(int n) => [1_000_000 + (int)(600_000 * Math.Sin(n * Math.Tau / places)), 1_000_000 - (int)(600_000 * Math.Cos(n * Math.Tau / places))];
        return new MapPlan(title, "", false, false, [.. Enumerable.Range(0, places).Select(n => new StartPlace(On(n), On(n), On(n), On(n), 42, 24))], [], []) { Id = title };
    }
}
