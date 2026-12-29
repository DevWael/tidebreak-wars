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
    private const int Gap = 6, High = 96, Rows = 3, Usual = 9, Most = 16, QueueHigh = 54, Head = 196, Broad = 15, Least = 72; // the least height of a wide picture
    private int _leaf;                              // which part of a very long page is open
    private static readonly string[] Titles = [N("BASE"), N("DEFENCE"), N("SOLDIERS"), N("VEHICLES"), N("AIRCRAFT"), N("SHIPS")];
    private static readonly (Tab Tab, string Icon, Act Act)[] Pages =
        [(Tab.Structures, "base", Act.Structures), (Tab.Defences, "shield", Act.Support), (Tab.Infantry, "person", Act.Infantry), (Tab.Vehicles, "tank", Act.Vehicles), (Tab.Aircraft, "plane", Act.Aircraft), (Tab.Ships, "ship", Act.Ships)];

    /// <summary>The pictures and buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<int, Rect2> Pictures => _pictures;
    public IReadOnlyDictionary<Act, Rect2> Buttons => _keys;
    /// <summary>For the self-test: what the page shows in place of its own pictures, to see how it stands with many.</summary>
    public int[]? Stuffed { get; set; }
    /// <summary>Goes on to the next leaf of a long page.</summary>
    public void NextLeaf() => _leaf++;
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
        // Up to fifteen pictures stand in three columns, where the screen is high enough: wide ones have large names. More of them get four, and more than twelve are a little lower, so that
        // the page never grows, unless the screen has room for it. Only as high as it needs. What every page has stands above the pictures, so that no button ever moves.
        (int columns, float high, bool many) = LayOut(Stuffed?.Length ?? own.Breadth(Battle.OpenTab), Size.Y - above.End.Y - 6 - Head - 8 - 12);
        bool leafs = many && offers.Length > Most;
        int room = leafs ? Most - 1 : Most;
        if (_leaf * room >= offers.Length || !leafs) _leaf = 0;
        int first = _leaf * room, shown = Math.Min(offers.Length - first, room);
        int rows = leafs ? Rows + 1 : Math.Max(1, (offers.Length + columns - 1) / columns);
        var box = new Rect2(above.Position.X, above.End.Y + 6, above.Size.X, Head + rows * (high + Gap) + 8);
        Box(this, box);
        Area(box);
        PaintPages(own, new Vector2(box.Position.X + 12, box.Position.Y + 12), box.Size.X - 24);

        // The name of the open page.
        Turn(this, box);
        int open = Array.FindIndex(Pages, p => p.Tab == Battle.OpenTab);
        Plain(this, box.Position + new Vector2(14, 188), Pad.InUse ? $"{Pad.Sign(PadKey.Build)} {T(Titles[open])}" : Titles[open], Kit.Small, Ink, font: Title);
        Straight(this); // the pictures stand in the same order in every language
        float wide = (box.Size.X - 24 - (columns - 1) * Gap) / columns, x = box.Position.X + 12, y = box.Position.Y + Head;
        Rect2 Place(int n) => new(x + n % columns * (wide + Gap), y + n / columns * (high + Gap), wide, high);
        bool held = IsHeld(Battle.OpenTab);
        _letters = LettersOf([.. offers.Select(t => T(Battle.Match.World.Types[t].Name))], wide - 6);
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
        if (leafs)
        {
            Rect2 more = Place(Most - 1);
            KeyBox(this, more, Hovers(more), false);
            Plain(this, more.GetCenter() + new Vector2(0, -2), T("MORE"), Shrunk(T("MORE"), Kit.Small, more.Size.X - 6, Title), Ink, HorizontalAlignment.Center, Title);
            Plain(this, more.GetCenter() + new Vector2(0, 18), T($"{first + 1} to {first + shown} of {offers.Length}"), Kit.Small, Quiet, HorizontalAlignment.Center);
            Button(more, _ => NextLeaf(), new Tip(T("More"), T("The rest of this page")));
        }
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), T("Not in this match"), Kit.Small, Quiet, HorizontalAlignment.Center);

        PaintQueue(own, new Rect2(x, box.Position.Y + 118, box.Size.X - 24, QueueHigh - 6));
        float third = (box.Size.X - 24 - 2 * Gap) / 3;
        PaintTool(new Rect2(x, box.Position.Y + 76, third, 36), Tool.Wall, "wall", Act.Wall);
        PaintTool(new Rect2(x + third + Gap, box.Position.Y + 76, third, 36), Tool.Repair, "repair", Act.Repair);
        PaintTool(new Rect2(x + 2 * (third + Gap), box.Position.Y + 76, third, 36), Tool.Sell, "sell", Act.Sell);
    }

    /// <summary>How so many pictures stand on a page: columns, the height of one, and whether it takes more than one leaf.</summary>
    public static (int Columns, float High, bool Leafs) LayOut(int count, float room) =>
        count <= Usual ? (3, High, false) : count <= Broad && room / ((count + 2) / 3) - Gap >= Least ? (3, Math.Min(High, room / ((count + 2) / 3) - Gap), false) : count <= 12 ? (4, High, false) : (4, Mathf.Clamp(room / (Rows + 1) - Gap, Rows * (High + Gap) / (Rows + 1f) - Gap, High), count > Most);

    /// <summary>Whether the key of the open page is held down: then the numbers choose pictures and no groups.</summary>
    public static bool IsHeld(Tab open) => Keys.Holds(Pages.First(p => p.Tab == open).Act);

    /// <summary>The number for a picture while the key of its page is held: 1 to 9, 0 for the tenth, and with Shift ten more.</summary>
    public static string? NumberOf(int place) => place >= 20 ? null : (place >= 10 ? "+" : "") + (place + 1) % 10;

    private void PaintPages(BaseView own, Vector2 at, float room)
    {
        float wide = (room - Gap * 5) / 6;
        foreach ((Tab tab, string icon, Act act) in Pages)
        {
            var key = new Rect2(at, wide, 58);
            at.X += wide + Gap;
            bool open = tab == Battle.OpenTab, some = own.Offers(tab).Length > 0;
            JobView[] jobs = [.. own.Jobs.Where(j => Battle.Match.World.Types[j.Type].Tab == tab)];
            bool ready = jobs.Any(j => j.State == JobState.Ready);
            Part(this, key, open ? Kit.Lit : new Color(0.62f, 0.80f, 0.90f, Hovers(key) ? 0.18f : 0.07f), open ? Kit.Chosen : new Color(Line, some ? 0.45f : 0.15f), open ? 1.5f : 1);
            if (open) DrawRect(new Rect2(key.Position.X + 3, key.End.Y - 4, wide - 6, 2), Sea);
            // One letter stands beside the sign. A longer name gets a line of its own above it.
            bool beside = Wide(Keys.Short(act), Kit.Mark, Strong) <= wide / 2 - 12;
            Icon(this, icon, key.Position + (beside ? new Vector2(wide / 2 - 7, 31) : new Vector2(wide / 2, 37)), beside ? 31 : 26, new Color(open ? Ink : Quiet, some ? 1 : 0.35f));
            KeyName(this, act, key, beside ? new Vector2(key.End.X - 6, key.Position.Y + 20) : new Vector2(key.GetCenter().X, key.Position.Y + 16), wide - 6, new Color(Quiet, some ? 1 : 0.5f), beside ? HorizontalAlignment.Right : HorizontalAlignment.Center, Kit.Mark);
            // Work on another page stays visible as a thin line, and what is ready to be placed as a green one.
            if (ready) DrawRect(new Rect2(key.Position.X + 3, key.Position.Y + 2, wide - 6, 6), new Color(Good, 0.75f + 0.25f * Mathf.Sin((float)Clock * 6)));
            else if (jobs.Length > 0 && !open) Bar(this, new Rect2(key.Position.X + 3, key.Position.Y + 2, wide - 6, 4), jobs.Max(j => j.Share), Sea);
            Button(key, _ => Battle.OpenPage(tab), new Tip(Keys.Of(act).Name, some ? ready ? T("A building is ready. Press again to place it.") : "" : T("Not in this match."), act));
            _keys[act] = key;
        }
    }

    private void PaintPicture(Snapshot now, BaseView own, int index, Rect2 box, int place)
    {
        UnitType type = Battle.Match.World.Types[index];
        JobView[] jobs = [.. own.Jobs.Where(j => j.Type == index)];
        int count = jobs.Length + Battle.Waiting(index), ready = jobs.Count(j => j.State == JobState.Ready);
        bool has = own.Has(index), can = own.Lack[index] == Lack.None || count > 0 || has, hot = Hovers(box), placing = Battle.Placing == index, dear = can && !has && count == 0 && own.Money < own.Price[index];
        // A beginner knows no name yet: his units show only what they look like and cost, and the name is in the card under the mouse.
        string[] called = Battle.OpenTab != Tab.Structures && Newcomer.IsEased(Battle.Match.Setup) ? [] : InLines(T(type.Name), box.Size.X - 6, _letters);
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - (called.Length == 0 ? 0 : NameHigh));
        bool stands = has || !can && own.Lack[index] == Lack.OnlyOne; // it is there already, and there can be only one
        DrawRect(box, Kit.Steel);
        Photo(this, type, picture, stands || dear ? new Color(0.58f, 0.60f, 0.64f) : can ? Colors.White : new Color(0.60f, 0.68f, 0.76f), grey: stands ? 0 : can ? dear ? 0.5f : 0 : 0.85f);
        if (called.Length > 1) DrawRect(new Rect2(box.Position.X, box.End.Y - NameHigh - NameStep, box.Size.X, NameStep), new Color(Kit.Steel, 0.88f));
        for (int n = 0; n < called.Length; n++) Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 7 - (called.Length - 1 - n) * NameStep), Fit(called[n], _letters, box.Size.X - 4), _letters, dear || !can || stands ? Quiet : Ink, HorizontalAlignment.Center, Title);

        // One band says how it stands: the price, or in its place how far it is, what is missing, or that it is there.
        var band = new Rect2(box.Position, box.Size.X, BandHigh);
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        if (ready > 0)
        {
            DrawRect(band, Good.Darkened(0.06f + 0.08f * Mathf.Sin((float)Clock * 6)));
            Say(T("READY"), Dark);
        }
        else if (count > 0)
        {
            bool runs = job.Type < 0 || IsTime(job) || job.State == JobState.Waiting;
            DrawRect(band, new Color(Dark, 0.88f));
            if (job.Type >= 0) DrawRect(band with { Size = new Vector2(band.Size.X * Mathf.Clamp(job.Share, 0, 1), band.Size.Y) }, runs ? Kit.Lit.Lightened(0.12f) : new Color(Gold, 0.35f));
            // While all goes well there is the time, else what stops it. That the money is gone the money says, in red.
            string text = job.Type < 0 || job.State == JobState.NoMoney || job.State == JobState.Waiting && job.Share == 0 ? "" : StateOf(job);
            float left = band.Position.X + 6;
            if (count > 1 || !type.IsBuilding && type.Upgrade == null || text == "") { Plain(this, new Vector2(left, band.Position.Y + 18), $"{count}", Kit.Small, Ink, font: Strong); left += Wide($"{count}", Kit.Small, Strong) + 8; }
            Plain(this, new Vector2(band.End.X - 5, band.Position.Y + 18), text, Menu.Letters(text, Kit.Small, band.End.X - 5 - left, Title, true), runs ? Ink : Gold, HorizontalAlignment.Right, Title);
        }
        else if (stands)
        {
            DrawRect(band, new Color(Dark, 0.80f));
            Say(type.Upgrade != null ? T("Done").Caps() : T("BUILT"), Ink);
        }
        else if (!can)
        {
            // What is missing has a lock before it.
            string[] missing = own.Wanted(index) is >= 0 and var wanted ? InLines(T(Battle.Match.World.Types[wanted].Name), band.Size.X - 32, Kit.Small) : [];
            int size = missing.Length == 0 ? Kit.Small : missing.Min(l => Menu.Letters(l, Kit.Small, band.Size.X - 32, Title, true));
            DrawRect(band with { Size = new Vector2(band.Size.X, BandHigh + Math.Max(0, missing.Length - 1) * NameStep) }, new Color(Dark, 0.80f));
            Icon(this, "lock", band.Position + new Vector2(14, BandHigh / 2), 18, Quiet);
            for (int n = 0; n < missing.Length; n++) Plain(this, band.Position + new Vector2(27, 18 + n * NameStep), missing[n], size, Ink, font: Title);
        }
        else
        {
            string price = $"{own.Price[index]:N0}";
            float sign = type.Upgrade != null ? 18 : 0; // so that nobody takes it for one more unit
            var tag = new Rect2(box.Position, Wide(price, Kit.Small, Strong) + 12 + sign, BandHigh);
            DrawRect(tag, new Color(Dark, 0.85f));
            if (sign > 0) Icon(this, "rise", tag.Position + new Vector2(13, BandHigh / 2), 16, Sea);
            Plain(this, tag.Position + new Vector2(6 + sign, 18), price, Kit.Small, dear ? Bad : Ink, font: Strong);
        }

        // Without a command structure this is what everything waits for.
        if (own.LacksCommand && index == own.Command && count == 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            DrawRect(band, Gold.Darkened(0.05f));
            Say(T("BUILD THIS"), Dark);
            DrawRect(box.Grow(1), new Color(Gold, 0.5f + 0.5f * beat), false, 3);
        }
        DrawRect(box, placing ? Sea : ready > 0 ? Good : hot ? Ink : new Color(Line, can && !dear ? 0.75f : 0.3f), false, placing ? 3 : ready > 0 || hot ? 2 : 1.2f);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding && type.Upgrade == null ? WithShift : 1);
        }, type.Upgrade is { } better ? new Tip(better.Name, better.Text, null, Describe(own, better)) : new Tip(type.Name, type.Job, null, Describe(own, type, now.Tick, place)));
        _pictures[index] = box;

        void Say(string text, Color colour) => Plain(this, new Vector2(band.GetCenter().X, band.Position.Y + 18), text, Menu.Letters(text, Kit.Small, band.Size.X - 8, Title, true), colour, HorizontalAlignment.Center, Title);
    }

    private const float BandHigh = 24, NameHigh = 24, NameStep = 16;
    private int _letters = Kit.Small;

    /// <summary>All names of a page have one size: that in which the longest of them fits, in one line or two.</summary>
    private static int LettersOf(string[] names, float room)
    {
        int size = Kit.Small;
        while (size > (Language.IsEnglish ? 12 : 10) && names.Any(n => InLines(n, room, size).Any(l => Wide(l, size, Title) > room))) size--;
        return size;
    }

    /// <summary>What a job is doing, in one or two words, or the time it still takes.</summary>
    public static string StateOf(JobView job) => job.State switch { JobState.NoMoney => T("NO MONEY"), JobState.MapFull => T("UNIT LIMIT"), JobState.NoPad => T("NO ROOM"), JobState.WaitsForEbb => T("WAITS FOR SEA"), JobState.NeedsBuilding => T("STOPPED"), JobState.Ready => T("READY"), JobState.Waiting when job.Share == 0 => T("WAITS"), _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };

    /// <summary>All goes well with a job, and only its time is told.</summary>
    private static bool IsTime(JobView job) => job.State == JobState.Working || job.State == JobState.Waiting && job.Share != 0;

    /// <summary>The same in one word, for a small picture in the list.</summary>
    private static string ShortState(JobView job, bool stuck) => job.State == JobState.Ready ? T("READY") : stuck || IsTime(job) ? StateOf(job) : T("NEXT");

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

    /// <summary>What is ready to be placed, and what is being made on the other pages: the open one says it on its own pictures.</summary>
    private void PaintQueue(BaseView own, Rect2 box)
    {
        DrawRect(box, new Color(0, 0, 0, 0.35f));
        DrawRect(box, new Color(Line, 0.35f), false, 1);
        var lines = own.Jobs.Where(j => j.State == JobState.Ready || Battle.Match.World.Types[j.Type].Tab != Battle.OpenTab).GroupBy(j => j.Type).Select(g => (Job: g.OrderByDescending(j => j.State == JobState.Ready).ThenByDescending(j => j.Share).First(), Count: g.Count())).OrderByDescending(l => l.Job.State == JobState.Ready).ToArray(); // else in the order in which they were ordered, so that nothing changes places
        if (lines.Length == 0) return;
        // Three jobs stand here, what is ready before all others, and how many there are besides.
        int shown = Math.Min(3, lines.Length);
        float aside = lines.Length > shown ? 38 : 0, room = (box.Size.X - 6 - aside - 8) / 3;
        for (int n = 0; n < shown; n++) PaintLarge(lines[n].Job, lines[n].Count, new Rect2(box.Position.X + 3 + n * (room + 4), box.Position.Y + 3, room, box.Size.Y - 6));
        if (aside > 0) Plain(this, new Vector2(box.End.X - aside / 2, box.GetCenter().Y + 8), $"+{lines.Length - shown}", Kit.Text, Quiet, HorizontalAlignment.Center, Title);
    }

    /// <summary>One job: its picture and the time. What it is, the picture says, and the card under the mouse. What is ready is only its picture in a thick green frame with a tick. What cannot go on has words over its whole width.</summary>
    private void PaintLarge(JobView job, int count, Rect2 box)
    {
        UnitType type = Battle.Match.World.Types[job.Type];
        bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;
        Part(this, box, Kit.Steel, ready ? Good : Hovers(box) ? Ink : new Color(Line, 0.5f), ready ? 2 : 1.2f);
        var photo = new Rect2(box.Position + new Vector2(2, 2), ready || stuck ? box.Size.X - 4 : 46, box.Size.Y - 4);
        bool poor = job.State == JobState.NoMoney; // the money says it, in red: here the picture only goes grey
        Photo(this, type, photo, poor ? new Color(0.58f, 0.58f, 0.62f) : Colors.White, 0.42f, 1.3f, grey: poor ? 0.8f : 0);
        string says = ShortState(job, stuck);
        if (ready)
        {
            var tick = new Rect2(box.End.X - 27, box.Position.Y + 2, 25, box.Size.Y - 4);
            DrawRect(tick, Good.Darkened(0.12f + 0.10f * Mathf.Sin((float)Clock * 6)));
            Icon(this, "check", tick.GetCenter(), 23, Dark);
            DrawRect(box.Grow(-1), Good, false, 3);
        }
        else if (stuck && !poor)
        {
            var strip = new Rect2(box.Position.X + 2, box.End.Y - 22, box.Size.X - 4, 20);
            DrawRect(strip, new Color(Dark, 0.88f));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 4), says, Shrunk(says, Kit.Small, strip.Size.X - 6, Title), Gold, HorizontalAlignment.Center, Title);
        }
        else if (!stuck)
        {
            float left = photo.End.X + 5, wide = box.End.X - left - 5;
            Plain(this, new Vector2(left + wide / 2, box.GetCenter().Y + 8), says, Shrunk(says, Kit.Text, wide, Title), Ink, HorizontalAlignment.Center, Title);
        }
        if (count > 1) { var badge = new Rect2(photo.Position + Vector2.One, 18, 18); Part(this, badge, Kit.Chosen); Plain(this, new Vector2(badge.GetCenter().X, badge.End.Y - 3), $"{count}", Kit.Small, Dark, HorizontalAlignment.Center, Strong); }
        WorkButton(box, job, type, ready, stuck);
    }

    private void WorkButton(Rect2 box, JobView job, UnitType type, bool ready, bool stuck) => Button(box, press =>
    {
        if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type);
        else if (ready) Battle.StartPlacing(job.Type);
        else if (type.Tab != Battle.OpenTab) Battle.OpenPage(type.Tab);
    }, new Tip(type.Name, ready ? T("Ready. Click to place it.") : (stuck ? WhyStuck(job.State) + " " : "") + Pad.OrCancel(T("Right-click: cancel."))));

    private static string WhyStuck(JobState state) => state switch { JobState.NoMoney => T("No money."), JobState.MapFull => T("Unit limit."), JobState.NoPad => T("No room."), _ => T("Stopped.") };

    private void PaintTool(Rect2 box, Tool tool, string icon, Act act)
    {
        bool lit = Battle.Tool == tool;
        KeyBox(this, box, Hovers(box), lit);
        Turn(this, box);
        Icon(this, icon, box.Position + new Vector2(box.Size.X * 0.3f, box.Size.Y / 2), 25, Ink);
        KeyName(this, act, box, new Vector2(box.End.X - 9, box.Position.Y + 24), box.Size.X * 0.7f - 24, lit ? Ink : Quiet, HorizontalAlignment.Right, Kit.Mark);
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
        (string state, Color colour) = why != "" ? (why, Kit.Changed) : own.LacksCommand && type.Index == own.Command ? (T("Click to build it"), Good) : own.Money < own.Price[type.Index] && own.Income == 0 ? (Battle.Match.HasGold ? T("Not enough money") : T("You need a vent for money"), Bad) : MoneyIn(own, type.Index) is { Length: > 0 } soon ? (soon, Bad)
            : all && !type.IsBuilding && own.Ticks[type.Index] >= 0 ? ($"{InTime(type, tick, tick + own.Ticks[type.Index], Battle.Tides)}", Sea) : ("", soft);
        return new TipCard([.. facts], [.. lines], state, colour, type.IsBuilding || Pad.InUse ? Pad.OrCancel(T("Right-click: cancel")) : all ? T($"Shift-click: order {WithShift}.  Right-click: cancel") : Settings.Has(Habit.Hints) ? T($"Shift-click: order {WithShift}.  {Keys.AltName}: more") : "", drowns);
    }
}
