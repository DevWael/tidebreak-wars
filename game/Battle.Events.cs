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
    /// <summary>
    /// Where the base of the player is: his headquarters, without one another building, and an extractor far out only when nothing else is left.
    /// Without any it is where a base would be.
    /// </summary>
    public Vector3 HomePlace
    {
        get
        {
            if (Moving is >= 0 and var moving) return Now.Place[moving];
            (int home, int best) = (-1, int.MaxValue);
            for (int i = 0; i < Now.Count && best > 0; i++)
            {
                if (!Now.Alive[i] || Now.Player[i] != Player || Now.Kind[i] != Mover.Fixed) continue;
                UnitType type = Match.World.Types[Now.Type[i]];
                int rank = type.Role == Role.Command ? 0 : type.OnVent ? 3 : type.Tab == Tab.Defences ? 2 : 1;
                if (rank < best) (home, best) = (i, rank);
            }
            return home >= 0 ? Now.Place[home] : StartView;
        }
    }
    /// <summary>The base vehicle of somebody who has nothing left that keeps him alive but this: there his home is. Otherwise -1.</summary>
    private int Moving
    {
        get
        {
            int vehicle = -1;
            for (int i = 0; i < Now.Count; i++)
            {
                if (!Now.Alive[i] || Now.Player[i] != Player || Match.World.Types[Now.Type[i]] is not { KeepsAlive: true } type) continue;
                if (type.IsBuilding) return -1;
                if (vehicle < 0) vehicle = i;
            }
            return vehicle;
        }
    }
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
        if (Tides.Still || Filmed) return; // nothing to warn of
        TidePhase phase = Tides.Phase(Now.Tick);
        int left = Tides.TicksToNextPhase(Now.Tick);
        if (left > 12 * Tide.TicksPerSecond) _warned = false; // somebody has held the sea: it turns later, and is told again
        if (!_warned && left <= 10 * Tide.TicksPerSecond && (phase is TidePhase.Ebb or TidePhase.Flood))
        {
            _warned = true;
            _sounds.Play("siren");
            _sounds.Voices.Announce(phase == TidePhase.Ebb ? "flood_soon" : "ebb_soon");
        }
        if (phase == _phase) return;
        _phase = phase;
        _warned = false;
        // The clock shows it and he says it: no text and no other sound.
        if (phase is TidePhase.Flood or TidePhase.Ebb) _sounds.Voices.Announce(phase == TidePhase.Flood ? "flood" : "ebb");
        if (phase == TidePhase.Ebb) _narrator.Renew("sea_stopped"); // once in each high water
    }

    /// <summary>One event, one channel: the narrator says it, or when he does not, a sound tells it.</summary>
    private void Hear(string line, string sound) { if (!_sounds.Voices.Announce(line)) _sounds.Play(sound); }

    private double _nextPass;

    /// <summary>A word when enemy jets show up, and the sound of jets that cross the view.</summary>
    private void WatchSky()
    {
        for (int i = 0; i < Now.Count; i++)
        {
            // A submarine that was not there a moment ago: somebody has found it.
            if (Now.Alive[i] && Now.Kind[i] == Mover.Ship && Now.Depths[i] != Depth.None && IsEnemy(i) && !Watching && !(i < _before.Count && _before.Alive[i])) _sounds.Voices.Announce("submarine");
            if (!Now.Alive[i] || Now.Kind[i] != Mover.Air || !Match.World.Types[Now.Type[i]].Jet || Now.Landed[i]) continue;
            if (IsEnemy(i) && !Watching && !(i < _before.Count && _before.Alive[i])) _sounds.Voices.Announce("air_raid");
            if (_clock < _nextPass || (Now.Place[i] - _focus).Length() > _zoom * 0.5f + 20) continue;
            _nextPass = _clock + 2.6;
            _sounds.PlayAt("passby", Now.Place[i]);
        }
    }

    /// <summary>A vent that comes out of the clouds is worth a sound.</summary>
    private void Discover()
    {
        if (Now.Winner >= 0 || Replay != null || Watching) return; // now everything is open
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
        if (IsGiant(type)) return Giants.Fire(unit, to);
        Recoils(unit, type, to);
        if (!type.IsBuilding) _alive.Alarm(unit);
        return type.IsBuilding ? _buildings.Fire(unit, type, to, Now.Tick % 2 == 0) : _units.Fire(unit, type, Now.Place[unit], Now.Heading[unit], to, Now.Tick % 2 == 0);
    }

    /// <summary>What is seen and heard when a volley leaves.</summary>
    /// <param name="heat">What a beam that gets hotter has gained, in percent.</param>
    /// <param name="target">The unit it is aimed at, or -1 for a place.</param>
    private void Launch(Weapon gun, int unit, int target, Vector3 from, Vector3 to, int team, int heat = 0)
    {
        // Sunlight is gold for both sides, and it stays until the next shot.
        if (gun.Heats > 0) _effects.Sunray(from, to, gun.Damage > 40 ? 1.7f : 1.3f, Math.Min(1, heat / 200f), 0.62f);
        else if (LaunchOfGiants(gun, from, to, team == Side)) { }
        else if (LaunchOfVehicles(gun, from, to, team == Side)) { }
        else if (gun.Flight == Flight.Beam && gun.Arcs > 0) _effects.Split(from, to, team == Side ? new Color("8fd8ff") : new Color("ffb27a"), SplitBeamLasts, gun.Id == "prism-beam"); // it stays a moment, so that one sees where it goes on
        else ShowVolley(gun, unit, target, from, to);
        _seaLife.Scare(from);
        string sound = _sounds.ShotOf(gun);
        _sounds.PlayAt(sound, from);
        // The rest of the volley follows one by one, as each of them is heard where it lands.
        for (int n = 1; n < gun.Volley; n++) _volleys.Add((_clock + n * gun.Spacing * TickLength, sound, from));
    }

    private readonly List<(double When, string Sound, Vector3 From)> _volleys = [];

    private void HearVolleys()
    {
        for (int n = _volleys.Count - 1; n >= 0; n--)
        {
            if (_volleys[n].When > _clock) continue;
            _sounds.PlayAt(_volleys[n].Sound, _volleys[n].From, softer: 2);
            _volleys.RemoveAt(n);
        }
    }

    /// <summary>Where a shot flew that is gone now: the nearest of its kind in the last picture. The rules know no heights.</summary>
    private Vector3 InTheAir(int gun, Vector3 place)
    {
        Vector3 best = place;
        float nearest = 144;
        foreach (ShotView shot in _before.Shots)
        {
            if (shot.Gun != gun) continue;
            Vector3 at = MissileModels.On(Match.World.Types.Weapons[gun], shot.From, shot.To, Math.Clamp((Now.Tick - 1 - shot.Start) / (float)Math.Max(1, shot.Land - shot.Start), 0, 1));
            float far = (at.X - place.X) * (at.X - place.X) + (at.Z - place.Z) * (at.Z - place.Z);
            if (far < nearest) (nearest, best) = (far, at);
        }
        return best;
    }

    /// <summary>What the narrator says about something of ours that is gone.</summary>
    private string LossOf(int unit, Vector3 spot, bool water) => Now.Kind[unit] switch
    {
        Mover.Fixed => "building_lost",
        Mover.Ship => "ship_lost",
        Mover.Air => "air_lost",
        _ when !water => "unit_lost",
        _ => Map.IsIce(CellAt(spot)) ? "ice_broken" : "tank_drowned",
    };

    private bool _commandHit; // in this tick

    /// <summary>What lasts for a while and is worth a word when it begins. After the events of every tick.</summary>
    private void TellStates()
    {
        if (Base == null || Now.PlayerOut) return;
        Voices voices = _sounds.Voices;
        // Badly hit, and somebody is still shooting at it. It has to get well again before that is news once more.
        if (_commandHit && Commands().Any(i => Now.Health[i] < 0.35f)) voices.AnnounceWhile("hq_danger", true);
        else if (Now.Tick % 20 == 0 && Commands().All(i => Now.Health[i] > 0.6f)) voices.AnnounceWhile("hq_danger", false);
        _commandHit = false;

        IEnumerable<int> Commands() => Enumerable.Range(0, Now.Count).Where(i => Now.Alive[i] && Now.Player[i] == Player && Match.World.Types[Now.Type[i]].Role == Role.Command);
    }

    private void React(Event happened)
    {
        var place = new Vector3(happened.X / 1000f, 0, happened.Y / 1000f);
        switch (happened.Kind)
        {
            case EventKind.Shot or EventKind.Miss:
                UnitType shooter = Match.World.Types[Now.Type[happened.Unit]];
                int other = happened.Other;
                Weapon? gun = Match.World.Types.GunFor(Now.Type[happened.Unit], Now.Type[other]);
                if (gun == null) break;
                Vector3 to = (Now.Alive[other] || !_before.Alive[other] ? Now : _before).Place[other] + Vector3.Up * 1.8f; // it may have fallen to this shot
                Vector3 from = FireOf(happened.Unit, to);
                Launch(gun, happened.Unit, other, from, to, Now.Team[happened.Unit], Now.Heat[happened.Unit]);
                TingeShot(happened.Unit, gun, from, to);
                // What burns or goes through everything in a line has no place where it lands.
                if (happened.Kind == EventKind.Shot && (gun.Flight == Flight.Flame || gun.Pierces)) Marks(gun, other, to - from);
                if ((from - _focus).Length() < 170) _sounds.Excite(0.02f);
                break;
            case EventKind.Intercepted:
                // A tank shoots a missile down close to its turret, a guard with a laser far away from itself.
                if (Now.Kind[happened.Unit] == Mover.Air && Match.World.Types[Now.Type[happened.Unit]].Guards == 0)
                {
                    float flown = Now.Heading[happened.Unit];
                    _effects.Flares(PlaceOf(happened.Unit), new Vector3(Mathf.Sin(flown), 0, Mathf.Cos(flown)));
                    _sounds.PlayAt("flak", PlaceOf(happened.Unit), softer: 4);
                    break;
                }
                bool guards = Match.World.Types[Now.Type[happened.Unit]].Guards > 0;
                Vector3 stopped = place with { Y = Math.Max(Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y), WaterLevel) + (guards ? 7 : 4.2f) };
                if (guards) stopped = InTheAir(happened.Other, stopped);
                if (guards) _effects.Beam(FireOf(happened.Unit, stopped), stopped, new Color("8fd8ff"));
                _effects.Burst(guards ? stopped : stopped + new Vector3(Random.Shared.NextSingle() * 6 - 3, 0, Random.Shared.NextSingle() * 6 - 3));
                _sounds.PlayAt(guards ? "laser" : "flak", stopped);
                break;
            case EventKind.Impact:
                Weapon landed = Match.World.Types.Weapons[happened.Unit];
                float bed = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
                bool wet = bed < WaterLevel - 0.3f, struck = happened.Other >= 0, onWall = !struck && (_before.WallAt(CellAt(place)) ?? Now.WallAt(CellAt(place))) != null;
                Vector3 spot2 = place + Vector3.Up * (Math.Max(bed, WaterLevel) + (struck ? 1.8f : onWall ? WallModels.Middle : 0.3f));
                ShowHit(landed, happened.Other, spot2, wet && !onWall, onWall);
                if (onWall && landed.Flight != Flight.Instant) _effects.Chip(spot2);
                if (!onWall && !_onSkin) MarkImpact(landed, spot2, wet, struck);
                if (landed.ComesBack) SendHome(landed, spot2);
                if (landed.Id == "wreck-fire") { if (Now.Tick % 40 < 10) _sounds.PlayAt("flame", spot2, softer: 5); break; } // nobody has attacked: it is no news
                if (landed.Flight is not (Flight.Beam or Flight.Lightning or Flight.Flame))
                {
                    _sounds.PlayAt(_sounds.ImpactOf(landed, struck || onWall), spot2);
                    if (landed.DamageType == DamageType.Fire && !wet) _sounds.PlayAt("flame", spot2); // burning fuel, once for a few rockets
                }
                if (landed.Blast > 3000 && !wet) _terrain.Trails.Stain(spot2, landed.Blast / 1000f * 0.55f, false, 200);
                if (landed.Blast > 1500 && !wet || landed.DamageType == DamageType.Fire && !wet) LightField(spot2);
                if (landed.Blast >= 5000) FeelBlast(landed, spot2, wet);
                if (!struck || landed.Id == "airship-wreck") break;
                if (IsEnemy(happened.Other) || Watching) break;
                _hitAt[happened.Other] = _clock;
                // The gun of a fort is not the base: one quiet card says that somebody is at the fort.
                if (FortOf(happened.Other) is >= 0 and var fort) { Threaten(fort, AttackerOf(happened.Other)); break; }
                Vector3 hurt = Now.Place[happened.Other];
                // Warn only about fights the player cannot see, but keep up with one that is known.
                bool building = Now.Kind[happened.Other] == Mover.Fixed;
                AlertKind news = building ? AlertKind.BaseAttacked : AlertKind.Attacked;
                if (building && Now.Player[happened.Other] == Player && Match.World.Types[Now.Type[happened.Other]].Role == Role.Command) _commandHit = true;
                bool known = Alerts.Has(news, hurt);
                if (!known && OnScreen(happened.Other)) break;
                Alert alarm = Alerts.Add(news, hurt, happened.Other, Now.Type[happened.Other]);
                if (building && Now.Player[happened.Other] == Player) Alerts.Own(alarm, Now.Type[happened.Other], hurt);
                if (known) break;
                // One word or one beep, and never a beep into a word. The ring on the small map comes every time.
                bool told = _sounds.Voices.Announce(building ? "base_attacked" : "attacked");
                if (!told && !_sounds.Voices.IsAnnouncing) _sounds.Play("alert", rest: 20);
                break;
            case EventKind.GroundShot:
                float bottom = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
                if (happened.Other < 0) break;
                Weapon first = Match.World.Types.Weapons[happened.Other];
                Vector3 ground = place + Vector3.Up * Math.Max(WaterLevel, bottom + (Now.WallAt(CellAt(place)) != null ? WallModels.Middle : 0)), muzzle = FireOf(happened.Unit, ground);
                Launch(first, happened.Unit, -1, muzzle, ground, Now.Team[happened.Unit]);
                TingeShot(happened.Unit, first, muzzle, ground);
                break;
            case EventKind.Destroyed when _before.Giants.Any(g => g.Slot == happened.Unit && g.FellAt > 0): break; // it has fallen before the eyes of all
            case EventKind.Destroyed or EventKind.Drowned:
                Vector3 spot = _before.Place[happened.Unit];
                bool water = happened.Kind == EventKind.Drowned;
                if (Now.Kind[happened.Unit] == Mover.Foot)
                {
                    _units.Fall(happened.Unit, Match.World.Types[Now.Type[happened.Unit]], Now.Team[happened.Unit], Now.Player[happened.Unit], spot, _before.Heading[happened.Unit], FootAt);
                    if (IsEnemy(happened.Unit) || Watching) break;
                    _sounds.Voices.Announce("unit_lost");
                    if (!OnScreen(spot) && Alerts.Add(AlertKind.Lost, spot, type: Now.Type[happened.Unit]) is var dead && Now.Player[happened.Unit] == Player) Alerts.Own(dead, Now.Type[happened.Unit], spot);
                    break;
                }
                // The young of a carrier have landed too, but on its back, high above the ground.
                bool flew = Now.Kind[happened.Unit] == Mover.Air && (!_before.Landed[happened.Unit] || spot.Y > Math.Max(BedAt(spot.X, spot.Z), WaterLevel) + 6);
                bool broke = BreakApart(happened.Unit, Match.World.Types[Now.Type[happened.Unit]], spot, water, flew);
                if (flew) _effects.Downed(spot);
                else if (water) _effects.Splash(new Vector3(spot.X, WaterLevel, spot.Z), 3);
                else if (!broke || Now.Kind[happened.Unit] is Mover.Tank or Mover.Hover) _effects.Explode(spot, Now.Kind[happened.Unit] switch { Mover.Tank or Mover.Hover => LossSize(Match.World.Types[Now.Type[happened.Unit]]), _ => 1.7f });
                if (Now.Kind[happened.Unit] == Mover.Fixed && !broke)
                {
                    // A building goes up in several places and leaves a black patch as wide as itself.
                    UnitType fallen = Match.World.Types[Now.Type[happened.Unit]];
                    for (int n = 0; n < 2 + fallen.Wide / 3; n++) _effects.Explode(spot + new Vector3((Random.Shared.NextSingle() - 0.5f) * fallen.Wide * 1.6f, 1 + 3 * Random.Shared.NextSingle(), (Random.Shared.NextSingle() - 0.5f) * fallen.Deep * 1.6f), 1.2f);
                    _ruins.Add((fallen, spot, _clock));
                }
                if (flew) { }
                else if (water || spot.Y < WaterLevel - 0.3f) _terrain.Trails.Stain(spot, Now.Kind[happened.Unit] == Mover.Ship ? 13 : 7, true, 255);
                else _terrain.Trails.Stain(spot, 5.5f, false, 255);
                if (Now.Kind[happened.Unit] != Mover.Fixed && !broke) _wrecks.Add((happened.Unit, Match.World.Types[Now.Type[happened.Unit]], Now.Team[happened.Unit], Now.Player[happened.Unit], spot, _before.Heading[happened.Unit], _clock, water));
                if (Now.Kind[happened.Unit] == Mover.Fixed) _sounds.PlayAt("explode", spot); // units go without a sound of their own: they are too many, and the narrator tells of them
                _sounds.Excite(0.12f);
                if (FortOf(happened.Unit) >= 0) break; // it comes back
                // The greatest blow there is. No narrator has a line for it, so it is written.
                if (IsEnemy(happened.Unit) && Mission == null && !Watching && Match.World.Types[Now.Type[happened.Unit]] is { Role: Role.Command } main && !TellDownfall(happened.Unit, main, spot)) { Announce(T($"{Sides.Enemy(Now.Team[happened.Unit])} loses its main building"), Look.Good); _sounds.Play("taken"); }
                if (!IsEnemy(happened.Unit) && !Now.Out[Side] && !Watching && !(Now.Events.Any(e => e.Kind == EventKind.CommandLost && e.Unit == Player) && Now.Player[happened.Unit] == Player && Now.Kind[happened.Unit] == Mover.Fixed)) _sounds.Voices.Announce(LossOf(happened.Unit, spot, water));
                // Units that fall before the eyes of the player are no news. A building always is.
                if (!IsEnemy(happened.Unit) && !Now.Out[Side] && !Watching && (Now.Kind[happened.Unit] == Mover.Fixed || !OnScreen(spot)))
                {
                    Alert lost = Alerts.Add(water ? AlertKind.Drowned : Now.Kind[happened.Unit] == Mover.Fixed ? AlertKind.BuildingLost : AlertKind.Lost, spot, type: Now.Type[happened.Unit]);
                    if (Now.Player[happened.Unit] == Player) Alerts.Own(lost, Now.Type[happened.Unit], spot);
                }
                break;
            case EventKind.Capturing:
                _sounds.PlayAt("capture", Now.Place[happened.Unit]);
                if (Now.Player[happened.Unit] != Player) break;
                Alerts.Own(Alerts.Add(AlertKind.Capturing, Now.Place[happened.Unit], happened.Unit, Now.Type[happened.Unit]), Now.Type[happened.Unit], Now.Place[happened.Unit]);
                Hear("capturing", "alert");
                break;
            case EventKind.Promoted:
                _effects.Promote(Now.Place[happened.Unit] + Vector3.Up * 2, happened.Other);
                if (Now.Player[happened.Unit] != Player) break;
                _sounds.PlayAt("promote", Now.Place[happened.Unit], rest: 10);
                break;
            case EventKind.Unmasked or EventKind.Robbed or EventKind.UnitStolen: ReactToSpies(happened, place); break;
            case EventKind.Unfolds or EventKind.Unfolded or EventKind.FoldedUp: ReactToFold(happened); break;
            case EventKind.Arced or EventKind.Afflicted or EventKind.Swallowed or EventKind.DomeDown or EventKind.PaidBack or EventKind.CameThrough: ReactToArsenal(happened); break;
            case EventKind.Charging or EventKind.Hauled or EventKind.LetGo or EventKind.ThrownBack or EventKind.Raised or EventKind.FromAmbush: ReactToVehicles(happened); break;
            case EventKind.Upgraded or EventKind.GiftWorks: ReactToUpgrade(happened); break;
            case EventKind.SetOff or EventKind.Landed or EventKind.Copied or EventKind.CopyGone or EventKind.StormRaised or EventKind.Charming or EventKind.Charmed or EventKind.Freed: ReactToWarriors(happened); break;
            case EventKind.FlareUp or EventKind.BrokeOff or EventKind.Hatched: ReactToFleet(happened); break;
            case EventKind.Lifting or EventKind.Lifted or EventKind.Dropped: ReactToFlyers(happened); break;
            case EventKind.MineLaid or EventKind.MineHit or EventKind.MineGone: ReactToMines(happened, place); break;
            case EventKind.Hacking: _sounds.PlayAt("zap", Now.Place[happened.Unit]); break;
            case EventKind.Hacked:
                _sounds.PlayAt("rail", Now.Place[happened.Unit]);
                if (Now.Player[happened.Unit] != Player) break;
                // The way there leads to the hacker, not to the building.
                bool traced = happened.Other >= 0 && Now.Alive[happened.Other];
                Alerts.Add(AlertKind.Hacked, traced ? Now.Place[happened.Other] : Now.Place[happened.Unit], happened.Unit, Now.Type[happened.Unit]);
                Hear("hacked", "alert");
                break;
            case EventKind.HackOver when Now.Player[happened.Unit] == Player: _sounds.PlayAt("arrive", Now.Place[happened.Unit]); break;
            case EventKind.Captured:
                bool mine = happened.Other == Player;
                if (!mine && IsEnemy(happened.Unit)) break; // others among themselves, or an ally
                Alerts.Add(mine ? AlertKind.Captured : AlertKind.BuildingLost, place, type: Now.Type[happened.Unit]);
                Hear(mine ? "captured" : "building_lost", mine ? "taken" : "lost");
                break;
            case EventKind.Sold: TakeApart(happened.Unit); break;
            case EventKind.Used when Match.World.Types[Now.Type[happened.Unit]].Ability is { Effect: Effect.Mend }: _sounds.PlayAt("weld", Now.Place[happened.Unit]); break;
            case EventKind.Ready when happened.Unit == Player:
                Alerts.Add(AlertKind.Ready, HomePlace, type: happened.Other);
                Hear("ready", "arrive");
                break;
            case EventKind.Refused when happened.Unit == Player:
                Say(T("Blocked. Choose another place"));
                _sounds.Play("deny");
                _sounds.Voices.Announce("bad_place");
                if (Placing < 0 && Base!.Jobs.Any(j => j.Type == happened.Other && j.State == JobState.Ready)) StartPlacing(happened.Other);
                break;
            case EventKind.CommandLost when happened.Unit == Player:
                UnitType command = Match.World.Types[happened.Other];
                OpenTab = command.Tab;
                if (happened.X > 0) Announce(T($"{happened.Y:N0} money back"), Look.Gold);
                Hear("command_lost", "lost");
                break;
            case EventKind.NoMoney when happened.Unit == Player: Alerts.Add(AlertKind.NoMoney, HomePlace); Hear("no_money", "deny"); break;
            case EventKind.LowPower when happened.Unit == Player: Alerts.Add(AlertKind.NoPower, HomePlace); Hear("low_power", "alert"); break;
            case EventKind.PowerBack when happened.Unit == Player: Alerts.Add(AlertKind.Power, HomePlace); _sounds.Play("taken"); break;
            case EventKind.Offline or EventKind.Online when Now.Player[happened.Unit] == Player:
                Alerts.Add(happened.Kind == EventKind.Offline ? AlertKind.Stopped : AlertKind.Runs, Now.Place[happened.Unit], happened.Unit, Now.Type[happened.Unit]);
                if (happened.Kind == EventKind.Offline) _sounds.Voices.Announce("sea_stopped");
                break;
            case EventKind.Salvaged when happened.Unit == Player: Floats.Add((place, $"+{happened.Other}", _clock)); break;
            case EventKind.LandWakes or EventKind.RockFell or EventKind.LandSettles: ReactToWild(happened, place); break;
            case EventKind.GoldBrought or EventKind.TruckHit or EventKind.OilBurst: ReactToGold(happened, place); break;
            case EventKind.PowerBuilt or EventKind.PowerReady or EventKind.Launched or EventKind.CalledOff or EventKind.Struck: ReactToPower(happened, place); break;
            case EventKind.BridgeDown or EventKind.BridgeUp:
                bool down = happened.Kind == EventKind.BridgeDown;
                Alerts.Add(down ? AlertKind.BridgeLost : AlertKind.BridgeUp, place).Text = down ? T($"The {Match.World.Map.Bridges[happened.Other].Name} has fallen") : T($"The {Match.World.Map.Bridges[happened.Other].Name} carries again");
                if (down) { _sounds.PlayAt("explode", place); _sounds.PlayAt("sink", place); _sounds.Excite(0.3f); } else _sounds.Play("taken");
                if (down) _sounds.Voices.Announce("bridge_down");
                break;
            case EventKind.Used when ShowMight(happened.Unit): break;
            case >= EventKind.IsleTurns and <= EventKind.IsleFalls: ReactToIsle(happened, place); break;
            case EventKind.GiantBegun or EventKind.GiantWakes or EventKind.GiantStep or EventKind.GiantStrikes or EventKind.GiantPart or EventKind.GiantFalls or EventKind.GiantDown: ReactToGiant(happened, place); break;
            case EventKind.WaveCame or EventKind.WaveOver: ReactToWave(happened); break;
            case EventKind.MissionSaid or EventKind.GoalGiven or EventKind.GoalDone: ReactToMission(happened); break;
            case EventKind.HarbourTaken or EventKind.HarbourMoves or EventKind.HarbourMoved: ReactToHarbour(happened); break;
            case EventKind.WallUp or EventKind.WallDown or EventKind.WallSold: ReactToWall(happened, place); break;
            case EventKind.LastShown: LastShown.Add((place, _clock)); break;
            case EventKind.PlaceTaken or EventKind.PlaceShows: ReactToPlace(happened, place); break;
            case EventKind.Boarded or EventKind.WentOut: ReactToTransport(happened, place); if (happened.Kind == EventKind.WentOut) GetOut(happened); break;
            case EventKind.WentIn or EventKind.Stormed or EventKind.HouseBurns or EventKind.HouseFell: ReactToHouse(happened, place); break;
            case EventKind.SideOut: TellOut(happened.Unit); break;
            case EventKind.PlayerOut: TellOut(happened.Unit, happened.Other); break;
            case EventKind.GaveUp: if (happened.Other == 1) TellGaveUp(happened.Unit); break;
            case EventKind.PlayerDown or EventKind.PlayerUp or EventKind.Gift: ReactToFriend(happened); break;
            case EventKind.VentTaken:
                bool ours = happened.Other == Side;
                int had = _held[happened.Unit];
                _held[happened.Unit] = happened.Other;
                if (Sides.Many && !ours && had != Side) break; // with many teams the others take vents from each other all the time
                // A vent that was nobody's or another enemy's is no loss of ours: the news on the screen is enough. One that he has not found is no news at all.
                if (Now.Found[happened.Unit]) Alerts.Add(ours ? AlertKind.VentTaken : AlertKind.VentLost, place, vent: happened.Unit, side: happened.Other);
                if (ours || had == Side) Hear(ours ? "vent_taken" : "vent_lost", ours ? "taken" : "lost");
                _sounds.Excite(0.15f);
                break;
        }
    }
}
