using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A sharp battle for all at the table: the host chooses one of the twelve, everybody sees its picture and its aim. While it runs, whoever
// is back from it sees here how the others do, and can go in again. docs/evening.md
public sealed partial class TogetherScreen
{
    /// <summary>I go into the race: the session goes on with whoever builds the battle, and comes back.</summary>
    public event Action<Session>? Races;

    private VBoxContainer? _sharp;
    private Label? _raceClock;
    private string _sharpTold = "";
    private Race? _raceShown;
    private static string? _lastSharp;                      // what the host chose last, as long as the game runs

    private MissionPlan? SharpNow => MissionPlan.Find(_shown?.Race);
    /// <summary>The race of the battle that lies on the table: it runs, or it was the last one.</summary>
    private Race? RaceHere => _session?.Race is { } race && race.Battle == _shown?.Race ? race : null;
    private bool RaceGoes => RaceHere is { Over: false };

    /// <summary>In every picture at the table.</summary>
    /// <returns>Whether I am gone from it.</returns>
    private bool FollowRace(Session session)
    {
        if (session.Races)
        {
            _handed = true;
            Races?.Invoke(session);
            return true;
        }
        if (!ReferenceEquals(session.Race, _raceShown) && _rows != null) { _raceShown = session.Race; if (_window != null || _list != null) _late = true; else Callable.From(ShowTable).CallDeferred(); }
        if (_raceClock != null && RaceHere is { Over: false } race) { _raceClock.Text = RaceList.Left(session.RaceLeft); _raceClock.AddThemeColorOverride("font_color", RaceList.ColourOf(race, session.RaceLeft)); }
        return false;
    }

    // ---- The keys of the host ----

    /// <summary>The key for it beside the other kinds of a match. A second press makes it a match of bases again.</summary>
    private void AddRaceKey(HBoxContainer row)
    {
        bool on = _shown!.Race != null;
        Button key = Menu.Key(row, T("Sharp battle"), () => { TakeMap(() => MatchChoice.SetBases(true)); if (!on) TakeSharp(_lastSharp ?? Campaign.NextSharp.Id); }, 0, _tight ? 42 : 46, size: _tight ? 18 : 20, icon: "star", option: true);
        (key.Name, key.SizeFlagsHorizontal) = ("KindSharp", SizeFlags.ExpandFill); // no text
        key.SetPressedNoSignal(on);
    }

    private void TakeSharp(string battle) { _lastSharp = battle; _session?.SetRace(battle); }

    // The other keys do not know of it: none of them is chosen now, and each of them ends it.
    private void MarkKinds()
    {
        foreach (Button key in _rows!.FindChildren("*", "Button", true, false).OfType<Button>()) // no text
        {
            string name = key.Name;
            bool usual = name.StartsWith("Usual"); // no text
            if (!usual && !name.StartsWith("Kind")) continue; // no text
            if (name != "KindSharp") key.SetPressedNoSignal(false); // no text
            if (name is "UsualApart" or "UsualSide" or "UsualHalves") key.Pressed += () => TakeMap(() => { }); // no text
            key.Disabled |= RaceGoes;
        }
        if (_rows.FindChild("AddComputer", true, false) is Button computer) computer.Visible = false; // no text; it would only look on
    }

    // ---- Who plays ----

    /// <summary>Everybody by his chair, and in a race the best one first. Computers do not play in it.</summary>
    private int[] ChairsShown(Chair[] chairs)
    {
        int[] all = [.. Enumerable.Range(0, chairs.Length).Where(n => chairs[n].Kind != ChairKind.Closed)];
        if (_shown!.Race == null) return all;
        List<string> order = [.. RaceHere?.Ranked.Select(r => r.Name) ?? []];
        return [.. all.Where(n => chairs[n].Kind != ChairKind.Computer).OrderBy(n => chairs[n].Kind != ChairKind.Person ? 99 : order.IndexOf(chairs[n].Name) is >= 0 and var at ? at : 50)];
    }

    /// <summary>In place of colour, start place and team: his stars, his time, and the cup of who was the first.</summary>
    private void AddRacer(HBoxContainer row, int at, Chair chair, float high)
    {
        // Before the first race there is nothing to tell.
        if (chair.Kind == ChairKind.Person && RaceHere != null) row.AddChild(new RacerMark(RaceHere.List.FirstOrDefault(r => r.Name == chair.Name), RaceHere is { Over: true } over && over.Winners.Any(w => w.Name == chair.Name)) { CustomMinimumSize = new Vector2(_tight ? 230 : 250, high) });
        if (!IsHost) return;
        if (at == 0) { row.AddChild(new Control { CustomMinimumSize = new Vector2(42, high) }); return; }
        Menu.Key(row, "", () => { if (chair.Kind == ChairKind.Person) AskToSendAway(at, chair.Name); else _session!.SetChair(at, new Chair(ChairKind.Closed, chair.Team)); }, 42, high, icon: "lost").Name = $"Close{at}"; // no text
    }

    private sealed partial class RacerMark(Racer? racer, bool won) : Control
    {
        public override void _Draw()
        {
            Look.Turn(this);
            float y = Size.Y / 2;
            for (int n = 0; n < 3; n++) SharpStars.Star(this, new Vector2(20 + n * 31, y), 27, racer != null && n < racer.Stars);
            if (racer is { Stars: > 0 }) Look.Plain(this, new Vector2(116, y + 10), RaceList.Left(racer.Seconds * 1000), 28, Menu.Ink, font: Look.Title);
            if (won) Cups.Draw(this, new Vector2(Size.X - 30, y), 34, Menu.Gold);
            else if (racer is { State: not RacerState.Sits }) Look.Icon(this, racer.State == RacerState.Loads ? "wait" : "play", new Vector2(Size.X - 30, y), 22, Menu.Gold); // no text
            Look.Straight(this);
        }
    }

