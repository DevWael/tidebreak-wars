using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The build menu under the minimap: six pages as in Red Alert 3, a picture for everything that can be made, and the tools to
/// sell and repair. Its own idea is the sea: every picture says whether the thing will be ready in time for the tide.
/// </summary>
public sealed partial class BuildMenu(Hud hud) : HudPart(hud)
{
    private const int Gap = 6, High = 96, Rows = 3, Usual = 9, Most = 16, QueueHigh = 54, Head = 196;
    private int _leaf;                              // which part of a very long page is open
    private static readonly (string Name, string About)[] Titles = [("BUILDINGS", "power, money, factories"), ("DEFENCES", "turrets and weapons"), ("INFANTRY", "they take and hold"), ("VEHICLES", "for dry ground"), ("AIRCRAFT", "the sea does not matter"), ("SHIPS", "for deep water")];
    private static readonly (Tab Tab, string Icon, Act Act, string Short)[] Pages =
        [(Tab.Structures, "base", Act.Structures, "BASE"), (Tab.Defences, "shield", Act.Support, "GUNS"), (Tab.Infantry, "person", Act.Infantry, "SQUADS"), (Tab.Vehicles, "tank", Act.Vehicles, "TANKS"), (Tab.Aircraft, "plane", Act.Aircraft, "AIR"), (Tab.Ships, "ship", Act.Ships, "SHIPS")];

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
        // the page never grows. Only as high as it needs. What every page has stands above the pictures, so that no button ever moves.
        (int columns, float high, bool leafs) = LayOut(offers.Length);
        int room = leafs ? Most - 1 : Most;
        if (_leaf * room >= offers.Length || !leafs) _leaf = 0;
        int first = _leaf * room, shown = Math.Min(offers.Length - first, room);
        int rows = leafs ? Rows + 1 : Math.Max(1, (offers.Length + columns - 1) / columns);
        var box = new Rect2(above.Position.X, above.End.Y + 6, above.Size.X, Head + rows * (high + Gap) + 8);
        Box(this, box);
        Area(box);
        PaintPages(own, new Vector2(box.Position.X + 12, box.Position.Y + 12), box.Size.X - 24);

