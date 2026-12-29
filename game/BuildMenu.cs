using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The build menu under the minimap: six pages as in Red Alert 3, a picture for everything that can be made, and the tools to
/// build walls, repair and sell. Its own idea is the sea: every card says whether the thing will be ready in time for the tide.
/// </summary>
public sealed partial class BuildMenu(Hud hud) : HudPart(hud)
{
    protected override double Rests => 0.066;
    /// <summary>How many units a click with Shift orders.</summary>
    public const int WithShift = 10;
    /// <summary>Up to eight cards stand large in two columns, up to twelve in three. A longer page has several leaves of twelve.</summary>
    public const int Large = 8, Most = 12;
    private const int Gap = 6, Side = 8, Tabs = 48, Tooth = 42, Name = 34;
    private int _leaf;                              // which part of a very long page is open
    private Tab _leafOf;
    private static readonly string[] Titles = [N("BASE"), N("DEFENCE"), N("SOLDIERS"), N("VEHICLES"), N("AIRCRAFT"), N("SHIPS")];
    private static readonly (Tab Tab, string Icon, Act Act)[] Pages =
        [(Tab.Structures, "base", Act.Structures), (Tab.Defences, "shield", Act.Support), (Tab.Infantry, "person", Act.Infantry), (Tab.Vehicles, "tank", Act.Vehicles), (Tab.Aircraft, "plane", Act.Aircraft), (Tab.Ships, "ship", Act.Ships)];

    /// <summary>The pictures and buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<int, Rect2> Pictures => _pictures;
    public IReadOnlyDictionary<Act, Rect2> Buttons => _keys;
    /// <summary>For the self-test: what the page shows in place of its own pictures, to see how it stands with many.</summary>
    public int[]? Stuffed { get; set; }
    /// <summary>Goes on to the next leaf of a long page, or back.</summary>
    public void NextLeaf(int way = 1) => _leaf += way;
    /// <summary>The key with "1/2", or nothing while all cards of the page are seen.</summary>
    public Rect2 LeafKey { get; private set; }
    public override bool Wheel(int way) { if (LeafKey.Size == Vector2.Zero) return false; NextLeaf(way); return true; }
    /// <summary>Where it ends: the steel under it goes no further.</summary>
    public float Foot { get; private set; }
    public Rect2 PageBox(Tab tab) => _keys.GetValueOrDefault(Pages.First(p => p.Tab == tab).Act);
    private readonly Dictionary<int, Rect2> _pictures = [];
    private readonly Dictionary<Act, Rect2> _keys = [];

