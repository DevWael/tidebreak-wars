using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A wheel of a controller: a button is held, a stick points, and letting go does it. The cross turns the pages. One wheel has the
/// orders, the other all that can be built, with the same pages as the build menu.
/// </summary>
public sealed partial class PadWheel(Battle battle, bool builds)
{
    /// <summary>One thing on a wheel.</summary>
    /// <param name="Short">Below the sign, in few letters.</param>
    /// <param name="Fact">Its price.</param>
    /// <param name="State">What it is doing, or why it cannot be had.</param>
    /// <param name="Repeats">It can be done several times while the wheel stays open.</param>
    private sealed record Item(string Name, Action Do, bool Works = true, string Icon = "", UnitType? Type = null, BoonKind? Boon = null, bool Lit = false, int Count = 0, string Fact = "", string State = "", bool Good = false, float Share = -1, Action? Cancel = null, bool Repeats = false, string Short = "", string Hint = "");
    private sealed record Page(string Name, string Icon, Item?[] Items, bool Calls = false, Tab Tab = Tab.None);

    private const int Most = 16, Outer = 336, Inner = 178;

    // ---- What stands where ----

    private static readonly (Tab Tab, string Name, string Icon)[] Tabs =
        [(Tab.Structures, N("Base"), "base"), (Tab.Defences, N("Defences"), "shield"), (Tab.Infantry, N("Soldiers"), "person"), (Tab.Vehicles, N("Vehicles"), "tank"), (Tab.Aircraft, N("Aircraft"), "plane"), (Tab.Ships, N("Ships"), "ship")];

    public static bool IsBuild(Act act) => act is >= Act.Structures and <= Act.Ships or Act.Sell or Act.Repair or Act.Wall or Act.Power or Act.Powers;

    // ---- In the hand ----

    public bool Builds => builds;
    /// <summary>What the stick points at, or -1.</summary>
    public int At { get; private set; } = -1;
    private Page[] _pages = [];
    private int _page;
    private double _clock;
    public int Pages => _pages.Length;
    /// <summary>What stands on the page now, for the self-test.</summary>
    public IReadOnlyList<string> Names => _pages.Length == 0 ? [] : [.. _pages[_page].Items.Select(i => i?.Name ?? "")];
    /// <summary>The way of the stick for one of them, for the self-test.</summary>
    public Vector2 WayTo(int item) => Vector2.Up.Rotated(item * Mathf.Tau / Slots);
    // On the pages of orders what lies opposite belongs together, so their number of places can be parted by four.
    private int Slots => _pages[_page].Items.Length is var many && builds ? Math.Max(many, 8) : Math.Max((many + 3) / 4 * 4, 8);

    public void Open()
    {
        Fill();
        if (builds) _page = Math.Max(0, Array.FindIndex(_pages, p => p.Tab == battle.OpenTab));
    }

    /// <summary>Everything as it is at this moment: money comes in, and buildings get ready, while the wheel is open.</summary>
    public void Fill()
    {
        _pages = builds ? BuildPages() : OrderPages();
        _page = Math.Clamp(_page, 0, Math.Max(0, _pages.Length - 1));
        if (_pages.Length == 0 || At >= _pages[_page].Items.Length || At >= 0 && _pages[_page].Items[At] == null) At = -1;
    }

    public void Turn(int step)
    {
        if (_pages.Length < 2) return;
        _page = (_page + step + _pages.Length) % _pages.Length;
        At = -1;
        if (_pages[_page].Tab is var tab && tab != Tab.None && tab != battle.OpenTab) battle.OpenPage(tab); else battle.Sounds.Play("click");
    }

    /// <summary>What was pointed at stays, also when the stick goes back to its middle.</summary>
    public void Point(Vector2 stick)
    {
        if (_pages.Length == 0 || stick.Length() < 0.55f) return;
        int slot = Mathf.PosMod(Mathf.RoundToInt(Vector2.Up.AngleTo(stick) / Mathf.Tau * Slots), Slots);
        At = slot < _pages[_page].Items.Length && _pages[_page].Items[slot] != null ? slot : -1;
    }

    /// <summary>Does it. Tells whether the wheel can stay open for more.</summary>
    public bool Choose()
    {
        if (At < 0) return false;
        Item item = _pages[_page].Items[At]!;
        item.Do(); // what cannot be had says why
        return item.Repeats;
    }

