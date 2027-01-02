using System.Diagnostics.Tracing;
using Godot;

namespace TidebreakWars.Game;

public partial class Weigh
{
    /// <summary>--wants: what kinds of things the program asks memory for, of every 100 KB one. The thread that draws and the others are counted by themselves.</summary>
    private sealed class Wants : EventListener
    {
        private const int Collector = 1, AllocationTick = 10; // as .NET numbers them
        private readonly Dictionary<(bool Draws, string Kind), long> _all = [];
        private readonly Lock _door = new();

        protected override void OnEventSourceCreated(EventSource source) { if (source.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(source, EventLevel.Verbose, (EventKeywords)Collector); } // no text

        protected override void OnEventWritten(EventWrittenEventArgs told)
        {
            if (told.EventId != AllocationTick || told.Payload is not { Count: > 5 } about || about[5] is not string kind) return;
            lock (_door) { var key = (told.OSThreadId == System.Environment.ProcessId, kind); _all[key] = _all.GetValueOrDefault(key) + Convert.ToInt64(about[3]); }
        }

        public void Tell()
        {
            Dispose();
            lock (_door)
                foreach (var side in _all.GroupBy(a => a.Key.Draws))
                    GD.Print($"  {(side.Key ? "the thread that draws" : "the others")}, {side.Sum(a => a.Value) >> 20} MB: " + string.Join(", ", side.OrderByDescending(a => a.Value).Take(24).Select(a => $"{a.Key.Kind} {a.Value / 1048576.0:F1}"))); // no text
        }
    }
}
