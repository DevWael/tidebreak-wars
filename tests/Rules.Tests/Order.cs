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
        typeof(StationNineMissionTests), typeof(WeatherMindTests), typeof(WatchTests), typeof(AidTests), typeof(StationElevenMissionTests), typeof(HarbourTests), typeof(StationTenMissionTests),
        typeof(StateForVentsOnLargeMapsTests), typeof(BotTests), typeof(SurvivalTests), typeof(StateForVentsTests), typeof(WitnessTests), typeof(TogetherTests), typeof(CommanderTests),
        typeof(CoastLandTests), typeof(RivalTests), typeof(BuilderWallTests), typeof(GrowthTests), typeof(HiddenTests), typeof(StateWithBasesTests), typeof(MapRaceTests), typeof(LandmarkTests),
        typeof(SeaSpeedTests), typeof(MapTests), typeof(NightTests), typeof(StandingOrderChaosTests), typeof(StateTests), typeof(RebuildTests), typeof(GoldTests), typeof(SeaSpeedRaceTests),
        typeof(FairTests), typeof(CrowdTests), typeof(PressTests), typeof(PatrolTests), typeof(WallTests), typeof(LandingTests), typeof(BoonTests), typeof(MissionTests), typeof(FilmTests),
        typeof(SharpSeaTests),
    }.Select(t => t.FullName!)];

    public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> collections) => collections.OrderBy(Place).ThenBy(c => c.DisplayName, StringComparer.Ordinal);

    private static int Place(ITestCollection collection) => Array.FindIndex(_long, name => collection.DisplayName.EndsWith(" " + name)) is >= 0 and var at ? at : _long.Length;
}
