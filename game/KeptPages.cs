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
        HBoxContainer head = Menu.Head(body);
        Button[] keys = Menu.Choice(head, [T("Saved matches"), T("Replays"), T("Record"), T("Medals")], (int)now, page => { if ((Kept)page != now) go((Kept)page); }, 208, 50, 21);
        keys[0].GetParent().SetMeta(PadMenus.Tabs, true);
    }

    /// <summary>What the lit row does not say: the kind of match, and who the enemy is.</summary>
    public static void Facts(VBoxContainer into, SaveHead head)
    {
        Fact(into, "base", T("Match"), RecordScreen.NameOf(3, head.Mode)); // no text
        Fact(into, "person", SavesScreen.Enemies(head).Length > 1 ? T("Enemies") : T("Enemy"), SavesScreen.Levels(head)); // no text
    }

    public static void Fact(VBoxContainer into, string icon, string name, string text)
    {
        HBoxContainer line = Menu.Row(into, 12);
        Menu.Sign(line, icon, 24, Menu.Sea);
        Menu.Tag(line, name, size: 20).CustomMinimumSize = new Vector2(92, 0);
        RecordScreen.Cut(Menu.Words(line, text, 22));
    }

    /// <summary>Why this one cannot be opened, in its row. A long reason gets smaller before it is cut.</summary>
    public static void Reason(VBoxContainer into, string wrong)
    {
        Label words = RecordScreen.Cut(Menu.Words(into, wrong, 18, new Color("ffb3a3")));
        (words.Name, words.SelfModulate) = ("Wrong", new Color(1, 1, 1, 1 / Faint)); // no text: the row is faint, the reason is not
        words.Resized += () => words.AddThemeFontSizeOverride("font_size", Menu.Letters(wrong, 18, words.Size.X, Look.Letters, true)); // no text
    }
}
