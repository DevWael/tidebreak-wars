using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Below a replay, in the place of everything that gives orders: standing still, the speed, whose sight is shown, and the
/// line of the time with the important moments. A click on the line goes there.
/// </summary>
public sealed partial class ReplayBar(Hud hud, Showing show) : HudPart(hud)
{
    private const float High = 104, Most = 1240, Key = 36, Edge = 26, Before = 4 * Tide.TicksPerSecond; // a moment is shown from a little before it
    private static readonly int Close = 22; // points between two marks that stand as one

    public static HudPart[] For(Hud hud) => hud.Battle.Replay is { } show ? [new ReplayBar(hud, show)] : [];

    /// <summary>What a replay still shows. All else gives orders, or helps with them.</summary>
    public static bool Stays(HudPart part) => part is ReplayBar or GoalMarks or IslePanel or UnitBars or VentLabels or PlaceLabels or HouseLabels or TransportLabels or TideClock or WeatherSign or DaySign or WildSign or HarbourPanel or PowerPanel or ScorePanel or WavePanel or GoalPanel or SteelConsole or Minimap or ViewFrame or Messages or Tooltip;

    /// <summary>The line on the screen, for the self-test.</summary>
    public Rect2 Line { get; private set; }
    public Rect2 PauseBox { get; private set; }
    public Rect2 BackBox { get; private set; }
    public Rect2 PhotoBox { get; private set; }
    /// <summary>The buttons for the sight, by team. -1 is all.</summary>
    public IReadOnlyDictionary<int, Rect2> EyeBoxes => _eyes;
    private readonly Dictionary<int, Rect2> _eyes = [];
    /// <summary>The marks on the line and what they say.</summary>
    public IReadOnlyList<(Rect2 Box, string Text)> Shown => _marks;
    private readonly List<(Rect2 Box, string Text)> _marks = [];

    private int Last => Math.Max(1, show.Ticks);

    /// <summary>What a place of the line stands for. From right to left the match begins at the right.</summary>
    private float PartAt(Vector2 mouse)
    {
        float part = Mathf.Clamp((mouse.X - Line.Position.X) / Line.Size.X, 0, 1);
        return Language.Rtl ? 1 - part : part;
    }

