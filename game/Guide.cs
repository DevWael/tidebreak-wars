using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Leads a new player from the first power plant to the first tank: one hint at a time, with a light around what to click.
/// It asks the rules what is missing for a tank, so it stays right when prices, needs or the start of a match change, and it
/// skips what the player has done already. After the first tank it switches itself off for good.
/// </summary>
public sealed partial class Guide(Hud hud) : HudPart(hud)
{
    private const int WideCard = 430;
    private const double TideStays = 14, ByeStays = 7;

    /// <param name="Picture">The type whose picture in the build menu is meant, or -1.</param>
    /// <param name="Place">A place on the map, for example a vent.</param>
    private sealed record Hint(string Title, string Text, int Picture = -1, Vector3? Place = null);

    private Hint? _hint;
    private double _asked = -1, _tideUntil = -1, _byeUntil = -1;
    private bool _tideSaid;
    private HashSet<int>? _start;

    public float Bottom { get; private set; }
    /// <summary>What it says now, for the self-test.</summary>
    public int Picture => _hint?.Picture ?? -1;
    public Vector3? Place => _hint?.Place;
    public string Said => _hint == null ? "" : $"{_hint.Title}: {_hint.Text}";

    protected override void Paint(Snapshot now)
    {
        Bottom = 0;
        if (Battle.Base is not { } own || !Settings.Has(Habit.Hints) && Clock > _byeUntil) { _hint = null; return; }
        if (Clock - _asked > 0.25) { _asked = Clock; _hint = Think(now, own); }
        if (_hint is not { } hint || Battle.Aiming >= 0) return; // one thing at a time
        float high = Letters.GetMultilineStringSize(hint.Text, HorizontalAlignment.Left, WideCard - 44, 18).Y + 54;
        var box = new Rect2(16, Hud.Part<ResourcePanel>().Bottom + 6, WideCard, high);
        Bottom = box.End.Y;
        Box(this, box);
        Area(box);
        DrawRect(new Rect2(box.Position + new Vector2(6, 14), 4, high - 28), Gold);
        Plain(this, box.Position + new Vector2(22, 31), hint.Title.ToUpper(), 21, Gold, font: Title);
        DrawMultilineString(Letters, box.Position + new Vector2(22, 54), hint.Text, HorizontalAlignment.Left, WideCard - 44, 18, -1, Ink);
        var end = new Rect2(box.End.X - 36, box.Position.Y + 10, 24, 24);
        Icon(this, "lost", end.GetCenter(), 13, Hovers(end) ? Ink : Quiet);
        Button(end, _ => Settings.Set(Habit.Hints, false), new Tip("No more hints", "They come back in Settings, Controls."));
        if (Clock < _byeUntil || Clock < _tideUntil) return;
        if (hint.Picture >= 0) Light(hint.Picture);
        if (hint.Place is { } place) Light(place);
    }