        // The name of the open page, and what it is for.
        int open = Array.FindIndex(Pages, p => p.Tab == Battle.OpenTab);
        Plain(this, box.Position + new Vector2(14, 188), Titles[open].Name, 19, Ink, font: Title);
        // For what drives or sails the tide is the first question, so the line says when the way is open.
        (string about, Color soft) = Battle.OpenTab switch { Tab.Vehicles => Crossing(now.Tick, TidePhase.Ebb, TidePhase.Rising, "Flats dry"), Tab.Ships => Crossing(now.Tick, TidePhase.Flood, TidePhase.Falling, "Flats deep"), _ => (Titles[open].About, Quiet) };
        Plain(this, new Vector2(box.End.X - 14, box.Position.Y + 187), about, 17, soft, HorizontalAlignment.Right, soft == Quiet ? null : Strong);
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
            Plain(this, more.GetCenter() + new Vector2(0, -2), "MORE", 19, Ink, HorizontalAlignment.Center, Title);
            Plain(this, more.GetCenter() + new Vector2(0, 18), $"{first + 1} to {first + shown} of {offers.Length}", 14, Quiet, HorizontalAlignment.Center);
            Button(more, _ => NextLeaf(), new Tip("More", "The rest of this page"));
        }
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), "Comes in a later stage", 18, Quiet, HorizontalAlignment.Center);

        PaintQueue(own, new Rect2(x, box.Position.Y + 118, box.Size.X - 24, QueueHigh - 6));
        float half = (box.Size.X - 24 - Gap) / 2;
        PaintTool(new Rect2(x, box.Position.Y + 76, half, 36), Tool.Repair, "repair", "REPAIR", Act.Repair, "Click a building. It costs a quarter of the price for a repair from nothing to whole.");
        PaintTool(new Rect2(x + half + Gap, box.Position.Y + 76, half, 36), Tool.Sell, "sell", "SELL", Act.Sell, "Click a building. It pays half the price of what is left of it.");
    }

    /// <summary>How so many pictures stand on a page: columns, the height of one, and whether it takes more than one leaf.</summary>
    public static (int Columns, float High, bool Leafs) LayOut(int count) =>
        count <= Usual ? (3, High, false) : count <= 12 ? (4, High, false) : (4, (Rows * (High + Gap)) / (Rows + 1f) - Gap, count > Most);

    /// <summary>Whether the key of the open page is held down: then the numbers choose pictures and no groups.</summary>
    public static bool IsHeld(Tab open) => Keys.Holds(Pages.First(p => p.Tab == open).Act);

    /// <summary>The number for a picture while the key of its page is held: 1 to 9, 0 for the tenth, and with Shift ten more.</summary>
    public static string? NumberOf(int place) => place >= 20 ? null : (place >= 10 ? "+" : "") + (place + 1) % 10;

    private (string, Color) Crossing(int tick, TidePhase opens, TidePhase closes, string what) => Battle.Tides is var sea && sea.Still
        ? (sea.Phase(tick) == opens ? $"{what} all the time" : opens == TidePhase.Ebb ? "Flats under water" : "Flats dry: deep water only", sea.Phase(tick) == opens ? Good : Sea)
        : sea.Phase(tick) == opens
        ? ($"{what} for {Minutes(sea.TicksUntil(closes, tick) + Tide.TicksPerSecond - 1)}", Good) : ($"{what} in {Minutes(sea.TicksUntil(opens, tick) + Tide.TicksPerSecond - 1)}", Sea);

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
            Plain(this, new Vector2(key.GetCenter().X, key.End.Y - 6), name, 16, new Color(open ? Ink : new Color("c9dae2"), some ? 1 : 0.5f), HorizontalAlignment.Center, Title);
            // Work on another page stays visible as a thin line.
            if (jobs.Length > 0 && !ready) Bar(this, new Rect2(key.Position.X + 3, key.Position.Y + 2, wide - 6, 3), jobs.Max(j => j.Share), Sea);
            Button(key, _ => Battle.OpenPage(tab), new Tip(Keys.Of(act).Name, some ? ready ? "A building is ready. Press again to find a place for it." : "" : "Comes in a later stage.", act));
            _keys[act] = key;
        }
    }

    private void PaintPicture(Snapshot now, BaseView own, int index, Rect2 box, int place)
    {
        UnitType type = Battle.Match.World.Types[index];
        JobView[] jobs = [.. own.Jobs.Where(j => j.Type == index)];
        int count = jobs.Length + Battle.Waiting(index), ready = jobs.Count(j => j.State == JobState.Ready);
        bool can = own.Lack[index] == Lack.None || count > 0, hot = Hovers(box), placing = Battle.Placing == index, dear = can && count == 0 && own.Money < own.Price[index];
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - 23);
        DrawRect(box, new Color("0b1b25"));
        Photo(this, type, picture, can ? dear ? new Color(0.86f, 0.86f, 0.88f) : Colors.White : new Color(0.72f, 0.80f, 0.88f), grey: can ? dear ? 0.25f : 0 : 0.85f);

        // The first job of this type that is being worked on, as a clock that uncovers the picture.
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        if (job.Type >= 0 && ready == 0)
        {
            Sweep(picture, job.Share);
            string text = StateOf(job);
            Color colour = job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad ? Gold : Ink;
            int size = box.Size.X < 90 ? 15 : 18;
            var plate = new Rect2(picture.GetCenter().X - Wide(text, size, Title) / 2 - 8, picture.GetCenter().Y - 10, Wide(text, size, Title) + 16, 30);
            // While all goes well the time stands in the list above, and once is enough.
            if (text.Contains(':'))
            {
                var strip = new Rect2(picture.Position.X, picture.End.Y - 20, picture.Size.X, 20);
                DrawRect(strip, new Color("123f5c"));
                Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 5), type.IsBuilding ? "BEING BUILT" : "BEING MADE", 15, new Color("cdefff"), HorizontalAlignment.Center, Title);
            }
            if (!text.Contains(':')) Part(this, plate, new Color(Dark, 0.80f));
            if (!text.Contains(':')) Plain(this, new Vector2(plate.GetCenter().X, plate.End.Y - 6), text, size, colour, HorizontalAlignment.Center, Title);
        }
        else if (job.Type < 0 && ready == 0 && count > 0) Text(this, picture.GetCenter() + new Vector2(0, 14), "ORDERED", 18, Ink, HorizontalAlignment.Center, Title);
        if (ready > 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            DrawRect(picture, new Color(Good, 0.10f + 0.12f * beat));
            var strip = new Rect2(picture.Position.X, picture.End.Y - 26, picture.Size.X, 26);
            DrawRect(strip, Good.Darkened(0.12f));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 7), placing ? box.Size.X < 90 ? "PLACE IT" : "FIND A PLACE" : "READY", box.Size.X < 90 ? 16 : 19, Dark, HorizontalAlignment.Center, Title);
        }
        if (!can)
        {
            // What is missing, on a solid strip, and a small lock in the corner.
            string why = own.Why(index, brief: true);
            var strip = new Rect2(picture.Position.X, picture.End.Y - 20, picture.Size.X, 20);
            DrawRect(strip, new Color("33260f"));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 5), Fit(why, Wide(why, 15, Title) > box.Size.X - 8 ? 14 : 15, box.Size.X - 6), Wide(why, 15, Title) > box.Size.X - 8 ? 14 : 15, new Color("ffd9a0"), HorizontalAlignment.Center, Title);
            Icon(this, "lock", new Vector2(box.End.X - 14, box.Position.Y + 14), 18, new Color(Ink, 0.8f));
        }
        // Name and price.
        int letters = 16;
        while (letters > 12 && Wide(type.Name, letters, Title) > box.Size.X - 6) letters--;
        Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 6), Fit(type.Name, letters, box.Size.X - 4), letters, Ink, HorizontalAlignment.Center, Title);
        {
            string price = $"{own.Price[index]:N0}";
            var tag = new Rect2(box.Position + new Vector2(3, 3), Wide(price, 17, Strong) + 10, 22);
            Part(this, tag, new Color(Dark, 0.85f));
            Plain(this, tag.Position + new Vector2(5, 17), price, 17, !can ? new Color("d6e4ea") : own.Money < own.Price[index] ? Bad : Gold, font: Strong);
            // When the money for it will be there.
            if (dear && ready == 0 && own.Income > 0 && box.Size.X >= 90 && (own.Price[index] - own.Money) * 60L / own.Income is < 600 and var wait)
            {
                string when = $"in {Minutes((int)(wait + 1) * Tide.TicksPerSecond)}";
                var side = new Rect2(box.End.X - Wide(when, 16, Strong) - 11, tag.Position.Y, Wide(when, 16, Strong) + 8, 22);
                Part(this, side, new Color(Dark, 0.85f));
                Plain(this, side.Position + new Vector2(4, 17), when, 16, Ink, font: Strong);
            }
        }
        if (count > 1 || count == 1 && !type.IsBuilding)
        {
            var badge = new Rect2(box.End.X - 27, box.Position.Y + 3, 24, 21);
            Part(this, badge, new Color("4fb4f0"));
            Plain(this, new Vector2(badge.GetCenter().X, badge.Position.Y + 17), $"{count}", 17, Dark, HorizontalAlignment.Center, Strong);
        }
        if (type.Mover != Mover.Fixed && can && job.Type < 0 && Late(type, now.Tick + own.Ticks[index]) is { } sea)
        {
            // It would be ready at the wrong time of the tide.
            var wet = new Rect2(picture.Position.X, picture.End.Y - 20, picture.Size.X, 20);
            DrawRect(wet, new Color("0e3a52"));
            const string says = "No crossing"; // it can be ordered, and it is safe at home
            float left = wet.GetCenter().X - (Wide(says, 15, Title) + 18) / 2;
            Icon(this, sea, new Vector2(left + 7, wet.GetCenter().Y), 15, Sea);
            Plain(this, new Vector2(left + 18, wet.End.Y - 5), says, 15, new Color("cdefff"), font: Title);
        }
        // Without a command structure this is what everything waits for.
        if (own.LacksCommand && index == own.Command && count == 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            var strip = new Rect2(picture.Position.X, picture.End.Y - 22, picture.Size.X, 22);
            DrawRect(strip, Gold.Darkened(0.05f));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 6), "BUILD THIS", 17, Dark, HorizontalAlignment.Center, Title);
            DrawRect(box.Grow(1), new Color(Gold, 0.5f + 0.5f * beat), false, 3);
        }
        DrawRect(box, ready > 0 ? Good : placing ? Gold : hot ? Ink : Country.Find(type.Army) != null ? new Color(Gold, can ? 0.75f : 0.4f) : new Color(Line, can ? 0.6f : 0.3f), false, ready > 0 || hot ? 2 : 1.2f);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding ? 5 : 1);
        }, new Tip(type.Name, type.IsBuilding || Input.IsKeyPressed(Key.Alt) || type.Job.IndexOf(". ") < 0 ? type.Job : type.Job[..(type.Job.IndexOf(". ") + 1)], null, Describe(own, type, now.Tick, place)));
        _pictures[index] = box;
    }

    /// <summary>What a job is doing, in one or two words, or the time it still takes.</summary>
    public static string StateOf(JobView job) => job.State switch { JobState.NoMoney => "NO MONEY", JobState.MapFull => "MAP IS FULL", JobState.NoPad => "NO FREE PAD", JobState.WaitsForEbb => "WAITS FOR EBB", JobState.NeedsBuilding => "STOPPED", JobState.Ready => "READY", JobState.Waiting when job.Share == 0 => "WAITS", _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };

    private static string Fit(string text, int size, float room)
    {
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
        if (lines.Length == 0) { Plain(this, box.GetCenter() + new Vector2(0, 5), "Nothing in production", 16, new Color(Quiet, 0.8f), HorizontalAlignment.Center); return; }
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
            string says = ready ? "READY" : stuck ? "STUCK" : StateOf(job) is var state && state.Contains(':') ? state : "NEXT";
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 4), says, 14, ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Center, Title);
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
        string says = ready ? "READY" : stuck ? "STUCK" : StateOf(job) is var state && state.Contains(':') ? state : "NEXT";
        if (narrow)
        {
            float left = photo.End.X + 6;
            Plain(this, new Vector2((left + box.End.X - 4) / 2, box.Position.Y + 23), says, 19, ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Center, Title);
            if (!ready) Bar(this, new Rect2(left, box.End.Y - 12, box.End.X - left - 6, 6), job.Share, stuck ? Gold : Sea);
            if (count > 1) { Part(this, new Rect2(photo.End.X - 18, photo.Position.Y + 1, 17, 17), new Color("4fb4f0")); Plain(this, new Vector2(photo.End.X - 9.5f, photo.Position.Y + 15), $"{count}", 14, Dark, HorizontalAlignment.Center, Strong); }
            WorkButton(box, job, type, ready, stuck);
            return;
        }
        float x = photo.End.X + 7, room = box.End.X - x - 5;
        Plain(this, new Vector2(x, box.Position.Y + 16), Fit(count > 1 ? $"{count} {type.Name}" : type.Name, 15, room), 15, Ink, font: Title);
        Plain(this, new Vector2(box.End.X - 6, box.Position.Y + 34), says, 18, ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Right, Title);
        if (!ready) Bar(this, new Rect2(x, box.Position.Y + 24, room - Wide(says, 18, Title) - 8, 6), job.Share, stuck ? Gold : Sea);
        WorkButton(box, job, type, ready, stuck);
    }

    private void WorkButton(Rect2 box, JobView job, UnitType type, bool ready, bool stuck) => Button(box, press =>
    {
        if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type);
        else if (ready) Battle.StartPlacing(job.Type);
        else if (type.Tab != Battle.OpenTab) Battle.OpenPage(type.Tab);
    }, new Tip(type.Name, ready ? "Ready. Click to find a place for it." : (stuck ? StateOf(job)[..1] + StateOf(job)[1..].ToLower() + ". " : "") + "Click opens its page. A right-click cancels one and pays back."));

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

    private void PaintTool(Rect2 box, Tool tool, string icon, string name, Act act, string text)
    {
        bool lit = Battle.Tool == tool;
        KeyBox(this, box, Hovers(box), lit);
        Icon(this, icon, box.Position + new Vector2(24, 18), 21, lit ? Dark : Ink);
        Plain(this, box.Position + new Vector2(42, 25), name, 19, lit ? Dark : Ink, font: Title);
        KeyName(this, act, box, new Vector2(box.End.X - 10, box.Position.Y + 24), box.Size.X - 60 - Wide(name, 19, Title), lit ? Dark : Gold, HorizontalAlignment.Right);
        Button(box, _ => Battle.TakeTool(tool), new Tip(Keys.Of(act).Name, text, act));
        _keys[act] = box;
    }

    // ---- In time for the tide? ----

    /// <summary>The sign of a unit that would find the sea against it when it is ready, or nothing.</summary>
    private string? Late(UnitType type, int ready) => Battle.Tides.Still ? null : type.Mover switch
    {
        Mover.Land when Battle.Tides.Phase(ready) != TidePhase.Ebb => "drowns", Mover.Ship when Battle.Tides.Phase(ready) != TidePhase.Flood => "anchor", _ => null,
    };

    /// <summary>Whether a unit is ready in time, in one sentence.</summary>
    public static string InTime(UnitType type, int tick, int ready, SeaClock sea)
    {
        TidePhase phase = sea.Phase(ready);
        if (sea.Still && type.Mover is (Mover.Land or Mover.Ship)) return phase == TidePhase.Ebb
            ? type.Mover == Mover.Land ? "The flats stay dry for the whole match." : "The flats stay dry for the whole match: it sails only in the deep channels."
            : type.Mover == Mover.Ship ? "The flats carry ships for the whole match." : "The flats stay under water for the whole match: it drives only on high ground.";
        return type.Mover switch
        {
            Mover.Land when phase == TidePhase.Ebb => $"Then the flats stay dry for {Minutes(sea.TicksUntil(TidePhase.Rising, ready))}.",
            Mover.Land => $"Then the flats are under water, until {Minutes(ready + sea.TicksUntil(TidePhase.Ebb, ready) - tick)} from now.",
            Mover.Ship when phase == TidePhase.Flood => $"Then the flats carry ships for {Minutes(sea.TicksUntil(TidePhase.Falling, ready))}.",
            Mover.Ship => $"The flats carry ships from {Minutes(ready + sea.TicksUntil(TidePhase.Flood, ready) - tick)} on.",
            Mover.Hover when type.Swims > 0 => "It drives on land and swims slowly through the sea.",
            Mover.Hover when type.Stilts => "It walks through the sea on its long legs.",
            Mover.Hover => "It goes over land and sea.",
            Mover.Foot when type.Skates => "It walks over the flats at every tide.",
            Mover.Foot when phase is TidePhase.Flood or TidePhase.Rising => "The flats are under water then. Infantry can swim, but slowly and without its weapons.",
            Mover.Foot => "Then it can walk over the flats.",
            Mover.Air => "The sea does not matter to it.",
            _ => "",
        };
    }

    private TipCard Describe(BaseView own, UnitType type, int tick, int place)
    {
        Color soft = new("c9dae2");
        string why0 = own.Why(type.Index);
        var facts = new List<(string, string, Color)> { ("vent", $"{own.Price[type.Index]:N0}", own.Money < own.Price[type.Index] ? Bad : Gold), ("clock", Minutes(!type.IsBuilding && own.Ticks[type.Index] > 0 && why0 == "" ? own.Ticks[type.Index] : type.BuildTicks), soft) };
        if (type.Supply > 0) facts.Add(("tank", $"{type.Supply}", soft));
        if (type.Power != 0) facts.Add(("ability", type.Power > 0 ? $"+{type.Power}" : $"{type.Power}", type.Power > 0 ? Good : new Color("8fd6ff")));
        if (type.Damage > 0) facts.Add(("attack", $"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m", soft));

        // A unit first says only what decides whether to order it. Alt shows the rest.
        bool all = type.IsBuilding || Input.IsKeyPressed(Key.Alt);
        var lines = new List<(string, string, Color)>();
        if (type.Damage > 0)
        {
            string[] names = ["infantry", "light vehicles", "tanks", "ships", "aircraft"];
            int most = Enumerable.Range(0, 5).Max(a => type.Prefers[a]);
            string best = string.Join(" and ", Enumerable.Range(0, 5).Where(a => type.Prefers[a] == most).Take(2).Select(a => names[a])), not = string.Join(" and ", Enumerable.Range(0, 5).Where(a => type.Prefers[a] == 0).Select(a => names[a]));
            lines.Add(("Best against", char.ToUpper(best[0]) + best[1..], Good));
            if (not != "" && all) lines.Add(("Cannot hit", not, Quiet));
        }
        if (type.Beware != "") lines.Add(("Beware of", type.Beware.TrimEnd('.'), Bad));
        if (type.Ability.Name != "" && all) lines.Add(("Ability", $"{type.Ability.Name}: {type.Ability.Text}", Gold));
        if (all && type.AtEbb != "" && Battle.Tides.Speed != SeaSpeed.HighWater) lines.Add(("At Ebb", type.AtEbb.TrimEnd('.'), Gold));
        if (type.AtFlood != "" && Battle.Tides.Speed != SeaSpeed.LowWater) lines.Add(("At Flood", type.AtFlood.TrimEnd('.'), Late(type, tick + Math.Max(0, own.Ticks[type.Index])) == null ? Sea : Gold));
        if (Country.Find(type.Army) is { } owner) lines.Add(("Only for", Nation.Find(owner.Id)?.Name ?? owner.Id, Gold));
        if (type.Income > 0) lines.Add(("Earns", $"{Battle.Match.IncomeOf(Battle.Player, type.Index):N0} a minute{(type.OnVent ? ", on a vent that you hold" : "")}", Gold));
        if (own.Makes(type) is { Length: > 0 } makes) lines.Add(("Makes", string.Join(", ", makes.Select(t => Battle.Match.World.Types[t].Name)), Good));
        if (type.IsBuilding && !type.OnVent) lines.Add(("Ground", type.OnWater ? Battle.Tides.Still ? "Deep water" : "Water that is deep at every tide" : "Dry ground. Where it floods it needs sea legs", Sea));

        string why = why0;
        (string state, Color colour) = why != "" ? (why, new Color("ffc46b")) : own.LacksCommand && type.Index == own.Command ? ("Any building that makes units can build it now", Good) : own.Money < own.Price[type.Index] && own.Income == 0 ? ("Enough brine-fire when you hold a vent", Bad)
            : all && !type.IsBuilding && own.Ticks[type.Index] >= 0 ? ($"{InTime(type, tick, tick + own.Ticks[type.Index], Battle.Tides)}", Sea) : ("", soft);
        return new TipCard([.. facts], [.. lines], state, colour, type.IsBuilding ? NumberOf(place) is { Length: 1 } number ? $"Hold {Keys.Name(Pages.First(p => p.Tab == type.Tab).Act)} and press {number}: order.  Right-click: cancel" : "Right-click: cancel, pays back" : all ? "Shift-click: order 5.  Right-click: cancel" : $"Shift-click: order 5.  {Keys.AltName}: more about it");
    }
}
