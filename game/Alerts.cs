using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>In order of weight: the first ones matter most.</summary>
public enum AlertKind { Strike, EnemyPower, TideRisk, Capturing, Hacked, BaseAttacked, Attacked, BuildingLost, Lost, Drowned, TruckHit, VentThreat, VentLost, PlaceThreat, PlaceLost, Score, NoPower, NoMoney, Stopped, BridgeLost, AllyOut, WaveComes, VentTaken, PlaceTaken, SideOut, PowerReady, PowerBuilt, VentFound, Ready, Power, Runs, BridgeUp, Captured, Built, Arrived, WaveBeaten }

/// <summary>Something that happened away from the eyes of the player. News of the same kind close by is added to it.</summary>
public sealed class Alert(AlertKind kind, Vector3 place, double born)
{
    public readonly AlertKind Kind = kind;
    public readonly double Born = born;
    public Vector3 Place { get; set; } = place;
    public double Last { get; set; } = born;
    /// <summary>Own units that this is about. A click on the news selects those that still live.</summary>
    public HashSet<int> Units { get; } = [];
    public Dictionary<int, int> Types { get; } = []; // how many of each type of unit
    public int Vent { get; set; } = -1;
    /// <summary>The number of a place to capture, or -1.</summary>
    public int Spot { get; set; } = -1;
    /// <summary>The team that did it, or -1. Its sign stands on the card when there are more than two.</summary>
    public int Side { get; set; } = -1;
    /// <summary>It happened in several places, so the text names none.</summary>
    public bool Spread { get; set; }
    public string Text { get; set; } = "";
    public int Count => Types.Values.Sum();
    public bool Good => Kind >= AlertKind.VentTaken;
    public Color Colour => Kind switch { AlertKind.TideRisk or AlertKind.Drowned or AlertKind.Stopped or AlertKind.BridgeLost => Look.Sea, AlertKind.TruckHit or AlertKind.VentThreat or AlertKind.PlaceThreat or AlertKind.PlaceLost or AlertKind.Score or AlertKind.NoPower or AlertKind.NoMoney => Look.Gold, AlertKind.VentTaken or AlertKind.PlaceTaken or AlertKind.SideOut or >= AlertKind.Ready => Look.Good, AlertKind.VentFound => new Color("ffd98a"), _ => Look.Danger };
    public string Icon => Kind switch
    {
        AlertKind.Strike or AlertKind.EnemyPower or AlertKind.PowerReady or AlertKind.PowerBuilt => "nuclear",
        AlertKind.TideRisk or AlertKind.Drowned or AlertKind.Stopped or AlertKind.Runs or AlertKind.BridgeLost or AlertKind.BridgeUp => "wave", AlertKind.Attacked or AlertKind.BaseAttacked or AlertKind.TruckHit => "attack", AlertKind.Lost or AlertKind.BuildingLost or AlertKind.SideOut or AlertKind.AllyOut => "lost",
        AlertKind.NoPower or AlertKind.Power => "ability", AlertKind.NoMoney => "sell", AlertKind.Hacked => "link", AlertKind.Ready or AlertKind.Built or AlertKind.Captured or AlertKind.Capturing => "base", AlertKind.Arrived => "arrive", AlertKind.WaveComes => "attack", AlertKind.WaveBeaten => "shield", AlertKind.Score => "warning", _ => "vent",
    };
}

/// <summary>
/// The news of the match, for the list on the screen, the rings on the minimap and the Space key. It only knows what
/// happened to the player's own units and what is told to everybody, so it can never betray a hidden enemy.
/// </summary>
public sealed class Alerts(Battle battle)
{
    private Map Map => battle.Map;
    public const int Remembered = 8;
    private const double MergeTime = 15, StepPause = 4;
    private const float MergeReach = 60;
    private const int RiskTicks = 25 * Tide.TicksPerSecond;

    private readonly List<Alert> _all = [];     // the oldest first
    private int _step = -1;
    private double _stepped = -100;

