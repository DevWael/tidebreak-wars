using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// What the screen remembers of a battle beside the match itself. It goes into a save with all its fields. Each has the
/// name of the field of <see cref="Battle"/> that it comes from: the self-test finds what is missing here by that.
/// </summary>
public sealed class BattleMemory
{
    // The view.
    public Vector3 Focus;
    public Vector3? ZoomTo;
    public float Zoom, WantedZoom, Yaw;
    public Vector3?[] Bookmarks = [];
    // What is chosen.
    public HashSet<int> Selected = [];
    public HashSet<int>?[] Groups = [];
    public int Subgroup;
    public Tab OpenTab;
    /// <summary>The cards of the menu in the order in which they came.</summary>
    public List<int> Came = [];
    // Orders: what the units still have to do, what waits for the next tick, and what waits for the end of the planning.
    public (int Unit, List<Step> Steps)[] Book = [];
    public WaitingOrder[] Orders = [], Planned = [];
    public bool Planning, LetGo;
    public int Steered, OrdersGiven;
    public double LastOrder, LongestWait;
    // The match.
    public int SpeedStep, AtOnce;
    public bool Follows, Greeted;
    public double Clock, Time;
    public Course Course = new(0);
    public Record.Witness Witness = new(0);
    public Chronicle Chronicle = new();
    public int[] Held = [];
    /// <summary>What the enemy commanders have said and seen, the losses of the last minutes too.</summary>
    public TidebreakWars.Commanders.Talk? Talk;
    public double Heard, Narrated;
    /// <summary>What the narrator has said, and when.</summary>
    public TidebreakWars.Commanders.NarratorMemory Narrator = new();
    public AlertsMemory Alerts = new();
    /// <summary>What the people of a mission still want to say.</summary>
    public List<int> Words = [];
    public float[] FieldSeen = [];
    /// <summary>The ships that lie on the floor of the sea.</summary>
    public List<TidebreakWars.Saves.Sunk> Sunken = [];
    // What was said already.
    public bool Warned, TideSaid;
    public HashSet<int>? FirstUnits;

    /// <summary>Whether a battle can use all of this. What it takes as a place in a list has to be in that list, or the match would stop later.</summary>
    public bool Fits(Match match) => Misfit(match) == null;