    private Hint? Think(Snapshot now, BaseView own)
    {
        if (Clock < _byeUntil) return _hint;
        Catalogue types = Battle.Match.World.Types;
        // The first water is worth more than the next building.
        if (!_tideSaid && Tide.Phase(now.Tick) == TidePhase.Rising) { _tideSaid = true; _tideUntil = Clock + TideStays; }
        if (Clock < _tideUntil) return new Hint("The sea comes back", $"Select the tanks on the sand and press {Keys.Name(Act.Retreat)}: they drive to safe ground. The others drown.");

        int tank = own.Offers(Tab.Vehicles).FirstOrDefault(t => types[t].Role == Role.Tank, -1); // the tank of his union or his country
        if (tank < 0) return null;
        // Some units are there from the start. The first one that the player made counts.
        _start ??= [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Player[i] == Battle.Player).Select(i => now.Id[i])];
        if (Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Player[i] == Battle.Player && now.Type[i] == tank && !_start.Contains(now.Id[i])))
        {
            Settings.Set(Habit.Hints, false);
            _byeUntil = Clock + ByeStays;
            return new Hint("Your first tank", "You know the way now. Watch the tide clock, find the enemy and destroy what makes his units. Good luck!");
        }
        // What is finished wants a place before anything else is ordered.
        if (own.Jobs.FirstOrDefault(j => j.State == JobState.Ready && types[j.Type].IsBuilding, new JobView(-1, -1, default, 0, 0)) is { Type: >= 0 } done && !(types[done.Type].OnVent && !Enumerable.Range(0, now.Owner.Length).Any(v => now.Owner[v] == Battle.Player))) return Get(own, types, done.Type, "");
        // Money comes right after power, before the rest of the way.
        int extractor = own.Offers(Tab.Structures).FirstOrDefault(t => types[t].OnVent, -1), next = Next(own, types, tank, 0);
        bool power = types[next].Power > 0;
        if (!power && extractor >= 0 && !Has(now, t => t == extractor) && own.Lack[extractor] == Lack.None) return Earn(now, own, types, extractor);
        return Get(own, types, next, power ? "Everything needs power." : next == tank ? "Page " + Keys.Name(Act.Vehicles) + " of the build menu. It needs dry ground, so watch the tide clock." : types[next].Makes.Any(t => !types[t].IsBuilding) ? "It makes your units." : $"Without it there is no {types[tank].Name}.");
    }

    private static bool Has(Snapshot now, Func<int, bool> wanted) => Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Player[i] == Battle.Player && wanted(now.Type[i]));

    /// <summary>What to get first on the way to a type: the type itself, or the building that is missing for it.</summary>
    private static int Next(BaseView own, Catalogue types, int type, int depth)
    {
        if (depth > 8 || own.Jobs.Any(j => j.Type == type)) return type;
        return own.Lack[type] switch
        {
            Lack.NoMaker when types[type].MadeBy.Length > 0 && types[type].MadeBy[0] != type => Next(own, types, types[type].MadeBy[0], depth + 1),
            Lack.NeedsBuilding when own.Missing[type] >= 0 && own.Missing[type] != type => Next(own, types, own.Missing[type], depth + 1),
            _ => type,
        };
    }

    private Hint Get(BaseView own, Catalogue types, int type, string why)
    {
        string name = types[type].Name;
        JobView job = own.Jobs.FirstOrDefault(j => j.Type == type, new JobView(-1, -1, default, 0, 0));
        if (Battle.Placing == type) return new Hint($"A place for the {name}", types[type].OnVent ? "Click a vent that you hold." : "A green outline stays dry at every tide. Click to build. When it is red, the text at the mouse says why.");
        if (job.Type >= 0 && job.State == JobState.Ready) return new Hint($"The {name} is ready", types[type].OnVent ? FreeVent() is null ? "First take a vent that has no extractor yet: stand on it for 6 seconds." : "Click its picture again, then the vent with the arrow. The small map shows it too." : "Click its picture again, then click the ground near your base.", type, types[type].OnVent ? FreeVent() : null);
        if (job.Type >= 0) return new Hint($"The {name} is being made", job.State == JobState.NoMoney ? "There is not enough brine-fire. The work goes on when money comes in." : $"Ready in {Minutes(job.TicksLeft + Tide.TicksPerSecond - 1)}. Meanwhile send your hovercraft out: {Keys.Name(Act.Army)} selects them, a right-click sends them.");
        // Advice that cannot be followed now says what to wait for.
        if (Battle.Base!.Money < own.Price[type]) return new Hint($"Save for the {name}", $"It costs {own.Price[type]:N0} brine-fire." + (own.Income > 0 ? $" At this income you have enough in {Minutes((own.Price[type] - own.Money) * 60 / own.Income * Tide.TicksPerSecond + Tide.TicksPerSecond)}." : " You earn it with a vent."));
        if (types[type].Mover == Mover.Land && Tide.Phase(Battle.Now.Tick) is TidePhase.Flood or TidePhase.Falling && Tide.Phase(Battle.Now.Tick + types[type].BuildTicks) != TidePhase.Ebb && types[type].Mover == Mover.Land)
            return new Hint($"Order a {name} soon", $"It drives over the flats when they are dry. The next Ebb begins in {Minutes(Tide.TicksUntil(TidePhase.Ebb, Battle.Now.Tick))}.", type);
        return new Hint($"Order {("AEIOU".Contains(name[0]) ? "an" : "a")} {name}", $"{why} Click its picture in the build menu.", type);
    }

    /// <summary>The nearest vent that the player holds and that has no extractor.</summary>
    private Vector3? FreeVent()
    {
        Snapshot now = Battle.Now;
        Vector3[] free = [.. Enumerable.Range(0, now.Owner.Length).Where(v => now.Owner[v] == Battle.Player).Select(Battle.VentPlace).Where(p => !Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Kind[i] == Mover.Fixed && (now.Place[i] - p).Length() < 12))];
        return free.Length == 0 ? null : free.MinBy(p => p.DistanceSquaredTo(Battle.HomePlace));
    }

    private Hint Earn(Snapshot now, BaseView own, Catalogue types, int extractor)
    {
        bool started = own.Jobs.Any(j => j.Type == extractor);
        int[] found = [.. Enumerable.Range(0, now.Found.Length).Where(v => now.Found[v])];
        if (found.Any(v => now.Owner[v] == Battle.Player)) return Get(own, types, extractor, "It earns the money for everything else.");
        if (started && !own.Jobs.Any(j => j.Type == extractor && j.State == JobState.Ready)) return Get(own, types, extractor, "");
        Vector3 home = Battle.HomePlace;
        Vector3? near = found.Length == 0 ? null : found.Select(Battle.VentPlace).MinBy(p => p.DistanceSquaredTo(home));
        return new Hint("Take a vent", near == null ? "Send units out to find one. They glow in the sand around your base." : $"Vents pay for everything. Press {Keys.Name(Act.Army)} for all units, then right-click the glowing vent and stay there for a moment.", Place: near);
    }

    // ---- The light ----

    /// <summary>A light around a picture of the build menu, or around the page on which it is.</summary>
    private void Light(int type)
    {
        BuildMenu menu = Hud.Part<BuildMenu>();
        Tab page = Battle.Match.World.Types[type].Tab;
        Rect2 box = page == Battle.OpenTab ? menu.Pictures.GetValueOrDefault(type) : menu.PageBox(page);
        if (box.Size == Vector2.Zero) return;
        float beat = (float)(Clock % 1.1 / 1.1);
        DrawRect(box, new Color(Gold, 0.95f), false, 3);
        DrawRect(box.Grow(beat * 12), new Color(Gold, 0.8f * (1 - beat)), false, 3);
        // An arrow from the left, where the menu does not cover it.
        Vector2 tip = new(Hud.MapFrame.Position.X - 6 - 8 * Mathf.Sin((float)Clock * 5), box.GetCenter().Y);
        DrawColoredPolygon([tip, tip + new Vector2(-26, -15), tip + new Vector2(-19, 0), tip + new Vector2(-26, 15)], Gold);
    }

    private void Light(Vector3 place)
    {
        if (Battle.Camera.IsPositionBehind(place)) return;
        Vector2 at = Battle.Camera.UnprojectPosition(place) - new Vector2(0, 62 + 9 * Mathf.Sin((float)Clock * 5));
        DrawColoredPolygon([at, at + new Vector2(-15, -26), at + new Vector2(0, -19), at + new Vector2(15, -26)], Gold);
        Vector2 map = Hud.MapBox.Position + new Vector2(place.X / (Map.Width * 2), place.Z / (Map.Height * 2)) * Hud.MapBox.Size;
        DrawArc(map, 12 + 6 * Mathf.Sin((float)Clock * 5), 0, Mathf.Tau, 28, Gold, 2.5f, true);
    }
}
