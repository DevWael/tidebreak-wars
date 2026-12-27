using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The tide clock at the top: the phase of the sea, the time to the next one, and how high the water stands through the whole cycle.</summary>
public sealed partial class TideClock(Hud hud) : HudPart(hud)
{
    private static readonly Color[] PhaseColour = [new("e7c98f"), new("8fdcf5"), new("4fb4f0"), new("8fdcf5")];
    private static readonly int[] Begins = [0, Tide.RisingAt, Tide.FloodAt, Tide.FallingAt, Tide.Cycle];

    public Rect2 Box => new(Size.X / 2 - 300, 12, 600, 114);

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

    /// <summary>A sea that never moves: at which height it stands, and what that means. No time and no marker, because nothing comes.</summary>
    private void PaintStill(Rect2 box, TidePhase phase)
    {
        bool low = phase == TidePhase.Ebb;
        string name = low ? T("LOW WATER") : T("HIGH WATER");
        Plain(this, box.Position + new Vector2(20, 41), name, 35, PhaseColour[(int)phase], font: Title);
        string still = low ? T("Tanks cross everywhere") : T("Ships cross everywhere");
        Plain(this, box.Position + new Vector2(34 + Wide(name, 35, Title), 40), still, Shrunk(still, 17, 540 - Wide(name, 35, Title)), Quiet);
        Plain(this, new Vector2(box.GetCenter().X, box.Position.Y + 65), T("NO TIDE IN THIS MATCH"), 16, PhaseColour[(int)phase], HorizontalAlignment.Center, Strong);
        var bar = new Rect2(box.Position.X + 20, box.Position.Y + 76, 560, 24);
        DrawRect(bar, new Color(0, 0, 0, 0.45f));
        float level = low ? bar.End.Y - 4 : bar.Position.Y + 3;
        DrawRect(new Rect2(bar.Position.X, level, bar.Size.X, bar.End.Y - level), new Color("2e9be0", 0.42f));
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
        if (danger > 0) { Look.Part(this, box.Grow(-6), new Color(Danger, 0.13f + 0.09f * Mathf.Sin((float)Clock * 6)), alarm, 2); }
        string name = NameOf(phase).Caps();
        Plain(this, box.Position + new Vector2(20, 41), name, 35, PhaseColour[(int)phase], font: Title);
        // What it means for the player, in a few words.
        string means = phase switch { TidePhase.Ebb => T("Tanks can cross"), TidePhase.Rising => T("Tanks: go back"), TidePhase.Flood => T("Ships can cross"), _ => T("Ships: go back") };
        bool ships = phase is TidePhase.Flood or TidePhase.Falling;
        if (danger > 0) means = ships ? P(danger, $"{danger} ship in danger", $"{danger} ships in danger") : P(danger, $"{danger} vehicle in danger", $"{danger} vehicles in danger");
        string next = phase switch { TidePhase.Ebb => danger > 0 ? T("Sea in") : T("Sea returns in"), TidePhase.Rising => danger > 0 ? "" : T("High water in"), TidePhase.Flood => danger > 0 ? T("Leaves in") : T("Sea leaves in"), _ => danger > 0 ? "" : T("Low water in") }, time = Minutes(left);
        // In another language both can be longer: then they share what the name and the time leave.
        Font letters = danger > 0 ? Strong : Letters;
        float free = 520 - Wide(name, 35, Title) - Wide(time, 35, Title);
        int soft = Shrunk(next, 19, free / 2), clear = Shrunk(means, danger > 0 ? 19 : 17, free - Wide(next, soft) - (danger > 0 ? 50 : 0), letters);
        Plain(this, box.Position + new Vector2(34 + Wide(name, 35, Title), 40), means, clear, danger > 0 ? Colors.White : Quiet, font: letters);
        if (danger > 0) {
            // The key that saves them, and what it does.
            float x = 44 + Wide(name, 35, Title) + Wide(means, clear, Strong);
            // A long name of a key needs the room of the words behind it.
            string key = Keys.Short(Act.Retreat);
            float room = 556 - Wide(time, 35, Title) - Wide(next, soft) - x, words = Wide(T("to safety"), 17) + 6;
            bool told = CapWide(key) + words <= room;
            float cap = Look.Cap(this, box.Position + new Vector2(x, 21), key, most: Math.Max(40, told ? room - words : room));
            KeyNames["TideClock Retreat"] = (new Rect2(box.Position + new Vector2(x, 0), Math.Max(40, room), box.Size.Y), new Rect2(box.Position + new Vector2(x, 21), cap, 25), key); // no text
            if (told) Plain(this, box.Position + new Vector2(x + cap + 6, 40), T("to safety"), 17, Colors.White);
        }
        Color colour = urgent ? danger > 0 ? Colors.White : Gold : Ink;
        Plain(this, box.Position + new Vector2(580, 41), time, 35, colour, HorizontalAlignment.Right, Title);
        Plain(this, box.Position + new Vector2(568 - Wide(time, 35, Title), 40), next, soft, danger > 0 ? Colors.White : urgent ? Gold : Quiet, HorizontalAlignment.Right);

        var bar = new Rect2(box.Position.X + 20, box.Position.Y + 76, 560, 24);
        DrawRect(bar, new Color(0, 0, 0, 0.45f));
        float at = now.Tick % sea.Cycle / (float)sea.Cycle;
        // The height of the water: flat, up, flat, down.
        float X(int tick) => bar.Position.X + bar.Size.X * tick / Tide.Cycle;
        float low = bar.End.Y - 4, high = bar.Position.Y + 3;
        Vector2[] line = [new(X(0), low), new(X(Tide.RisingAt), low), new(X(Tide.FloodAt), high), new(X(Tide.FallingAt), high), new(X(Tide.Cycle), low)];
        DrawColoredPolygon([.. line, bar.End, new Vector2(bar.Position.X, bar.End.Y)], new Color("2e9be0", 0.42f));
        DrawPolyline(line, new Color(Sea, 0.9f), 2, true);
        for (int p = 0; p < 4; p++)
        {
            bool on = p == (int)phase;
            var part = new Rect2(X(Begins[p]), bar.Position.Y, X(Begins[p + 1]) - X(Begins[p]), bar.Size.Y);
            if (on) DrawRect(part, new Color(PhaseColour[p], 0.30f));
            if (p > 0) DrawRect(new Rect2(part.Position.X - 1, part.Position.Y, 2, part.Size.Y), new Color(0, 0, 0, 0.55f));
            // The names stand above the water, so that neither the curve nor the marker runs through them.
            Plain(this, new Vector2(part.GetCenter().X, bar.Position.Y - (Language.Rtl ? 13 : 11)), NameOf((TidePhase)p).Caps(), Shrunk(NameOf((TidePhase)p).Caps(), 16, part.Size.X - 6, Strong), on ? PhaseColour[p] : Quiet, HorizontalAlignment.Center, Strong);
        }
        DrawRect(bar, new Color(Line, 0.6f), false, 1);
        float marker = bar.Position.X + bar.Size.X * at;
        DrawRect(new Rect2(marker - 4, bar.Position.Y - 3, 8, bar.Size.Y + 6), new Color(Gold, 0.25f));
        DrawRect(new Rect2(marker - 1.5f, bar.Position.Y - 3, 3, bar.Size.Y + 6), Gold);
        DrawColoredPolygon([new(marker - 6, bar.Position.Y - 7), new(marker + 6, bar.Position.Y - 7), new(marker, bar.Position.Y + 1)], Gold);
    }
}
