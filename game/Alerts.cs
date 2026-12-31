using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>In order of weight: the first ones matter most.</summary>
public enum AlertKind { Strike, EnemyPower, TideRisk, Capturing, Hacked, Spy, BaseAttacked, Attacked, BuildingLost, Lost, Drowned, TruckHit, VentThreat, VentLost, PlaceThreat, PlaceLost, Harbour, Score, NoPower, NoMoney, Stopped, BridgeLost, AllyOut, WaveComes, VentTaken, PlaceTaken, SideOut, PowerReady, PowerBuilt, VentFound, Ready, Power, Runs, BridgeUp, Captured, Built, Arrived, WaveBeaten }

/// <summary>Something that happened away from the eyes of the player. News of the same kind close by is added to it.</summary>
public sealed class Alert(AlertKind kind, Vector3 place, double born)
{
    public readonly AlertKind Kind = kind;
    public readonly double Born = born;
    public Vector3 Place { get; set; } = place;
    public double Last { get; set; } = born;
    /// <summary>Own units that this is about.</summary>
    public HashSet<int> Units { get; } = [];
    public Dictionary<int, int> Types { get; } = []; // how many of each type of unit
    public int Vent { get; set; } = -1;
    /// <summary>The number of a place to capture, or -1.</summary>
    public int Spot { get; set; } = -1;
    /// <summary>The team that did it, or -1.</summary>
    public int Side { get; set; } = -1;
    /// <summary>It happened in several places, so the text names none.</summary>
    public bool Spread { get; set; }
    public string Text { get; set; } = "";
    /// <summary>The own building that was hit last, and when: the news can also be about those of an ally.</summary>
    public double OwnAt { get; set; } = -1000;
    public int OwnType { get; set; } = -1;
    public Vector3 OwnPlace { get; set; }
    public int Count => Types.Values.Sum();
    public bool Good => Kind >= AlertKind.VentTaken;
    public Color Colour => Kind switch { AlertKind.TideRisk or AlertKind.Drowned or AlertKind.Stopped or AlertKind.BridgeLost => Look.Sea, AlertKind.TruckHit or AlertKind.VentThreat or AlertKind.PlaceThreat or AlertKind.PlaceLost or AlertKind.Harbour or AlertKind.Score or AlertKind.NoPower or AlertKind.NoMoney => Look.Gold, AlertKind.VentTaken or AlertKind.PlaceTaken or AlertKind.SideOut or >= AlertKind.Ready => Look.Good, AlertKind.VentFound => new Color("ffd98a"), _ => Look.Danger };
}

