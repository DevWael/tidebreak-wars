using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>In a match together: who plays, for whom the match waits, and who has stopped it. A flag says it, and hardly any word.</summary>
public sealed partial class FriendsPanel(Hud hud) : HudPart(hud)
{
    private const double NewsStays = 5;
    private readonly List<(News News, double Until)> _news = [];
    private double _waitsSince = -1;
    /// <summary>The number of the person on the card in the middle and its sign, for the self-test.</summary>
    public (int Player, string Icon)? Shown { get; private set; }
    /// <summary>Where the card ends, so that other news stay below it.</summary>
    public float Bottom { get; private set; }

    /// <summary>The key that leads back to the friends after a long break of the network, for the self-test.</summary>
    public Rect2? WayBack { get; private set; }
    // The card is in the way of nobody for long: after that the row of the friend is the key.
    private const double OfferStays = 20;
    private double _offeredSince = -1;

    public void Add(News news) => _news.Add((news, Clock + NewsStays));

    protected override void Paint(Snapshot now)
    {
        (Shown, Bottom, WayBack) = (null, 0, null);
        if (now.Winner >= 0) return;
        int[] holders = [.. Enumerable.Range(0, Battle.Match.Players.Length - 1)];
        if (now.Wave?.Shared is { } shared) Friends(holders, p => shared.Down[p], shared.Stops); else if (now.Isle is { Homeless.Length: > 1 } isle) Friends(holders, p => isle.Homeless[p], 0);
        // Side by side in a usual match: the own side first, and persons of the other side below.
        bool side = now.Friends.Length > 1;
        if (side) Friends([.. now.Friends.Select(f => f.Player), .. Battle.Together?.Persons.Select(p => p.Player).Where(p => now.FriendOf(p) == null) ?? []], p => now.FriendOf(p)?.Down == true, 0);
        if (Battle.Together is not { } session) return;
        _news.RemoveAll(n => n.Until < Clock);
        // With several teams the panel above has the names already, as long as each plays for himself.
        bool rows = !side && now.Wave?.Shared == null && now.Isle == null && (session.Open || !Sides.Many || Sides.HasAllies || session.Persons.Any(p => p.Presence != Presence.Here || Sides.PlayersOf(Sides.SideOf(p.Player)).Length > 1));
        if (rows) List(session);
        if (session.Reunion == null) _offeredSince = -1; else if (_offeredSince < 0) _offeredSince = Clock;
        Person? awaited = session.Awaited.FirstOrDefault(p => p.Player != session.Player) ?? session.Awaited.FirstOrDefault();
        if (awaited == null) _waitsSince = -1; else if (_waitsSince < 0) _waitsSince = Clock;
        if (awaited != null && (Clock - _waitsSince > (awaited.Presence == Presence.Slow ? 1.5 : 0.4) || session.LooksForHost)) Card(awaited.Player, "wait", Gold, T("WAITING"), 1, true);
        else if (session.Reunion is { } there && (!rows || Clock - _offeredSince < OfferStays)) Card(there.Player, "check", Good, T("IS BACK"), 1, false, "door");
        else if (session.PausedBy >= 0) Card(session.PausedBy, "pause", Gold, T("PAUSED"), 1, false, Battle.IsGuestOfAll ? "" : "play");
        else if (OpenCard(session)) { }
        else if (_news.Count > 0)
        {
            (News news, double until) = _news[^1];
            float strength = (float)Math.Clamp(Math.Min((until - Clock) / 0.6, (Clock - until + NewsStays) / 0.2), 0, 1);
            switch (news.Kind)
            {
                case NewsKind.ComputerPlays: Card(news.Player, "gear", Gold, T("A COMPUTER PLAYS FOR"), strength, false); break;
                case NewsKind.Back: Card(news.Player, "check", Good, T("IS BACK"), strength, false); break;
                case NewsKind.NewHost: Card(news.Player, "home", Quiet, T("NEW HOST"), strength, false); break;
                case NewsKind.HostLeft: Card(news.Player, "door", Quiet, T("HAS LEFT"), strength, false); break;
                case NewsKind.Alone: Card(news.Player, "person", Quiet, T("YOU PLAY ON ALONE"), strength, false); break;
            }
        }
    }

