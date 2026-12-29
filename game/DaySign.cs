using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A small sign beside the tide clock: sun, dusk or moon, and when the time goes on, how long still. A match by day has none.</summary>
public sealed partial class DaySign(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    /// <summary>Where it stands, right of the clock. The weather is beside it. With large letters there is room for one, and then the weather goes before.</summary>
    public Rect2 Box { get { Rect2 clock = Hud.Part<TideClock>().Box; return new Rect2(clock.End.X + 8, clock.Position.Y, Battle.Match.World.Day.Choice == DayChoice.Changing ? 100 : 56, Battle.Match.World.Day.Choice == DayChoice.Changing ? 88 : 56); } } // an hour that stays needs no room for a time
    /// <summary>Whether it stands there now.</summary>
    public bool Stands => Shown != null && (Hud.Part<WeatherSign>().HasRoom || Battle.Match.World.Sky.Known(Battle.Now.Tick).Kind == WeatherKind.Clear);

    /// <summary>What it says now, for the self-test: null when it is not there. The time is empty when the hour stays.</summary>
    public (Daylight Light, string Time)? Shown { get; private set; }

    public static string NameOf(Daylight light) => light switch { Daylight.Day => T("Day", "time of day"), Daylight.Dusk => T("Dusk"), _ => T("Night") };
    /// <summary>The name of a choice before the match.</summary>
    public static string NameOf(DayChoice day) => day switch { DayChoice.Changing => T("Day and night"), DayChoice.Day => NameOf(Daylight.Day), DayChoice.Dusk => NameOf(Daylight.Dusk), _ => NameOf(Daylight.Night) };
    public static string IconOf(Daylight light) => light switch { Daylight.Day => "sun", Daylight.Dusk => "dusk", _ => "moon" };
    private static Color ColourOf(Daylight light) => light switch { Daylight.Day => new("ffe08a"), Daylight.Dusk => new("ffab6b"), _ => new("b9d0ff") };

    protected override void Paint(Snapshot now)
    {
        Shown = null;
        DayClock clock = Battle.Match.World.Day;
        if (clock.Choice == DayChoice.Day) return;
        Daylight light = clock.At(now.Tick);
        bool stays = clock.Choice != DayChoice.Changing;
        int left = stays ? 0 : clock.NextAt(now.Tick) - now.Tick + Tide.TicksPerSecond - 1;
        string time = stays ? "" : Minutes(left);
        Shown = (light, time);
        Rect2 box = Box;
        if (!Stands || Hud.Part<WildSign>().NeedsAll) return;
        Look.Box(this, box);
        Icon(this, IconOf(light), new Vector2(box.GetCenter().X, stays ? box.GetCenter().Y : box.Position.Y + 28), 36, ColourOf(light));
        if (!stays) Plain(this, new Vector2(box.GetCenter().X, box.Position.Y + 70), time, Kit.Title, left < 30 * Tide.TicksPerSecond ? Gold : Ink, HorizontalAlignment.Center, Title);
        Button(box, _ => { }, TipOf(light));
    }

    /// <summary>What the dark takes, in numbers.</summary>
    private static Tip TipOf(Daylight light)
    {
        Gloom gloom = Gloom.Of(light);
        (string, string, Color)[] takes = light == Daylight.Day ? [] :
        [
            (N("Sight"), T($"-{100 - gloom.Sight}%, but not for buildings with power"), Ink),
            (N("Hidden units"), T($"-{100 - gloom.Finds}% distance to find them"), Ink),
            (N("Aircraft"), T($"-{100 - gloom.Aircraft}% when the target has no light"), Ink),
        ];
        return new Tip(NameOf(light), "", Card: takes.Length == 0 ? null : new TipCard([], takes, "", Ink, ""));
    }
}
