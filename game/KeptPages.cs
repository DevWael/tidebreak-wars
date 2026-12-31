using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The four pages of "Your matches".</summary>
public enum Kept { Saves, Replays, Record, Medals }

/// <summary>The row of keys that the pages of "Your matches" share. Each page is a screen of its own, so Main shows the other one.</summary>
internal static class KeptPages
{
    /// <summary>How much is seen of a row that cannot be opened.</summary>
    public const float Faint = 0.55f;

    public static void Keys(VBoxContainer body, Kept now, Action<Kept> go)
    {
        Menu.Tabs(body, [T("Saved matches"), T("Replays"), T("Record"), T("Medals")], (int)now, page => { if ((Kept)page != now) go((Kept)page); }, 208);
    }

    /// <summary>How dark the picture behind a page is that has nothing to show yet: there it is the page.</summary>
    public const float Bright = 0.10f;

    /// <summary>Nothing is there yet: the picture stays free, and one small plate at its foot says so. The golden key beside BACK begins a match.</summary>
    public static VBoxContainer Nothing(VBoxContainer body, string words)
    {
        Menu.Gap(body);
        VBoxContainer plate = Menu.Panel(body, 8, 0, false, 32, Menu.Tight ? 14 : 20);
        plate.GetParent<Control>().SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        Menu.Heading(plate, words, Kit.Page);
        return plate;
    }

    /// <summary>Two flags, or room for them.</summary>
    public static void Flags(HBoxContainer row, SaveHead? head)
    {
        Vector2 flag = Menu.Tight ? new(50, 32) : new(60, 39);
        if (head != null)
        {
            SavesScreen.Flag(row, head.Players[head.Me].Country, flag);
            SavesScreen.Flag(row, SavesScreen.Enemy(head)?.Country, flag);
            return;
        }
        var room = new CenterContainer { CustomMinimumSize = new Vector2(flag.X * 2 + (Menu.Tight ? 8 : 12), 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddChild(room);
        Menu.Sign(room, "warning", 32, Kit.Warning);
    }

    /// <summary>What two flags cannot say: which mission it was, and how many they were.</summary>
    public static string Beside(SaveHead head)
    {
        int enemies = SavesScreen.Enemies(head).Length, allies = head.Players.Length - enemies - 1;
        return head.Mission != "" ? T(head.Mission) : Menu.Facts(head.War != 0 ? T("Conquest") : "", allies > 0 ? P(allies, $"{allies} ally", $"{allies} allies") : "", enemies > 1 ? P(enemies, $"{enemies} enemies", $"{enemies} enemies") : "");
    }

    /// <summary>What the lit row does not say: the kind of match, who the enemy is, and where it is when a reason stands in its place.</summary>
    public static void Facts(VBoxContainer into, SaveHead head, bool place)
    {
        if (place) Fact(into, "wave", T("Coast"), MapName.Full(head.Map)); // no text
        Fact(into, "base", T("Match"), head.War != 0 ? T("Conquest") : RecordScreen.NameOf(3, head.Mode)); // no text
        Fact(into, "person", SavesScreen.Enemies(head).Length > 1 ? T("Enemies") : T("Enemy"), SavesScreen.Levels(head)); // no text
    }

    public static void Fact(VBoxContainer into, string icon, string name, string text)
    {
        HBoxContainer line = Menu.Row(into, 12);
        Menu.Sign(line, icon, 24, Kit.Quiet);
        Menu.Tag(line, name, size: Kit.Text).CustomMinimumSize = new Vector2(112, 0);
        RecordScreen.Cut(Menu.Words(line, text, Kit.Text));
    }

    /// <summary>Why this one cannot be opened, in its row. A long reason gets smaller before it is cut.</summary>
    public static void Reason(VBoxContainer into, string wrong)
    {
        Label words = RecordScreen.Cut(Menu.Words(into, wrong, Kit.Small, Kit.Warning));
        (words.Name, words.SelfModulate) = ("Wrong", new Color(1, 1, 1, 1 / Faint)); // no text: the row is faint, the reason is not
        words.Resized += () => words.AddThemeFontSizeOverride("font_size", Menu.Letters(wrong, Kit.Small, words.Size.X, Look.Letters, true)); // no text
    }
}
