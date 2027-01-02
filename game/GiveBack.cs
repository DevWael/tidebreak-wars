using System.Runtime.InteropServices;

namespace TidebreakWars.Game;

/// <summary>
/// What a match leaves free lies in holes between pieces that are still used. The C library of the system keeps the holes and fills them badly, so the program got about ten MB larger with each match. With this it is about six.
/// Here it is asked to return them, while the loading screen or the menu is there. It changes nothing for the game. On Windows nobody has to ask. docs/steady.md
/// </summary>
internal static class GiveBack
{
    /// <summary>It holds up whoever asks for memory meanwhile: some ms for a large program. Not in a match.</summary>
    public static void Holes()
    {
        try
        {
            if (OperatingSystem.IsLinux()) malloc_trim(0);
            else if (OperatingSystem.IsMacOS()) malloc_zone_pressure_relief(0, 0);
        }
        catch (Exception problem) when (problem is DllNotFoundException or EntryPointNotFoundException) { } // another C library, which does it by itself or not at all
    }

    [DllImport("libc")] private static extern int malloc_trim(nint keep);
    [DllImport("libc")] private static extern nint malloc_zone_pressure_relief(nint zone, nint goal);
}
