using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The map as a table for all: each friend has a plate at the lower edge, a pointer, and a flag on the region that he wants. The
// host decides. docs/war-together.md
public sealed partial class CoastScreen
{
    private CoastFriends? _friends;
    private FriendMarks? _marks;
    private FriendPlates? _plates;
    private double _since;
    private Control? _code;
    /// <summary>What a friend has to type who does not find us: the page around the map knows it.</summary>
    internal Func<string> Code { get; init; } = () => "";
    private Button? _codeKey;
    private void ShowCode() { if (_code != null) _code.Visible = _friends!.Here.Length < Alliance.Most; }
    private static ulong _readyWar; // the start of this war was seen

    /// <summary>The map of a war with friends.</summary>
    internal static CoastScreen Of(Session session, Func<string> code) => new(session.War!.War) { Code = code, _friends = new CoastFriends(session, session.War) };

    /// <summary>My plate was pressed: another country, or another colour.</summary>
    internal event Action<Control>? CountryWanted, ColourWanted;
    /// <summary>The host wants another war: at this level, or with other powers.</summary>
    internal event Action<ulong, BotLevel>? WarWanted;

    internal FriendMarks? MarksOnMap => _marks;

    private bool IsFreshTogether => _friends is { IsHost: true, Alliance: var all } && all.Rounds.Count == 0 && _readyWar != all.Id;

    private void AddFriends()
    {
        if (_friends == null) return;
        AddChild(_marks = new FriendMarks(this, _friends));
    }

    private void AddPlates()
    {
        HBoxContainer row = _steel.Keys;
        row.AddChild(_plates = new FriendPlates(_friends!));
        // A friend who does not find the war in his list types this.
        if (_friends!.Session.Code != null || Code() != "")
        {
            PanelContainer plate = Menu.Field(row, 16, 4);
            plate.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            HBoxContainer inside = Menu.Row(plate, 12);
            Menu.Tag(inside, T("Code"), size: 18);
            _codeKey = Menu.Key(inside, "··· ···", () => FarDoor.Copy(_codeKey!, Code()), 0, 34, icon: "copy"); // no text
            (_codeKey.Name, _codeKey.TooltipText, _codeKey.TextDirection) = ("Copy", T("Copy"), TextDirection.Ltr); // no text
            if (_friends!.IsHost)
            {
                Button who = null!;
                who = Menu.Key(inside, "", () => { FarDoor.Near = _friends.Session.Near = !_friends.Session.Near; Says(); }, 34, 34, icon: "home");
                who.Name = "Who"; // no text
                Says();
                void Says() => (who.Icon, who.TooltipText) = (Icons.Get(_friends.Session.Near ? "home" : "lock", 48), _friends.Session.Near ? T("Everybody near me") : T("Only with the code")); // no text
            }
            _code = plate;
        }
        ShowCode();
        _plates.Country += under => CountryWanted?.Invoke(under);
        _plates.Colour += under => ColourWanted?.Invoke(under);
    }

    // ---- Pointing ----

    /// <summary>My flag stands where I look. Everybody sees it.</summary>
    private void PointAt(int? region)
    {
        if (_friends == null) return;
        _flag = region is { } r && _war.FightFor(r) != null ? r : -1;
        SendPoint();
    }

    private int _flag = -1;

    private void SendPoint()
    {
        Vector2? at = OnCoast(GetLocalMousePosition());
        _friends!.Session.Point(_flag, at is { } here ? (int)here.X : -1, at is { } there ? (int)there.Y : -1);
    }

    /// <summary>The place of the coast under a point of the screen: so a pointer is on the same town for everybody, whatever part of the map he sees.</summary>
    private Vector2? OnCoast(Vector2 point)
    {
        if (!GetRect().HasPoint(point)) return null;
        Vector3 from = _view.Camera.ProjectRayOrigin(point), way = _view.Camera.ProjectRayNormal(point);
        if (way.Y > -0.05f) return null;
        Vector3 at = from - way * (from.Y / way.Y);
        return at.X >= 0 && at.Z >= 0 && at.X <= Coast.Wide && at.Z <= Coast.High ? new Vector2(at.X, at.Z) : null;
    }

