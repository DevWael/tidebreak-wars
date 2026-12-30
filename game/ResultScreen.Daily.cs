using Godot;
using TidebreakWars.Record;

namespace TidebreakWars.Game;

// What a won day has brought: its tick among those of the days before it, and how many of them stand in a row.
public sealed partial class ResultScreen
{
    private const int DaysShown = 7;

    private void AddDays(VBoxContainer into)
    {
        if (battle.Replay != null || Daily.DateOf(battle.Match.Setup.Day) is not { } played) return;
        Dictionary<int, DayResult> days = Days.Of(Records.Book.Matches);
        HBoxContainer row = Menu.Row(into, 8);
        (row.Name, row.Alignment) = ("Days", BoxContainer.AlignmentMode.Center); // no text
        for (int n = DaysShown - 1; n >= 0; n--)
        {
            DateOnly date = played.AddDays(-n);
            if (date >= Daily.First) row.AddChild(new DayTick(date.Day, days.GetValueOrDefault(Daily.NumberOf(date))?.Won == true, n == 0));
        }
        // An old day fills its gap in the calendar. The row is that of today.
        if (Days.Row(days, Daily.Today) is > 0 and var count) { row.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) }); DailyFace.AddRow(row, count); }
    }

    private sealed partial class DayTick : Control
    {
        private readonly int _day;
        private readonly bool _won, _now;

        public DayTick(int day, bool won, bool now)
        {
            (_day, _won, _now) = (day, won, now);
            (CustomMinimumSize, MouseFilter, TextureFilter) = (new Vector2(46, 46), MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        }

        public override void _Draw()
        {
            Color ink = _won ? _now ? Kit.Changed : Kit.Ally : new Color(Kit.Quiet, 0.55f);
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(ink, _now ? 0.22f : 0.08f));
            if (_now) DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1), ink, false, 2);
            Look.Plain(this, new Vector2(Size.X / 2, 17), $"{_day}", Kit.Mark, _now ? Kit.Rest : Kit.Quiet, HorizontalAlignment.Center, Look.Strong);
            if (_won) Look.Icon(this, "check", new Vector2(Size.X / 2, 31), 20, ink);
            else DrawArc(new Vector2(Size.X / 2, 31), 7, 0, Mathf.Tau, 24, ink, 2, true);
        }
    }
}
