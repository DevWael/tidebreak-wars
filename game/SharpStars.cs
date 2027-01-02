using static TidebreakWars.Game.Look;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How the stars of the sharp battles are drawn, on the page, in the battle and on the result.</summary>
internal static class SharpStars
{
    private static readonly Color Empty = new(0.42f, 0.52f, 0.58f, 0.9f);

    public static void Star(CanvasItem on, Vector2 middle, float size, bool won, float strength = 1, bool old = false)
    {
        Look.Icon(on, "star", middle + new Vector2(0, size * 0.05f), size * 1.18f, new Color(Menu.Dark, 0.9f * strength)); // no text
        Look.Icon(on, "star", middle, size, new Color(won ? Menu.Gold : Empty, strength)); // no text
        if (!won || old) Look.Icon(on, "star", middle, size * (old ? 0.74f : 0.62f), new Color(0.03f, 0.08f, 0.11f, strength)); // no text
    }

    /// <summary>Three small ones that end at a place.</summary>
    public static void Row(CanvasItem on, Vector2 end, int stars, float size)
    {
        for (int n = 0; n < 3; n++) Star(on, end - new Vector2((2 - n) * (size + 3), 0), size, (stars >> n & 1) != 0);
    }

    /// <summary>What a star is for: the star, the sign, a number and a few words.</summary>
    /// <param name="come">0 to 1: how far a new star has come. It starts large.</param>
    public static void Plate(Control on, string sign, string number, string text, bool won, bool aim, float come = 1, bool isNew = false, bool large = false, bool old = false)
    {
        var box = new Rect2(Vector2.Zero, on.Size);
        on.DrawRect(box, new Color(0.03f, 0.09f, 0.125f, 0.9f));
        on.DrawRect(box.Grow(-1), won && !old && come >= 1 ? Menu.Gold : new Color("3c5563"), false, 2); // no text
        Look.Turn(on);
        float middle = box.Size.Y / 2;
        bool small = Menu.Tight && !large; // with the largest letters
        float size = large ? 92 : small ? 32 : 36, far = size / 36;
        Vector2 place = large ? new Vector2(box.Size.X / 2, 66) : small ? new Vector2(26, 25) : new Vector2(31, middle);
        if (come < 1) Star(on, place, size, false);
        if (isNew && come > 0)
            for (int n = 0; n < 12; n++)
            {
                Vector2 ray = Vector2.FromAngle(n * Mathf.Tau / 12);
                on.DrawLine(place + ray * 22 * far, place + ray * (n % 2 == 0 ? 30 : 26) * far * come, new Color(Menu.Gold, 0.75f), 2.5f, true);
            }
        if (come > 0) Star(on, place, size + 60 * far * (1 - come), won, come, old);
        if (small)
        {
            // The words have the whole second line.
            Look.Icon(on, sign, new Vector2(62, 25), 32, Menu.Ink);
            if (number != "") Look.Plain(on, new Vector2(86, 37), number, 34, Menu.Gold, font: Look.Title);
            Look.Plain(on, new Vector2(12, box.Size.Y - 14), text, Menu.Letters(text, 23, RoomOf(on, number), Look.Strong), Menu.Ink, font: Look.Strong);
            Look.Straight(on);
            return;
        }
        if (large)
        {
            // The sign, the number and the words stand in one line below it, in the middle.
            float words = Look.Wide(text, 23, Look.Strong), sum = number == "" ? 0 : Look.Wide(number, 34, Look.Title) + 10, left = Math.Max(8, (box.Size.X - 44 - sum - words) / 2);
            Look.Icon(on, sign, new Vector2(left + 16, 147), 32, Menu.Ink);
            int fit = Menu.Letters(text, 23, box.Size.X - left - 52 - sum, Look.Strong);
            // Arabic says "stop the vehicles: 16", with the number behind its words.
            bool behind = Language.Rtl && number != "";
            if (number != "") Look.Plain(on, new Vector2(behind ? left + 54 + Look.Wide(text, fit, Look.Strong) : left + 42, 159), number, 34, Menu.Gold, font: Look.Title);
            Look.Plain(on, new Vector2(left + 44 + (behind ? 0 : sum), 155), text, fit, Menu.Ink, font: Look.Strong);
            Look.Straight(on);
            return;
        }
        Look.Icon(on, sign, new Vector2(78, middle), aim ? 42 : 36, Menu.Ink);
        float x = 108;
        int letters = Menu.Letters(text, 23, RoomOf(on, number), Look.Strong);
        bool after = Language.Rtl && number != "";
        if (number != "")
        {
            Look.Plain(on, new Vector2(after ? x + Look.Wide(text, letters, Look.Strong) + 12 : x, middle + 14), number, 40, Menu.Gold, font: Look.Title);
            if (!after) x += Look.Wide(number, 40, Look.Title) + 12;
        }
        Look.Plain(on, new Vector2(x, middle + 8), text, letters, Menu.Ink, font: Look.Strong);
        Look.Straight(on);
    }