    /// <summary>The newest first.</summary>
    public IEnumerable<Alert> Newest => _all.AsEnumerable().Reverse();
    /// <summary>What the Space key showed last, while it still counts.</summary>
    public Alert? Shown { get; private set; }
    public double Clock { get; private set; }

    public Alert Add(AlertKind kind, Vector3 place, int unit = -1, int type = -1, int vent = -1, int side = -1, int spot = -1)
    {
        Alert? alert = _all.FindLast(a => a.Kind == kind && a.Vent == vent && a.Spot == spot && (a.Side == side || !Sides.Many || kind == AlertKind.PlaceThreat) && Clock - a.Last < MergeTime && (kind is not (AlertKind.Ready or AlertKind.Built) || a.Types.ContainsKey(type)) && (kind is AlertKind.Arrived or AlertKind.Lost or AlertKind.NoMoney || Flat(a.Place - place).Length() < MergeReach));
        if (alert == null)
        {
            _all.Add(alert = new Alert(kind, place, Clock) { Vent = vent, Side = side, Spot = spot });
            MakeRoom();
        }
        alert.Side = side;
        alert.Spread |= Flat(alert.Place - place).Length() > MergeReach;
        alert.Place = place;
        alert.Last = Clock;
        if (type >= 0 && (unit < 0 || alert.Units.Add(unit))) alert.Types[type] = alert.Types.GetValueOrDefault(type) + 1;
        alert.Text = Describe(alert);
        return alert;
    }

    public bool Has(AlertKind kind, Vector3 place) => _all.Any(a => a.Kind == kind && Clock - a.Last < MergeTime && Flat(a.Place - place).Length() < MergeReach);

    /// <summary>A building that was ready has its place now.</summary>
    public void Settle(int type) => _all.RemoveAll(a => a.Kind == AlertKind.Ready && a.Types.ContainsKey(type));

    /// <summary>Units that are gone: soon others can have their numbers.</summary>
    public void Forget(Predicate<int> gone) { foreach (Alert alert in _all) alert.Units.RemoveWhere(gone); }

    /// <summary>The player has seen it. A warning about the sea then stays away until that danger is over.</summary>
    public void Drop(Alert alert)
    {
        _all.Remove(alert);
        if (alert.Kind == AlertKind.TideRisk) _seen.Add(battle.Match.World.Types[alert.Types.Keys.First()].Mover);
    }

    private readonly HashSet<Mover> _seen = [];

    /// <summary>For a save. Without it the news would be gone, and a danger that the player has seen would be told again.</summary>
    public AlertsMemory Kept
    {
        get => new() { All = _all, Step = _step, Stepped = _stepped, Shown = Shown, Clock = Clock, Seen = _seen };
        init { _all.AddRange(value.All); (_step, _stepped, Shown, Clock) = (value.Step, value.Stepped, value.Shown, value.Clock); _seen.UnionWith(value.Seen); }
    }

    // The oldest news goes first, but never a danger that is still there.
    private void MakeRoom() { if (_all.Count > Remembered) _all.RemoveAt(Math.Max(0, _all.FindIndex(a => a.Kind != AlertKind.TideRisk))); }

    /// <summary>Called after every tick.</summary>
    public void Update(double clock)
    {
        Clock = clock;
        Snapshot now = battle.Now;
        if (now.Tick % (Tide.TicksPerSecond / 2) == 0) WatchTheSea(now);
    }

    /// <summary>The place of the next older event. After a short rest it starts again at the newest.</summary>
    public Alert? StepBack(double time)
    {
        if (_all.Count == 0) return null;
        _step = time - _stepped > StepPause || Shown == null || !_all.Contains(Shown) ? _all.Count - 1 : (_all.IndexOf(Shown) + _all.Count - 1) % _all.Count;
        _stepped = time;
        return Shown = _all[_step];
    }

    /// <summary>What the Space key would show now.</summary>
    public Alert? Next(double time) => _all.Count == 0 ? null : time - _stepped > StepPause || Shown == null || !_all.Contains(Shown) ? _all[^1] : _all[(_all.IndexOf(Shown) + _all.Count - 1) % _all.Count];