    // The flag, a sign on its corner, and the name.
    private void Card(int player, string icon, Color colour, string over, float strength, bool turns, string key = "")
    {
        Shown = (player, icon);
        string name = Sides.PersonOf(player) ?? Sides.PlayerName(player);
        const float flagWide = 92, high = 86;
        float wide = Math.Max(340, Math.Max(Wide(over, Kit.Small, Title), Wide(name, Kit.Page, Title)) + flagWide + 74 + (key == "" ? 0 : 56));
        var box = new Rect2(Size.X / 2 - wide / 2, Hud.Part<PowerPanel>().Bottom + 12, wide, high);
        Bottom = box.End.Y;
        Look.Box(this, box, strength);
        Turn(this, box);
        DrawRect(new Rect2(box.Position + new Vector2(3, 18), 3, box.Size.Y - 36), new Color(colour, strength));
        var flag = new Rect2(box.Position.X + 22, box.GetCenter().Y - 29, flagWide, 58);
        bool absent = icon is "wait" or "gear" or "door";
        if (Sides.NationOf(player) is { } nation) Look.Unmirrored(this, nation.Flag, flag, absent ? new Color(0.6f, 0.6f, 0.6f, strength) : new Color(1, 1, 1, strength));
        DrawRect(flag, new Color(Sides.ColourOf(player), strength), false, 3);
        Vector2 corner = flag.End - new Vector2(2, 2);
        DrawCircle(corner, 17, new Color(Dark, strength), true, -1, true);
        if (turns) DrawArc(corner, 15, (float)Clock * 4, (float)Clock * 4 + 4.4f, 24, new Color(colour, strength), 3, true); else DrawArc(corner, 16, 0, Mathf.Tau, 32, new Color(colour, strength), 1.6f, true);
        Icon(this, icon, corner, turns ? 15 : 19, new Color(colour, strength));
        float x = flag.End.X + 28;
        Plain(this, new Vector2(x, box.Position.Y + 30), over, Kit.Small, new Color(colour, strength), font: Title);
        Plain(this, new Vector2(x, box.Position.Y + 65), name, Kit.Page, new Color(Ink, strength), font: Title);
        if (key != "")
        {
            var cap = new Rect2(box.End.X - 58, box.GetCenter().Y - 21, 42, 42);
            KeyBox(this, cap, Hovers(cap));
            Icon(this, key, cap.GetCenter(), 20, Gold);
            if (key == "door") Back(cap); else if (key == "person") TakeBack(cap); else Button(cap, _ => Battle.Freeze(), new Tip(T("Go on"), "", Act.Freeze));
        }
        Straight(this);
        if (key == "") Area(box);
    }

    private void Back(Rect2 key)
    {
        WayBack = key;
        Button(key, _ => Battle.GoBack(), new Tip(T("COME BACK"), ""));
    }

    /// <summary>The persons of the match at the left: their colour, their name, and whether they are there.</summary>
    private void List(Session session)
    {
        var box = new Rect2(16, Hud.LeftBottom + 12, 0, session.Persons.Count * 27 + 12);
        float wide = session.Persons.Max(p => Wide(p.Name, Kit.Small, Strong)) + 74;
        if (session.Open && session.IsHost) wide += OutWide;
        box.Size = box.Size with { X = Math.Clamp(wide, 130, 300) };
        Box(this, box);
        Turn(this, box);
        Area(box);
        float y = box.Position.Y + 20;
        foreach (Person person in session.Persons)
        {
            bool here = person.Presence is Presence.Here or Presence.Slow;
            float strength = here ? 1 : 0.55f;
            var flag = new Rect2(box.Position.X + 12, y - 9, 28, 18);
            if (Sides.NationOf(person.Player) is { } nation) Look.Unmirrored(this, nation.Flag, flag, new Color(1, 1, 1, strength));
            DrawRect(flag, Sides.ColourOf(person.Player), false, 2);
            Plain(this, new Vector2(flag.End.X + 10, y + 6), person.Name, Kit.Small, new Color(person.Player == session.Player ? Ink : Sides.Ink(Sides.ColourOf(person.Player)), strength), font: Strong);
            if (OutKey(session, person.Player, new Rect2(box.End.X - 28, y - 12, 24, 24), box)) { y += 27; continue; }
            string sign = session.HoldsUp(person) ? "wait" : person.Presence == Presence.Led ? "gear" : "";
            bool returns = sign == "gear" && session.Reunion?.Player == person.Player;
            if (sign != "") Icon(this, returns ? "door" : sign, new Vector2(box.End.X - 15, y), 15, Gold);
            if (returns) { Back(new Rect2(box.Position.X, y - 13, box.Size.X, 27)); y += 27; continue; }
            // The card that told it is gone after a moment: the row still says it to whoever points there.
            if (sign == "gear") Button(new Rect2(box.Position.X, y - 13, box.Size.X, 27), _ => { }, new Tip(T("A COMPUTER PLAYS FOR"), person.Name));
            y += 27;
        }
        Straight(this);
    }

