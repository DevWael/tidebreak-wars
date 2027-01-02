using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The goal of a mission: a few words at the upper left, and a mark on the ground and on the small map. A click shows the
/// place. When the goal is money or the sea, the panel says how far that is.
/// </summary>
public sealed partial class GoalPanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const float Top = 12, WideBox = 430, Plain_ = 58, Longer = 84;

    /// <summary>Where it ends, or 0 without a goal.</summary>
    public float Bottom => Battle.Now.Duty is { } goal ? Top + (goal.Money > 0 ? Longer : Plain_) + (Battle.Mission?.IsSharp == true ? StarsHigh + 6 : 0) + (Shared(Battle.Now) != null ? Lower + 5 : 0) : Shared(Battle.Now) != null ? Top + Lower : 0;
    /// <summary>The panel as it is drawn now, and what it says, for the self-test.</summary>
    public Rect2? Panel { get; private set; }
    public string Said { get; private set; } = "";
    /// <summary>Whether the mark on the ground is in the picture.</summary>
    public bool Marked => Hud.Part<GoalMarks>().Marked;

    protected override void Paint(Snapshot now)
    {
        (Panel, Said, FriendRow, SaidOfFriend) = (null, "", null, "");
        if (now.Winner >= 0) return;
        if (now.Duty is not { } goal) { if (Shared(now) is { } only) PaintFriend(only, Top); return; }
        var box = new Rect2(16, Top, WideBox, goal.Money > 0 ? Longer : Plain_);
        Panel = box;
        // A new goal shines for a moment: nobody has to look for it.
        float fresh = Mathf.Clamp(1 - (now.Tick - goal.Since) / (4f * Tide.TicksPerSecond), 0, 1);
        Box(this, box);
        if (fresh > 0) DrawRect(box.Grow(3), new Color(Gold, fresh * (0.6f + 0.4f * Mathf.Sin((float)Clock * 9))), false, 3);
        Turn(this, box);
        Icon(this, Battle.Mission?.Aim?.Sign ?? "attack", box.Position + new Vector2(30, 29), 30, Gold);
        string left = goal.Ticks is > 0 and < SeaClock.Never ? Minutes(goal.Ticks + Tide.TicksPerSecond - 1) : "", text = T(goal.Text);
        if (goal.Need > 0) left = Of(Math.Min(goal.There, goal.Need), goal.Need);
        float room = WideBox - 74 - (left == "" ? 0 : Wide(left, Kit.Title, Title) + 14);
        int size = Kit.Text;
        while (size > Least && Wide(text, size, Title) > room) size--;
        Plain(this, box.Position + new Vector2(54, 38), text, size, Ink, font: Title);
        if (left != "") Plain(this, new Vector2(box.End.X - 18, box.Position.Y + 39), left, Kit.Title, goal.Need == 0 && goal.Ticks < 10 * Tide.TicksPerSecond && Clock % 1 < 0.5 ? Danger : Gold, HorizontalAlignment.Right, Title);
        Said = left == "" ? text : $"{text}: {left}";
        if (goal.Money > 0)
        {
            var bar = new Rect2(box.Position + new Vector2(54, 54), new Vector2(WideBox - 226, 12));
            Bar(this, bar, Math.Min(1, goal.Have / (float)goal.Money), Gold);
            string sum = $"{Math.Min(goal.Have, goal.Money):N0} / {goal.Money:N0}";
            Plain(this, new Vector2(box.End.X - 18, bar.End.Y + 3), sum, Kit.Small, Gold, HorizontalAlignment.Right, Strong);
            Said += $" {sum}";
        }
        PaintWard(goal, box);
        Straight(this);
        PaintStars(now, new Vector2(box.Position.X, box.End.Y + 6));
        if (Shared(now) is { } other) PaintFriend(other, box.End.Y + 5);
        // Somebody has to be brought there. Until he is on his way the mark stands over him, and a click takes him.
        if (Waits(now, goal)) Button(box, _ => { Battle.SelectWith(goal.Ward); Battle.LookAtSelected(); });
        else if (goal.Place is { } at) Button(box, _ => Battle.LookAt(new Vector2(at.X, at.Z))); else Area(box);
    }

    // How well whoever one has to protect is: he may stand far outside the picture. Not before something has happened to him.
    private (int Goal, float Well, double At) _ward = (-1, 1, -9);
    private void PaintWard(GoalView goal, Rect2 box)
    {
        if (_ward.Goal != goal.Number) _ward = (goal.Number, goal.Well, -9);
        else if (goal.Well != _ward.Well) _ward = (goal.Number, goal.Well, goal.Well < _ward.Well ? Clock : _ward.At);
        if (goal.Well > 0.99f) return;
        bool hit = Clock - _ward.At < 2;
        var bar = new Rect2(box.Position.X + 54, box.Position.Y + 47, WideBox - 72, 5);
        Bar(this, bar, goal.Well, hit && Clock % 0.5 < 0.25 ? Ink : goal.Well > 0.6f ? Good : goal.Well > 0.3f ? Gold : Danger);
    }

    internal bool Waits(Snapshot now, GoalView goal) => goal.Ward >= 0 && now.Alive[goal.Ward] && !now.Moving[goal.Ward] && !Battle.Selected.Contains(goal.Ward);

    private const float Lower = 34;
    /// <summary>What the friend has to do, when it is not the same, and what the row says for the self-test.</summary>
    private static GoalView? Shared(Snapshot now) => now.FriendDuty is { } other && other.Number != now.Duty?.Number ? other : null;
    public string SaidOfFriend { get; private set; } = "";
    public Rect2? FriendRow { get; private set; }

    // Below the own goal: the flag of the friend, what he has to do and how long. A click shows the place.
    private void PaintFriend(GoalView goal, float top)
    {
        int friend = Battle.Match.FriendOf(Battle.Player);
        var box = new Rect2(16, top, WideBox, Lower);
        FriendRow = box;
        Box(this, box);
        Turn(this, box);
        Color colour = Sides.ColourOf(friend);
        var flag = new Rect2(box.Position.X + 16, box.GetCenter().Y - 9, 28, 18);
        if (Sides.NationOf(friend) is { } nation) Look.Unmirrored(this, nation.Flag, flag, Colors.White);
        DrawRect(flag, colour, false, 2);
        string left = goal.Ticks is > 0 and < SeaClock.Never ? Minutes(goal.Ticks + Tide.TicksPerSecond - 1) : "", text = T(goal.Text);
        if (goal.Need > 0) left = Of(Math.Min(goal.There, goal.Need), goal.Need);
        Plain(this, new Vector2(flag.End.X + 12, box.Position.Y + 23), text, Menu.Letters(text, Kit.Small, WideBox - 84 - (left == "" ? 0 : Wide(left, Kit.Small, Strong) + 10), Strong), Sides.Ink(colour), font: Strong);
        if (left != "") Plain(this, new Vector2(box.End.X - 18, box.Position.Y + 23), left, Kit.Small, Quiet, HorizontalAlignment.Right, Strong);
        SaidOfFriend = left == "" ? text : $"{text}: {left}";
        Straight(this);
        if (goal.Place is { } at) Button(box, _ => Battle.LookAt(new Vector2(at.X, at.Z))); else Area(box);
    }

    internal static void Arrow(CanvasItem on, Vector2 tip, Vector2 way, float size, Color? colour = null)
    {
        Vector2 across = way.Orthogonal() * size * 0.85f, back = tip - way * size * 1.4f;
        Vector2[] corners = [tip, back + across, tip - way * size * 0.95f, back - across];
        on.DrawPolyline([.. corners, corners[0], corners[1]], new Color(Dark, 0.85f), 6, true);
        on.DrawColoredPolygon([corners[0], corners[1], corners[2]], colour ?? Gold);
        on.DrawColoredPolygon([corners[0], corners[2], corners[3]], (colour ?? Gold).Darkened(0.18f));
    }

    /// <summary>The same mark for a map.</summary>
    internal static void Mark(CanvasItem on, Vector2 at, float size, double clock)
    {
        float part = (float)(clock * 0.7 % 1);
        on.DrawArc(at, size * (0.5f + 1.1f * part), 0, Mathf.Tau, 28, new Color(Gold, 1 - part), 2.4f, true);
        on.DrawCircle(at, size * 0.5f, new Color(Dark, 0.9f), true, -1, true);
        on.DrawCircle(at, size * 0.34f, Gold, true, -1, true);
    }
}
