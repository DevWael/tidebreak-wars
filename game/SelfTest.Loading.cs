using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// A watch over the time of loading. A clock would fail on a busy computer and miss a slow growth on a quick one, so it counts
// work instead: what is made anew, what comes from the disk, how much memory the program asks for on the way and how many
// objects the engine makes. All of that is the same on every computer. When a limit is passed, look at --loads first (docs/quick.md):
// a limit goes up only for something that is worth the wait.
public partial class SelfTest
{
    private readonly record struct Loaded(int Lands, int Grounds, int Files, double Asked, double Objects);

    private async Task CheckLoading()
    {
        const string first = "Salt Coast", second = "Great Delta";
        // Any country would do, but not another one in every match: its models come from the disk.
        string enemy = MatchChoice.Enemy;
        MatchChoice.SetEnemy("russia");
        main.ShowHome();
        await Frames(3);
        await Load(first); // whatever a program does once is done now
        Loaded other = await Load(second), again = await Load(second);
        Check("a match on another map asks for less than 1,250 MB on the way", other.Asked < 1250, $"{other.Asked:F0} MB");
        Check("the land and the ground of a map are worked out once", other is { Lands: <= 1, Grounds: <= 1 } && again is { Lands: 0, Grounds: 0 }, $"{other.Lands} and {other.Grounds}, the second time {again.Lands} and {again.Grounds}");
        Check("another map brings no other models from the disk than its own trees and houses, and the same one none", again.Files == 0 && other.Files < 100, $"{other.Files} files for another map, {again.Files} for the same one");
        Check("the same map again asks for less than 280 MB", again.Asked < 280, $"{again.Asked:F0} MB");
        // All that a match has: 14,800 to 15,200. Until 0.30 the count began before the last match had been cleaned up, so it said 8,300 to 8,500, and by chance 10,400.
        Check("a match makes less than 16,000 objects of the engine", again.Objects < 16_000, $"{again.Objects:N0}");

        // A race for vents looks at the normal tide too. Both lands stay.
        SeaSpeed usual = MatchChoice.Sea;
        MatchChoice.SetBases(false);
        MatchChoice.SetSea(SeaSpeed.Slow);
        await Load(second);
        Loaded race = await Load(second);
        Check("a race for vents works out no land twice", race.Lands == 0, $"{race.Lands} the second time");
        MatchChoice.SetBases(true);
        MatchChoice.SetSea(usual);

        // Chosen in the menu, the land is there before START.
        main.ShowHome();
        main.ChooseForTest(first);
        int lands = Map.LandsMade, grounds = Landscape.Made;
        await Done(() => Map.LandsMade > lands && Landscape.Made > grounds);
        Loaded ready = await Load(first);
        MatchChoice.SetEnemy(enemy);
        Check("a map that is chosen in the menu is prepared there", ready is { Lands: 0, Grounds: 0 }, $"{ready.Lands} and {ready.Grounds} were made after START");
        main.ShowHome();
        await Frames(3);

        async Task<Loaded> Load(string map)
        {
            main.ShowHome();
            await Done(() => Ahead.IsIdle); // what the menu makes ready, and the first save, which has a small land of its own
            await CleanedUp();
            (int lands, int grounds, int files, long asked, double objects) = (Map.LandsMade, Landscape.Made, Ahead.FromDisk, GC.GetTotalAllocatedBytes(true), Performance.GetMonitor(Performance.Monitor.ObjectCount));
            await main.TimeLoading(map);
            long took = GC.GetTotalAllocatedBytes(true);
            await CleanedUp(); // what waits for the clean-up of C# still counts as an object, and how much waits is chance
            var all = new Loaded(Map.LandsMade - lands, Landscape.Made - grounds, Ahead.FromDisk - files, (took - asked) / 1048576.0, Performance.GetMonitor(Performance.Monitor.ObjectCount) - objects);
            GD.Print($"      {map}: {all}");
            return all;
        }

        async Task CleanedUp()
        {
            for (int n = 0; n < 2; n++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Frames(2);
            }
        }
    }
}