    /// <summary>How far to the right of a town its name reaches: flags stand behind it.</summary>
    internal float Behind(int region, Vector2 foot, float least) => Math.Max(least, _signs.Names[region].End.X - foot.X + 4);

    /// <summary>Where small flags begin that stay: behind the name, and before it where a panel would hide them.</summary>
    internal float StayAt(int region, Vector2 foot, int flags)
    {
        float behind = Behind(region, foot, 30), wide = flags * 33;
        return Covers(new Rect2(foot + new Vector2(behind, -40), wide, 44)) ? Math.Min(-30, _signs.Names[region].Position.X - foot.X) - wide - 4 : behind;
    }

    internal bool CoversName(Rect2 what) => _signs.Names.Any(n => n.Intersects(what));

    /// <summary>In every picture, from the page around the map.</summary>
    internal void FollowFriends(double delta)
    {
        if (_friends == null || (_since += delta) < 0.05) return;
        _since = 0;
        if (_codeKey is { Text: "··· ···" } && Code() is { Length: > 0 } code) _codeKey.Text = code; // no text
        SendPoint();
    }

    /// <summary>Somebody has come, has gone, or has another country now.</summary>
    internal void FriendsChanged()
    {
        _plates?.Renew();
        ShowCode();
        // The gifts are dealt out to others now.
        if (_news == null && !_war.Over && _chosen is { } region && _side != null && _question == null) ShowRegion(region, _war.FightFor(region));
        QueueRedraw();
    }

    /// <summary>The level is another one, and all the rest is as it was: the map stays.</summary>
    internal bool TakesLevel(Alliance other)
    {
        if (_friends == null || other.Id != _friends.Alliance.Id || other.War.Round != _war.Round || other.Rounds.Count != _friends.Alliance.Rounds.Count || !other.War.Powers.Select(p => p.Country).SequenceEqual(_war.Powers.Select(p => p.Country))) return false;
        (_war.Skill, _war.FirstSkill) = (other.War.Skill, other.War.FirstSkill);
        FriendsChanged();
        return true;
    }

    // ---- The panel of a region ----

    /// <summary>A row for each friend, and one for each army of the enemy: everybody sees what each base begins with.</summary>
    private void BringTogether(VBoxContainer body, Fight fight, Aid[] kinds, Color enemy)
    {
        int[] here = _friends!.Here;
        if (here.Length == 0) return;
        int armies = Alliance.ArmiesAgainst(here.Length);
        bool many = here.Length > 2;
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", many ? 0 : 6);
        body.AddChild(rows);
        Aid[][] gifts = _friends.Alliance.Gifts(fight.Region, here.Length), theirs = _friends.Alliance.EnemyGifts(fight, armies);
        for (int n = 0; n < here.Length; n++) Row(_friends.ChairOf(here[n]).Name, gifts[n], Sides.Ink(_friends.ColourOf(here[n])));
        Menu.Line(rows);
        for (int n = 0; n < armies; n++) Row(armies > 1 ? $"{T("Enemy")} {n + 1}" : T("Enemy"), theirs[n], enemy); // no text

        void Row(string who, Aid[] aids, Color colour)
        {
            Brings(rows, "", aids, kinds, colour);
            var line = rows.GetChild<HBoxContainer>(-1);
            Label name = line.GetChild<Label>(0);
            (name.Text, name.ClipText, name.TextOverrunBehavior) = (who, true, TextServer.OverrunBehavior.TrimEllipsis);
            name.AddThemeFontOverride("font", Look.Strong);
            if (many) foreach (Label number in line.GetChildren().OfType<Label>()) number.AddThemeFontSizeOverride("font_size", number == name ? 19 : 21);
        }
    }

