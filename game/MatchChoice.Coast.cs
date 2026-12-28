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
    public static void SetCoast(int number) => SetMap(Coast.TitleOf(Math.Clamp(number, 1, Coast.MostNumber)));

    /// <summary>The coast that was there last. When it has too little room for everybody, it is the one next to it.</summary>
    public static void ChooseCoast() => SetCoast(Roomy(CoastNumber));

    /// <summary>Another coast, by chance.</summary>
    public static void DrawCoast()
    {
        int next = SomeNumber();
        while (Roomy(next) == CoastNumber) next = SomeNumber();
        SetCoast(Roomy(next));
    }

    private static readonly Random _same = new(11); // so that the self-test always does the same
    private static int SomeNumber() => (SelfTest.Started ? _same : Random.Shared).Next(1, Coast.MostNumber + 1);

    private static int Roomy(int number)
    {
        int players = Survival || !_several ? 2 : 1 + _seats.Count(s => s.Level != null);
        return Coast.PlacesOf(number) >= players ? number : Coast.WithRoom(number, players);
    }

    /// <summary>Until a coast is drawn: as many start places as it will have, in a ring. Where they lie is not shown, and nobody plays on this.</summary>
    private static MapPlan Undrawn(string title)
    {
        int places = MapFile.PlacesOf(title);
        int[] On(int n) => [1_000_000 + (int)(600_000 * Math.Sin(n * Math.Tau / places)), 1_000_000 - (int)(600_000 * Math.Cos(n * Math.Tau / places))];
        return new MapPlan(title, "", false, false, [.. Enumerable.Range(0, places).Select(n => new StartPlace(On(n), On(n), On(n), On(n), 42, 24))], [], []) { Id = title };
    }
}
