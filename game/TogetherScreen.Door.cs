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
    private Control _heading = null!, _face = null!;

    /// <summary>The player himself, large, with the flag of his country.</summary>
    private sealed partial class OwnFace(Nation nation) : Control
    {
        private readonly FaceView _view = new(nation, 0);
        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AddChild(_view);
            _view.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var over = new Control { MouseFilter = MouseFilterEnum.Ignore };
            AddChild(over);
            over.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            over.Draw += () =>
            {
                Look.Turn(over);
                Color deep = new(0.02f, 0.06f, 0.09f, 0.9f), none = new(deep, 0);
                over.DrawPolygon([new(0, over.Size.Y - 120), new(over.Size.X, over.Size.Y - 120), new(over.Size.X, over.Size.Y), new(0, over.Size.Y)], [none, none, deep, deep]);
                SetupScreen.DrawFlag(over, nation.Flag, new Rect2(16, over.Size.Y - 58, 64, 42));
                Look.Plain(over, new Vector2(96, over.Size.Y - 26), Shown(nation.Name), Menu.Letters(Shown(nation.Name), Kit.Title, over.Size.X - 110, Look.Title, true), Kit.Rest, font: Look.Title);
                over.DrawRect(new Rect2(Vector2.Zero, over.Size), new Color(Kit.Corner, 0.7f), false, 1.5f);
                Look.Straight(over);
            };
        }
    }

    private void BuildDoor(string typed)
    {
        if (typed == "") typed = FarDoor.Last;
        var page = new Control { Theme = Menu.Theme, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
        AddChild(page);
        page.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddSides(page);
        ClearSides();
        _side.AddChild(_face = new OwnFace(Nation.Find(MatchChoice.Country)!) { Name = "Own" }); // no text
        _name = NameWindow.Field(_side, Kit.High);
        _side.AddChild(_crest = NameWindow.CrestKey(this, () => Callable.From(Rebuild).CallDeferred()));

        page.AddChild(_shore = new Shore { MouseFilter = MouseFilterEnum.Ignore });
        _shore.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        page.AddChild(_houses = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        var heading = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        page.AddChild(_heading = heading);
        Menu.Tag(heading, T("Matches near you"), Kit.Rest, Kit.Title);
        _message = Menu.Words(heading, "", Kit.Text, font: Look.Strong);
        (_message.SizeFlagsHorizontal, _message.HorizontalAlignment, _message.ClipText, _message.TextOverrunBehavior) = (SizeFlags.ExpandFill, HorizontalAlignment.Right, true, TextServer.OverrunBehavior.TrimEllipsis);

        _foot = SlabFoot.On(page, flat: true);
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
        (_shore.Room, _shore.Foot) = (Room, FootTop);
        _shore.QueueRedraw();
        // His face as large as the panel, and below it his crest and his name.
        float above = _tight ? 56 : 84, line = FootTop - Kit.High - (_tight ? 16 : 28), inner = Room - 2 * Edge;
        (_face.Size, _face.Position) = (new Vector2(inner, line - above - 16), new Vector2(Edge, above));
        (_crest.Size, _crest.Position) = (new Vector2(Kit.High, Kit.High), new Vector2(rtl ? Room - Edge - Kit.High : Edge, line));
        (_name.Size, _name.Position) = (new Vector2(inner - Kit.High - 8, Kit.High), new Vector2(rtl ? Edge : Edge + Kit.High + 8, line));
        float from = Room + 24, wide = Size.X - from - 24;
        (_heading.Size, _heading.Position) = (new Vector2(wide, Strip), new Vector2(rtl ? 24 : from, 0));
        (_houses!.Size, _houses.Position) = (new Vector2(Size.X - Room, FootTop - Strip), new Vector2(rtl ? 0 : Room, Strip));
        SizeHouses();
    }

    // Each is as high as a band of the set-up, and more than have room are scrolled.
    private void SizeHouses()
    {
        HouseKey[] all = [.. _houses!.FindChildren("*", "Button", true, false).OfType<HouseKey>()]; // no text
        float each = Math.Clamp(_houses.Size.Y / Math.Max(1, all.Length), 132, 176);
        foreach (HouseKey key in all) key.CustomMinimumSize = new Vector2(0, each);
        _shore!.Taken = all.Length * each;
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
        if (all.Count == 0 && left == null && _choices.Length == 0 && friends.Length == 0) return;
        (_, VBoxContainer list) = RecordScreen.Scroll(_houses, 0);
        ShowChoices(list);
        if (left != null)
        {
            SaveHead head = left.Head!;
            string with = Menu.Facts([.. head.Friends!.Where(f => f.Player != head.Me).Select(f => f.Name)]);
            var key = new HouseKey(head.Map, with, Menu.Facts(head.Mission != "" ? T(head.Mission) : MapName.Full(head.Map), Game.Saves.TimeOf(head)), T("Continue")) { Name = "HouseLeft", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = _session != null }; // no text
            key.SetMeta(Says, with);
            key.Pressed += () => { Main.Click(); GoesOn?.Invoke(left.File); };
            list.AddChild(key);
        }
        // Who has typed no name is called like everybody else who has none: the second gets a number, as at the table.
        foreach (Invitation one in all)
        {
            int before = all.Count(o => o.Id < one.Id && Called.NameOf(o.Host).Equals(Called.NameOf(one.Host), StringComparison.OrdinalIgnoreCase));
            string host = before == 0 ? one.Host : $"{one.Host} {before + 1}"; // no text
            var key = new HouseKey(one.Map, host, AboutOf(one), StateOf(one)) { Name = $"House{one.Id}", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = one.Runs && !one.Mine && !CanWatch(one) || !one.Runs && one.People >= one.Places || _session != null }; // no text
            key.SetMeta(Says, host);
            key.Pressed += () => { Main.Click(); JoinHouse(one); };
            list.AddChild(key);
        }
        // Friends from before, at whose tables I have sat: wherever they are, and without a code.
        foreach (var friend in friends)
        {
            var key = new HouseKey("", Full(friend.Name), T("Friend from before"), T("JOIN")) { Name = $"Friend{list.GetChildCount()}", SizeFlagsHorizontal = SizeFlags.ExpandFill, Disabled = _session != null }; // no text
            key.SetMeta(Says, Full(friend.Name));
            key.Pressed += () => { Main.Click(); if (_session == null && !_finds) Join(() => FarDoor.Join(FarDoor.To(friend)), friend.Name); };
            list.AddChild(key);
        }
        SizeHouses();
        Reach(_window ?? this);
        FocusOn(focused);
    }

    private static string StateOf(Invitation match) => match.Mine ? T("COME BACK") : match.Runs ? CanWatch(match) ? T("WATCH") : T("Has begun") : match.People >= match.Places ? T("Full") : T("JOIN");

    private static string AboutOf(Invitation match)
    {
        int war = match.Map.StartsWith(HouseCall.Coast) && int.TryParse(match.Map[HouseCall.Coast.Length..], out int round) ? round : 0;
        return Menu.Facts(war > 0 ? Menu.Facts(T("Conquest"), T($"Round {war}")) : MapName.Full(match.Map), P(match.Places, $"{match.People} of {match.Places} player", $"{match.People} of {match.Places} players"));
    }

    /// <summary>A match that somebody in the house has opened, or one that was left, as a band like that of a player: who is in it, its coast, and what a press does.</summary>
    private sealed partial class HouseKey(string map, string called, string about, string state) : SetupScreen.Tile
    {
        private readonly string? _coast = Rules.MapFile.All.FirstOrDefault(m => m.Title == map)?.Id;
        private Texture2D? _picture;
        private Texture2D? Picture => _picture ??= map.StartsWith(HouseCall.Coast) ? Handed.PictureSoon("coast") : _coast != null ? MapCard.Tile(_coast) : null; // no text

        public override void _Ready() { base._Ready(); AddThemeStyleboxOverride("disabled", new StyleBoxEmpty()); MouseEntered += () => { if (!Disabled) Main.Point(); }; } // no text
        public override void _Process(double delta) { if (_picture == null && Picture != null) QueueRedraw(); }

        protected override void Paint() { }

        public override void _Draw()
        {
            Look.Turn(this);
            bool hot = !Disabled && (IsHovered() || HasFocus());
            float dim = Disabled ? 0.5f : 1, foot = Size.Y;
            Color ground = hot ? new Color("0c1a23").Lerp(Kit.Rest, 0.16f) : new Color("0c1a23");
            DrawRect(new Rect2(Vector2.Zero, Size), ground);
            // The coast at the edge of the screen, as the faces of the set-up.
            var photo = new Rect2(Size.X - foot * 1.9f, 0, foot * 1.9f, foot);
            if (Picture is { } picture) SetupScreen.Cover(this, picture, photo, new Color(1, 1, 1, dim));
            else CoastSign.Chart(this, photo, null); // nobody draws a coast only for this list
            float inner = photo.Position.X, reach = inner + 90;
            DrawPolygon([new(inner - 1, 0), new(reach, 0), new(reach, foot), new(inner - 1, foot)], [ground, new(ground, 0), new(ground, 0), ground]);

            const float side = 170;
            float x = 24, room = inner - side - 24 - x;
            string host = called.Caps();
            int size = Menu.Letters(host, Kit.Page, room, Look.Title, true);
            Look.Plain(this, new Vector2(x, foot / 2 - 20 + size * 0.36f), host, size, new Color(Kit.Rest, dim), font: Look.Title);
            Look.Plain(this, new Vector2(x, foot / 2 + 22 + Kit.Text * 0.36f), about, Menu.Letters(about, Kit.Text, room, Look.Strong, true), new Color(Kit.Quiet, dim), font: Look.Strong);
            string word = Shown(state).Caps();
            int letters = Menu.Letters(word, Kit.Title, side - 30, Look.Title, true);
            Look.Plain(this, new Vector2(inner - 34, foot / 2 + letters * 0.36f), word, letters, Disabled ? Kit.Quiet : Kit.Rest, HorizontalAlignment.Right, Look.Title);
            if (!Disabled) Look.Icon(this, "right", new Vector2(inner - 14, foot / 2), 24, Kit.Chosen);
            Slab.Line(this, new Vector2(0, foot - 1), new Vector2(Size.X, foot - 1));
            if (HasFocus()) DrawRect(new Rect2(2, 2, Size.X - 4, foot - 4), Kit.Changed, false, 4);
            Look.Straight(this);
        }
    }

    /// <summary>The sea beside the own side, in the shape of the stage. While nobody is found it says so where the name of a coast would stand.</summary>
    private sealed partial class Shore : Control
    {
        public float Room, Foot;
        public bool Looks { get; set { field = value; QueueRedraw(); } }
        /// <summary>What happens now with the table that somebody goes to. Empty: it is looked for matches near by.</summary>
        public string Now { get; set { field = value; QueueRedraw(); } } = "";
        private Texture2D? _sea = Handed.PictureSoon("victory"); // no text
        /// <summary>So much of its height is covered by the matches. The picture begins below them.</summary>
        public float Taken { get; set { field = value; QueueRedraw(); } }
        // In the picture the ships stand between these two parts of its height, and nothing but the sea is below them.
        private const float Masts = 0.10f, Keels = 0.46f;

        public override void _Process(double delta) { if (Looks || _sea == null) { _sea ??= Handed.PictureSoon("victory"); QueueRedraw(); } } // no text

        public override void _Draw()
        {
            if (Room <= 0) return;
            Look.Turn(this);
            float top = Strip + Math.Min(Taken, Foot - Strip - 1);
            var place = new Rect2(Room, top, Size.X - Room, Foot - top);
            Vector2 size = _sea.GetSize(), part = place.Size / Math.Max(place.Size.X / size.X, place.Size.Y / size.Y) / size, from = (Vector2.One - part) / 2;
            // No ship is cut: the last match lies above the masts, and where too little room is left there is only the sea.
            if (Taken > 0) from.Y = Math.Min(Masts + part.Y * (1 - 60 / place.Size.Y) > Keels ? Masts : Keels, 1 - part.Y);
            Vector2[] round = [new(Room, top), new(Size.X, top), new(Size.X, Foot), new(Room, Foot)];
            // The steel of the head is that of the own side.
            Slab.Paint(this, [new(Room, -8), new(Size.X + 8, -8), new(Size.X + 8, Size.Y + 8), new(Room, Size.Y + 8)]);
            DrawPolygon(round, new[] { Colors.White, Colors.White, Colors.White, Colors.White }, round.Select(p => from + (p - place.Position) / place.Size * part).ToArray(), _sea);
            if (Looks)
            {
                float foot = Foot, middle = (Room + Size.X) / 2;
                Color deep = new(Kit.Ground, 0.86f), clear = new(Kit.Ground, 0);
                DrawPolygon([new(Room, foot - 190), new(Size.X, foot - 190), new(Size.X, foot - 70), new(Room, foot - 70)], [clear, clear, deep, deep]);
                DrawRect(new Rect2(Room, foot - 70, Size.X - Room, 200), deep);
                string says = (Now != "" ? Now : T("Looking for matches")).Caps();
                Look.Plain(this, new Vector2(middle, foot - 54), says, Menu.Letters(says, Kit.Great, Size.X - Room - 80, Look.Title, true), Kit.Rest, HorizontalAlignment.Center, Look.Title);
                // One after the other: it goes on.
                int now = (int)(Time.GetTicksMsec() / 400 % 4);
                for (int n = 0; n < 3; n++) DrawCircle(new Vector2(middle + (n - 1) * 24, foot - 24), 5, n < now ? Kit.Chosen : new Color(Kit.Quiet, 0.35f), true, -1, true);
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
