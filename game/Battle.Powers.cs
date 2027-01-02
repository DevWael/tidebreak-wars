using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Weapons of mass destruction in the hands of the player: choosing a target, and what everybody hears of a strike.
public partial class Battle
{
    /// <summary>The type of the building whose strike the player is aiming now, or -1.</summary>
    public int Aiming { get; private set; } = -1;
    /// <summary>The place under the mouse, on the ground, or nothing while the mouse is on a panel.</summary>
    public Vector3? AimPlace { get; private set; }
    /// <summary>Where it would hit, in mm: what the rules make of the clicks so far and the mouse. Nothing where it cannot work.</summary>
    public (int X, int Y)[]? AimPlaces { get; private set; }
    /// <summary>The cells that he has clicked. A line needs two, some weapons three.</summary>
    public List<int> AimClicks { get; } = [];
    public StrikeView Strikes { get; private set; } = null!;
    private TargetArea _aim = null!;
    private readonly ColorRect _flash = new() { Color = new Color(1, 0.97f, 0.90f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };

    private void SetUpStrikes()
    {
        AddChild(Strikes = new StrikeView(_terrain, _effects, _plumes));
        _ = Slag; // made now, and not in the picture in which the first slag flies
        Strikes.Digs = (place, size) => Scars.Crater(place, size);
        _ = Strikes.Marks; // made now, and not when the first one falls
        Strikes.Rehearse();
        AddChild(_aim = new TargetArea(_terrain, new Color("ffb52e")));
        var above = new CanvasLayer { Layer = 0 };
        AddChild(above);
        above.AddChild(_flash);
        _flash.SetAnchorsPreset(Control.LayoutPreset.FullRect);
    }

    /// <summary>What a player has to strike with, or nothing.</summary>
    public PowerState? PowerOf(int player) => Now.Powers.FirstOrDefault(p => p.Player == player);

    /// <summary>The key, or a click on the countdown: aim a strike, the next kind when he has several, or stop aiming.</summary>
    public void AimStrike(int type = -1)
    {
        if (OwnSteered != null) { _letGo = !_letGo; _sounds.Play("select"); return; }
        if (_demo || Watching || PowerOf(Player) is not { } own) { Say(Base == null ? T("There are no bases in this match") : T("You have no big weapon")); return; }
        if (own.Left > 0 || own.Held) { _sounds.Play("deny"); Say(own.Hacked ? T("Stopped by a hacker") : own.Held ? T("Not enough power") : T($"Ready in {Look.Minutes(own.Left + Tide.TicksPerSecond - 1)}")); return; }
        int next = type >= 0 ? type == Aiming ? -1 : type : Array.IndexOf(own.Types, Aiming) + 1 < own.Types.Length ? own.Types[Array.IndexOf(own.Types, Aiming) + 1] : -1;
        StopPlacing();
        StopAiming();
        (Tool, Pending, Aiming) = (Tool.None, null, next);
        _sounds.Play(next >= 0 ? "select" : "deny");
        if (next >= 0) _sounds.Voices.Announce("choose_target");
    }

    private void StopAiming() { Aiming = -1; AimPlace = null; AimPlaces = null; AimClicks.Clear(); }

    /// <summary>One click while aiming. With the last one it launches, and there is no way back.</summary>
    public void AimAt(Vector3 place)
    {
        if (Aiming < 0 || Power.Of(Match.World.Types[Aiming]) is not { } power) return;
        AimClicks.Add(CellAt(place));
        if (Match.AimAt(power, Guess(power, AimClicks[^1])) is null) { AimClicks.RemoveAt(AimClicks.Count - 1); _sounds.Play("deny"); Say(T("No sea here")); return; }
        if (AimClicks.Count < power.Clicks) { _sounds.Play("select"); return; }
        _orders.Add(new Command(Player, OrderKind.Strike, AimClicks[0], -1, power.Aim == Aim.Places ? [.. AimClicks] : [], CellEnd: power.Clicks > 1 ? AimClicks[1] : -1, Type: Aiming));
        Count();
        StopAiming();
    }

    /// <summary>A line can also be drawn: press at one end, let go at the other.</summary>
    private void AimDrawn(Vector3 place)
    {
        if (Aiming >= 0 && AimClicks.Count == 1 && Power.Of(Match.World.Types[Aiming]) is { Aim: Aim.Line or Aim.Way } && (GroundOf(AimClicks[0]) - place).Length() > 25) AimAt(place);
    }

    /// <summary>A right-click takes the last click back, and ends the aiming when there is none.</summary>
    private void AimBack()
    {
        if (AimClicks.Count == 0) StopAiming(); else AimClicks.RemoveAt(AimClicks.Count - 1);
    }

    /// <summary>The clicks so far, and for the rest what the mouse says. A line that has no end yet lies towards the enemy's base.</summary>
    private int[] Guess(Power power, int mouse)
    {
        var cells = new List<int>(AimClicks);
        if (power.Aim is Aim.Line or Aim.Way && cells.Count == 0) { cells.Add(mouse); mouse = EnemyHome; }
        while (cells.Count < power.Clicks) cells.Add(mouse);
        return [.. cells];
    }

    private bool _letGo;    // he has taken his hand off the beam
    private int _steered;

    /// <summary>A beam or shells of the player are at work, or on their way, and follow his mouse.</summary>
    public bool Steering => OwnSteered != null && !_letGo;
    private StrikeState? OwnSteered => Watching ? null : Now.Strikes.FirstOrDefault(s => s.Player == Player && s.Power.Aim == Aim.Steered && Now.Tick < s.Start + s.Power.Warning + s.Power.Lasts);

    /// <summary>A few times in a second the place under the mouse goes to the rules as an order.</summary>
    private void Steer()
    {
        if (OwnSteered == null) { _letGo = false; return; }
        if (_letGo || _demo || Paused || PointerOnScreen || Pointer is not { } place || CellAt(place) is var cell && (cell == _steered || Now.Tick % 3 != 0)) return;
        _orders.Add(new Command(Player, OrderKind.Steer, _steered = CellAt(place), -1, []));
    }

    /// <summary>The target area under the mouse, before the order.</summary>
    private void FindTarget()
    {
        Steer();
        if (Aiming >= 0 && PowerOf(Player) is not { Left: 0, Held: false }) StopAiming();
        AimPlace = Aiming < 0 || PointerOnScreen ? null : Pointer;
        AimPlaces = AimPlace is { } at && Power.Of(Match.World.Types[Aiming]) is { } power ? Match.AimAt(power, Guess(power, CellAt(at))) : null;
        if (AimPlaces is not { } places) { _aim.Hide(); return; }
        power = Power.Of(Match.World.Types[Aiming])!;
        _aim.Show(power, [.. places.Select(p => new Vector3(p.X / 1000f, Snapshot.GroundAt(Match.World.Map, p.X, p.Y), p.Y / 1000f))], Now.Tick + power.Warning, WaterLevel, 0.9f, (float)_time * 0.5f);
    }

    private int _toldStopped = -1; // the last strike of which was told that it was shot down

    /// <summary>What to say when nothing of a strike arrives. Who sent it by the small map does not see it burst, and has waited minutes for it.</summary>
    internal static string? StoppedText(StrikeState strike, int tick) =>
        strike.Landed.Length > 0 || strike.Coming.Length > 0 ? null
        : strike.Power.Health > 0 ? strike.Health <= 0 ? T("The bomber was shot down") : null
        : strike.Stopped.Length > 0 && tick >= strike.Start + strike.Power.Warning + strike.Power.Lasts - 8 ? T("The missile was shot down") : null;

    /// <summary>Draws the strikes and passes their flash and their shaking on.</summary>
    private void DrawStrikes(float tick, float level, float delta)
    {
        Strikes.Draw(Now, tick, level, Camera, _focus, delta);
        DrawShock(delta);
        foreach (StrikeState strike in Now.Strikes)
            if (strike.Number > _toldStopped && StoppedText(strike, Now.Tick) is { } text) { _toldStopped = strike.Number; if (!Watching) Say(text); }
        float most = Settings.Has(Habit.BrightFlashes) ? 0.92f : 0.22f;
        foreach (Vector3 place in Strikes.Bangs) _sounds.PlayAt("blast", place);
        if (Strikes.Turned.FirstOrDefault(t => t.Value.Fired) is { Value.Fired: true } gun) _sounds.PlayAt("rail", Now.Place[gun.Key]);
        _flash.Color = _flash.Color with { A = Strikes.Flash * most };
        _flash.Visible = Strikes.Flash > 0.004f;
        _sounds.Hush(Strikes.Hush, Strikes.Held);
        _sounds.Alarm(!_done && Now.Strikes.Any(s => s.Done == 0 && Now.Tick < s.Start + s.Power.Warning), Paused || Frozen, (float)GetProcessDeltaTime());
    }

    /// <summary>A strike, the steps and the fall of a giant, and ordinary explosions. The strongest one is felt: added up, a giant in a battle would shake the view all the time.</summary>
    private Vector3 Shaking => Sway(new Vector3(Math.Max(Strikes.Shake, _wild?.Shake ?? 0), _shock, _jolt).Length());

    private string NameOf(int type) => Match.World.Types[type].Name;

    /// <summary>News about weapons of mass destruction. They are told to everybody.</summary>
    private void ReactToPower(Event happened, Vector3 place)
    {
        bool ours = happened.Kind == EventKind.Struck || Match.World.SideOf(happened.Unit) == Side;
        int side = happened.Kind == EventKind.Struck ? Side : Match.World.SideOf(happened.Unit);
        string who = Sides.Enemy(side);
        place.Y = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
        switch (happened.Kind)
        {
            case EventKind.PowerBuilt:
                Alerts.Add(ours ? AlertKind.PowerBuilt : AlertKind.EnemyPower, place, type: happened.Other, side: side);
                if (!ours) { Announce(T($"{who} built a {NameOf(happened.Other)}"), Look.Danger); Hear("enemy_power", "alert"); }
                break;
            case EventKind.PowerReady:
                Vector3 home = Enumerable.Range(0, Now.Count).FirstOrDefault(i => Now.Alive[i] && Now.Player[i] == happened.Unit && Now.Type[i] == happened.Other, -1) is >= 0 and var at ? Now.Place[at] : HomePlace;
                Alerts.Add(ours ? AlertKind.PowerReady : AlertKind.EnemyPower, home, type: happened.Other, side: side).Text = ours ? T($"{NameOf(happened.Other)} ready. Choose a target") : Sides.Many ? T($"{who} can strike with its {NameOf(happened.Other)}") : T($"{who} can strike with his {NameOf(happened.Other)}");
                Announce(ours ? T($"{NameOf(happened.Other)} ready: press {Keys.Name(Act.Power)}") : T("Enemy weapon ready"), ours ? Look.Gold : Look.Danger);
                Hear(ours ? "power_ready" : "enemy_ready", ours ? "taken" : "alert");
                break;
            case EventKind.Launched:
                Alerts.Add(AlertKind.Strike, place, type: happened.Other, side: side).Text = ours ? T("Your strike will hit here") : T($"{who} strikes here");
                if (!ours && Replay == null) Announce(T("Strike! Leave the red area"), Look.Danger); // a big weapon is the one thing that is written and said
                _sounds.Voices.Announce(ours ? "launched" : "strike");
                if ((Now.Strikes.LastOrDefault(s => s.Player == happened.Unit)?.Source ?? PowerSource(happened.Other, happened.Unit)) is { } source && Power.Of(Match.World.Types[happened.Other]) is { } launched) _sounds.PlayAt(_sounds.LaunchOf(launched), source);
                break;
            case EventKind.CalledOff:
                Alerts.Add(ours ? AlertKind.BuildingLost : AlertKind.PowerBuilt, place, type: happened.Other, side: side).Text = ours ? T("Your strike was stopped") : Sides.Many ? T($"{Sides.Whose(side)} strike was stopped") : T("The enemy's strike was stopped");
                Announce(ours ? T("Your strike was stopped") : T("Enemy strike stopped"), ours ? Look.Danger : Look.Good);
                _sounds.Voices.Announce(ours ? "our_strike_stopped" : "strike_stopped");
                break;
            case EventKind.Struck:
                HearHit(Power.Of(Match.World.Types[happened.Other])!, place);
                MarkStrike(Power.Of(Match.World.Types[happened.Other])!, place);
                break;
        }
    }

    private void HearHit(Power power, Vector3 place)
    {
        if (_sounds.HitOf(power) is not { } sound) return;
        // The largest have no place: they are heard everywhere.
        bool blast = power.Works == Works.Hits && power.Aim != Aim.Line && power.Spread == 0;
        if (blast || power.Works == Works.Wave) _sounds.Play(sound); else _sounds.PlayAt(sound, place, Weight.Big);
        if (power.Works == Works.Shells) _sounds.PlayAt("giant_down", place, Weight.Big); // a deep body under the crack
        if (blast) _sounds.Excite(-1); // the music falls silent
    }

    private Vector3? PowerSource(int type, int player)
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Type[i] == type && Now.Player[i] == player) return Now.Place[i];
        return null;
    }
}
