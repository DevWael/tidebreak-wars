using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

public partial class Main
{
    /// <summary>Development only, for --weigh=saving: a save as the clock or a key asks for it.</summary>
    internal Task<string?> SaveToMeasure(Battle battle, SaveKind kind) => SaveMatch(battle, kind);
}

public partial class Weigh
{
    /// <summary>
    /// --weigh=saving: a war of eight full bases, about 2,000 units and buildings, runs by the clock, as many pictures as there is time for, and every four seconds it is saved (--times=8). It tells how long the pictures
    /// around a save take, how long the world stands still, and the same for as many seconds without a save. Start it without --fixed-fps. docs/lighter-two.md.
    /// </summary>
    private async Task Saving()
    {
        int times = Option("times", "8").ToInt(); // no text
        string map = Main.WantedMap ?? "Great Delta"; // no text
        MatchSetup setup = MatchSetup.Teams(3, map, "1v1v1v1v1v1v1v1", BotLevel.Admiral) with { UnlimitedMoney = true, PointsToWin = 1_000_000 }; // no text
        setup.Players[0] = setup.Players[0] with { Computer = null };
        _battle = main.StartMatch(setup);
        World world = _battle.Match.World;
        _battle.SkipTo(Tide.RisingAt + 22 * Tide.TicksPerSecond);
        EightBases(world);
        _battle.SkipTo(world.Tick + 60);
        int units = Enumerable.Range(0, world.Count).Count(i => world.Alive[i]);
        Vector2 at = new(_battle.StartView.X, _battle.StartView.Z);
        GetViewport().Disable3D = true;
        // What the menu and the loading screen of a match do before.
        Saves.WarmUp();
        _battle.State.MakeReady();
        await Frames(600);
        (List<double> calm, List<double> saving) = ([], []);
        (List<double> stoodCalm, List<double> stoodSaving) = ([], []);
        (List<double> held, List<double> asked, List<double> whole) = ([], [], []);
        (double cleanedCalm, double cleanedSaving) = (0, 0);
        int large = GC.CollectionCount(2);
        for (int n = 0; n < 2 * times; n++)
        {
            bool saves = n % 2 == 1;
            if (saves && !_battle.CanSave) { GD.PrintErr("this battle cannot be saved"); break; }
            Task<string?>? writing = null;
            (int tick, long shown, double stood) = (_battle.Now.Tick, Stopwatch.GetTimestamp(), 0);
            TimeSpan paused = GC.GetTotalPauseDuration();
            double most = 0;
            long from = Stopwatch.GetTimestamp();
            double done = 0;
            long began = from;
            for (int k = 0; Stopwatch.GetElapsedTime(began).TotalSeconds < 2; k++)
            {
                _battle.LookFrom(at, 205, 0);
                if (k == 10 && saves) { from = Stopwatch.GetTimestamp(); writing = main.SaveToMeasure(_battle, SaveKind.Auto); }
                double last = _began;
                await Frames(1);
                (saves ? saving : calm).Add((_began - last) / 1000);
                most = Math.Max(most, (_began - last) / 1000);
                if (_battle.Now.Tick != tick) { stood = Math.Max(stood, Stopwatch.GetElapsedTime(shown).TotalMilliseconds); (tick, shown) = (_battle.Now.Tick, Stopwatch.GetTimestamp()); }
                if (done == 0 && writing is { IsCompleted: true }) done = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            }
            (saves ? stoodSaving : stoodCalm).Add(stood);
            double cleaned = (GC.GetTotalPauseDuration() - paused).TotalMilliseconds;
            if (saves) cleanedSaving += cleaned; else cleanedCalm += cleaned;
            if (!saves) continue;
            if (writing != null && await writing is { } wrong) GD.PrintErr(wrong);
            held.Add(Stalls.LastSave);
            asked.Add(main.SaveCost.Work);
            whole.Add(done);
            GD.Print($"  a save: the rules wait {Stalls.LastSave:F1} ms, this thread works {main.SaveCost.Work:F2}, the longest picture {most:F1}, the world stands {stood:F0}, on the disk after {done:F0}, clean-ups {cleaned:F1}");
        }
        string Of(List<double> all) => $"middle {all.Order().ElementAt(all.Count / 2):F2}, 99% {all.Order().ElementAt((int)(all.Count * 0.99)):F1}, most {all.Max():F1}, over 10 ms {all.Count(a => a > 10)} of {all.Count}"; // no text
        GD.Print($"SAVING {map}, {units} units and buildings, {times} saves; large clean-ups {GC.CollectionCount(2) - large}");
        GD.Print($"  pictures without a save: {Of(calm)}; the world stands {stoodCalm.Average():F0}, most {stoodCalm.Max():F0}; clean-ups {cleanedCalm / times:F1}");
        GD.Print($"  pictures with a save:    {Of(saving)}; the world stands {stoodSaving.Average():F0}, most {stoodSaving.Max():F0}; clean-ups {cleanedSaving / times:F1}");
        GD.Print($"  the rules wait {held.Average():F1}, most {held.Max():F1}; this thread works {asked.Average():F2}, most {asked.Max():F2}; on the disk after {whole.Average():F0}");
        GetViewport().Disable3D = false;
    }

    private static readonly (int X, int Y)[] _ways = [(100, 0), (92, 38), (71, 71), (38, 92), (0, 100), (-38, 92), (-71, 71), (-92, 38), (-100, 0), (-92, -38), (-71, -71), (-38, -92), (0, -100), (38, -92), (71, -71), (92, -38)];

    // As in src/SpeedTest/Peaks.cs.
    private static void EightBases(World world)
    {
        Map map = world.Map;
        UnitType[] buildings = [.. world.Types.All.Where(t => t is { IsBuilding: true, IsOfPlace: false, OnVent: false, Upgrade: null, Wide: <= 8, Deep: <= 8 } && Power.Of(t) == null)];
        UnitType[] units = [.. world.Types.All.Where(t => !t.IsBuilding && t.Mover is Mover.Land or Mover.Hover or Mover.Air && t is { IsFree: false, Single: false, OfGiants: false })];
        for (byte p = 0; p < 8; p++)
        {
            int home = map.Home(world.StartOf(p), Mover.Land), had = 0;
            for (int ring = 9; ring < 80 && had < 130; ring += 3)
                for (int way = 0; way < 16 && had < 130; way++)
                {
                    UnitType type = buildings[(had * 7 + p) % buildings.Length];
                    int cell = At(ring, way);
                    if (cell < 0 || !world.CanPlace(type.Index, cell)) continue;
                    world.Add(type.Index, p, cell, quietly: true);
                    had++;
                }
            for (int n = 0; n < 190; n++)
                if (At(14 + n % 9 * 8, n * 5) is >= 0 and var cell && units[n * 3 % units.Length] is var type && map.CanPark(type.Mover, cell)) world.Add(type.Index, p, cell, quietly: true);

            int At(int far, int way)
            {
                int x = home % map.Width + _ways[way & 15].X * far / 100, y = home / map.Width + _ways[way & 15].Y * far / 100;
                return x < 8 || y < 8 || x >= map.Width - 8 || y >= map.Height - 8 ? -1 : y * map.Width + x;
            }
        }
    }
}
