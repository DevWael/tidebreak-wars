using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A small sign beside the tide clock: which weather comes, and in how long, or which one lasts, and how long still. It is only there in the minute before and while it lasts.</summary>
public sealed partial class WeatherSign(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    /// <summary>Where it stands, right of the clock, and of the sign of the hour when there is one.</summary>
    public Rect2 Box { get { Rect2 clock = Hud.Part<TideClock>().Box; return new Rect2(clock.End.X + (Battle.Match.World.Day.Choice != DayChoice.Day && HasRoom ? 114 : 8), clock.Position.Y, 100, 88); } }
    /// <summary>Whether two signs fit between the clock and the small map.</summary>
    public bool HasRoom => Hud.Part<TideClock>().Box.End.X + 220 < Hud.MapFrame.Position.X;

    /// <summary>What it says now, for the self-test: the weather, whether it lasts already, and the time.</summary>
    public (WeatherKind Kind, bool Lasts, string Time) Shown { get; private set; }

    public static string NameOf(WeatherKind kind) => kind switch { WeatherKind.Fog => T("Fog", "weather"), WeatherKind.Rain => T("Rain", "weather"), WeatherKind.Snow => T("Snowstorm"), WeatherKind.Sand => T("Sandstorm"), _ => "" };
    public static string IconOf(WeatherKind kind) => kind switch { WeatherKind.Fog => "w-fog", WeatherKind.Rain => "w-rain", WeatherKind.Snow => "w-snow", _ => "w-sand" };
    private static Color ColourOf(WeatherKind kind) => kind switch { WeatherKind.Fog => new("dfe8ec"), WeatherKind.Rain => new("8fc8f5"), WeatherKind.Snow => new("ffffff"), _ => new("f2bf73") };

    protected override void Paint(Snapshot now)
    {
        Spell spell = Battle.Match.World.Sky.Known(now.Tick);
        Shown = default;
        if (spell.Kind == WeatherKind.Clear || Hud.Part<WildSign>().NeedsAll) return;
        bool lasts = now.Tick >= spell.From;
        int left = (lasts ? spell.Until : spell.From) - now.Tick + Tide.TicksPerSecond - 1;
        string time = Minutes(left);
        Shown = (spell.Kind, lasts, time);
        Rect2 box = Box;
        Look.Box(this, box);
        Color colour = ColourOf(spell.Kind);
        // While it lasts the sign is filled and runs empty. Before that it is only an outline, and gold like all that is about to come.
        if (lasts)
        {
            Look.Part(this, box.Grow(-5), new Color(colour, 0.16f), new Color(colour, 0.6f));
            var bar = new Rect2(box.Position.X + 12, box.End.Y - 15, box.Size.X - 24, 4);
            DrawRect(bar, new Color(0, 0, 0, 0.5f));
            float share = Mathf.Clamp((spell.Until - now.Tick) / (float)(spell.Until - spell.From), 0, 1);
            DrawRect(Language.Rtl ? new Rect2(bar.End.X - bar.Size.X * share, bar.Position.Y, bar.Size.X * share, 4) : new Rect2(bar.Position, new Vector2(bar.Size.X * share, 4)), colour);
        }
        else if (left < 10 * Tide.TicksPerSecond && Clock % 1 < 0.5) Look.Part(this, box.Grow(-5), new Color(Gold, 0.14f), Gold);
        Icon(this, IconOf(spell.Kind), new Vector2(box.GetCenter().X, box.Position.Y + 27), 36, colour);
        Plain(this, new Vector2(box.GetCenter().X, box.Position.Y + 67), time, Kit.Title, lasts ? Ink : Gold, HorizontalAlignment.Center, Title);
        Button(box, _ => { }, TipOf(spell.Kind));
    }

    /// <summary>What it takes, in numbers. What stays as it is does not stand there.</summary>
    private static Tip TipOf(WeatherKind kind)
    {
        Toll toll = Toll.Of(kind);
        (string, int)[] takes = [(N("Sight"), toll.Sight), (N("Speed"), toll.Speed), (N("Aircraft"), toll.Aircraft), (N("Lasers"), toll.Lasers)];
        return new Tip(NameOf(kind), "", Card: new TipCard([], [.. takes.Where(t => t.Item2 < 100).Select(t => (t.Item1, $"-{100 - t.Item2}%", Ink))], "", Ink, ""));
    }
}
