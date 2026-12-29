using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The tide clock at the top: the phase of the sea, the time to the next one, and how high the water stands through the whole cycle.</summary>
public sealed partial class TideClock(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private static readonly Color[] PhaseColour = [new("e7c98f"), new("8fdcf5"), new("4fb4f0"), new("8fdcf5")];
    private static readonly int[] Begins = [0, Tide.RisingAt, Tide.FloodAt, Tide.FallingAt, Tide.Cycle];

    public Rect2 Box => new(Size.X / 2 - 300, 12, 600, 88);

    /// <summary>What the sea does, with the words of the clock. In a sentence: "Low water in 1:20".</summary>
    public static string NameOf(TidePhase phase) => phase switch { TidePhase.Ebb => T("Low water"), TidePhase.Rising => T("Sea comes"), TidePhase.Flood => T("High water"), _ => T("Sea leaves") };

    private double _counted = -1;
    private int _danger;

    /// <summary>How many of the player's units the sea would take or leave behind at the next turn of the tide.</summary>
    public int Endangered => InDanger(Battle.Now);

    /// <summary>Own tanks on ground that the sea takes next, or own ships where it leaves.</summary>
    private int InDanger(Snapshot now)
    {
        if (Clock - _counted < 0.3 && Clock >= _counted) return _danger;
        _counted = Clock;
        if (Battle.Replay != null) return _danger = 0; // nobody can save them any more
        Mover mover = Battle.Tides.Phase(now.Tick) is TidePhase.Ebb or TidePhase.Rising ? Mover.Land : Mover.Ship;
        _danger = 0;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || now.Player[i] != Battle.Player || now.Kind[i] != mover) continue;
            if (Takes(now, i, mover)) _danger++;
        }
        return _danger;
    }

    /// <summary>Whether the alarm is on, and this unit is one of those it is about.</summary>
    public bool Warns(Snapshot now, int i)
    {
        if (!_alarmed || now.Player[i] != Battle.Player) return false;
        Mover mover = Battle.Tides.Phase(now.Tick) is TidePhase.Ebb or TidePhase.Rising ? Mover.Land : Mover.Ship;
        return now.Kind[i] == mover && Takes(now, i, mover);
    }

    private bool _alarmed;

    private bool Takes(Snapshot now, int i, Mover mover)
    {
        Map map = Battle.Match.World.Map;
        int cell = Map.CellAt((int)(now.Place[i].X * 1000), (int)(now.Place[i].Z * 1000));
        return map.IsClosed(mover, cell, now.Tick) || map.UntilClosed(mover, cell, now.Tick) < 80 * Tide.TicksPerSecond;
    }

    /// <summary>A sea that never moves: at which height it stands. No time and no marker, because nothing comes.</summary>
    private void PaintStill(Rect2 box, TidePhase phase)
    {
        bool low = phase == TidePhase.Ebb;
        string name = low ? T("LOW WATER") : T("HIGH WATER");
        Plain(this, box.Position + new Vector2(20, 41), name, Kit.Page, PhaseColour[(int)phase], font: Title);
        Plain(this, box.Position + new Vector2(580, 40), T("NO TIDE IN THIS MATCH"), Shrunk(T("NO TIDE IN THIS MATCH"), Kit.Small, 540 - Wide(name, Kit.Page, Title), Strong), Quiet, HorizontalAlignment.Right, Strong);
        var bar = new Rect2(box.Position.X + 20, box.Position.Y + 53, 560, 24);
        DrawRect(bar, new Color(0, 0, 0, 0.45f));
        float level = low ? bar.End.Y - 4 : bar.Position.Y + 3;
        DrawRect(new Rect2(bar.Position.X, level, bar.Size.X, bar.End.Y - level), new Color(PhaseColour[2], 0.35f));
        DrawRect(new Rect2(bar.Position.X, level - 1, bar.Size.X, 2), new Color(Sea, 0.9f));
        DrawRect(bar, new Color(Line, 0.6f), false, 1);
    }

    protected override void Paint(Snapshot now)
    {
        Rect2 box = Box;
        Look.Box(this, box);
        Area(box);
        Turn(this, box);
        SeaClock sea = Battle.Tides;
        TidePhase phase = sea.Phase(now.Tick);
        if (sea.Still) { _alarmed = false; PaintStill(box, phase); return; }
        int left = sea.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1;
        // Who would be lost when the sea comes or goes: counted in the last half minute.
        const int soon = 30 * Tide.TicksPerSecond;
        int danger = left < soon || phase is TidePhase.Rising or TidePhase.Falling ? InDanger(now) : 0;
        _alarmed = danger > 0;
        bool urgent = danger > 0 || left < soon && phase is TidePhase.Ebb or TidePhase.Rising && left < soon;
        Color alarm = Clock % 1 < 0.5 ? Bad : Danger;
        // The hold comes first. In its last ten seconds those who are in danger all the same do.
        int held = sea.HoldLeft(now.Tick);
        if (held > (danger > 0 ? 10 * Tide.TicksPerSecond : 0)) { PaintHeld(now, box, phase, NameOf(phase).Caps(), held); return; }
        if (danger > 0) { Look.Part(this, box.Grow(-6), new Color(Danger, 0.13f + 0.09f * Mathf.Sin((float)Clock * 6)), alarm, 2); }
        string name = NameOf(phase).Caps();
        Plain(this, box.Position + new Vector2(20, 41), name, Kit.Page, PhaseColour[(int)phase], font: Title);
        bool ships = phase is TidePhase.Flood or TidePhase.Falling;
        string means = danger == 0 ? "" : ships ? P(danger, $"{danger} ship in danger", $"{danger} ships in danger") : P(danger, $"{danger} vehicle in danger", $"{danger} vehicles in danger");
        string next = phase switch { TidePhase.Ebb => T("Sea returns in"), TidePhase.Rising => T("High water in"), TidePhase.Flood => T("Sea leaves in"), _ => T("Low water in") }, time = Minutes(left);
        // In another language both can be longer: then they share what the name and the time leave.
        float free = 520 - Wide(name, Kit.Page, Title) - Wide(time, Kit.Page, Title);
        int soft = Shrunk(next, Kit.Small, danger > 0 ? free - 150 : free);
        if (danger > 0)
        {
            // How many, and the key that saves them. The card under the mouse has the words.
            float x = box.Position.X + 40 + Wide(name, Kit.Page, Title);
            var plate = new Rect2(x - 6, box.Position.Y + 14, 50 + Wide($"{danger}", Kit.Title, Title), 33);
            Look.Part(this, plate, Kit.Alarm);
            Icon(this, ships ? "ship" : "tank", new Vector2(x + 16, plate.GetCenter().Y), 27, Colors.White);
            Plain(this, new Vector2(x + 36, plate.End.Y - 7), $"{danger}", Kit.Title, Colors.White, font: Title);
            string key = Keys.Short(Act.Retreat);
            float room = box.End.X - 40 - Wide(time, Kit.Page, Title) - Wide(next, soft) - plate.End.X - 10;
            float cap = Look.Cap(this, new Vector2(plate.End.X + 10, box.Position.Y + 18), key, most: Math.Max(40, room));
            KeyNames["TideClock Retreat"] = (new Rect2(plate.End.X + 10, box.Position.Y, Math.Max(40, room), box.Size.Y), new Rect2(plate.End.X + 10, box.Position.Y + 18, cap, 25), key); // no text
            Button(plate, _ => { }, new Tip(means, "", Act.Retreat));
        }
        Color colour = urgent ? danger > 0 ? Colors.White : Gold : Ink;
        Plain(this, box.Position + new Vector2(580, 41), time, Kit.Page, colour, HorizontalAlignment.Right, Title);
        Plain(this, box.Position + new Vector2(568 - Wide(time, Kit.Page, Title), 40), next, soft, danger > 0 ? Colors.White : urgent ? Gold : Quiet, HorizontalAlignment.Right);

        PaintCurve(now, box, phase, held > 0 ? Kit.Chosen : Gold, held / (float)Boon.Of(BoonKind.Hold).Lasts);
    }

    /// <summary>Somebody holds the sea. The clock is as light as the water, its marker stands still, and it says how long.</summary>
    private void PaintHeld(Snapshot now, Rect2 box, TidePhase phase, string name, int held)
    {
        var light = Kit.Chosen;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 3.2f), share = held / (float)Boon.Of(BoonKind.Hold).Lasts;
        _alarmed = false;
        Look.Part(this, box.Grow(-5), new Color(light, 0.10f + 0.07f * beat), new Color(light, 0.75f + 0.25f * beat), 2.5f);
        Plain(this, box.Position + new Vector2(20, 41), name, Kit.Page, PhaseColour[(int)phase], font: Title);
        // In some missions nobody knows how long, and then no number stands there.
        bool open = held > Open;
        if (open) share = 1;
        string time = open ? "" : Minutes(held + Tide.TicksPerSecond - 1), word = open ? T("The sea stands still") : T("Held for", "the sea");
        Plain(this, box.Position + new Vector2(580, 41), time, Kit.Page, light, HorizontalAlignment.Right, Title);
        float free = 480 - Wide(name, Kit.Page, Title) - Wide(time, Kit.Page, Title);
        int size = Shrunk(word, Kit.Text, free, Strong);
        float left = 568 - Wide(time, Kit.Page, Title) - Wide(word, size, Strong);
        Plain(this, box.Position + new Vector2(left, 40), word, size, Colors.White, font: Strong);
        PaintPause(box.Position + new Vector2(left - 18, 32), 9, light);
        PaintCurve(now, box, phase, light, share);
    }

    /// <summary>So many ticks are longer than anybody waits: the sea is held until something happens.</summary>
    internal const int Open = 30 * 60 * Tide.TicksPerSecond;

    /// <summary>Two bars: it stands still.</summary>
    private void PaintPause(Vector2 middle, float size, Color colour)
    {
        DrawRect(new Rect2(middle - new Vector2(size * 0.75f, size), new Vector2(size * 0.55f, size * 2)), colour);
        DrawRect(new Rect2(middle + new Vector2(size * 0.2f, -size), new Vector2(size * 0.55f, size * 2)), colour);
    }

    /// <summary>The height of the water through the whole tide, and where it is now.</summary>
    /// <param name="held">How much of a hold is left, from 1 to 0: then a ring around the marker runs out.</param>
    private void PaintCurve(Snapshot now, Rect2 box, TidePhase phase, Color mark, float held = 0)
    {
        SeaClock sea = Battle.Tides;
        var bar = new Rect2(box.Position.X + 20, box.Position.Y + 53, 560, 24);
        DrawRect(bar, new Color(0, 0, 0, 0.45f));
        float at = (now.Tick - sea.HeldUntil(now.Tick)) % sea.Cycle / (float)sea.Cycle;
        // The height of the water: flat, up, flat, down.
        float X(int tick) => bar.Position.X + bar.Size.X * tick / Tide.Cycle;
        float low = bar.End.Y - 4, high = bar.Position.Y + 3;
        Vector2[] line = [new(X(0), low), new(X(Tide.RisingAt), low), new(X(Tide.FloodAt), high), new(X(Tide.FallingAt), high), new(X(Tide.Cycle), low)];
        DrawColoredPolygon([.. line, bar.End, new Vector2(bar.Position.X, bar.End.Y)], new Color(PhaseColour[2], 0.35f));
        DrawPolyline(line, new Color(Sea, 0.9f), 2, true);
        for (int p = 0; p < 4; p++)
        {
            bool on = p == (int)phase;
            var part = new Rect2(X(Begins[p]), bar.Position.Y, X(Begins[p + 1]) - X(Begins[p]), bar.Size.Y);
            if (on) DrawRect(part, new Color(PhaseColour[p], 0.30f));
            if (p > 0) DrawRect(new Rect2(part.Position.X - 1, part.Position.Y, 2, part.Size.Y), new Color(0, 0, 0, 0.55f));
        }
        DrawRect(bar, new Color(Line, 0.6f), false, 1);
        float marker = bar.Position.X + bar.Size.X * at;
        DrawRect(new Rect2(marker - 4, bar.Position.Y - 3, 8, bar.Size.Y + 6), new Color(mark, 0.25f));
        DrawRect(new Rect2(marker - 1.5f, bar.Position.Y - 3, 3, bar.Size.Y + 6), mark);
        DrawColoredPolygon([new(marker - 6, bar.Position.Y - 7), new(marker + 6, bar.Position.Y - 7), new(marker, bar.Position.Y + 1)], mark);
        if (held <= 0) return;
        Vector2 middle = new(marker, bar.GetCenter().Y);
        DrawCircle(middle, 15, Kit.Ground);
        PaintPause(middle, 7, mark);
        DrawArc(middle, 15, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * held, 40, mark, 3, true);
    }
}