    public override void _Input(InputEvent input)
    {
        if (show.Pulled == null || Battle.Paused) return;
        if (input is InputEventMouseMotion motion) show.Pulled = PartAt(motion.Position);
        else if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } up)
        {
            show.Pulled = null;
            show.JumpTo((int)(PartAt(up.Position) * Last));
        }
        else return;
        GetViewport().SetInputAsHandled();
    }

    protected override void Paint(Snapshot now)
    {
        float wide = Math.Min(Most, Size.X - 32);
        var box = new Rect2((Size.X - wide) / 2, Size.Y - High - 14, wide, High);
        Box(this, box);
        Area(box);
        Turn(this, box);
        float y = box.Position.Y + 14, x = box.Position.X + Edge - 6;
        BackBox = Push(ref x, "back", new Tip(T("Back"), ""), show.Leave);
        x += 12;
        PauseBox = Push(ref x, Battle.Frozen ? "play" : "pause", new Tip(Battle.AtEnd ? T("From the start") : Battle.Frozen ? T("Go on") : T("Pause", "match"), "", Act.Freeze), () => Battle.Do(Act.Freeze), Battle.Frozen);
        x += 12;
        Push(ref x, "minus", new Tip(Keys.Of(Act.Slower).Name, "", Act.Slower), () => Battle.Do(Act.Slower), works: Battle.SpeedStep > 0);
        Plain(this, new Vector2(x + 26, y + 26), $"×{Battle.Speed:0.##}", Kit.Text, Battle.Speed == 1 ? Ink : Gold, HorizontalAlignment.Center, Strong);
        x += 56;
        Push(ref x, "plus", new Tip(Keys.Of(Act.Faster).Name, "", Act.Faster), () => Battle.Do(Act.Faster), works: Battle.SpeedStep < Battle.Speeds.Length - 1);

        x += 12;
        PhotoBox = Push(ref x, "camera", new Tip(T("Photo mode"), "", Act.Photo), () => Battle.Do(Act.Photo));

        bool going = show.Pulled != null || show.Target >= 0;
        int there = show.Pulled is { } wanted ? (int)(wanted * Last) : show.Target >= 0 ? show.Target : now.Tick;
        Plain(this, new Vector2(x + 18, y + 27), Minutes(there), Kit.Title, going ? Gold : Ink, font: Title);
        string whole = Language.Rtl ? $"{Minutes(show.Ticks)} /" : $"/ {Minutes(show.Ticks)}";
        Plain(this, new Vector2(x + 26 + Wide(Minutes(Math.Max(there, Last)), Kit.Title, Title), y + 27), whole, Kit.Small, Quiet, font: Title);
        if (show.Target >= 0 && show.Pulled == null) Spin(new Vector2(x + 130 + Wide(whole, Kit.Small, Title), y + 19));

        if (show.Timeline.Wrong != null) Plain(this, new Vector2(x + 150 + Wide(whole, Kit.Small, Title), y + 26), T("The rest cannot be shown."), Kit.Small, Look.Danger);
        PaintEyes(new Vector2(box.End.X - Edge + 6, y));
        PaintLine(box, there);

        Rect2 Push(ref float x, string icon, Tip tip, Action act, bool lit = false, bool works = true)
        {
            var key = new Rect2(x, y, Key, Key);
            KeyBox(this, key, Hovers(key), lit, works);
            Icon(this, icon, key.GetCenter(), 19, new Color(Ink, works ? 1 : 0.3f));
            Button(key, _ => { if (works) { Main.Click(); act(); } }, tip);
            x += Key + 5;
            return Seen(key);
        }
    }

    private void Spin(Vector2 at) => DrawArc(at, 9, (float)Clock * 5, (float)Clock * 5 + 4.2f, 20, Gold, 2.6f, true);

    // From the right: each team with its sign, then the open eye for everything.
    private void PaintEyes(Vector2 corner)
    {
        _eyes.Clear();
        float x = corner.X;
        foreach (int side in Enumerable.Range(-1, Sides.Count + 1).Where(s => show.OnlyOwn ? s == show.Eyes : s < 0 || Sides.PlayersOf(s).Length > 0).OrderByDescending(s => s))
        {
            string text = side < 0 ? T("All", "sight") : "";
            float wide = side < 0 ? Wide(text, Kit.Small, Strong) + 50 : Key + 6;
            var key = new Rect2(x - wide, corner.Y, wide, Key);
            bool lit = show.Eyes == side;
            KeyBox(this, key, Hovers(key), lit);
            if (side < 0)
            {
                Icon(this, "eye", key.Position + new Vector2(21, Key / 2), 21, Ink);
                Plain(this, key.Position + new Vector2(37, 25), text, Kit.Small, Ink, font: Strong);
            }
            else Sides.Draw(this, key.GetCenter(), 9.5f, side);
            Button(key, _ => { Main.Click(); Battle.SeeAs(side); }, new Tip(side < 0 ? T("See everything") : T($"See what {Named(side)} sees"), ""));
            _eyes[side] = Seen(key);
            x -= wide + 5;
        }
    }

    /// <summary>Everybody is a stranger here, also the own team.</summary>
    private static string Named(int side) => Sides.FullName(side);

    private void PaintLine(Rect2 box, int there)
    {
        var line = new Rect2(box.Position.X + Edge, box.End.Y - 32, box.Size.X - 2 * Edge, 10);
        Line = Seen(line);
        float At(double tick) => line.Position.X + line.Size.X * (float)Math.Clamp(tick / Last, 0, 1);
        DrawRect(line, new Color(0, 0, 0, 0.55f));
        DrawRect(line with { Size = new Vector2(At(Math.Max(0, show.Timeline.Reached)) - line.Position.X, line.Size.Y) }, new Color(1, 1, 1, 0.16f)); // to here a jump is quick
        DrawRect(line with { Size = new Vector2(At(there) - line.Position.X, line.Size.Y) }, new Color(Menu.Sea, 0.75f));
        DrawRect(line, new Color(Look.Line, 0.6f), false, 1);
        // The whole height around the line takes the click, so nobody has to aim.
        Button(new Rect2(line.Position.X - 8, line.Position.Y - 12, line.Size.X + 16, 36), press => { if (press.ButtonIndex == MouseButton.Left) show.Pulled = PartAt(press.Position); });
        PaintMarks(line, At);
        var handle = new Vector2(At(there), line.GetCenter().Y);
        // On a mark the handle is a ring around it, so that one still sees what happens there: at the end of a match it always stands on one.
        if (_marks.Any(m => Math.Abs(m.Box.GetCenter().X - Seen(new Rect2(handle, Vector2.Zero)).Position.X) < 14)) DrawArc(handle, 16, 0, Mathf.Tau, 40, going() ? Gold : Ink, 3.5f, true);
        else
        {
            DrawCircle(handle, 10, Dark, true, -1, true);
            DrawCircle(handle, 7, going() ? Gold : Ink, true, -1, true);
        }

        bool going() => show.Pulled != null || show.Target >= 0;
    }

    private void PaintMarks(Rect2 line, Func<double, float> at)
    {
        _marks.Clear();
        List<Highlight> moments = show.Tape.Chronicle.Highlights;
        for (int n = 0; n < moments.Count;)
        {
            int first = n;
            while (++n < moments.Count && at(moments[n].Tick) - at(moments[first].Tick) < Close) ;
            Highlight[] group = [.. moments[first..n].Where(m => m.Tick <= show.Ticks)];
            if (group.Length == 0) break;
            Highlight top = group.MaxBy(m => (m.Kind, -m.Tick));
            var middle = new Vector2(at(top.Tick), line.GetCenter().Y);
            var mark = new Rect2(middle - new Vector2(12, 12), new Vector2(24, 24));
            Color colour = top.Kind == HighlightKind.TeamOut ? Sides.Colour(top.Player) : Sides.ColourOf(top.Player);
            bool hot = Hovers(mark);
            DrawCircle(middle, hot ? 14 : 12, Dark, true, -1, true);
            DrawCircle(middle, hot ? 12.5f : 10.5f, colour, true, -1, true);
            Icon(this, IconOf(top), middle, 15, colour.Luminance > 0.35f ? Dark : Ink);
            string text = string.Join("\n", group.Take(6).Select(m => $"{Minutes(m.Tick)}  {Say(m)}")); // no text
            _marks.Add((Seen(mark), text));
            Button(mark, press =>
            {
                if (press.ButtonIndex != MouseButton.Left) return;
                Main.Click();
                Battle.LookAt(top);
                show.JumpTo((int)Math.Max(0, group[0].Tick - Before));
            }, group.Length == 1 ? new Tip(Say(top), "") : new Tip(P(group.Length, $"{group.Length} event", $"{group.Length} events"), text));
        }
    }

    private string IconOf(Highlight moment) => moment.Kind switch
    {
        HighlightKind.FirstFight => "fight", HighlightKind.MainLost => "base", HighlightKind.Strike => Weapon(moment) is { } type && Power.Of(type) is { Nuclear: false } power ? power.Id : "nuclear", _ => "lost",
    };

    private UnitType? Weapon(Highlight moment) => moment.What >= 0 && moment.What < Battle.Match.World.Types.Count ? Battle.Match.World.Types[moment.What] : null;

    private string Say(Highlight moment) => moment.Kind switch
    {
        HighlightKind.FirstFight => T("First fight"),
        HighlightKind.MainLost => T($"{Sides.PlayerName(moment.Player)} loses its main building"),
        HighlightKind.Strike => $"{Sides.PlayerName(moment.Player)}: {T(Weapon(moment)?.Name ?? "")}",
        HighlightKind.TeamOut => T($"{Named(moment.Player)} is defeated"),
        _ => T($"{Sides.PlayerName(moment.Player)} is defeated"),
    };
}
