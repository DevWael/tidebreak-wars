using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The table between two matches of an evening: the score of tonight, and the next match with one press. docs/evening.md
public sealed partial class TogetherScreen
{
    private bool _wasHost, _starts;                         // _starts: the next match begins as soon as all can
    private double _startsUntil;
    private (ulong Id, int Games) _evening;                 // what the bands show

    /// <summary>What stands on the key when the same match comes once more.</summary>
    private string Again => _session!.Last is { } last && last.Persons.Select(p => last.Setup.Players[p.Player].Side).Distinct().Count() > 1 ? T("REVENGE") : T("PLAY AGAIN");

    // ---- The cups ----

    /// <summary>The cups of tonight. Before the first match a cup alone marks who has won the last evening of these friends.</summary>
    private (bool Cup, int? Number) CupsOf(int chair)
    {
        if (_session?.Persons.FirstOrDefault(p => p.Player == chair) is not { } person) return default;
        return _session.Evening is { IsEmpty: false } evening ? (true, evening.CupsOf(person.Key)) : (_lastBest.Contains(person.Key), null);
    }

    /// <summary>The cups stand in the bands. Which match gave them is behind this key.</summary>
    private void Cups(HBoxContainer head)
    {
        if (_session!.Evening is not { IsEmpty: false }) return;
        // A long name of the side gets smaller letters, so that the key keeps its room.
        Label name = head.GetChildren().OfType<Label>().First();
        int size = Menu.Letters(name.Text, Kit.Text, Room - 120 - 160, Look.Title);
        name.AddThemeFontSizeOverride("font_size", size); // no text
        Button key = Menu.Key(head, T("Last matches"), OpenCups, Math.Min(220, Room - 120 - Look.Wide(name.Text, size, Look.Title)), Kit.Low, size: Kit.Small, icon: "best");
        (key.Name, key.SizeFlagsVertical) = ("Cups", SizeFlags.ShrinkCenter); // no text
    }

    private void OpenCups()
    {
        if (_session?.Evening is not { IsEmpty: false } evening) return;
        Shut();
        Control root = null!;
        (root, VBoxContainer body) = Menu.Window(this, T("Last matches"), 1180, () => root.QueueFree());
        root.Name = "CupsWindow"; // no text
        root.AddChild(new LanguageWindow.OnEsc(() => root.QueueFree()));
        body.AddChild(new EveningStrip(evening, _session.Persons.FirstOrDefault(p => p.Player == _session.Chair)?.Key ?? 0) { CustomMinimumSize = new Vector2(0, 200), SizeFlagsHorizontal = SizeFlags.ExpandFill });
    }

    /// <summary>Who has played tonight and is not at the table now, with his cups.</summary>
    private void AddAway()
    {
        if (_session!.Evening is not { IsEmpty: false } evening || _session.Persons.Count == 0) return; // back from a match nobody is counted yet
        (string, int)[] away = [.. evening.Friends.Where(f => _session.Persons.All(p => p.Key != f.Key)).Select(f => (f.Name, evening.CupsOf(f.Key)))];
        if (away.Length > 0) Under(new Away(away) { Name = "Away", CustomMinimumSize = new Vector2(0, 30) }); // no text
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
                Game.Cups.Draw(this, new Vector2(x, Size.Y / 2), 18, cups > 0 ? Menu.Gold.Darkened(0.2f) : new Color("5c6b74"));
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
    }

    /// <summary>A match that runs can be watched. A round of the war has no room for guests.</summary>
    private static bool CanWatch(Invitation match) => match.Runs && !match.Map.StartsWith(HouseCall.Coast);