/// <summary>
/// The news of the match, for the rings on the minimap and the Space key. The screen shows no list of them: nobody
/// looks at one in a fight, and the narrator tells what is grave. It only knows what happened to the player's own units and what is told to everybody, so it can never betray a hidden enemy.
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

    /// <summary>What was hit, lost or entered last in the own base, until a few seconds after the last hit. The clock shows its picture, the small map its place, and Space goes there.</summary>
    public Alert? BaseHit
    {
        get
        {
            Alert? found = null;
            foreach (Alert alert in Newest)
                if (!alert.Good && alert.Kind is AlertKind.BaseAttacked or AlertKind.BuildingLost or AlertKind.Capturing && Clock - alert.OwnAt < HitLasts && (found == null || Weight(alert) > Weight(found))) found = alert;
            return found;
        }
    }
    private const double HitLasts = 5;

    /// <summary>It is an own building. As long as the main building is hit, no other one beside it takes its picture.</summary>
    public void Own(Alert alert, int type, Vector3 place)
    {
        bool main = battle.Base is { } own && type == own.Command;
        if (main) _mainHit = Clock;
        alert.OwnAt = Clock;
        if (main || Weight(alert) < 2 || Clock - _mainHit > HitLasts) (alert.OwnType, alert.OwnPlace) = (type, place);
    }
    private double _mainHit = double.NegativeInfinity;

    private int Weight(Alert hit) => hit.Kind == AlertKind.BaseAttacked && battle.Base is { } own && hit.OwnType == own.Command ? 2 : IsGrave(hit) ? 1 : 0;

    /// <summary>What costs most: the main building is hit, or a building is lost.</summary>
    public bool IsGrave(Alert hit) => hit.Kind == AlertKind.BuildingLost || battle.Base is { } own && hit.OwnType == own.Command;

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

    /// <summary>Only the time goes on: in a replay nobody is warned.</summary>
    public void Pass(double clock) => Clock = clock;

    /// <summary>The place of the next older event. After a short rest it starts again at the newest.</summary>
    public Alert? StepBack(double time)
    {
        if (_all.Count == 0) return null;
        _step = time - _stepped > StepPause || Shown == null || !_all.Contains(Shown) ? _all.Count - 1 : (_all.IndexOf(Shown) + _all.Count - 1) % _all.Count;
        _stepped = time;
        return Shown = _all[_step];
    }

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
            bool told = begins && left > 0 && battle.Sounds.Voices.Announce(ship ? ice ? "ice_ship_risk" : "ship_risk" : ice ? "ice_risk" : "tide_risk");
            if (begins && !told) battle.Sounds.Play("alert");
            string who = Names(alert), time = Look.Minutes(left);
            int count = alert.Count;
            alert.Text = left > 0
                ? ship ? ice ? T($"{who} will freeze in in {time}") : T($"{who} will run aground in {time}") : ice ? T($"{who} will break through the ice in {time}") : T($"{who} will drown in {time}")
                : ship ? ice ? P(count, $"{who} is held by the ice", $"{who} are held by the ice") : P(count, $"{who} is aground", $"{who} are aground")
                : ice ? P(count, $"{who} is sinking", $"{who} are sinking") : P(count, $"{who} is drowning", $"{who} are drowning");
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
        AlertKind.Capturing => T($"Enemy engineers are taking {Names(alert)}"),
        AlertKind.Spy => T("A spy in your base"),
        AlertKind.Hacked => T($"{Names(alert)} hacked. Shoot the hacker"),
        AlertKind.Captured => T($"Your engineers took {Names(alert)}"),
        AlertKind.Attacked => Where(alert) switch
        {
            (Near.Vent, var at) => T($"{Names(alert)} under attack at the {at}"), (Near.OwnBase, _) => T($"{Names(alert)} under attack at your base"),
            (Near.OtherBase, var whose) => T($"{Names(alert)} under attack at {whose} base"), (Near.EnemyBase, _) => T($"{Names(alert)} under attack at the enemy base"), _ => T($"{Names(alert)} under attack"),
        },
        AlertKind.Lost => Where(alert) switch
        {
            (Near.Vent, var at) => T($"{Names(alert)} lost at the {at}"), (Near.OwnBase, _) => T($"{Names(alert)} lost at your base"),
            (Near.OtherBase, var whose) => T($"{Names(alert)} lost at {whose} base"), (Near.EnemyBase, _) => T($"{Names(alert)} lost at the enemy base"), _ => T($"{Names(alert)} lost"),
        },
        AlertKind.Drowned => Where(alert) switch
        {
            (Near.Vent, var at) => P(alert.Count, $"The sea took a {Names(alert)} at the {at}", $"The sea took {Names(alert)} at the {at}"),
            (Near.OwnBase, _) => P(alert.Count, $"The sea took a {Names(alert)} at your base", $"The sea took {Names(alert)} at your base"),
            (Near.OtherBase, var whose) => P(alert.Count, $"The sea took a {Names(alert)} at {whose} base", $"The sea took {Names(alert)} at {whose} base"),
            (Near.EnemyBase, _) => P(alert.Count, $"The sea took a {Names(alert)} at the enemy base", $"The sea took {Names(alert)} at the enemy base"),
            _ => P(alert.Count, $"The sea took a {Names(alert)}", $"The sea took {Names(alert)}"),
        },
        AlertKind.VentThreat => T($"{Sides.Enemy(alert.Side)} is at your {Vent(alert.Vent)}"),
        AlertKind.VentLost => T($"{Sides.Enemy(alert.Side)} took the {Vent(alert.Vent)}"),
        AlertKind.VentFound => battle.Now.Owner[alert.Vent] is >= 0 and var holder && holder != battle.Side ? T($"You found the {Vent(alert.Vent)}, {Sides.TheEnemy(holder)} holds it") : T($"You found the {Vent(alert.Vent)}"),
        AlertKind.VentTaken => T($"You hold the {Vent(alert.Vent)}"),
        AlertKind.PlaceTaken => alert.Side == battle.Side && battle.Now.Places[alert.Spot].Owner != Battle.Player ? T($"Your ally holds {Spot(alert.Spot)}") : T($"You hold {Spot(alert.Spot)}"),
        AlertKind.PlaceLost => T($"{Sides.Enemy(alert.Side)} took {Spot(alert.Spot)}"),
        AlertKind.PlaceThreat => T($"{Sides.Enemy(alert.Side)} is at {Spot(alert.Spot)}"),
        AlertKind.Arrived => T($"{Names(alert)} arrived"),
        AlertKind.PowerBuilt => T($"{Names(alert)} finished"),
        AlertKind.EnemyPower => T($"{Sides.Enemy(alert.Side)} has a {Names(alert)}"),
        AlertKind.BaseAttacked => T($"{Names(alert)} under attack"),
        AlertKind.BuildingLost => T($"{Names(alert)} lost"),
        AlertKind.Ready => T($"{Names(alert)} ready to place"),
        AlertKind.Built => T($"{Names(alert)} finished"),
        AlertKind.Stopped => T($"The sea stopped {Names(alert)}"),
        AlertKind.Runs => P(alert.Count, $"{Names(alert)} works again", $"{Names(alert)} work again"),
        AlertKind.NoPower => T("Not enough power"),
        AlertKind.Power => T("Power is back"),
        AlertKind.TruckHit => Where(alert) switch
        {
            (Near.Vent, var at) => T($"Gold truck attacked at the {at}"), (Near.OwnBase, _) => T("Gold truck attacked at your base"),
            (Near.OtherBase, var whose) => T($"Gold truck attacked at {whose} base"), (Near.EnemyBase, _) => T("Gold truck attacked at the enemy base"), _ => T("Gold truck attacked"),
        },
        AlertKind.NoMoney => T("Not enough money"),
        _ => alert.Text,
    };

    /// <summary>"the Oil Rig", and a fort by its own name. Other languages get only the name.</summary>
    private string Spot(int spot) => battle.Places[spot] is var place && (!Language.IsEnglish || place.IsFort && !place.Name.StartsWith("Fortress") && !place.Name.StartsWith("City") && !place.Name.StartsWith("Fort ")) ? place.Name : $"the {place.Name}"; // no text

    private string Vent(int vent) => battle.Match.World.Map.Vents[vent].Name;

    /// <summary>"3 Halberds", or "5 units" when they are mixed.</summary>
    private string Names(Alert alert)
    {
        if (alert.Types.Count > 1) return alert.Types.Keys.All(t => battle.Match.World.Types[t].IsBuilding) ? P(alert.Count, $"{alert.Count} building", $"{alert.Count} buildings") : P(alert.Count, $"{alert.Count} unit", $"{alert.Count} units");
        return Several(alert.Count, battle.Match.World.Types[alert.Types.Keys.First()].Name);
    }

    /// <summary>One or more units of a type: "Halberd", "3 Halberds". A name in another language has no plural that the game could make, so there the number stands behind it.</summary>
    public static string Several(int count, string name) => count == 1 ? T(name) : Language.IsEnglish ? $"{count} {Many(name)}" : $"{T(name)} {Language.Apart($"×{count}")}";

    /// <summary>More than one of them: "Halberds", "Oil Refineries", "Riflemen".</summary>
    private static string Many(string name) =>
        name.EndsWith("men") || name.EndsWith('s') ? name : name.Length > 1 && name.EndsWith('y') && !"aeiou".Contains(name[^2]) ? name[..^1] + "ies" : name + "s";

    private enum Near { Nothing, Vent, OwnBase, OtherBase, EnemyBase }

    /// <summary>What is close to it: a vent with its name, or a base and whose it is. Nothing when it happened in several places.</summary>
    private (Near Near, string Name) Where(Alert alert)
    {
        if (alert.Spread && alert.Kind == AlertKind.Lost) return (Near.Nothing, "");
        Vector3 place = alert.Place;
        for (int v = 0; v < battle.Now.Owner.Length; v++) if (battle.Now.Found[v] && Flat(battle.VentPlace(v) - place).Length() < 45) return (Near.Vent, Vent(v));
        int cell = Map.CellAt((int)(place.X * 1000), (int)(place.Z * 1000));
        return BaseAt(cell) is not (>= 0 and var side) ? (Near.Nothing, "") : side == battle.Side ? (Near.OwnBase, "") : Sides.Many ? (Near.OtherBase, Sides.Whose(side)) : (Near.EnemyBase, "");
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