    /// <summary>The name of the first part that a battle cannot use, for whoever looks for the fault. Null: all of it fits.</summary>
    public string? Misfit(Match match)
    {
        int cells = match.World.Map.Cells, types = match.World.Types.Count, vents = match.World.Map.Vents.Length, cards = match.World.Types.Kinds.Count; // the upgrades stand behind the units
        // Whatever came out of a file can also be missing, whatever its type says.
        if (!(Whole(Focus) && Maybe(ZoomTo) && Distance(Zoom) && Distance(WantedZoom) && float.IsFinite(Yaw))) return $"the view: {Focus}, {ZoomTo}, {Zoom}, {WantedZoom}, {Yaw}"; // no text
        if (!(Bookmarks?.Length == Battle.MostBookmarks && Bookmarks.All(Maybe))) return nameof(Bookmarks);
        if (!Units(Selected)) return nameof(Selected);
        if (!(Groups?.Length == Battle.MostGroups && Groups.All(g => g is null || Units(g)))) return nameof(Groups);
        if (!Within(Subgroup, types)) return $"{nameof(Subgroup)} {Subgroup}";
        if (!Enum.IsDefined(OpenTab)) return $"{nameof(OpenTab)} {OpenTab}";
        if (!(Came != null && Came.All(t => Within(t, cards)))) return $"{nameof(Came)}: {string.Join(' ', Came ?? [])} of {cards}";
        if (!(Book != null && Book.All(b => Within(b.Unit, Snapshot.Capacity) && b.Steps != null))) return nameof(Book);
        foreach (Step? step in Book.SelectMany(b => b.Steps)) if (!Known(step)) return $"{nameof(Book)}: {Name(step?.Order)}, {step?.Cell}"; // no text
        if (!Waits(Orders)) return $"{nameof(Orders)}: {Name(Orders?.FirstOrDefault(o => !Waits([o]))?.Order)}"; // no text
        if (!Waits(Planned)) return $"{nameof(Planned)}: {Name(Planned?.FirstOrDefault(o => !Waits([o]))?.Order)}"; // no text
        if (!(double.IsFinite(LastOrder) && double.IsFinite(LongestWait) && double.IsFinite(Clock) && double.IsFinite(Time) && double.IsFinite(Heard) && double.IsFinite(Narrated))) return nameof(Time);
        if (!Within(SpeedStep, Battle.Speeds.Length)) return nameof(SpeedStep);
        if (!(Course is { Moments: not null } && Course.Count == match.World.Sides && Course.FellAt?.Length == Course.Count && Course.Moments.All(m => m.Worth?.Length == Course.Count && m.Vents?.Length == Course.Count))) return nameof(Course);
        if (Witness == null) return nameof(Witness);
        if (Chronicle is not { Highlights: not null, Prints: not null }) return nameof(Chronicle);
        if (Held?.Length != vents) return nameof(Held);
        if (!TidebreakWars.Commanders.Narrator.Fits(Narrator)) return nameof(Narrator);
        if (!(Talk?.Memory is { Said: not null, At: not null } talk && talk.Said.Count == talk.At.Count && talk.Lines?.Length == match.Setup.Players.Length && talk.First?.Length == talk.Lines.Length && talk.Last?.Length == talk.Lines.Length)) return nameof(Talk);
        if (!(FieldSeen?.Length == (match.HasBases ? match.World.Map.Salvage.Length : 0) && FieldSeen.All(float.IsFinite))) return nameof(FieldSeen);
        if (Sunken == null || Sunken.Count > Breakage.Kept) return $"{nameof(Sunken)}: {Sunken?.Count}"; // no text
        foreach (TidebreakWars.Saves.Sunk? sunk in Sunken)
            if (sunk == null || !(Within(sunk.Type, types) && match.World.Types[sunk.Type].Mover == Mover.Ship && Within(sunk.Player, match.Setup.Players.Length) && Within(sunk.Team, match.World.Sides) && Within(sunk.Unit, Snapshot.Capacity)))
                return $"{nameof(Sunken)}: type {sunk?.Type}, player {sunk?.Player}, team {sunk?.Team}, unit {sunk?.Unit}"; // no text
        if (!(Words != null && Words.All(w => match.MissionPlan is { } mission && Within(w / 1000, mission.Events.Length) && Within(w % 1000, mission.Events[w / 1000].Do.Length) && mission.Events[w / 1000].Do[w % 1000].Say != null))) return nameof(Words);
        if (!(Alerts is { All: not null, Seen: not null } && double.IsFinite(Alerts.Stepped) && double.IsFinite(Alerts.Clock))) return nameof(Alerts);
        foreach (Alert? news in Alerts.All.Append(Alerts.Shown))
            if (!News(news) && (news != null || Alerts.All.Contains(null!)))
                return $"{nameof(Alerts)}: {news?.Kind} \"{news?.Text}\", vent {news?.Vent}, spot {news?.Spot}, types {string.Join(' ', news?.Types?.Keys.AsEnumerable() ?? [])}"; // no text
        return null;

        static string Name(Command? order) => order is null ? "none" : $"{order.Kind}, {order.Units?.Length} units, target {order.Target}, cell {order.Cell} to {order.CellEnd}, type {order.Type}"; // no text
        static bool Within(int number, int count) => number >= 0 && number < count;
        static bool Whole(Vector3 place) => place.IsFinite();
        static bool Maybe(Vector3? place) => place is null || Whole(place.Value);
        static bool Distance(float zoom) => zoom is > 1 and < 5000;
        static bool Units(IEnumerable<int>? units) => units != null && units.All(u => Within(u, Snapshot.Capacity));
        bool Told(Command? order) => order is { Units: not null } && Enum.IsDefined(order.Kind) && order.Target >= -1 && order.Target < Snapshot.Capacity && order.Cell >= -1 && order.Cell < cells && order.CellEnd >= -1 && order.CellEnd < cells
            && order.Type >= -1 && order.Type < cards && (order.Kind == OrderKind.Strike ? order.Units.All(cell => Within(cell, cells)) : Units(order.Units));
        bool Known(Step? step) => step != null && Told(step.Order) && step.Cell >= -1 && step.Cell < cells;
        bool Waits(WaitingOrder[]? orders) => orders != null && orders.All(o => o != null && Told(o.Order) && (o.Step is null || Known(o.Step)));
        bool News(Alert? alert) => alert is { Text: not null, Units: not null, Types: not null } && Enum.IsDefined(alert.Kind) && Whole(alert.Place) && double.IsFinite(alert.Born) && double.IsFinite(alert.Last)
            && alert.Vent >= -1 && alert.Vent < vents && alert.Spot >= -1 && alert.Spot < match.Landmarks.Length && alert.Types.Keys.All(t => Within(t, types)) && (alert.Kind != AlertKind.TideRisk || alert.Types.Count > 0);
    }
}

/// <summary>An order that the match has not got yet, and its place in the <see cref="OrderBook"/> when it has one.</summary>
public sealed class WaitingOrder(Command order, Step? step)
{
    public readonly Command Order = order;
    public readonly Step? Step = step;
}

/// <summary>The news, for a save. The names are those of the fields of <see cref="Game.Alerts"/>.</summary>
public sealed class AlertsMemory
{
    public List<Alert> All = [];
    public HashSet<Mover> Seen = [];
    public Alert? Shown;
    public int Step = -1;
    public double Stepped = -100, Clock;
}

/// <summary>A battle as it comes out of a save, beside its match.</summary>
public sealed record SavedBattle(SaveHead Head, BattleMemory Memory);
