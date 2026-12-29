using Xunit;
using Xunit.Abstractions;

[assembly: TestCollectionOrderer("TidebreakWars.Rules.Tests.LongestFirst", "TidebreakWars.Rules.Tests")]

namespace TidebreakWars.Rules.Tests;

/// <summary>
/// The classes run side by side, each on one thread. By themselves they begin in an order that nobody chose: when the longest was the last,
/// it ran alone for ten minutes. So the longest begin first. Who is missing here comes after them: put a class in when all its tests together take twenty seconds.
/// </summary>
public sealed class LongestFirst : ITestCollectionOrderer
{
    private static readonly string[] _long = [.. new[]
    {
        typeof(StationNineMissionTests), typeof(WeatherMindTests), typeof(WatchTests), typeof(TogetherTests), typeof(CoastLandTests), typeof(StationTenMissionTests),
        typeof(StateForVentsOnLargeMapsTests), typeof(StationElevenMissionTests), typeof(BuilderWallTests), typeof(HarbourTests), typeof(AidTests), typeof(RivalTests), typeof(OwnCoastTests),
        typeof(CommanderTests), typeof(StateForVentsTests), typeof(BotTests), typeof(SurvivalTests), typeof(StateWithBasesTests), typeof(WitnessTests), typeof(GrowthTests), typeof(SeaSpeedTests),
        typeof(MapRaceTests), typeof(LandmarkTests), typeof(HiddenTests), typeof(SharedSurvivalTests), typeof(MapTests), typeof(WildTests), typeof(NightTests), typeof(StandingOrderChaosTests),
        typeof(SeaSpeedRaceTests), typeof(StateTests), typeof(FairTests), typeof(RebuildTests), typeof(PressTests), typeof(SharedTrialTests), typeof(PatrolTests),
    }.Select(t => t.FullName!)];

    public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> collections) => collections.OrderBy(Place).ThenBy(c => c.DisplayName, StringComparer.Ordinal);

    private static int Place(ITestCollection collection) => Array.FindIndex(_long, name => collection.DisplayName.EndsWith(" " + name)) is >= 0 and var at ? at : _long.Length;
}
