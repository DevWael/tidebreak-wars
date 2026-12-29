using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>For who only watches a match of friends: whose eyes he has, and the key to ask for the army of a computer. For those who play: who asks, and one key for yes and one for no. docs/evening.md</summary>
public sealed partial class WatchPanel(Hud hud) : HudPart(hud)
{
    private readonly Dictionary<string, Rect2> _keys = [];
    /// <summary>What can be pressed now, for the self-test: "yes", "no", "take", and "eyes" with the number of a player.</summary>
    internal IReadOnlyDictionary<string, Rect2> Pressed => _keys;
    private double _askedAt = -1000;

    protected override void Paint(Snapshot now)
    {
        _keys.Clear();
        if (Battle.Together is not { } session || now.Winner >= 0) return;
        if (session.Asking is { } asking) Card(session, asking);
        if (Battle.LooksOn) Eyes(session);
    }

    // The flag of the army, who wants it, and who has agreed already.
    private void Card(Session session, Asking asking)
    {
        bool mine = !session.Watches && !asking.Yes.Contains(session.Player);
        const float high = 92, flagWide = 92, key = 62;
        string over = T("WANTS TO LEAD");
        float wide = Math.Max(400, Math.Max(Wide(over, Kit.Small, Title), Wide(asking.Name, Kit.Page, Title)) + flagWide + 76) + (mine ? 2 * key + 26 : 0);
        var box = new Rect2(Size.X / 2 - wide / 2, Math.Max(Hud.Part<PowerPanel>().Bottom, Hud.Part<FriendsPanel>().Bottom) + 12, wide, high);
        Look.Box(this, box);
        Turn(this, box);
        Area(box);
        DrawRect(new Rect2(box.Position + new Vector2(3, 18), 3, box.Size.Y - 36), Gold);
        var flag = new Rect2(box.Position.X + 22, box.Position.Y + 13, flagWide, 58);
        if (Sides.NationOf(asking.Player) is { } nation) Look.Unmirrored(this, nation.Flag, flag, Colors.White);
        DrawRect(flag, Sides.ColourOf(asking.Player), false, 3);
        Plain(this, new Vector2(flag.End.X + 26, box.Position.Y + 30), asking.Name, Kit.Title, Ink, font: Title);
        Plain(this, new Vector2(flag.End.X + 26, box.Position.Y + 56), over, Kit.Small, Gold, font: Title);
        // One dot for each who plays: full when he has said yes.
        float x = flag.End.X + 34;
        foreach (Person person in session.Persons.Where(p => p.Presence is Presence.Here or Presence.Slow))
        {
            bool yes = asking.Yes.Contains(person.Player);
            Color colour = Sides.ColourOf(person.Player);
            DrawCircle(new Vector2(x, box.End.Y - 17), 8, yes ? colour : new Color(colour, 0.22f), true, -1, true);
            DrawArc(new Vector2(x, box.End.Y - 17), 8, 0, Mathf.Tau, 24, colour, 2, true);
            if (yes) Icon(this, "check", new Vector2(x, box.End.Y - 17), 12, Dark);
            x += 24;
        }
        if (mine)
        {
            Key("yes", new Rect2(box.End.X - 2 * key - 22, box.GetCenter().Y - key / 2, key, key), "check", Good, () => session.Answer(true), T("Yes"));
            Key("no", new Rect2(box.End.X - key - 12, box.GetCenter().Y - key / 2, key, key), "cross", Danger, () => session.Answer(false), T("No"));
        }
        Straight(this);
    }

    // At the foot of the screen, where whoever plays has his orders.
    private void Eyes(Session session)
    {
        int[] eyes = Battle.Eyes;
        int army = session.Watches ? eyes.FirstOrDefault(p => session.FreeArmies.Contains(p) && session.PersonOf(p) == null, -1) : -1;
        const float high = 60, key = 74;
        string take = T("LEAD THIS ARMY");
        bool asks = army >= 0 && session.Asking == null && Clock - _askedAt > 60;
        float wide = 62 + eyes.Length * (key + 6) + (army >= 0 ? Wide(take, Kit.Text, Title) + 84 : 0);
        var box = new Rect2(Size.X / 2 - wide / 2, Size.Y - high - 14, wide, high);
        Look.Box(this, box);
        Turn(this, box);
        Area(box);
        Icon(this, "eye", box.Position + new Vector2(32, high / 2), 30, Gold);
        float x = box.Position.X + 56;
        foreach (int player in eyes)
        {
            var place = new Rect2(x, box.Position.Y + 8, key, high - 16);
            bool now = player == Battle.Player || Sides.SideOf(player) == Battle.Side;
            KeyBox(this, place, Hovers(place) && !now, now);
            var flag = new Rect2(place.GetCenter() - new Vector2(24, 15), new Vector2(48, 30));
            if (Sides.NationOf(player) is { } nation) Look.Unmirrored(this, nation.Flag, flag, Colors.White);
            DrawRect(flag, Sides.ColourOf(player), false, 3);
            Button(place, _ => Battle.LookThrough(player), new Tip(Sides.PlayerName(player), ""));
            _keys[$"eyes{player}"] = Seen(place); // no text
            x += key + 6;
        }
        if (army >= 0)
        {
            var place = new Rect2(x + 4, box.Position.Y + 8, box.End.X - x - 14, high - 16);
            KeyBox(this, place, asks && Hovers(place), false, asks);
            Icon(this, asks ? "flag" : "wait", place.Position + new Vector2(24, place.Size.Y / 2), 22, asks ? Gold : Quiet);
            Plain(this, new Vector2(place.Position.X + 44, place.GetCenter().Y + 9), take, Kit.Text, asks ? Ink : Quiet, font: Title);
            if (asks) Button(place, _ => { Main.Click(); _askedAt = Clock; session.Ask(army); });
            if (asks) _keys["take"] = Seen(place);
        }
        Straight(this);
    }

    private void Key(string id, Rect2 place, string icon, Color colour, Action press, string says)
    {
        KeyBox(this, place, Hovers(place));
        Icon(this, icon, place.GetCenter(), 32, colour);
        Button(place, _ => { Main.Click(); press(); }, new Tip(says, ""));
        _keys[id] = Seen(place);
    }
}
