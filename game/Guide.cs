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
    protected override double Rests => 0.1;
    private const int WideCard = 430;
    private const double TideStays = 14, ByeStays = 7;

    /// <param name="Picture">The type whose picture in the build menu is meant, or -1.</param>
    /// <param name="Place">A place on the map, for example a vent.</param>
    private sealed record Hint(string Title, string Text, int Picture = -1, Vector3? Place = null);

    private Hint? _hint;
    private bool _sent; // the army of a beginner goes to the enemy base
    private double _asked = -1, _tideUntil = -1, _byeUntil = -1;

    public float Bottom { get; private set; }
    /// <summary>What it says now, for the self-test.</summary>
    public int Picture => _hint?.Picture ?? -1;
    public Vector3? Place => _hint?.Place;
    /// <summary>Where the light around a picture or a page was seen last, for the self-test.</summary>
    public Rect2 Lit { get; private set; }
    /// <summary>What ends the hints for good, for the self-test.</summary>
    public Rect2 Cross { get; private set; }
    /// <summary>The plate at the edge that says where the place lies, for the self-test.</summary>
    public Rect2? Sign { get; private set; }
    public string Said => _hint == null ? "" : $"{_hint.Title}: {_hint.Text}";

    /// <summary>It begins below the panel of the teams, or that of the waves.</summary>
    private float Above => Sides.Many ? Hud.Part<ScorePanel>().Bottom + 6 : Math.Max(Math.Max(Hud.Part<WavePanel>().Bottom, Hud.Part<IslePanel>().Bottom), Hud.Part<GoalPanel>().Bottom) is > 0 and var waves ? waves + 6 : 12;

    protected override void Paint(Snapshot now)
    {
        (Bottom, Rebuild, Sign) = (0, null, null);
        if (Battle.OnlyWatches) { _hint = null; return; }
        if (now.Wave?.Shared != null) { _hint = null; if (now.Wave.Shared.Down[Battle.Player]) return; if (Battle.Base is { LacksCommand: false }) return; } // friends who play together know the game
        if (now.Isle is { Homeless.Length: > 1 } isle && isle.Homeless[Battle.Player]) { _hint = null; return; } // nothing of his can build it: only a friend can help
        if (now.FriendOf(Battle.Player) is { Down: true }) { _hint = null; return; } // the same
        if (Battle.Base is { LacksCommand: true } lost && now.Winner < 0) { _hint = null; PaintRebuild(lost); return; }
        if (Battle.Mission != null || now.Isle != null || Battle.Base is not { } own || !Settings.Has(Habit.Hints) && Clock > _byeUntil) { _hint = null; if (Hidden(now) is { } hidden) Light(hidden); return; }
        if (Clock - _asked > 0.25) { _asked = Clock; _hint = Think(now, own); }
        if (_hint is not { } hint || Battle.Aiming >= 0) return; // one thing at a time
        if (_sent && hint.Place is { } goal) { Light(goal); return; } // he is on his way: the sign is enough
        if (Battle.Placing >= 0) { if (hint.Place is { } near) Light(near); return; } // the strip at the foot says what the mouse does now
        float high = Tall(hint.Text, WideCard - 44, Kit.Small) + 54;
        var box = new Rect2(16, Above, WideCard, high);
        Bottom = box.End.Y;
        Box(this, box);
        Turn(this, box);
        Area(box);
        DrawRect(new Rect2(box.Position + new Vector2(6, 14), 4, high - 28), Gold);
        string title = hint.Title.Caps();
        Plain(this, box.Position + new Vector2(22, 31), title, Shrunk(title, Kit.Text, WideCard - 66, Title), Ink, font: Title);
        Lines(this, box.Position + new Vector2(22, 54), hint.Text, WideCard - 44, Kit.Small, Ink);
        Rect2 end = Cross = new Rect2(box.End.X - 36, box.Position.Y + 10, 24, 24);
        Icon(this, "lost", end.GetCenter(), 13, Hovers(end) ? Ink : Quiet);
        Button(end, _ => { Settings.Set(Habit.Hints, false); _byeUntil = -1; }, new Tip(T("No more hints"), T("Turn on again in Settings.")));
        if (Clock < _byeUntil && hint.Place == null || Clock < _tideUntil) return;
        Straight(this); // the light stands where the menu, the map and the land say, and those are not turned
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
        string text = placing ? T("Click flat ground near your buildings.") : ready ? T("Ready. Place it near your buildings.")
            : poor ? T("Not enough money. Sell something, or collect wrecks.") : job.Type >= 0 && job.State == JobState.Waiting ? Battle.Now.Hacks.Any(h => h.Building == job.Maker && h.Done) ? T("Stopped by a hacker.") : T("Stopped. It needs power and dry ground.") : ordered ? T("A new one is being built.")
            : own.Money < own.Price[own.Command] ? T("You cannot build without it.") + " " + T("You need more money.") : T("You cannot build without it.");
        float high = Tall(text, WideCard - 44, Kit.Small) + 124;
        var box = new Rect2(16, Above, WideCard, high);
        Bottom = box.End.Y;
        Box(this, box);
        Turn(this, box);
        Area(box);
        DrawRect(new Rect2(box.Position + new Vector2(6, 14), 4, high - 28), Danger);
        string lost = T($"{command.Name} lost").Caps();
        Plain(this, box.Position + new Vector2(22, 31), lost, Shrunk(lost, Kit.Text, WideCard - 44, Title), Bad, font: Title);
        Lines(this, box.Position + new Vector2(22, 54), text, WideCard - 44, Kit.Small, Ink);

        var key = new Rect2(box.Position.X + 22, box.End.Y - 72, WideCard - 44, 60);
        bool waits = ordered && !ready;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
        Color edge = ready ? Good : poor ? Gold : waits ? Sea : Gold;
        Color ground = waits ? Kit.Steel : Dark.Lerp(edge, 0.22f + 0.10f * beat);
        Part(this, key, Hovers(key) ? ground.Lerp(Ink, 0.16f) : ground, edge, waits ? 1.2f : 2);
        Photo(this, command, new Rect2(key.Position + new Vector2(4, 4), 76, 52), Colors.White);
        float x = key.Position.X + 92;
        string call = placing ? T("FIND A PLACE") : ready ? T("PLACE IT") : waits ? T("BEING BUILT") : T("BUILD A NEW ONE"), state = !waits ? "" : job.Type < 0 ? T("ORDERED") : BuildMenu.StateOf(job);
        int small = Shrunk(state, Kit.Small, (key.End.X - x) / 2 - 12, Title);
        Plain(this, new Vector2(x, key.Position.Y + 26), call, Shrunk(call, Kit.Text, key.End.X - x - 22 - (waits ? Wide(state, small, Title) : 0), Title), waits ? Ink : edge, font: Title);
        if (waits)
        {
            Plain(this, new Vector2(key.End.X - 12, key.Position.Y + 26), state, small, poor ? Gold : Ink, HorizontalAlignment.Right, Title);
            Bar(this, new Rect2(x, key.Position.Y + 38, key.End.X - x - 12, 8), Math.Max(0, job.Share), poor ? Gold : Sea);
        }
        else Plain(this, new Vector2(x, key.Position.Y + 48), placing ? T("Click the ground") : ready ? T("Click, then click the ground") : $"{own.Price[own.Command]:N0}, {Minutes(Math.Max(0, own.Ticks[own.Command]) + Tide.TicksPerSecond - 1)}", Kit.Small, own.Money < own.Price[own.Command] && !ready ? Bad : Ink, font: Strong);
        Button(key, press => { if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(own.Command); else if (ready || !ordered) Battle.Build(own.Command); }, new Tip(command.Name, waits ? T("A right-click cancels it and pays back.") : T("Click to build it.")));
        Rebuild = key;
    }

    private Hint? Think(Snapshot now, BaseView own)
    {
        if (Clock < _byeUntil) return _hint;
        Catalogue types = Battle.Match.World.Types;
        // The first water is worth more than the next building.
        if (!Battle.TideSaid && Battle.Tides.Phase(now.Tick) == TidePhase.Rising && Hud.Part<TideClock>().Endangered > 0) { Battle.TideSaid = true; _tideUntil = Clock + TideStays; }
        if (Clock < _tideUntil) return new Hint(T("The sea comes back"), T($"Select your tanks and press {Keys.Name(Act.Retreat)}. They will drown here."));

        int tank = own.Offers(Tab.Vehicles).FirstOrDefault(t => types[t].Role == Role.Tank, -1); // the tank of his union or his country
        if (tank < 0) return null;
        // Some units are there from the start. The first one that the player made counts.
        Battle.FirstUnits ??= [.. Enumerable.Range(0, now.Count).Where(i => now.Alive[i] && now.Player[i] == Battle.Player).Select(i => now.Id[i])];
        if (Enumerable.Range(0, now.Count).Any(i => now.Alive[i] && now.Player[i] == Battle.Player && now.Type[i] == tank && !Battle.FirstUnits.Contains(now.Id[i])))
        {
            Settings.Set(Habit.Hints, false);
            _byeUntil = Clock + (Newcomer.IsEased(Battle.Match.Setup) ? double.PositiveInfinity : ByeStays);
            return new Hint(T("Your first tank"), now.Wave != null ? T("Build more units. The arrows on the map show where the enemy comes.") : Battle.HasHelpers ? T($"Find the enemy base. {Keys.Name(Act.AskAllies)} and a click ask your ally for help.") : T("Now find the enemy base and destroy it."), Place: Newcomer.IsEased(Battle.Match.Setup) ? EnemyBase : null);
        }
        int refinery = Battle.Match.HasFields ? own.Offers(Tab.Structures).FirstOrDefault(t => types[t].Role == Role.GoldRefinery, -1) : -1;
        if (refinery >= 0 && own.Jobs.Any(j => j.Type == refinery && j.State == JobState.Ready))
            return Get(own, types, refinery, "") with { Text = Battle.Placing == refinery ? T("Click close to the gold.") : T("Click its picture, then close to the gold."), Place = NearestGold() };
        // What is finished wants a place before anything else is ordered.
        if (own.Jobs.FirstOrDefault(j => j.State == JobState.Ready && types[j.Type].IsBuilding, new JobView(-1, -1, default, 0, 0)) is { Type: >= 0 } done && !(types[done.Type].OnVent && FreeVent() == null)) return Get(own, types, done.Type, "");
        // Money comes right after power, before the rest of the way.
        int extractor = own.Offers(Tab.Structures).FirstOrDefault(t => types[t].OnVent, -1), next = Next(own, types, tank, 0);
        bool power = types[next].Power > 0;
        // Gold lies beside every base, so it comes before the first vent: nobody has to fight for it.
        if (!power && refinery >= 0 && !Has(now, t => t == refinery) && own.Lack[refinery] == Lack.None)
            return Get(own, types, refinery, T("Its truck brings gold by itself."));
        if (!power && !own.Unlimited && extractor >= 0 && !Has(now, t => t == extractor) && own.Lack[extractor] == Lack.None) return Earn(now, own, types, extractor);
        return Get(own, types, next, power ? T("You need power.") : next == tank ? T($"Press {Keys.Name(Act.Vehicles)}.") : types[next].Makes.Any(t => !types[t].IsBuilding) ? T("It makes your units.") : T("You need it for tanks."));
    }

    private Vector3 EnemyBase => Battle.GroundOf(Battle.EnemyHome);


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
        if (Battle.Placing == type) return new Hint(T($"A place for the {name}"), types[type].OnVent ? T("Click a vent that you hold.") : T("Green is good. Click to build."), Place: types[type].OnVent ? FreeVent() : null);
        if (job.Type >= 0 && job.State == JobState.Ready) return new Hint(T($"The {name} is ready"), types[type].OnVent ? FreeVent() is null ? T("Take a free vent first. Stand on it for 6 seconds.") : T("Click its picture, then the glowing vent.") : T("Click its picture, then the ground near your base."), type, types[type].OnVent ? FreeVent() : null);
        // One waits behind another: what is really made is named, and its time.
        if (job.Type >= 0 && job.State == JobState.Waiting && own.Jobs.FirstOrDefault(j => j.Maker == job.Maker && j.State == JobState.Working && types[j.Type].IsBuilding, new JobView(-1, -1, default, 0, 0)) is { Type: >= 0 } first) (job, name) = (first, types[first.Type].Name);
        if (job.Type >= 0) return new Hint(T($"The {name} is being made"), job.State == JobState.NoMoney ? T("Waiting for money.") : T($"Ready in {Minutes(job.TicksLeft + Tide.TicksPerSecond - 1)}."));
        // Advice that cannot be followed now says what to wait for.
        if (Battle.Base!.Money < own.Price[type]) return new Hint(T($"Save for the {name}"), T($"It costs {own.Price[type]:N0}.") + " " + (own.Income > 0 ? T($"Enough in {Minutes((own.Price[type] - own.Money) * 60 / own.Income * Tide.TicksPerSecond + Tide.TicksPerSecond)}.") : Battle.Match.HasFields ? T("Vents, gold and oil earn money.") : T("You earn it with a vent.")));
        if (types[type].Mover == Mover.Land && !Battle.Tides.Still && Battle.Tides.Phase(Battle.Now.Tick) is not TidePhase.Ebb && Battle.Tides.Phase(Battle.Now.Tick + types[type].BuildTicks) != TidePhase.Ebb)
            return new Hint(T($"{name} for the next low water"), T($"Order it now. The low ground is dry in {Minutes(Battle.Tides.TicksUntil(TidePhase.Ebb, Battle.Now.Tick) + Tide.TicksPerSecond - 1)}."), type);
        return new Hint(name[0] is 'A' or 'E' or 'I' or 'O' or 'U' ? T($"Order an {name}") : T($"Order a {name}"), $"{why} {T("Click its picture.")}", type);
    }

    private Vector3? NearestGold()
    {
        Vector3 home = Battle.HomePlace;
        Vector3[] fields = [.. Battle.Match.Gold.Where(g => Battle.Now.Knows(g.Cell)).Select(g => new Vector3(g.X / 1000f, home.Y, g.Y / 1000f))];
        return fields.Length == 0 ? null : fields.MinBy(p => p.DistanceSquaredTo(home));
    }

    /// <summary>The nearest vent that the player holds and that has no extractor.</summary>
    private Vector3? FreeVent() => Battle.FreeVent();

    private string VentAt(Vector3 place) => Battle.Match.World.Map.Vents[Enumerable.Range(0, Battle.Now.Owner.Length).MinBy(v => Battle.VentPlace(v).DistanceSquaredTo(place))].Name;

    private Hint Earn(Snapshot now, BaseView own, Catalogue types, int extractor)
    {
        bool started = own.Jobs.Any(j => j.Type == extractor);
        int[] found = [.. Enumerable.Range(0, now.Found.Length).Where(v => now.Found[v])];
        if (found.Any(v => now.Owner[v] == Battle.Player)) return Get(own, types, extractor, T("It earns money."));
        if (started && !own.Jobs.Any(j => j.Type == extractor && j.State == JobState.Ready)) return Get(own, types, extractor, "");
        Vector3 home = Battle.HomePlace;
        Vector3? near = found.Length == 0 ? null : found.Select(Battle.VentPlace).MinBy(p => p.DistanceSquaredTo(home));
        return new Hint(T("Take a vent"), near == null ? T("Send units out to find one.") : (Battle.Match.HasFields ? T("Vents give the most money.") : T("Vents give money.")) + " " + (Pad.InUse ? T($"Press {Keys.Name(Act.Army)}, then {Pad.Sign(PadKey.Order)} on the glowing vent.") : MouseWays.LeftGives ? T($"Press {Keys.Name(Act.Army)}, then click the glowing vent.") : T($"Press {Keys.Name(Act.Army)}, then right-click the glowing vent.")), Place: near);
    }

    // ---- The light ----

    /// <summary>A light around a picture of the build menu, or around the page on which it is.</summary>
    private void Light(int type)
    {
        BuildMenu menu = Hud.Part<BuildMenu>();
        Tab page = Battle.Match.World.Types[type].Tab;
        Rect2 box = page != Battle.OpenTab ? menu.PageBox(page) : menu.Pictures.TryGetValue(type, out Rect2 card) ? card : menu.LeafKey;
        if (box.Size == Vector2.Zero) return;
        Lit = Seen(box);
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
        bool enemy = place == EnemyBase || place == _hides, gold = !enemy && place == NearestGold();
        string called = enemy ? T("Destroy the enemy base") : gold ? T("Gold lies here") : T(VentAt(place)), name = called.Caps();
        var half = new Vector2(Wide(name, Kit.Text, Title) / 2 + 28, 21);
        float reach = Math.Min((middle.X - half.X - 40) / Math.Max(0.001f, Math.Abs(way.X)), (middle.Y - half.Y - 40) / Math.Max(0.001f, Math.Abs(way.Y)));
        while (reach > 160 && Hud.IsUnderPanel(new Rect2(middle + way * reach - half, half * 2).Grow(30))) reach -= 12;
        Vector2 edge = middle + way * (reach + 5 * Mathf.Sin((float)Clock * 5)), side = way.Orthogonal();
        var box = new Rect2(edge - half, half * 2);
        // The point starts at the border of the plate.
        float to = Math.Min(half.X / Math.Max(0.001f, Math.Abs(way.X)), half.Y / Math.Max(0.001f, Math.Abs(way.Y)));
        Vector2 foot = edge + way * (to + 10) + (half.X / Math.Max(0.001f, Math.Abs(way.X)) < half.Y / Math.Max(0.001f, Math.Abs(way.Y)) ? new Vector2(Math.Sign(way.X), 0) : new Vector2(0, Math.Sign(way.Y))) * 12;
        DrawColoredPolygon([foot + way * 24, foot + side * 16, foot + way * 6, foot - side * 16], Gold);
        Part(this, box, new Color(Dark, 0.92f), Gold, 2);
        Icon(this, enemy ? "attack" : gold ? "truck" : "vent", new Vector2(box.Position.X + 22, edge.Y), 26, Gold);
        Plain(this, new Vector2(box.Position.X + 40, edge.Y + 7), name, Kit.Text, Ink, font: Title);
        Sign = Seen(box);
        var tip = new Tip(called, T("Click to look there."));
        // An order goes there as if one had clicked the place itself, in a first match ready for a fight.
        Button(box, Go, tip);
        Button(new Rect2(foot + way * 12, Vector2.Zero).Grow(16), Go, tip); // its point belongs to it
        void Go(InputEventMouseButton press)
        {
            if (Battle.Selected.Count == 0 || press.ButtonIndex != MouseButton.Right && Battle.Pending == null) Battle.LookAt(new Vector2(place.X, place.Z));
            else if (Battle.Pending == null && Newcomer.IsEased(Battle.Match.Setup)) { Battle.Give(OrderKind.AttackMove, Battle.CellOf(place), -1); _sent = enemy; }
            else Battle.OrderToPlace(place, press.ShiftPressed);
        }
    }
}
