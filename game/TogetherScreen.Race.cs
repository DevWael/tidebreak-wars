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

    private Label? _raceClock;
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
        if (!ReferenceEquals(session.Race, _raceShown) && _stands) { _raceShown = session.Race; _late = true; }
        if (IsInstanceValid(_raceClock) && RaceHere is { Over: false } race) { _raceClock!.Text = RaceList.Left(session.RaceLeft); _raceClock.AddThemeColorOverride("font_color", RaceList.ColourOf(race, session.RaceLeft)); }
        return false;
    }

    private void TakeSharp(string battle) { _lastSharp = battle; _session?.SetRace(battle); }

    // ---- Who plays ----

    /// <summary>Everybody by his chair, and in a race the best one first. Computers do not play in it.</summary>
    private int[] ChairsShown(Chair[] chairs)
    {
        int[] all = [.. Enumerable.Range(0, chairs.Length).Where(n => chairs[n].Kind != ChairKind.Closed)];
        if (_shown!.Race == null) return all;
        List<string> order = [.. RaceHere?.Ranked.Select(r => r.Name) ?? []];
        return [.. all.Where(n => chairs[n].Kind != ChairKind.Computer).OrderBy(n => chairs[n].Kind != ChairKind.Person ? 99 : order.IndexOf(chairs[n].Name) is >= 0 and var at ? at : 50)];
    }

    /// <summary>After his words: his stars, his time, and the cup of who was the first.</summary>
    private Func<CanvasItem, Vector2, float> RacerOf(Chair chair)
    {
        Race race = RaceHere!;
        Racer? racer = race.List.FirstOrDefault(r => r.Name == chair.Name);
        bool won = race.Over && race.Winners.Any(w => w.Name == chair.Name);
        return (on, at) =>
        {
            for (int n = 0; n < 3; n++) SharpStars.Star(on, at + new Vector2(11 + n * 24, 0), 22, racer != null && n < racer.Stars);
            float x = 82;
            if (racer is { Stars: > 0 }) { string time = RaceList.Left(racer.Seconds * 1000); Look.Plain(on, at + new Vector2(x, 8), time, Kit.Text, Kit.Rest, font: Look.Title); x += Look.Wide(time, Kit.Text, Look.Title) + 16; }
            if (won) Game.Cups.Draw(on, at + new Vector2(x + 8, 0), 24, Menu.Gold);
            else if (racer is { State: not RacerState.Sits }) Look.Icon(on, racer.State == RacerState.Loads ? "wait" : "play", at + new Vector2(x + 8, 0), 20, Kit.Quiet); // no text
            else return x - 16;
            return x + 20;
        };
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
            if (number != "") Look.Plain(this, new Vector2(86, line + 12), number, Kit.Page, Kit.Rest, font: Look.Title);
            Look.Plain(this, new Vector2(12, Size.Y - 13), text, Menu.Letters(text, Kit.Small, Size.X - 22, Look.Strong, true), Kit.Rest, font: Look.Strong);
            Look.Straight(this);
        }
    }

    // ---- The battle ----

    /// <summary>In place of enemies the picture of the battle and what each star is for, and above its map the clock.</summary>
    private void AddBattle()
    {
        MissionPlan plan = SharpNow!;
        Heading(false, T("Sharp battle"), true);
        AddBand(false, new Band { Name = "Battle", Disabled = true, Picture = GD.Load<Texture2D>($"res://assets/menu/{MissionScreen.PictureOf(plan)}.webp") }); // no text
        VBoxContainer stars = Column(false);
        for (int n = 0; n < 3; n++) stars.AddChild(new AimPlate(plan, n) { CustomMinimumSize = new Vector2(0, _tight ? 72 : 78) });
        Menu.Sign(_fields, "clock", 32, Kit.Rest); // no text
        _raceClock = Menu.Words(_fields, RaceList.Left(RaceGoes ? _session!.RaceLeft : Race.Lasts), Kit.Great, Kit.Rest, Look.Title);
        _raceClock.Name = "RaceClock"; // no text
    }

    /// <returns>Whether the large key has done something for the race.</returns>
    private bool GoRace()
    {
        if (!RaceGoes) return false;
        _session!.BeInRace(RacerState.Loads);
        return true;
    }

    /// <summary>The twelve of them.</summary>
    private void OpenBattles()
    {
        VBoxContainer body = OpenPictures(T("Sharp battles"));
        var keys = new GridContainer { Columns = 4 };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) keys.AddThemeConstantOverride(gap, 8); // no text
        body.AddChild(keys);
        foreach (MissionPlan battle in MissionPlan.Sharp) AddPicture(keys, $"Sharp{battle.Number}", battle, battle == SharpNow, false, () => TakeSharp(battle.Id)); // no text
        Reach(_window!);
    }
}
