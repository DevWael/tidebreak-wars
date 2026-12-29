using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The table between two matches of an evening: the score of tonight, and the next match with one press. docs/evening.md
public sealed partial class TogetherScreen
{
    private bool _wasHost, _starts;                         // _starts: the next match begins as soon as all can
    private double _startsUntil;
    private Button? _sides;
    private (ulong Id, int Games) _evening;                 // what the rows show

    /// <summary>What stands on the key when the same match comes once more.</summary>
    private string Again => _session!.Last is { } last && last.Persons.Select(p => last.Setup.Players[p.Player].Side).Distinct().Count() > 1 ? T("REVENGE") : T("PLAY AGAIN");

    // ---- The cups ----

    /// <summary>The cups of tonight. Before the first match a cup alone marks who has won the last evening of these friends.</summary>
    private (bool Cup, int? Number) CupsOf(int chair)
    {
        if (_session?.Persons.FirstOrDefault(p => p.Player == chair) is not { } person) return default;
        return _session.Evening is { IsEmpty: false } evening ? (true, evening.CupsOf(person.Key)) : (_lastBest.Contains(person.Key), null);
    }

    private void OpenCups()
    {
        if (_session?.Evening is not { IsEmpty: false } evening) return;
        Control root = null!;
        (root, VBoxContainer body) = Menu.Window(this, T("Last matches"), 1180, () => root.QueueFree());
        root.Name = "CupsWindow"; // no text
        root.AddChild(new LanguageWindow.OnEsc(() => root.QueueFree()));
        body.AddChild(new EveningStrip(evening, _session.Persons.FirstOrDefault(p => p.Player == _session.Chair)?.Key ?? 0) { CustomMinimumSize = new Vector2(0, 200), SizeFlagsHorizontal = SizeFlags.ExpandFill });
    }

    /// <summary>Who has played tonight and is not at the table now, with his cups.</summary>
    private void AddAway(VBoxContainer list)
    {
        if (_session!.Evening is not { IsEmpty: false } evening || _session.Persons.Count == 0) return; // back from a match nobody is counted yet
        (string, int)[] away = [.. evening.Friends.Where(f => _session.Persons.All(p => p.Key != f.Key)).Select(f => (f.Name, evening.CupsOf(f.Key)))];
        if (away.Length > 0) list.AddChild(new Away(away) { Name = "Away", CustomMinimumSize = new Vector2(0, 30) }); // no text
    }

