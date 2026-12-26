using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player owns in a match with bases: brine-fire and income, power, and how large the army is. It stands between the minimap and the build menu, beside the prices.</summary>
public sealed partial class ResourcePanel(Hud hud) : HudPart(hud)
{
    public const int High = 50;
    private float _shown = -1; // the money counts up and down, so that a change is seen

    public Rect2 Frame => new(Hud.MapFrame.Position.X, Hud.MapFrame.End.Y + 6, Hud.MapFrame.Size.X, High);

    public override void _Process(double delta)
    {
        if (Battle.Base is { } own) _shown = _shown < 0 || Math.Abs(own.Money - _shown) < 1 ? own.Money : Mathf.Lerp(_shown, own.Money, 1 - Mathf.Exp(-9 * (float)delta));
        base._Process(delta);
    }

    /// <summary>Where the bar of the power is, for the self-test.</summary>
    public Rect2 PowerBar { get; private set; }

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base is not { } own) return;
        var box = Frame;
        Box(this, box);
        Area(box);
        bool poor = own.Jobs.Any(j => j.State == JobState.NoMoney), low = own.LowPower;
        bool beat = Clock % 0.8 < 0.4;
        // Nothing on the open page can be paid for, or a job waits for money.
        int[] offers = own.Offers(Battle.OpenTab);
        bool empty = offers.Length > 0 && offers.All(t => own.Price[t] > own.Money);

        if (own.Unlimited) Part(0, 126, "vent", Gold, "Unlimited", 21, Gold, Battle.Match.Players.Length > 2 ? "For everybody" : "For both sides", Quiet, new Tip("Brine-fire", "Nobody runs out of it in this match, the computer included."));
        else Part(0, 126, "vent", Gold, $"{Mathf.RoundToInt(_shown):N0}", 25, poor ? beat ? Bad : Danger : empty ? Bad : Gold, poor ? "Work stopped" : $"+{own.Income:N0} / min", poor ? Bad : own.Income > 0 ? Good : Quiet,
            new Tip("Brine-fire", poor ? "There is not enough for what is being built. The work goes on when money comes in." : $"Everything is paid with it, bit by bit while it is built. {(Battle.Match.HasGold ? "Extractors on vents, gold trucks and oil refineries earn it, and so does salvage." : "Brine extractors on vents earn it, and so does salvage.")}"));
        int spare = own.PowerMade - own.PowerUsed;
        Color power = low ? beat ? Danger : Bad : spare * 8 < own.PowerMade ? Gold : new Color("8fd6ff");
        // Power is a bar: how much of what the plants make is used. When it is not enough, the bar is red, and a line shows how far the power goes.
        const float start = 126, length = 150;
        Rule(start);
        Icon(this, "ability", box.Position + new Vector2(start + 19, High / 2f), 23, power);
        PowerBar = new Rect2(box.Position + new Vector2(start + 35, 10), length - 47, 14);
        float most = Math.Max(1, Math.Max(own.PowerMade, own.PowerUsed));
        DrawRect(PowerBar, new Color(0, 0, 0, 0.55f));
        DrawRect(new Rect2(PowerBar.Position, PowerBar.Size.X * own.PowerUsed / most, PowerBar.Size.Y), power);
        DrawRect(new Rect2(PowerBar.Position, PowerBar.Size.X * own.PowerUsed / most, 5), new Color(1, 1, 1, 0.22f));
        for (int n = 1; n < 5; n++) DrawRect(new Rect2(PowerBar.Position.X + PowerBar.Size.X * n / 5 - 0.5f, PowerBar.Position.Y, 1, PowerBar.Size.Y), new Color(0, 0, 0, 0.35f));
        if (low) DrawRect(new Rect2(PowerBar.Position.X + PowerBar.Size.X * own.PowerMade / most - 1, PowerBar.Position.Y - 3, 2, PowerBar.Size.Y + 6), Ink);
        DrawRect(PowerBar.Grow(1), new Color(low ? Danger : Line, 0.9f), false, 1);
        Plain(this, new Vector2(PowerBar.Position.X, box.Position.Y + 40), $"{own.PowerUsed} / {own.PowerMade}", 14, low ? Bad : Ink, font: Strong);
        Plain(this, new Vector2(PowerBar.End.X, box.Position.Y + 40), low ? "slow" : $"+{spare}", 13, low ? Bad : Quiet, HorizontalAlignment.Right, Strong);
        Button(new Rect2(box.Position.X + start, box.Position.Y, length, High), _ => { }, new Tip(low ? "Too little power" : "Power",
            low ? $"{-spare} short: everything is built at half speed and turrets do not fire. Build another power plant." : $"Your buildings use {own.PowerUsed} of the {own.PowerMade} that your power plants make. {spare} to spare."));
        Part(276, 84, "tank", new Color("c9dae2"), $"{own.Supply:N0}", 21, Ink, "Army", Quiet,
            new Tip("Army", "What the units count for together. Larger units count for more. There is no limit: make as many as you can pay for."));

        void Rule(float left) => DrawRect(new Rect2(box.Position.X + left, box.Position.Y + 9, 1, High - 18), new Color(Line, 0.6f));

        void Part(float left, float wide, string icon, Color light, string value, int size, Color colour, string about, Color quiet, Tip tip)
        {
            Vector2 at = box.Position + new Vector2(left + 10, 0);
            if (left > 0) Rule(left);
            Icon(this, icon, at + new Vector2(10, High / 2f - 2), 23, light);
            float room = wide - 38;
            while (size > Least && Wide(value, size, Title) > room) size--;
            int small = 13;
            while (small > 11 && Wide(about, small, Strong) > room) small--;
            Plain(this, at + new Vector2(26, 27), value, size, colour, font: Title);
            Plain(this, at + new Vector2(26, 41), about, small, quiet, font: Strong);
            Button(new Rect2(box.Position.X + left, box.Position.Y, wide, High), _ => { }, tip);
        }
    }
}
