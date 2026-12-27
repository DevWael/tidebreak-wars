using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The public countdowns of all weapons of mass destruction, under the tide clock, and the time until a strike hits. A click
/// on the own one starts to aim. At the mouse it says what a strike would do there.
/// </summary>
public sealed partial class PowerPanel(Hud hud) : HudPart(hud)
{
    private const int High = 46, Gap = 8, Short = 164;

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
        float y = Hud.Part<TideClock>().Box.End.Y + 8, all = plates.Sum(p => WideOf(p.Type) + Gap) - Gap, x = Size.X / 2 - all / 2;
        // Many players have many plates: then they are short ones, in as many rows as it takes between the panels at both sides.
        float room = Math.Max(Short, 2 * Math.Min(Size.X / 2 - 462, Hud.MapFrame.Position.X - 16 - Size.X / 2));
        if (Battle.Match.Players.Length > 2 && all > room)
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
        if (plates.Count > 0) y += High + 8;
        foreach (StrikeState strike in coming) { PaintStrike(now, strike, y); y += 60; }
        Bottom = y - 6;
        if (Battle.Aiming >= 0) PaintAdvice(now);
        else if (Battle.Steering && !Battle.PointerOnScreen) Plate(this, GetViewport().GetMousePosition() + new Vector2(34, 30), "It follows your mouse. A right-click lets it go", 17, Gold);
    }

    private string NameOf(int type) => Battle.Match.World.Types[type].Name;
    private float WideOf(int type) => Wide(NameOf(type), 17, Strong) + 172;

    private void PaintPlate(Snapshot now, PowerState power, int type, Rect2 box, bool shortened = false)
    {
        bool own = power.Player == Battle.Player, ready = power.Left == 0 && !power.Held, aiming = own && Battle.Aiming == type, soon = !ready && power.Left < 60 * Tide.TicksPerSecond;
        Color side = Sides.Colour(power.Team), light = ready ? own ? Gold : Danger : power.Held ? Quiet : soon && !own ? Danger : Ink;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
        Box(this, box);
        Turn(this, box);
        if (ready || aiming) Part(this, box.Grow(-4), new Color(light, aiming ? 0.35f : 0.10f + 0.16f * beat), light, 1.5f);
        // How far it is, as a line along the bottom.
        Bar(this, new Rect2(box.Position.X + 8, box.End.Y - 9, box.Size.X - 16, 3), 1 - power.Left / (float)power.Needed, power.Held ? Quiet : side);
        if (Nation.Find(Battle.Match.Setup.Players[power.Player].Country) is { } nation) SetupScreen.DrawFlag(this, nation.Flag, new Rect2(box.Position + new Vector2(9, 8), 40, 26));
        else Icon(this, "flag", box.Position + new Vector2(28, 21), 22, side);
        Icon(this, IconOf(type), box.Position + new Vector2(66, 21), 25, light);
        if (Sides.Many) Sides.Draw(this, box.Position + new Vector2(48, 33), 6, power.Team);
        if (!shortened) Plain(this, box.Position + new Vector2(84, 27), NameOf(type), 17, own ? Ink : side.Lightened(0.3f), font: Strong);
        string time = ready ? "READY" : power.Held ? "HELD" : Minutes(power.Left + Tide.TicksPerSecond - 1);
        Plain(this, new Vector2(box.End.X - 12, box.Position.Y + 29), time, 25, light, HorizontalAlignment.Right, Title);
        string who = Sides.Enemy(power.Team), whose = Sides.Whose(power.Team);
        string about = own
            ? ready ? $"Click or press {Keys.Name(Act.Power)}, then choose a target. Everybody sees it and has {Rules.Power.Of(Battle.Match.World.Types[type])!.Warning / Tide.TicksPerSecond} seconds to leave." : power.Hacked ? "A hacker has stopped it. One hit on him ends that." : power.Held ? "The countdown stands still. It needs power, and dry feet." : "The enemy sees this countdown too, and where the building stands."
            : ready ? $"{who} can strike at any moment. Spread out, and destroy the building." : power.Hacked ? $"A hacker holds {whose} countdown." : power.Held ? $"{(Sides.Many ? Sides.Whose(power.Team) : "The enemy's")} countdown stands still: {(Sides.Many ? "it" : "he")} has too little power." : $"{who} can strike when this is over. Destroy the building, or {(Sides.Many ? "its" : "his")} power plants, before that.";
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
        string text = $"IMPACT IN {Math.Max(0, left):0}", more = inside > 0 ? $"{inside} of yours {(inside == 1 ? "is" : "are")} in the red area" : "Nothing of yours is in the red area";
        float wide = Math.Max(Wide(text, 34, Title), Wide(more, 17, Strong)) + 60;
        var box = new Rect2(Size.X / 2 - wide / 2, y, wide, 54);
        Part(this, box, new Color(0.20f, 0.02f, 0.01f, 0.86f), new Color(Danger, 0.6f + 0.4f * Mathf.Sin((float)Clock * 9)), 2);
        Plain(this, new Vector2(Size.X / 2, y + 31), text, 34, Danger.Lightened(0.15f), HorizontalAlignment.Center, Title);
        Plain(this, new Vector2(Size.X / 2, y + 48), more, 16, inside > 0 ? new Color("ffd9a0") : Quiet, HorizontalAlignment.Center, Strong);
        Button(box, _ => Battle.LookAt(new Vector2(strike.Places[0].X, strike.Places[0].Z)), new Tip("A strike is on its way", Escape(strike.Power)));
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
    private static string Escape(Power power) => "A click shows the place. " + power.Works switch
    {
        Works.Wave => "The wave takes everything that stands lower than its top. Drive up to high ground, or out to the side.",
        Works.Hits when power.Aim == Aim.Line => "Heavy rods fall along the line. Drive out to the side.",
        Works.Hits when power.Health > 0 => "A giant bomber brings one huge bomb. Anti-air, fighters and ships can shoot it down on its way.",
        Works.Hits when power.Spread > 0 => "Many rockets fall all over the red area. Each one is small, so repair what they hit.",
        Works.Shells => "One shell falls after the other, and the enemy leads them. Keep moving.",
        Works.Beam => "A beam burns what it touches, and the enemy leads it. Scatter to all sides.",
        Works.Bolts => "Lightning strikes at random, harder over water and where units stand. Leave the circle, and the sea first.",
        Works.Storm => "A storm of ash crosses the map. Nobody inside can aim. Drive out to the side.",
        Works.Swarm => "Drones look for your units in the red area. Anti-air shoots them down one by one.",
        _ => "Everything in the red area is hurt, most in the middle.",
    };

    private static readonly string[] Counted = ["first", "second", "third", "fourth"];

    /// <summary>What the next click means.</summary>
    private static string NextClick(Power power, int clicks) => power.Aim switch
    {
        Aim.Line => clicks == 0 ? "Click the middle of the line, or draw it" : "Click where it should lead",
        Aim.Way when power.Works == Works.Wave => clicks == 0 ? "Click where the wave should come from, or draw its way" : "Click where it should run",
        Aim.Way => clicks == 0 ? "Click where it begins, or draw its way" : "Click where it should go",
        Aim.Places => $"Choose the {Counted[clicks]} of {power.Shots} targets",
        Aim.Steered => "Click where it begins. Then lead it with the mouse",
        _ => "",
    };

    private void PaintAdvice(Snapshot now)
    {
        if (Battle.AimPlace is not { } place) return;
        Power power = Rules.Power.Of(Battle.Match.World.Types[Battle.Aiming])!;
        if (NextClick(power, Battle.AimClicks.Count) is { Length: > 0 } next) Say(next, Ink);
        if (Battle.AimPlaces is not { } places) { Say("There is no sea near this place", Bad); return; }
        int own = Inside(now, power, places, now.Tick + power.Warning, true), theirs = Inside(now, power, places, now.Tick + power.Warning, false);
        Say(theirs > 0 ? $"Hits {theirs} known enemy {(theirs == 1 ? "target" : "targets")}" : "No known enemy here", theirs > 0 ? Gold : Quiet);
        Say(own > 0 ? $"Also hits {own} of your own" : "None of yours", own > 0 ? Bad : Good);
        NameRings(power, place);
        if (power.Works == Works.Wave) Say(Battle.Tides.Phase(now.Tick + power.Warning) == TidePhase.Flood ? "At Flood it reaches the plateaus" : Battle.Tides.Still ? "At low water it sweeps the flats, not the plateaus" : "At Flood it would reach higher ground", Sea);
        if (power.Fallout > 0 && now.Knows(place))
        {
            Map map = Battle.Match.World.Map;
            int cell = Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000)), hits = now.Tick + power.Warning;
            string sea = map.Clock.Level(hits) > map.Ground[cell] ? "Over water: no fallout" : map.Ground[cell] >= Tide.FloodLevel ? "High ground: fallout stays a full minute" : Washes(map, map.Ground[cell], hits) is var ticks && ticks < power.FalloutLasts ? $"The sea washes the fallout away after {Minutes(ticks)}" : "Fallout for a full minute";
            Say(sea, Sea);
        }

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
        Name(power.Inner / 1000f, "FULL DAMAGE", Bad);
        Name(power.Reach / 1000f, power.Fallout > 0 ? "LESS DAMAGE, FALLOUT" : "LESS DAMAGE", Gold);

        void Name(float reach, string text, Color colour)
        {
            Vector3 edge = place + new Vector3(0, 1, -reach);
            if (Battle.Camera.IsPositionBehind(edge)) return;
            Vector2 at = Battle.Camera.UnprojectPosition(edge);
            var box = new Rect2(at.X - Wide(text, 17, Strong) / 2 - 9, at.Y - 29, Wide(text, 17, Strong) + 18, 26);
            bool full = colour == Bad;
            Part(this, box, full ? new Color("a81f14") : new Color(Dark, 0.88f), full ? new Color("ffe9e2") : new Color(Gold, 0.7f), 1.5f);
            Plain(this, new Vector2(at.X, box.End.Y - 7), text, 17, full ? Colors.White : colour, HorizontalAlignment.Center, Strong);
        }
    }

    /// <summary>Ticks from a moment until the sea stands higher than a place.</summary>
    private static int Washes(Map map, int ground, int from)
    {
        for (int t = 0; t < map.Clock.Cycle; t += Tide.TicksPerSecond) if (map.Clock.Level(from + t) > ground) return t;
        return int.MaxValue;
    }
}