    /// <summary>The keys in the rows of friends, for the self-test.</summary>
    public IReadOnlyDictionary<(int Player, string What), Rect2> Gives => _gives;
    private readonly Dictionary<(int Player, string What), Rect2> _gives = [];

    // A few units go at once. For a whole army the key asks, and a second click gives it.
    private const int MostAtOnce = 5;
    private int _asked = -1;
    private double _askedUntil;
    private void GiveChosen(int friend, int count)
    {
        if (count <= MostAtOnce || _asked == friend && Clock < _askedUntil) { _asked = -1; Battle.GiveUnits(friend); return; }
        (_asked, _askedUntil) = (friend, Clock + 3);
    }

    // What a friend gives flies from his row to the own money, or for units to the count of the own army.
    private const double FlyStays = 1.6;
    private readonly List<(int From, string Text, bool Money, double Since)> _flying = [];
    private readonly Vector2[] _rows = new Vector2[World.MostPlayers];
    /// <summary>What flies now, for the self-test.</summary>
    public IEnumerable<string> Flying => _flying.Select(f => f.Text);
    public void Receive(int from, string text, bool money) => _flying.Add((from, text, money, Clock));

    private void Fly()
    {
        _flying.RemoveAll(f => Clock - f.Since > FlyStays);
        Rect2 own = Hud.Part<ResourcePanel>().Frame;
        foreach ((int from, string text, bool money, double since) in _flying)
        {
            float part = (float)((Clock - since) / FlyStays), way = Mathf.SmoothStep(0, 1, Mathf.Clamp((part - 0.2f) / 0.8f, 0, 1));
            Vector2 start = _rows[from] == Vector2.Zero ? new Vector2(260, 320) : _rows[from], goal = new(money ? own.Position.X + 60 : own.End.X - 40, own.GetCenter().Y);
            Vector2 at = start.Lerp(goal, way) + Vector2.Up * 90 * Mathf.Sin(way * Mathf.Pi);
            float strength = Mathf.Min(1, (1 - part) * 6), wide = Wide(text, Kit.Title, Title) + 52;
            Part(this, new Rect2(at - new Vector2(wide / 2, 22), new Vector2(wide, 44)), new Color(Dark, 0.85f * strength), new Color(Sides.ColourOf(from), strength), 2);
            Icon(this, money ? "vent" : "person", at + new Vector2(18 - wide / 2, 0), 26, new Color(Gold, strength));
            Plain(this, at + new Vector2(36 - wide / 2, 11), text, Kit.Title, new Color(Gold, strength), font: Title);
        }
    }

