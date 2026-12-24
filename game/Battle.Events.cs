using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What happened in the last tick: sounds, effects, messages and warnings.
public partial class Battle
{
    private TidePhase _phase;
    private bool _warned;
    /// <summary>Small texts that rise from a place, such as money from a wreck.</summary>
    public List<(Vector3 Place, string Text, double Born)> Floats { get; } = [];
    public double MatchClock => _clock;
    /// <summary>The first building of the player, or where a base would be.</summary>
    public Vector3 HomePlace => Enumerable.Range(0, Now.Count).FirstOrDefault(i => Now.Alive[i] && Now.Player[i] == Player && Now.Kind[i] == Mover.Fixed, -1) is >= 0 and var home ? Now.Place[home] : StartView;
    /// <summary>The news for the list, the minimap and the Space key.</summary>
    public Alerts Alerts { get; }
    private readonly double[] _hitAt = [.. Enumerable.Repeat(-100.0, Snapshot.Capacity)];
    /// <summary>Seconds since a unit was hit.</summary>
    public double SinceHit(int unit) => _clock - _hitAt[unit];
    private int NearlyWon => Match.PointsToWin * 85 / 100;
    /// <summary>Where the last thing happened.</summary>
    public Vector3 LastAlert => Alerts.Newest.FirstOrDefault()?.Place ?? StartView;

    private void WatchTide()
    {
        TidePhase phase = Tide.Phase(Now.Tick);
        int left = Tide.TicksToNextPhase(Now.Tick);
        if (!_warned && left <= 10 * Tide.TicksPerSecond && (phase is TidePhase.Ebb or TidePhase.Flood))
        {
            _warned = true;
            _sounds.Play("siren");
            _sounds.Voices.Announce(phase == TidePhase.Ebb ? "flood_soon" : "ebb_soon");
            Announce(phase == TidePhase.Ebb ? "The sea returns in 10 seconds. Get your tanks to high ground" : "The sea leaves in 10 seconds. Get your ships to deep water", new Color("ff9a4d"));
        }
        if (phase == _phase) return;
        _phase = phase;
        _warned = false;
        if (phase == TidePhase.Rising) _sounds.Play("surge");
        if (phase is TidePhase.Flood or TidePhase.Ebb) _sounds.Voices.Announce(phase == TidePhase.Flood ? "flood" : "ebb");
        if (phase == TidePhase.Flood) Announce("Flood. Your ships can reach every vent", new Color("7fc8ff"));
        if (phase == TidePhase.Ebb) Announce("Ebb. The flats are dry, send the tanks", new Color("f0d28a"));
    }

    /// <summary>A vent that comes out of the chart is worth a word.</summary>
    private void Discover()
    {
        if (Now.Winner >= 0) return; // now everything is open
        for (int v = 0; v < Now.Found.Length; v++)
        {
            if (!Now.Found[v] || _before.Found[v]) continue;
            _sounds.Play("arrive");
            Alerts.Add(AlertKind.VentFound, VentPlace(v), vent: v);
        }
    }

    /// <summary>The gun of a unit or a turret kicks back. Returns its muzzle.</summary>
    private Vector3 FireOf(int unit, Vector3 to)
    {
        UnitType type = Match.World.Types[Now.Type[unit]];
        return type.IsBuilding ? _buildings.Fire(unit, type, to, Now.Tick % 2 == 0) : _units.Fire(unit, type, Now.Place[unit], Now.Heading[unit], to, Now.Tick % 2 == 0);
    }

