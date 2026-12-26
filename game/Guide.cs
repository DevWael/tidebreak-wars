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

    public float Bottom { get; private set; }
    /// <summary>What it says now, for the self-test.</summary>
    public int Picture => _hint?.Picture ?? -1;
    public Vector3? Place => _hint?.Place;
    public string Said => _hint == null ? "" : $"{_hint.Title}: {_hint.Text}";

    /// <summary>It begins below the panel of the teams, or that of the waves.</summary>
    private float Above => Sides.Many ? Hud.Part<ScorePanel>().Bottom + 6 : Hud.Part<WavePanel>().Bottom is > 0 and var waves ? waves + 6 : 12;

    protected override void Paint(Snapshot now)
    {
        (Bottom, Rebuild) = (0, null);
        if (Battle.Base is { LacksCommand: true } lost && now.Winner < 0) { _hint = null; PaintRebuild(lost); return; }
        if (Battle.Base is not { } own || !Settings.Has(Habit.Hints) && Clock > _byeUntil) { _hint = null; return; }
        if (Clock - _asked > 0.25) { _asked = Clock; _hint = Think(now, own); }
        if (_hint is not { } hint || Battle.Aiming >= 0) return; // one thing at a time
        float high = Letters.GetMultilineStringSize(hint.Text, HorizontalAlignment.Left, WideCard - 44, 18).Y + 54;
        var box = new Rect2(16, Above, WideCard, high);
        Bottom = box.End.Y;
        Box(this, box);
        Area(box);
        DrawRect(new Rect2(box.Position + new Vector2(6, 14), 4, high - 28), Gold);
        Plain(this, box.Position + new Vector2(22, 31), hint.Title.ToUpper(), 21, Gold, font: Title);
        DrawMultilineString(Letters, box.Position + new Vector2(22, 54), hint.Text, HorizontalAlignment.Left, WideCard - 44, 18, -1, Ink);
        var end = new Rect2(box.End.X - 36, box.Position.Y + 10, 24, 24);
        Icon(this, "lost", end.GetCenter(), 13, Hovers(end) ? Ink : Quiet);
        Button(end, _ => Settings.Set(Habit.Hints, false), new Tip("No more hints", "They come back in Settings, Gameplay."));
        if (Clock < _byeUntil || Clock < _tideUntil) return;
        if (hint.Picture >= 0) Light(hint.Picture);
        if (hint.Place is { } place) Light(place);
    }

    /// <summary>The button for a new command structure while there is none, for the self-test.</summary>
    public Rect2? Rebuild { get; private set; }

    /// <summary>
    /// The last command structure is gone. This is no hint for beginners: it stays until a new one stands, and one click on
    /// it does what comes next, whatever page of the build menu is open.
    /// </summary>
    private void PaintRebuild(BaseView own)
    {
        Catalogue types = Battle.Match.World.Types;
        UnitType command = types[own.Command];
        JobView job = own.Jobs.FirstOrDefault(j => j.Type == own.Command, new JobView(-1, -1, default, 0, 0));
        bool ordered = job.Type >= 0 || Battle.Waiting(own.Command) > 0, ready = job.Type >= 0 && job.State == JobState.Ready, placing = Battle.Placing == own.Command, poor = job.Type >= 0 && job.State == JobState.NoMoney;
        string maker = own.Maker[own.Command] is >= 0 and var slot ? types[Battle.Now.Type[slot]].Name : "other building";
        const string more = "Salvage, extractors and buildings that you sell bring more.";
        string text = placing ? "Click level ground near your buildings. The old place is good. When it is red, the text at the mouse says why." : ready ? "It is finished. Find a place for it near any of your buildings."
            : poor ? $"The work waits for brine-fire, and your units wait for it too. {more}" : job.Type >= 0 && job.State == JobState.Waiting ? "The sea or a hacker has stopped the building that makes it. The work goes on when that is over." : ordered ? "A new one is on its way. If the building that makes it falls, another one goes on."
            : $"Without it you can build no other buildings. Your {maker} can make a new one." + (own.Money < own.Price[own.Command] ? $" The work goes on as money comes in. {more}" : "");
        float high = Letters.GetMultilineStringSize(text, HorizontalAlignment.Left, WideCard - 44, 18).Y + 124;
        var box = new Rect2(16, Above, WideCard, high);
        Bottom = box.End.Y;
        Box(this, box);
        Area(box);
        DrawRect(new Rect2(box.Position + new Vector2(6, 14), 4, high - 28), Danger);
        Plain(this, box.Position + new Vector2(22, 31), $"{command.Name} lost".ToUpper(), 21, Bad, font: Title);
        DrawMultilineString(Letters, box.Position + new Vector2(22, 54), text, HorizontalAlignment.Left, WideCard - 44, 18, -1, Ink);

        var key = new Rect2(box.Position.X + 22, box.End.Y - 72, WideCard - 44, 60);
        bool waits = ordered && !ready;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
        Color edge = ready ? Good : poor ? Gold : waits ? Sea : Gold;
        Part(this, key, waits ? new Color("12252f") : Dark.Lerp(edge, 0.22f + 0.10f * beat), Hovers(key) ? Ink : edge, waits ? 1.2f : 2);
        Photo(this, command, new Rect2(key.Position + new Vector2(4, 4), 76, 52), Colors.White);
        float x = key.Position.X + 92;
        Plain(this, new Vector2(x, key.Position.Y + 26), placing ? "FIND A PLACE" : ready ? "PLACE IT" : waits ? "BEING BUILT" : "BUILD A NEW ONE", 21, waits ? Ink : edge, font: Title);
        if (waits)
        {
            Plain(this, new Vector2(key.End.X - 12, key.Position.Y + 26), job.Type < 0 ? "ORDERED" : BuildMenu.StateOf(job), 19, poor ? Gold : Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, key.Position.Y + 38, key.End.X - x - 12, 8), Math.Max(0, job.Share), poor ? Gold : Sea);
        }
        else Plain(this, new Vector2(x, key.Position.Y + 48), placing ? "Click the ground" : ready ? "Click, then click the ground" : $"{own.Price[own.Command]:N0} brine-fire, {Minutes(Math.Max(0, own.Ticks[own.Command]) + Tide.TicksPerSecond - 1)}", 17, own.Money < own.Price[own.Command] && !ready ? Bad : Ink, font: Strong);
        Button(key, press => { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(own.Command); else if (ready || !ordered) Battle.Build(own.Command); }, new Tip(command.Name, waits ? "A right-click cancels it and pays back." : "One click does what comes next. It is also the first picture of the build menu."));
        Rebuild = key;
    }

    private Hint? Think(Snapshot now, BaseView own)
    {
        if (Clock < _byeUntil) return _hint;
        Catalogue types = Battle.Match.World.Types;
        // The first water is worth more than the next building.
        if (!Battle.TideSaid && Battle.Tides.Phase(now.Tick) == TidePhase.Rising && Hud.Part<TideClock>().Endangered > 0) { Battle.TideSaid = true; _tideUntil = Clock + TideStays; }
        if (Clock < _tideUntil) return new Hint("The sea comes back", $"Select the tanks on the sand and press {Keys.Name(Act.Retreat)}: they drive to safe ground. The others drown.");

        int tank = own.Offers(Tab.Vehicles).FirstOrDefault(t => types[t].Role == Role.Tank, -1); // the tank of his union or his country
        if (tank < 0) return null;
        // Some units are there from the start. The first one that the player made counts.
        Battle.FirstUnits ??= [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Player[i] == Battle.Player).Select(i => now.Id[i])];
        if (Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Player[i] == Battle.Player && now.Type[i] == tank && !Battle.FirstUnits.Contains(now.Id[i])))
        {
            Settings.Set(Habit.Hints, false);
            _byeUntil = Clock + ByeStays;
            return new Hint("Your first tank", now.Wave != null ? "You know the way now. Keep the factory busy, and stand where the arrows on the small map point. Good luck!" : $"You know the way now. {(Battle.Tides.Still ? "Find" : "Watch the tide clock, find")} the enemy and destroy what makes his units. Good luck!");
        }
        // What is finished wants a place before anything else is ordered.
        if (own.Jobs.FirstOrDefault(j => j.State == JobState.Ready && types[j.Type].IsBuilding, new JobView(-1, -1, default, 0, 0)) is { Type: >= 0 } done && !(types[done.Type].OnVent && !Enumerable.Range(0, now.Owner.Length).Any(v => now.Owner[v] == Battle.Player))) return Get(own, types, done.Type, "");
        // Money comes right after power, before the rest of the way.
        int extractor = own.Offers(Tab.Structures).FirstOrDefault(t => types[t].OnVent, -1), next = Next(own, types, tank, 0);
        bool power = types[next].Power > 0;
        // Gold lies beside every base, so it comes before the first vent: nobody has to fight for it.
        int refinery = Battle.Match.HasGold ? own.Offers(Tab.Structures).FirstOrDefault(t => types[t].Role == Role.GoldRefinery, -1) : -1;
        if (!power && refinery >= 0 && !Has(now, t => t == refinery) && own.Lack[refinery] == Lack.None)
        {
            Hint gold = Get(own, types, refinery, "It brings a truck that fetches gold by itself: your first money.");
            return Battle.Placing == refinery || own.Jobs.Any(j => j.Type == refinery && j.State == JobState.Ready) ? gold with { Text = Battle.Placing == refinery ? "The nearer to the gold, the more it earns. Click to build. When it is red, the text at the mouse says why." : "Click its picture again, then click the ground between your base and the gold.", Place = NearestGold() } : gold;
        }
        if (!power && !own.Unlimited && extractor >= 0 && !Has(now, t => t == extractor) && own.Lack[extractor] == Lack.None) return Earn(now, own, types, extractor);
        return Get(own, types, next, power ? "Everything needs power." : next == tank ? "Page " + Keys.Name(Act.Vehicles) + " of the build menu. " + (!Battle.Tides.Still ? "It crosses the flats while they are dry." : Battle.Tides.Speed == SeaSpeed.LowWater ? "It crosses the flats: they stay dry." : "In this match it guards the high ground, ships and hovercraft attack.") : types[next].Makes.Any(t => !types[t].IsBuilding) ? "It makes your units." : $"Without it there is no {types[tank].Name}.");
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
        if (Battle.Placing == type) return new Hint($"A place for the {name}", types[type].OnVent ? "Click a vent that you hold." : (Battle.Tides.Still ? "A green outline is dry ground." : "A green outline stays dry at every tide.") + " Click to build. When it is red, the text at the mouse says why.");
        if (job.Type >= 0 && job.State == JobState.Ready) return new Hint($"The {name} is ready", types[type].OnVent ? FreeVent() is null ? "First take a vent that has no extractor yet: stand on it for 6 seconds." : $"Click its picture again, then the {VentAt(FreeVent()!.Value)} on the ground or on the small map." : "Click its picture again, then click the ground near your base.", type, types[type].OnVent ? FreeVent() : null);
        if (job.Type >= 0) return new Hint($"The {name} is being made", job.State == JobState.NoMoney ? "There is not enough brine-fire. The work goes on when money comes in." : $"Ready in {Minutes(job.TicksLeft + Tide.TicksPerSecond - 1)}. Meanwhile send your hovercraft out: {Keys.Name(Act.Army)} selects them, a right-click sends them.");
        // Advice that cannot be followed now says what to wait for.
        if (Battle.Base!.Money < own.Price[type]) return new Hint($"Save for the {name}", $"It costs {own.Price[type]:N0} brine-fire." + (own.Income > 0 ? $" At this income you have enough in {Minutes((own.Price[type] - own.Money) * 60 / own.Income * Tide.TicksPerSecond + Tide.TicksPerSecond)}." : (Battle.Match.HasGold ? " A vent, gold or oil earns it." : " You earn it with a vent.")) + (types[type].Mover == Mover.Land && !Battle.Tides.Still && Battle.Tides.Phase(Battle.Now.Tick) != TidePhase.Ebb ? $" It can cross at the next Ebb, in {Minutes(Battle.Tides.TicksUntil(TidePhase.Ebb, Battle.Now.Tick) + Tide.TicksPerSecond - 1)}." : ""));
        if (types[type].Mover == Mover.Land && !Battle.Tides.Still && Battle.Tides.Phase(Battle.Now.Tick) is not TidePhase.Ebb && Battle.Tides.Phase(Battle.Now.Tick + types[type].BuildTicks) != TidePhase.Ebb)
            return new Hint($"A {name} for the next Ebb", $"Order it now and keep it on high ground. The flats are dry again in {Minutes(Battle.Tides.TicksUntil(TidePhase.Ebb, Battle.Now.Tick) + Tide.TicksPerSecond - 1)}: then it can cross.", type);
        return new Hint($"Order {("AEIOU".Contains(name[0]) ? "an" : "a")} {name}", $"{why} Click its picture in the build menu.", type);
    }

    private Vector3? NearestGold()
    {
        Vector3 home = Battle.HomePlace;
        Vector3[] fields = [.. Battle.Match.Gold.Where(g => Battle.Now.Knows(g.Cell)).Select(g => new Vector3(g.X / 1000f, home.Y, g.Y / 1000f))];
        return fields.Length == 0 ? null : fields.MinBy(p => p.DistanceSquaredTo(home));
    }

    /// <summary>The nearest vent that the player holds and that has no extractor.</summary>
    private Vector3? FreeVent()
    {
        Snapshot now = Battle.Now;
        Vector3[] free = [.. Enumerable.Range(0, now.Owner.Length).Where(v => now.Owner[v] == Battle.Player).Select(Battle.VentPlace).Where(p => !Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Kind[i] == Mover.Fixed && (now.Place[i] - p).Length() < 12))];
        return free.Length == 0 ? null : free.MinBy(p => p.DistanceSquaredTo(Battle.HomePlace));
    }

    private string VentAt(Vector3 place) => Battle.Match.World.Map.Vents[Enumerable.Range(0, Battle.Now.Owner.Length).MinBy(v => Battle.VentPlace(v).DistanceSquaredTo(place))].Name;

    private Hint Earn(Snapshot now, BaseView own, Catalogue types, int extractor)
    {
        bool started = own.Jobs.Any(j => j.Type == extractor);
        int[] found = [.. Enumerable.Range(0, now.Found.Length).Where(v => now.Found[v])];
        if (found.Any(v => now.Owner[v] == Battle.Player)) return Get(own, types, extractor, "It earns the money for everything else.");
        if (started && !own.Jobs.Any(j => j.Type == extractor && j.State == JobState.Ready)) return Get(own, types, extractor, "");
        Vector3 home = Battle.HomePlace;
        Vector3? near = found.Length == 0 ? null : found.Select(Battle.VentPlace).MinBy(p => p.DistanceSquaredTo(home));
        return new Hint("Take a vent", near == null ? "Send units out to find one. They glow in the sand around your base." : $"{(Battle.Match.HasGold ? "Vents earn most, but others want them too." : "Vents pay for everything.")} Press {Keys.Name(Act.Army)} for all units, then right-click the glowing vent and stay there for a moment.", Place: near);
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
    }

    private void Light(Vector3 place)
    {
        bool behind = Battle.Camera.IsPositionBehind(place);
        Vector2 at = Battle.Camera.UnprojectPosition(place);
        if (behind || !new Rect2(Vector2.Zero, Size).HasPoint(at) || Hud.IsUnderPanel(new Rect2(at - Vector2.One * 8, Vector2.One * 16))) Signpost(place, at, behind);
        else
        {
            at -= new Vector2(0, 62 + 9 * Mathf.Sin((float)Clock * 5));
            DrawColoredPolygon([at, at + new Vector2(-15, -26), at + new Vector2(0, -19), at + new Vector2(15, -26)], Gold);
        }
        Vector2 map = Hud.MapBox.Position + new Vector2(place.X, place.Z) / new Vector2(Map.Wide * 2, Map.High * 2) * Hud.MapBox.Size;
        DrawArc(map, 12 + 6 * Mathf.Sin((float)Clock * 5), 0, Mathf.Tau, 28, Gold, 2.5f, true);
    }

    /// <summary>A vent out of sight: a plate with its name at the edge of the free view, with a point to where it lies. A click goes there.</summary>
    private void Signpost(Vector3 place, Vector2 at, bool behind)
    {
        Vector2 middle = Size / 2, way = (behind ? middle - at : at - middle).Normalized();
        string name = VentAt(place).ToUpper();
        var half = new Vector2(Wide(name, 20, Title) / 2 + 28, 21);
        float reach = Math.Min((middle.X - half.X - 40) / Math.Max(0.001f, Math.Abs(way.X)), (middle.Y - half.Y - 40) / Math.Max(0.001f, Math.Abs(way.Y)));
        while (reach > 160 && Hud.IsUnderPanel(new Rect2(middle + way * reach - half, half * 2).Grow(30))) reach -= 12;
        Vector2 edge = middle + way * (reach + 5 * Mathf.Sin((float)Clock * 5)), side = way.Orthogonal();
        var box = new Rect2(edge - half, half * 2);
        // The point starts at the border of the plate.
        float to = Math.Min(half.X / Math.Max(0.001f, Math.Abs(way.X)), half.Y / Math.Max(0.001f, Math.Abs(way.Y)));
        Vector2 foot = edge + way * (to + 10) + (half.X / Math.Max(0.001f, Math.Abs(way.X)) < half.Y / Math.Max(0.001f, Math.Abs(way.Y)) ? new Vector2(Math.Sign(way.X), 0) : new Vector2(0, Math.Sign(way.Y))) * 12;
        DrawColoredPolygon([foot + way * 24, foot + side * 16, foot + way * 6, foot - side * 16], Gold);
        Part(this, box, new Color(Dark, 0.92f), Gold, 2);
        Icon(this, "vent", new Vector2(box.Position.X + 22, edge.Y), 26, Gold);
        Plain(this, new Vector2(box.Position.X + 40, edge.Y + 7), name, 20, Ink, font: Title);
        Button(box, _ => Battle.LookAt(new Vector2(place.X, place.Z)), new Tip(VentAt(place), "Click to look there."));
    }
}
