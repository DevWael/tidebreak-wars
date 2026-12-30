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

    /// <summary>What of it does not fit, for the log: a save that cannot be loaded has to say why.</summary>
    public string? Misfit(Match match)
    {
        int cells = match.World.Map.Cells, types = match.World.Types.Count, vents = match.World.Map.Vents.Length;
        int kinds = match.World.Types.Kinds.Count; // the upgrades stand behind the units: they have cards, can be ordered and are in the news
        // Whatever came out of a file can also be missing, whatever its type says.
        if (!(Whole(Focus) && Maybe(ZoomTo) && Distance(Zoom) && Distance(WantedZoom) && float.IsFinite(Yaw) && Bookmarks?.Length == Battle.MostBookmarks && Bookmarks.All(Maybe))) return "the view"; // no text
        if (!Units(Selected)) return $"what was selected ({(Selected == null ? "none" : string.Join(" ", Selected))})"; // no text
        if (!(Groups?.Length == Battle.MostGroups && Groups.All(g => g is null || Units(g)))) return "the groups"; // no text
        if (!Within(Subgroup, types)) return $"the leading type ({Subgroup})"; // no text
        if (!Enum.IsDefined(OpenTab)) return $"the open page ({OpenTab})"; // no text
        if (!(Came != null && Came.All(t => Within(t, kinds)))) return $"the cards ({(Came == null ? "none" : string.Join(" ", Came))})"; // no text
        if (!(Book != null && Book.All(b => Within(b.Unit, Snapshot.Capacity) && b.Steps != null && b.Steps.All(Known)) && Waits(Orders) && Waits(Planned))) return "the book of orders"; // no text
        if (!(double.IsFinite(LastOrder) && double.IsFinite(LongestWait) && double.IsFinite(Clock) && double.IsFinite(Time) && Within(SpeedStep, Battle.Speeds.Length))) return "the clocks"; // no text
        if (!(Course is { Moments: not null } && Course.Count == match.World.Sides && Course.FellAt?.Length == Course.Count && Course.Moments.All(m => m.Worth?.Length == Course.Count && m.Vents?.Length == Course.Count) && Witness != null && Chronicle is { Highlights: not null, Prints: not null } && Held?.Length == vents && double.IsFinite(Heard) && double.IsFinite(Narrated) && TidebreakWars.Commanders.Narrator.Fits(Narrator))) return "the course"; // no text
        if (!(Talk?.Memory is { Said: not null, At: not null } talk && talk.Said.Count == talk.At.Count && talk.Lines?.Length == match.Setup.Players.Length && talk.First?.Length == talk.Lines.Length && talk.Last?.Length == talk.Lines.Length && FieldSeen?.Length == (match.HasBases ? match.World.Map.Salvage.Length : 0) && FieldSeen.All(float.IsFinite))) return "the talk"; // no text
        if (!(Sunken != null && Sunken.Count <= Breakage.Kept && Sunken.All(s => s != null && Within(s.Type, types) && match.World.Types[s.Type].Mover == Mover.Ship && Within(s.Player, match.Setup.Players.Length) && Within(s.Team, match.World.Sides) && Within(s.Unit, Snapshot.Capacity)))) return "the wrecks of ships"; // no text
        if (!(Words != null && Words.All(w => match.MissionPlan is { } mission && Within(w / 1000, mission.Events.Length) && Within(w % 1000, mission.Events[w / 1000].Do.Length) && mission.Events[w / 1000].Do[w % 1000].Say != null))) return "the words of a mission"; // no text
        if (!(Alerts is { All: not null, Seen: not null } && Alerts.All.All(News) && (Alerts.Shown is null || News(Alerts.Shown)) && double.IsFinite(Alerts.Stepped) && double.IsFinite(Alerts.Clock))) return "the news"; // no text
        return null;

        static bool Within(int number, int count) => number >= 0 && number < count;
        static bool Whole(Vector3 place) => place.IsFinite();
        static bool Maybe(Vector3? place) => place is null || Whole(place.Value);
        static bool Distance(float zoom) => zoom is > 1 and < 5000;
        static bool Units(IEnumerable<int>? units) => units != null && units.All(u => Within(u, Snapshot.Capacity));
        bool Told(Command? order) => order is { Units: not null } && Enum.IsDefined(order.Kind) && order.Target >= -1 && order.Target < Snapshot.Capacity && order.Cell >= -1 && order.Cell < cells && order.CellEnd >= -1 && order.CellEnd < cells
            && order.Type >= -1 && order.Type < kinds && (order.Kind == OrderKind.Strike ? order.Units.All(cell => Within(cell, cells)) : Units(order.Units));
        bool Known(Step? step) => step != null && Told(step.Order) && step.Cell >= -1 && step.Cell < cells;
        bool Waits(WaitingOrder[]? orders) => orders != null && orders.All(o => o != null && Told(o.Order) && (o.Step is null || Known(o.Step)));
        bool News(Alert? alert) => alert is { Text: not null, Units: not null, Types: not null } && Enum.IsDefined(alert.Kind) && Whole(alert.Place) && double.IsFinite(alert.Born) && double.IsFinite(alert.Last)
            && alert.Vent >= -1 && alert.Vent < vents && alert.Spot >= -1 && alert.Spot < match.Landmarks.Length && alert.Types.Keys.All(t => Within(t, kinds)) && (alert.Kind != AlertKind.TideRisk || alert.Types.Count > 0);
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
