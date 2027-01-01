using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The public countdowns of all weapons of mass destruction, small and quiet at the end of the tide clock, and the time until a strike hits. A click
/// on the own one starts to aim. In its last minute the clock itself has the weapon of an enemy. At the mouse it says what a strike would do there.
/// </summary>
public sealed partial class PowerPanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    /// <summary>Where its last line ends on the screen. The messages go below it.</summary>
    public float Bottom { get; private set; }

    /// <summary>The plate of the player, for the self-test.</summary>
    public Rect2? Own { get; private set; }
    /// <summary>Whose weapons have a flag, for the self-test.</summary>
    public Dictionary<int, Rect2> Flags { get; } = [];
    /// <summary>The last lines at the mouse, for the self-test.</summary>
    public string Said { get; private set; } = "";
    /// <summary>What a strike would do at the mouse, for the strip at the bottom: nothing may lie on the target.</summary>
    public IReadOnlyList<(string Text, Color Colour)> About => _about;
    private readonly List<(string Text, Color Colour)> _about = [];

    protected override void Paint(Snapshot now)
    {
        Own = null;
        Flags.Clear();
        Said = "";
        _about.Clear();
        StrikeState[] coming = [.. now.Strikes.Where(s => s.Done == 0)];
        TideClock clock = Hud.Part<TideClock>();
        float y = Hud.Part<HarbourPanel>().Bottom + 8;
        for (int n = 0; n < Hud.Alarms.Columns; n++)
        {
            (PowerState power, int type) = Hud.Alarms.Weapons[n];
            // On a small screen with large letters there is room for one: then two share it, so that the bomb of an enemy keeps its time.
            if (Hud.Alarms.Columns == 1 && Hud.Alarms.Weapons.Count > 1) PaintTwo(new Rect2(clock.Main.End.X, 0, TideClock.Column, clock.Main.Size.Y));
            else PaintSmall(power, type, new Rect2(clock.Main.End.X + n * TideClock.Column, 0, TideClock.Column, clock.Main.Size.Y), n == Hud.Alarms.Columns - 1 ? n + 1 : -1);
        }
        foreach (StrikeState strike in coming) { PaintStrike(now, strike, y); y += Language.Rtl ? 66 : 60; }
        Bottom = y - 6 + clock.HitTakes;
        if (Battle.Aiming >= 0) PaintAdvice(now);
        else if (Battle.Steering && !Battle.PointerOnScreen) Plate(this, GetViewport().GetMousePosition() + new Vector2(34, 30), Pad.InUse ? T("Move the pointer") : T("Move the mouse to steer"), Kit.Small, Gold);
    }

    private string NameOf(int type) => Battle.Match.World.Types[type].Name;

    private bool IsOwn(PowerState power) => power.Player == Battle.Player && Battle.Replay == null;
    /// <summary>Of an ally: nobody has to destroy it.</summary>
    private bool IsFriends(PowerState power) => power.Team == Sides.Own && !IsOwn(power) && Battle.Replay == null;
    private string Owner(PowerState power) => IsFriends(power) ? T(Sides.NationOf(power.Player)?.Name ?? "Ally") : Sides.Enemy(power.Team);
    internal bool Lights(PowerState power, int type) => Hud.Alarms.Lights(power.Left == 0 ? AlarmKind.WeaponReady : AlarmKind.Weapon, Alarms.WeaponOf(power.Player, type));

    /// <summary>The time of another one's weapon that stands still: darker, so that nobody waits for it.</summary>
    private static Color Stands => new(Quiet, 0.45f);

    internal static string TimeOf(PowerState power) => power.Left == 0 && !power.Held ? T("READY") : Minutes(power.Left + Tide.TicksPerSecond - 1);

    /// <summary>A small sign and the time on the steel of the clock. White and still; only the own one is green when it is ready.</summary>
    /// <param name="more">From here on the others are only told in the card under the mouse.</param>
    private void PaintSmall(PowerState power, int type, Rect2 box, int more)
    {
        bool own = IsOwn(power), ready = power.Left == 0 && !power.Held;
        Lights(power, type); // it never does here, but it is seen
        Color light = ready && own ? Good : Hovers(box) ? Ink : Quiet;
        if (own && Battle.Aiming == type) Part(this, box.Grow(-5), Kit.Lit);
        Slab.Line(this, new Vector2(box.Position.X, 12), new Vector2(box.Position.X, box.End.Y - 20));
        // When both sides have one, that of the enemy has his colour: two equal signs with two times cannot be told apart.
        bool tell = !own && !IsFriends(power) && Hud.Alarms.Weapons.Any(w => IsOwn(w.Power) || IsFriends(w.Power));
        Icon(this, IconOf(type), new Vector2(box.GetCenter().X, 32), 28, tell ? Sides.Colour(power.Team) : light);
        string time = TimeOf(power);
        // The own one that stands still for want of power looks like one that runs, unless its time says so.
        Plain(this, new Vector2(box.GetCenter().X, 68), time, Menu.Letters(time, Kit.Text, box.Size.X - 6, Title, true), own && power.Held ? Bad : power.Held ? Stands : light, HorizontalAlignment.Center, Title);
        if (Sides.Many) Sides.Draw(this, new Vector2(box.GetCenter().X + 20, 18), 5, power.Team);
        int left = more < 0 ? 0 : Hud.Alarms.Weapons.Count - more;
        // Whose it is: his flag. A player took the silo of his friend for a bomb that falls on himself (docs/second-stranger.md).
        if (!own && Battle.Replay == null && !Sides.Many && Sides.NationOf(power.Player) is { } nation) Owned(nation.Flag, new Rect2(box.GetCenter().X - (left > 0 ? 24 : 12), 74, 24, 16), IsFriends(power) ? Good : Bad);
        if (left > 0) Plain(this, new Vector2(box.GetCenter().X + (own || Sides.Many ? 0 : 14), 88), $"+{left}", Kit.Small, Quiet, HorizontalAlignment.Center, Title);
        Tip tip = TipOf(power, type);
        if (left > 0) tip = tip with { Text = tip.Text + "\n" + string.Join("\n", Hud.Alarms.Weapons.Skip(more).Select(w => $"{Owner(w.Power)}: {T(NameOf(w.Type))} {TimeOf(w.Power)}")) }; // no text
        Button(box, _ => Press(power, type), tip);
        if (own) Own = box;

        void Owned(Texture2D flag, Rect2 at, Color frame)
        {
            Flags[power.Player] = at;
            DrawRect(at.Grow(1.5f), frame);
            DrawTextureRect(flag, at, false);
        }
    }

    /// <summary>Two weapons above each other: a small sign and the time. Below the enemy's lies a line in red, below that of an ally one in green. The card says the rest.</summary>
    private void PaintTwo(Rect2 box)
    {
        Slab.Line(this, new Vector2(box.Position.X, 12), new Vector2(box.Position.X, box.End.Y - 20));
        for (int n = 0; n < 2; n++)
        {
            (PowerState power, int type) = Hud.Alarms.Weapons[n];
            var half = new Rect2(box.Position.X, 6 + n * 38, box.Size.X, 38);
            bool own = IsOwn(power), ready = power.Left == 0 && !power.Held;
            Lights(power, type);
            Color light = ready && own ? Good : Hovers(half) ? Ink : Quiet, whose = Sides.Many ? Sides.Colour(power.Team) : IsFriends(power) ? Good : Bad;
            if (own && Battle.Aiming == type) Part(this, half.Grow(-3), Kit.Lit);
            Icon(this, IconOf(type), new Vector2(half.Position.X + 14, half.GetCenter().Y), 19, own ? light : whose);
            string time = TimeOf(power);
            Plain(this, new Vector2(half.Position.X + 26, half.GetCenter().Y + 6), time, Menu.Letters(time, Kit.Text, 31, Title, true), own && power.Held ? Bad : own ? light : power.Held ? Stands : Ink, font: Title);
            if (!own) DrawRect(new Rect2(half.Position.X + 6, half.End.Y - 5, half.Size.X - 18, 2), whose);
            Tip tip = TipOf(power, type);
            if (n == 1 && Hud.Alarms.Weapons.Count > 2) tip = tip with { Text = tip.Text + "\n" + string.Join("\n", Hud.Alarms.Weapons.Skip(2).Select(w => $"{Owner(w.Power)}: {T(NameOf(w.Type))} {TimeOf(w.Power)}")) }; // no text
            Button(half, _ => Press(power, type), tip);
            if (own) Own = half;
        }
    }

    internal void Press(PowerState power, int type) { if (IsOwn(power)) Battle.AimStrike(type); else LookAt(Battle.Now, type, power.Player); }

    internal Tip TipOf(PowerState power, int type)
    {
        bool own = IsOwn(power), ready = power.Left == 0 && !power.Held;
        string about = own
            ? ready ? T("Click, then choose a target.") : power.Hacked ? T("Hacked. Shoot the hacker.") : power.Held ? T("Stopped. It needs power and dry ground.") : T("The enemy sees this too. Protect it.")
            : power.Hacked ? T("Stopped by a hacker.") : power.Held ? T("Stopped: not enough power.") : IsFriends(power) ? "" : ready ? T("Ready to strike. Destroy it!") : T("Destroy it, or the power plants, in time.");
        return new Tip(own ? NameOf(type) : $"{Owner(power)}: {T(NameOf(type))}", about, own ? Act.Power : null); // no text
    }

    /// <summary>A click on the enemy's countdown shows where the building stands.</summary>
    private void LookAt(Snapshot now, int type, int player)
    {
        for (int i = 0; i < now.Count; i++)
            if ((now.Alive[i] || now.Remembered[i]) && now.Type[i] == type && now.Player[i] == player) { Battle.LookAt(new Vector2(now.Place[i].X, now.Place[i].Z)); return; }
    }

    internal string IconOf(int type) => Rules.Power.Of(Battle.Match.World.Types[type]) is { Nuclear: false } power ? power.Id : "nuclear";

    private void PaintStrike(Snapshot now, StrikeState strike, float y)
    {
        float left = (strike.Start + strike.Power.Warning - now.Tick) / (float)Tide.TicksPerSecond;
        int inside = Inside(now, strike.Power, [.. strike.Places.Select(p => ((int)(p.X * 1000), (int)(p.Z * 1000)))], strike.Start + strike.Power.Warning, true, Battle.Replay == null);
        int friends = inside > 0 || Battle.Replay != null ? 0 : Inside(now, strike.Power, [.. strike.Places.Select(p => ((int)(p.X * 1000), (int)(p.Z * 1000)))], strike.Start + strike.Power.Warning, true);
        string text = T($"IMPACT IN {Math.Max(0, left):0}"), more = inside > 0 ? P(inside, $"{inside} of yours in danger!", $"{inside} of yours in danger!") : friends > 0 ? T("Your ally is in danger") : Battle.OnlyWatches ? "" : T("None of yours in danger");
        float wide = Math.Max(Wide(text, Kit.Page, Title), Wide(more, Kit.Small, Strong)) + 60;
        var box = new Rect2(Size.X / 2 - wide / 2, y, wide, more == "" ? 44 : Language.Rtl ? 60 : 54); // Arabic letters go further down
        float up = Language.Rtl ? 3 : 0;
        bool lit = Hud.Alarms.Lights(AlarmKind.Strike);
        Part(this, box, lit ? new Color(0.20f, 0.02f, 0.01f, 0.86f) : new Color(Dark, 0.86f), lit ? new Color(Danger, 0.6f + 0.4f * Mathf.Sin((float)Clock * 9)) : Quiet, 2);
        Plain(this, new Vector2(Size.X / 2, y + 31 - up), text, Kit.Page, lit ? Danger.Lightened(0.15f) : Ink, HorizontalAlignment.Center, Title);
        Plain(this, new Vector2(Size.X / 2, y + 48 + up), more, Kit.Small, inside + friends > 0 && lit ? Kit.Changed : Quiet, HorizontalAlignment.Center, Strong);
        Button(box, _ => Battle.LookAt(new Vector2(strike.Places[0].X, strike.Places[0].Z)), new Tip(T("A strike is on its way"), Escape(strike.Power)));
    }

    /// <summary>How many units and buildings stand in a target area, as far as the player knows. For a wave only those on low ground count.</summary>
    /// <param name="hits">The tick of the first hit.</param>
    /// <param name="mine">Without those of the allies.</param>
    private int Inside(Snapshot now, Power power, (int X, int Y)[] places, int hits, bool own, bool mine = false)
    {
        int count = 0;
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] && !now.Remembered[i] || now.Team[i] == Sides.Own != own || mine && now.Player[i] != Battle.Player) continue;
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