    private sealed partial class Away((string Name, int Cups)[] all) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw()
        {
            Look.Turn(this);
            float room = Size.X / all.Length, x = 8;
            foreach ((string name, int cups) in all)
            {
                int letters = Menu.Letters(name, Kit.Small, room - 70, Look.Strong, true);
                Look.Plain(this, new Vector2(x, Size.Y / 2 + 7), name, letters, Menu.Quiet, font: Look.Strong);
                x += Look.Wide(name, letters, Look.Strong) + 16;
                Cups.Draw(this, new Vector2(x, Size.Y / 2), 18, cups > 0 ? Menu.Gold.Darkened(0.2f) : new Color("5c6b74"));
                Look.Plain(this, new Vector2(x + 14, Size.Y / 2 + 7), $"{cups}", Kit.Text, Kit.Quiet, font: Look.Title);
                x += 54;
            }
            Look.Straight(this);
        }
    }

    // ---- The evening before ----

    private ulong[] _lastBest = [];
    private int _lastHere = -1;

    private void FollowLastEvening(Session session)
    {
        int here = 0;
        foreach (Person person in session.Persons) here = HashCode.Combine(here, person.Key, person.Player);
        if (here == _lastHere) return;
        (_lastHere, _lastBest) = (here, Evenings.LastWinners([.. session.Persons.Select(p => p.Key)], session.Evening));
        _rows?.PropagateCall(CanvasItem.MethodName.QueueRedraw);
    }

    /// <summary>A match that runs can be watched. A round of the war has no room for guests.</summary>
    private static bool CanWatch(Invitation match) => match.Runs && !match.Map.StartsWith(HouseCall.Coast);

    private void AddNext(HBoxContainer foot)
    {
        _wasHost = IsHost;
        _sides = Menu.Key(foot, T("Change sides"), ChangeSides, 0, Kit.High, size: Kit.Text);
        (_sides.Name, _sides.SizeFlagsVertical) = ("NextSides", SizeFlags.ShrinkCenter); // no text
    }

    private void ShowEvening()
    {
        if (_session?.Evening is { IsEmpty: false } evening)
        {
            _evening = (evening.Id, evening.Games.Length);
            Evenings.Keep(evening); // what the host has counted is what counts
        }
        _sides!.Visible = IsHost && _shown is { Running: null, Waves: null, Story: null, Race: null } && _session!.IsRevenge && _shown.Chairs.Where(c => c.Plays).Select(c => c.Team).Distinct().Count() > 1 && MapFile.PlacesOf(_shown.Frame.Map) > 2;
    }

    // ---- Matches about a place, and short ones ----

    /// <summary>Back from a match about the harbour or a race for vents: the next one is of the same kind.</summary>
    private bool TakeShortKind()
    {
        if (_session is not { IsHost: true, Table: { Waves: null, Story: null, War: null, Frame: var frame } } || frame is { Harbour: false, Mode: MatchMode.Bases }) return false;
        if (frame.Harbour) MatchChoice.SetHarbour(); else MatchChoice.SetBases(false);
        return true;
    }

    // ---- The kind of match ----

    private enum Sort { Bases, Harbour, Survival, Isle, Vents, Story, Tourney, Sharp }

    private Sort SortNow => _shown switch
    {
        { Running: not null } => Sort.Tourney, { Race: not null } => Sort.Sharp, { Story: not null } => Sort.Story, { Waves: not null, Frame.Isle: true } => Sort.Isle, { Waves: not null } => Sort.Survival,
        { Frame.Harbour: true } => Sort.Harbour, { Frame.Mode: MatchMode.Vents } => Sort.Vents, _ => Sort.Bases,
    };

    /// <summary>The kinds stand in the head like the pages of every screen. What the people at the table cannot play is not there, and a guest sees the one that is chosen.</summary>
    private void AddKinds()
    {
        foreach (Node old in _kinds!.GetChildren()) { _kinds.RemoveChild(old); old.QueueFree(); }
        Sort now = SortNow;
        int people = _shown!.Chairs.Count(c => c.Kind == ChairKind.Person);
        (Sort Kind, string Name, bool On)[] all = [(Sort.Bases, T("With bases"), true), (Sort.Harbour, T("King of the harbour"), true), (Sort.Survival, T("Survival"), people <= Table.MostDefenders), (Sort.Isle, T("The walking island"), people <= Table.MostDefenders), (Sort.Vents, T("Vents only"), true), // nobody is sent away
            (Sort.Story, T("Mission"), people <= 2 && MissionPlan.Two.Length > 0), (Sort.Tourney, T("Tournament"), people >= Tourney.Least), (Sort.Sharp, T("Sharp battle"), true)];
        all = [.. all.Where(k => k.Kind == now || IsHost && k.On)];
        // One line beside the name of the screen, in every language.
        int letters = _tight ? 19 : 21;
        float room = GetViewportRect().Size.X - 230 - Look.Wide(Shown(T("Play together")).Caps(), _tight ? 38 : 44, Look.Title);
        while (letters > Look.Least && all.Sum(k => Look.Wide(k.Name, letters, Look.Strong) + 38) > room) letters--;
        var group = new ButtonGroup();
        foreach ((Sort kind, string name, _) in all)
        {
            Button key = Menu.Key(_kinds, name, () => { if (kind != now) TakeSort(kind); }, 0, 48, size: letters, option: true);
            (key.Name, key.ButtonGroup, key.Disabled) = ($"Kind{kind}", group, !IsHost || RaceGoes); // no text
            key.SetPressedNoSignal(kind == now);
            if (kind != now || !key.Disabled) continue;
            key.AddThemeStyleboxOverride("disabled", key.GetThemeStylebox("pressed")); // no text
            key.AddThemeColorOverride("font_disabled_color", Menu.Ink); // no text
        }
    }

    private void TakeSort(Sort kind)
    {
        if (_shown!.Running != null) _session!.SetTourney(false);
        Action frame = kind switch { Sort.Harbour => MatchChoice.SetHarbour, Sort.Vents or Sort.Tourney => () => MatchChoice.SetBases(false), _ => () => MatchChoice.SetBases(true) };
        if (kind == Sort.Survival) { TakeSurvival(Seats(_shown.Chairs).Length); return; }
        if (kind == Sort.Isle) { TakeMap(MatchChoice.SetIsle); return; }
        if (kind == Sort.Story) { TakeStory(StoryNow()); return; }
        if (_shown.Waves != null || _shown.Story != null) Arrange(n => n, 0, frame);
        else if (kind != Sort.Tourney || !_shown.Frame.Harbour) TakeMap(frame); // a tournament has short matches, for who waits has to wait for them
        if (kind == Sort.Tourney) _session!.SetTourney(true);
        if (kind == Sort.Sharp) TakeSharp(_lastSharp ?? Campaign.NextSharp.Id);
    }

    // ---- A tournament ----

    /// <summary>What is played in each match of it.</summary>
    private void AddDuels()
    {
        MatchSetup frame = _shown!.Frame;
        Button[] keys = Menu.Choice(_rows!, [T("With bases"), T("King of the harbour"), T("Vents only")], frame.Harbour ? 1 : frame.Mode == MatchMode.Vents ? 2 : 0,
            n => TakeMap(n == 1 ? MatchChoice.SetHarbour : () => MatchChoice.SetBases(n == 0)), high: _tight ? 38 : 42, size: _tight ? 17 : 18);
        for (int n = 0; n < keys.Length; n++) keys[n].Name = $"Duel{(n == 0 ? Sort.Bases : n == 1 ? Sort.Harbour : Sort.Vents)}"; // no text
    }

    private void AddPlan()
    {
        if (_shown is { Race: null, Tourney: { } tourney }) _rows!.AddChild(new TourneyPlan(tourney, Who) { Name = "Plan", SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 150) }); // no text
    }

    private (string Name, string Country, int Colour) Who(ulong key)
    {
        string name = _session!.NameOf(key) ?? "?";
        if (_session.Table!.Chairs.FirstOrDefault(c => c.Kind == ChairKind.Person && c.Name == name) is { } chair) return (name, chair.Country, chair.Colour);
        return _session.Evening?.Find(key) is { } friend ? (friend.Name, friend.Country, friend.Colour) : (name, Table.Any, -1);
    }

    // ---- One press ----

    private void ChangeSides()
    {
        if (_session is not { Last: { } last } session) return;
        session.Arrange(NextMatch.OtherSides(session.Table!, last.Setup, last.Starts, session.LastPlayers));
        BeginSoon();
    }

    /// <summary>In an evening one on which nobody has been tonight. The game draws a new one when it has drawn this one, or when all were played.</summary>
    private void AnotherCoast()
    {
        Table table = _session!.Table!;
        int needs = table.Chairs.Count(c => c.Plays) + (table.Waves != null ? 1 : 0);
        string[] fresh = MatchChoice.OnCoast ? [] : [.. MatchChoice.Open.Select(m => m.Title).Where(m => m != table.Frame.Map && MapFile.PlacesOf(m) >= needs && _session.Evening!.Games.All(g => g.Map != m))];
        TakeMap(() => { if (fresh.Length > 0) MatchChoice.SetMap(fresh[(int)(GD.Randi() % fresh.Length)]); else MatchChoice.DrawCoast(Teams); });
    }

    private void MixTeams()
    {
        Chair[] chairs = _session!.Table!.Chairs;
        // With an odd number a computer helps the smaller team.
        if (chairs.Count(c => c.Plays) % 2 == 1 && Array.FindIndex(chairs, c => !c.Plays) is >= 0 and var free) { _session.SetChair(free, new Chair(ChairKind.Computer, 0, Level: LevelNow(chairs))); chairs = _session.TableOfHost!.Chairs; }
        int[] at = [.. Enumerable.Range(0, chairs.Length).Where(n => chairs[n].Plays)], teams = NextMatch.OtherTeams([.. at.Select(n => chairs[n].Team)]);
        _session.Arrange([.. chairs.Select((c, n) => (Array.IndexOf(at, n) is >= 0 and var seat ? teams[seat] : c.Team, -1))]);
    }

    // The new table is only on its way, and a coast that the game draws takes its time.
    private void BeginSoon() => (_starts, _startsUntil) = (true, Time.GetTicksMsec() / 1000.0 + 90);

    /// <summary>In every picture at the table.</summary>
    private void FollowEvening()
    {
        if (_session is not { } session || _shown == null) return;
        FollowLastEvening(session);
        if (_rows != null && session.Evening is { IsEmpty: false } evening && _evening != (evening.Id, evening.Games.Length)) { _evening = (evening.Id, evening.Games.Length); if (_window != null || _list != null) _late = true; else Callable.From(ShowTable).CallDeferred(); }
        if (_wasHost != session.IsHost && _rows != null) { _rows = null; TakeKind(); TakeTable(); Callable.From(Build).CallDeferred(); return; } // the old host has left, and I am the next one
        if (!_starts || !session.IsHost) return;
        if (Time.GetTicksMsec() / 1000.0 > _startsUntil || _window != null) { _starts = false; return; }
        if (session.TableOfHost?.Missing is "ready") { _starts = false; return; } // somebody wants a break. It says who
        if (session.TableOfHost?.Missing == null && session.Start((ulong)Time.GetUnixTimeFromSystem())) _starts = false;
    }
}
