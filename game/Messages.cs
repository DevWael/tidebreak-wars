using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>News in the middle of the screen.</summary>
public sealed partial class Messages(Hud hud) : HudPart(hud)
{
    private readonly List<(string Text, Color Colour, double Until)> _messages = [];
    private readonly List<(Battle.Defeat Defeat, double From)> _defeats = []; // the first one is shown, the others wait
    private const double DefeatStays = 7, DefeatHurries = 3; // seconds; the short time when the next one waits

    /// <summary>The defeat that is shown now and its card, for the self-test.</summary>
    public (Battle.Defeat Defeat, Rect2 Box)? Shown { get; private set; }

    /// <summary>Somebody is out: a card with his flag.</summary>
    public void Add(Battle.Defeat defeat) => _defeats.Add((defeat, _defeats.Count == 0 ? Clock : double.MaxValue));

    public void Add(string text, Color colour)
    {
        _messages.RemoveAll(m => m.Text == text); // the same words twice, one below the other, say nothing more
        _messages.Add((text, colour, Clock + 5));
        if (_messages.Count > 3) _messages.RemoveAt(0);
    }

    public override void _Process(double delta)
    {
        _messages.RemoveAll(m => m.Until < Clock);
        if (_defeats.Count > 0 && Clock - _defeats[0].From > (_defeats.Count > 1 ? DefeatHurries : DefeatStays))
        {
            _defeats.RemoveAt(0);
            if (_defeats.Count > 0) _defeats[0] = (_defeats[0].Defeat, Clock);
        }
        base._Process(delta);
    }

    private const double WatchStays = 8; // s
    private double _watchesSince;

    /// <summary>Where the first message begins on the screen, or nothing when there is none. For the self-test.</summary>
    public float? Top { get; private set; }

    protected override void Paint(Snapshot now)
    {
        // Below the tide clock and all countdowns, never over them.
        float y = Math.Max(Math.Max(Hud.Part<PowerPanel>().Bottom, Hud.Part<FriendsPanel>().Bottom), Hud.Part<Guide>().LossEnds) + 34;
        Top = null;
        Shown = null;
        if (_defeats.Count > 0) Fall(_defeats[0].Defeat, (float)(Clock - _defeats[0].From));
        foreach ((string text, Color colour, double until) in _messages) Say(text, Kit.Text, colour, (float)Math.Clamp((until - Clock) / 0.8, 0, 1));
        // Who watches is told once how to leave, and then he has the field for himself.
        if (!Battle.Watching) _watchesSince = Clock;
        if (Battle.Watching && Battle.Replay == null && Clock - _watchesSince < WatchStays) Say(Pad.InUse ? $"{Pad.Sign(PadKey.Menu)} {T("menu")}" : T("You are watching. Esc: menu"), Kit.Small, Quiet, 1);
        if (Battle.Planning) Say(T($"PLANNING   {Keys.Name(Act.Planning)}: start"), Kit.Text, Gold, 1);
        if (Battle.Frozen && Battle.Replay == null && Battle.Together == null) Say(T("Paused").Caps(), Kit.Text, Gold, 1);
        if (Battle.ShowTide && Battle.Tides.Still) Say(T("No tide in this match"), Kit.Small, Ink, 1);
        else if (Battle.ShowTide) Say(T("Blue: floods later.   Yellow: dries later"), Kit.Small, Ink, 1);

        // The flag, who it is, and what it means now. Green when an enemy is gone, red when it was a friend.
        void Fall(Battle.Defeat defeat, float age)
        {
            Color colour = defeat.Ally ? Bad : Good;
            string over = defeat.Ally ? T("YOUR ALLY IS DEFEATED") : defeat.Nation == null ? T("ENEMY TEAM DEFEATED") : T("ENEMY DEFEATED"), name = T(defeat.Name).Caps();
            if (defeat.Down) over = T("NO BASE");
            if (Battle.Watching) over = T("DEFEATED");
            float strength = Mathf.Clamp(Math.Min(age / 0.2f, (float)(DefeatStays - age) / 0.8f), 0, 1), slide = (1 - Mathf.Clamp(age / 0.2f, 0, 1)) * 24;
            const float flagWide = 92, high = 104;
            float text = Math.Max(Math.Max(Wide(over, Kit.Small, Title), Wide(name, Kit.Page, Title)), Wide(defeat.More, Kit.Small, Strong)), wide = Math.Max(400, text + flagWide + 66);
            var box = new Rect2(Size.X / 2 - wide / 2, y - 26 - slide, wide, defeat.More == "" ? high - 22 : high);
            Top ??= box.Position.Y;
            Shown = (defeat, box);
            Look.Box(this, box, strength);
            Turn(this, box);
            DrawRect(new Rect2(box.Position + new Vector2(3, 24), 3, box.Size.Y - 48), new Color(colour, strength));
            var flag = new Rect2(box.Position.X + 22, box.GetCenter().Y - 29, flagWide, 58);
            if (defeat.Nation is { } nation)
            {
                Look.Unmirrored(this, nation.Flag, flag, new Color(0.72f, 0.72f, 0.70f, strength));
                DrawRect(flag, new Color(colour, strength), false, 2);
            }
            // With several teams the sign says which one, on the flag or in its place.
            if (Sides.Many || defeat.Nation == null) Sides.Draw(this, defeat.Nation == null ? flag.GetCenter() : flag.End - new Vector2(4, 4), defeat.Nation == null ? 24 : 11, defeat.Side, strength);
            float x = flag.End.X + 22, line = box.Position.Y + 28;
            Plain(this, new Vector2(x, line), over, Kit.Small, new Color(colour, strength), font: Title);
            Plain(this, new Vector2(x, line + 34), name, Kit.Page, new Color(Ink, strength), font: Title);
            if (defeat.More != "") Plain(this, new Vector2(x, line + 59), defeat.More, Kit.Small, Kit.Quiet with { A = strength }, font: Strong);
            Straight(this);
            y = box.End.Y + slide + 34;
        }

        void Say(string text, int size, Color colour, float strength)
        {
            float wide = Wide(text, size, Strong) + 36;
            var box = new Rect2(Size.X / 2 - wide / 2, y - size - 3, wide, size + 14);
            Top ??= box.Position.Y;
            Part(this, box, new Color(Dark, 0.84f * strength));
            DrawRect(new Rect2(box.Position.X, box.Position.Y, 3, box.Size.Y), new Color(colour, strength));
            Plain(this, new Vector2(Size.X / 2, y), text, size, new Color(colour, strength), HorizontalAlignment.Center, Strong);
            y += size + 19;
        }
    }
}