    private bool CanChangeSides => IsHost && _shown is { Running: null, Waves: null, Story: null, Race: null } && _session!.IsRevenge && _shown.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Team).Distinct().Count() > 1 && MapFile.PlacesOf(_shown.Frame.Map) > 2;

    private void AddNextSides()
    {
        string words = Shown(T("Change sides")).Caps();
        Menu.Key(_fields, T("Change sides"), ChangeSides, Math.Min(Look.Wide(words, Kit.Text, Look.Title) + 36, (Room - 2 * Edge - 8) / 2), _tight ? Kit.Low : 50, size: Kit.Text).Name = "NextSides"; // no text
    }

    private void ShowEvening()
    {
        if (_session?.Evening is { IsEmpty: false } evening)
        {
            _evening = (evening.Id, evening.Games.Length);
            Evenings.Keep(evening); // what the host has counted is what counts
        }
        if (_session?.Evening is { IsEmpty: false } last && last.Games[^1].Way == Way.Sharp) Evenings.Keep(last);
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

    /// <summary>What the people at the table cannot play is not there, and a guest only reads the one that is chosen.</summary>
    private protected override Kind[] KindsNow
    {
        get
        {
            Sort now = SortNow;
            int people = _shown!.Chairs.Count(c => c.Kind == ChairKind.Person);
            (Sort Kind, string Name, bool On)[] all = [(Sort.Bases, T("With bases"), true), (Sort.Harbour, T("King of the harbour"), true), (Sort.Survival, T("Survival"), people <= Table.MostDefenders), (Sort.Isle, T("The walking island"), people <= Table.MostDefenders), (Sort.Vents, T("Vents only"), true), // nobody is sent away
                (Sort.Story, T("Mission"), people <= 2 && MissionPlan.Two.Length > 0), (Sort.Tourney, T("Tournament"), people >= Tourney.Least), (Sort.Sharp, T("Sharp battle"), true)];
            return [.. all.Where(k => k.Kind == now || IsHost && k.On).Select(k => new Kind($"Kind{k.Kind}", k.Name, k.Kind == now, () => TakeSort(k.Kind)))]; // no text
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

    /// <summary>Its plan, and above the coast what is played in each match of it.</summary>
    private void AddPlan()
    {
        Heading(false, T("Tournament"));
        TourneyPlan plan = Under(new TourneyPlan(_shown!.Tourney!, Who) { Name = "Plan", SizeFlagsVertical = SizeFlags.ExpandFill }); // no text
        if (_shown.Running == null) return;
        MatchSetup frame = _shown.Frame;
        (string Id, string Name, bool Now, Action Take)[] all = [("DuelBases", T("With bases"), frame is { Harbour: false, Mode: MatchMode.Bases }, () => MatchChoice.SetBases(true)), ("DuelHarbour", T("King of the harbour"), frame.Harbour, MatchChoice.SetHarbour), ("DuelVents", T("Vents only"), frame.Mode == MatchMode.Vents, () => MatchChoice.SetBases(false))]; // no text
        SetField("Duels", "", all.First(d => d.Now).Name, under => OpenList(under, T("Match"), 1, // no text
            [.. all.Select(d => (d.Id, d.Name, "", true, d.Now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); TakeMap(d.Take); })))]), IsHost);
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
        string[] fresh = MatchChoice.OnCoast ? [] : [.. MatchChoice.Open.Select(m => m.Title).Where(m => m != table.Frame.Map && MapFile.PlacesOf(m) >= needs && _session.Evening?.Games.All(g => g.Map != m) != false)];
        if (fresh.Length > 0) MatchChoice.SetMap(fresh[(int)(GD.Randi() % fresh.Length)]); else MatchChoice.DrawCoast(Teams);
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
        session.SitsDown();
        FollowLastEvening(session);
        if (_stands && session.Evening is { IsEmpty: false } evening && _evening != (evening.Id, evening.Games.Length)) { _evening = (evening.Id, evening.Games.Length); _late = true; }
        if (_wasHost != session.IsHost && _stands) { _stands = false; TakeKind(); TakeTable(); Callable.From(Rebuild).CallDeferred(); return; } // the old host has left, and I am the next one
        if (!_starts || !session.IsHost) return;
        if (Time.GetTicksMsec() / 1000.0 > _startsUntil || _window != null) { _starts = false; return; }
        if (session.TableOfHost?.Missing is "ready" or "away") { _starts = false; return; } // somebody wants a break. It says who
        if (session.TableOfHost?.Missing == null && session.Start((ulong)Time.GetUnixTimeFromSystem())) _starts = false;
    }
}