    private void React(Event happened)
    {
        var place = new Vector3(happened.X / 1000f, 0, happened.Y / 1000f);
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss:
                Mover kind = Now.Kind[happened.Unit];
                int other = happened.Other;
                Vector3 to = (Now.Alive[other] || !_before.Alive[other] ? Now : _before).Place[other] + Vector3.Up * 1.8f; // it may have fallen to this shot
                if (happened.Kind == EventKind.Miss) to += new Vector3((happened.Unit * 7 + Now.Tick) % 7 - 3, -1.5f, (happened.Other * 5 + Now.Tick) % 7 - 3);
                Color colour = Now.Team[happened.Unit] == 0 ? new Color("8fd8ff") : new Color("ffb27a");
                Vector3 from = FireOf(happened.Unit, to);
                _effects.Shot(kind, from, to, colour);
                _effects.Hit(to, happened.Kind == EventKind.Shot, Snapshot.GroundAt(Match.World.Map, (int)(to.X * 1000), (int)(to.Z * 1000)) < WaterLevel - 0.3f);
                _sounds.PlayAt(kind switch { Mover.Tank => "lance", Mover.Hover => "bolt", _ => "naval" }, from);
                _sounds.PlayAt(happened.Kind == EventKind.Shot ? "hit" : "splash", to, 70);
                if ((from - _focus).Length() < 170) _sounds.Excite(0.02f);
                if (Now.Team[happened.Other] != Player) break;
                _hitAt[happened.Other] = _clock;
                Vector3 hurt = Now.Place[happened.Other];
                // Warn only about fights the player cannot see, but keep up with one that is known.
                bool building = Now.Kind[happened.Other] == Mover.Fixed;
                AlertKind news = building ? AlertKind.BaseAttacked : AlertKind.Attacked;
                bool known = Alerts.Has(news, hurt);
                if (!known && OnScreen(happened.Other)) break;
                Alerts.Add(news, hurt, happened.Other, Now.Type[happened.Other]);
                if (known) break;
                _sounds.Play("alert");
                _sounds.Voices.Announce("attacked");
                break;
            case EventKind.GroundShot:
                float bottom = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
                Vector3 ground = place + Vector3.Up * Math.Max(WaterLevel, bottom), muzzle = FireOf(happened.Unit, ground);
                _effects.Shot(Now.Kind[happened.Unit], muzzle, ground, new Color("8fd8ff"));
                if (Now.Knows(ground)) _effects.Hit(ground, bottom >= WaterLevel, bottom < WaterLevel); // the chart does not tell sand from water
                _sounds.PlayAt(Now.Kind[happened.Unit] switch { Mover.Tank => "lance", Mover.Hover => "bolt", _ => "naval" }, muzzle);
                _sounds.PlayAt("splash", ground, 70);
                break;
            case EventKind.Destroyed or EventKind.Drowned:
                Vector3 spot = _before.Place[happened.Unit];
                bool water = happened.Kind == EventKind.Drowned;
                if (water) _effects.Splash(new Vector3(spot.X, WaterLevel, spot.Z), 3);
                else _effects.Explode(spot, Now.Kind[happened.Unit] switch { Mover.Tank => 1, Mover.Hover => 0.8f, _ => 1.7f });
                if (Now.Kind[happened.Unit] == Mover.Fixed)
                {
                    // A building goes up in several places and leaves a black patch as wide as itself.
                    UnitType fallen = Match.World.Types[Now.Type[happened.Unit]];
                    for (int n = 0; n < 2 + fallen.Wide / 3; n++) _effects.Explode(spot + new Vector3((GD.Randf() - 0.5f) * fallen.Wide * 1.6f, 1 + 3 * GD.Randf(), (GD.Randf() - 0.5f) * fallen.Deep * 1.6f), 1.2f);
                    _ruins.Add((fallen, spot, _clock));
                }
                if (water || spot.Y < WaterLevel - 0.3f) _terrain.Trails.Stain(spot, Now.Kind[happened.Unit] == Mover.Ship ? 13 : 7, true, 255);
                else _terrain.Trails.Stain(spot, 5.5f, false, 255);
                if (Now.Kind[happened.Unit] != Mover.Fixed) _wrecks.Add((happened.Unit, Match.World.Types[Now.Type[happened.Unit]], Now.Team[happened.Unit], Now.Player[happened.Unit], spot, _before.Heading[happened.Unit], _clock, water));
                _sounds.PlayAt(water ? "drown" : Now.Kind[happened.Unit] == Mover.Ship ? "sink" : "explode", spot, 60);
                _sounds.Excite(0.12f);
                if (Now.Team[happened.Unit] == Player) _sounds.Voices.Announce(water ? "tank_drowned" : "unit_lost");
                if (Now.Team[happened.Unit] == Player) Alerts.Add(water ? AlertKind.Drowned : Now.Kind[happened.Unit] == Mover.Fixed ? AlertKind.BuildingLost : AlertKind.Lost, spot, type: Now.Type[happened.Unit]);
                break;
            case EventKind.Ready when happened.Unit == Player:
                Alerts.Add(AlertKind.Ready, HomePlace, type: happened.Other);
                _sounds.Play("arrive");
                break;
            case EventKind.Refused when happened.Unit == Player:
                Say("Something came in the way. Find another place");
                _sounds.Play("deny");
                if (Placing < 0) StartPlacing(happened.Other);
                break;
            case EventKind.NoMoney when happened.Unit == Player: Alerts.Add(AlertKind.NoMoney, HomePlace); _sounds.Play("deny"); break;
            case EventKind.LowPower when happened.Unit == Player: Alerts.Add(AlertKind.NoPower, HomePlace); _sounds.Play("alert"); break;
            case EventKind.PowerBack when happened.Unit == Player: Alerts.Add(AlertKind.Power, HomePlace); _sounds.Play("taken"); break;
            case EventKind.Offline or EventKind.Online when Now.Player[happened.Unit] == Player:
                Alerts.Add(happened.Kind == EventKind.Offline ? AlertKind.Stopped : AlertKind.Runs, Now.Place[happened.Unit], happened.Unit, Now.Type[happened.Unit]);
                break;
            case EventKind.Salvaged when happened.Unit == Player: Floats.Add((place, $"+{happened.Other}", _clock)); break;
            case EventKind.PowerBuilt or EventKind.PowerReady or EventKind.Launched or EventKind.CalledOff or EventKind.Struck: ReactToPower(happened, place); break;
            case EventKind.VentTaken:
                bool ours = happened.Other == Player;
                if (Now.Found[happened.Unit]) Alerts.Add(ours ? AlertKind.VentTaken : AlertKind.VentLost, place, vent: happened.Unit);
                else Announce("The enemy took a vent that you have not found yet", Look.Danger);
                _sounds.Play(ours ? "taken" : "lost");
                _sounds.Voices.Announce(ours ? "vent_taken" : "vent_lost");
                _sounds.Excite(0.15f);
                break;
        }
    }
}
