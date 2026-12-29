using Godot;

namespace TidebreakWars.Game;

// What a computer loses that is too slow, and in which order. It belongs to --only=settings.
public partial class SelfTest
{
    private async Task CheckEasing()
    {
        const float turn = 1000 / 60f;
        // Who is too slow. The numbers: time for a picture, what it took, of it the graphics card and the processor.
        bool card = Easing.Judge(true, turn, 22, 21, 6) is { Who: Slow.Card, Card: > 0.7f and < 0.78f }, processor = Easing.Judge(true, turn, 25, 8, 24) is { Who: Slow.Processor, Processor: < 0.7f };
        bool both = Easing.Judge(true, turn, 30, 28, 20) is { Who: Slow.Card | Slow.Processor } two && two.Card < two.Processor;
        bool other = Easing.Judge(true, turn, 30, 7, 5).Who == Slow.Nothing, unknown = Easing.Judge(true, turn, 30, 0, 5).Who == Slow.Card, early = Easing.Judge(false, turn, turn, 16, 6).Who == Slow.Card, well = Easing.Judge(false, turn, turn, 12, 9) is { Who: Slow.Nothing, Card: 1, Processor: 1 };
        Check("the game knows who holds a picture up: the graphics card, the processor, both or somebody else", card && processor && both && other && unknown && early && well, $"{card} {processor} {both} {other} {unknown} {early} {well}");

        Video.SetPreset((int)Quality.High, save: false);
        int[] high = Video.Values;
        Easing.Look now = new(high, 1440);
        int[] Changed(Easing.Look look) => [.. Enumerable.Range(0, high.Length).Where(s => look.Values[s] != high[s])];
        // A little too slow: a few lines, no setting, and nothing that one is told.
        (Easing.Look little, Easing.Miss miss) = Easing.Lighter(now, 1440, 0.93f, false);
        Check("a graphics card that is a little too slow gets a few points less and nothing else", Changed(little).Length == 0 && little.Lines is > 1300 and <= 1440 * 0.95f + 1 && miss == Easing.Miss.Nobody, $"{little.Lines} lines, {Changed(little).Length} settings");
        // Before it is late only what nobody misses, however often it is asked.
        Easing.Look quiet = now;
        for (int n = 0; n < 20; n++) quiet = Easing.Lighter(quiet, 1440, 0.9f, false, Easing.Miss.Nobody).Look;
        Check("before the game stutters only what nobody misses goes", quiet.Lines >= 0.85f * 1440 - 1 && Changed(quiet) is [(int)Setting.Shadows] && quiet.Values[(int)Setting.Shadows] == 2, $"{quiet.Lines} lines, {string.Join(' ', Changed(quiet).Select(s => (Setting)s))}");
        // On to the end: always something, never up, first what is missed least, and then it stops.
        Video.SetPreset((int)Quality.Ultra, save: false);
        foreach (bool work in (ReadOnlySpan<bool>)[false, true])
        {
            Easing.Look at = new(Video.Values, 2160);
            Easing.Miss worst = Easing.Miss.Nobody;
            bool falls = true, order = true;
            float most = 0;
            int steps = 0;
            for (; steps < 60; steps++)
            {
                (Easing.Look next, Easing.Miss missed) = Easing.Lighter(at, 2160, 0.95f, work);
                if (next.Lines == at.Lines && next.Values.SequenceEqual(at.Values)) break;
                falls &= next.Lines <= at.Lines && next.Values.Zip(at.Values, (a, b) => a <= b).All(v => v);
                order &= missed >= worst;
                (worst, most) = (missed, Math.Max(most, 1 - next.Lines / at.Lines));
                at = next;
            }
            bool ended = work ? at.Lines == 2160 && at.Values[(int)Setting.Smoothing] == 4 && at.Values[(int)Setting.Effects] == 0 : at.Lines == Video.FewestLines && at.Values[(int)Setting.Smoothing] == 1;
            Check(work ? "a slow processor keeps all its points, and loses effects, life and shadows" : "a slow graphics card goes down in small steps to a plain picture", falls && order && ended && steps is > 2 and < 60 && most < 0.17f && at.Values[(int)Setting.Shadows] == 0, $"{steps} steps, the largest {100 * most:F0}% of the lines, {at.Lines} lines");
        }
        // The speed test goes at once to a picture that should be fast enough, and with a slow processor to a plainer one with as many points.
        float room = Video.Room;
        Video.Room = Video.Lines[^1];
        int far = SpeedTest.Lower(2, 28, 6, 14), near = SpeedTest.Lower(2, 15, 6, 14), plain = SpeedTest.Lower(2, 8, 20, 14), end = SpeedTest.Lower(9, 40, 6, 14);
        Video.Room = room;
        Check("the speed test finds a fast enough picture in one step", far == 6 && near == 3 && plain == 4 && end == 9, $"{far} {near} {plain} {end}");
        // Which of two ways to draw is better: the one that stops less, and only when both stop alike the quicker one.
        SpeedTest.Way calm = new("", 25, 2, 1, 40, 20, 20), stops = new("", 20, 40, 9, 80, 60, 15), quick = new("", 18, 3, 1, 40, 20, 15);
        Check("the speed test takes the way that stops less, and then the quicker one", SpeedTest.Better(calm, stops) && !SpeedTest.Better(stops, calm) && SpeedTest.Better(quick, calm) && !SpeedTest.Better(calm, quick) && !SpeedTest.Better(calm, calm)
            && !SpeedTest.AllAreFree(calm, calm with { Card = 12 }) && SpeedTest.AllAreFree(calm, calm));
        // What was lowered is used and remembered like a preset, and the plants go one by one.
        Video.SetPreset((int)Quality.High);
        float[] shares = [0.3f, 0.65f, 1];
        int[] fewer = Video.Values;
        fewer[(int)Setting.Scenery] = 1;
        bool lowers = Video.LowerTo(new Easing.Look(fewer, Video.DrawnLines)) == Video.Lowering.Settings && Video.Get(Setting.Scenery) == 1;
        float first = Easing.Scenery(shares);
        Easing.Follow(4);
        float half = Easing.Scenery(shares);
        Easing.Follow(100);
        float last = Easing.Scenery(shares);
        Video.LowerTo(new Easing.Look([.. Video.Values.Select((v, s) => s == (int)Setting.Scenery ? 0 : v)], Video.DrawnLines));
        Video.Set(Setting.Scenery, 0); // the same value: what the screen shows is what he gets
        Video.SetPreset((int)Quality.Medium);
        Check("plants and people go one by one when the game takes them, and at once when the player does", lowers && first == 1 && half is > 0.7f and < 0.95f && Math.Abs(last - 0.65f) < 0.001f && Easing.Scenery(shares) == 0.65f, $"{first} {half} {last} {Easing.Scenery(shares)}");
        await Frames(1);
    }
}
