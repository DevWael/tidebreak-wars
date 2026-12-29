using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// The table: everybody takes a country, a colour, a team and a place, and says ready. The host chooses the map, the rules and who may sit here.
public sealed partial class TogetherScreen
{
    private Table? _shown;
    private VBoxContainer? _rows, _tableFacts;
    private HBoxContainer? _kinds;
    private Label? _why;
    private Control? _right;
    private MapHead? _head;
    private CoastSign? _drawing;
    private Button? _go, _another;
    private PlaceMarks? _marks;
    private readonly ImageTexture _mapPicture = new();
    private readonly List<SetupScreen.ShoreKey> _shores = [];
    private double _tideClock;
    private (string Map, float Sea) _sea = ("", -1);
    /// <summary>For the self-test and for pictures.</summary>
    internal Session? Session => _session;

    private GridContainer? _shoreKeys;
    private Chair Mine => _shown!.Chairs[_session!.Chair];
    private bool IsHost => _session!.IsHost;

    // ---- The choices of the host are those of the set-up ----

    private (bool Bases, bool Survival, bool Harbour, bool Isle)? _kind;

    // Matches together are fought with bases, against each other or against waves. What he had chosen for himself comes back when he leaves.
    private void TakeKind()
    {
        _kind ??= (MatchChoice.Bases, MatchChoice.Survival, MatchChoice.Harbour, MatchChoice.Isle);
        if (TakeShortKind()) return;
        if (_session is { IsHost: true, Table: { Waves: not null } table }) { if (table.Frame.Isle) MatchChoice.SetIsle(); else MatchChoice.SetSurvival(true); } // back from a match of survival
        else if (!MatchChoice.Bases || MatchChoice.Survival || MatchChoice.Harbour || MatchChoice.Isle) MatchChoice.SetBases(true);
    }

    private MatchChoice.Wish? _wish;

    // The host has gone: what lies on the table stays, and is not what the next one had chosen for himself.
    private void TakeTable()
    {
        if (_session is not { IsHost: true, Evening.IsEmpty: false, Table: { Story: null, War: null, Frame: var frame } } || frame == FrameNow()) return;
        _wish ??= MatchChoice.Own;
        MatchChoice.Adopt(frame);
    }

    private void GiveKindBack()
    {
        if (_wish is { } wish) MatchChoice.GiveBack(wish);
        _wish = null;
        if (_kind is not { } kind) return;
        _kind = null;
        if (kind.Survival) MatchChoice.SetSurvival(true); else if (kind.Isle) MatchChoice.SetIsle(); else if (kind.Harbour) MatchChoice.SetHarbour(); else MatchChoice.SetBases(kind.Bases);
    }

    /// <summary>Everything but the players, from what was chosen on the set-up.</summary>
    internal static MatchSetup FrameNow() => MatchChoice.Setup(1, together: true) with { Players = [], Seed = 0 };

    /// <summary>What everybody plays against in survival: as it stands at the table, at first as on the set-up. Null in every other match.</summary>
    private WaveSide? WavesNow() => MatchChoice.Survival || MatchChoice.Isle ? _session?.Table?.Waves ?? new WaveSide(MatchChoice.Level, MatchChoice.Enemy) : null;

    internal static Table FirstTable()
    {
        int room = MatchChoice.Room;
        return new Table(FrameNow(),
            [.. Enumerable.Range(0, MatchChoice.Survival || MatchChoice.Isle ? Math.Min(Table.MostDefenders, room - 1) : room).Select(n => n == 0 ? new Chair(ChairKind.Open, 0, MatchChoice.Country, MatchChoice.Colour, MatchChoice.Start ?? -1) : new Chair(n == 1 ? ChairKind.Open : ChairKind.Closed, MatchChoice.Survival || MatchChoice.Isle ? 0 : Math.Min(n, MatchChoice.Teams - 1)))], MatchChoice.Survival || MatchChoice.Isle ? new WaveSide(MatchChoice.Level, MatchChoice.Enemy) : null);
    }

    // ---- The page ----

