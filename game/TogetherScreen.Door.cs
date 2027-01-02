using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// The first page: my own face and name at one side as on the set-up, and beside it the matches of the house over the sea.
public sealed partial class TogetherScreen
{
    private const float Strip = 56; // the steel behind the names of both parts
    private LineEdit? _name;
    private Button _crest = null!;
    private Control _heading = null!;

    private void BuildDoor(string typed)
    {
        if (typed == "") typed = FarDoor.Last;
        var page = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddSides(page);
        ClearSides();
        _foes.Visible = false;
        Heading(true, T("Play together"), true).GetChild<Label>(0).AddThemeColorOverride("font_color", Kit.Rest); // no text
        AddBand(true, new Band { Name = "Own", Nation = Nation.Find(MatchChoice.Country), Mine = true, Disabled = true }); // no text
        _name = NameWindow.Field(_own, Kit.High);
        _own.AddChild(_crest = NameWindow.CrestKey(this, () => Callable.From(Rebuild).CallDeferred()));

        page.AddChild(_shore = new Shore { MouseFilter = MouseFilterEnum.Ignore });
        _shore.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        page.AddChild(_houses = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        page.AddChild(_edges = new Edges { MouseFilter = MouseFilterEnum.Ignore, Alone = true });
        _edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var heading = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        page.AddChild(_heading = heading);
        Menu.Tag(heading, T("Matches near you"), Kit.Rest, Kit.Title);
        _message = Menu.Words(heading, "", Kit.Text, font: Look.Strong);
        (_message.SizeFlagsHorizontal, _message.HorizontalAlignment, _message.ClipText, _message.TextOverrunBehavior) = (SizeFlags.ExpandFill, HorizontalAlignment.Right, true, TextServer.OverrunBehavior.TrimEllipsis);

        _foot = SlabFoot.On(page);
        _foot.Small(T("Back"), "back", Leave);
        Conquest.Alliance? war = Wars.Newest;
        Button coast = _foot.Small(war == null ? T("CONQUEST") : Menu.Facts(T("CONQUEST"), T($"Round {war.War.Round}")), "flag", OpenWar);
        coast.Name = "OpenWar"; // no text
        AddField(typed);
        Button open = _foot.Begin(T("OPEN A MATCH"), OpenMatch);
        open.Name = "OpenMatch"; // no text
        _ways.AddRange([coast, open]);
        // The newest match that was left with friends. Somebody who comes back the next day looks for it here.
        _left = Saves.Shelf.List().FirstOrDefault(s => s is { Trouble: SaveTrouble.None, Ended: false, Head.IsForFriends: true });
        ShowHouses(Houses);
        ShowFoot();
        ArrangeDoor();
    }

    private void ArrangeDoor()
    {
        if (_shore == null || _name == null || Size.X <= 0) return;
        bool rtl = Game.Language.Rtl;
        ArrangeSides();
        (_shore.Room, _shore.Slant, _shore.Foot) = (Room, Slant, FootTop);
        (_edges.Room, _edges.Slant, _edges.Foot) = (Room, Slant, FootTop);
        _shore.QueueRedraw();
        _edges.QueueRedraw();
        // Beside his flag, where the name of a band stands.
        const float left = 110;
        const float side = Kit.High + 8; // the own crest, and the gap to the name
        float line = FootTop - 42 - Kit.High / 2;
        (_crest.Size, _crest.Position) = (new Vector2(Kit.High, Kit.High), new Vector2(rtl ? _own.Size.X - left - Kit.High : left, line));
        (_name.Size, _name.Position) = (new Vector2(Room - 24 - left - side, Kit.High), new Vector2(rtl ? _own.Size.X - Room + 24 : left + side, line));
        float from = Room + Slant + 24, wide = Size.X - from - 24;
        (_heading.Size, _heading.Position) = (new Vector2(wide, Strip), new Vector2(rtl ? 24 : from, 0));
        (_houses!.Size, _houses.Position) = (new Vector2(Size.X - Room, Size.Y - SlabFoot.High - Strip), new Vector2(rtl ? 0 : Room, Strip));
        SizeHouses();
    }

    // Each is as high as a band of the set-up, and more than have room are scrolled.
    private void SizeHouses()
    {
        HouseKey[] all = [.. _houses!.FindChildren("*", "Button", true, false).OfType<HouseKey>()]; // no text
        float each = Math.Clamp(_houses.Size.Y / Math.Max(1, all.Length), 132, 176);
        foreach (HouseKey key in all) key.CustomMinimumSize = new Vector2(0, each);
        _shore!.Taken = all.Length * each + (_houses.FindChildren("OpenHead", "Control", true, false).OfType<Control>().Any(h => h.Visible) ? Strip : 0); // no text
    }

    internal static LineEdit Letters(Control into, string name, string text, int most, string empty, int size)
    {
        var field = new LineEdit { Name = name, Text = text, MaxLength = most, PlaceholderText = empty, CustomMinimumSize = new Vector2(230, Kit.High), SizeFlagsVertical = SizeFlags.ShrinkCenter, CaretBlink = true, SelectAllOnFocus = true };
        var ground = new StyleBoxFlat { BgColor = Kit.Ground, BorderColor = Kit.Corner, ContentMarginLeft = 14, ContentMarginRight = 14 };
        ground.SetBorderWidthAll(1);
        ground.SetCornerRadiusAll(4);
        var lit = (StyleBoxFlat)ground.Duplicate();
        lit.BorderColor = Kit.Chosen;
        field.AddThemeStyleboxOverride("normal", ground);
        field.AddThemeStyleboxOverride("focus", lit);
        field.AddThemeFontOverride("font", Look.Strong);
        field.AddThemeFontSizeOverride("font_size", size);
        field.AddThemeColorOverride("font_color", Kit.Rest);
        field.AddThemeColorOverride("font_placeholder_color", Kit.Quiet);
        field.AddThemeColorOverride("caret_color", Kit.Chosen);
        field.AddThemeColorOverride("selection_color", Kit.Lit);
        into.AddChild(field);
        return field;
    }

    internal IReadOnlyList<Invitation> Houses => _pretended ?? _search?.Found ?? [];
    private SaveEntry? _left;
    /// <summary>A match that was saved with friends goes on with them. It gets the file.</summary>
    public event Action<string>? GoesOn;
    private bool _changed;          // the list of the house is not the one on the screen

    private void ShowHouses(IReadOnlyList<Invitation> all)
    {
        if (_houses == null) return;
        string focused = Focused;
        foreach (Node old in _houses.GetChildren()) { _houses.RemoveChild(old); old.QueueFree(); }
        if (_choices.Length > 0) all = [];
        _shore!.Looks = all.Count == 0 && _choices.Length == 0;
        SaveEntry? left = all.Any(o => o.Mine) || _choices.Length > 0 ? null : _left; // the friend has opened it already: COME BACK stands there
        (string Name, TableCode Way)[] friends = _choices.Length > 0 || _pretended != null ? [] : [.. FarDoor.Guests.Tables.Where(f => all.All(o => o.Host != f.Name)).Take(3)];
        bool open = _choices.Length == 0 && (_pretendedOpen != null || _pretended == null && FarDoor.CanLook);
        if (all.Count == 0 && left == null && _choices.Length == 0 && friends.Length == 0 && !open) return;
        (_, VBoxContainer list) = RecordScreen.Scroll(_houses, 0);
        ShowChoices(list);
        if (left != null)
        {
            SaveHead head = left.Head!;
            string with = Menu.Facts([.. head.Friends!.Where(f => f.Player != head.Me).Select(f => f.Name)]);
            var key = new HouseKey(head.Map, with, Menu.Facts(head.Mission != "" ? T(head.Mission) : MapName.Full(head.Map), Game.Saves.TimeOf(head)), T("Continue"), this) { Name = "HouseLeft", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = _session != null }; // no text
            key.SetMeta(Says, with);
            key.Pressed += () => { Main.Click(); GoesOn?.Invoke(left.File); };
            list.AddChild(key);
        }
        // Who has typed no name is called like everybody else who has none: the second gets a number, as at the table.
        foreach (Invitation one in all)
        {
            int before = all.Count(o => o.Id < one.Id && Called.NameOf(o.Host).Equals(Called.NameOf(one.Host), StringComparison.OrdinalIgnoreCase));
            string host = before == 0 ? one.Host : $"{one.Host} {before + 1}"; // no text
            var key = new HouseKey(one.Map, host, AboutOf(one), StateOf(one), this) { Name = $"House{one.Id}", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = one.Runs && !one.Mine && !CanWatch(one) || !one.Runs && one.People >= one.Places || _session != null }; // no text
            key.SetMeta(Says, host);
            key.Pressed += () => { Main.Click(); JoinHouse(one); };
            list.AddChild(key);
        }
        // Friends from before, at whose tables I have sat: wherever they are, and without a code.
        foreach (var friend in friends)
        {
            var key = new HouseKey("", Full(friend.Name), T("Friend from before"), T("JOIN"), this) { Name = $"Friend{list.GetChildCount()}", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = _session != null }; // no text
            key.SetMeta(Says, Full(friend.Name));
            key.Pressed += () => { Main.Click(); if (_session == null && !_finds) Join(() => FarDoor.Join(FarDoor.To(friend)), friend.Name); };
            list.AddChild(key);
        }
        if (open) AddOpen(list);
        SizeHouses();
        if (_letters == null) Reach(_window ?? this);
        FocusOn(focused);
    }

    private static string StateOf(Invitation match) => match.Mine ? T("COME BACK") : match.Runs ? CanWatch(match) ? T("WATCH") : T("Has begun") : match.People >= match.Places ? T("Full") : T("JOIN");

    private static string AboutOf(Invitation match)
    {
        int war = match.Map.StartsWith(HouseCall.Coast) && int.TryParse(match.Map[HouseCall.Coast.Length..], out int round) ? round : 0;
        return Menu.Facts(war > 0 ? Menu.Facts(T("Conquest"), T($"Round {war}")) : MapName.Full(match.Map), P(match.Places, $"{match.People} of {match.Places} player", $"{match.People} of {match.Places} players"));
    }

    /// <summary>A match that somebody in the house has opened, or one that was left, as a band like that of a player: who is in it, its coast, and what a press does.</summary>
    private sealed partial class HouseKey(string map, string called, string about, string state, TogetherScreen page) : SetupScreen.Tile
    {
        private Texture2D? _picture = map.StartsWith(HouseCall.Coast) ? Handed.Picture("coast") : ListPicture.Of(map); // no text
        private float _at;
        private WayKind? _way;

        /// <summary>A row of an open match stays the same key while the match goes on.</summary>
        public void Tell(string nowCalled, string nowAbout, string nowState, WayKind way)
        {
            if ((called, about, state, _way) == (nowCalled, nowAbout, nowState, way)) return;
            (called, about, state, _way) = (nowCalled, nowAbout, nowState, way);
            QueueRedraw();
        }

        public override void _Ready() { base._Ready(); AddThemeStyleboxOverride("disabled", new StyleBoxEmpty()); MouseEntered += () => { if (!Disabled) Main.Point(); }; } // no text
        // Its edge is that of the page, also while the list moves.
        public override void _Process(double delta) { if (_picture == null && ListPicture.Of(map) is { } ready) { _picture = ready; QueueRedraw(); } if (!Mathf.IsEqualApprox(_at, GlobalPosition.Y)) { _at = GlobalPosition.Y; QueueRedraw(); } }
        private float Edge(float y) => page.Slant * (1 - (GlobalPosition.Y - page.GlobalPosition.Y + y) / page.FootTop);
        public override bool _HasPoint(Vector2 at) => new Rect2(Vector2.Zero, Size).HasPoint(at) && (Game.Language.Rtl ? Size.X - at.X : at.X) > Edge(at.Y);

        protected override void Paint() { }

        public override void _Draw()
        {
            Look.Turn(this);
            bool hot = !Disabled && (IsHovered() || HasFocus());
            float dim = Disabled ? 0.5f : 1, foot = Size.Y;
            Color ground = hot ? new Color("0c1a23").Lerp(Kit.Rest, 0.16f) : new Color("0c1a23");
            DrawColoredPolygon([new(Edge(0), 0), new(Size.X, 0), new(Size.X, foot), new(Edge(foot), foot)], ground);
            // The coast at the edge of the screen, as the faces of the set-up.
            var photo = new Rect2(Size.X - foot * 1.9f, 0, foot * 1.9f, foot);
            if (_picture != null) SetupScreen.Cover(this, _picture, photo, new Color(1, 1, 1, dim));
            else CoastSign.Chart(this, photo, null); // nobody draws a coast only for this list
            float inner = photo.Position.X, reach = inner + 90;
            DrawPolygon([new(inner - 1, 0), new(reach, 0), new(reach, foot), new(inner - 1, foot)], [ground, new(ground, 0), new(ground, 0), ground]);

            const float side = 170;
            float x = page.Slant + 24, room = inner - side - 24 - x;
            string host = called.Caps();
            int size = Menu.Letters(host, Kit.Page, room, Look.Title, true);
            Look.Plain(this, new Vector2(x, foot / 2 - (about == "" ? 0 : 20) + size * 0.36f), host, size, new Color(Kit.Rest, dim), font: Look.Title);
            Look.Plain(this, new Vector2(x, foot / 2 + 22 + Kit.Text * 0.36f), about, Menu.Letters(about, Kit.Text, room, Look.Strong, true), new Color(Kit.Quiet, dim), font: Look.Strong);
            string word = Shown(state).Caps();
            int letters = Menu.Letters(word, Kit.Title, side - 30, Look.Title, true);
            float line = foot / 2 - (_way == null ? 0 : 14); // with the way below it both stand in the middle
            Look.Plain(this, new Vector2(inner - 34, line + letters * 0.36f), word, letters, Disabled ? Kit.Quiet : Kit.Rest, HorizontalAlignment.Right, Look.Title);
            if (!Disabled) Look.Icon(this, "right", new Vector2(inner - 14, line), 24, Kit.Chosen);
            if (_way is { } quick) DrawWay(this, new Vector2(inner - 58, foot / 2 + 34), quick, dim);
            Slab.Line(this, new Vector2(Edge(foot), foot - 1), new Vector2(Size.X, foot - 1));
            if (HasFocus()) DrawPolyline([new(Edge(2) + 8, 2), new(Size.X - 2, 2), new(Size.X - 2, foot - 2), new(Edge(foot - 2) + 8, foot - 2), new(Edge(2) + 8, 2)], Kit.Changed, 4, true);
            Look.Straight(this);
        }
    }

    /// <summary>The sea beside the own side, in the shape of the stage. While nobody is found it says so where the name of a coast would stand.</summary>
    private sealed partial class Shore : Control
    {
        public float Room, Slant, Foot;
        public bool Looks { get; set { field = value; QueueRedraw(); } }
        /// <summary>What happens now with the table that somebody goes to. Empty: it is looked for matches near by.</summary>
        public string Now { get; set { field = value; QueueRedraw(); } } = "";
        /// <summary>No match is there, and why. Then nothing moves.</summary>
        public string None { get; set { if (field == value) return; field = value; QueueRedraw(); } } = "";
        /// <summary>Why he is back on this page. It stands large for a moment, and then only at the edge.</summary>
        public string Told { get; set { if (field == value) return; (field, _toldAt) = (value, Time.GetTicksMsec()); QueueRedraw(); } } = "";
        private ulong _toldAt;
        private bool Tells => Told != "" && Now == "" && Time.GetTicksMsec() - _toldAt < 6000;
        private readonly Texture2D _sea = Handed.Picture("victory"); // no text
        /// <summary>So much of its height is covered by the matches. The picture begins below them.</summary>
        public float Taken { get; set { field = value; QueueRedraw(); } }
        // In the picture the ships stand between these two parts of its height, and nothing but the sea is below them.
        private const float Masts = 0.10f, Keels = 0.46f;

        public override void _Process(double delta) { if (Looks) QueueRedraw(); }

        public override void _Draw()
        {
            if (Room <= 0) return;
            Look.Turn(this);
            float top = Strip + Math.Min(Taken, Foot - Strip - 1);
            var place = new Rect2(Room, top, Size.X - Room, Foot - top);
            Vector2 size = _sea.GetSize(), part = place.Size / Math.Max(place.Size.X / size.X, place.Size.Y / size.Y) / size, from = (Vector2.One - part) / 2;
            // No ship is cut: the last match lies above the masts, and where too little room is left there is only the sea.
            if (Taken > 0) from.Y = Math.Min(Masts + part.Y * (1 - 60 / place.Size.Y) > Keels ? Masts : Keels, 1 - part.Y);
            Vector2[] round = [new(Room + Slant * (1 - top / Foot), top), new(Size.X, top), new(Size.X, Foot), new(Room, Foot)];
            // The steel of the head is that of the own side.
            Slab.Paint(this, [new(Room + Slant, -8), new(Size.X + 8, -8), new(Size.X + 8, Size.Y + 8), new(Room, Size.Y + 8)]);
            DrawPolygon(round, new[] { Colors.White, Colors.White, Colors.White, Colors.White }, round.Select(p => from + (p - place.Position) / place.Size * part).ToArray(), _sea);
            if (Looks)
            {
                float foot = Size.Y - SlabFoot.High, middle = (Room + Size.X) / 2;
                Color deep = new(Kit.Ground, 0.86f), clear = new(Kit.Ground, 0);
                DrawPolygon([new(Room, foot - 190), new(Size.X, foot - 190), new(Size.X, foot - 70), new(Room, foot - 70)], [clear, clear, deep, deep]);
                DrawRect(new Rect2(Room, foot - 70, Size.X - Room, 200), deep);
                bool tells = Tells, stands = tells || Now == "" && None != "";
                string says = (tells ? Told : Now != "" ? Now : None != "" ? None : T("Looking for matches")).Caps();
                Look.Plain(this, new Vector2(middle, foot - 54), says, Menu.Letters(says, Kit.Great, Size.X - Room - 80, Look.Title, true), tells ? Kit.Warning : Kit.Rest, HorizontalAlignment.Center, Look.Title);
                // One after the other: it goes on.
                int now = (int)(Time.GetTicksMsec() / 400 % 4);
                for (int n = 0; n < 3 && !stands; n++) DrawCircle(new Vector2(middle + (n - 1) * 24, foot - 24), 5, n < now ? Kit.Chosen : new Color(Kit.Quiet, 0.35f), true, -1, true);
            }
            Look.Straight(this);
        }
    }

    private void ShowFoot()
    {
        bool knocks = _session is { Stage: Phase.Knocking };
        foreach (Button way in _ways.Where(IsInstanceValid)) way.Disabled = knocks || _finds || way.Name == "JoinTyped" && _address?.Text.Trim() == "" && !Pad.InUse; // no text
        if (_message == null) return;
        _message.Text = _awaits > SaysWhy && HostNow is { Length: > 0 } host ? T($"{host} is loading the match") : _stoodAt is { } door ? door.OtherKey ? T($"{NameAt(door)} has another key than last time, and is asked") : T($"{NameAt(door)} is asked to let you in") : _choices.Length > 0 ? T("Two tables have this code") : knocks || _finds ? _session is { Code: not null, FarStage: FarStage.Asks } ? T("Looking for the table") : T("Connecting") : _said;
        _shore?.Now = knocks || _finds ? _message.Text : "";
        _shore?.Told = knocks || _finds ? "" : _said;
        _message.AddThemeColorOverride("font_color", knocks || _finds || _awaits > 0 ? Kit.Quiet : Kit.Warning);
    }

    /// <summary>Whoever has not chosen a name has the one that everybody has at first, and his crest.</summary>
    internal static string Full(string called) => Called.NameOf(called) == "" ? Called.Of(T("Player"), Called.CrestOf(called)) : called;
    private static string NameAt(FarTable table) => Full(table.Host);

    // The host opens his save: his friend has pressed, and would else read for half a minute that it connects.
    private const double SaysWhy = 1.5;
    private double _awaits;
    private bool _asks, _padded;
    private string HostNow => _hostName != "" ? _hostName : _session?.PersonOf(_session.HostNumber)?.Name ?? "";

    private void FollowHost(double delta)
    {
        double before = _awaits;
        _awaits = _session is { AwaitsHost: true } ? before + delta : 0;
        (bool asked, bool pad) = (_asks, _padded);
        (_asks, _padded) = (_session is { Stage: Phase.Knocking, FarStage: FarStage.Asks }, Pad.InUse);
        if ((before <= SaysWhy != _awaits <= SaysWhy || asked != _asks || pad != _padded) && IsInstanceValid(_message)) ShowFoot();
    }
}