    protected override void Paint(Snapshot now)
    {
        _pictures.Clear();
        _keys.Clear();
        if (Battle.Base is not { } own) return;
        Rect2 above = Hud.Part<ResourcePanel>().Frame;
        int[] offers = Stuffed ?? own.Offers(Battle.OpenTab);
        // In a first match, while the hints lead to the first tank, only what can be built is there: each new building brings the next ones.
        if (Stuffed == null && Settings.Has(Habit.Hints) && Newcomer.IsEased(Battle.Match.Setup)) offers = [.. offers.Where(t => Battle.Match.World.Types[t].Upgrade == null && own.Lack[t] is not (Lack.NeedsBuilding or Lack.NoMaker or Lack.OnlyOne) || own.Jobs.Any(j => j.Type == t))];
        // What every page has stands above the cards, so that no key ever moves. The page is only as high as its cards need.
        float x = above.Position.X + Side, room = above.Size.X - 2 * Side, y = above.End.Y + 4 + Tabs + 6 + Tooth + Name;
        (int columns, float high, int leaves) = LayOut(offers.Length, Size.Y - 8 - y);
        if (_leafOf != Battle.OpenTab) (_leafOf, _leaf) = (Battle.OpenTab, 0);
        _leaf = Mathf.PosMod(_leaf, leaves);
        int first = _leaf * Most, shown = Math.Min(offers.Length - first, Most), rows = leaves > 1 ? Most / columns : Math.Max(1, (offers.Length + columns - 1) / columns);
        Foot = Math.Min(Size.Y, y + rows * (high + Gap) - Gap + 12);
        var box = new Rect2(above.Position.X, above.End.Y, above.Size.X, Foot - above.End.Y);
        Area(box);
        PaintPages(own, new Vector2(x, above.End.Y + 4), room);

        // The tools: a sign and a word, all of one size.
        float third = (room - 2 * Gap) / 3, line = above.End.Y + 4 + Tabs + 6;
        int letters = Tools.Min(t => Menu.Letters(Keys.Of(t.Act).Name, Kit.Small, third - 42, Strong, true));
        for (int n = 0; n < Tools.Length; n++) PaintTool(new Rect2(x + n * (third + Gap), line, third, Tooth), Tools[n].Tool, Tools[n].Icon, Tools[n].Act, letters);

        // The name of the open page, and the key for its other leaves.
        Turn(this, box);
        int open = Array.FindIndex(Pages, p => p.Tab == Battle.OpenTab);
        string called = Pad.InUse ? $"{Pad.Sign(PadKey.Build)} {T(Titles[open])}" : T(Titles[open]); // no text
        Plain(this, new Vector2(x + 2, y - 8), called, Menu.Letters(called, Kit.Text, room - (leaves > 1 ? 100 : 4), Title, true), Ink, font: Title);
        LeafKey = default;
        if (leaves > 1) PaintLeafKey(own, [.. offers[..first], .. offers[(first + shown)..]], new Rect2(x + room - 92, y - Name + 4, 92, Name - 8), leaves);
        Straight(this); // the pictures stand in the same order in every language
        float wide = (room - (columns - 1) * Gap) / columns;
        Rect2 Place(int n) => new(x + n % columns * (wide + Gap), y + n / columns * (high + Gap), wide, high);
        bool held = IsHeld(Battle.OpenTab);
        _large = columns == 2;
        _letters = LettersOf([.. offers.Select(t => T(Battle.Match.World.Types[t].Name))], wide - 12, _large ? Kit.Text : Kit.Small);
        for (int n = 0; n < shown; n++)
        {
            PaintPicture(now, own, offers[first + n], Place(n), first + n);
            if (held && NumberOf(first + n) is { } number)
            {
                var plate = new Rect2(Place(n).GetCenter() - new Vector2(17, 24), new Vector2(34, 32));
                Part(this, plate, new Color(Dark, 0.92f), Sea);
                Plain(this, new Vector2(plate.GetCenter().X, plate.End.Y - 7), number, number.Length > 1 ? Kit.Small : Kit.Title, Ink, HorizontalAlignment.Center, Strong);
            }
        }
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), T("Not in this match"), Kit.Small, Quiet, HorizontalAlignment.Center);
    }

    /// <summary>"1/2" and an arrow. What is made on the other leaves shows here as on the key of another page.</summary>
    private void PaintLeafKey(BaseView own, int[] others, Rect2 key, int leaves)
    {
        JobView[] jobs = [.. own.Jobs.Where(j => others.Contains(j.Type))];
        bool ready = jobs.Any(j => j.State == JobState.Ready);
        KeyBox(this, key, Hovers(key));
        if (ready) DrawRect(key, Good, false, 2);
        if (ready) Icon(this, "check", key.Position + new Vector2(14, 13), 18, Good);
        else if (jobs.Length > 0) Plain(this, key.Position + new Vector2(7, 19), $"{jobs.Length}", Kit.Mark, Sea, font: Strong);
        Plain(this, new Vector2(key.GetCenter().X - 2, key.End.Y - 6), $"{_leaf + 1}/{leaves}", Kit.Small, Ink, HorizontalAlignment.Center, Title); // no text
        Icon(this, "right", new Vector2(key.End.X - 14, key.GetCenter().Y), 16, Ink);
        if (jobs.Length > 0 && !ready) Bar(this, new Rect2(key.Position.X + 2, key.End.Y - 4, key.Size.X - 4, 3), jobs.Max(j => j.Share), Sea);
        Button(key, press => NextLeaf(press.ButtonIndex == MouseButton.Right ? -1 : 1), new Tip(T("More"), T("The rest of this page")));
        LeafKey = Seen(key);
    }

    private static readonly (Tool Tool, string Icon, Act Act)[] Tools = [(Tool.Wall, "wall", Act.Wall), (Tool.Repair, "repair", Act.Repair), (Tool.Sell, "sell", Act.Sell)];

    /// <summary>How so many cards stand on a page: columns, the height of one, and on how many leaves.</summary>
    public static (int Columns, float High, int Leaves) LayOut(int count, float room)
    {
        int columns = count <= Large ? 2 : 3, rows = (Math.Min(count, Most) + columns - 1) / columns;
        return (columns, Math.Min(columns == 2 ? 126 : 94, room / Math.Max(1, rows) - Gap), Math.Max(1, (count + Most - 1) / Most));
    }

    /// <summary>Whether the key of the open page is held down: then the numbers choose pictures and no groups.</summary>
    public static bool IsHeld(Tab open) => Keys.Holds(Pages.First(p => p.Tab == open).Act);

    /// <summary>The number for a picture while the key of its page is held: 1 to 9, 0 for the tenth, and with Shift ten more.</summary>
    public static string? NumberOf(int place) => place >= 20 ? null : (place >= 10 ? "+" : "") + (place + 1) % 10;

    private void PaintPages(BaseView own, Vector2 at, float room)
    {
        float wide = (room - Gap * 5) / 6;
        foreach ((Tab tab, string icon, Act act) in Pages)
        {
            var key = new Rect2(at, wide, Tabs);
            at.X += wide + Gap;
            bool open = tab == Battle.OpenTab, some = own.Offers(tab).Length > 0;
            JobView[] jobs = [.. own.Jobs.Where(j => Battle.Match.World.Types[j.Type].Tab == tab)];
            int ready = jobs.FirstOrDefault(j => j.State == JobState.Ready, new JobView(-1, -1, default, 0, 0)).Type;
            Part(this, key, open ? Kit.Lit : ready >= 0 ? new Color(Good, 0.16f) : new Color(0.62f, 0.80f, 0.90f, Hovers(key) ? 0.18f : 0), ready >= 0 ? Good : open ? Kit.Chosen : null, 1.5f);
            Icon(this, icon, key.GetCenter() + new Vector2(0, 4), 30, new Color(open ? Ink : Quiet, some ? 1 : 0.35f));
            if (ShowsKeys) KeyName(this, act, key, new Vector2(key.End.X - 4, key.Position.Y + 17), wide - 28, KeyInk(key), HorizontalAlignment.Right, Kit.Mark);
            // What is made on another page: how many, and a thin bar at the foot as on the cards. What is ready to be placed has a tick.
            string about = "";
            if (ready >= 0) { Tick(key.Position); about = T("Ready. Click to place it."); }
            else if (jobs.Length > 0 && !open)
            {
                JobView first = jobs.MaxBy(j => j.Share);
                bool stuck = jobs.All(IsStuck);
                if (jobs.Length > 1) Plain(this, key.Position + new Vector2(5, 17), $"{jobs.Length}", Kit.Mark, Ink, font: Strong);
                Bar(this, new Rect2(key.Position.X + 2, key.End.Y - Thin - 1, wide - 4, Thin), first.Share, stuck ? Quiet : Sea);
                if (stuck) about = WhyStuck(first.State);
            }
            if (open) DrawRect(new Rect2(key.Position.X + 3, key.End.Y - 4, wide - 6, 2), Sea);
            Button(key, _ =>
            {
                Battle.OpenPage(tab);
                if (ready >= 0 && Battle.Placing != ready) Battle.StartPlacing(ready); // one press is enough, from any page
            }, new Tip(Keys.Of(act).Name, some ? about : T("Not in this match."), act));
            _keys[act] = key;
        }
    }

    /// <summary>The height of the bar of a work, at the lower edge of what it belongs to.</summary>
    private const float Thin = 5;

    /// <summary>Ready: a tick on green in the upper left corner.</summary>
    private void Tick(Vector2 corner)
    {
        var plate = new Rect2(corner, 22, 22);
        DrawRect(plate, Good.Darkened(0.06f)); // it calls nobody, so it stands still
        Icon(this, "check", plate.GetCenter(), 19, Dark);
    }

    private void PaintPicture(Snapshot now, BaseView own, int index, Rect2 box, int place)
    {
        UnitType type = Battle.Match.World.Types[index];
        JobView[] jobs = [.. own.Jobs.Where(j => j.Type == index)];
        int count = jobs.Length + Battle.Waiting(index), ready = jobs.Count(j => j.State == JobState.Ready);
        bool has = own.Has(index), can = own.Lack[index] == Lack.None || count > 0 || has, hot = Hovers(box), placing = Battle.Placing == index, dear = can && !has && count == 0 && own.Money < own.Price[index];
        // A beginner knows no name yet: his units show only what they look like and cost, and the name is in the card under the mouse.
        string[] called = Battle.OpenTab != Tab.Structures && Newcomer.IsEased(Battle.Match.Setup) ? [] : InLines(T(type.Name), box.Size.X - 12, _letters);
        // Below the picture is a solid strip with two lines: the name, and the price. Each number has one place: at the lower right the price, or the time while it is made,
        // and how many at the upper left. Its progress is a thin bar below all of it.
        float lineHigh = _large ? 27 : 23, strip = called.Length == 0 ? lineHigh : 2 * lineHigh - 2;
        int figures = _large ? Kit.Text : Kit.Small;
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - strip);
        var line = new Rect2(box.Position.X, box.End.Y - lineHigh, box.Size.X, lineHigh);
        bool stands = has || !can && own.Lack[index] == Lack.OnlyOne; // it is there already, and there can be only one
        DrawRect(box, Kit.Steel);
        Photo(this, type, picture, stands || dear ? new Color(0.66f, 0.68f, 0.72f) : can ? Colors.White : new Color(0.50f, 0.58f, 0.66f), grey: stands ? 0 : can ? dear ? 0.5f : 0 : 0.85f);
        Turn(this, box);
        Color words = dear || !can || stands ? Quiet : Ink, ink = Quiet;
        string says = "", sign = "";
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        var foot = new Rect2(box.Position.X, box.End.Y - Thin, box.Size.X, Thin);
        if (ready > 0)
        {
            DrawRect(foot, Good);
            Tick(box.Position);
            (says, ink) = (T("READY"), Good);
        }
        else if (count > 0)
        {
            bool runs = job.Type < 0 || IsTime(job) || job.State == JobState.Waiting;
            Bar(this, foot, job.Type < 0 ? 0 : job.Share, runs ? Sea : Quiet);
            // While all goes well there is the time, else what stops it. That the money is gone the money says, in red.
            says = job.Type < 0 || job.State == JobState.NoMoney || job.State == JobState.Waiting && job.Share == 0 ? "" : StateOf(job);
            ink = Ink;
        }
        else if (stands) says = type.Upgrade != null ? T("Done").Caps() : T("BUILT");
        else if (!can) sign = "lock"; // what is missing stands in the card under the mouse
        else
        {
            (says, ink) = ($"{own.Price[index]:N0}", dear ? Bad : Ink);
            if (type.Upgrade != null) sign = "rise"; // so that nobody takes it for one more unit
        }
        float left = line.Position.X + 6, right = line.End.X - 6;
        if (called.Length > 0) Plain(this, new Vector2(left, line.Position.Y - (Language.Rtl ? 7 : 3)), Fit(called[0], _letters, box.Size.X - 8), _letters, words, font: Title);
        if (called.Length > 1) 
        {
            // It shares its line with the price, and gives way to it.
            int small = _letters;
            float free = right - left - (says == "" ? 0 : Wide(says, figures, Title) + 6) - (sign == "" ? 0 : 18);
            while (small > 10 && Wide(called[1], small, Title) > free) small--;
            Plain(this, new Vector2(left, line.End.Y - (Language.Rtl ? 9 : 8)), Fit(called[1], small, box.Size.X - 8), small, words, font: Title);
            left += Wide(called[1], small, Title) + 6;
        }
        if (says != "") Plain(this, new Vector2(right, line.End.Y - (Language.Rtl ? 6 : 8)), says, Menu.Letters(says, figures, right - left, Title, true), ink, HorizontalAlignment.Right, Title);
        if (sign != "") Icon(this, sign, new Vector2(right - 7 - (says == "" ? 0 : Wide(says, figures, Title) + 5), line.GetCenter().Y - 1), _large ? 20 : 17, sign == "rise" ? Sea : Quiet);

        if (count > 1 || count == 1 && says == "")
        {
            string many = $"×{count}"; // no text
            var tag = new Rect2(box.Position + new Vector2(ready > 0 ? 22 : 0, 0), Wide(many, Kit.Small, Title) + 10, 22);
            DrawRect(tag, Kit.Steel);
            Plain(this, new Vector2(tag.GetCenter().X, tag.End.Y - 5), many, Kit.Small, Ink, HorizontalAlignment.Center, Title);
        }

        Straight(this);
        // Without a command structure this is what everything waits for.
        if (own.LacksCommand && index == own.Command && count == 0)
        {
            DrawRect(line, Gold.Darkened(0.05f));
            Plain(this, new Vector2(line.GetCenter().X, line.End.Y - 7), T("BUILD THIS"), Menu.Letters(T("BUILD THIS"), Kit.Small, line.Size.X - 8, Title, true), Dark, HorizontalAlignment.Center, Title);
            DrawRect(box.Grow(1), Gold, false, 3);
        }
        DrawRect(box, placing ? Sea : ready > 0 ? Good : hot ? Ink : new Color(Line, 0.3f), false, placing ? 3 : ready > 0 || hot ? 2 : 1);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding && type.Upgrade == null ? WithShift : 1);
        }, type.Upgrade is { } better ? new Tip(better.Name, better.Text, null, Describe(own, better)) : new Tip(type.Name, type.Job, null, Describe(own, type, now.Tick, place)));
        _pictures[index] = box;
    }

    private int _letters = Kit.Small;
    private bool _large;

    /// <summary>All names of a page have one size: that in which the longest of them fits, in one line or two.</summary>
    private static int LettersOf(string[] names, float room, int size)
    {
        while (size > (Language.IsEnglish ? 12 : 10) && names.Any(n => InLines(n, room, size).Any(l => Wide(l, size, Title) > room))) size--;
        return size;
    }

    /// <summary>What a job is doing, in one or two words, or the time it still takes.</summary>
    public static string StateOf(JobView job) => job.State switch { JobState.NoMoney => T("NO MONEY"), JobState.MapFull => T("UNIT LIMIT"), JobState.NoPad => T("NO ROOM"), JobState.WaitsForEbb => T("WAITS FOR SEA"), JobState.NeedsBuilding => T("STOPPED"), JobState.Ready => T("READY"), JobState.Waiting when job.Share == 0 => T("WAITS"), _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };

    /// <summary>All goes well with a job, and only its time is told.</summary>
    private static bool IsTime(JobView job) => job.State == JobState.Working || job.State == JobState.Waiting && job.Share != 0;

    private static bool IsStuck(JobView job) => job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;

    /// <summary>A long name of several words stands in two lines, so that its letters stay as large as those of its neighbours.</summary>
    private static string[] InLines(string name, float room, int size)
    {
        if (Wide(name, size, Title) <= room) return [name];
        int[] gaps = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ')];
        return gaps.Length == 0 ? [name] : gaps.Select(n => new[] { name[..n], name[(n + 1)..] }).MinBy(l => l.Max(part => Wide(part, size, Title)))!;
    }

    private static string Fit(string text, int size, float room)
    {
        text = Shown(text);
        if (Wide(text, size, Title) <= room) return text;
        while (text.Length > 4 && Wide(text + "…", size, Title) > room) text = text[..^1];
        return text.TrimEnd() + "…";
    }

    private static string WhyStuck(JobState state) => state switch { JobState.NoMoney => T("No money."), JobState.MapFull => T("Unit limit."), JobState.NoPad => T("No room."), _ => T("Stopped.") };

    private void PaintTool(Rect2 box, Tool tool, string icon, Act act, int letters)
    {
        KeyBox(this, box, Hovers(box), Battle.Tool == tool);
        Turn(this, box);
        Icon(this, icon, box.Position + new Vector2(20, box.Size.Y / 2), 20, Ink);
        Plain(this, new Vector2(box.Position.X + 36, box.End.Y - 13), Keys.Of(act).Name, letters, Ink, font: Strong);
        if (ShowsKeys) KeyName(this, act, box, new Vector2(box.End.X - 6, box.Position.Y + 13), box.Size.X - 14, KeyInk(box), HorizontalAlignment.Right, Kit.Mark);
        Straight(this);
        Button(box, _ => Battle.TakeTool(tool), new Tip(Keys.Of(act).Name, "", act));
        _keys[act] = box;
    }

    // ---- In time for the tide? ----

    /// <summary>The sign of a unit that would find the sea against it when it is ready, or nothing.</summary>
    private string? Late(UnitType type, int ready) => Battle.Tides.Still ? null : type.Mover switch
    {
        Mover.Land when Battle.Tides.Phase(ready) != TidePhase.Ebb => "drowns", Mover.Ship when Battle.Tides.Phase(ready) != TidePhase.Flood => "anchor", _ => null,
    };

    /// <summary>Whether a tank or a ship is ready in time, in one sentence. Nothing for those to whom the sea does not matter.</summary>
    public static string InTime(UnitType type, int tick, int ready, SeaClock sea)
    {
        TidePhase phase = sea.Phase(ready);
        if (sea.Still) return ""; // the card has a line about the sea
        return type.Mover switch
        {
            Mover.Land when phase == TidePhase.Ebb => T($"Can cross for {Minutes(sea.TicksUntil(TidePhase.Rising, ready))}."),
            Mover.Land => T($"Too late to cross. Next chance in {Minutes(ready + sea.TicksUntil(TidePhase.Ebb, ready) - tick)}."),
            Mover.Ship when phase == TidePhase.Flood => T($"Can cross for {Minutes(sea.TicksUntil(TidePhase.Falling, ready))}."),
            Mover.Ship => T($"Can cross in {Minutes(ready + sea.TicksUntil(TidePhase.Flood, ready) - tick)}."),
            _ => "",
        };
    }

    /// <summary>When there will be enough money for it, or nothing.</summary>
    private static string MoneyIn(BaseView own, int type) => own.Money < own.Price[type] && own.Income > 0 ? T($"Enough money in {Minutes((int)((own.Price[type] - own.Money) * 60L / own.Income + 1) * Tide.TicksPerSecond)}") : "";

    private TipCard Describe(BaseView own, Upgrade upgrade)
    {
        int type = upgrade.Type.Index;
        if (own.Has(type)) return new TipCard([], [], "", Good, "");
        List<(string, string, Color)> facts = [("vent", $"{own.Price[type]:N0}", own.Money < own.Price[type] ? Bad : Gold), ("clock", Minutes(own.Lack[type] == Lack.None ? own.Ticks[type] : upgrade.BuildTicks), Kit.Quiet)];
        List<(string, string, Color)> lines = Country.Find(upgrade.Army) is { } owner ? [(T("Only for"), Nation.Find(owner.Id)?.Name ?? owner.Id, Gold)] : [];
        string why = own.Why(type);
        return new TipCard([.. facts], [.. lines], why == "" ? MoneyIn(own, type) : why, Kit.Changed, own.Jobs.Any(j => j.Type == type) ? Pad.OrCancel(T("Right-click: cancel")) : "");
    }

    private TipCard Describe(BaseView own, UnitType type, int tick, int place)
    {
        Color soft = new("c9dae2");
        string why0 = own.Why(type.Index);
        var facts = new List<(string, string, Color)> { ("vent", $"{own.Price[type.Index]:N0}", own.Money < own.Price[type.Index] ? Bad : Gold), ("clock", Minutes(!type.IsBuilding && own.Ticks[type.Index] > 0 && why0 == "" ? own.Ticks[type.Index] : type.BuildTicks), soft) };
        if (type.Supply > 0) facts.Add(("tank", $"{type.Supply}", soft));
        if (type.Power != 0) facts.Add(("ability", type.Power > 0 ? $"+{type.Power}" : $"{type.Power}", type.Power > 0 ? Good : Kit.Chosen));
        if (type.Damage > 0) facts.Add(("attack", T($"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m"), soft));

        // Alt shows also the ability of a unit, and whether it will be in time for the tide.
        bool all = type.IsBuilding || Input.IsKeyPressed(Key.Alt);
        var lines = new List<(string, string, Color)>();
        int drowns = -1;
        if (type.Strong != "") lines.Add((T("Strong against"), type.Strong, Good));
        if (type.Weak != "") lines.Add((T("Weak against"), type.Weak, Bad));
        if (SelectionPanel.CannotAttack(type) is { Length: > 0 } never) lines.Add((T("Cannot attack"), never, Quiet));
        // Where the water never comes nobody drowns, and where it never goes no ship is left dry.
        if (type.Sea != "" && Battle.Tides.Speed != (type.Mover == Mover.Ship ? SeaSpeed.HighWater : SeaSpeed.LowWater))
        {
            bool late = Late(type, tick + Math.Max(0, own.Ticks[type.Index])) != null;
            if (late) drowns = lines.Count;
            lines.Add((T("Sea"), type.Sea, late ? Gold : Sea));
        }
        if (type.Ability.Name != "" && all) lines.Add((T("Ability"), $"{T(type.Ability.Name)}: {T(type.Ability.Text)}", Gold));
        if (Country.Find(type.Army) is { } owner) lines.Add((T("Only for"), Nation.Find(owner.Id)?.Name ?? owner.Id, Gold));
        if (type.Income > 0) lines.Add((T("Earns"), T($"{Battle.Match.IncomeOf(Battle.Player, type.Index):N0} a minute"), Gold));
        if (own.Makes(type) is { Length: > 0 } makes) lines.Add((T("Makes"), string.Join(T(", ", "list"), makes.Select(t => T(Battle.Match.World.Types[t].Name))), Good));
        if (type.IsBuilding && !type.OnVent) lines.Add((T("Build it on"), type.OnWater ? T("Deep water") : T("Land"), Sea));

        string why = why0;
        (string state, Color colour) = why != "" ? (why, Kit.Changed) : own.LacksCommand && type.Index == own.Command ? (T("Click to build it"), Good) : own.Money < own.Price[type.Index] && own.Income == 0 ? (Battle.Match.HasFields ? T("Not enough money") : T("You need a vent for money"), Bad) : MoneyIn(own, type.Index) is { Length: > 0 } soon ? (soon, Bad)
            : all && !type.IsBuilding && own.Ticks[type.Index] >= 0 ? ($"{InTime(type, tick, tick + own.Ticks[type.Index], Battle.Tides)}", Sea) : ("", soft);
        return new TipCard([.. facts], [.. lines], state, colour, type.IsBuilding || Pad.InUse ? Pad.OrCancel(T("Right-click: cancel")) : all ? T($"Shift-click: order {WithShift}.  Right-click: cancel") : Settings.Has(Habit.Hints) ? T($"Shift-click: order {WithShift}.  {Keys.AltName}: more") : "", drowns);
    }
}
