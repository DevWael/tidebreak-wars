using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player owns in a match with bases: brine-fire and income, power, and how large the army is. It stands between the minimap and the build menu, beside the prices.</summary>
public sealed partial class ResourcePanel(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.05;
    public const int High = 54;
    private float _shown = -1; // the money counts up and down, so that a change is seen

    public Rect2 Frame => new(Size.X - SteelConsole.Wide, Hud.MapFrame.End.Y + 2, SteelConsole.Wide, High);

    public override void _Process(double delta)
    {
        if (Battle.Base is { } own) _shown = _shown < 0 || Math.Abs(own.Money - _shown) < 1 ? own.Money : Mathf.Lerp(_shown, own.Money, 1 - Mathf.Exp(-9 * (float)delta));
        base._Process(delta);
    }

    /// <summary>The card of the power, here and at its bar.</summary>
    internal Tip OfPower(BaseView own) => own.DarkFor > 0 ? new Tip(T("A spy cut your power"), T($"Back in {Minutes(own.DarkFor + Tide.TicksPerSecond - 1)}")) : new Tip(own.LowPower ? T("Too little power") : T("Power"),
        own.LowPower ? T($"{own.PowerUsed - own.PowerMade} too little. Half speed, turrets off. Build a power plant.") : T($"{own.PowerUsed} of {own.PowerMade} used."));

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base is not { } own) return;
        var box = Frame;
        Turn(this, box);
        Area(box);
        const float power = 154, army = 256;
        bool poor = !own.Unlimited && own.Jobs.Any(j => j.State == JobState.NoMoney), stopped = poor && !own.Jobs.Any(j => j.State == JobState.Working), low = own.LowPower;
        Color alarm = Hud.Alarms.Red;

        // Who holds the vents that earn it: yours, those of the others, and what is free. Only the card at the mouse says it.
        int ours = now.Owner.Count(o => o == Sides.Own), free = now.Owner.Count(o => o < 0), theirs = now.Owner.Length - ours - free;
        string held = now.Owner.Length == 0 ? "" : " " + T("Vents") + ": " + (Sides.Many ? T($"{ours} yours, {theirs} of the others, {free} free") : T($"{ours} yours, {theirs} the enemy's, {free} free")) + "."; // no text

        // What calls has its colour when it is the first in rank. Until then the words and the bar say it, and stand still.
        bool lit = poor && Hud.Alarms.Lights(AlarmKind.Money);
        if (own.Unlimited) Part(0, power, "vent", T("Unlimited"), Kit.Text, Ink, T("Money"), Quiet, new Tip(T("Money"), T("Unlimited for everybody.") + held));
        else Part(0, power, "vent", $"{Mathf.RoundToInt(_shown):N0}", Kit.Title, lit ? alarm : Ink, stopped ? T("Work stopped") : $"+{own.Income:N0}", lit && stopped ? Bad : stopped ? Ink : Quiet,
            new Tip(T("Money"), (poor ? T("Not enough money. Work waits.") : Battle.Match.HasFields ? T("You earn it with vents, gold, oil and wrecks.") : T("You earn it with extractors on vents, and with wrecks.")) + held));

        // One number: what is left, or in red what is missing: that is a state, and only as an alarm it moves. How much is made and used the bar beside the small map says: PowerBar.
        lit = low && Hud.Alarms.Lights(AlarmKind.Power);
        int spare = own.PowerMade - own.PowerUsed;
        string rest = $"{(spare < 0 ? "−" : "+")}{Math.Abs(spare)}"; // no text
        // Half the base stands still for it, so the whole field is red and not only a small number.
        if (low) DrawRect(new Rect2(box.Position + new Vector2(power + 3, 5), new Vector2(army - power - 5, High - 10)), new Color(Kit.Alarm, lit ? 0.72f + 0.28f * Hud.Alarms.Beat : 0.72f));
        Part(power, army - power, "ability", rest, low ? Kit.Title : Kit.Text, low ? Kit.Rest : Ink, "", Quiet, OfPower(own));
        Part(army, box.Size.X - army, "tank", $"{own.Supply:N0}", Kit.Text, Ink, "", Quiet, new Tip(T("Army"), T("Size of your army. There is no limit.")));

        void Part(float left, float wide, string icon, string value, int size, Color ink, string about, Color quiet, Tip tip, float line = 26)
        {
            Vector2 at = box.Position + new Vector2(left + 8, 0);
            if (left > 0) Slab.Line(this, box.Position + new Vector2(left, 9), box.Position + new Vector2(left, High - 9));
            if (about == "") line = 34;
            Icon(this, icon, at + new Vector2(11, line - 8), 22, ink == Ink ? Quiet : ink);
            float room = wide - 38;
            while (size > Kit.Small && Wide(value, size, Title) > room) size--;
            Plain(this, at + new Vector2(27, line), value, size, ink, font: Title);
            if (about != "") Plain(this, at + new Vector2(27, 47), about, Menu.Letters(about, Kit.Text, room, Strong, true), quiet, font: Strong);
            Button(new Rect2(box.Position.X + left, box.Position.Y, wide, High), _ => { }, tip);
        }
    }
}
