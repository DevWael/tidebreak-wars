using System.Runtime.CompilerServices;

namespace TidebreakWars.Rules.Tests;

internal static class Lands
{
    /// <summary>The tests of several classes run side by side, each on maps of its own. With one land in memory they worked out the same ones again and again.</summary>
    [ModuleInitializer]
    internal static void Keep() => Map.Keep = 10;
}