    /// <summary>How wide the words on a plate of the page may be.</summary>
    public static float RoomOf(Control on, string number) => Menu.Tight ? on.Size.X - 24 : on.Size.X - 118 - (number == "" ? 0 : Look.Wide(number, 40, Look.Title) + 12);
}

// In the battle the stars stand below the goal, with what they count now.
public sealed partial class GoalPanel
{
    private const float StarsHigh = 40;
    /// <summary>What stands beside the two stars, for the self-test.</summary>
    public string[] StarsSaid { get; private set; } = [];
    private int[] _counts = [];
    private double[] _since = [];

    /// <summary>What is counted beside a star is smaller in words, "2 of 6", than as "2 / 6".</summary>
    private static int CountSize => Language.Rtl ? 18 : 24;

    /// <summary>How wide the words beside a star may be when this is counted at the end.</summary>
    internal static float RoomOfStar(string said) => (WideBox - 6) / 2 - 56 - (said == "" ? 0 : Wide(said, CountSize, Title));

    /// <summary>The words beside a star: two lines when one would run into the number.</summary>
    internal static string[] LinesOfStar(string text, float room)
    {
        if (Wide(text, Least, Strong) <= room) return [text];
        // The cut that makes the longer line as short as possible. Without spaces, as in Chinese, it may be anywhere.
        int[] cuts = [.. Enumerable.Range(1, text.Length - 2).Where(n => text[n] == ' ')];
        if (cuts.Length == 0) cuts = [.. Enumerable.Range(1, text.Length - 2)];
        return cuts.Select(n => (string[])[text[..n], text[n..].Trim()]).MinBy(two => two.Max(l => Wide(l, Least, Strong)))!;
    }

    /// <summary>What is counted for a star.</summary>
    private static string SaidOf(MissionStar star, int count) => star.Count == MissionCount.Seconds ? Minutes(Math.Max(0, star.Wants - count) * Tide.TicksPerSecond)
        : star.Count == MissionCount.Wounds ? $"{count} / {star.Wants}%" : star.Wants == 0 ? $"{count}" : Of(count, star.Wants); // no text

    private void PaintStars(Snapshot now, Vector2 at)
    {
        if (Battle.Mission is not { Stars: { } stars } || now.Counts.Length != stars.Length) return;
        float wide = (WideBox - 6) / 2;
        StarsSaid = new string[stars.Length];
        // Both say it in letters of the same size.
        int plain = Enumerable.Range(0, stars.Length).Min(n => SaidOf(stars[n], now.Counts[n]) is var said && RoomOfStar(said) - 8 is var room ? LinesOfStar(T(stars[n].Text), RoomOfStar(said)).Min(l => Menu.Letters(l, 17, room, Strong, true)) : 17);
        for (int n = 0; n < stars.Length; n++)
        {
            var box = new Rect2(at.X + n * (wide + 6), at.Y, wide, StarsHigh);
            MissionStar star = stars[n];
            int count = now.Counts[n];
            // One with a most can still be lost until the end: its star is empty until then. One with a least has to be earned.
            bool met = star.IsMet(count), gone = star.Most != null && !met;
            Look.Box(this, box);
            Look.Turn(this, box);
            float middle = box.GetCenter().Y;
            SharpStars.Star(this, new Vector2(box.Position.X + 21, middle), 24, met && star.Most == null, gone ? 0.45f : 1);
            string said = SaidOf(star, count);
            StarsSaid[n] = said;
            // The last one that may be lost is a warning, and each step shines for a moment: nobody watches these two all the time.
            bool last = star.Most is > 0 && count == star.Wants;
            if (_counts.Length != stars.Length) (_counts, _since) = ([.. now.Counts], new double[stars.Length]);
            if (_counts[n] != count) { if (star.Count != MissionCount.Seconds && now.Tick > 2) _since[n] = Clock + 1.6; _counts[n] = count; }
            Color ink = gone ? Bad : last ? Kit.Warning : Ink;
            if (_since[n] > Clock) DrawRect(box.Grow(2), new Color(gone ? Bad : star.Most != null ? Kit.Warning : Gold, (float)Math.Min(1, _since[n] - Clock)), false, 3);
            if (said != "") Plain(this, new Vector2(box.End.X - 14, middle + (CountSize == 24 ? 9 : 6)), said, CountSize, met && star.Most == null ? Gold : ink, HorizontalAlignment.Right, Title);
            if (gone) DrawLine(new Vector2(box.Position.X + 9, middle + 11), new Vector2(box.Position.X + 33, middle - 11), Bad, 3, true);
            string text = T(star.Text); // the same words as on the page before and after
            float room = RoomOfStar(said);
            string[] lines = LinesOfStar(text, room);
            for (int l = 0; l < lines.Length; l++) Plain(this, new Vector2(box.Position.X + 40, middle + (lines.Length == 1 ? 6 : l == 0 ? -3 : 13)), lines[l], Math.Min(plain, lines.Length == 1 ? 17 : 14), ink, font: Strong);
            Straight(this);
        }
    }
}