    private void BuildTable(VBoxContainer body)
    {
        _shown = _session!.Table;
        _shores.Clear();
        _sea = ("", -1);
        _kinds = Menu.Head(body);

        HBoxContainer two = Menu.Row(body, _tight ? 12 : 16);
        two.SizeFlagsVertical = SizeFlags.ExpandFill;
        _rows = Menu.Panel(two, _tight ? 8 : 10, 0, true, 20, 20);

        VBoxContainer right = Menu.Panel(two, _tight ? 7 : 11, sides: 20, above: 20);
        _right = right.GetParent<Control>();
        right.AddChild(_head = IsHost ? new MapHead(_tight, number => TakeMap(() => TypeCoast(number)), AnotherCoast) : new MapHead(_tight));
        var place = new MapRoom(_mapPicture);
        right.AddChild(place);
        TextureRect map = place.Map;
        map.AddChild(_drawing = new CoastSign { Visible = false });
        map.AddChild(new ChalkBoard(() => _shown?.Frame.Map ?? "", () => _mapPicture.GetSize() * (MatchChoice.PlanOf(_shown!.Frame.Map).Practice ? PlainLand.CardStep : 1) * Map.CellSize / 1000, () => _marks is { Visible: true } && _session is { } at && _shown is { Story: null } table && HasPartner(table, at.Chair),
            () => _session?.Chair ?? 0, chair => _shown is { } sits && chair < sits.Chairs.Length ? ShadeOf(sits.Chairs[chair]) : Open, _session,
            () => _shown is { } sits ? $"{_session?.Chair} {string.Join(' ', sits.Chairs.Select(c => $"{c.Kind}{c.Team}{c.Name}"))}" : "") { Name = "Chalk" }); // no text
        map.AddChild(_marks = new PlaceMarks(_mapPicture, start => Wish(Mine with { Start = Mine.Start == start ? -1 : start })));
        HBoxContainer below = Menu.Row(right, 12);
        _tableFacts = Menu.Column(below, 4, true);
        _tableFacts.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _another = null;
        if (IsHost)
        {
            var shores = new GridContainer { Columns = (MatchChoice.Open.Length + 3) / 2 };
            foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) shores.AddThemeConstantOverride(gap, 8);
            right.AddChild(shores);
            _shoreKeys = shores;
            // In an evening another coast can be had with one press too when this one was made by hand.
            _another = Menu.Key(below, T("Another coast"), AnotherCoast, 0, Kit.Low, size: Kit.Small, icon: "chance");
            _another.Name = "AnotherCoast"; // no text
            Shore(null, () => { if (!MatchChoice.OnCoast || MatchChoice.Map != _shown.Frame.Map) MatchChoice.ChooseCoast(Teams); });
            AddOwn(shores, map, _tight ? 84 : 92);
            foreach (MapPlan plan in MatchChoice.Open) Shore(plan, () => MatchChoice.SetMap(plan.Title));

            void Shore(MapPlan? plan, Action choose)
            {
                var key = new SetupScreen.ShoreKey(plan) { Name = plan == null ? "NewCoast" : $"Map{plan.Id}", CustomMinimumSize = new Vector2(0, _tight ? 84 : 92), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
                key.Pressed += () => { Main.Click(); TakeMap(choose); };
                shores.AddChild(key);
                _shores.Add(key);
            }
        }
        BuildStory(right);
        BuildRace(right);
        ReturnToStory();

        HBoxContainer foot = Menu.Row(body, 14);
        Menu.Key(foot, T("Back"), Leave, 170, 56, size: 22, icon: "back").SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (IsHost)
        {
            Button rules = Menu.Key(foot, T("Rules"), OpenRules, 170, 56, size: 22, icon: "gear");
            (rules.Name, rules.SizeFlagsVertical) = ("Rules", SizeFlags.ShrinkCenter); // no text
            AddAddress(foot);
        }
        AddNext(foot);
        _why = Menu.Words(foot, "", Kit.Text, Kit.Quiet, Look.Strong);
        (_why.SizeFlagsHorizontal, _why.HorizontalAlignment, _why.ClipText, _why.TextOverrunBehavior) = (SizeFlags.ExpandFill, HorizontalAlignment.Right, true, TextServer.OverrunBehavior.TrimEllipsis);
        _go = Menu.Key(foot, "", Go, 330, 64, Menu.Kind.Main, 36);
        _go.Name = "Go"; // no text
        ShowTable();
    }

    // ---- The coasts that the game draws ----

