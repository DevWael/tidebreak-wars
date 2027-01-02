using System.Collections.Concurrent;
using System.Diagnostics.Tracing;
using Godot;

namespace TidebreakWars.Game;

public partial class Firsts
{
    /// <summary>--pieces: each piece of the program that is translated after the match has begun, with the time, and each clean-up of C#. What stands here was missing in the rehearsal.</summary>
    internal sealed class Pieces : EventListener
    {
        private const int Translates = 0x10, Collector = 1, Loaded = 143, CleanBegins = 1, CleanEnds = 2, Asks = 10; // as .NET numbers them
        private readonly ConcurrentQueue<string> _all = [], _asked = [];
        private EventSource? _source;
        public Func<string> When { get; set; } = () => "";

        protected override void OnEventSourceCreated(EventSource source) { if (source.Name == "Microsoft-Windows-DotNETRuntime") _source = source; } // no text
        public void Begin() => EnableEvents(_source!, EventLevel.Verbose, (EventKeywords)(Translates | Collector));

        protected override void OnEventWritten(EventWrittenEventArgs told)
        {
            if (told.EventId == Loaded) _all.Enqueue($"{When()} {told.TimeStamp:ss.fff} thread {told.OSThreadId}: {told.Payload![6]}::{told.Payload[7]} {told.Payload[8]}"); // no text
            else if (told.EventId == Asks) _asked.Enqueue($"{When()} {told.TimeStamp:ss.fff} thread {told.OSThreadId}: {told.Payload![5]} {told.Payload[8]}"); // no text
            else if (told.EventId is CleanBegins or CleanEnds) _all.Enqueue($"{When()} {told.TimeStamp:ss.fff} {told.EventName} {string.Join(' ', told.Payload!)}");
        }

        public void Tell() { Dispose(); foreach (string one in _all) GD.Print("PIECE " + one); foreach (string one in _asked.Take(200)) GD.Print("ASKS " + one); } // no text
    }
}
