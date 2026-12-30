using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Survival: which wave comes, when, what it brings and from which side. While it is there: how many are left. A click on a
/// line shows the place, and the button calls the wave before its time.
/// </summary>
public sealed partial class WavePanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const float Top = 12, WideBox = 430, Row = 46, Head = 62, Button_ = 46;
    private int MostRows => Battle.Now.Wave?.Shared != null ? 6 : 5;

    /// <summary>Where it ends, or 0 when there are no waves.</summary>
    public float Bottom => Battle.Now.Wave is not { } wave ? 0 : Top + Head + Math.Min(MostRows, wave.Groups.Length) * RowHigh + (wave.Groups.Length > MostRows ? 20 : 0) + (wave.Shared == null ? 0 : AheadRow) + (wave.Fights || Battle.Replay != null ? 8 : Button_);
    /// <summary>The button that calls the next wave, for the self-test. Null while one is there.</summary>
    public Rect2? CallKey { get; private set; }
    /// <summary>The flags with which a part of the wave is taken, for the self-test.</summary>
    public IReadOnlyDictionary<int, Rect2> SideKeys => _sides;
    private readonly Dictionary<int, Rect2> _sides = [];
    private const float AheadRow = 58;
    /// <summary>What it says, for the self-test.</summary>
    public IReadOnlyList<string> Said => _said;
    private readonly List<string> _said = [];
    private int? _best;

    protected override void Paint(Snapshot now)
    {
        CallKey = null;
        _said.Clear();
        _sides.Clear();
        if (now.Wave is not { } wave) return;
        _best ??= Battle.Match.IsShared ? SharedBest.Of(Battle.Match) : Record.Best.WavesOf(Records.Book.Matches, Battle.Match.Setup.Map, $"{Battle.Level}", Battle.Match.Players.Length > 2, Battle.Match.UnlimitedMoney);
        var box = new Rect2(16, Top, WideBox, Bottom - Top);
        Box(this, box);
        Turn(this, box);
        Area(box);
        float x = box.Position.X + 20, right = box.End.X - 18, y = box.Position.Y;
        bool soon = !wave.Fights && wave.Ticks < 10 * Tide.TicksPerSecond;
        Color light = wave.Great ? Kit.Warning : Gold;
        string name = wave.Wave <= Survival.Goal
            ? wave.Great ? T($"GREAT WAVE {wave.Wave} OF {Survival.Goal}") : T($"WAVE {wave.Wave} OF {Survival.Goal}")
            : wave.Great ? T($"GREAT WAVE {wave.Wave}") : T($"WAVE {wave.Wave}");
        string time = Minutes(wave.Ticks + Tide.TicksPerSecond - 1);
        Plain(this, new Vector2(x, y + 31), name, Shrunk(name, Kit.Title, right - x - 80, Title), light, font: Title);
        string trial = wave.Shared is { Ahead: [var here, ..] } ? SharedView.NameOf(here.Trial, here.Focus) : "";
        if (trial != "") Plain(this, new Vector2(x, y + 51), trial, Shrunk(trial, Kit.Small, right - x - 110, Strong), Kit.Warning, font: Strong);
        else Plain(this, new Vector2(x, y + 51), _best > 0 ? T($"Best: {_best}") : "", Kit.Small, Quiet, font: Strong);
        string value = wave.Fights ? $"{wave.Left}" : time, about = wave.Fights ? P(wave.Left, $"left, {time}", $"left, {time}") : "";
        Plain(this, new Vector2(right, y + 32), value, Kit.Title, soon && Clock % 1 < 0.5 ? Danger : Ink, HorizontalAlignment.Right, Title);
        Plain(this, new Vector2(right, y + 51), about, Kit.Small, Quiet, HorizontalAlignment.Right, Strong);
        _said.Add($"{name}: {value} {about}".TrimEnd());
        if (Battle.LastOfWave.Any())
        {
            // The last few: a press on the number leads to them, and the small map shows them.
            var few = new Rect2(right - 108, y + 5, 116, Head - 9);
            Part(this, few, new Color(Gold, Hovers(few) ? 0.26f : 0.12f), new Color(Gold, 0.5f + 0.3f * Mathf.Sin((float)Clock * 3)));
            Icon(this, "eye", new Vector2(few.Position.X + 20, y + 24), 24, Gold);
            Button(few, _ => Battle.LookAtTheLast(), new Tip(T("Click to see where."), ""));
        }
        y += Head;
        // The largest parts first, when there are more than the panel has room for.
        WaveGroup[] shown = [.. wave.Groups.OrderByDescending(g => g.Count).Take(MostRows).OrderBy(g => Array.IndexOf(wave.Groups, g))];
        foreach (WaveGroup group in shown)
        {
            if (wave.Shared != null) { PaintPart(wave, group, new Rect2(box.Position.X + 8, y, box.Size.X - 16, RowHigh - 4)); y += RowHigh; continue; }
            var row = new Rect2(box.Position.X + 8, y, box.Size.X - 16, Row - 3);
            Color colour = WaveView.ColourOf(group.Kind);
            Part(this, row, new Color(colour, Hovers(row) ? 0.20f : 0.08f));
            Icon(this, WaveView.IconOf(group.Kind), row.Position + new Vector2(19, row.Size.Y / 2), 24, colour);
            string title = group.Against == Battle.Player ? T($"{WaveView.WordOf(group.Kind)} from the {WaveView.SideOf(group)}") : T($"{WaveView.WordOf(group.Kind)} from the {WaveView.SideOf(group)}, against your ally");
            string[] parts = [.. group.Units.Append(group.Squads).OfType<WavePart>().Select(u => T(Battle.Match.World.Types[u.Type].Name) is var name && Language.IsEnglish ? $"{u.Count} {name}" : $"{name} ×{u.Count}")];
            string units = string.Join(T(", ", "list"), parts);
            if (group.Squads != null) units = T($"{units} on board");
            float room = right - row.Position.X - 42;
            int size = Kit.Small, small = Kit.Small;
            while (size > Least && Wide(title, size, Strong) > room - 30) size--;
            while (small > Least && Wide(units, small) > room) small--;
            Plain(this, new Vector2(row.Position.X + 40, y + 18), title, size, Ink, font: Strong);
            Plain(this, new Vector2(right, y + 18), $"{group.Count}", Kit.Small, colour, HorizontalAlignment.Right, Title);
            Plain(this, new Vector2(row.Position.X + 40, y + 37), Shortened(units, parts, small, room), small, Kit.Quiet);
            _said.Add($"{title}: {units}");
            Vector2 place = new Vector2(Map.CentreX(group.From), Map.CentreY(group.From)) / 1000;
            Button(row, _ => Battle.LookAt(place), new Tip(title, $"{units}. {T("Click to see where.")}"));
            y += Row;
        }
        if (wave.Groups.Length > MostRows)
        {
            Plain(this, new Vector2(x, y + 14), P(wave.Groups.Length - MostRows, $"+{wave.Groups.Length - MostRows} smaller group", $"+{wave.Groups.Length - MostRows} smaller groups"), Kit.Small, Quiet, font: Strong);
            y += 20;
        }
        if (wave.Shared is { } plan)
        {
            PaintAhead(plan, new Rect2(box.Position.X + 8, y + 2, box.Size.X - 16, AheadRow - 6));
            y += AheadRow;
        }
        if (wave.Fights || Battle.Replay != null) return;
        var key = new Rect2(box.Position.X + 8, y + 1, box.Size.X - 16, 36);
        CallKey = key;
        bool ready = Battle.IsReady(Battle.Player);
        KeyBox(this, key, Hovers(key), ready);
        string cap = Keys.Short(Act.NextWave), reward = Battle.Match.UnlimitedMoney ? T($"repairs {wave.Reward}%") : T($"+{wave.Reward:N0} money");
        float after = Cap(this, key.Position + new Vector2(10, 6), cap, most: 90);
        string start = wave.Shared is { Waits: true } ? T("AT HIGH WATER") : T("START NOW");
        int[] persons = wave.Shared == null ? [] : SharedView.PlayersOf(wave.Shared.Persons);
        float dots = persons.Length > 1 ? persons.Length * 20 + 6 : 0;
        Plain(this, key.Position + new Vector2(20 + after, 25), start, Shrunk(start, Kit.Small, right - key.Position.X - after - 34 - dots - Wide(reward, Kit.Small, Strong), Title), Ink, font: Title);
        // Who wants it too: full when he does.
        for (int n = 0; dots > 0 && n < persons.Length; n++)
        {
            var dot = new Vector2(right - 4 - Wide(reward, Kit.Small, Strong) - dots + n * 20, key.GetCenter().Y);
            DrawCircle(dot, 8, Dark, true, -1, true);
            if (Battle.IsReady(persons[n])) { DrawCircle(dot, 6.5f, Sides.ColourOf(persons[n]), true, -1, true); Icon(this, "check", dot, 11, Dark); }
            else DrawArc(dot, 6, 0, Mathf.Tau, 24, Sides.ColourOf(persons[n]), 2, true);
        }
        Plain(this, new Vector2(right - 4, key.Position.Y + 24), reward, Kit.Small, Ink, HorizontalAlignment.Right, Strong);
        Button(key, _ => Battle.CallWave(), new Tip(T("Call the wave now"), Battle.Match.UnlimitedMoney
            ? T("Starts now. Repairs everything 1% for each second left.")
            : T("Starts now. You get money for the time left.")));
    }

    /// <param name="parts">The same without the last word. The last ones are left out until the rest fits.</param>
    private static string Shortened(string text, string[] parts, int size, float room)
    {
        if (Wide(text, size) <= room) return text;
        for (int n = parts.Length - 1; n > 0 && Wide(text + " ...", size) > room; n--) text = string.Join(T(", ", "list"), parts[..n]);
        return text + " ...";
    }
}