    /// <summary>The button for orders means something here: it takes one back, or saves a view.</summary>
    public bool TakesBack => builds || At >= 0 && _pages[_page].Items[At]!.Cancel != null;
    public void Cancel() { if (At >= 0) _pages[_page].Items[At]!.Cancel?.Invoke(); }

    // ---- Orders ----

    private Page[] OrderPages()
    {
        bool movers = battle.HasMovers, any = battle.Selected.Count > 0;
        int first = any ? battle.Selected.FirstOrDefault(i => battle.Now.Type[i] == battle.Subgroup, battle.Selected.First()) : -1;
        Stance? stance = movers ? battle.StanceOf(first) : null;
        var pages = new List<Page>();
        for (int page = 0, at = 0; page < Sheets.Length; at += Sheets[page++].Size)
        {
            // A place keeps its order, also when that means nothing now: then nothing stands there, and the others stay where the hand knows them.
            Item?[] items = [.. _places.AsSpan(at, Sheets[page].Size).ToArray().Select(act => IsThere(act) ? Of(act) : null)];
            if (items.Any(i => i != null)) pages.Add(new Page(Sheets[page].Name, Sheets[page].Icon, items));
        }
        if (battle.CanSign) pages.Add(new Page(N("Signs"), "eye", [.. SignMarks.All.Select(s => new Item(T(s.Name), () => battle.ShowSign(s.Kind, battle.PointerOnScreen ? null : battle.Pointer), Icon: s.Icon, Short: s.Name))]));
        return [.. pages];

        Item Of(Act act)
        {
            (string brief, string icon) = _looks[act];
            string name = act == Act.Scatter && battle.AnyoneInside ? T("Everybody out") : act == Act.Draw ? T("Draw a plan") : Shown(NameFor(act));
            int view = act - Act.View1;
            bool saves = act is >= Act.View1 and <= Act.View4;
            return new Item(name, () => PadHand.Do(battle, act), Works(act), icon, Lit: IsOn(act), Short: brief == "" ? NameFor(act) : brief,
                Repeats: act is Act.Slower or Act.Faster or Act.ZoomIn or Act.ZoomOut or Act.TurnLeft or Act.TurnRight or Act.NextType or Act.PreviousType or Act.NextHauler,
                Cancel: saves ? () => battle.SaveView(view) : null, Hint: saves ? $"{Pad.Sign(PadKey.Order)} {T("Save")}" : "");
        }

        bool IsThere(Act act) => battle.CanDo(act) && (!battle.Watching || !NeedsUnits(act)) && act switch
        {
            Act.NextHauler => battle.Match.HasFields && !battle.Watching, Act.AskAllies => battle.HasHelpers, Act.Draw => battle.CanDraw, Act.NextWave => battle.Now.Wave != null,
            Act.QuickSave or Act.QuickLoad => !battle.Watching, Act.LayMines => battle.CanLayMines, Act.AwaitTide => !battle.Tides.Still, _ => true,
        };

        bool Works(Act act) => act switch
        {
            Act.Stop or Act.SameType or Act.SameTypeAll or Act.NextType or Act.PreviousType or Act.Ability => any,
            _ when NeedsUnits(act) => movers, _ => true,
        };

        bool IsOn(Act act) => act switch
        {
            Act.Aggressive => stance == Stance.Aggressive, Act.Guard => stance == Stance.Guard, Act.HoldGround => stance == Stance.HoldGround, Act.HoldFire => stance == Stance.HoldFire,
            Act.GoHome => movers && battle.CaresOf(first), Act.OwnAbility => movers && battle.AutoOf(first), Act.Planning => battle.Planning, Act.Freeze => battle.Frozen,
            Act.HealthBars => Settings.Has(Habit.HealthBars), Act.TidePreview => PadHand.ShowsTide,
            Act.AttackMove => battle.Pending == OrderKind.AttackMove, Act.Patrol => battle.Pending == OrderKind.Patrol, Act.Escort => battle.Pending == OrderKind.Escort, Act.ReverseMove => battle.Pending == OrderKind.Reverse,
            Act.ForceMove => battle.Pending == OrderKind.Move, Act.ForceFire => battle.Pending == OrderKind.ForceFire, Act.LayMines => battle.Pending == OrderKind.LayMines, _ => false,
        };
    }

    // ---- Building ----

