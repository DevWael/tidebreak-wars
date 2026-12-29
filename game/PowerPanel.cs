using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The public countdowns of all weapons of mass destruction, beside the tide clock or under it, and the time until a strike hits. A click
/// on the own one starts to aim. At the mouse it says what a strike would do there.
/// </summary>
public sealed partial class PowerPanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    private const int High = 46, Gap = 8, Short = 164, Beside = 136;

    /// <summary>Where its last line ends on the screen. The messages go below it.</summary>
    public float Bottom { get; private set; }

    /// <summary>The plate of the player, for the self-test.</summary>
    public Rect2? Own { get; private set; }
    /// <summary>The last lines at the mouse, for the self-test.</summary>
    public string Said { get; private set; } = "";
    /// <summary>What a strike would do at the mouse, for the strip at the bottom: nothing may lie on the target.</summary>
    public IReadOnlyList<(string Text, Color Colour)> About => _about;
    private readonly List<(string Text, Color Colour)> _about = [];

    protected override void Paint(Snapshot now)
    {
        Own = null;
        Said = "";
        _about.Clear();
        var plates = now.Powers.SelectMany(p => p.Types.Select(t => (Power: p, Type: t))).ToList();
        StrikeState[] coming = [.. now.Strikes.Where(s => s.Done == 0)];
        float y = Hud.Part<HarbourPanel>().Bottom + 8, all = plates.Sum(p => WideOf(p.Type) + Gap) - Gap, x = Size.X / 2 - all / 2;
        // Many players have many plates: then they are short ones, in as many rows as it takes between the panels at both sides.
        float room = Math.Max(Short, 2 * Math.Min(Size.X / 2 - 462, Hud.MapFrame.Position.X - 16 - Size.X / 2));
        // Up to two stand beside the tide clock and are as high, as long as nothing else needs that place: what is below the clock lies on the battle.
        Rect2 clock = Hud.Part<TideClock>().Box;
        float free = clock.End.X + 8;
        if (Hud.Part<DaySign>() is { Stands: true } day) free = day.Box.End.X + 8;
        if (Hud.Part<WeatherSign>() is { Shown.Kind: not WeatherKind.Clear } weather) free = weather.Box.End.X + 8;
        float end = Hud.MapFrame.Position.X - (Battle.HasHelpers ? 62 : 0);
        bool beside = plates.Count is > 0 and < 3 && free + plates.Count * (Beside + 6) <= end;
        if (beside) for (int n = 0; n < plates.Count; n++) PaintHanging(now, plates[n].Power, plates[n].Type, new Rect2(free - 4 + n * (Beside + 4), 0, Beside, clock.Size.Y));
        else if (Battle.Match.Players.Length > 2 && all > room)
        {
            int across = Math.Max(1, (int)((room + Gap) / (Short + Gap)));
            for (int n = 0; n < plates.Count; n++)
            {
                if (n > 0 && n % across == 0) y += High + Gap;
                int here = Math.Min(across, plates.Count - n / across * across);
                PaintPlate(now, plates[n].Power, plates[n].Type, new Rect2(Size.X / 2 - (here * (Short + Gap) - Gap) / 2f + n % across * (Short + Gap), y, Short, High), true);
            }
        }
        else foreach ((PowerState power, int type) in plates)
        {
            float wide = WideOf(type);
            PaintPlate(now, power, type, new Rect2(x, y, wide, High));
            x += wide + Gap;
        }
        if (plates.Count > 0 && !beside) y += High + 8;
        foreach (StrikeState strike in coming) { PaintStrike(now, strike, y); y += 60; }
        Bottom = y - 6;
        if (Battle.Aiming >= 0) PaintAdvice(now);
        else if (Battle.Steering && !Battle.PointerOnScreen) Plate(this, GetViewport().GetMousePosition() + new Vector2(34, 30), Pad.InUse ? T("Move the pointer") : T("Move the mouse to steer"), Kit.Small, Gold);
    }

    private string NameOf(int type) => Battle.Match.World.Types[type].Name;
    private float WideOf(int type) => Wide(NameOf(type), Kit.Small, Strong) + 172;

    private void PaintPlate(Snapshot now, PowerState power, int type, Rect2 box, bool shortened = false)
    {
        bool own = IsOwn(power), ready = power.Left == 0 && !power.Held, aiming = own && Battle.Aiming == type, lit = Lights(power, type);
        Color side = Sides.Colour(power.Team), light = lit ? Hud.Alarms.Red : ready && own ? Gold : power.Held ? Quiet : Ink;
        Box(this, box);
        Turn(this, box);
        if (lit || ready && own) Part(this, box.Grow(-4), new Color(light, aiming ? 0.35f : lit ? 0.10f + 0.16f * Hud.Alarms.Beat : 0.12f), light, 1.5f);
        // How far it is, as a line along the bottom.
        Bar(this, new Rect2(box.Position.X + 8, box.End.Y - 8, box.Size.X - 16, 3), 1 - power.Left / (float)power.Needed, lit || own ? side : Quiet);
        if (Nation.Find(Battle.Match.Setup.Players[power.Player].Country) is { } nation) SetupScreen.DrawFlag(this, nation.Flag, new Rect2(box.Position + new Vector2(9, 8), 40, 26));
        else Icon(this, "flag", box.Position + new Vector2(28, 21), 22, side);
        Icon(this, IconOf(type), box.Position + new Vector2(66, 21), 25, light);
        if (Sides.Many) Sides.Draw(this, box.Position + new Vector2(48, 33), 6, power.Team);
        if (!shortened) Plain(this, box.Position + new Vector2(84, 27), NameOf(type), Kit.Small, own ? Ink : side.Lightened(0.3f), font: Strong);
        string time = ready ? T("READY") : Minutes(power.Left + Tide.TicksPerSecond - 1);
        // Who is stopped has a grey time that stands still.
        Plain(this, new Vector2(box.End.X - 12, box.Position.Y + 29), time, Shrunk(time, Kit.Title, 66, Title), light, HorizontalAlignment.Right, Title);
        Press(now, power, type, box);
    }

    private bool IsOwn(PowerState power) => power.Player == Battle.Player && Battle.Replay == null;
    private bool Lights(PowerState power, int type) => Hud.Alarms.Lights(power.Left == 0 ? AlarmKind.WeaponReady : AlarmKind.Weapon, Alarms.WeaponOf(power.Player, type));

    /// <summary>At the end of the clock and as high as it: the face of the one who has the weapon, its sign, and the time. Grey until it is the first of all alarms.</summary>
    private void PaintHanging(Snapshot now, PowerState power, int type, Rect2 box)
    {
        bool own = IsOwn(power), ready = power.Left == 0 && !power.Held, lit = Lights(power, type);
        Color light = lit ? Hud.Alarms.Red : ready && own ? Gold : power.Held ? Quiet : Ink;
        Hang(box, Slab.Cut);
        Turn(this, box);
        var face = new Rect2(box.Position + new Vector2(10, 8), 56, 72);
        Nation? nation = Nation.Find(Battle.Match.Setup.Players[power.Player].Country);
        CommanderFace.Draw(this, nation, face);
        if (!lit && !own) DrawRect(face, new Color(Kit.Steel, 0.45f)); // it waits
        DrawRect(face, lit ? light : Sides.Colour(power.Team), false, 2);
        if (Sides.Many) Sides.Draw(this, face.End - new Vector2(8, 8), 6, power.Team);
        float middle = (face.End.X + box.End.X - 4) / 2, room = box.End.X - face.End.X - 10;
        Icon(this, IconOf(type), new Vector2(middle, box.Position.Y + 28), 32, light);
        string time = ready ? T("READY") : Minutes(power.Left + Tide.TicksPerSecond - 1);
        Plain(this, new Vector2(middle, box.Position.Y + 71), time, Menu.Letters(time, Kit.Title, room, Title, true), light, HorizontalAlignment.Center, Title);
        Bar(this, new Rect2(face.Position.X, face.End.Y + 3, box.Size.X - 34, 3), 1 - power.Left / (float)power.Needed, lit ? light : Quiet);
        Press(now, power, type, box);
    }

    private void Press(Snapshot now, PowerState power, int type, Rect2 box)
    {
        bool own = IsOwn(power), ready = power.Left == 0 && !power.Held;
        string about = own
            ? ready ? T("Click, then choose a target.") : power.Hacked ? T("Hacked. Shoot the hacker.") : power.Held ? T("Stopped. It needs power and dry ground.") : T("The enemy sees this too. Protect it.")
            : ready ? T("Ready to strike. Destroy it!") : power.Hacked ? T("Stopped by a hacker.") : power.Held ? T("Stopped: not enough power.") : T("Destroy it, or the power plants, in time.");
        Button(box, _ => { if (own) Battle.AimStrike(type); else LookAt(now, type, power.Player); }, new Tip(NameOf(type), about, own ? Act.Power : null));
        if (own) Own = box;
    }

    /// <summary>A click on the enemy's countdown shows where the building stands.</summary>
    private void LookAt(Snapshot now, int type, int player)
    {
        for (int i = 0; i < now.Count; i++)
            if ((now.Alive[i] || now.Remembered[i]) && now.Type[i] == type && now.Player[i] == player) { Battle.LookAt(new Vector2(now.Place[i].X, now.Place[i].Z)); return; }
    }

    private string IconOf(int type) => Rules.Power.Of(Battle.Match.World.Types[type]) is { Nuclear: false } power ? power.Id : "nuclear";

    private void PaintStrike(Snapshot now, StrikeState strike, float y)
    {
        float left = (strike.Start + strike.Power.Warning - now.Tick) / (float)Tide.TicksPerSecond;
        int inside = Inside(now, strike.Power, [.. strike.Places.Select(p => ((int)(p.X * 1000), (int)(p.Z * 1000)))], strike.Start + strike.Power.Warning, true);
        string text = T($"IMPACT IN {Math.Max(0, left):0}"), more = inside > 0 ? P(inside, $"{inside} of yours in danger!", $"{inside} of yours in danger!") : T("None of yours in danger");
        float wide = Math.Max(Wide(text, Kit.Page, Title), Wide(more, Kit.Small, Strong)) + 60;
        var box = new Rect2(Size.X / 2 - wide / 2, y, wide, 54);
        bool lit = Hud.Alarms.Lights(AlarmKind.Strike);
        Part(this, box, lit ? new Color(0.20f, 0.02f, 0.01f, 0.86f) : new Color(Dark, 0.86f), lit ? new Color(Danger, 0.6f + 0.4f * Mathf.Sin((float)Clock * 9)) : Quiet, 2);
        Plain(this, new Vector2(Size.X / 2, y + 31), text, Kit.Page, lit ? Danger.Lightened(0.15f) : Ink, HorizontalAlignment.Center, Title);
        Plain(this, new Vector2(Size.X / 2, y + 48), more, Kit.Small, inside > 0 && lit ? Kit.Changed : Quiet, HorizontalAlignment.Center, Strong);
        Button(box, _ => Battle.LookAt(new Vector2(strike.Places[0].X, strike.Places[0].Z)), new Tip(T("A strike is on its way"), Escape(strike.Power)));
    }

    /// <summary>How many units and buildings stand in a target area, as far as the player knows. For a wave only those on low ground count.</summary>
    /// <param name="hits">The tick of the first hit.</param>
    private int Inside(Snapshot now, Power power, (int X, int Y)[] places, int hits, bool own)
    {
        int count = 0;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] && !now.Remembered[i] || now.Team[i] == Sides.Own != own) continue;
            int x = (int)(now.Place[i].X * 1000), y = (int)(now.Place[i].Z * 1000);
            if (Match.FromDanger(power, places, x, y) >= 0) continue;
            if (power.Works == Works.Wave && Battle.Match.World.Map.Ground[Map.CellAt(x, y)] > Match.TopOfWave(Battle.Tides, power, hits, power.Length / 2)) continue;
            count++;
        }
        return count;
    }

    /// <summary>What helps against it.</summary>
    private static string Escape(Power power) => power.Works switch
    {
        Works.Wave => T("Giant wave. Go to high ground or to the side."),
        Works.Hits when power.Aim == Aim.Line => T("Heavy rods. Leave the line."),
        Works.Hits when power.Health > 0 => T("One bomber with a huge bomb. Shoot it down."),
        Works.Hits when power.Spread > 0 => T("Many small rockets. Leave the red area."),
        Works.Shells => T("Big shells. Keep moving."),
        Works.Beam => T("Burning beam. Spread out."),
        Works.Bolts => T("Lightning. Leave the circle, first the sea."),
        Works.Storm => T("Ash storm. Go to the side."),
        Works.Swarm => T("Many drones. Use anti-air."),
        _ => T("Leave the red area."),
    };

    private static readonly string[] Counted = [N("first"), N("second"), N("third"), N("fourth")];

    /// <summary>What the next click means.</summary>
    private static string NextClick(Power power, int clicks) => power.Aim switch
    {
        Aim.Line => clicks == 0 ? T("Click, or draw a line") : T("Click the direction"),
        Aim.Way when power.Works == Works.Wave => clicks == 0 ? T("Click where the wave starts") : T("Click where it should run"),
        Aim.Way => clicks == 0 ? T("Click where it starts") : T("Click where it should go"),
        Aim.Places => P(power.Shots, $"Choose the {Counted[clicks]} of {power.Shots} target", $"Choose the {Counted[clicks]} of {power.Shots} targets"),
        Aim.Steered => T("Click the start, then steer"),
        _ => "",
    };

    private void PaintAdvice(Snapshot now)
    {
        if (Battle.AimPlace is not { } place) return;
        Power power = Rules.Power.Of(Battle.Match.World.Types[Battle.Aiming])!;
        if (NextClick(power, Battle.AimClicks.Count) is { Length: > 0 } next) Say(next, Ink);
        if (Battle.AimPlaces is not { } places) { Say(T("There is no sea near this place"), Bad); return; }
        int own = Inside(now, power, places, now.Tick + power.Warning, true), theirs = Inside(now, power, places, now.Tick + power.Warning, false);
        Say(theirs > 0 ? T($"Enemies: {theirs}") : T("No enemy seen here"), theirs > 0 ? Gold : Quiet);
        if (own > 0) Say(T($"Your own: {own}"), Bad);
        NameRings(power, place);
        if (power.Works == Works.Wave) Say(Battle.Tides.Phase(now.Tick + power.Warning) == TidePhase.Flood ? T("High water: reaches high ground") : T("Only low ground"), Sea);

        void Say(string text, Color colour)
        {
            _about.Add((text, colour));
            Said += text + "\n";
        }
    }

    /// <summary>What the two circles mean, written on their upper edges.</summary>
    private void NameRings(Power power, Vector3 place)
    {
        if (power.Aim is Aim.Line or Aim.Way || power.Spread > 0 || power.Inner <= 0) return;
        Name(power.Inner / 1000f, T("FULL DAMAGE"), Bad);
        Name(power.Reach / 1000f, power.Fallout > 0 ? T("LESS DAMAGE, FALLOUT") : T("LESS DAMAGE"), Gold);

        void Name(float reach, string text, Color colour)
        {
            Vector3 edge = place + new Vector3(0, 1, -reach);
            if (Battle.Camera.IsPositionBehind(edge)) return;
            Vector2 at = Battle.Camera.UnprojectPosition(edge);
            var box = new Rect2(at.X - Wide(text, Kit.Small, Strong) / 2 - 9, at.Y - 29, Wide(text, Kit.Small, Strong) + 18, 26);
            bool full = colour == Bad;
            Part(this, box, full ? Kit.Alarm : new Color(Dark, 0.88f), full ? Kit.Rest : new Color(Gold, 0.7f), 1.5f);
            Plain(this, new Vector2(at.X, box.End.Y - 7), text, Kit.Small, full ? Colors.White : colour, HorizontalAlignment.Center, Strong);
        }
    }
}
