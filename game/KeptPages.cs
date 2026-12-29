using Godot;

namespace TidebreakWars.Game;

/// <summary>The four pages of "Your matches".</summary>
public enum Kept { Saves, Replays, Record, Medals }

/// <summary>The row of keys that the pages of "Your matches" share. Each page is a screen of its own, so Main shows the other one.</summary>
internal static class KeptPages
{
    public static void Keys(VBoxContainer body, Kept now, Action<Kept> go)
    {
        HBoxContainer head = Menu.Head(body);
        Button[] keys = Menu.Choice(head, [T("Saved matches"), T("Replays"), T("Record"), T("Medals")], (int)now, page => { if ((Kept)page != now) go((Kept)page); }, 208, 50, 21);
        keys[0].GetParent().SetMeta(PadMenus.Tabs, true);
    }
}