    /// <summary>What a star is for, in half the width that the page of the sharp battles has: the signs above, the words below.</summary>
    private sealed partial class AimPlate(MissionPlan battle, int star) : Control
    {
        public override void _Draw()
        {
            var box = new Rect2(Vector2.Zero, Size);
            DrawRect(box, new Color(0.03f, 0.09f, 0.125f, 0.9f));
            DrawRect(box.Grow(-1), new Color("3c5563"), false, 2); // no text
            Look.Turn(this);
            MissionAim aim = battle.Aim!;
            (string sign, string text) = star == 0 ? (aim.Sign, T(aim.Text)) : (battle.Stars![star - 1].Sign, T(battle.Stars[star - 1].Text));
            string number = star > 0 ? "" : aim.Time ? Look.Minutes(aim.Number * Tide.TicksPerSecond) : aim.Number > 0 ? AsIs($"{aim.Number}") : "";
            float line = Size.Y * 0.35f;
            SharpStars.Star(this, new Vector2(25, line), 30, (Campaign.StarsOf(battle) >> star & 1) != 0);
            Look.Icon(this, sign, new Vector2(62, line), 30, Menu.Ink);
            if (number != "") Look.Plain(this, new Vector2(86, line + 12), number, 34, Menu.Gold, font: Look.Title);
            Look.Plain(this, new Vector2(12, Size.Y - 13), text, Menu.Letters(text, 20, Size.X - 22, Look.Strong, true), Menu.Ink, font: Look.Strong);
            Look.Straight(this);
        }
    }

    // ---- The battle ----

    private void BuildRace(VBoxContainer right)
    {
        _sharp = Menu.Column(right, _tight ? 7 : 10);
        (_sharp.Name, _sharp.SizeFlagsVertical, _sharp.Visible, _sharpTold, _raceClock) = ("Sharp", SizeFlags.ExpandFill, false, "", null); // no text
    }

    /// <summary>The right half shows the battle in place of the coast. After everything else of the table.</summary>
    private void ShowRace()
    {
        if (_session!.Evening is { IsEmpty: false } evening && evening.Games[^1].Game == Together.Game.Sharp) Evenings.Keep(evening);
        MissionPlan? plan = SharpNow;
        _sharp!.Visible = plan != null;
        if (plan == null) return;
        foreach (Control part in _coast) part.Visible = false;
        if (FindChild("Rules", true, false) is Button rules) rules.Visible = false; // no text
        foreach (Button next in _next) next.Visible = false;
        if (IsHost) MarkKinds();
        Ahead.Want(plan.Map, plan.Sea);
        string told = $"{plan.Id} {RaceGoes}"; // no text
        if (_sharpTold != told) { _sharpTold = told; FillSharp(plan); }

        _go!.Text = RaceGoes ? T("JOIN") : IsHost ? T("START") : Mine.Ready ? T("NOT READY") : T("READY", "person");
        _go.Disabled = RaceGoes ? _session.RaceLeft <= 0 : IsHost && _shown!.Missing != null;
        Menu.Dress(_go, RaceGoes || IsHost || !Mine.Ready ? Menu.Kind.Main : Menu.Kind.Plain, 36);
        if (RaceGoes) _why!.Text = "";
        else if (_shown!.Missing == "enemy") _why!.Text = T("Nobody else is here"); // no text
    }

    /// <returns>Whether the large key has done something for the race.</returns>
    private bool GoRace()
    {
        if (!RaceGoes) return false;
        _session!.BeInRace(RacerState.Loads);
        return true;
    }

    private void FillSharp(MissionPlan plan)
    {
        foreach (Node old in _sharp!.GetChildren()) { _sharp.RemoveChild(old); old.QueueFree(); }
        HBoxContainer head = Menu.Row(_sharp, 12);
        Label title = Menu.Heading(head, plan.Title, _tight ? 36 : 42);
        (title.SizeFlagsHorizontal, title.ClipText) = (SizeFlags.ExpandFill, true);
        Menu.Sign(head, "clock", _tight ? 28 : 32, Menu.Gold); // no text
        _raceClock = Menu.Words(head, RaceList.Left(RaceGoes ? _session!.RaceLeft : Race.Lasts), _tight ? 36 : 42, Menu.Gold, Look.Title);
        _raceClock.Name = "RaceClock"; // no text

        // The place lies in a corner of the picture, as on the page of the sharp battles.
        TextureRect picture = Menu.Picture(_sharp, GD.Load<Texture2D>($"res://assets/menu/{MissionScreen.PictureOf(plan)}.webp"), 0, 0, true);
        (picture.SizeFlagsHorizontal, picture.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill);
        var map = new MissionMap(plan) { CustomMinimumSize = new Vector2(230, 190) };
        picture.AddChild(map);
        map.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 10);

        HBoxContainer stars = Menu.Row(_sharp, 8);
        for (int n = 0; n < 3; n++) stars.AddChild(new AimPlate(plan, n) { CustomMinimumSize = new Vector2(0, _tight ? 72 : 78), SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (!IsHost || RaceGoes) return;
        var keys = new GridContainer { Columns = 6 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) keys.AddThemeConstantOverride(gap, 6); // no text
        _sharp.AddChild(keys);
        foreach (MissionPlan battle in MissionPlan.Sharp)
        {
            var key = new TaleKey(battle, battle == plan) { Name = $"Sharp{battle.Number}", CustomMinimumSize = new Vector2(0, _tight ? 70 : 92), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
            key.Pressed += () => { Main.Click(); TakeSharp(battle.Id); };
            keys.AddChild(key);
        }
    }
}