    private Page[] BuildPages()
    {
        if (battle.Base is not { } own || battle.Watching) return [];
        var pages = new List<Page>();
        foreach ((Tab tab, string name, string icon) in Tabs)
        {
            int[] offers = own.Offers(tab);
            if (offers.Length == 0) continue;
            bool ready = own.Jobs.Any(j => j.State == JobState.Ready && battle.Match.World.Types[j.Type].Tab == tab);
            int leaves = (offers.Length + Most - 1) / Most, each = (offers.Length + leaves - 1) / leaves;
            for (int leaf = 0; leaf < leaves; leaf++) pages.Add(new Page(name, icon, [.. offers.Skip(leaf * each).Take(each).Select(t => Made(own, t))], ready && leaf == 0, tab));
        }
        pages.Add(Powers());
        return [.. pages];
    }

    private Item Made(BaseView own, int index)
    {
        UnitType type = battle.Match.World.Types[index];
        JobView job = own.Jobs.Where(j => j.Type == index).OrderByDescending(j => j.State == JobState.Ready).ThenByDescending(j => j.Share).FirstOrDefault(new JobView(-1, -1, default, 0, 0));
        int count = own.Jobs.Count(j => j.Type == index) + battle.Waiting(index);
        bool ready = job.Type >= 0 && job.State == JobState.Ready, has = own.Has(index), can = own.Lack[index] == Lack.None || count > 0;
        string state = has ? "" : job.Type >= 0 ? BuildMenu.StateOf(job) : count > 0 ? T("ORDERED") : own.Why(index) is { Length: > 0 } why ? why : own.Ticks[index] >= 0 ? Minutes(own.Ticks[index]) : "";
        return new Item(type.Upgrade?.Name ?? type.Name, () => battle.Build(index), can && !has, Type: type, Lit: ready || has, Count: count, Fact: has ? "" : $"{own.Price[index]:N0}", State: state, Good: ready, Share: job.Type >= 0 && !ready ? job.Share : -1, Cancel: () => battle.CancelJob(index), Repeats: !ready && type.Upgrade == null);
    }

    /// <summary>What does not come out of a building: big weapons, the powers of the commander, and the tools for walls and buildings.</summary>
    private Page Powers()
    {
        var items = new List<Item>();
        if (battle.PowerOf(Battle.Player) is { } big)
            foreach (int index in big.Types)
                items.Add(new Item(battle.Match.World.Types[index].Name, () => { if (battle.Aiming != index) battle.AimStrike(index); }, big.Left <= 0 && !big.Held, Type: battle.Match.World.Types[index], State: big.Held ? T("Not enough power") : big.Left > 0 ? Minutes(big.Left + Tide.TicksPerSecond - 1) : T("READY"), Good: big.Left <= 0 && !big.Held));
        if (battle.Now.Boons is { } own)
        {
            foreach ((BoonKind kind, BoonLack lack, int rest) in own.Own)
                items.Add(new Item(BoonArt.NameOf(kind), () => { if (battle.BoonAim != kind) battle.TakeBoon(kind); }, lack == BoonLack.None, Boon: kind, Fact: $"{Boon.Of(kind).Price}", State: lack == BoonLack.None ? "" : rest > 0 ? Minutes(rest + Tide.TicksPerSecond - 1) : Battle.WordsFor(lack)));
            foreach (BoonKind kind in own.Offers) items.Add(new Item(BoonArt.NameOf(kind), () => battle.ChooseBoon(kind), Boon: kind, State: T("CHOOSE"), Good: true));
        }
        bool calls = items.Any(i => i.Good);
        foreach ((Act act, Tool tool, string icon) in (ReadOnlySpan<(Act, Tool, string)>)[(Act.Wall, Tool.Wall, "wall"), (Act.Repair, Tool.Repair, "repair"), (Act.Sell, Tool.Sell, "sell")])
            items.Add(new Item(Shown(Keys.Of(act).Name), () => { if (battle.Tool != tool) battle.TakeTool(tool); }, Icon: icon, Lit: battle.Tool == tool, Short: Keys.Of(act).Name));
        return new Page(N("Powers"), "rocket", [.. items], calls);
    }

    // ---- How it looks ----

