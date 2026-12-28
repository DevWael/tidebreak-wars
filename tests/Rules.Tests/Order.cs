using Xunit;
using Xunit.Abstractions;

[assembly: TestCollectionOrderer("TidebreakWars.Rules.Tests.LongestFirst", "TidebreakWars.Rules.Tests")]

namespace TidebreakWars.Rules.Tests;

/// <summary>
/// The classes run side by side, each on one thread. By themselves they begin in an order that nobody chose: when the longest was the last,
/// it ran alone for ten minutes. So the longest begin first. Who is missing here comes after them: put a class in when all its tests together take a minute.
/// </summary>
public sealed class LongestFirst : ITestCollectionOrderer
{
    private static readonly string[] _long = [.. new[]
    {
        typeof(StationNineMissionTests), typeof(WeatherMindTests), typeof(StateForVentsOnLargeMapsTests), typeof(HarbourTests), typeof(SurvivalTests), typeof(StateForVentsTests), typeof(NationalWeaponTests),
        typeof(RivalTests), typeof(AidTests), typeof(WatchTests), typeof(BotTests), typeof(CommanderTests), typeof(StationTenMissionTests), typeof(StationElevenMissionTests), typeof(StateWithBasesTests), typeof(GrowthTests),
        typeof(WitnessTests), typeof(SeaSpeedRaceTests), typeof(BuilderWallTests), typeof(FairTests), typeof(MapTests), typeof(HiddenTests), typeof(SeaSpeedTests), typeof(MapRaceTests), typeof(LandmarkTests), typeof(NightTests),
        typeof(PressTests), typeof(StandingOrderChaosTests),
    }.Select(t => t.FullName!)];

    public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> collections) => collections.OrderBy(Place).ThenBy(c => c.DisplayName, StringComparer.Ordinal);

    private static int Place(ITestCollection collection) => Array.FindIndex(_long, name => collection.DisplayName.EndsWith(" " + name)) is >= 0 and var at ? at : _long.Length;
}
