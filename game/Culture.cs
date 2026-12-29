using System.Globalization;
using System.Runtime.CompilerServices;

namespace TidebreakWars.Game;

/// <summary>
/// The game writes numbers and capitals by itself: Language.cs turns 1,000 into 1.000 for a German player. So the settings of the computer
/// must not do it before. On a Turkish computer the English game wrote MİSSİONS, and on a German one its speed was 0,5x.
/// The csproj says the same to an exported game. This here is for one that is started from the repository.
/// </summary>
internal static class Culture
{
    [ModuleInitializer]
    internal static void Same() => CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
}
