using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A small sign beside the tide clock: what the land is about to do, and in how long, or how long it still lasts. A click looks there.</summary>
public sealed partial class WildSign(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.1;
    private const int Step = 106; // from one sign beside the clock to the next

    /// <summary>Right of the signs of the hour and of the weather. Where not all of them fit, those two give way: this one comes once or twice in a match.</summary>
    public Rect2 Box
    {
        get
        {
            Rect2 clock = Hud.Part<TideClock>().Box;
            int before = HasRoom ? Others : 0;
            return new Rect2(clock.End.X + 8 + Step * before, clock.Position.Y, 100, 88);
        }
    }

    private int Others => (Battle.Match.World.Day.Choice != DayChoice.Day ? 1 : 0) + (Battle.Match.World.Sky.Known(Battle.Now.Tick).Kind != WeatherKind.Clear ? 1 : 0);
    private bool HasRoom => Hud.Part<TideClock>().Box.End.X + 8 + Step * (Others + 1) < Hud.MapFrame.Position.X;
    /// <summary>Whether the signs of the hour and the weather have to give way now.</summary>
    public bool NeedsAll => Battle.Upheaval != null && !HasRoom;

    /// <summary>The land and the sky warn in amber. Red is the enemy: a red ship with a red way on the map was taken for his landing (docs/second-stranger.md).</summary>
    public static readonly Color Nature = new("ffb04a");

    /// <summary>A sign of the land or of the sky: what it is, by its picture and its name, and the time.</summary>
    internal static void Write(CanvasItem on, Rect2 box, string icon, string name, string time, Color colour, Color ink)
    {
        float middle = box.GetCenter().X;
        Icon(on, icon, new Vector2(middle, box.Position.Y + 20), 28, colour);
        Plain(on, new Vector2(middle, box.Position.Y + 47), name, Shrunk(name, Kit.Small, box.Size.X - 10, Strong), colour, HorizontalAlignment.Center, Strong);
        Plain(on, new Vector2(middle, box.Position.Y + 69), time, Kit.Text, ink, HorizontalAlignment.Center, Title);
    }

    /// <summary>What it says now, for the self-test.</summary>
    public (WildKind Kind, bool Lasts, string Time)? Shown { get; private set; }

    public static string NameOf(WildKind kind) => kind switch { WildKind.Slide => T("Rockfall"), WildKind.Whirl => T("Whirlwind"), WildKind.Sand or WildKind.Dunes => T("Sandstorm"), WildKind.Ship => T("Ghost ship"), WildKind.Fire => T("Forest fire"), _ => T("Volcano") };
    public static string IconOf(WildKind kind) => kind switch { WildKind.Slide => "rockfall", WildKind.Whirl => "whirl", WildKind.Sand or WildKind.Dunes => "w-sand", WildKind.Ship => "ghost-ship", WildKind.Fire => "wood-fire", _ => "volcano" };

    protected override void Paint(Snapshot now)
    {
        Shown = null;
        if (Battle.Upheaval is not { } one) return;
        bool lasts = now.Tick >= one.From;
        int left = (lasts ? one.Until : one.From) - now.Tick + Tide.TicksPerSecond - 1;
        string time = Minutes(left);
        Shown = (one.Kind, lasts, time);
        Rect2 box = Box;
        Hang(box);
        bool lit = !lasts && Hud.Alarms.Lights(AlarmKind.Wild);
        Color fire = lit ? Nature : Ink;
        if (lasts)
        {
            var bar = new Rect2(box.Position.X + 12, box.End.Y - 15, box.Size.X - 24, 4);
            DrawRect(bar, new Color(0, 0, 0, 0.5f));
            float share = Mathf.Clamp((one.Until - now.Tick) / (float)(one.Until - one.From), 0, 1);
            DrawRect(Language.Rtl ? new Rect2(bar.End.X - bar.Size.X * share, bar.Position.Y, bar.Size.X * share, 4) : new Rect2(bar.Position, new Vector2(bar.Size.X * share, 4)), fire);
        }
        else if (lit) Look.Part(this, box.Grow(-6), new Color(Nature, 0.08f + 0.14f * Hud.Alarms.Beat), Nature); // it is a danger from the first moment
        Write(this, box, IconOf(one.Kind), NameOf(one.Kind), time, fire, lit ? Gold : Ink);
        Button(box, _ => Battle.LookAt(PlaceOf(one)), new Tip(NameOf(one.Kind), ""));
    }

    /// <summary>Where to look: the middle of what is in danger, between the peak and the end of the stream.</summary>
    private static Vector2 PlaceOf(Upheaval one) => one.Kind == WildKind.Ship ? new Vector2(one.Line[^2], one.Line[^1]) / 1000 : one.Line.Length == 0 ? new Vector2(one.X, one.Y) / 1000 : (new Vector2(one.X, one.Y) + new Vector2(one.Line[0], one.Line[1])) / 2000;
}