    /// <summary>Friends side by side, in survival and in a usual match. In the row of a friend are two keys: one gives him money, one the chosen units. Who has no base has a red sign.</summary>
    private void Friends(int[] all, Func<int, bool> homeless, int stops)
    {
        _gives.Clear();
        const float row = 46, keyWide = 48;
        bool gives = all.Any(p => Battle.CanGiveTo(p));
        float names = all.Max(p => Math.Max(Wide(Sides.PlayerName(p), Kit.Small, Strong), Wide("00,000", Kit.Small, Title))), keys = gives ? 2 * (keyWide + 4) + 6 : 0;
        float outs = Battle.Together is { Open: true, IsHost: true } ? OutWide : 0; // the host can send a stranger away
        keys += outs;
        var box = new Rect2(16, Hud.LeftBottom + 12, Math.Clamp(names, 60, 200) + 88 + keys, all.Length * row + 10);
        Box(this, box);
        Turn(this, box);
        Area(box);
        float y = box.Position.Y + 5 + row / 2;
        int[] chosen = gives ? Battle.Gifts : [];
        foreach (int p in all)
        {
            Presence presence = Battle.Together?.PersonOf(p)?.Presence ?? Presence.Here;
            bool here = presence is Presence.Here or Presence.Slow, down = homeless(p);
            float strength = here ? 1 : 0.55f;
            var flag = new Rect2(box.Position.X + 12, y - 9, 28, 18);
            if (Sides.NationOf(p) is { } nation) Look.Unmirrored(this, nation.Flag, flag, new Color(1, 1, 1, strength));
            DrawRect(flag, Sides.ColourOf(p), false, 2);
            string name = Sides.PlayerName(p);
            // What he has says what he needs: nobody has to ask.
            FriendView? friend = p == Battle.Player || Battle.Match.UnlimitedMoney ? null : Battle.Now.FriendOf(p);
            Plain(this, new Vector2(flag.End.X + 10, y + (friend == null ? 6 : -2)), name, Shrunk(name, Kit.Small, 200, Strong), new Color(p == Battle.Player ? Ink : Sides.Ink(Sides.ColourOf(p)), strength), font: Strong);
            if (friend != null) Plain(this, new Vector2(flag.End.X + 10, y + 17), $"{friend.Money:N0}", Kit.Small, friend.Bare || friend.Down ? Danger : Gold, font: Title);
            bool bare = Battle.Now.FriendOf(p) is { Bare: true };
            string sign = down || bare ? "base" : (stops >> p & 1) != 0 ? "best" : Battle.Together?.PersonOf(p) is not { } person ? "" : Battle.Together.HoldsUp(person) ? "wait" : person.Presence == Presence.Led ? "gear" : "";
            var at = new Vector2(box.End.X - keys - 18, y);
            if (sign != "") Icon(this, sign, at, 18, down || bare ? new Color(Danger, 0.65f + 0.35f * Mathf.Sin((float)Clock * 5)) : Gold);
            if (down) DrawLine(at + new Vector2(-9, 9), at + new Vector2(9, -9), Danger, 2.4f, true);
            if (outs > 0) OutKey(Battle.Together!, p, new Rect2(box.End.X - 32, y - 13, 26, 26), box);
            if (Battle.CanGiveTo(p))
            {
                Give(p, "money", "vent", new Rect2(box.End.X - keys, y - 19, keyWide, 38), Battle.Base is { Unlimited: false, Money: > 0 }, () => Battle.GiveMoney(p), T("Give 500 money"));
                Give(p, "units", "person", new Rect2(box.End.X - keys + keyWide + 4, y - 19, keyWide, 38), chosen.Length > 0, () => GiveChosen(p, chosen.Length), T("Give the chosen units"), chosen.Length > 0 ? $"{chosen.Length}" : "", _asked == p && Clock < _askedUntil);
            }
            y += row;
        }
        Straight(this);
        Fly();

        void Give(int friend, string what, string icon, Rect2 key, bool works, Action give, string says, string count = "", bool asks = false)
        {
            KeyBox(this, key, works && Hovers(key), asks, works);
            if (count != "") Plain(this, new Vector2(key.End.X - 4, key.Position.Y + 15), asks ? count + "?" : count, Kit.Small, asks ? Ink : Quiet, HorizontalAlignment.Right, Title);
            Icon(this, icon, key.GetCenter() - new Vector2(6, 0), 25, works ? Ink : Quiet);
            Icon(this, "right", key.End - new Vector2(9, 11), 15, works ? Gold : Quiet);
            _gives[(friend, what)] = key;
            if (friend < _rows.Length) _rows[friend] = key.GetCenter();
            Button(key, _ => give(), new Tip(says, ""));
        }
    }
}
