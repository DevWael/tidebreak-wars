using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Whoever has lost sees in one line what destroyed most of his army and what he could have built against it. Only after a match with bases, where he
// chooses what he builds; a mission says itself why it was lost.
public sealed partial class ResultScreen
{
    /// <summary>For the self-test: the two types that the line shows, or -1.</summary>
    internal (int Killer, int Answer) BaneShown { get; private set; } = (-1, -1);

    private void AddBane(VBoxContainer panel, bool tight)
    {
        if (battle.Won || battle.Base == null || battle.Mission != null || Story is not { } story || battle.Match.Setup.Players[Battle.Player].Computer != null) return;
        HBoxContainer row = Menu.Row(panel, 18);
        (row.Name, row.Visible, row.Alignment) = ("Bane", false, BoxContainer.AlignmentMode.Center); // no text
        Shows();

        void Shows()
        {
            if (Told?.Invoke() == false) { Wait(Shows); return; }
            if (story.BaneOf(Battle.Player) is not { } bane) return;
            Catalogue types = battle.Match.World.Types;
            int answer = Counters.To(battle.Match, Battle.Player, bane.Type);
            BaneShown = (bane.Type, answer);
            One(T("Lost most to"), types[bane.Type], $"{types[bane.Type].Name}  ×{bane.Count}", new Color("ffb3a3"));
            if (answer >= 0)
            {
                row.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0), MouseFilter = MouseFilterEnum.Ignore });
                One(T("Answer"), types[answer], types[answer].Name, Menu.Gold);
            }
            row.Visible = true;
        }

        void One(string tag, UnitType type, string name, Color ink)
        {
            Menu.Unit(row, Look.Portrait(type), tight ? 72 : 92, tight ? 48 : 60);
            VBoxContainer words = Menu.Column(row, 0);
            words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Menu.Tag(words, tag, Kit.Quiet, Kit.Small);
            Menu.Words(words, name, Kit.Text, ink, Look.Strong);
        }
    }
}
