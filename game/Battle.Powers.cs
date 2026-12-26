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
    private int _minuteTold = -1;
    private readonly HashSet<int> _told = []; // with several enemies: the players whose last minute was told

    private void SetUpStrikes()
    {
        AddChild(Strikes = new StrikeView(_terrain, _effects));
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
        if (_demo || Watching || PowerOf(Player) is not { } own) { Say(Base == null ? "There are no bases in this match" : "You have no weapon of mass destruction"); if (!_demo && !Watching) _sounds.Voices.Announce("no_weapon"); return; }
        if (own.Left > 0 || own.Held) { _sounds.Play("deny"); _sounds.Voices.Announce(own.Held ? "power_held" : "power_wait"); Say(own.Hacked ? "A hacker has stopped the building" : own.Held ? "The countdown stands still: too little power" : $"Ready in {Look.Minutes(own.Left + Tide.TicksPerSecond - 1)}"); return; }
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
        if (Match.AimAt(power, Guess(power, AimClicks[^1])) is null) { AimClicks.RemoveAt(AimClicks.Count - 1); _sounds.Play("deny"); _sounds.Voices.Announce("bad_target"); Say("There is no sea near this place"); return; }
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
    private StrikeState? OwnSteered => Now.Strikes.FirstOrDefault(s => s.Player == Player && s.Power.Aim == Aim.Steered && Now.Tick < s.Start + s.Power.Warning + s.Power.Lasts);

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
        if (AimPlaces is not { } places) { _aim.Hide(); if (Aiming < 0) _narrator.Begins("own_risk", false); return; }
        power = Power.Of(Match.World.Types[Aiming])!;
        _sounds.Voices.AnnounceWhile("own_risk", OwnAt(power, places));
        _aim.Show(power, [.. places.Select(p => new Vector3(p.X / 1000f, Snapshot.GroundAt(Match.World.Map, p.X, p.Y), p.Y / 1000f))], Now.Tick + power.Warning, WaterLevel, 0.9f, (float)_time * 0.5f);
    }

    /// <summary>Draws the strikes and passes their flash and their shaking on.</summary>
    private void DrawStrikes(float tick, float level, float delta)
    {
        Strikes.Draw(Now, tick, level, Camera, _focus, delta);
        float most = Settings.Has(Habit.BrightFlashes) ? 0.92f : 0.22f;
        foreach (Vector3 place in Strikes.Bangs) _sounds.PlayAt("blast", place);
        if (Strikes.Turned.FirstOrDefault(t => t.Value.Fired) is { Value.Fired: true } gun) _sounds.PlayAt("rail", Now.Place[gun.Key]);
        _flash.Color = _flash.Color with { A = Strikes.Flash * most };
        _flash.Visible = Strikes.Flash > 0.004f;
        _sounds.Hush(Strikes.Hush);
        _sounds.Alarm(!_done && Now.Strikes.Any(s => s.Done == 0 && Now.Tick < s.Start + s.Power.Warning), Paused || Frozen, (float)GetProcessDeltaTime());
        TellCountdowns();
    }

    private Vector3 Shaking => Strikes.Shake <= 0 || Paused ? Vector3.Zero : new Vector3(GD.Randf() - 0.5f, (GD.Randf() - 0.5f) * 0.6f, GD.Randf() - 0.5f) * Strikes.Shake * _zoom / 160;

    /// <summary>A strike of the enemy is over, and nobody has stopped it.</summary>
    private void TellEndOfStrikes()
    {
        if (_before.Strikes.Any(s => s.Team != Side && s.Done > 0 && !Now.Strikes.Any(n => n.Number == s.Number)) && !Now.Events.Any(e => e.Kind == EventKind.CalledOff)) _sounds.Voices.Announce("strike_over");
    }

    /// <summary>Units and buildings of the player where a strike would hit.</summary>
    private bool OwnAt(Power power, (int X, int Y)[] places)
    {
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Team[i] == Side)
                foreach ((int x, int y) in places)
                    if (power.HarmAt((int)(new Vector2(Now.Place[i].X - x / 1000f, Now.Place[i].Z - y / 1000f).Length() * 1000), Now.Kind[i] == Mover.Fixed) > 0) return true;
        return false;
    }

    /// <summary>A minute before the enemy can strike everybody is told once.</summary>
    private void TellCountdowns()
    {
        PowerState? enemy;
        if (Sides.Many)
        {
            // Several enemies count at the same time, so each player is told of by himself.
            _told.RemoveWhere(player => !Now.Powers.Any(p => p.Player == player && IsNear(p)));
            enemy = Now.Powers.Where(p => p.Team != Side && IsNear(p) && !_told.Contains(p.Player)).MinBy(p => p.Left);
            if (enemy == null) return;
            _told.Add(enemy.Player);
        }
        else
        {
            enemy = Now.Powers.FirstOrDefault(p => p.Team != Side);
            if (enemy == null || !IsNear(enemy) && enemy.Left > 0) { _minuteTold = -1; return; }
            if (_minuteTold >= 0 || enemy.Left == 0) return;
        }
        _minuteTold = Now.Tick;
        _sounds.Voices.Announce("strike_soon");
        Announce($"{Sides.Enemy(enemy.Team)} can strike in one minute", Look.Danger);

        static bool IsNear(PowerState p) => p.Left > 0 && p.Left <= 60 * Tide.TicksPerSecond;
    }

    private string NameOf(int type) => Match.World.Types[type].Name;

    /// <summary>News about weapons of mass destruction. They are told to everybody.</summary>
    private void ReactToPower(Event happened, Vector3 place)
    {
        bool ours = happened.Kind == EventKind.Struck || Match.World.SideOf(happened.Unit) == Side;
        int side = happened.Kind == EventKind.Struck ? Side : Match.World.SideOf(happened.Unit);
        string who = Sides.Enemy(side), whose = Sides.Many ? Sides.Whose(side) : "The enemy's";
        place.Y = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
        switch (happened.Kind)
        {
            case EventKind.PowerBuilt:
                Alerts.Add(ours ? AlertKind.PowerBuilt : AlertKind.EnemyPower, place, type: happened.Other, side: side);
                if (!ours) { _sounds.Play("alert"); Announce($"{who} has built a {NameOf(happened.Other)}. The countdown runs", Look.Danger); }
                _sounds.Voices.Announce(ours ? "power_built" : "enemy_power");
                break;
            case EventKind.PowerReady:
                Vector3 home = Enumerable.Range(0, Now.Count).FirstOrDefault(i => Now.Alive[i] && Now.Player[i] == happened.Unit && Now.Type[i] == happened.Other, -1) is >= 0 and var at ? Now.Place[at] : HomePlace;
                Alerts.Add(ours ? AlertKind.PowerReady : AlertKind.EnemyPower, home, type: happened.Other, side: side).Text = ours ? $"{NameOf(happened.Other)} ready. Choose a target" : $"{who} can strike with {(Sides.Many ? "its" : "his")} {NameOf(happened.Other)}";
                Announce(ours ? $"{NameOf(happened.Other)} ready. Press {Keys.Name(Act.Power)} and choose a target" : $"{who} can strike at any moment", ours ? Look.Gold : Look.Danger);
                _sounds.Play(ours ? "taken" : "alert");
                _sounds.Voices.Announce(ours ? "power_ready" : "enemy_ready");
                break;
            case EventKind.Launched:
                Alerts.Add(AlertKind.Strike, place, type: happened.Other, side: side).Text = ours ? "Your strike will hit here" : $"{who} strikes here";
                Announce(ours ? "Launched. Everybody sees the target now" : "A strike is on its way. Leave the red area", Look.Danger);
                _sounds.Voices.Announce(ours ? "launched" : "strike");
                if ((Now.Strikes.LastOrDefault(s => s.Player == happened.Unit)?.Source ?? PowerSource(happened.Other, happened.Unit)) is { } source && Power.Of(Match.World.Types[happened.Other]) is { } launched) _sounds.PlayAt(_sounds.LaunchOf(launched), source);
                break;
            case EventKind.CalledOff:
                Alerts.Add(ours ? AlertKind.BuildingLost : AlertKind.PowerBuilt, place, type: happened.Other, side: side).Text = ours ? "Your strike was stopped" : $"{whose} strike was stopped";
                Announce(ours ? "Your strike was stopped before it could hit" : "The strike is stopped", ours ? Look.Danger : Look.Good);
                _sounds.Voices.Announce(ours ? "our_strike_stopped" : "strike_stopped");
                break;
            case EventKind.Struck:
                // Only the first hit of each strike.
                if (Now.Strikes.Any(s => s.Number == happened.Unit && s.Team == Side) && !_before.Strikes.Any(s => s.Number == happened.Unit && s.Done > 0)) _sounds.Voices.Announce("strike_hit");
                HearHit(Power.Of(Match.World.Types[happened.Other])!, place);
                break;
        }
    }

    private void HearHit(Power power, Vector3 place)
    {
        if (_sounds.HitOf(power) is not { } sound) return;
        // The largest have no place: they are heard everywhere.
        bool blast = power.Works == Works.Hits && power.Aim != Aim.Line && power.Spread == 0;
        if (blast || power.Works == Works.Wave) _sounds.Play(sound); else _sounds.PlayAt(sound, place, Weight.Big);
        if (blast) _sounds.Excite(-1); // the music falls silent
    }

    private Vector3? PowerSource(int type, int player)
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Type[i] == type && Now.Player[i] == player) return Now.Place[i];
        return null;
    }
}
