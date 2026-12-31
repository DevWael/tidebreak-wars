using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The tide clock at the top: the phase of the sea, the time to the next one, and how high the water stands through the whole cycle.</summary>
public sealed partial class TideClock(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private static readonly Color[] PhaseColour = [new("e7c98f"), new("8fdcf5"), new("4fb4f0"), new("8fdcf5")];
    
    /// <summary>The clock itself, in the middle, and all of its steel with the weapons at its end.</summary>
    public Rect2 Main => new(Size.X / 2 - 280, 0, 560, 96);
    public Rect2 Box => Main.GrowIndividual(0, 0, Hud.Alarms.Columns * Column, 0);
    /// <summary>The room of one weapon.</summary>
    public const float Column = 64;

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
        if (Threatens(now) == 0 || now.Player[i] != Battle.Player) return false;
        Mover mover = Battle.Tides.Phase(now.Tick) is TidePhase.Ebb or TidePhase.Rising ? Mover.Land : Mover.Ship;
        return now.Kind[i] == mover && Takes(now, i, mover);
    }

    private const int Soon = 30 * Tide.TicksPerSecond;

    /// <summary>How many of the player's units the sea will take or leave behind now: counted in the last half minute, and while the water moves. A hold comes first; in its last ten seconds those who are in danger all the same do.</summary>
    public int Threatens(Snapshot now)
    {
        SeaClock sea = Battle.Tides;
        if (sea.Still) return 0;
        bool counts = sea.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1 < Soon || sea.Phase(now.Tick) is TidePhase.Rising or TidePhase.Falling;
        return counts && sea.HoldLeft(now.Tick) <= 10 * Tide.TicksPerSecond ? InDanger(now) : 0;
    }

    /// <summary>The sea comes or rises in less than half a minute.</summary>
    public bool TurnsSoon(Snapshot now) => !Battle.Tides.Still && Battle.Tides.HoldLeft(now.Tick) == 0 && Battle.Tides.Phase(now.Tick) is TidePhase.Ebb or TidePhase.Rising && Battle.Tides.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1 < Soon;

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
        Plain(this, box.Position + new Vector2(18, 36), name, Kit.Page, PhaseColour[(int)phase], font: Title);
        if (!PaintCall(box.Position.X + 32 + Wide(name, Kit.Page, Title), 500 - Wide(name, Kit.Page, Title), out _)) Plain(this, box.Position + new Vector2(542, 35), T("NO TIDE IN THIS MATCH"), Shrunk(T("NO TIDE IN THIS MATCH"), Kit.Small, 500 - Wide(name, Kit.Page, Title), Strong), Quiet, HorizontalAlignment.Right, Strong);
        var bar = new Rect2(box.Position.X + 18, box.Position.Y + 45, 524, 44);
        DrawRect(bar, new Color(0, 0, 0, 0.45f));
        float level = low ? bar.End.Y - 4 : bar.Position.Y + 3;
        DrawRect(new Rect2(bar.Position.X, level, bar.Size.X, bar.End.Y - level), new Color(PhaseColour[2], 0.35f));
        DrawRect(new Rect2(bar.Position.X, level - 1, bar.Size.X, 2), new Color(Sea, 0.9f));
        DrawRect(bar, new Color(Line, 0.6f), false, 1);
    }

    protected override void Paint(Snapshot now)
    {
        Rect2 box = Main;
        Hang(Box, Slab.Cut);
        Area(Box);
        Turn(this, box);
        SeaClock sea = Battle.Tides;
        TidePhase phase = sea.Phase(now.Tick);
        if (sea.Still) { PaintStill(box, phase); PaintHit(); return; }
        int left = sea.TicksToNextPhase(now.Tick) + Tide.TicksPerSecond - 1, danger = Threatens(now), held = sea.HoldLeft(now.Tick);
        if (held > (danger > 0 ? 10 * Tide.TicksPerSecond : 0)) { PaintHeld(now, box, phase, NameOf(phase).Caps(), held); PaintHit(); return; }
        SeaSign = null;
        bool lit = danger > 0 && Hud.Alarms.Lights(AlarmKind.Sea), turns = TurnsSoon(now) && Hud.Alarms.Lights(AlarmKind.Turn);
        string name = NameOf(phase).Caps();
        Plain(this, box.Position + new Vector2(18, 36), name, Kit.Page, PhaseColour[(int)phase], font: Title);
        string next = phase switch { TidePhase.Ebb => T("Sea returns in"), TidePhase.Rising => T("High water in"), TidePhase.Flood => T("Sea leaves in"), _ => T("Low water in") }, time = Minutes(left);
        // In another language both can be longer: then they share what the name and the time leave.
        float free = 500 - Wide(name, Kit.Page, Title) - Wide(time, Kit.Page, Title), from = box.Position.X + 32 + Wide(name, Kit.Page, Title);
        if (PaintCall(from, free, out float taken, danger > 0 ? Wide($"{danger}", Kit.Title, Strong) + 66 : 0)) { from += taken + 8; free -= taken + 14; }
        if (danger > 0)
        {
            // Who is in danger, with a sign, and with words while this is the first of all alarms. The words about the next phase give way to it.
            bool ships = phase is TidePhase.Flood or TidePhase.Falling;
            string means = ships ? P(danger, $"{danger} ship in danger", $"{danger} ships in danger") : P(danger, $"{danger} vehicle in danger", $"{danger} vehicles in danger"), says = lit ? means : $"{danger}";
            int size = lit ? Menu.Letters(means, Kit.Text, free - 60, Strong, true) : Kit.Text;
            if (lit && size < Kit.Small) (says, size) = ($"{danger}", Kit.Title);
            var plate = new Rect2(from, box.Position.Y + 7, Wide(says, size, Strong) + 52, 33);
            SeaSign = plate;
            Look.Part(this, plate, lit ? Kit.Alarm.Lightened(0.12f * Hud.Alarms.Beat) : Kit.Steel);
            Icon(this, ships ? "ship" : "tank", new Vector2(plate.Position.X + 22, plate.GetCenter().Y), 26, lit ? Colors.White : Quiet);
            Plain(this, new Vector2(plate.Position.X + 42, plate.GetCenter().Y + size * 0.36f), says, size, lit ? Colors.White : Ink, font: Strong);
            string key = Keys.Short(Act.Retreat);
            if (ShowsKeys)
            {
                // It hangs on the plate and covers only the curve.
                var at = new Vector2(plate.Position.X + 8, plate.End.Y + 3);
                float cap = Look.Cap(this, at, key, most: 120);
                KeyNames["TideClock Retreat"] = (box, new Rect2(at, cap, 25), key); // no text
            }
            Button(plate, press => { if (press.ButtonIndex == MouseButton.Right || Battle.Watching) LookAtThem(now); else BringHome(now); }, new Tip(means, "", Act.Retreat));
            free -= plate.Size.X + 14;
        }
        Color colour = lit ? Colors.White : turns ? Gold : Ink;
        Plain(this, box.Position + new Vector2(542, 36), time, Kit.Page, colour, HorizontalAlignment.Right, Title);
        TimeFrom = box.Position.X + 542 - Wide(time, Kit.Page, Title);
        int soft = Menu.Letters(next, Kit.Text, free, Letters, true);
        if (Hit != null ? soft >= Kit.Small : soft >= Kit.Small || danger == 0 && Hud.Alarms.Weapon == null) Plain(this, box.Position + new Vector2(530 - Wide(time, Kit.Page, Title), 35), next, soft, turns ? Gold : Quiet, HorizontalAlignment.Right);

        PaintCurve(now, box, phase, held > 0 ? Kit.Chosen : Colors.White, held / (float)Boon.Of(BoonKind.Hold).Lasts);
        PaintHit();
    }

    /// <summary>Where the picture of what is hit in the base stands, for the self-test.</summary>
    public Rect2? Hit { get; private set; }

    /// <summary>Where the time of the sea begins, for the self-test: nothing may cover it.</summary>
    public float TimeFrom { get; private set; }
    public Rect2? SeaSign { get; private set; }

    /// <summary>What calls now beside the sea has its place in the clock: the weapon of an enemy, and what is hit in the own base while the player looks elsewhere.</summary>
    private bool PaintCall(float from, float free, out float taken, float sea = 0)
    {
        Hit = null;
        bool shows = Battle.Alerts.BaseHit is { } last && !Battle.OnScreen(last.OwnPlace);
        // The picture needs its own room, and so does the sign of those whom the sea will take, or they would hide the time.
        bool weapon = PaintWeapon(from, shows ? free - 106 - sea : free, out taken);
        if (Battle.Alerts.BaseHit is not { } hit || !shows) return weapon;
        if (weapon) { from += taken + 8; free -= taken + 8; }
        PlaceHit(hit, from, free - sea, out float more);
        taken = weapon ? taken + 8 + more : more;
        return true;
    }

    /// <summary>The picture of the building, as high as the clock, and what happens to it. It comes together with the voice; a press or Space goes there. The main building and what is lost beat, the others stand still.</summary>
    private void PlaceHit(Alert hit, float from, float free, out float taken)
    {
        bool lit = Hud.Alarms.Lights(AlarmKind.Base);
        var picture = new Rect2(from, Main.Position.Y + 5, 86, 86);
        int type = hit.OwnType;
        // Without room for the sentence the name is enough: the red and the picture say the rest.
        string says = hit.Text;
        int size = Menu.Letters(says, Kit.Text, free - picture.Size.X - 22, Strong, true);
        if (size < Kit.Small && type >= 0) size = Menu.Letters(says = T(Battle.Match.World.Types[type].Name), Kit.Text, free - picture.Size.X - 22, Strong, true);
        if (!lit || size < Kit.Small) says = "";
        Hit = Seen(picture);
        _hit = (hit, says, size, type, lit, picture);
        taken = picture.Size.X + (says == "" ? 0 : Wide(says, size, Strong) + 20);
    }

    private (Alert Alert, string Says, int Size, int Type, bool Lit, Rect2 Picture)? _hit;

    // Painted last: the curve of the sea runs behind it.
    private void PaintHit()
    {
        if (Hit == null || _hit is not var (hit, says, size, type, lit, picture)) return;
        Color red = Kit.Alarm.Lightened(lit && Battle.Alerts.IsGrave(hit) ? 0.3f * Hud.Alarms.Beat : 0);
        var tip = new Tip(hit.Text, "", Act.LastEvent);
        if (says != "")
        {
            var plate = new Rect2(picture.End.X - 2, Main.Position.Y + 7, Wide(says, size, Strong) + 20, 33);
            Look.Part(this, plate, red);
            Plain(this, new Vector2(plate.Position.X + 10, plate.GetCenter().Y + size * 0.36f), says, size, Colors.White, font: Strong);
            Button(plate, _ => LookAtHit(hit), tip);
        }
        Look.Part(this, picture, lit ? red : Kit.Steel, lit ? red : Quiet, 3);
        if (type >= 0) Photo(this, Battle.Match.World.Types[type], picture.Grow(lit ? -5 : -3), lit ? Colors.White : new Color(0.7f, 0.7f, 0.7f)); else Icon(this, "attack", picture.GetCenter(), 44, lit ? Colors.White : Quiet);
        Button(picture, _ => LookAtHit(hit), tip);
    }

    private void LookAtHit(Alert hit) => Battle.LookAt(new Vector2(hit.OwnPlace.X, hit.OwnPlace.Z));

    /// <summary>In its last minute, and when it is ready, the weapon of an enemy takes the place of the alarm in the clock.</summary>
    private bool PaintWeapon(float from, float free, out float taken)
    {
        taken = 0;
        if (Hud.Alarms.Weapon is not var (power, type)) return false;
        PowerPanel panel = Hud.Part<PowerPanel>();
        panel.Lights(power, type);
        string time = PowerPanel.TimeOf(power), says = $"{T(Battle.Match.World.Types[type].Name)}  {time}";
        int size = Menu.Letters(says, Kit.Text, free - 60, Strong, true);
        if (size < Kit.Small) (says, size) = (time, Kit.Text);
        var plate = new Rect2(from, Main.Position.Y + 7, taken = Wide(says, size, Strong) + 52, 33);
        Look.Part(this, plate, Kit.Alarm.Lightened(0.12f * Hud.Alarms.Beat));
        Icon(this, panel.IconOf(type), new Vector2(plate.Position.X + 22, plate.GetCenter().Y), 26, Colors.White);
        Plain(this, new Vector2(plate.Position.X + 42, plate.GetCenter().Y + size * 0.36f), says, size, Colors.White, font: Strong);
        Button(plate, _ => panel.Press(power, type), panel.TipOf(power, type));
        return true;
    }

    /// <summary>A press on the warning brings all of them to safety, wherever the player looks and whoever is selected. It only showed one of them before, and he drowned before the eyes of the player.</summary>
    private void BringHome(Snapshot now) => Battle.Submit(new Command(Battle.Player, OrderKind.Retreat, Battle.CellOf(Battle.HomePlace), -1, [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && Warns(now, i))]));

    /// <summary>The right button shows the first of those whom the sea will take.</summary>
    private void LookAtThem(Snapshot now)
    {
        for (int i = 0; i < now.Count; i++) if (now.Alive[i] && Warns(now, i)) { Battle.LookAt(new Vector2(now.Place[i].X, now.Place[i].Z)); return; }
    }

    /// <summary>Somebody holds the sea. The clock is as light as the water, its marker stands still, and it says how long.</summary>
    private void PaintHeld(Snapshot now, Rect2 box, TidePhase phase, string name, int held)
    {
        var light = Kit.Chosen;
        float share = held / (float)Boon.Of(BoonKind.Hold).Lasts;
        Plain(this, box.Position + new Vector2(18, 36), name, Kit.Page, PhaseColour[(int)phase], font: Title);
        // In some missions nobody knows how long, and then no number stands there.
        bool open = held > Open;
        if (open) share = 1;
        string time = open ? "" : Minutes(held + Tide.TicksPerSecond - 1), word = open ? T("The sea stands still") : T("Held for", "the sea");
        Plain(this, box.Position + new Vector2(542, 36), time, Kit.Page, light, HorizontalAlignment.Right, Title);
        float free = 440 - Wide(name, Kit.Page, Title) - Wide(time, Kit.Page, Title);
        int size = Shrunk(word, Kit.Text, free, Strong);
        float left = 530 - Wide(time, Kit.Page, Title) - Wide(word, size, Strong);
        if (!PaintCall(box.Position.X + 32 + Wide(name, Kit.Page, Title), free + 40, out _))
        {
            Plain(this, box.Position + new Vector2(left, 35), word, size, Colors.White, font: Strong);
            Icon(this, Stands, box.Position + new Vector2(left - 18, 27), 22, light);
        }
        PaintCurve(now, box, phase, light, share);
    }

    /// <summary>So many ticks are longer than anybody waits: the sea is held until something happens.</summary>
    internal const int Open = 30 * 60 * Tide.TicksPerSecond;

    /// <summary>The sea is held, and all wait until its time has run out. Two bars would be taken for the key that stops the match.</summary>
    private const string Stands = "wait"; // no text

    /// <summary>Where the marker stands on the curve, from 0 to 1, for the self-test: always inside the phase that is written above it.</summary>
    public float At { get; private set; }

    /// <summary>The height of the water through the whole tide, and where it is now.</summary>
    /// <param name="held">How much of a hold is left, from 1 to 0: then a ring around the marker runs out.</param>
    private void PaintCurve(Snapshot now, Rect2 box, TidePhase phase, Color mark, float held = 0)
    {
        SeaClock sea = Battle.Tides;
        var bar = new Rect2(box.Position.X + 18, box.Position.Y + 45, 524, 44);
        float at = sea.At(now.Tick) / (float)Tide.Cycle; // many missions begin in the middle of a tide
        At = at;
        // The height of the water: flat, up, flat, down.
        float X(int tick) => bar.Position.X + bar.Size.X * tick / Tide.Cycle;
        float low = bar.End.Y - 6, high = bar.Position.Y + 8;
        Vector2[] line = [new(X(0), low), new(X(Tide.RisingAt), low), new(X(Tide.FloodAt), high), new(X(Tide.FallingAt), high), new(X(Tide.Cycle), low)];
        DrawColoredPolygon([.. line, bar.End, new Vector2(bar.Position.X, bar.End.Y)], new Color(PhaseColour[2], 0.30f));
        // Only the phase that is now is light.
        int p = (int)phase;
        DrawColoredPolygon([line[p], line[p + 1], new Vector2(line[p + 1].X, bar.End.Y), new Vector2(line[p].X, bar.End.Y)], new Color(PhaseColour[p], 0.45f));
        DrawPolyline(line, new Color(Sea, 0.9f), 3, true);
        PaintArrival(now, X, line);
        // The marker: a disc on the water, on a line through the whole height.
        float marker = bar.Position.X + bar.Size.X * at, part = (marker - line[p].X) / Math.Max(1, line[p + 1].X - line[p].X), water = Mathf.Lerp(line[p].Y, line[p + 1].Y, Mathf.Clamp(part, 0, 1));
        DrawRect(new Rect2(marker - 1.5f, bar.Position.Y, 3, bar.Size.Y), mark);
        DrawCircle(new Vector2(marker, water), 9, mark, true, -1, true);
        DrawCircle(new Vector2(marker, water), 5.5f, Kit.Ground, true, -1, true);
        if (held <= 0) return;
        Vector2 middle = new(marker, bar.GetCenter().Y);
        DrawCircle(middle, 15, Kit.Ground);
        Icon(this, Stands, middle, 19, mark);
        DrawArc(middle, 15, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * held, 40, mark, 3, true);
    }

    /// <summary>The tick at which chosen warships are there, or 0: where the mouse points, or else where they sail already. For the self-test too.</summary>
    public int Arrives { get; private set; }

    /// <summary>A small ship on the curve, at the moment when the chosen warships are there: the player sees whether they come with the high water, or must leave earlier or later. No words.</summary>
    private void PaintArrival(Snapshot now, Func<int, float> x, Vector2[] line)
    {
        Arrives = 0;
        if (Battle.Replay != null || !Battle.Selected.Any(i => now.Alive[i] && now.Player[i] == Battle.Player && now.Kind[i] == Mover.Ship)) return;
        static bool Fights(UnitType type) => type is { Mover: Mover.Ship, Damage: > 0 };
        (int At, bool Sure)[] times = [.. Battle.Routes.Pointers.Where(r => Fights(r.Type) && r.Leg.Points.Count > 0).Select(r => Comes(r.Type, [r.Leg], r.Tick))];
        if (times.Length == 0) times = [.. Battle.Routes.Groups.Where(g => Fights(g.Type) && g.Legs.Count > 0 && g.Legs[^1].Points.Count > 0).Select(g => Comes(g.Type, g.Legs, g.Tick))];
        if (times.Length == 0) return;
        SeaClock sea = Battle.Tides;
        (int there, bool sure) = times.Max(); // the last of them
        int away = there - now.Tick;
        if (away < 10 * Tide.TicksPerSecond || away >= sea.Cycle) return; // beside the marker, or in another tide than the one that is drawn
        Arrives = there;
        int at = sea.At(there);
        bool high = sea.Phase(there) == TidePhase.Flood;
        float across = x(at), water = line[^1].Y;
        for (int n = 1; n < line.Length; n++) if (across <= line[n].X) { water = Mathf.Lerp(line[n - 1].Y, line[n].Y, (across - line[n - 1].X) / Math.Max(1, line[n].X - line[n - 1].X)); break; }
        Color colour = !sure ? new Color(high ? Good : Quiet, 0.6f) : high ? Good : Quiet;
        var middle = new Vector2(across, water);
        DrawCircle(middle, 13, new Color(Kit.Ground, 0.95f), true, -1, true);
        DrawArc(middle, 13, 0, Mathf.Tau, 32, colour, 2, true);
        Icon(this, "ship", middle, 18, colour);
    }

    /// <summary>When a leg ends. Over ground that nobody has seen only the line on the map is measured, as the player could do himself: the true time would tell him what the coast is like there.</summary>
    private (int At, bool Sure) Comes(UnitType type, IReadOnlyList<RouteLeg> legs, int tick)
    {
        if (!legs.Any(l => l.Blind)) return (legs[^1].Arrive, true);
        Map map = Battle.Match.World.Map;
        double way = 0;
        foreach (RouteLeg leg in legs)
            for (int n = 0, from = leg.From; n < leg.Points.Count; from = leg.Points[n++].Cell) if (from >= 0) way += Math.Sqrt(map.Between(from, leg.Points[n].Cell));
        return (tick + (int)(way / Math.Max(1, Battle.Match.World.SpeedOf(Battle.Player, type.Index))), false);
    }
}
