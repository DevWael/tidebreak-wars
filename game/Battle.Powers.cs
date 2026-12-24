using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Weapons of mass destruction in the hands of the player: choosing a target, and what everybody hears of a strike.
public partial class Battle
{
    /// <summary>The type of the building whose strike the player is aiming now, or -1.</summary>
    public int Aiming { get; private set; } = -1;
    /// <summary>Where it would hit, on the ground, or nothing while the mouse is on a panel.</summary>
    public Vector3? AimPlace { get; private set; }
    public StrikeView Strikes { get; private set; } = null!;
    private Spot _aim = null!;
    private readonly ColorRect _flash = new() { Color = new Color(1, 0.97f, 0.90f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
    private int _minuteTold = -1;

    private void SetUpStrikes()
    {
        AddChild(Strikes = new StrikeView(_terrain, _effects));
        AddChild(_aim = new Spot(_terrain, Spot.Kind.Target, new Color("ffb52e")));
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
        if (_demo || PowerOf(Player) is not { } own) { Say(Base == null ? "There are no bases in this match" : "You have no weapon of mass destruction"); return; }
        if (own.Left > 0 || own.Held) { _sounds.Play("deny"); Say(own.Held ? "The countdown stands still: too little power" : $"Ready in {Look.Minutes(own.Left + Tide.TicksPerSecond - 1)}"); return; }
        int next = type >= 0 ? type == Aiming ? -1 : type : Array.IndexOf(own.Types, Aiming) + 1 < own.Types.Length ? own.Types[Array.IndexOf(own.Types, Aiming) + 1] : -1;
        StopPlacing();
        (Tool, Pending, Aiming) = (Tool.None, null, next);
        _sounds.Play(next >= 0 ? "select" : "deny");
    }

    private void StopAiming() { Aiming = -1; AimPlace = null; }

    /// <summary>Launches at a place. There is no way back.</summary>
    public void StrikeAt(Vector3 place)
    {
        if (Aiming < 0) return;
        _orders.Add(new Command(Player, OrderKind.Strike, CellAt(place), -1, [], Type: Aiming));
        Count();
        StopAiming();
    }

    /// <summary>The target area under the mouse, before the order.</summary>
    private void FindTarget()
    {
        if (Aiming >= 0 && PowerOf(Player) is not { Left: 0, Held: false }) StopAiming();
        AimPlace = Aiming < 0 || PointerOnScreen ? null : Pointer;
        if (AimPlace is not { } at || Power.Of(Match.World.Types[Aiming]) is not { } power) { _aim.Hide(); return; }
        _aim.Show(at, power.Inner / 1000f, power.Outer / 1000f, WaterLevel, 0.9f, (float)_time * 0.5f);
    }

    /// <summary>Draws the strikes and passes their flash and their shaking on.</summary>
    private void DrawStrikes(float tick, float level, float delta)
    {
        Strikes.Draw(Now, tick, level, Camera, _focus, delta);
        float most = Settings.Has(Habit.BrightFlashes) ? 0.92f : 0.22f;
        _flash.Color = _flash.Color with { A = Strikes.Flash * most };
        _flash.Visible = Strikes.Flash > 0.004f;
        _sounds.Hush(Strikes.Hush);
        TellCountdowns();
    }

    private Vector3 Shaking => Strikes.Shake <= 0 || Paused ? Vector3.Zero : new Vector3(GD.Randf() - 0.5f, (GD.Randf() - 0.5f) * 0.6f, GD.Randf() - 0.5f) * Strikes.Shake * _zoom / 160;

    /// <summary>A minute before the enemy can strike everybody is told once.</summary>
    private void TellCountdowns()
    {
        PowerState? enemy = Now.Powers.FirstOrDefault(p => p.Team != Player);
        if (enemy == null || enemy.Left > 60 * Tide.TicksPerSecond) { _minuteTold = -1; return; }
        if (_minuteTold >= 0 || enemy.Left == 0) return;
        _minuteTold = Now.Tick;
        _sounds.Voices.Announce("strike_soon");
        Announce("The enemy can strike in one minute", Look.Danger);
    }

    private string NameOf(int type) => Match.World.Types[type].Name;

    /// <summary>News about weapons of mass destruction. They are told to everybody.</summary>
    private void ReactToPower(Event happened, Vector3 place)
    {
        bool ours = happened.Kind == EventKind.Struck || Match.World.SideOf(happened.Unit) == Player;
        place.Y = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
        switch (happened.Kind)
        {
            case EventKind.PowerBuilt:
                Alerts.Add(ours ? AlertKind.PowerBuilt : AlertKind.EnemyPower, place, type: happened.Other);
                if (!ours) { _sounds.Play("alert"); Announce($"The enemy has built a {NameOf(happened.Other)}. The countdown runs", Look.Danger); }
                _sounds.Voices.Announce(ours ? "power_built" : "enemy_power");
                break;
            case EventKind.PowerReady:
                Vector3 home = Enumerable.Range(0, Now.Count).FirstOrDefault(i => Now.Alive[i] && Now.Player[i] == happened.Unit && Now.Type[i] == happened.Other, -1) is >= 0 and var at ? Now.Place[at] : HomePlace;
                Alerts.Add(ours ? AlertKind.PowerReady : AlertKind.EnemyPower, home, type: happened.Other).Text = ours ? $"{NameOf(happened.Other)} ready. Choose a target" : $"The enemy can strike with his {NameOf(happened.Other)}";
                Announce(ours ? $"{NameOf(happened.Other)} ready. Press {Keys.Name(Act.Power)} and choose a target" : "The enemy can strike at any moment", ours ? Look.Gold : Look.Danger);
                _sounds.Play(ours ? "taken" : "alert");
                _sounds.Voices.Announce(ours ? "power_ready" : "enemy_ready");
                break;
            case EventKind.Launched:
                Alerts.Add(AlertKind.Strike, place, type: happened.Other).Text = ours ? "Your strike will hit here" : "The enemy strikes here";
                Announce(ours ? "Launched. Everybody sees the target now" : "A strike is on its way. Leave the red area", Look.Danger);
                _sounds.Play("alarm");
                _sounds.Voices.Announce(ours ? "launched" : "strike");
                if (PowerSource(happened.Other, happened.Unit) is { } silo) _sounds.PlayAt("launch", silo);
                break;
            case EventKind.CalledOff:
                Alerts.Add(ours ? AlertKind.BuildingLost : AlertKind.PowerBuilt, place, type: happened.Other).Text = ours ? "Your missile was destroyed in its silo" : "The enemy's missile was destroyed in its silo";
                Announce(ours ? "Your missile was destroyed before it had left" : "The strike is stopped. The missile never left its silo", ours ? Look.Danger : Look.Good);
                _sounds.StopAlarm();
                break;
            case EventKind.Struck:
                _sounds.StopAlarm();
                _sounds.Play("nuke");
                _sounds.Excite(-1); // the music falls silent
                break;
        }
    }

    private Vector3? PowerSource(int type, int player)
    {
        for (int i = 0; i < Now.Count; i++) if (Now.Alive[i] && Now.Type[i] == type && Now.Player[i] == player) return Now.Place[i];
        return null;
    }
}
