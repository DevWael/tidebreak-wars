using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player owns in a match with bases: brine-fire and income, power, and how large the army is.</summary>
public sealed partial class ResourcePanel(Hud hud) : HudPart(hud)
{
    private const int WideBox = 430, High = 82;
    private float _shown = -1; // the money counts up and down, so that a change is seen

    public float Bottom => 12 + High;

    public override void _Process(double delta)
    {
        if (Battle.Base is { } own) _shown = _shown < 0 || Math.Abs(own.Money - _shown) < 1 ? own.Money : Mathf.Lerp(_shown, own.Money, 1 - Mathf.Exp(-9 * (float)delta));
        base._Process(delta);
    }

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base is not { } own) return;
        var box = new Rect2(16, 12, WideBox, Bottom - 12);
        Box(this, box);
        Area(box);
        bool poor = own.Jobs.Any(j => j.State == JobState.NoMoney), low = own.LowPower, full = own.Supply >= own.SupplyLimit;
        bool beat = Clock % 0.8 < 0.4;
        // Nothing on the open page can be paid for, or a job waits for money.
        int[] offers = own.Offers(Battle.OpenTab);
        bool empty = offers.Length > 0 && offers.All(t => own.Price[t] > own.Money);

        if (own.Unlimited) Part(0, 150, "vent", Gold, "Unlimited", 25, Gold, "For both sides", Quiet, -1, new Tip("Brine-fire", "Nobody runs out of it in this match, the computer included."));
        else Part(0, 150, "vent", Gold, $"{Mathf.RoundToInt(_shown):N0}", 31, poor ? beat ? Bad : Danger : empty ? Bad : Gold, poor ? "Work has stopped" : $"+{own.Income:N0} / min", poor ? Bad : own.Income > 0 ? Good : Quiet, -1,
            new Tip("Brine-fire", poor ? "There is not enough for what is being built. The work goes on when money comes in." : "Everything is paid with it, bit by bit while it is built. Brine extractors on vents earn it, and so does salvage."));
        int spare = own.PowerMade - own.PowerUsed;
        Color power = low ? beat ? Danger : Bad : spare * 8 < own.PowerMade ? Gold : new Color("8fd6ff");
        Part(150, 146, "ability", power, $"{own.PowerUsed} / {own.PowerMade}", 25, power, low ? $"{-spare} short: slow" : $"{spare} to spare", low ? Bad : Quiet, own.PowerUsed / (float)Math.Max(1, Math.Max(own.PowerMade, own.PowerUsed)),
            new Tip(low ? "Too little power" : "Power", low ? "Everything is built at half speed and turrets do not fire. Build another power plant." : "What the buildings use, and what they make together."));
        Color army = full ? Gold : new Color("c9dae2");
        Part(296, 134, "tank", army, $"{own.Supply} / {own.SupplyLimit}", 25, full ? Gold : Ink, full ? "Army is full" : "Army", full ? Gold : Quiet, own.Supply / (float)Math.Max(1, own.SupplyLimit),
            new Tip("Army", "What the units count for, and the most that a player may have. Larger units count for more."));

        void Part(float left, float wide, string icon, Color light, string value, int size, Color colour, string about, Color quiet, float share, Tip tip)
        {
            Vector2 at = box.Position + new Vector2(left + 16, 0);
            if (left > 0) DrawRect(new Rect2(box.Position.X + left, box.Position.Y + 14, 1, High - 26), new Color(Line, 0.6f));
            Icon(this, icon, at + new Vector2(11, 30), 28, light);
            Plain(this, at + new Vector2(30, 40), value, size, colour, font: Title);
            Plain(this, at + new Vector2(30, 60), about, 15, quiet, font: Strong);
            if (share >= 0) Bar(this, new Rect2(at.X, box.Position.Y + 69, wide - 30, 5), share, light);
            Button(new Rect2(box.Position.X + left, box.Position.Y, wide, High), _ => { }, tip);
        }
    }
}