    /// <summary>What is won, two beside each other: up to four friends need the room above. How much a gift adds depends on who gets it.</summary>
    private static void Prizes(Container into, int[] regions)
    {
        var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 4);
        into.AddChild(grid);
        foreach (int region in regions)
        {
            HBoxContainer line = Menu.Row(grid, 9);
            line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Menu.Sign(line, CoastSigns.IconOf(Coast.Regions[region].Aid), 26, Menu.Gold);
            Menu.Words(line, Coast.Regions[region].Name, 22, font: Look.Strong);
        }
    }

    /// <summary>Who gets the gift of one of our regions this round.</summary>
    private void AddOwner(Container into, int region)
    {
        if (_friends == null || _friends.Dealt()[region] is not (>= 0 and var chair)) return;
        HBoxContainer line = Menu.Row(into, 10);
        Menu.Sign(line, "person", 26, Sides.Ink(_friends.ColourOf(chair))); // no text
        Menu.Words(line, _friends.ChairOf(chair).Name, 22, Sides.Ink(_friends.ColourOf(chair)), Look.Strong);
    }

    private void AwaitHost(HBoxContainer foot)
    {
        Menu.Sign(foot, "flag", 30, _friends!.ColourOf(0)).SizeFlagsVertical = SizeFlags.ShrinkCenter; // no text
        Label who = Menu.Words(foot, T($"{_friends.HostName} starts the battle"), 24, Menu.Ink, Look.Strong);
        (who.SizeFlagsHorizontal, who.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
    }

    private void BeginTogether()
    {
        if (_chosen is { } region && _friends!.IsHost) _friends.Session.StartRound(region);
    }

    // ---- How it begins ----

    private void ShowStartTogether()
    {
        Alliance all = _friends!.Alliance;
        VBoxContainer body = Side(520);
        Menu.Heading(body, T("New war"), 40, Menu.Gold);
        Menu.Tag(body, T("Level"));
        BotLevel[] levels = Enum.GetValues<BotLevel>();
        Button[] choice = Menu.Choice(body, [.. levels.Select(MatchChoice.NameOf)], Math.Clamp(_war.FirstSkill / 100, 0, levels.Length - 1), n => { MatchChoice.SetLevel(levels[n]); WarWanted?.Invoke(all.Id, levels[n]); }, 0, 52, 21);
        for (int n = 0; n < choice.Length; n++) choice[n].Name = $"Level{n}"; // no text
        Menu.Line(body);
        Menu.Tag(body, T("Enemies"));
        for (int n = 1; n < _war.Powers.Length; n++) Commands(body, n, default);
        Button other = Menu.Key(body, T("Other enemies"), () => WarWanted?.Invoke(all.Id + 1, MatchChoice.Level), 0, Kit.High, size: Kit.Text, icon: "again");
        other.Name = "OtherWar"; // no text
        Golden("Begin", T("Start"), () => { _readyWar = all.Id; Clear(); Rest(); }); // no text
        _view.Look(null, Language.Rtl ? -0.27f : 0.27f, true);
    }

    private static Vector2 FaceSide => Menu.Tight ? new(46, 46) : new(54, 54);

    private void Commands(Container into, int power, FaceLook mood)
    {
        Nation nation = Nation.Find(_war.Powers[power].Country)!;
        HBoxContainer line = Menu.Row(into, 12);
        line.AddChild(new ColorRect { Color = Sides.Colour(power), CustomMinimumSize = new Vector2(8, Menu.Tight ? 46 : 54), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        line.AddChild(new CommanderFace(nation) { Look = mood, CustomMinimumSize = FaceSide });
        line.AddChild(new PauseScreen.FlagFrame(nation) { CustomMinimumSize = new Vector2(50, 33) });
        Menu.Words(line, T(Commander.Of(nation.Id)!.Name), 22, font: Look.Strong);
    }

    // ---- How it ends ----

    private int _recalled;
    /// <summary>For pictures: so many rounds have been played once more.</summary>
    internal int Recalls { get; private set; }

    /// <summary>While the war is played once more: the flags of those who fought in a round, where they did.</summary>
    private void Recall(int round)
    {
        if (_friends == null || round == _recalled) return;
        _recalled = round;
        Recalls++;
        if (_friends.Alliance.Rounds.Find(r => r.Round == round) is { } played) _marks?.Recall(played.Region, OfRound(played));
    }

    // Whoever beat the most comes first.
    private Friend[] OfRound(PlayedRound round) => [.. round.Deeds.OrderByDescending(d => d.Beaten).Select(d => _friends!.Alliance.Friends[d.Friend])];

    /// <summary>What each friend did in the whole war.</summary>
    private void EndTogether(VBoxContainer body)
    {
        Alliance all = _friends!.Alliance;
        _marks!.Stay(Coast.Regions.Select(r => all.LastAt(r.Number)).OfType<PlayedRound>().Select(r => (r.Region, OfRound(r))));
        Menu.Line(body);
        var table = new GridContainer { Columns = 5, Name = "Deeds" }; // no text
        table.AddThemeConstantOverride("h_separation", 16);
        table.AddThemeConstantOverride("v_separation", 6);
        if (all.Friends.Count <= 5) body.AddChild(table);
        else
        {
            // A long war has seen more friends than the panel has room for, and the key below must stay on the screen. Half a row says that there are more.
            (ScrollContainer scroll, VBoxContainer list) = RecordScreen.Scroll(body, 0);
            (scroll.CustomMinimumSize, scroll.SizeFlagsVertical) = (new Vector2(0, 226), SizeFlags.Fill);
            table.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var beside = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore }; // the bar has a place of its own
            beside.AddThemeConstantOverride(Language.Rtl ? "margin_left" : "margin_right", 16);
            list.AddChild(beside);
            beside.AddChild(table);
        }
        table.AddChild(new Control());
        Menu.Tag(table, "", Menu.Quiet, 17).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (string head in (ReadOnlySpan<string>)[T("Battles"), T("Destroyed", "units"), T("Lost", "units")]) Menu.Tag(table, head, Menu.Quiet, 17).HorizontalAlignment = HorizontalAlignment.Right;
        foreach (int n in Enumerable.Range(0, all.Friends.Count).OrderByDescending(n => all.SumOf(n).Beaten))
        {
            Friend friend = all.Friends[n];
            (int rounds, _, int beaten, int lost) = all.SumOf(n);
            table.AddChild(new PauseScreen.FlagFrame(Nation.Find(friend.Country)!) { CustomMinimumSize = new Vector2(42, 28), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            Label name = Menu.Words(table, friend.Name, 24, Sides.Ink(Sides.Shade(friend.Colour)), Look.Strong);
            (name.ClipText, name.TextOverrunBehavior, name.CustomMinimumSize, name.SizeFlagsHorizontal) = (true, TextServer.OverrunBehavior.TrimEllipsis, new Vector2(120, 32), SizeFlags.ExpandFill);
            foreach (int number in (ReadOnlySpan<int>)[rounds, beaten, lost]) Menu.Words(table, $"{number:N0}", 24, Menu.Ink, Look.Title).HorizontalAlignment = HorizontalAlignment.Right; // no text
        }
        if (_friends.IsHost) Golden("New", T("New war"), () => WarWanted?.Invoke(0, MatchChoice.Level)); // no text
        _view.Look(null, Language.Rtl ? -0.30f : 0.30f); // the flags beside the last region too
    }
}

/// <summary>Over the map: who gets the gift of each of our regions, the flags of the friends on the regions that they want, and their pointers.</summary>
internal sealed partial class FriendMarks(CoastScreen screen, CoastFriends friends) : Control
{
    private readonly Dictionary<int, Vector2> _pointers = [];   // where each one is drawn: they glide between two letters
    private readonly Dictionary<int, (int Region, double Since)> _flags = [];
    private double _clock;
    private int _heard = -1;

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Who wants a region, by his chair.</summary>
    public int[] Want(int region) => [.. friends.Session.Marks.Where(m => m.Region == region && friends.Here.Contains(m.Chair)).Select(m => m.Chair)];

    public override void _Process(double delta)
    {
        _clock += delta;
        int flags = 0;
        foreach (Mark mark in friends.Session.Marks)
        {
            if (mark.X < 0 || mark.Chair == friends.Me) _pointers.Remove(mark.Chair);
            else { Vector2 to = new(mark.X, mark.Y); _pointers[mark.Chair] = _pointers.TryGetValue(mark.Chair, out Vector2 at) ? at.Lerp(to, 1 - (float)Math.Exp(-delta * 16)) : to; }
            if (_flags.GetValueOrDefault(mark.Chair, (-1, 0)).Item1 != mark.Region) { _flags[mark.Chair] = (mark.Region, _clock); if (mark.Region >= 0 && mark.Chair != friends.Me) flags++; }
        }
        if (flags > 0 && _heard >= 0) Main.Click();
        _heard = flags;
        if (!_stays) _recalls.RemoveAll(r => _clock - r.Since > RecallLasts);
        QueueRedraw();
    }

    private const double RecallLasts = 1.6;
    private readonly List<(int Region, Friend[] Who, double Since)> _recalls = [];
    private bool _stays;
    /// <summary>At the end: small flags stay on every region where we fought, of those who were there last.</summary>
    internal void Stay(IEnumerable<(int Region, Friend[] Who)> all) { _stays = true; _recalls.Clear(); _recalls.AddRange(all.Select(r => (r.Region, r.Who, 0.0))); }
    internal void Recall(int region, Friend[] who) { _recalls.RemoveAll(r => r.Region == region || _clock - r.Since > RecallLasts); _recalls.Add((region, who, _clock)); }

    private Vector2? On(Vector3 place) => screen.View.Camera.IsPositionBehind(place) ? null : screen.View.Camera.UnprojectPosition(place);

    public override void _Draw()
    {
        if (friends.Session.Table == null) return;
        foreach ((int region, Friend[] who, double since) in _recalls)
            if (On(screen.View.PlaceOf(region)) is { } foot)
                for (int n = 0; n < who.Length; n++)
                    if (_stays) Flag(foot + new Vector2(screen.StayAt(region, foot, who.Length) + n * 33, 4), Sides.Shade(who[n].Colour), who[n].Country, n, 1, 1, 0.58f);
                    else Flag(foot + new Vector2(screen.Behind(region, foot, 56) + n * 56, 6), Sides.Shade(who[n].Colour), who[n].Country, n, (float)Math.Min(1, (_clock - since) / 0.2), (float)Math.Clamp((since + RecallLasts - _clock) / 0.5, 0, 1));
        if (screen.Plays) return;
        CoastView view = screen.View;
        // Our regions wear the colour of the friend who gets their gift.
        int[] dealt = friends.Dealt(), here = friends.Here;
        if (here.Length > 1 && !friends.Alliance.War.Over)
            for (int n = 0; n < dealt.Length; n++)
                if (dealt[n] >= 0 && view.OwnerOf(n) == War.Player && here.Contains(dealt[n]) && On(view.PlaceOf(n) + CoastSigns.Above) is { } at && !screen.Covers(new Rect2(at - new Vector2(70, 34), 140, 110)))
                    DrawArc(at, 23, 0, Mathf.Tau, 40, friends.ColourOf(dealt[n]).Lightened(0.12f), 5, true);
        // A flag for each friend on the region that he wants, side by side.
        foreach (var group in _flags.Where(f => f.Value.Region >= 0 && here.Contains(f.Key)).GroupBy(f => f.Value.Region))
        {
            if (On(view.PlaceOf(group.Key)) is not { } foot || screen.Covers(new Rect2(foot - new Vector2(40, 90), 80, 90))) continue;
            int[] who = [.. group.Select(f => f.Key).Order()];
            for (int n = 0; n < who.Length; n++) Flag(foot + new Vector2(screen.Behind(group.Key, foot, 56) + n * 56, 6), friends.ColourOf(who[n]), friends.ChairOf(who[n]).Country, who[n], (float)Math.Min(1, (_clock - _flags[who[n]].Since) / 0.28));
        }
        foreach ((int chair, Vector2 place) in _pointers)
            if (here.Contains(chair) && On(new Vector3(place.X, 0, place.Y)) is { } point && !screen.Covers(new Rect2(point, new Vector2(30, 30)))) Pointer(point, chair);
    }

    /// <summary>A flag on a pole. It falls from above and stands.</summary>
    private void Flag(Vector2 foot, Color colour, string country, int turn, float down, float strong = 1, float size = 1)
    {
        colour.A = strong;
        DrawSetTransform(foot, 0, new Vector2(size, size));
        foot = Vector2.Zero;
        float drop = (1 - down) * (1 - down) * -60, wave = Mathf.Sin((float)_clock * 3 + turn) * 3;
        Vector2 at = foot + new Vector2(0, drop), top = at - new Vector2(0, 74);
        DrawCircle(foot, 7 * down, new Color(0, 0, 0, 0.45f * strong), true, -1, true);
        DrawLine(at, top, new Color("0a141b", strong), 7, true);
        DrawLine(at, top, new Color("e9dcb8", strong), 3.5f, true);
        Vector2[] cloth = [top, top + new Vector2(27, 3 + wave), top + new Vector2(50, wave * -0.6f), top + new Vector2(50, 30 - wave * 0.6f), top + new Vector2(27, 33 + wave), top + new Vector2(0, 30)];
        DrawColoredPolygon(cloth, colour);
        DrawPolyline([.. cloth, cloth[0]], new Color("0a141b", strong), 2.5f, true);
        if (Nation.Find(country) is { } nation) DrawTextureRect(nation.Flag, new Rect2(top + new Vector2(9, 5 + wave * 0.4f), new Vector2(32, 21)), false, new Color(1, 1, 1, strong));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void Pointer(Vector2 at, int chair)
    {
        Color colour = friends.ColourOf(chair);
        Vector2[] arrow = [at, at + new Vector2(0, 25), at + new Vector2(6.5f, 19), at + new Vector2(18, 18)];
        DrawColoredPolygon(arrow, colour);
        DrawPolyline([.. arrow, arrow[0]], new Color("05090c"), 2, true);
        string name = friends.ChairOf(chair).Name;
        float wide = Look.Wide(name, 19, Look.Strong) + 14;
        // The name stands where it covers no name of a region: first below at the right, as an arrow points.
        var size = new Vector2(wide, 26);
        ReadOnlySpan<Vector2> places = [new(16, 22), new(-wide - 6, 26), new(16, -30), new(-wide - 6, -30), new(-wide / 2, 60), new(-wide / 2, -64)];
        var plate = new Rect2(at + places[0], size);
        foreach (Vector2 place in places)
            if (!screen.CoversName(new Rect2(at + place, size))) { plate.Position = at + place; break; }
        DrawRect(plate, new Color(colour.Darkened(0.55f), 0.92f));
        DrawRect(new Rect2(plate.Position, new Vector2(4, plate.Size.Y)), colour);
        Look.Plain(this, plate.Position + new Vector2(9, 19), name, 19, Colors.White, font: Look.Strong);
    }
}

/// <summary>The plates at the lower edge: one for each friend, and a pale one for each free place. On my own the country and the colour can be changed.</summary>
internal sealed partial class FriendPlates : HBoxContainer
{
    public event Action<Control>? Country, Colour;
    private readonly CoastFriends _friends;
    private Chair[] _shown = [];

    public FriendPlates(CoastFriends friends)
    {
        (_friends, MouseFilter) = (friends, MouseFilterEnum.Ignore);
        AddThemeConstantOverride("separation", 10);
        Renew();
    }

    public void Renew()
    {
        if (_friends.Session.Table is not { } table || table.Chairs.SequenceEqual(_shown)) return;
        _shown = [.. table.Chairs];
        foreach (Node old in GetChildren()) { RemoveChild(old); old.QueueFree(); }
        // Four of them end where the panel begins.
        float wide = Math.Clamp((((SceneTree)Engine.GetMainLoop()).Root.GetVisibleRect().Size.X - 910) / Alliance.Most, 150, 214);
        for (int n = 0; n < _shown.Length; n++)
        {
            Chair chair = _shown[n];
            var plate = new FriendPlate(chair, n == _friends.Me, n == 0) { Name = $"Plate{n}", CustomMinimumSize = new Vector2(chair.Kind == ChairKind.Person ? wide : 66, Menu.Tight ? 58 : 66) }; // no text
            if (chair.Away) plate.Modulate = new Color(1, 1, 1, 0.5f); // still at the result
            AddChild(plate);
            if (n != _friends.Me) continue;
            plate.Country += () => Country?.Invoke(plate);
            plate.Colour += () => Colour?.Invoke(plate);
        }
    }
}

internal sealed partial class FriendPlate(Chair chair, bool me, bool host) : Control
{
    public event Action? Country, Colour;

    public override void _Ready()
    {
        (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        if (!me) return;
        // Two keys without a look of their own: the flag, and the colour.
        Hidden("MyCountry", new Rect2(12, 4, 78, CustomMinimumSize.Y - 8), () => Country?.Invoke()); // no text
        Hidden("MyColour", new Rect2(CustomMinimumSize.X - 40, 4, 36, CustomMinimumSize.Y - 8), () => Colour?.Invoke()); // no text

        void Hidden(string name, Rect2 box, Action press)
        {
            var key = new Button { Name = name, Position = Language.Rtl ? box.Position with { X = CustomMinimumSize.X - box.End.X } : box.Position, Size = box.Size, MouseDefaultCursorShape = CursorShape.PointingHand };
            var none = new StyleBoxEmpty();
            var lit = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.12f) };
            lit.SetCornerRadiusAll(3);
            foreach (string look in (ReadOnlySpan<string>)["normal", "focus", "disabled"]) key.AddThemeStyleboxOverride(look, none);
            foreach (string look in (ReadOnlySpan<string>)["hover", "pressed"]) key.AddThemeStyleboxOverride(look, lit);
            key.Pressed += () => { Main.Click(); press(); };
            AddChild(key);
        }
    }

    public override void _Process(double delta) { if (chair.Kind != ChairKind.Person) QueueRedraw(); }

    public override void _Draw()
    {
        Look.Turn(this);
        var box = new Rect2(Vector2.Zero, Size);
        if (chair.Kind != ChairKind.Person)
        {
            // A place that waits: whoever comes sits down.
            float light = 0.5f + 0.25f * Mathf.Sin(Time.GetTicksMsec() / 500f);
            DrawRect(box, new Color("0a1a24", 0.86f));
            DrawRect(box.Grow(-1), new Color(Menu.Gold, light * 0.6f), false, 1.5f);
            Look.Icon(this, "person", box.GetCenter(), 30, new Color(Menu.Gold, light)); // no text
            Look.Straight(this);
            return;
        }
        Color colour = Sides.Shade(chair.Colour);
        DrawRect(box, new Color("06121a", 0.92f));
        DrawRect(box, new Color(colour.Darkened(0.35f), 0.34f));
        DrawRect(new Rect2(0, 0, 7, Size.Y), colour);
        if (me) DrawRect(box.Grow(-1), Menu.Sea, false, 2);
        if (Nation.Find(chair.Country) is { } nation) Look.Unmirrored(this, nation.Flag, new Rect2(18, Size.Y / 2 - 19, 57, 38), Colors.White);
        float room = Size.X - 88 - (me ? 42 : 12);
        // A long name gets smaller, and at last loses its end: it stays on its plate.
        string name = chair.Name;
        int size = Menu.Letters(name, 23, room, Look.Strong, true);
        while (name.Length > 2 && Look.Wide(name, size, Look.Strong) > room) name = Together.Called.WithoutLast(name.TrimEnd('…')) + "…";
        Look.Plain(this, new Vector2(88, host ? Size.Y / 2 + 1 : Size.Y / 2 + 8), name, size, Menu.Ink, font: Look.Strong);
        if (host) Look.Plain(this, new Vector2(88, Size.Y / 2 + 22), T("Host"), 17, Menu.Gold, font: Look.Strong);
        if (me) { DrawCircle(new Vector2(Size.X - 22, Size.Y / 2), 12, new Color("05090c"), true, -1, true); DrawCircle(new Vector2(Size.X - 22, Size.Y / 2), 10, colour, true, -1, true); }
        Look.Straight(this);
    }
}
