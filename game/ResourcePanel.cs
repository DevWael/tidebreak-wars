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

    public Rect2 Frame => new(Hud.MapFrame.Position.X, Hud.MapFrame.End.Y + 2, Hud.MapFrame.Size.X, High);

    public override void _Process(double delta)
    {
        if (Battle.Base is { } own) _shown = _shown < 0 || Math.Abs(own.Money - _shown) < 1 ? own.Money : Mathf.Lerp(_shown, own.Money, 1 - Mathf.Exp(-9 * (float)delta));
        base._Process(delta);
    }

    /// <summary>Where the bar of the power is, for the self-test.</summary>
    public Rect2 PowerBar { get; private set; }
    public Rect2 VentBar { get; private set; }

    protected override void Paint(Snapshot now)
    {
        if (Battle.Base is not { } own) return;
        var box = Frame;
        Turn(this, box);
        Area(box);
        const float power = 154, army = 256;
        bool poor = !own.Unlimited && own.Jobs.Any(j => j.State == JobState.NoMoney), low = own.LowPower;
        Color alarm = Hud.Alarms.Red;

        // Who holds the vents that earn it: yours from one end, those of the others from the other end, and what is free between them.
        int ours = now.Owner.Count(o => o == Sides.Own), free = now.Owner.Count(o => o < 0), theirs = now.Owner.Length - ours - free;
        string held = now.Owner.Length == 0 ? "" : " " + T("Vents") + ": " + (Sides.Many ? T($"{ours} yours, {theirs} of the others, {free} free") : T($"{ours} yours, {theirs} the enemy's, {free} free")) + "."; // no text

        // What calls has its colour when it is the first in rank. Until then the words and the bar say it, and stand still.
        bool lit = poor && Hud.Alarms.Lights(AlarmKind.Money);
        if (own.Unlimited) Part(0, power, "vent", T("Unlimited"), Kit.Text, Ink, T("Money"), Quiet, new Tip(T("Money"), T("Unlimited for everybody.") + held));
        else Part(0, power, "vent", $"{Mathf.RoundToInt(_shown):N0}", Kit.Title, lit ? alarm : Ink, poor ? T("Work stopped") : $"+{own.Income:N0}", lit ? Bad : poor ? Ink : Quiet,
            new Tip(T("Money"), (poor ? T("Not enough money. Work waits.") : Battle.Match.HasFields ? T("You earn it with vents, gold, oil and wrecks.") : T("You earn it with extractors on vents, and with wrecks.")) + held));

        VentBar = now.Owner.Length == 0 ? default : new Rect2(box.Position + new Vector2(10, 48), power - 20, 4);
        if (VentBar.HasArea())
        {
            float each = VentBar.Size.X / now.Owner.Length;
            DrawRect(VentBar, new Color(1, 1, 1, 0.13f));
            DrawRect(new Rect2(VentBar.Position, each * ours, VentBar.Size.Y), Sides.Colour(Sides.Own));
            // Each of the others in its own colour, from the far end.
            float end = VentBar.End.X;
            foreach (int owner in now.Owner.Where(o => o >= 0 && o != Sides.Own).Order()) DrawRect(new Rect2(end -= each, VentBar.Position.Y, each, VentBar.Size.Y), Sides.Colour(owner));
        }

        // One number: what is left, or in red what is missing: that is a state, and only as an alarm it moves. The bar below it says how much of what the plants make is used, and a line how far the power goes when it is not enough.
        lit = low && Hud.Alarms.Lights(AlarmKind.Power);
        int spare = own.PowerMade - own.PowerUsed;
        string rest = $"{(spare < 0 ? "−" : "+")}{Math.Abs(spare)}"; // no text
        Color colour = lit ? alarm : Quiet;
        Part(power, army - power, "ability", rest, Kit.Text, lit ? alarm : low ? Bad : Ink, "", Quiet, new Tip(low ? T("Too little power") : T("Power"),
            low ? T($"{-spare} too little. Half speed, turrets off. Build a power plant.") : T($"{own.PowerUsed} of {own.PowerMade} used.")), 24);
        PowerBar = new Rect2(box.Position + new Vector2(power + 10, 36), army - power - 20, 8);
        float most = Math.Max(1, Math.Max(own.PowerMade, own.PowerUsed));
        DrawRect(PowerBar, new Color(1, 1, 1, 0.13f));
        DrawRect(new Rect2(PowerBar.Position, PowerBar.Size.X * own.PowerUsed / most, PowerBar.Size.Y), colour);
        if (low) DrawRect(new Rect2(PowerBar.Position.X + PowerBar.Size.X * own.PowerMade / most - 2, PowerBar.Position.Y - 3, 3, PowerBar.Size.Y + 6), lit ? Ink : Dark);
        Part(army, box.Size.X - army, "tank", $"{own.Supply:N0}", Kit.Text, Ink, "", Quiet, new Tip(T("Army"), T("Size of your army. There is no limit.")));

        void Part(float left, float wide, string icon, string value, int size, Color ink, string about, Color quiet, Tip tip, float line = 24)
        {
            Vector2 at = box.Position + new Vector2(left + 8, 0);
            if (left > 0) Slab.Line(this, box.Position + new Vector2(left, 9), box.Position + new Vector2(left, High - 9));
            if (about == "" && tip.Title == T("Army")) line = 34;
            Icon(this, icon, at + new Vector2(11, line - 8), 22, ink == Ink ? Quiet : ink);
            float room = wide - 38;
            while (size > Kit.Small && Wide(value, size, Title) > room) size--;
            Plain(this, at + new Vector2(27, line), value, size, ink, font: Title);
            if (about != "") Plain(this, at + new Vector2(27, 44), about, Menu.Letters(about, Kit.Text, room, Strong, true), quiet, font: Strong);
            Button(new Rect2(box.Position.X + left, box.Position.Y, wide, High), _ => { }, tip);
        }
    }
}
