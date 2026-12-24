using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player owns in a match with bases: brine-fire and income, power, and how large the army is.</summary>
public sealed partial class ResourcePanel(Hud hud) : HudPart(hud)
{
    private const int WideBox = 430, High = 70;
    private float _shown = -1; // the money counts up and down, so that a change is seen

    public float Bottom => 12 + High + NationPanel.HighIn(Battle);
    /// <summary>Where the strip with the two flags goes.</summary>
    public static float Edge => 12 + High;

    public override void _Process(double delta)
    {
        if (Battle.Base is { } own) _shown = _shown < 0 || Math.Abs(own.Money - _shown) < 1 ? own.Money : Mathf.Lerp(_shown, own.Money, 1 - Mathf.Exp(-9 * (float)delta));
        base._Process(delta);
    }

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base is not { } own) return;
        var box = new Rect2(16, 12, WideBox, High);
        Box(this, box);
        Area(box);
        Vector2 at = box.Position + new Vector2(18, 0);
        bool poor = own.Jobs.Any(j => j.State == JobState.NoMoney);
        Icon(this, "vent", at + new Vector2(12, 34), 32, Gold);
        if (own.Unlimited) Plain(this, at + new Vector2(32, 42), "Unlimited", 24, Gold, font: Title);
        else
        {
            Plain(this, at + new Vector2(32, 37), $"{Mathf.RoundToInt(_shown):N0}", 29, poor && Clock % 0.8 < 0.4 ? Bad : Gold, font: Title);
            Plain(this, at + new Vector2(32, 56), $"+{own.Income:N0} / min", 15, own.Income > 0 ? Good : Quiet, font: Strong);
        }
        Button(new Rect2(box.Position, 148, High), _ => { }, new Tip("Brine-fire", own.Unlimited ? "Nobody runs out of it in this match, the computer included." : poor ? "There is not enough for what is being built. The work goes on when money comes in." : "Everything is paid with it, bit by bit while it is built. Brine extractors on vents earn it, and so does salvage."));
        DrawRect(new Rect2(box.Position.X + 148, box.Position.Y + 14, 1, High - 28), new Color(Line, 0.6f));

        at.X = box.Position.X + 162;
        bool low = own.LowPower;
        Color power = low ? Clock % 0.8 < 0.4 ? Danger : Bad : new Color("8fd6ff");
        Icon(this, "ability", at + new Vector2(10, 31), 26, power);
        Plain(this, at + new Vector2(28, 37), $"{own.PowerUsed} / {own.PowerMade}", 24, power, font: Title);
        Bar(this, new Rect2(at.X + 28, box.Position.Y + 47, 96, 6), own.PowerUsed / (float)Math.Max(1, Math.Max(own.PowerMade, own.PowerUsed)), power);
        Button(new Rect2(at.X - 12, box.Position.Y, 148, High), _ => { }, new Tip(low ? "Too little power" : "Power", low ? "Everything is built at half speed and turrets do not fire. Build a Fusion Plant." : "What the buildings use, and what they make together."));
        DrawRect(new Rect2(box.Position.X + 304, box.Position.Y + 14, 1, High - 28), new Color(Line, 0.6f));

        at.X = box.Position.X + 318;
        bool full = own.Supply >= own.SupplyLimit;
        Icon(this, "tank", at + new Vector2(10, 32), 25, full ? Gold : new Color("c9dae2"));
        Plain(this, at + new Vector2(28, 37), $"{own.Supply} / {own.SupplyLimit}", 22, full ? Gold : Ink, font: Title);
        Plain(this, at + new Vector2(28, 56), full ? "army full" : "army", 15, Quiet, font: Strong);
        Button(new Rect2(at.X - 12, box.Position.Y, 124, High), _ => { }, new Tip("Army", "What the units count for, and the most that a player may have. Larger units count for more."));
    }
}
