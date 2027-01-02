using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A small plate above each place to capture: what it is and who holds it. When the mouse rests on it, or on the place, a card says what it gives and how to take it.</summary>
public sealed partial class PlaceLabels(Hud hud) : HudPart(hud)
{
    private const float Rest = 0.3f, WideCard = 380, Edge = 14;

    /// <summary>Where the plates stand now, by the number of the place, and the text of the card, for the self-test.</summary>
    public IReadOnlyDictionary<int, (Rect2 Box, string State)> Plates => _plates;
    private readonly Dictionary<int, (Rect2 Box, string State)> _plates = [];
    public string Said { get; private set; } = "";
    private readonly HashSet<int> _quiet = []; // known, and no plate over it now
    private int _restsOn = -1;
    private double _since;

    /// <summary>The sign of each kind, on its plate and on the small map.</summary>
    public static string IconOf(LandmarkKind kind) => kind switch
    {
        LandmarkKind.OilRig => "rig", LandmarkKind.Lighthouse => "lighthouse", LandmarkKind.Hospital => "heart", LandmarkKind.RadioMast => "mast", LandmarkKind.Fortress => "fortress", LandmarkKind.Crane => "crane", _ => "s-hold",
    };

    protected override void Paint(Snapshot now)
    {
        _plates.Clear();
        _quiet.Clear();
        Said = "";
        for (int n = 0; n < now.Places.Length; n++) if (now.Places[n].Found) Plate(now, n);
        int under = _plates.Where(p => !_quiet.Contains(p.Key) && p.Value.Box.HasPoint(Hud.Mouse)).Select(p => p.Key).DefaultIfEmpty(-1).First();
        if (under < 0 && !Battle.PointerOnScreen && Battle is { Placing: < 0, DragBox: null, HoverUnit: < 0, Pointer: { } at }) under = Battle.PlaceAt(at);
        if (under != _restsOn) (_restsOn, _since) = (under, Clock);
        if (under >= 0 && _plates.ContainsKey(under) && Clock - _since > Rest && !Battle.Paused) Card(now, under);
    }

    /// <summary>Whether somebody takes it now, holds it, or nobody.</summary>
    private static string StateOf(PlaceView place) => place.Shut ? T("Closed") : place.Contested ? T("Contested") : place.Taker >= 0 ? place.Taker == Sides.Own ? T("You are taking it") : T($"{Sides.Enemy(place.Taker)} is taking it")
        : place.Holder < 0 ? T("Free") : place.Owner == Battle.Player ? T("Yours") : place.Holder == Sides.Own ? T("Your ally's") : Sides.Many ? Sides.FullName(place.Holder) : T("Enemy");

