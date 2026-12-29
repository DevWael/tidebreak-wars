using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// The table between two matches of an evening: the score of tonight, and the next match with one press. docs/evening.md
public sealed partial class TogetherScreen
{
    private EveningStrip? _strip;
    private bool _wasHost, _starts;                         // _starts: the next match begins as soon as all can
    private double _startsUntil;
    private readonly List<Button> _next = [];
    private static readonly Dictionary<ulong, int> _seen = [];  // how many matches of an evening were shown already

    /// <summary>What stands on the key when the same match comes once more.</summary>
    private string Again => _session!.Last is { } last && last.Persons.Select(p => last.Setup.Players[p.Player].Side).Distinct().Count() > 1 ? T("REVENGE") : T("PLAY AGAIN");

    private void AddEvening(VBoxContainer body)
    {
        (_strip, _wasHost) = (null, IsHost);
        if (_session!.Evening is not { IsEmpty: false } evening) return;
        int seen = _seen.GetValueOrDefault(evening.Id);
        _seen[evening.Id] = evening.Games.Length;
        body.AddChild(_strip = new EveningStrip(evening, Identity.Passport.Print, seen < evening.Games.Length ? 1 : 0) { Name = "Evening", CustomMinimumSize = new Vector2(0, _tight ? 92 : evening.Friends.Length <= 4 ? 144 : 112) }); // no text
    }

    // ---- The evening before ----

    private ulong[] _lastBest = [];
    private int _lastHere = -1;

    /// <summary>A small cup beside the name of who has won the last evening of these friends.</summary>
    private bool WonLast(int chair) => _session?.Persons.FirstOrDefault(p => p.Player == chair) is { } person && _lastBest.Contains(person.Key);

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
        _next.Clear();
        if (!IsHost || _session!.Evening is not { IsEmpty: false } || _shown!.Story != null) return;
        Next("NextSides", T("Change sides"), "again", ChangeSides); // no text
        Next("NextCoast", T("Another coast"), "globe", AnotherCoast); // no text
        Next("NextTeams", T("Mix the teams"), "chance", MixTeams); // no text

