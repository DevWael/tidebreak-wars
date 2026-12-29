using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>How a race stands: the clock that runs down, and everybody with his flag, his stars and his time, the best one first. The same list lies in the battle, on the result and at the table.</summary>
internal static class RaceList
{
    public const float Row = 32, HeadHigh = 44;
    private const float Star = 17, TimeWide = 56;

    public static Vector2 SizeOf(Race race) => new(Math.Clamp(race.List.Select(r => Wide(r.Name, Kit.Small, Strong)).DefaultIfEmpty().Max(), 60, 170) + 58 + 3 * (Star + 3) + TimeWide + 26, HeadHigh + race.List.Length * Row + 6);

    /// <summary>Minutes and seconds of what is left. The last second is one until it is over.</summary>
    public static string Left(int ms) => (ms + 999) / 1000 is var seconds ? $"{seconds / 60}:{seconds % 60:00}" : ""; // no text

    /// <summary>The colour of the clock: red in the last half minute, and quiet while it still waits.</summary>
    public static Color ColourOf(Race race, int left) => !race.Runs ? Quiet : left < 30_000 ? Danger : Gold;

    public static void Draw(CanvasItem on, Rect2 box, Session session)
    {
        if (session.Race is not { } race) return;
        Color clock = ColourOf(race, session.RaceLeft);
        float line = box.Position.Y + HeadHigh / 2 + 2;
        Icon(on, "clock", new Vector2(box.Position.X + 26, line), 24, clock);
        Plain(on, new Vector2(box.Position.X + 46, line + 10), Left(session.RaceLeft), Kit.Title, clock, font: Title);
        on.DrawLine(new Vector2(box.Position.X + 12, box.Position.Y + HeadHigh), new Vector2(box.End.X - 12, box.Position.Y + HeadHigh), Line, 1);
        float y = box.Position.Y + HeadHigh + 3 + Row / 2;
        foreach (Racer racer in race.Ranked)
        {
            float strength = racer.Here ? 1 : 0.4f;
            var flag = new Rect2(box.Position.X + 14, y - 9, 28, 18);
            Color colour = racer.Colour >= 0 ? Sides.Shade(racer.Colour) : Quiet;
            if (Nation.Find(racer.Country) is { } nation) Unmirrored(on, nation.Flag, flag, new Color(1, 1, 1, strength));
            on.DrawRect(flag, new Color(colour, strength), false, 2.4f);
            bool me = racer.Key == Identity.Passport.Print;
            float end = box.End.X - 14, stars = end - TimeWide - Star / 2, room = stars - 2 * (Star + 3) - Star - flag.End.X - 10;
            Plain(on, new Vector2(flag.End.X + 9, y + 7), racer.Name, Menu.Letters(racer.Name, Kit.Small, room, Strong), new Color(me ? Ink : Quiet, strength), font: Strong);
            for (int n = 0; n < 3; n++) SharpStars.Star(on, new Vector2(stars - (2 - n) * (Star + 3), y), Star, n < racer.Stars, strength);
            if (racer.Stars > 0) Plain(on, new Vector2(end, y + 7), Left(racer.Seconds * 1000), Kit.Text, new Color(me ? Ink : Quiet, strength), HorizontalAlignment.Right, Title);
            else if (racer is { Here: true, State: RacerState.Loads }) Icon(on, "wait", new Vector2(end - 10, y), 16, Quiet);
            y += Row;
        }
    }
}

/// <summary>In a battle of a race: the list below the goal and its stars.</summary>
public sealed partial class RacePanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    /// <summary>Where it lies, for the self-test.</summary>
    public Rect2? Panel { get; private set; }

    protected override void Paint(Snapshot now)
    {
        Panel = null;
        if (Battle.Race is not { Race: { } race } session) return;
        var box = new Rect2(new Vector2(16, Hud.LeftBottom + 10), RaceList.SizeOf(race));
        Panel = box;
        Box(this, box);
        Turn(this, box);
        Area(box);
        RaceList.Draw(this, box, session);
        Straight(this);
    }
}

/// <summary>The same list on the result of a try.</summary>
internal sealed partial class RaceBoard(Session session) : Control
{
    public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);

    public override void _Process(double delta)
    {
        if (session.Race is { } race && CustomMinimumSize != RaceList.SizeOf(race)) CustomMinimumSize = RaceList.SizeOf(race);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Look.Turn(this);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.012f, 0.035f, 0.055f, 0.88f));
        DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1), new Color(Brass, 0.7f), false, 1.5f);
        RaceList.Draw(this, new Rect2(Vector2.Zero, Size), session);
        Look.Straight(this);
    }
}
