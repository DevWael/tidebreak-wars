using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The build menu under the minimap: six pages as in Red Alert 3, a picture for everything that can be made, and the tools to
/// build walls, repair and sell. Its own idea is the sea: every picture says whether the thing will be ready in time for the tide.
/// </summary>
public sealed partial class BuildMenu(Hud hud) : HudPart(hud)
{
    /// <summary>How many units a click with Shift orders.</summary>
    public const int WithShift = 10;
    private const int Gap = 6, High = 96, Rows = 3, Usual = 9, Most = 16, QueueHigh = 54, Head = 196;
    private int _leaf;                              // which part of a very long page is open
    private static readonly string[] Titles = [N("BASE"), N("DEFENCE"), N("SOLDIERS"), N("VEHICLES"), N("AIRCRAFT"), N("SHIPS")];
    private static readonly (Tab Tab, string Icon, Act Act, string Short)[] Pages =
        [(Tab.Structures, "base", Act.Structures, N("BASE")), (Tab.Defences, "shield", Act.Support, N("DEFENCE")), (Tab.Infantry, "person", Act.Infantry, N("SOLDIERS")), (Tab.Vehicles, "tank", Act.Vehicles, N("TANKS")), (Tab.Aircraft, "plane", Act.Aircraft, N("AIR")), (Tab.Ships, "ship", Act.Ships, N("SHIPS"))];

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
        // Up to nine pictures stand in three columns. More of them get four, and more than twelve are a little lower, so that
        // the page never grows, unless the screen has room for it. Only as high as it needs. What every page has stands above the pictures, so that no button ever moves.
        (int columns, float high, bool leafs) = LayOut(offers.Length, Size.Y - above.End.Y - 6 - Head - 8 - 12);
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
        Plain(this, box.Position + new Vector2(14, 188), Pad.InUse ? $"{Pad.Sign(PadKey.Build)} {T(Titles[open])}" : Titles[open], 19, Ink, font: Title);
        // Once for the whole page: what is ordered now would find the sea against it.
        if (Battle.Tides.Still ? Battle.OpenTab == Tab.Vehicles && Battle.Tides.Phase(now.Tick) != TidePhase.Ebb || Battle.OpenTab == Tab.Ships && Battle.Tides.Phase(now.Tick) != TidePhase.Flood
            : offers.Any(o => Battle.Match.World.Types[o] is { Upgrade: null } type && type.Mover != Mover.Fixed && own.Lack[o] == Lack.None && Late(type, now.Tick + own.Ticks[o]) != null))
            Plain(this, new Vector2(box.End.X - 14, box.Position.Y + 187), T("No crossing"), Shrunk(T("No crossing"), 17, box.Size.X - 40 - Wide(Titles[open], 19, Title), Strong), Sea, HorizontalAlignment.Right, Strong);
        Straight(this); // the pictures stand in the same order in every language
        float wide = (box.Size.X - 24 - (columns - 1) * Gap) / columns, x = box.Position.X + 12, y = box.Position.Y + Head;
        Rect2 Place(int n) => new(x + n % columns * (wide + Gap), y + n / columns * (high + Gap), wide, high);
        bool held = IsHeld(Battle.OpenTab);
        for (int n = 0; n < shown; n++)
        {
            PaintPicture(now, own, offers[first + n], Place(n), first + n);
            if (held && NumberOf(first + n) is { } number)
            {
                var plate = new Rect2(Place(n).GetCenter() - new Vector2(17, 24), new Vector2(34, 32));
                Part(this, plate, new Color(Dark, 0.92f), Gold);
                Plain(this, new Vector2(plate.GetCenter().X, plate.End.Y - 7), number, number.Length > 1 ? 18 : 25, Gold, HorizontalAlignment.Center, Strong);
            }
        }
        if (leafs)
        {
            Rect2 more = Place(Most - 1);
            KeyBox(this, more, Hovers(more), false);
            Plain(this, more.GetCenter() + new Vector2(0, -2), T("MORE"), Shrunk(T("MORE"), 19, more.Size.X - 6, Title), Ink, HorizontalAlignment.Center, Title);
            Plain(this, more.GetCenter() + new Vector2(0, 18), T($"{first + 1} to {first + shown} of {offers.Length}"), 14, Quiet, HorizontalAlignment.Center);
            Button(more, _ => NextLeaf(), new Tip(T("More"), T("The rest of this page")));
        }
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), T("Not in this match"), 18, Quiet, HorizontalAlignment.Center);

        PaintQueue(own, new Rect2(x, box.Position.Y + 118, box.Size.X - 24, QueueHigh - 6));
        float third = (box.Size.X - 24 - 2 * Gap) / 3;
        PaintTool(new Rect2(x, box.Position.Y + 76, third, 36), Tool.Wall, "wall", T("WALL"), Act.Wall);
        PaintTool(new Rect2(x + third + Gap, box.Position.Y + 76, third, 36), Tool.Repair, "repair", T("REPAIR"), Act.Repair);
        PaintTool(new Rect2(x + 2 * (third + Gap), box.Position.Y + 76, third, 36), Tool.Sell, "sell", T("SELL"), Act.Sell);
    }

    /// <summary>How so many pictures stand on a page: columns, the height of one, and whether it takes more than one leaf.</summary>
    public static (int Columns, float High, bool Leafs) LayOut(int count, float room) =>
        count <= Usual ? (3, High, false) : count <= 12 ? (4, High, false) : (4, Mathf.Clamp(room / (Rows + 1) - Gap, Rows * (High + Gap) / (Rows + 1f) - Gap, High), count > Most);

    /// <summary>Whether the key of the open page is held down: then the numbers choose pictures and no groups.</summary>
    public static bool IsHeld(Tab open) => Keys.Holds(Pages.First(p => p.Tab == open).Act);

    /// <summary>The number for a picture while the key of its page is held: 1 to 9, 0 for the tenth, and with Shift ten more.</summary>
    public static string? NumberOf(int place) => place >= 20 ? null : (place >= 10 ? "+" : "") + (place + 1) % 10;

    private void PaintPages(BaseView own, Vector2 at, float room)
    {
        float wide = (room - Gap * 5) / 6;
        foreach ((Tab tab, string icon, Act act, string name) in Pages)
        {
            var key = new Rect2(at, wide, 58);
            at.X += wide + Gap;
            bool open = tab == Battle.OpenTab, some = own.Offers(tab).Length > 0;
            JobView[] jobs = [.. own.Jobs.Where(j => Battle.Match.World.Types[j.Type].Tab == tab)];
            bool ready = jobs.Any(j => j.State == JobState.Ready);
            Part(this, key, open ? new Color("24506f") : new Color(0.62f, 0.80f, 0.90f, Hovers(key) ? 0.18f : 0.07f), open ? new Color("5aa9d6") : new Color(Line, some ? 0.45f : 0.15f), open ? 1.5f : 1);
            if (ready && Clock % 1 < 0.5) DrawRect(key.Grow(-1), new Color(Good, 0.35f));
            // One letter stands beside the sign. A longer name gets a line of its own above it.
            bool beside = Wide(Keys.Short(act), 16, Strong) <= wide / 2 - 12;
            Icon(this, icon, key.Position + (beside ? new Vector2(wide / 2 - 7, 22) : new Vector2(wide / 2, 29)), beside ? 25 : 20, new Color(open ? Ink : new Color("c9dae2"), some ? 1 : 0.35f));
            KeyName(this, act, key, beside ? new Vector2(key.End.X - 6, key.Position.Y + 20) : new Vector2(key.GetCenter().X, key.Position.Y + 16), wide - 6, new Color(Gold, some ? 1 : 0.5f), beside ? HorizontalAlignment.Right : HorizontalAlignment.Center, beside ? 16 : 14);
            Plain(this, new Vector2(key.GetCenter().X, key.End.Y - 6), name, Shrunk(name, 14, wide - 4, Title), new Color(open ? Ink : new Color("c9dae2"), some ? 1 : 0.5f), HorizontalAlignment.Center, Title);
            // Work on another page stays visible as a thin line.
            if (jobs.Length > 0 && !ready) Bar(this, new Rect2(key.Position.X + 3, key.Position.Y + 2, wide - 6, 3), jobs.Max(j => j.Share), Sea);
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
        string[] called = InLines(T(type.Name), box.Size.X - 6);
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - (called.Length > 1 ? 33 : 23));
        DrawRect(box, new Color("0b1b25"));
        Photo(this, type, picture, can ? dear ? new Color(0.86f, 0.86f, 0.88f) : Colors.White : new Color(0.72f, 0.80f, 0.88f), grey: can ? dear ? 0.25f : 0 : 0.85f);

        // The first job of this type that is being worked on, as a clock that uncovers the picture.
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        if (job.Type >= 0 && ready == 0)
        {
            Sweep(picture, job.Share);
            string text = StateOf(job);
            Color colour = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad ? Gold : Ink;
            int size = Shrunk(text, box.Size.X < 90 ? 15 : 18, picture.Size.X - 12, Title);
            var plate = new Rect2(picture.GetCenter().X - Wide(text, size, Title) / 2 - 8, picture.GetCenter().Y - 10, Wide(text, size, Title) + 16, 30);
            // While all goes well the time stands in the list above, and once is enough.
            if (IsTime(job))
            {
                var strip = new Rect2(picture.Position.X, picture.End.Y - 20, picture.Size.X, 20);
                DrawRect(strip, new Color("123f5c"));
                Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 5), T("BUILDING", "being built"), Shrunk(T("BUILDING", "being built"), 15, strip.Size.X - 6, Title), new Color("cdefff"), HorizontalAlignment.Center, Title);
            }
            else
            {
                Part(this, plate, new Color(Dark, 0.80f));
                Plain(this, new Vector2(plate.GetCenter().X, plate.End.Y - 6), text, size, colour, HorizontalAlignment.Center, Title);
            }
        }
        else if (job.Type < 0 && ready == 0 && count > 0) Text(this, picture.GetCenter() + new Vector2(0, 14), T("ORDERED"), Shrunk(T("ORDERED"), 18, picture.Size.X - 6, Title), Ink, HorizontalAlignment.Center, Title);
        if (ready > 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            DrawRect(picture, new Color(Good, 0.10f + 0.12f * beat));
            var strip = new Rect2(picture.Position.X, picture.End.Y - 26, picture.Size.X, 26);
            DrawRect(strip, Good.Darkened(0.12f));
            string call = placing ? T("PLACE IT") : T("READY");
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 7), call, Shrunk(call, box.Size.X < 90 ? 16 : 19, strip.Size.X - 6, Title), Dark, HorizontalAlignment.Center, Title);
        }
        if (!can)
        {
            // The building that is missing, small in the corner: a picture says it in every language, and is never cut. Its name is in the card under the mouse.
            if (own.Wanted(index) is >= 0 and var wanted)
            {
                float high = picture.Size.Y * 0.62f, side = Math.Min(high * 1.35f, picture.Size.X * 0.6f);
                var missing = new Rect2(picture.End.X - side - 3, picture.End.Y - high - 3, side, high);
                DrawRect(missing.Grow(2), Dark);
                Photo(this, Battle.Match.World.Types[wanted], missing, Colors.White);
                DrawRect(missing.Grow(0.5f), Gold, false, 1.5f);
            }
            else if (own.Why(index) is { Length: > 0 } why)
            {
                int small = Shrunk(why, 14, box.Size.X - 8, Title);
                var strip = new Rect2(picture.Position.X, picture.End.Y - 20, picture.Size.X, 20);
                DrawRect(strip, new Color("33260f"));
                Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 5), Fit(why, small, box.Size.X - 6), small, new Color("ffd9a0"), HorizontalAlignment.Center, Title);
            }
            Icon(this, "lock", new Vector2(box.End.X - 14, box.Position.Y + 14), 18, new Color(Ink, 0.8f));
        }
        if (has) PaintTick(picture);
        else if (type.Upgrade != null && can && count == 0)
        {
            // So that nobody takes it for one more unit.
            Vector2 corner = new(box.End.X - 14, box.Position.Y + 14);
            DrawCircle(corner, 11, new Color(Dark, 0.85f), true, -1, true);
            Icon(this, "rise", corner, 17, Good);
        }
        // Name and price.
        int letters = called.Length > 1 ? 15 : 16;
        while (letters > (Language.IsEnglish ? 12 : Language.Rtl ? 10 : 11) && called.Any(l => Wide(l, letters, Title) > box.Size.X - 6)) letters--;
        for (int n = 0; n < called.Length; n++) Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 6 - (called.Length - 1 - n) * 13), Fit(called[n], letters, box.Size.X - 4), letters, Ink, HorizontalAlignment.Center, Title);
        if (!has)
        {
            string price = $"{own.Price[index]:N0}";
            var tag = new Rect2(box.Position + new Vector2(3, 3), Wide(price, 17, Strong) + 10, 22);
            Part(this, tag, new Color(Dark, 0.85f));
            Plain(this, tag.Position + new Vector2(5, 17), price, 17, !can || own.Money < own.Price[index] ? new Color("b4c6d0") : Gold, font: Strong);
            // When the money for it will be there.
            if (dear && ready == 0 && own.Income > 0 && box.Size.X >= 90 && (own.Price[index] - own.Money) * 60L / own.Income is < 600 and var wait)
            {
                // Beside the price. English has room for a word more.
                string time = Minutes((int)(wait + 1) * Tide.TicksPerSecond), when = Language.IsEnglish ? $"in {time}" : time; // no text
                float free = box.Size.X - tag.Size.X - 17;
                int small = Shrunk(when, 16, free, Strong);
                var side = new Rect2(box.End.X - Wide(when, small, Strong) - 11, tag.Position.Y, Wide(when, small, Strong) + 8, 22);
                Part(this, side, new Color(Dark, 0.85f));
                Plain(this, side.Position + new Vector2(4, 17), when, small, Ink, font: Strong);
            }
        }
        if (count > 1 || count == 1 && !type.IsBuilding && type.Upgrade == null)
        {
            var badge = new Rect2(box.End.X - 27, box.Position.Y + 3, 24, 21);
            Part(this, badge, new Color("4fb4f0"));
            Plain(this, new Vector2(badge.GetCenter().X, badge.Position.Y + 17), $"{count}", 17, Dark, HorizontalAlignment.Center, Strong);
        }
        if (type.Mover != Mover.Fixed && type.Upgrade == null && can && job.Type < 0 && Late(type, now.Tick + own.Ticks[index]) is { } sea)
        {
            // It would be ready at the wrong time of the tide: a sign, and the name of the page says what it means.
            var corner = new Vector2(picture.End.X - 14, picture.End.Y - 14);
            DrawCircle(corner, 11, new Color("0e3a52"), true, -1, true);
            Icon(this, sea, corner, 15, Sea);
        }
        // Without a command structure this is what everything waits for.
        if (own.LacksCommand && index == own.Command && count == 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            var strip = new Rect2(picture.Position.X, picture.End.Y - 22, picture.Size.X, 22);
            DrawRect(strip, Gold.Darkened(0.05f));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 6), T("BUILD THIS"), Shrunk(T("BUILD THIS"), 17, strip.Size.X - 6, Title), Dark, HorizontalAlignment.Center, Title);
            DrawRect(box.Grow(1), new Color(Gold, 0.5f + 0.5f * beat), false, 3);
        }
        DrawRect(box, ready > 0 ? Good : placing ? Gold : hot ? Ink : Country.Find(type.Army) != null ? new Color(Gold, can ? 0.75f : 0.4f) : new Color(Line, can ? 0.6f : 0.3f), false, ready > 0 || hot ? 2 : 1.2f);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding && type.Upgrade == null ? WithShift : 1);
        }, type.Upgrade is { } better ? new Tip(better.Name, better.Text, null, Describe(own, better)) : new Tip(type.Name, type.Job, null, Describe(own, type, now.Tick, place)));
        _pictures[index] = box;
    }

    /// <summary>What a job is doing, in one or two words, or the time it still takes.</summary>
    public static string StateOf(JobView job) => job.State switch { JobState.NoMoney => T("NO MONEY"), JobState.MapFull => T("UNIT LIMIT"), JobState.NoPad => T("NO ROOM"), JobState.WaitsForEbb => T("WAITS FOR SEA"), JobState.NeedsBuilding => T("STOPPED"), JobState.Ready => T("READY"), JobState.Waiting when job.Share == 0 => T("WAITS"), _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };

    /// <summary>All goes well with a job, and only its time is told.</summary>
    private static bool IsTime(JobView job) => job.State == JobState.Working || job.State == JobState.Waiting && job.Share != 0;

    /// <summary>The same in one word, for a small picture in the list.</summary>
    private static string ShortState(JobView job, bool stuck) => job.State == JobState.Ready ? T("READY") : stuck || IsTime(job) ? StateOf(job) : T("NEXT");

    /// <summary>A long name of several words stands in two lines, so that its letters stay as large as those of its neighbours.</summary>
    private static string[] InLines(string name, float room)
    {
        if (Wide(name, 15, Title) <= room) return [name];
        int[] gaps = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ')];
        return gaps.Length == 0 ? [name] : gaps.Select(n => new[] { name[..n], name[(n + 1)..] }).MinBy(l => l.Max(part => Wide(part, 15, Title)))!;
    }

    private static string Fit(string text, int size, float room)
    {
        text = Shown(text);
        if (Wide(text, size, Title) <= room) return text;
        while (text.Length > 4 && Wide(text + "…", size, Title) > room) text = text[..^1];
        return text.TrimEnd() + "…";
    }

    /// <summary>Everything that is being made, whatever page is open: the one list to look at.</summary>
    private void PaintQueue(BaseView own, Rect2 box)
    {
        DrawRect(box, new Color(0, 0, 0, 0.35f));
        DrawRect(box, new Color(Line, 0.35f), false, 1);
        const int most = 6;
        var lines = own.Jobs.GroupBy(j => j.Type).Select(g => (Job: g.OrderByDescending(j => j.State == JobState.Ready).ThenByDescending(j => j.Share).First(), Count: g.Count())).OrderByDescending(l => l.Job.State == JobState.Ready).ThenByDescending(l => l.Job.Share).ToArray();
        if (lines.Length == 0) return;
        if (lines.Length <= 3)
        {
            float room = (box.Size.X - 6 - 4 * (Math.Max(2, lines.Length) - 1)) / Math.Max(2, lines.Length);
            for (int n = 0; n < lines.Length; n++) PaintLarge(lines[n].Job, lines[n].Count, new Rect2(box.Position.X + 3 + n * (room + 4), box.Position.Y + 3, room, box.Size.Y - 6));
            return;
        }
        float wide = (box.Size.X - 6 - 4 * (most - 1)) / most;
        for (int n = 0; n < Math.Min(lines.Length, most); n++)
        {
            (JobView job, int count) = lines[n];
            UnitType type = Battle.Match.World.Types[job.Type];
            var tile = new Rect2(box.Position.X + 3 + n * (wide + 4), box.Position.Y + 3, wide, box.Size.Y - 6);
            bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;
            Photo(this, type, tile, ready ? Colors.White : new Color(0.80f, 0.84f, 0.88f), 0.42f, 1.3f);
            if (ready) DrawRect(tile, new Color(Good, 0.15f + 0.12f * Mathf.Sin((float)Clock * 6)));
            var strip = new Rect2(tile.Position.X, tile.End.Y - 17, wide, 17);
            DrawRect(strip, new Color(Dark, 0.82f));
            string says = ShortState(job, stuck);
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 4), says, Shrunk(says, 14, wide - 4, Title), ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Center, Title);
            if (!ready) Bar(this, new Rect2(tile.Position.X, strip.Position.Y - 3, wide, 3), job.Share, stuck ? Gold : Sea);
            if (count > 1) { Part(this, new Rect2(tile.End.X - 18, tile.Position.Y + 1, 17, 17), new Color("4fb4f0")); Plain(this, new Vector2(tile.End.X - 9.5f, tile.Position.Y + 15), $"{count}", 14, Dark, HorizontalAlignment.Center, Strong); }
            DrawRect(tile, ready ? Good : Hovers(tile) ? Ink : new Color(Line, 0.6f), false, 1.2f);
            WorkButton(tile, job, type, ready, stuck);
        }
        if (lines.Length > most) { var more = new Rect2(box.End.X - 30, box.Position.Y + 3, 27, 18); Part(this, more, Dark, Gold); Plain(this, new Vector2(more.GetCenter().X, more.End.Y - 4), $"+{lines.Length - most}", 14, Gold, HorizontalAlignment.Center, Strong); }
    }

    /// <summary>Up to three jobs have room for the time and a bar, up to two also for a name.</summary>
    private void PaintLarge(JobView job, int count, Rect2 box)
    {
        UnitType type = Battle.Match.World.Types[job.Type];
        bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;
        Part(this, box, ready ? Dark.Lerp(Good, 0.25f + 0.10f * Mathf.Sin((float)Clock * 6)) : new Color("12252f"), ready ? Good : Hovers(box) ? Ink : new Color(Line, 0.5f), 1.2f);
        bool narrow = box.Size.X < 130; // three beside each other have no room for a name; the picture says it, and the mouse
        var photo = new Rect2(box.Position + new Vector2(2, 2), narrow ? 56 : 48, box.Size.Y - 4);
        Photo(this, type, photo, Colors.White, 0.42f, 1.3f);
        string says = ShortState(job, stuck);
        if (narrow)
        {
            float left = photo.End.X + 6;
            Plain(this, new Vector2((left + box.End.X - 4) / 2, box.Position.Y + 23), says, Shrunk(says, 19, box.End.X - left - 6, Title), ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Center, Title);
            if (!ready) Bar(this, new Rect2(left, box.End.Y - 12, box.End.X - left - 6, 6), job.Share, stuck ? Gold : Sea);
            if (count > 1) { Part(this, new Rect2(photo.End.X - 18, photo.Position.Y + 1, 17, 17), new Color("4fb4f0")); Plain(this, new Vector2(photo.End.X - 9.5f, photo.Position.Y + 15), $"{count}", 14, Dark, HorizontalAlignment.Center, Strong); }
            WorkButton(box, job, type, ready, stuck);
            return;
        }
        float x = photo.End.X + 7, room = box.End.X - x - 5;
        Plain(this, new Vector2(x, box.Position.Y + 16), Fit(count > 1 ? $"{count} {T(type.Name)}" : type.Name, 15, room), 15, Ink, font: Title);
        int small = Shrunk(says, 18, room - 28, Title); // the bar beside it needs some room too
        Plain(this, new Vector2(box.End.X - 6, box.Position.Y + 34), says, small, ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Right, Title);
        if (!ready) Bar(this, new Rect2(x, box.Position.Y + 24, room - Wide(says, small, Title) - 8, 6), job.Share, stuck ? Gold : Sea);
        WorkButton(box, job, type, ready, stuck);
    }

    private void WorkButton(Rect2 box, JobView job, UnitType type, bool ready, bool stuck) => Button(box, press =>
    {
        if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type);
        else if (ready) Battle.StartPlacing(job.Type);
        else if (type.Tab != Battle.OpenTab) Battle.OpenPage(type.Tab);
    }, new Tip(type.Name, ready ? T("Ready. Click to place it.") : (stuck ? WhyStuck(job.State) + " " : "") + Pad.OrCancel(T("Right-click: cancel."))));

    private static string WhyStuck(JobState state) => state switch { JobState.NoMoney => T("No money."), JobState.MapFull => T("Unit limit."), JobState.NoPad => T("No room."), _ => T("Stopped.") };

    /// <summary>The part of the picture that is not made yet stays dark. The border turns like the hand of a clock.</summary>
    private void Sweep(Rect2 box, float share)
    {
        if (share >= 1) return;
        Vector2 middle = box.GetCenter();
        var shape = new List<Vector2> { middle };
        const int steps = 48;
        for (int n = Mathf.FloorToInt(share * steps); n <= steps; n++)
        {
            float turn = Mathf.Tau * Math.Max(share, n / (float)steps);
            Vector2 way = new(Mathf.Sin(turn), -Mathf.Cos(turn));
            float reach = Math.Min(box.Size.X / 2 / Math.Max(0.001f, Math.Abs(way.X)), box.Size.Y / 2 / Math.Max(0.001f, Math.Abs(way.Y)));
            Vector2 at = middle + way * reach;
            if (shape[^1].DistanceSquaredTo(at) > 0.5f) shape.Add(at);
        }
        if (shape.Count > 2) DrawColoredPolygon([.. shape], new Color(0.01f, 0.04f, 0.06f, 0.72f));
        var hand = new Vector2(Mathf.Sin(Mathf.Tau * share), -Mathf.Cos(Mathf.Tau * share));
        float length = Math.Min(box.Size.X / 2 / Math.Max(0.001f, Math.Abs(hand.X)), box.Size.Y / 2 / Math.Max(0.001f, Math.Abs(hand.Y)));
        DrawLine(middle, middle + hand * length, new Color(Sea, 0.8f), 1.5f, true);
    }

    private void PaintTool(Rect2 box, Tool tool, string icon, string name, Act act)
    {
        bool lit = Battle.Tool == tool;
        KeyBox(this, box, Hovers(box), lit);
        Turn(this, box);
        // One letter stands behind the name. A longer key gets a line of its own above it.
        bool beside = Wide(Keys.Short(act), 16, Strong) <= box.Size.X - 45 - Wide(name, 18, Title);
        Icon(this, icon, box.Position + new Vector2(17, 18), 19, lit ? Dark : Ink);
        Plain(this, box.Position + new Vector2(31, beside ? 24.5f : 31), name, beside ? 18 : Shrunk(name, 16, box.Size.X - 37, Title), lit ? Dark : Ink, font: Title);
        KeyName(this, act, box, new Vector2(box.End.X - 9, box.Position.Y + (beside ? 24 : 15)), beside ? 30 : box.Size.X - 40, lit ? Dark : Gold, HorizontalAlignment.Right, beside ? 16 : 14);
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

    /// <summary>What is bought stays in its place with a green tick, and asks for nothing more.</summary>
    private void PaintTick(Rect2 picture)
    {
        DrawRect(picture, new Color(Dark, 0.35f));
        Vector2 middle = picture.GetCenter();
        DrawCircle(middle, 17, new Color(Dark, 0.75f), true, -1, true);
        Icon(this, "check", middle, 25, Good);
    }

    private TipCard Describe(BaseView own, Upgrade upgrade)
    {
        int type = upgrade.Type.Index;
        if (own.Has(type)) return new TipCard([], [], "", Good, "");
        List<(string, string, Color)> facts = [("vent", $"{own.Price[type]:N0}", own.Money < own.Price[type] ? Bad : Gold), ("clock", Minutes(own.Lack[type] == Lack.None ? own.Ticks[type] : upgrade.BuildTicks), new Color("c9dae2"))];
        List<(string, string, Color)> lines = Country.Find(upgrade.Army) is { } owner ? [(T("Only for"), Nation.Find(owner.Id)?.Name ?? owner.Id, Gold)] : [];
        return new TipCard([.. facts], [.. lines], own.Why(type), new Color("ffc46b"), own.Jobs.Any(j => j.Type == type) ? Pad.OrCancel(T("Right-click: cancel")) : "");
    }

    private TipCard Describe(BaseView own, UnitType type, int tick, int place)
    {
        Color soft = new("c9dae2");
        string why0 = own.Why(type.Index);
        var facts = new List<(string, string, Color)> { ("vent", $"{own.Price[type.Index]:N0}", own.Money < own.Price[type.Index] ? Bad : Gold), ("clock", Minutes(!type.IsBuilding && own.Ticks[type.Index] > 0 && why0 == "" ? own.Ticks[type.Index] : type.BuildTicks), soft) };
        if (type.Supply > 0) facts.Add(("tank", $"{type.Supply}", soft));
        if (type.Power != 0) facts.Add(("ability", type.Power > 0 ? $"+{type.Power}" : $"{type.Power}", type.Power > 0 ? Good : new Color("8fd6ff")));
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
        (string state, Color colour) = why != "" ? (why, new Color("ffc46b")) : own.LacksCommand && type.Index == own.Command ? (T("Click to build it"), Good) : own.Money < own.Price[type.Index] && own.Income == 0 ? (Battle.Match.HasGold ? T("Not enough money") : T("You need a vent for money"), Bad)
            : all && !type.IsBuilding && own.Ticks[type.Index] >= 0 ? ($"{InTime(type, tick, tick + own.Ticks[type.Index], Battle.Tides)}", Sea) : ("", soft);
        return new TipCard([.. facts], [.. lines], state, colour, type.IsBuilding || Pad.InUse ? Pad.OrCancel(T("Right-click: cancel")) : all ? T($"Shift-click: order {WithShift}.  Right-click: cancel") : T($"Shift-click: order {WithShift}.  {Keys.AltName}: more"), drowns);
    }
}
