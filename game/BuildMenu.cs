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
    protected override double Rests => 0.1;
    /// <summary>How many units a click with Shift orders.</summary>
    public const int WithShift = 10;
    /// <summary>All pages have one grid of cards of one size. A longer page has several leaves of twelve.</summary>
    public const int Columns = 3, Most = 12;
    private const int Gap = 6, Side = 8, Tabs = 48, Tooth = 42, Name = 34;
    private int _leaf;                              // which part of a very long page is open
    private Tab _leafOf;
    private static readonly string[] Titles = [N("BASE"), N("DEFENCE"), N("SOLDIERS"), N("VEHICLES"), N("AIRCRAFT"), N("SHIPS")];
    private static readonly (Tab Tab, string Icon, Act Act)[] Pages =
        [(Tab.Structures, "base", Act.Structures), (Tab.Defences, "shield", Act.Support), (Tab.Infantry, "person", Act.Infantry), (Tab.Vehicles, "tank", Act.Vehicles), (Tab.Aircraft, "plane", Act.Aircraft), (Tab.Ships, "ship", Act.Ships)];

    /// <summary>The pictures and buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<int, Rect2> Pictures => _pictures;
    public IReadOnlyDictionary<Act, Rect2> Buttons => _keys;
    /// <summary>How many signs of missing power are on it, for the self-test.</summary>
    public int Slowed { get; private set; }
    /// <summary>What the picture at a point makes, or -1.</summary>
    public int At(Vector2 point) { foreach ((int type, Rect2 box) in _pictures) if (box.HasPoint(point)) return type; return -1; }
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
    /// <summary>For the self-test: what waits, and for which building that has no place yet.</summary>
    public IReadOnlyDictionary<int, int> WaitsFor => _waitsFor;
    private readonly Dictionary<int, int> _waitsFor = [];
    /// <summary>For the self-test: the cards that show a lock now.</summary>
    public IReadOnlySet<int> Locks => _locks;
    /// <summary>The card that says that no vent is free for it, or -1, for the self-test.</summary>
    public int NoVent { get; private set; } = -1;
    private readonly HashSet<int> _locks = [];
    private readonly Dictionary<int, Rect2> _pictures = [];
    private readonly Dictionary<Act, Rect2> _keys = [];

    protected override void Paint(Snapshot now)
    {
        _pictures.Clear();
        _waitsFor.Clear();
        _locks.Clear();
        NoVent = -1;
        Slowed = 0;
        _keys.Clear();
        if (Battle.Base is not { } own) return;
        Rect2 above = Hud.Part<ResourcePanel>().Frame;
        int[] offers = Stuffed ?? Battle.Offered(Battle.OpenTab);
        // The tools stand where one builds: with the base and the defences. Their keys work everywhere. The page is only as high as its cards need.
        bool tools = Battle.OpenTab is Tab.Structures or Tab.Defences;
        float x = above.Position.X + Side, room = above.Size.X - 2 * Side, y = above.End.Y + 4 + Tabs + (tools ? 6 + Tooth : 0) + Name;
        (float high, int leaves) = LayOut(offers.Length, Size.Y - 8 - (above.End.Y + 4 + Tabs + 6 + Tooth + Name));
        if (_leafOf != Battle.OpenTab) (_leafOf, _leaf) = (Battle.OpenTab, 0);
        _leaf = Mathf.PosMod(_leaf, leaves);
        int first = _leaf * Most, shown = Math.Min(offers.Length - first, Most), rows = leaves > 1 ? Most / Columns : Math.Max(1, (offers.Length + Columns - 1) / Columns);
        Foot = Math.Min(Size.Y, y + rows * (high + Gap) - Gap + 12);
        var box = new Rect2(above.Position.X, above.End.Y, above.Size.X, Foot - above.End.Y);
        Area(box);
        PaintPages(own, new Vector2(x, above.End.Y + 4), room);

        // The tools: a sign and a word, all of one size. They stand below the name, so that the name and the star beside it are at one place on every page.
        float third = (room - 2 * Gap) / 3, head = above.End.Y + 4 + Tabs + Name, line = head + 2;
        int letters = Tools.Min(t => Menu.Letters(Keys.Of(t.Act).Name, Kit.Small, third - 42, Strong, true));
        for (int n = 0; tools && n < Tools.Length; n++) PaintTool(new Rect2(x + FromStart(n, Tools.Length) * (third + Gap), line, third, Tooth), Tools[n].Tool, Tools[n].Icon, Tools[n].Act, letters);

        // The name of the open page, and the key for its other leaves. The star of the powers has the end of this line.
        Turn(this, box);
        int open = Array.FindIndex(Pages, p => p.Tab == Battle.OpenTab);
        string called = Pad.InUse ? $"{Pad.Sign(PadKey.Build)} {T(Titles[open])}" : T(Titles[open]); // no text
        float free = room - (Hud.Part<BoonBar>().Shows ? BoonBar.KeyWide + Gap : 0);
        Plain(this, new Vector2(x + 2, head - 8), called, Menu.Letters(called, Kit.Text, free - (leaves > 1 ? 76 : 4), Title, true), Ink, font: Title);
        LeafKey = default;
        if (leaves > 1) PaintLeafKey(own, [.. offers[..first], .. offers[(first + shown)..]], new Rect2(x + free - 68, head - Name + 3, 68, Name - 6), leaves);
        Straight(this); // pages, tools and pictures begin at the side where reading begins
        float wide = (room - (Columns - 1) * Gap) / Columns;
        Rect2 Place(int n) => new(x + FromStart(n % Columns, Columns) * (wide + Gap), y + n / Columns * (high + Gap), wide, high);
        bool held = IsHeld(Battle.OpenTab);
        SizeNames(offers, wide - 10);
        // All cards, then all pictures, and only then what lies on them: so the graphics card gets one call for all grounds.
        Card[] cards = [.. Enumerable.Range(0, shown).Select(n => Read(own, offers[first + n], Place(n)))];
        foreach (Card card in cards)
        {
            DrawRect(card.Box, card.Placing ? Kit.Lit : Kit.Steel);
            DrawRect(card.Picture, PhotoGround);
        }
        foreach (Card card in cards)
            Photo(this, card.Type, card.Picture, card.Stands || card.Dear || card.Full || card.Waits ? new Color(0.72f, 0.74f, 0.78f) : card.Can ? Bright : new Color(0.50f, 0.58f, 0.66f),
                grey: card.Stands ? 0 : card.Can ? card.Dear || card.Full || card.Waits ? 0.5f : 0 : 0.85f, ground: false);
        for (int n = 0; n < shown; n++)
        {
            PaintCard(now, own, cards[n], first + n);
            if (held && NumberOf(first + n) is { } number)
            {
                Look.Cap(this, Place(n).GetCenter() - new Vector2(CapWide(number, Kit.Title) / 2, 26), number, Kit.Title);
            }
        }
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), T("Not in this match"), Kit.Small, Quiet, HorizontalAlignment.Center);
    }

    /// <summary>"1/2" and an arrow. What is ready on the other leaves shows here as on the key of another page.</summary>
    private void PaintLeafKey(BaseView own, int[] others, Rect2 key, int leaves)
    {
        KeyBox(this, key, Hovers(key));
        Plain(this, new Vector2(key.GetCenter().X - 2, key.End.Y - 6), $"{_leaf + 1}/{leaves}", Kit.Small, Ink, HorizontalAlignment.Center, Title); // no text
        Icon(this, "right", new Vector2(key.End.X - 14, key.GetCenter().Y), 16, Ink);
        if (own.Jobs.Any(j => j.State == JobState.Ready && others.Contains(j.Type))) ReadyDot(this, key);
        Button(key, press => NextLeaf(press.ButtonIndex == MouseButton.Right ? -1 : 1), new Tip(T("More"), T("The rest of this page")));
        LeafKey = Seen(key);
    }

    private static readonly (Tool Tool, string Icon, Act Act)[] Tools = [(Tool.Wall, "wall", Act.Wall), (Tool.Repair, "repair", Act.Repair), (Tool.Sell, "sell", Act.Sell)];

    /// <summary>How high a card is, and on how many leaves so many stand. Four rows always have room, also below the tools, so that a card is as large on every page.</summary>
    public static (float High, int Leaves) LayOut(int count, float room) => (Math.Min(118, room * Columns / Most - Gap), Math.Max(1, (count + Most - 1) / Most));

    /// <summary>Whether the key of the open page is held down: then the numbers choose pictures and no groups.</summary>
    public static bool IsHeld(Tab open) => Keys.Holds(Pages.First(p => p.Tab == open).Act);

    /// <summary>The number for a picture while the key of its page is held: 1 to 9, 0 for the tenth, and with Shift ten more.</summary>
    public static string? NumberOf(int place) => place >= 20 ? null : (place >= 10 ? "+" : "") + (place + 1) % 10;

    /// <summary>The place of the nth of so many side by side: counted from the right where people read from there.</summary>
    public static int FromStart(int n, int many) => Language.Rtl ? many - 1 - n : n;

    private void PaintPages(BaseView own, Vector2 at, float room)
    {
        float wide = (room - Gap * 5) / 6;
        for (int n = 0; n < Pages.Length; n++)
        {
            (Tab tab, string icon, Act act) = Pages[n];
            var key = new Rect2(at + new Vector2(FromStart(n, Pages.Length) * (wide + Gap), 0), wide, Tabs);
            bool open = tab == Battle.OpenTab, some = own.Offers(tab).Length > 0;
            JobView[] jobs = [.. own.Jobs.Where(j => Battle.Match.World.Types[j.Type].Tab == tab)];
            int ready = jobs.FirstOrDefault(j => j.State == JobState.Ready, new JobView(-1, -1, default, 0, 0)).Type;
            Part(this, key, open ? Kit.Lit : new Color(0.62f, 0.80f, 0.90f, Hovers(key) ? 0.18f : 0), open ? Kit.Chosen : null, 1.5f);
            // A building that is ready stops all the others behind it, so its page is green as a whole and not only by a dot.
            bool calls = ready >= 0 && !open && Battle.Match.World.Types[ready].IsBuilding;
            // It breathes calmly, for it holds up all that waits behind it until it has a place.
            float breath = 0.5f + 0.5f * Mathf.Sin((float)Clock * 3);
            if (calls) Part(this, key, new Color(Good, (Hovers(key) ? 0.38f : 0.22f) + 0.2f * breath), Good, 2);
            Icon(this, icon, key.GetCenter() + new Vector2(0, 4), 30, new Color(open || calls ? Ink : Quiet, some ? 1 : 0.35f));
            if (ShowsKeys) KeyName(this, act, key, new Vector2(key.End.X - 4, key.Position.Y + 17), wide - 28, KeyInk(key), HorizontalAlignment.Right, Kit.Small);
            // Only what is ready calls from here. What is made, how many and how far, stands on the cards.
            string about = "";
            if (ready >= 0) { Disc(this, key.Position + new Vector2(10, 10), calls || Battle.Match.World.Types[ready].IsBuilding ? 5 + 2 * breath : 5, Good); about = T("Ready. Click to place it."); }
            else if (!open && jobs.Length > 0 && jobs.All(IsStuck)) about = WhyStuck(jobs.MaxBy(j => j.Share).State);
            if (own.LowPower && tab == Tab.Defences && own.DefenceOut) { PowerBar.Starved(this, key.End - new Vector2(10, 12), 9); Slowed++; }
            if (open) DrawRect(new Rect2(key.Position.X + 3, key.End.Y - 4, wide - 6, 2), Sea);
            Button(key, _ =>
            {
                Battle.OpenPage(tab);
                if (ready >= 0 && Battle.Placing != ready) Battle.StartPlacing(ready); // one press is enough, from any page
            }, new Tip(Keys.Of(act).Name, some ? about : T("Not in this match."), act));
            _keys[act] = key;
        }
    }

    /// <summary>Something is ready behind this key.</summary>
    internal static void ReadyDot(CanvasItem on, Rect2 key) => Disc(on, key.Position + new Vector2(9, 9), 5, Good);

    /// <summary>The light of what can be had. The pictures were taken in the evening, and on a small card that is too dark.</summary>
    private static readonly Color Bright = new(1.18f, 1.17f, 1.14f);

    /// <summary>The height of the bar of a work, at the lower edge of what it belongs to.</summary>
    private const float Thin = 5;

    /// <summary>How a thing stands on its card.</summary>
    private readonly record struct Card(UnitType Type, Rect2 Box, Rect2 Picture, string[] Called, JobView[] Jobs, int Count, int Ready, bool Has, bool Full, bool Can, bool Placing, bool Dear, bool Stands, bool Waits);

    private const float LineHigh = 24, NameHigh = 19;

    private Card Read(BaseView own, int index, Rect2 box)
    {
        UnitType type = Battle.Match.World.Types[index];
        JobView[] jobs = [.. own.Jobs.Where(j => j.Type == index)];
        int count = jobs.Length + Battle.Waiting(index), ready = jobs.Count(j => j.State == JobState.Ready);
        bool has = own.Has(index), full = own.Lack[index] == Lack.QueueFull && count == 0, can = own.Lack[index] is Lack.None or Lack.QueueFull || count > 0 || has;
        // A beginner knows no name yet: his units show only what they look like and cost, and the name is in the card under the mouse.
        string[] called = Battle.OpenTab != Tab.Structures && Newcomer.IsEased(Battle.Match.Setup) ? [] : _names[index];
        // The picture is as large as it can be: only the last line of the name has a strip of its own, a first one lies on the foot of the picture.
        float strip = called.Length == 0 ? LineHigh + 4 : NameHigh + (Language.Rtl ? 11 : 7); // Arabic letters go further down
        return new Card(type, box, new Rect2(box.Position, box.Size.X, box.Size.Y - strip), called, jobs, count, ready, has, full, can,
            Battle.Placing == index || Battle.Comes == index,
            can && !has && count == 0 && own.Money < own.Price[index],
            has || !can && own.Lack[index] == Lack.OnlyOne, // it is there already, and there can be only one
            ready == 0 && jobs.Length > 0 && jobs.All(j => j.State is JobState.NoMoney or JobState.Waiting) && jobs.Any(j => j.State == JobState.NoMoney)); // for money: as pale as what is too dear
    }

    /// <summary>What lies on the picture of a card.</summary>
    private void PaintCard(Snapshot now, BaseView own, in Card card, int place)
    {
        (UnitType type, Rect2 box, Rect2 picture, string[] called, JobView[] jobs, int count, int ready, _, bool full, bool can, bool placing, bool dear, bool stands, _) = card;
        int index = type.Index;
        // The price, the time or what stops it is a small tag at the upper right, how many at the upper left. The progress is a thin bar below all of it.
        const float lineHigh = LineHigh, nameHigh = NameHigh;
        bool named = called.Length > 0;
        Rect2 line = new(box.Position.X, named ? box.Position.Y : box.End.Y - lineHigh, box.Size.X, lineHigh);
        if (Hovers(box)) DrawRect(box, Pointed);
        Turn(this, box);
        Color words = Ink, ink = Quiet; // only the picture of what cannot be had is dark
        string says = "", sign = "";
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        var foot = new Rect2(box.Position.X, box.End.Y - Thin, box.Size.X, Thin);
        if (ready > 0)
        {
            DrawRect(foot, Good);
            (says, ink) = (T("READY"), Good);
        }
        else if (count > 0)
        {
            bool runs = job.Type < 0 || IsTime(job) || job.State == JobState.Waiting;
            Bar(this, foot, job.Type < 0 ? 0 : job.Share, runs ? Ink : Quiet);
            // While all goes well there is the time, else what stops it. That the money is gone the money says, in red.
            says = job.Type < 0 || job.State == JobState.NoMoney || job.State == JobState.Waiting && job.Share == 0 ? "" : StateOf(job);
            ink = Ink;
            if (own.LowPower && says != "" && IsTime(job)) sign = "slow"; // no text
        }
        else if (stands) says = type.Upgrade != null ? T("Done").Caps() : T("BUILT");
        else if (!can) { sign = "lock"; _locks.Add(index); } // what opens it stands large in the card under the mouse
        else
        {
            (says, ink) = ($"{own.Price[index]:N0}", dear ? Bad : full ? Quiet : Ink); // a full queue is no lock: it only takes nothing more now
            if (type.Upgrade != null) sign = "rise"; // so that nobody takes it for one more unit
        }
        float left = box.Position.X + 5, right = box.End.X - 5;
        int letters = called.Aggregate(_letters, (size, part) => Menu.Letters(part, size, box.Size.X - 10, Title, true));
        if (called.Length > 1) DrawRect(new Rect2(box.Position.X, picture.End.Y - nameHigh - 3, box.Size.X, nameHigh + 3), new Color(Kit.Steel, 0.88f));
        // How many stands there too: the tag leaves it its room.
        float free = right - left - (sign == "" ? 0 : 20) - (named && (count > 1 || count == 1 && says == "") ? Wide($"×{count}", Kit.Small, Title) + 12 : 0);
        int size = says == "" ? Kit.Small : Menu.Letters(says, named ? 20 : Kit.Text, free, Title, true);
        if (named && (says != "" || sign != ""))
        {
            float tag = (says == "" ? 0 : Wide(says, size, Title) + 10) + (sign == "" ? 0 : says == "" ? 26 : 20);
            DrawRect(new Rect2(box.End.X - tag, line.Position.Y, tag, 23), new Color(Dark, 0.88f));
        }
        // All plates first and then all words: each change between them is one more call for the graphics card.
        for (int n = 0; n < called.Length; n++)
            Plain(this, new Vector2(left, picture.End.Y + 16 - (called.Length - 1 - n) * nameHigh + (!Language.Rtl ? 0 : 2)), called[n], letters, words, font: Title);
        if (says != "") Plain(this, new Vector2(right, line.End.Y - (!Language.Rtl || named && !says.Any(char.IsLetter) ? 7 : says.Any(char.IsLetter) ? named ? 8 : 11 : 6)), says, size, ink, HorizontalAlignment.Right, Title);
        float signAt = says == "" ? right - 8 : named ? right - Wide(says, size, Title) - 12 : left + 8;
        if (sign == "slow") { PowerBar.Starved(this, new Vector2(signAt, line.GetCenter().Y - 1), 9); Slowed++; } // no text
        else if (sign != "") Icon(this, sign, new Vector2(signAt, line.GetCenter().Y - 1), 18, sign == "rise" ? Sea : Quiet);
        if (count > 1 || count == 1 && says == "") Count(this, box.Position, count);
        // It waits for a building that is ready and has no place yet: that one, small and with the green of what is ready.
        if (ready == 0 && says == "" && job is { Type: >= 0, State: JobState.Waiting, Share: 0 } && own.Jobs.FirstOrDefault(j => j.State == JobState.Ready && Battle.Match.World.Types[j.Type] is { IsBuilding: true } holds && holds.Tab == type.Tab, new JobView(-1, -1, default, 0, 0)).Type is >= 0 and var before)
        {
            var small = new Rect2(named ? new Vector2(line.End.X - 47, line.Position.Y + 3) : line.End - new Vector2(47, 27), 44, 22);
            Photo(this, Battle.Match.World.Types[before], small, Colors.White);
            DrawRect(small, Good, false, 1.5f);
            _waitsFor[index] = before;
        }

        // It could not stand anywhere: a finished one holds up all that waits behind it, and that was only told when it was in the hand already.
        if (type.OnVent && can && job.Type < 0 && Battle.FreeVent() == null)
        {
            Vector2 at = new(picture.Position.X + 14, picture.Position.Y + 14); // nothing of it is ordered, so no number stands there
            DrawCircle(at, 12, new Color(Dark, 0.9f), true, -1, true);
            DrawArc(at, 12, 0, Mathf.Tau, 28, Bad, 2, true);
            Icon(this, "vent", at, 15, Bad);
            NoVent = index;
        }

        Straight(this);
        // Without a command structure this is what everything waits for.
        if (own.LacksCommand && own.Rescue < 0 && index == own.Command && count == 0)
        {
            line = new Rect2(box.Position.X, box.Position.Y, box.Size.X, lineHigh);
            DrawRect(line, Gold.Darkened(0.05f));
            Plain(this, new Vector2(line.GetCenter().X, line.End.Y - 7), T("BUILD THIS"), Menu.Letters(T("BUILD THIS"), Kit.Small, line.Size.X - 8, Title, true), Dark, HorizontalAlignment.Center, Title);
            DrawRect(box.Grow(1), Gold, false, 3);
        }
        DrawRect(box, placing ? Sea : ready > 0 ? Good : new Color(Line, 0.3f), false, placing ? 3 : ready > 0 ? 2 : 1);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index, press.ShiftPressed ? WithShift : 1);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding && type.Upgrade == null ? WithShift : 1);
        }, type.Upgrade is { } better ? new Tip(better.Name, Opens(own, index) == null ? better.Text : "", null, Describe(own, better)) : new Tip(type.Name, Opens(own, index) == null && Tells(type) ? type.Job : "", null, Describe(own, type, now.Tick, place)));
        _pictures[index] = box;
    }

    /// <summary>Whether its card says in a sentence what it is for. Of who fights the two lines about its targets say that, and the sentence comes with Alt; a building that makes something shows pictures of it.</summary>
    private static bool Tells(UnitType type) => Input.IsKeyPressed(Key.Alt) || type.Strong == "" && type.Makes.Length == 0;

    /// <summary>What a job is doing, in one or two words, or the time it still takes.</summary>
    public static string StateOf(JobView job) => job.State switch { JobState.NoMoney => T("NO MONEY"), JobState.MapFull => T("UNIT LIMIT"), JobState.NoPad => T("NO ROOM"), JobState.WaitsForEbb => T("WAITS FOR SEA"), JobState.NeedsBuilding => T("STOPPED"), JobState.Ready => T("READY"), JobState.Waiting when job.Share == 0 => T("WAITS"), _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };

    /// <summary>All goes well with a job, and only its time is told.</summary>
    private static bool IsTime(JobView job) => job.State == JobState.Working || job.State == JobState.Waiting && job.Share != 0;

    private static bool IsStuck(JobView job) => job.State is JobState.NoMoney or JobState.MapFull or JobState.NoPad or JobState.NeedsBuilding;

    // All names of a page have one size: the largest with which each of them has room in one line or in two. It is never below the smallest size of the panels: then a single long word gets smaller alone.
    private readonly Dictionary<int, string[]> _names = [];
    private int _letters, _sized;

    private void SizeNames(int[] offers, float room)
    {
        var all = new HashCode();
        foreach (int type in offers) all.Add(type);
        all.Add(room);
        all.Add(Language.Now.Id);
        if (_sized == all.ToHashCode() && offers.All(_names.ContainsKey)) return;
        _sized = all.ToHashCode();
        // Two lines of Arabic would touch each other when they are larger.
        for (_letters = Kit.Text; ; _letters--)
        {
            foreach (int type in offers) _names[type] = InLines(T(Battle.Match.World.Types[type].Name), _letters, room);
            if (_letters <= Kit.Small || offers.All(t => _names[t].All(line => Wide(line, _letters, Title) <= room) && (!Language.Rtl || _names[t].Length == 1))) return;
        }
    }

    /// <summary>A name in one line where it has room, else in two. Chinese and Japanese may break anywhere.</summary>
    private static string[] InLines(string name, int letters, float room)
    {
        if (Wide(name, letters, Title) <= room) return [name];
        string[][] ways = [.. Enumerable.Range(1, Math.Max(0, name.Length - 2)).Where(n => name[n] == ' ' || name[n - 1] == '-' || name[n] is >= '\u3040' and < '\uac00' && name[n] != 'ー').Select(n => new[] { name[..n], name[n..].TrimStart() })];
        return ways.Length == 0 ? [name] : ways.MinBy(l => l.Max(part => Wide(part, letters, Title)))!;
    }

    private static string WhyStuck(JobState state) => state switch { JobState.NoMoney => T("No money."), JobState.MapFull => T("Unit limit."), JobState.NoPad => T("No room."), _ => T("Stopped.") };

    private void PaintTool(Rect2 box, Tool tool, string icon, Act act, int letters)
    {
        KeyBox(this, box, Hovers(box), Battle.Tool == tool);
        Turn(this, box);
        if (tool == Tool.Sell && Battle.AsksForLast) { DrawRect(box, new Color(Danger.Darkened(0.35f), 0.9f)); DrawRect(box, Danger, false, 2); }
        Icon(this, icon, box.Position + new Vector2(20, box.Size.Y / 2), 20, Ink);
        Plain(this, new Vector2(box.Position.X + 36, box.End.Y - 13), Keys.Of(act).Name, letters, Ink, font: Strong);
        // A key with a long name would lie on the word. The card under the mouse names it.
        if (ShowsKeys && (Keys.Short(act).Length == 1 || box.Position.X + 40 + Wide(Keys.Of(act).Name, letters, Strong) < box.End.X - 6 - Wide(Keys.Short(act), Kit.Small, Strong))) KeyName(this, act, box, new Vector2(box.End.X - 6, box.Position.Y + 16), box.Size.X - 14, KeyInk(box), HorizontalAlignment.Right, Kit.Small);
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

    /// <summary>When there will be enough money for it, or nothing. Nothing also for what is built already or is ready: that has its money.</summary>
    private static string MoneyIn(BaseView own, int type) => own.Money < own.Price[type] && own.Income > 0 && own.Jobs.All(j => j.Type != type) ? T($"Enough money in {Minutes((int)((own.Price[type] - own.Money) * 60L / own.Income + 1) * Tide.TicksPerSecond)}") : "";

    private TipCard Describe(BaseView own, Upgrade upgrade)
    {
        int type = upgrade.Type.Index;
        if (own.Has(type)) return new TipCard([], [], "", Good, "");
        List<(string, string, Color)> facts = [("vent", $"{own.Price[type]:N0}", own.Money < own.Price[type] ? Bad : Gold), ("clock", Minutes(own.Lack[type] == Lack.None ? own.Ticks[type] : upgrade.BuildTicks), Kit.Quiet)];
        List<(string, string, Color)> lines = Country.Find(upgrade.Army) is { } owner ? [(T("Only for"), Nation.Find(owner.Id)?.Name ?? owner.Id, Gold)] : [];
        string why = own.Why(type);
        return new TipCard([.. facts], [.. lines], why == "" ? MoneyIn(own, type) : why, Kit.Changed, own.Jobs.Any(j => j.Type == type) ? Pad.OrCancel(T("Right-click: cancel")) : "", Opens: Opens(own, type));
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
        if (type.Damage > 0 && World.IsAfloat(type) && Battle.Tides.Speed != SeaSpeed.LowWater) lines.Add((T("Range"), T($"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m, {Battle.Match.World.RangeAtHighWater(Battle.Player, type.Index) / 1000} m at high water"), Good));
        // Where the water never comes nobody drowns, and where it never goes no ship is left dry.
        if (type.Sea != "" && Battle.Tides.Speed != (type.Mover == Mover.Ship ? SeaSpeed.HighWater : SeaSpeed.LowWater))
        {
            bool late = Late(type, tick + Math.Max(0, own.Ticks[type.Index])) != null;
            if (late) drowns = lines.Count;
            if (late || all) lines.Add((T("Sea"), type.Sea, late ? Gold : Sea)); // only when the sea is in the way
        }
        if (type.Ability.Name != "" && all) lines.Add((T("Ability"), $"{T(type.Ability.Name)}: {T(type.Ability.Text)}", Gold));
        if (Country.Find(type.Army) is { } owner) lines.Add((T("Only for"), Nation.Find(owner.Id)?.Name ?? owner.Id, Gold));
        if (type.Income > 0) lines.Add((T("Earns"), T($"{Battle.Match.IncomeOf(Battle.Player, type.Index):N0} a minute"), Gold));
        if (type.OnVent && Battle.FreeVent() == null) lines.Add((T("Build it on"), T("Needs a vent that you hold"), Bad));
        if (type.OnWater && !type.OnVent) lines.Add((T("Build it on"), T("Deep water"), Sea)); // that all others stand on land goes without saying

        // Of a locked one only what opens it matters, and what it will cost.
        UnitType? opens = Opens(own, type.Index);
        if (opens != null) return new TipCard([.. facts], [], why0, Kit.Changed, "", Opens: opens);
        string why = why0;
        (string state, Color colour) = why != "" ? (why, Kit.Changed) : own.LacksCommand && type.Index == own.Command ? (T("Click to build it"), Good) : own.Money < own.Price[type.Index] && own.Income == 0 ? (Battle.Match.HasFields ? T("Not enough money") : T("You need a vent for money"), Bad) : MoneyIn(own, type.Index) is { Length: > 0 } soon ? (soon, Bad)
            : all && !type.IsBuilding && own.Ticks[type.Index] >= 0 ? ($"{InTime(type, tick, tick + own.Ticks[type.Index], Battle.Tides)}", Sea) : ("", soft);
        return new TipCard([.. facts], [.. lines], state, colour, type.IsBuilding || Pad.InUse ? own.Jobs.Any(j => j.Type == type.Index) ? Pad.OrCancel(T("Right-click: cancel")) : "" : all ? T($"Shift-click: order {WithShift}.  Right-click: cancel") : Settings.Has(Habit.Hints) ? T($"Shift-click: order {WithShift}.  {Keys.AltName}: more") : "", drowns, Makes: type.IsBuilding ? [.. own.Makes(type).Select(t => Battle.Match.World.Types[t])] : null);
    }

    /// <summary>The building that opens a locked card.</summary>
    private UnitType? Opens(BaseView own, int type) => own.Wanted(type) is >= 0 and var wanted ? Battle.Match.World.Types[wanted] : null;
}