    public void Paint(CanvasItem on, Vector2 size, double delta)
    {
        _clock += delta;
        if (_pages.Length == 0) return;
        Page page = _pages[_page];
        Vector2 middle = new(size.X / 2, size.Y / 2 + 34);
        on.DrawCircle(middle, Outer + 6, new Color(Dark, 0.86f), true, -1, true);
        on.DrawArc(middle, Outer + 5, 0, Mathf.Tau, 128, Brass, 2.5f, true);
        float step = Mathf.Tau / Slots;
        if (At >= 0) Sector(on, middle, At * step - Mathf.Pi / 2, step, new Color("24506f"), Gold);
        for (int n = 0; n < page.Items.Length; n++)
        {
            Vector2 at = middle + Vector2.Up.Rotated(n * step) * (Outer + Inner) / 2;
            if (page.Items[n] is { } item) PaintItem(on, item, at, n == At, page.Items.Length > 12 ? 80 : 92);
        }
        on.DrawCircle(middle, Inner, new Color(Dark, 0.96f), true, -1, true);
        on.DrawArc(middle, Inner, 0, Mathf.Tau, 96, new Color(Brass, 0.7f), 1.5f, true);
        PaintMiddle(on, page, middle);
        PaintPages(on, new Vector2(middle.X, middle.Y - Outer - 44));
    }

    private static void Sector(CanvasItem on, Vector2 middle, float at, float wide, Color fill, Color edge)
    {
        var shape = new List<Vector2>();
        const int steps = 10;
        for (int n = 0; n <= steps; n++) shape.Add(middle + Vector2.FromAngle(at - wide / 2 + wide * n / steps) * Outer);
        for (int n = steps; n >= 0; n--) shape.Add(middle + Vector2.FromAngle(at - wide / 2 + wide * n / steps) * Inner);
        on.DrawColoredPolygon([.. shape], fill);
        on.DrawPolyline([.. shape, shape[0]], edge, 3, true);
    }

    private void PaintItem(CanvasItem on, Item item, Vector2 at, bool hot, float wide)
    {
        float light = item.Works ? 1 : 0.42f;
        if (item.Type is { } type)
        {
            var picture = new Rect2(at - new Vector2(wide / 2, wide * 0.38f), wide, wide * 0.76f);
            Photo(on, type, picture, item.Works || item.Lit ? Colors.White : new Color(0.62f, 0.70f, 0.78f), grey: item.Works || item.Lit ? 0 : 0.85f);
            if (item.Share >= 0) Bar(on, new Rect2(picture.Position.X, picture.End.Y - 6, wide, 6), item.Share, Sea);
            if (item.Good) on.DrawRect(picture, new Color(Good, 0.14f + 0.12f * Mathf.Sin((float)_clock * 6)));
            on.DrawRect(picture, hot ? Gold : item.Good ? Good : new Color(Line, 0.6f), false, hot || item.Good ? 2.5f : 1.2f);
            if (item.Count > 0) Badge(on, new Vector2(picture.End.X - 12, picture.Position.Y + 12), $"{item.Count}");
            if (!item.Works && !item.Lit) Icon(on, "lock", new Vector2(picture.End.X - 13, picture.Position.Y + 13), 17, new Color(Ink, 0.85f));
            if (item.Lit && !item.Good) Icon(on, "check", picture.GetCenter(), 30, Good);
            return;
        }
        if (item.Boon is { } boon)
        {
            var picture = new Rect2(at - new Vector2(wide / 2, wide * 0.38f), wide, wide * 0.76f);
            Unmirrored(on, BoonArt.Of(boon), picture, new Color(light, light, light));
            on.DrawRect(picture, hot || item.Good ? Gold : BoonArt.ColourOf(boon), false, hot ? 3 : 1.6f);
            return;
        }
        PaintSign(on, item.Icon, at - new Vector2(0, 11), 42, item.Lit ? Gold : new Color(Brass.Lightened(0.3f), light));
        // On one line if it can be read there, otherwise on two.
        string brief = Shown(item.Short);
        string[] lines = Wide(brief, 16, Title) <= 104 ? [brief] : TwoLines(brief, 104, 17, Title);
        for (int n = 0; n < lines.Length; n++)
        {
            (string name, int letters) = Fit(lines[n], 104);
            Plain(on, at + new Vector2(0, 30 + n * 18), name, Math.Min(letters, lines.Length > 1 ? 16 : 18), new Color(item.Lit ? Gold : Ink, light), HorizontalAlignment.Center, Title);
        }
    }

    private static (string Text, int Size) Fit(string text, float room)
    {
        for (int size = 18; size >= 13; size--) if (Wide(text, size, Title) <= room) return (text, size);
        while (text.Length > 4 && Wide(text + "…", 13, Title) > room) text = text[..^1];
        return (text.TrimEnd() + "…", 13);
    }