    public void Rest(double time) { if (time - _stepped > StepPause) Shown = null; }

    // Units that stand still where the sea will catch them. Those that nobody holds back leave by themselves in time.
    private void WatchTheSea(Snapshot now)
    {
        Map map = battle.Match.World.Map;
        foreach (Mover mover in (ReadOnlySpan<Mover>)[Mover.Land, Mover.Ship])
        {
            int[] units = [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Team[i] == battle.Side && now.Kind[i] == mover && !now.Moving[i] && Left(i) < RiskTicks)];
            bool begins = false;
            Alert? alert = _all.Find(a => a.Kind == AlertKind.TideRisk && battle.Match.World.Types[a.Types.Keys.First()].Mover == mover);
            if (mover == Mover.Ship) battle.Sounds.Voices.AnnounceWhile("ship_aground", units.Any(i => Left(i) == 0 && !IsIce(i)));
            if (units.Length == 0) { if (alert != null) _all.Remove(alert); _seen.Remove(mover); continue; }
            if (_seen.Contains(mover)) continue;
            if (alert == null)
            {
                _all.Add(alert = new Alert(AlertKind.TideRisk, now.Place[units[0]], Clock));
                MakeRoom();
                battle.Sounds.Play("alert");
                begins = true;
            }
            alert.Units.Clear();
            alert.Units.UnionWith(units);
            alert.Types.Clear();
            foreach (int i in units) alert.Types[now.Type[i]] = alert.Types.GetValueOrDefault(now.Type[i]) + 1;
            alert.Last = Clock;
            int first = units.MinBy(Left), left = Left(first);
            alert.Place = now.Place[first];
            bool ship = mover == Mover.Ship, ice = IsIce(first);
            if (begins && left > 0) battle.Sounds.Voices.Announce(ship ? ice ? "ice_ship_risk" : "ship_risk" : ice ? "ice_risk" : "tide_risk");
            alert.Text = left > 0
                ? $"{Names(alert)} will {(ship ? ice ? "freeze in" : "run aground" : ice ? "break through the ice" : "drown")} in {Look.Minutes(left)}"
                : $"{Names(alert)} {(alert.Count == 1 ? "is" : "are")} {(ship ? ice ? "held by the ice" : "aground" : ice ? "sinking" : "drowning")}";
        }

        bool IsIce(int i) => map.IsIce(Map.CellAt((int)(now.Place[i].X * 1000), (int)(now.Place[i].Z * 1000)));

