namespace TidebreakWars.Rules;

/// <summary>What else is special about the match of a rival. Money: nobody runs out of it. Harbour: whoever holds the harbour wins.</summary>
public enum RivalRule : byte { None, Money, Harbour }

/// <summary>
/// The match that a commander likes best, one against one: the last columns of data/game/rivals.csv. Everything else is as in the first match of
/// a new player. docs/rivals.md says why each of them has this one.
/// </summary>
public sealed record RivalMatch(string Country, string Map, SeaSpeed Sea, WeatherChoice Weather, DayChoice Hour, RivalRule Also)
{
    public static readonly IReadOnlyList<RivalMatch> All = (RivalMatch[])[.. Row.Read(Catalogue.BuiltIn("rivals.csv")).Select(row => new RivalMatch(row.Text("country"), row.Text("map"),
        row.Choice<SeaSpeed>("tide"), row.Choice<WeatherChoice>("weather"), row.Choice<DayChoice>("hour"), row.Text("also") == "" ? RivalRule.None : row.Choice<RivalRule>("also")))];

    public static RivalMatch? Of(string? country) => All.FirstOrDefault(m => m.Country == country);

    /// <summary>The rival whose match this is, or null for every other match.</summary>
    public static RivalMatch? Of(MatchSetup setup) => All.FirstOrDefault(m => m.Is(setup));

    /// <summary>The person is the first player. Start places and colours are not chosen yet.</summary>
    public MatchSetup Setup(ulong seed, string own, BotLevel level) => MatchSetup.Bases(seed, red: level).With(own, Country) with
    {
        Map = Map, Sea = Sea, Weather = Weather, Hour = Hour, UnlimitedMoney = Also == RivalRule.Money, Harbour = Also == RivalRule.Harbour, Landmarks = true, Boons = true, Giants = true, Wild = true,
    };

    /// <summary>Whether a match is this one, whoever plays it and at which level. So it can be started again, also out of a save.</summary>
    public bool Is(MatchSetup setup) => setup.Players.Length == 2 && setup.Players[0].Computer == null && setup.Players[1].Computer != null && setup.Players[1].Country == Country && Setup(setup.Seed, setup.Players[0].Country ?? "", setup.Players[1].Computer!.Value) with { Players = setup.Players } == setup;
}