    private static void Badge(CanvasItem on, Vector2 at, string text)
    {
        Part(on, new Rect2(at - new Vector2(12, 11), 24, 22), new Color("4fb4f0"));
        Plain(on, at + new Vector2(0, 6), text, 17, Dark, HorizontalAlignment.Center, Strong);
    }

    /// <summary>In the middle stands what is pointed at: its name, its price, and what it is doing.</summary>
    private void PaintMiddle(CanvasItem on, Page page, Vector2 middle)
    {
        if (At < 0) { Centred(on, middle + new Vector2(0, 10), Shown(page.Name).Caps(), 34, Ink); return; }
        Item item = page.Items[At]!;
        Centred(on, middle + new Vector2(0, item.Fact == "" && item.State == "" ? 10 : -34), Shown(item.Name).Caps(), 30, item.Works || item.Lit ? Ink : Quiet);
        if (item.Fact != "")
        {
            bool dear = battle.Base is { } own && item.Type is { } type && own.Money < own.Price[type.Index];
            float wide = Wide(item.Fact, 30, Title);
            Icon(on, item.Boon != null ? "best" : "vent", middle + new Vector2(-wide / 2 - 14, 2), 22, dear ? Bad : Gold);
            Plain(on, middle + new Vector2(4, 13), item.Fact, 30, dear ? Bad : Gold, HorizontalAlignment.Center, Title);
        }
        if (item.State != "") Centred(on, middle + new Vector2(0, 50), item.State, 21, item.Good ? Good : item.Works ? Sea : Gold, 26);
        if (item.Hint != "") Plain(on, middle + new Vector2(0, 108), item.Hint, 26, Ink, HorizontalAlignment.Center, Strong);
        else if (item.Repeats && item.Works && item.Cancel != null) Plain(on, middle + new Vector2(0, 108), $"{Pad.Sign(PadKey.Choose)} +    {Pad.Sign(PadKey.Order)} −", 26, Ink, HorizontalAlignment.Center, Strong);
    }

    /// <summary>In one line, or in two when it is long, never wider than the hole of the wheel.</summary>
    private static void Centred(CanvasItem on, Vector2 at, string text, int size, Color colour, int line = 32)
    {
        const float room = 2 * Inner - 60;
        int cut = text.Length / 2;
        for (int n = 0; n < text.Length / 2 && text[cut] != ' '; n++) cut = text.Length / 2 + (n % 2 == 0 ? n / 2 + 1 : -(n / 2) - 1);
        string[] lines = Wide(text, size, Title) > room && cut > 0 && cut < text.Length && text[cut] == ' ' ? [text[..cut], text[(cut + 1)..]] : [text];
        while (size > 13 && lines.Any(l => Wide(l, size, Title) > room)) size--;
        for (int n = 0; n < lines.Length; n++) Plain(on, at + new Vector2(0, (n - (lines.Length - 1) / 2f) * line), lines[n], size, colour, HorizontalAlignment.Center, Title);
    }

    private void PaintPages(CanvasItem on, Vector2 at)
    {
        if (_pages.Length < 2) return;
        const float side = 54, gap = 6;
        float wide = _pages.Length * (side + gap) - gap, x = at.X - wide / 2;
        Part(on, new Rect2(x - 52, at.Y - 32, wide + 104, 64), new Color(Dark, 0.88f), new Color(Brass, 0.7f));
        Plain(on, new Vector2(x - 26, at.Y + 11), Pad.SignOf((int)JoyButton.DpadLeft), 30, Ink, HorizontalAlignment.Center);
        Plain(on, new Vector2(x + wide + 26, at.Y + 11), Pad.SignOf((int)JoyButton.DpadRight), 30, Ink, HorizontalAlignment.Center);
        for (int n = 0; n < _pages.Length; n++)
        {
            var key = new Rect2(x + n * (side + gap), at.Y - side / 2, side, side);
            bool open = n == _page;
            Part(on, key, open ? new Color("24506f") : new Color(0.62f, 0.80f, 0.90f, 0.07f), open ? Gold : _pages[n].Calls ? Good : new Color(Line, 0.45f), open || _pages[n].Calls ? 2 : 1);
            if (_pages[n].Calls && _clock % 1 < 0.5) on.DrawRect(key.Grow(-2), new Color(Good, 0.35f));
            Icon(on, _pages[n].Icon, key.GetCenter(), 32, open ? Ink : new Color("c9dae2"));
        }
    }
}