    private void Plate(Snapshot now, int n)
    {
        PlaceView place = now.Places[n];
        Landmark mark = Battle.Places[n];
        bool changes = place.Taker >= 0 || place.Contested;
        float high = mark.Kind switch { LandmarkKind.Lighthouse or LandmarkKind.RadioMast => 24, LandmarkKind.OilRig => 27, LandmarkKind.Crane => 16, _ => 12 };
        Vector3 foot = Battle.SpotOf(n), top = foot + Vector3.Up * (high + (changes ? 8 : 0));
        if (!Hud.Sight.See(top, out Vector2 at) || !Hud.Sight.See(foot + Vector3.Up * 3, out Vector2 ground)) return;
        if (!new Rect2(Vector2.Zero, Size).HasPoint(ground)) return;
        Color colour = place.Holder < 0 ? Ink : Sides.ColourOf(place.Owner);
        int shown = Sides.Many ? place.Taker >= 0 ? place.Taker : place.Holder : -1;
        string name = T(mark.Name).Caps(), state = StateOf(place);
        bool words = n == _restsOn || Battle.ShowsNames(foot, Match.LandmarkRadius / 1000f);
        if (!words && changes) name = ""; // then the sign and the bar say enough
        float wide = name == "" ? 64 : Math.Max(Wide(name, Kit.Mark, Title), Wide(state, Kit.Mark) + (shown >= 0 ? 18 : 0)) + 46;
        var box = new Rect2(at.X - wide / 2, at.Y - 42, wide, changes ? 50 : 42);
        box.Position = box.Position.Clamp(new Vector2(8, 8), Size - box.Size - new Vector2(8, 8));
        if (Hud.IsUnderPanel(box)) return;
        _plates[n] = (box, state);
        if (!changes && !words) { _quiet.Add(n); return; }
        DrawLine(new Vector2(box.GetCenter().X, box.End.Y), ground, new Color(colour, 0.5f), 2, true);
        Color edge = place.Contested ? Gold : colour;
        Part(this, box, new Color(Dark, 0.82f), new Color(edge, place.Holder < 0 && !place.Contested ? 0.35f : 0.85f), 1.4f);
        // A strip of his colour at the left: a plate of a vent has none.
        if (place.Holder >= 0) DrawRect(new Rect2(box.Position + new Vector2(1, 1), 4, box.Size.Y - 2), colour);
        Icon(this, IconOf(mark.Kind), box.Position + new Vector2(words ? 20 : wide / 2, 20), 24, place.Holder < 0 ? new Color(Ink, 0.75f) : colour);
        Plain(this, box.Position + new Vector2(37, 18), name, Kit.Mark, Ink, font: Title);
        if (shown >= 0) Sides.Draw(this, box.Position + (words ? new Vector2(44, 29.5f) : new Vector2(12, 11)), 5.5f, shown);
        if (words) Plain(this, box.Position + new Vector2(shown >= 0 ? 55 : 37, 35), state, Kit.Mark, place.Contested ? Gold : Quiet);
        if (!changes) return;
        var bar = new Rect2(box.Position.X + 8, box.End.Y - 9, wide - 14, 5);
        DrawRect(bar, new Color(1, 1, 1, 0.14f));
        if (place.Taker >= 0) DrawRect(bar with { Size = new Vector2(bar.Size.X * place.Taken, 5) }, Sides.Colour(place.Taker));
    }

    /// <summary>What a place does for whoever holds it.</summary>
    public static string GivesOf(Battle battle, Landmark mark) => battle.BuildingOf(mark) is { } building ? T(building.Job) : mark.Kind == LandmarkKind.Crane ? T("Lifts your tanks over the water") :
        P(mark.Posts.Length, $"{mark.Posts.Length} gun for the owner. Repairs units inside.", $"{mark.Posts.Length} guns for the owner. Repairs units inside.");

    private void Card(Snapshot now, int n)
    {
        Landmark mark = Battle.Places[n];
        PlaceView place = now.Places[n];
        Rect2 plate = _plates[n].Box;
        string how = place.Holder == Sides.Own ? T("Yours. Enemy soldiers can take it.") : T("Take it with soldiers. Engineers are faster.");
        if (Battle.Replay != null) how = StateOf(place); // nobody can take it
        if (Battle.Replay == null && place.Holder != Sides.Own && !Map.NeverCloses(Mover.Land, mark.Cell)) how += Battle.Tides.Still ? "" : " " + (Map.IsClosed(Mover.Land, mark.Cell, now.Tick) ? T("Only at low water.") : T($"Floods in {Minutes(Map.UntilClosed(Mover.Land, mark.Cell, now.Tick))}."));
        (string Text, Color Colour)[] parts = [(GivesOf(Battle, mark), Ink), (how, Kit.Quiet)];
        Said = $"{T(mark.Name)}. {string.Join(" ", parts.Select(p => p.Text))}";
        float room = WideCard - 2 * Edge, high = 2 * Edge + parts.Sum(p => Tall(p.Text, room, Kit.Small) + 5) - 7;
        float y = plate.Position.Y - high - 6;
        if (y < 8) y = plate.End.Y + 6;
        var box = new Rect2(new Vector2(plate.GetCenter().X - WideCard / 2, y).Clamp(new Vector2(8, 8), Size - new Vector2(WideCard + 8, high + 8)), new Vector2(WideCard, high));
        Box(this, box);
        Turn(this, box);
        float down = box.Position.Y + Edge;
        foreach ((string text, Color colour) in parts)
        {
            Lines(this, new Vector2(box.Position.X + Edge, down + 15), text, room, Kit.Small, colour);
            down += Tall(text, room, Kit.Small) + 5;
        }
    }
}
