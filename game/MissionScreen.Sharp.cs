using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The page of the sharp battles, beside the campaigns: twelve names with their stars, and for the chosen one the picture, the place,
// one sentence, the aim as a sign with a number, and what the three stars are for.
public sealed partial class MissionScreen
{
    private Control? _total;

    private void SharpKey(HBoxContainer head, ButtonGroup group)
    {
        if (MissionPlan.Sharp.Length == 0) return;
        Button key = Menu.Key(head, Campaign.NameOf("sharp"), () => { Show(Campaign.NextSharp); List(); }, 208, Kit.Low, size: Kit.Text, icon: "star", option: true); // no text. The star says what one can win there
        (key.Name, key.ButtonGroup) = ("Campaign sharp", group); // no text
        key.SetPressedNoSignal(Chosen.IsSharp);
    }

    private void ShowSharp(MissionPlan battle)
    {
        Scene(battle);
        VBoxContainer said = Menu.Column(_briefing, 0);
        var line = new Speaks(battle.Briefing[0], $"m_{battle.Id}_briefing0", 1, 0, 59) { Above = true }; // no text
        _lines.Add(line);
        said.AddChild(line);

        HBoxContainer foot = Menu.Row(_briefing, 12);
        foot.AddChild(new StarPlate(battle, 0, (Campaign.StarsOf(battle) & 1) != 0) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.15f });
        for (int n = 1; n < 3; n++) foot.AddChild(new StarPlate(battle, n, (Campaign.StarsOf(battle) >> n & 1) != 0) { SizeFlagsHorizontal = SizeFlags.ExpandFill });
    }

    /// <summary>All stars of the sharp battles together.</summary>
    private void Total(HBoxContainer foot)
    {
        HBoxContainer row = Menu.Row(foot, 8);
        (_total, row.Visible) = (row, Chosen.IsSharp);
        Menu.Sign(row, "star", 30, Kit.Changed); // no text
        Menu.Words(row, AsIs($"{Campaign.Stars} / {3 * MissionPlan.Sharp.Length}"), Kit.Title, Kit.Rest, Look.Strong).Name = "Stars"; // no text
    }

    /// <summary>The three stars of a battle in the list.</summary>
    private sealed partial class Stars(MissionPlan battle) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            SharpStars.Row(this, new Vector2(Size.X - 12, Size.Y / 2), Campaign.StarsOf(battle), 23);
        }
    }

    /// <summary>What a star is for: a sign and a word or two. The first one is for the aim, with its number.</summary>
    /// <param name="large">On the result: the star stands large above the words.</param>
    /// <param name="old">Won once, but not in this try.</param>
    /// <param name="order">A new star flies in, as the first (0), the second or the third. -1 for one that is just there.</param>
    internal sealed partial class StarPlate(MissionPlan battle, int star, bool won, int order = -1, bool large = false, int old = 0) : Control
    {
        private double _time;

        public override void _Ready()
        {
            (CustomMinimumSize, MouseFilter) = (new Vector2(0, large ? 176 : 84), MouseFilterEnum.Ignore);
            SetProcess(order >= 0);
        }

        public override void _Process(double delta)
        {
            _time += delta;
            QueueRedraw();
            if (_time > 3) SetProcess(false);
        }

        public override void _Draw()
        {
            float come = order < 0 ? 1 : Math.Clamp((float)(_time - 0.35 - order * 0.45) / 0.3f, 0, 1);
            if (star > 0) SharpStars.Plate(this, battle.Stars![star - 1].Sign, "", T(battle.Stars[star - 1].Text), won, false, come, order >= 0, large, old != 0);
            else
            {
                MissionAim aim = battle.Aim!;
                string number = aim.Time ? Look.Minutes(aim.Number * Tide.TicksPerSecond) : aim.Number > 0 ? AsIs($"{aim.Number}") : "";
                SharpStars.Plate(this, aim.Sign, number, T(aim.Text), won, true, come, order >= 0, large, old != 0);
            }
        }
    }
}
