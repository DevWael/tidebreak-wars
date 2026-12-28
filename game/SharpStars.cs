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
            if (number != "") Look.Plain(on, new Vector2(left + 42, 159), number, 34, Menu.Gold, font: Look.Title);
            Look.Plain(on, new Vector2(left + 44 + sum, 155), text, Menu.Letters(text, 23, box.Size.X - left - 52 - sum, Look.Strong), Menu.Ink, font: Look.Strong);
            Look.Straight(on);
            return;
        }
        Look.Icon(on, sign, new Vector2(78, middle), aim ? 42 : 36, Menu.Ink);
        float x = 108;
        if (number != "")
        {
            Look.Plain(on, new Vector2(x, middle + 14), number, 40, Menu.Gold, font: Look.Title);
            x += Look.Wide(number, 40, Look.Title) + 12;
        }
        Look.Plain(on, new Vector2(x, middle + 8), text, Menu.Letters(text, 23, RoomOf(on, number), Look.Strong), Menu.Ink, font: Look.Strong);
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

    private void PaintStars(Snapshot now, Vector2 at)
    {
        if (Battle.Mission is not { Stars: { } stars } || now.Counts.Length != stars.Length) return;
        const float key = 66;
        float wide = (WideBox - key - 12) / 2;
        StarsSaid = new string[stars.Length];
        for (int n = 0; n < stars.Length; n++)
        {
            var box = new Rect2(at.X + n * (wide + 6), at.Y, wide, StarsHigh);
            MissionStar star = stars[n];
            int count = now.Counts[n];
            // One with a most is there until it is lost. One with a least has to be earned.
            bool met = star.IsMet(count), gone = star.Most != null && !met;
            Look.Box(this, box);
            Look.Turn(this, box);
            float middle = box.GetCenter().Y;
            SharpStars.Star(this, new Vector2(box.Position.X + 21, middle), 24, met, gone ? 0.45f : 1);
            Icon(this, star.Sign, new Vector2(box.Position.X + 54, middle), 24, gone ? Bad : Ink);
            string said = star.Count == MissionCount.Seconds ? Minutes(Math.Max(0, star.Wants - count) * Tide.TicksPerSecond) : star.Wants == 0 ? $"{count}" : $"{count} / {star.Wants}"; // no text
            if (star.Count == MissionCount.Wounds) said = $"{count}% / {star.Wants}%"; // no text
            StarsSaid[n] = said;
            if (said != "") Plain(this, new Vector2(box.End.X - 14, middle + 9), said, 24, gone ? Bad : met ? Gold : Ink, HorizontalAlignment.Right, Title);
            Straight(this);
        }
        // One key, or a click, and everything begins anew.
        if (!Battle.CanRetry) return;
        var again = new Rect2(at.X + WideBox - key, at.Y, key, StarsHigh);
        Box(this, again);
        Icon(this, "again", again.Position + new Vector2(21, StarsHigh / 2), 24, Ink); // no text
        Plain(this, again.Position + new Vector2(key - 18, StarsHigh / 2 + 8), Keys.Short(Act.Support), 21, Gold, HorizontalAlignment.Center, Strong);
        Button(again, _ => Battle.Do(Act.Support), new Tip(T("Start again"), "", Act.Support));
    }
}