    /// <summary>The team of everybody at the table, also of those who are still awaited.</summary>
    private int[] Teams => TeamsOf(_session!.Table!);
    // The waves need a place on the map too, although they have no chair.
    private static int[] TeamsOf(Table table) => [.. table.Chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Team), .. table.Waves != null ? [1] : Array.Empty<int>()];

    private void TakeMap(Action choose)
    {
        if (_session is not { IsHost: true, Stage: Phase.Table }) return;
        choose();
        _session.SetFrame(FrameNow(), WavesNow());
    }

    // Whoever types a number gets this coast. Only when it has too little room for the persons at the table it is the one beside it: nobody is sent away by a number.
    private void TypeCoast(int number)
    {
        int persons = _session!.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) + (_session.Table.Waves != null ? 1 : 0);
        MatchChoice.SetCoast(NewCoast.Coast.Suited(Math.Clamp(number, 1, NewCoast.Coast.MostNumber), persons, alone: false));
    }

    private protected override bool LeaveField() => _rows != null && _head?.LeaveField() == true;

    private string OwnAddress()
    {
        string address = _address4 ?? HouseCall.Own()?.ToString() ?? "";
        return address != "" && _session!.Port != UdpCarrier.UsualPort && _address4 == null ? $"{address}:{_session.Port}" : address; // no text
    }

    /// <summary>What a friend has to type when he is not in the same house, or is not found by himself.</summary>
    private void AddAddress(HBoxContainer foot)
    {
        string address = OwnAddress();
        if (address == "") return;
        // A field that shows the address, and a press copies it.
        Button copy = null!;
        copy = Menu.Quietly(foot, $"{T("Address")}: {address}", () => // no text
        {
            DisplayServer.ClipboardSet(address);
            string said = copy.Text;
            (copy.CustomMinimumSize, copy.Text, copy.Disabled) = (copy.Size, T("Copied"), true);
            GetTree().CreateTimer(1.5).Timeout += () => { if (IsInstanceValid(copy)) (copy.Text, copy.Disabled) = (said, false); };
        }, "copy"); // no text
        (copy.Name, copy.SizeFlagsVertical) = ("Copy", SizeFlags.ShrinkCenter); // no text
    }

    private string? _address4;
    /// <summary>For pictures: they show no real address.</summary>
    internal void PretendAddress(string address) => _address4 = address;

    private protected override void Close()
    {
        _window?.QueueFree();
        (_window, _leave, _list) = (null, null, null);
        EndDrawing();
        ShowTable();
        FocusOn(_opener);
    }

    private void OpenRules()
    {
        NoteOpener();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, T("Rules of the match"), _tight ? 1380 : 1440, Done);
        _leave = Done;
        SetupScreen.FillRules(body);
        Reach(_window);

        void Done() { if (_session?.Table?.Story == null) _session?.SetFrame(FrameNow(), WavesNow()); Close(); }
    }

    private void Go()
    {
        if (GoRace()) return;
        if (IsHost) _session!.Start((ulong)Time.GetUnixTimeFromSystem());
        else Wish(Mine with { Ready = !Mine.Ready });
    }

    private void Wish(Chair wish) => _session!.Wish(wish);

    // ---- What changes ----

    private void TableChanged()
    {
        if (FollowWar()) return;
        bool first = _shown == null || _rows == null;
        Table? before = _shown;
        _shown = _session!.Table!;
        if (first)
        {
            // The colour that I had last, or the first that is free: everybody sees from the start who is who.
            if (Mine.Colour < 0)
            {
                bool Free(int colour) => _shown.Chairs.All(c => !c.Plays || c.Colour != colour);
                Wish(Mine with { Colour = Free(MatchChoice.Colour) ? MatchChoice.Colour : Enumerable.Range(0, Sides.Colours).First(Free) });
            }
            Callable.From(Build).CallDeferred();
            return;
        }
        if (_shown.Chairs.Count(c => c.Kind == ChairKind.Person) > before!.Chairs.Count(c => c.Kind == ChairKind.Person)) Main.Click(); // somebody has come
        // More players, or other teams: a coast that chance has drawn and that does not suit them gives way to another one.
        if (IsHost && _shown.Story == null && _shown.Race == null && _shown.Frame.Map == MatchChoice.Map && MatchChoice.SuitCoast(Teams)) { Callable.From(() => TakeMap(() => { })).CallDeferred(); return; }
        // What is behind a window or a list is shown when it closes: else it would close under the hand of the player.
        if (_window != null || _list != null) { _late = true; return; }
        Callable.From(ShowTable).CallDeferred();
    }

    private protected override void ListClosed() { if (_late) Callable.From(ShowTable).CallDeferred(); }

    private void ShowTable()
    {
        if (_rows == null || !AtTable || _window != null || _list != null) return;
        _late = false;
        _shown = _session!.Table!;
        FillChairs();
        ShowEvening();
        ShowStory();
        // As wide as the picture of the map wants to be: a guest has no small ones below it. Missions and sharp battles need all the room.
        _right!.CustomMinimumSize = new Vector2(_shown.Story != null || _shown.Race != null || !IsHost || _shown.Frame.Isle ? _tight ? 660 : 800 : _tight ? 560 : 680, 0);
        string map = _shown.Frame.Map;
        int? coast = NewCoast.Coast.NumberOf(map);
        // The name of a map made by hand is on its tile, which is lit. A guest has no tiles.
        bool named = IsHost && MatchChoice.Open.Any(m => m.Title == map), evening = IsHost && _shown.Running == null && _session.Evening is { IsEmpty: false } && !_shown.Frame.Isle;
        _head!.Visible = _shown.Story == null && !named;
        if (_another != null) _another.Visible = named && evening;
        _head.Show((IsHost ? Shown(map) : MapName.Full(map)).Caps(), coast, evening);
        if (_shoreKeys != null) _shoreKeys.Visible = !_shown.Frame.Isle && _shown.Story == null; // the island has a coast of its own
        foreach (SetupScreen.ShoreKey key in _shores)
        {
            key.Mark();
            key.FocusNeighborTop = coast != null ? key.GetPathTo(_head.Another) : "";
        }
        if (_shores.Count > 0) _head.Below(_shores[0]);
        MarkOwn();
        _marks!.Show(_shown, _session.Chair);
        ShowTableFacts();
        ShowGo();
        ShowRace();
        if (_shown.Race != null) { } else if (_shown.Story != null) Ahead.Want(map, _shown.Frame.Sea); else Ahead.Want(map, _shown.Frame.Sea, race: false);
        Reach(this);
    }

    private void ShowGo()
    {
        Chair[] all = [.. _shown!.Chairs.Where(c => c.Plays)];
        // Everybody's computer draws the coast for itself, and compares it with that of the host.
        Chair? other = all.FirstOrDefault(c => c.Land == LandState.Other), draws = all.FirstOrDefault(c => c.Land == LandState.Waits);
        string[] rest = [.. all.Where(c => c is { Kind: ChairKind.Person, Ready: false }).Select(c => c.Name)];
        string enemy = all.Length < 2 ? T("Nobody else is here") : _shown.Missing == "enemy" ? T("All are in one team") : other != null ? T($"{other.Name} has another coast") : ""; // no text
        Reason = enemy != "" ? enemy : draws != null ? draws == Mine ? T("The coast is being drawn") : T($"{draws.Name} is still drawing the coast") : IsHost && _shown.Missing == "ready" ? $"{T("Not ready")}: {Menu.Facts(rest)}" : IsHost || !Mine.Ready || _shown.Missing != null ? "" : T($"{_shown.Chairs[0].Name} can start now");
        DressGo(IsHost ? _shown.Running != null ? T("NEXT MATCH") : _session!.IsRevenge ? Again : T("START") : Mine.Ready ? T("NOT READY") : T("READY", "person"), IsHost || !Mine.Ready, IsHost && _shown.Missing != null, Reason);
    }

    /// <summary>What everybody waits for, or nothing.</summary>
    private string Reason { get; set; } = "";

    /// <summary>The large key. One that cannot be pressed says in itself why. A guest, who can press his, has it beside the key.</summary>
    private void DressGo(string says, bool main, bool locked, string why)
    {
        bool tells = locked && why != "";
        (_go!.Disabled, _go.Text) = (locked, tells ? why : says);
        Menu.Dress(_go, main ? Menu.Kind.Main : Menu.Kind.Plain, Kit.Page);
        _go.AutowrapMode = tells ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _go.ClipText = tells;
        if (tells)
        {
            // In two lines at most.
            const float room = 330 - 40;
            bool two = Look.Wide(why, Kit.Text, Look.Strong) > room;
            _go.AddThemeFontOverride("font", Look.Strong); // no text
            _go.AddThemeFontSizeOverride("font_size", two ? Menu.Letters(why, Kit.Small, room * 1.75f, Look.Strong, true) : Kit.Text); // no text
            _go.AddThemeConstantOverride("line_spacing", 0); // no text
            _go.AddThemeColorOverride("font_disabled_color", Kit.Quiet); // no text
        }
        _why!.Text = locked ? "" : why;
    }

    /// <summary>What is not as usual in the rules of this match. The guests see here what the host has chosen.</summary>
    private void ShowTableFacts()
    {
        foreach (Node old in _tableFacts!.GetChildren()) { _tableFacts.RemoveChild(old); old.QueueFree(); }
        var all = new HFlowContainer();
        all.AddThemeConstantOverride("h_separation", 22);
        MatchSetup frame = _shown!.Frame;
        if (_shown.Waves is { } waves && !IsHost) Say("wave", $"{(frame.Isle ? T("The walking island") : T("Survival"))}: {T(MatchChoice.NameOf(waves.Level))}"); // no text
        if (frame.Sea != MatchChoice.UsualSea && !frame.Isle) Say("wave", frame.Sea switch { SeaSpeed.LowWater => T("Low water, no tide"), SeaSpeed.HighWater => T("High water, no tide"), SeaSpeed.Normal => T("Normal sea"), _ => T("Very slow sea") });
        if (frame.Weather != WeatherChoice.Sometimes) Say("w-rain", frame.Weather == WeatherChoice.None ? T("No weather") : T("Weather often"));
        if (frame.Hour != DayChoice.Day) Say("moon", DaySign.NameOf(frame.Hour));
        if (frame.MapKnown) Say("eye", T("Map open"));
        if (frame.UnlimitedMoney) Say("vent", T("Unlimited money"));
        if (frame.Weapons != MassWeapons.All) Say("nuclear", frame.Weapons == MassWeapons.None ? T("No big weapons") : T("No nuclear missiles"));
        if (frame.Mode == MatchMode.Bases && !frame.Boons) Say("ability", $"{T("Powers")}: {T("Off", "powers")}"); // no text
        if (frame.Mode == MatchMode.Bases && !frame.Giants) Say("fortress", $"{T("Giants")}: {T("Off", "powers")}"); // no text
        if (frame.Mode == MatchMode.Bases && !frame.Landmarks && !frame.Isle && MapFile.PlacesOf(frame.Map) > 2) Say("flag", $"{T("Places to capture")}: {T("Off", "places")}"); // no text
        if (!frame.Wild && !frame.AgainstOne && frame.Mode == MatchMode.Bases && WildPlan.IsThere(frame.Map)) Say("volcano", $"{T("Wild land")}: {T("Off", "powers")}"); // no text
        if (all.GetChildCount() > 0) _tableFacts.AddChild(all); else all.Free();

        void Say(string icon, string words)
        {
            HBoxContainer one = Menu.Row(all, 7);
            Menu.Sign(one, icon, 24, Menu.Gold);
            Menu.Words(one, words, Kit.Small, Kit.Rest, Look.Strong);
        }
    }

    // ---- The map ----

    /// <summary>Whether somebody plays on the side of a chair, so that a plan has a reader.</summary>
    private static bool HasPartner(Table table, int me) => table.Race == null && table.Running == null && table.Chairs.Where((c, n) => n != me && c.Plays && (table.Waves != null || c.Team == table.Chairs[me].Team)).Any();

    private void MoveSea(double delta)
    {
        if (_marks == null || _shown == null || _rows == null || _shown.Story != null) return;
        MatchSetup frame = _shown.Frame;
        // A coast that is not drawn yet: its sign moves until the picture is there.
        bool ready = CoastWork.Want(frame.Map, CoastWork.Page.Match);
        if (ready == _drawing!.Visible)
        {
            (_drawing.Visible, _marks.Visible, _sea) = (!ready, ready, ("", -1));
            _marks.Show(_shown, _session!.Chair);
            foreach (SetupScreen.ShoreKey key in _shores) key.Mark();
        }
        if (!ready) return;
        _tideClock = (_tideClock + delta / 12 * Tide.Cycle) % Tide.Cycle;
        int moment = frame.Sea switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => Tide.FloodAt, _ => (int)_tideClock };
        (string, float) sea = (frame.Map, Mathf.Snapped(Tide.Level(moment) / 1000f, 0.1f));
        if (sea == _sea) return;
        _sea = sea;
        Vector2 before = _mapPicture.GetSize();
        Handed.Over(_mapPicture, MapCard.Paint(MapFile.Plan(frame.Map).Id, sea.Item2));
        if (_mapPicture.GetSize() != before) _marks.Arrange();
    }

    /// <summary>The start places on the map in the colours of who has taken them. A click takes one, a second click leaves it to chance.</summary>
    private sealed partial class PlaceMarks(Texture2D picture, Action<int> choose) : Control
    {
        private readonly List<Button> _keys = [];
        private Chair[] _chairs = [];
        private MapPlan? _plan;
        private const float Reach = 21;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            Resized += Arrange;
        }

        private bool _near;

        public override void _Process(double delta)
        {
            bool near = IsVisibleInTree() && GetGlobalRect().HasPoint(GetGlobalMousePosition());
            if (near == _near) return;
            _near = near;
            QueueRedraw();
        }

        public void Show(Table table, int me)
        {
            (_chairs, _plan) = (table.Chairs, MatchChoice.PlanOf(table.Frame.Map));
            int places = _plan.Starts.Length > 2 && !table.Frame.Isle ? _plan.Starts.Length : 0;
            while (_keys.Count > places) { Button last = _keys[^1]; _keys.RemoveAt(_keys.Count - 1); RemoveChild(last); last.QueueFree(); }
            while (_keys.Count < places)
            {
                int start = _keys.Count;
                var key = new Button { Name = $"Start{start + 1}", Text = $"{start + 1}", MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.None }; // no text
                key.AddThemeFontOverride("font", Look.Strong);
                key.Pressed += () => { Main.Click(); choose(start); };
                _keys.Add(key);
                AddChild(key);
            }
            // As on the set-up: with several on a side the edge of a disc says who is a friend.
            bool sides = _chairs.Count(c => c.Plays) > 2;
            int own = me >= 0 && me < _chairs.Length ? _chairs[me].Team : -1;
            for (int n = 0; n < places; n++)
            {
                int holder = HolderOf(n);
                // Nobody takes the place of another person.
                _keys[n].Disabled = holder >= 0 && holder != me && _chairs[holder].Kind == ChairKind.Person;
                DressPlace(_keys[n], Reach, holder < 0 ? null : ShadeOf(_chairs[holder]), holder == me ? Colors.White : holder < 0 || !sides ? Kit.Ground : _chairs[holder].Team == own ? Kit.Ally : Look.Danger, holder == me || sides ? 4 : 2);
            }
            Arrange();
        }

        private int HolderOf(int start) => Array.FindIndex(_chairs, c => c.Plays && c.Start == start);

        private Vector2 On(int[] place)
        {
            Vector2 cells = picture.GetSize();
            float scale = Math.Min(Size.X / cells.X, Size.Y / cells.Y), point = Map.CellSize * (_plan!.Practice ? PlainLand.CardStep : 1);
            return (Size - cells * scale) / 2 + new Vector2(place[0], place[1]) / point * scale;
        }

        public void Arrange()
        {
            QueueRedraw();
            if (_plan == null || picture.GetSize().X <= 0) return;
            for (int n = 0; n < _keys.Count; n++) (_keys[n].Size, _keys[n].Position) = (Vector2.One * Reach * 2, On(_plan.Starts[n].Land) - Vector2.One * Reach);
        }

        public override void _Draw()
        {
            if (_plan == null || picture.GetSize().X <= 0) return;
            // As on the set-up: the vents come with the mouse.
            if (_near) foreach (int[] place in _plan.Vents.SelectMany(v => v.Places).SelectMany(p => p)) SetupScreen.Dot(this, On(place), "", Menu.Gold, 0.75f);
        }
    }
}
