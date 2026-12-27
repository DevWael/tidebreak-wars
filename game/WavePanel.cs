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
    private const float Top = 12, WideBox = 430, Row = 42, Head = 62, Button_ = 46;
    private const int MostRows = 5;

    /// <summary>Where it ends, or 0 when there are no waves.</summary>
    public float Bottom => Battle.Now.Wave is not { } wave ? 0 : Top + Head + Math.Min(MostRows, wave.Groups.Length) * Row + (wave.Groups.Length > MostRows ? 20 : 0) + (wave.Fights ? 8 : Button_);
    /// <summary>The button that calls the next wave, for the self-test. Null while one is there.</summary>
    public Rect2? CallKey { get; private set; }
    /// <summary>What it says, for the self-test.</summary>
    public IReadOnlyList<string> Said => _said;
    private readonly List<string> _said = [];
    private int? _best;

    protected override void Paint(Snapshot now)
    {
        CallKey = null;
        _said.Clear();
        if (now.Wave is not { } wave) return;
        _best ??= Record.Best.WavesOf(Records.Book.Matches, Battle.Match.Setup.Map, $"{Battle.Level}", Battle.Match.Players.Length > 2, Battle.Match.UnlimitedMoney);
        var box = new Rect2(16, Top, WideBox, Bottom - Top);
        Box(this, box);
        Turn(this, box);
        Area(box);
        float x = box.Position.X + 20, right = box.End.X - 18, y = box.Position.Y;
        bool soon = !wave.Fights && wave.Ticks < 10 * Tide.TicksPerSecond;
        Color light = wave.Great ? new Color("ff9a86") : Gold;
        string name = $"{(wave.Great ? "GREAT WAVE" : "WAVE")} {wave.Wave}{(wave.Wave <= Survival.Goal ? $" OF {Survival.Goal}" : "")}", time = Minutes(wave.Ticks + Tide.TicksPerSecond - 1);
        Plain(this, new Vector2(x, y + 31), name, 26, light, font: Title);
        Plain(this, new Vector2(x, y + 51), $"{wave.Survived} survived{(_best > 0 ? $". Your best here: {_best}" : "")}", 15, Quiet, font: Strong);
        string value = wave.Fights ? $"{wave.Left}" : time, about = wave.Fights ? $"left, over in {time}" : "until it comes";
        Plain(this, new Vector2(right, y + 32), value, 30, soon && Clock % 1 < 0.5 ? Danger : Ink, HorizontalAlignment.Right, Title);
        Plain(this, new Vector2(right, y + 51), about, 15, Quiet, HorizontalAlignment.Right, Strong);
        _said.Add($"{name}: {value} {about}");
        y += Head;
        // The largest parts first, when there are more than the panel has room for.
        WaveGroup[] shown = [.. wave.Groups.OrderByDescending(g => g.Count).Take(MostRows).OrderBy(g => Array.IndexOf(wave.Groups, g))];
        foreach (WaveGroup group in shown)
        {
            var row = new Rect2(box.Position.X + 8, y, box.Size.X - 16, Row - 3);
            Color colour = WaveView.ColourOf(group.Kind);
            Part(this, row, new Color(colour, Hovers(row) ? 0.20f : 0.08f));
            Icon(this, WaveView.IconOf(group.Kind), row.Position + new Vector2(19, row.Size.Y / 2), 24, colour);
            string against = group.Against == Battle.Player ? "" : ", against your friend", title = $"{WaveView.WordOf(group.Kind)} from the {WaveView.SideOf(group)}{against}";
            string units = string.Join(", ", group.Units.Append(group.Squads).OfType<WavePart>().Select(u => $"{u.Count} {Battle.Match.World.Types[u.Type].Name}")) + (group.Squads != null ? " on board" : "");
            float room = right - row.Position.X - 42;
            int size = 18, small = 15;
            while (size > Least && Wide(title, size, Strong) > room - 30) size--;
            while (small > Least && Wide(units, small) > room) small--;
            Plain(this, new Vector2(row.Position.X + 40, y + 17), title, size, Ink, font: Strong);
            Plain(this, new Vector2(right, y + 17), $"{group.Count}", 18, colour, HorizontalAlignment.Right, Title);
            Plain(this, new Vector2(row.Position.X + 40, y + 34), Shortened(units, small, room), small, new Color("c9dae2"));
            _said.Add($"{title}: {units}");
            Vector2 place = new Vector2(Map.CentreX(group.From), Map.CentreY(group.From)) / 1000;
            Button(row, _ => Battle.LookAt(place), new Tip(title, $"{units}. A click shows where they start. The arrows on the small map show it too."));
            y += Row;
        }
        if (wave.Groups.Length > MostRows)
        {
            Plain(this, new Vector2(x, y + 14), $"and {wave.Groups.Length - MostRows} smaller parts from other sides", 15, Quiet, font: Strong);
            y += 20;
        }
        if (wave.Fights) return;
        var key = new Rect2(box.Position.X + 8, y + 1, box.Size.X - 16, 36);
        CallKey = key;
        KeyBox(this, key, Hovers(key));
        string cap = Keys.Short(Act.NextWave), reward = Battle.Match.UnlimitedMoney ? $"repairs {wave.Reward}%" : $"+{wave.Reward:N0} brine-fire";
        float after = Cap(this, key.Position + new Vector2(10, 6), cap, most: 90);
        Plain(this, key.Position + new Vector2(20 + after, 25), "CALL IT NOW", 19, Ink, font: Title);
        Plain(this, new Vector2(right - 4, key.Position.Y + 24), reward, 17, Gold, HorizontalAlignment.Right, Strong);
        Button(key, _ => Battle.CallWave(), new Tip("Call the wave now", Battle.Match.UnlimitedMoney
            ? "It comes at once. For each second that you give away, everything you have is repaired by one percent."
            : "It comes at once, and you are paid for each second that you give away. Later waves pay more."));
    }

    private static string Shortened(string text, int size, float room)
    {
        if (Wide(text, size) <= room) return text;
        while (text.Contains(',') && Wide(text + " ...", size) > room) text = text[..text.LastIndexOf(',')];
        return text + " ...";
    }
}