        void Next(string name, string text, string icon, Action press)
        {
            Button key = Menu.Key(foot, text, press, _tight ? 200 : 230, 56, size: 21, icon: icon);
            (key.Name, key.SizeFlagsVertical) = (name, SizeFlags.ShrinkCenter);
            _next.Add(key);
        }
    }

    private void ShowEvening()
    {
        if (_session?.Evening is { IsEmpty: false } evening)
        {
            if (_strip == null) { Callable.From(Build).CallDeferred(); return; } // it is another table now
            _strip.Show(evening);
            Evenings.Keep(evening); // what the host has counted is what counts
        }
        if (_next.Count == 0) return;
        if (_shown!.Running != null) { foreach (Button key in _next) key.Visible = false; return; }
        foreach (Button key in _next) key.Visible = true;
        Chair[] all = [.. _shown!.Chairs.Where(c => c.Plays)];
        bool against = _shown.Waves == null && _shown.Story == null && all.Select(c => c.Team).Distinct().Count() > 1;
        _next[0].Visible = against && MapFile.PlacesOf(_shown.Frame.Map) > 2 && _session!.IsRevenge;
        _next[2].Visible = against && all.Count(c => c.Kind == ChairKind.Person) > 2;
    }

    // ---- Matches about a place, and short ones ----

    /// <summary>Back from a match about the harbour or a race for vents: the next one is of the same kind.</summary>
    private bool TakeShortKind()
    {
        if (_session is not { IsHost: true, Table: { Waves: null, Story: null, War: null, Frame: var frame } } || frame is { Harbour: false, Mode: MatchMode.Bases }) return false;
        if (frame.Harbour) MatchChoice.SetHarbour(); else MatchChoice.SetBases(false);
        return true;
    }

    /// <summary>What a match against each other is about. A second press makes it a match of bases again.</summary>
    private void AddKinds()
    {
        if (_shown!.Waves != null || _shown.Story != null) return;
        bool harbour = _shown.Frame.Harbour, vents = _shown.Frame.Mode == MatchMode.Vents;
        HBoxContainer row = Menu.Row(_rows!, 8);
        Kind("KindHarbour", T("King of the harbour"), "anchor", harbour, MatchChoice.SetHarbour); // no text
        Kind("KindVents", T("Vents only"), "vent", vents, () => MatchChoice.SetBases(false)); // no text
        AddTourney(row);
        AddRaceKey(row);

        void Kind(string id, string name, string icon, bool on, Action choose)
        {
            Button key = Menu.Key(row, name, () => TakeMap(() => { if (on) MatchChoice.SetBases(true); else choose(); }), 0, _tight ? 42 : 46, size: _tight ? 18 : 20, icon: icon, option: true);
            (key.Name, key.SizeFlagsHorizontal) = (id, SizeFlags.ExpandFill);
            key.SetPressedNoSignal(on);
        }
    }

    // ---- A tournament ----

    private void AddTourney(HBoxContainer row)
    {
        int people = _shown!.Chairs.Count(c => c.Kind == ChairKind.Person);
        bool on = _shown.Running != null;
        if (people < Tourney.Least && !on) return;
        Button key = Menu.Key(row, T("Tournament"), () =>
        {
            // Short matches: who waits has to wait for them.
            if (!on && _session!.Table!.Frame is { Mode: MatchMode.Bases, Harbour: false }) TakeMap(() => MatchChoice.SetBases(false));
            _session!.SetTourney(!on);
        }, 0, _tight ? 42 : 46, size: _tight ? 18 : 20, icon: "best", option: true);
        (key.Name, key.SizeFlagsHorizontal) = ("KindTourney", SizeFlags.ExpandFill); // no text
        key.SetPressedNoSignal(on);
    }

    /// <summary>The plan of the tournament in the place of the faces.</summary>
    private bool AddPlan()
    {
        if (_shown is not { Race: null, Tourney: { } tourney }) return false;
        _rows!.AddChild(new TourneyPlan(tourney, Who) { Name = "Plan", SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 150) }); // no text
        return true;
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

    /// <summary>A coast on which nobody has been tonight. When all were played the game draws a new one.</summary>
    private void AnotherCoast()
    {
        Table table = _session!.Table!;
        int needs = table.Chairs.Count(c => c.Plays) + (table.Waves != null ? 1 : 0);
        string[] fresh = [.. MatchChoice.Open.Select(m => m.Title).Where(m => m != table.Frame.Map && MapFile.PlacesOf(m) >= needs && _session.Evening!.Games.All(g => g.Map != m))];
        TakeMap(() => { if (fresh.Length > 0) MatchChoice.SetMap(fresh[(int)(GD.Randi() % fresh.Length)]); else MatchChoice.DrawCoast(Teams); });
        BeginSoon();
    }

    private void MixTeams()
    {
        Chair[] chairs = _session!.Table!.Chairs;
        // With an odd number a computer helps the smaller team.
        if (chairs.Count(c => c.Plays) % 2 == 1 && Array.FindIndex(chairs, c => !c.Plays) is >= 0 and var free) { _session.SetChair(free, new Chair(ChairKind.Computer, 0, Level: LevelNow(chairs))); chairs = _session.TableOfHost!.Chairs; }
        int[] at = [.. Enumerable.Range(0, chairs.Length).Where(n => chairs[n].Plays)], teams = NextMatch.OtherTeams([.. at.Select(n => chairs[n].Team)]);
        _session.Arrange([.. chairs.Select((c, n) => (Array.IndexOf(at, n) is >= 0 and var seat ? teams[seat] : c.Team, -1))]);
        BeginSoon();
    }

    // The new table is only on its way, and a coast that the game draws takes its time.
    private void BeginSoon() => (_starts, _startsUntil) = (true, Time.GetTicksMsec() / 1000.0 + 90);

    /// <summary>In every picture at the table.</summary>
    private void FollowEvening()
    {
        if (_session is not { } session || _shown == null) return;
        FollowLastEvening(session);
        if (_wasHost != session.IsHost && _rows != null) { _rows = null; TakeKind(); TakeTable(); Callable.From(Build).CallDeferred(); return; } // the old host has left, and I am the next one
        if (!_starts || !session.IsHost) return;
        if (Time.GetTicksMsec() / 1000.0 > _startsUntil || _window != null) { _starts = false; return; }
        if (session.TableOfHost?.Missing is "ready") { _starts = false; return; } // somebody wants a break. It says who
        if (session.TableOfHost?.Missing == null && session.Start((ulong)Time.GetUnixTimeFromSystem())) _starts = false;
    }
}