        int Left(int i)
        {
            int cell = Map.CellAt((int)(now.Place[i].X * 1000), (int)(now.Place[i].Z * 1000));
            return map.IsClosed(now.Kind[i], cell, now.Tick) ? 0 : map.UntilClosed(now.Kind[i], cell, now.Tick);
        }
    }

    private string Describe(Alert alert) => alert.Kind switch
    {
        AlertKind.Capturing => $"Enemy engineers are taking {Names(alert)}",
        AlertKind.Hacked => $"{Names(alert)} hacked. One hit on the hacker ends it",
        AlertKind.Captured => $"Your engineers took {Names(alert)}",
        AlertKind.Attacked => $"{Names(alert)} under attack{Where(alert.Place)}",
        AlertKind.Lost => $"{Names(alert)} lost{(alert.Spread ? "" : Where(alert.Place))}",
        AlertKind.Drowned => $"The sea took {Names(alert)}{Where(alert.Place)}",
        AlertKind.VentThreat => $"{Sides.Enemy(alert.Side)} is at your {Vent(alert.Vent)}",
        AlertKind.VentLost => $"{Sides.Enemy(alert.Side)} took the {Vent(alert.Vent)}",
        AlertKind.VentFound => $"You found the {Vent(alert.Vent)}" + (battle.Now.Owner[alert.Vent] is >= 0 and var holder && holder != battle.Side ? $", {Sides.TheEnemy(holder)} holds it" : ""),
        AlertKind.VentTaken => $"You hold the {Vent(alert.Vent)}",
        AlertKind.PlaceTaken => $"{(alert.Side == battle.Side && battle.Now.Places[alert.Spot].Owner != Battle.Player ? "Your ally holds" : "You hold")} {Spot(alert.Spot)}",
        AlertKind.PlaceLost => $"{Sides.Enemy(alert.Side)} took {Spot(alert.Spot)}",
        AlertKind.PlaceThreat => $"{Sides.Enemy(alert.Side)} is at {Spot(alert.Spot)}",
        AlertKind.Arrived => $"{Names(alert)} arrived",
        AlertKind.PowerBuilt => $"{Names(alert)} stands. The countdown runs",
        AlertKind.EnemyPower => $"{Sides.Enemy(alert.Side)} has a {Names(alert)}",
        AlertKind.BaseAttacked => $"{Names(alert)} under attack",
        AlertKind.BuildingLost => $"{Names(alert)} lost",
        AlertKind.Ready => $"{Names(alert)} ready. Click to find a place",
        AlertKind.Built => $"{Names(alert)} finished",
        AlertKind.Stopped => $"The sea stopped {Names(alert)}",
        AlertKind.Runs => $"{Names(alert)} {(alert.Count == 1 ? "works" : "work")} again",
        AlertKind.NoPower => "Too little power: half speed, turrets are silent",
        AlertKind.Power => "Enough power again",
        AlertKind.TruckHit => $"Gold truck shot at{Where(alert.Place)}, it drives home",
        AlertKind.NoMoney => "Not enough brine-fire to go on building",
        _ => alert.Text,
    };

    /// <summary>A place to capture has the sign that it has on the ground.</summary>
    public string IconOf(Alert alert) => alert.Spot >= 0 ? PlaceLabels.IconOf(battle.Places[alert.Spot].Kind) : alert.Icon;

    /// <summary>"the Oil Rig", and a fort by its own name.</summary>
    private string Spot(int spot) => battle.Places[spot] is var place && (place.IsFort && !place.Name.StartsWith("Fortress") && !place.Name.StartsWith("City") && !place.Name.StartsWith("Fort ")) ? place.Name : $"the {place.Name}";

    private string Vent(int vent) => battle.Match.World.Map.Vents[vent].Name;

    /// <summary>"3 Halberds", or "5 units" when they are mixed.</summary>
    private string Names(Alert alert)
    {
        if (alert.Types.Count > 1) return $"{alert.Count} {(alert.Types.Keys.All(t => battle.Match.World.Types[t].IsBuilding) ? "buildings" : "units")}";
        string name = battle.Match.World.Types[alert.Types.Keys.First()].Name;
        return alert.Count == 1 ? (alert.Kind == AlertKind.Drowned ? "a " : "") + name : $"{alert.Count} {Many(name)}";
    }

    /// <summary>More than one of them: "Halberds", "Oil Refineries", "Riflemen".</summary>
    public static string Many(string name) =>
        name.EndsWith("men") || name.EndsWith('s') ? name : name.Length > 1 && name.EndsWith('y') && !"aeiou".Contains(name[^2]) ? name[..^1] + "ies" : name + "s";

    private string Where(Vector3 place)
    {
        for (int v = 0; v < battle.Now.Owner.Length; v++) if (battle.Now.Found[v] && Flat(battle.VentPlace(v) - place).Length() < 45) return $" at the {Vent(v)}";
        int cell = Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));
        return BaseAt(cell) is not (>= 0 and var side) ? "" : side == battle.Side ? " at your base" : Sides.Many ? $" at {Sides.Whose(side)} base" : " at the enemy base";
    }

    /// <summary>The team in whose base a cell lies, or -1.</summary>
    private int BaseAt(int cell)
    {
        if (Map.InBase(battle.Side, cell, 4)) return battle.Side;
        for (int side = 0; side < battle.Now.Out.Length; side++) if (!battle.Now.Out[side] && Map.InBase(side, cell, 4)) return side;
        return -1;
    }

    private static Vector3 Flat(Vector3 way) => way with { Y = 0 };
}
