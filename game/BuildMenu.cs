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
    private const int Columns = 3, Gap = 6, High = 96, Rows = 3, QueueHigh = 54;
    private static readonly (Tab Tab, string Icon, Act Act)[] Pages =
        [(Tab.Structures, "base", Act.Structures), (Tab.Defences, "shield", Act.Support), (Tab.Infantry, "person", Act.Infantry), (Tab.Vehicles, "tank", Act.Vehicles), (Tab.Aircraft, "plane", Act.Aircraft), (Tab.Ships, "ship", Act.Ships)];

    /// <summary>The pictures and buttons as they are drawn now, for the self-test.</summary>
    public IReadOnlyDictionary<int, Rect2> Pictures => _pictures;
    public IReadOnlyDictionary<Act, Rect2> Buttons => _keys;
    public Rect2 PageBox(Tab tab) => _keys.GetValueOrDefault(Pages.First(p => p.Tab == tab).Act);
    private readonly Dictionary<int, Rect2> _pictures = [];
    private readonly Dictionary<Act, Rect2> _keys = [];

    protected override void Paint(Snapshot now)
    {
        _pictures.Clear();
        _keys.Clear();
        if (Battle.Base is not { } own) return;
        Rect2 map = Hud.MapFrame;
        var box = new Rect2(map.Position.X, map.End.Y + 6, map.Size.X, 64 + Rows * (High + Gap) + QueueHigh + 54);
        Box(this, box);
        Area(box);
        PaintPages(own, new Vector2(box.Position.X + 12, box.Position.Y + 12), box.Size.X - 24);

        int[] offers = own.Offers(Battle.OpenTab);
        float wide = (box.Size.X - 24 - (Columns - 1) * Gap) / Columns, x = box.Position.X + 12, y = box.Position.Y + 64;
        for (int n = 0; n < offers.Length && n < Columns * Rows; n++)
            PaintPicture(now, own, offers[n], new Rect2(x + n % Columns * (wide + Gap), y + n / Columns * (High + Gap), wide, High));
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), "Comes in a later stage", 18, Quiet, HorizontalAlignment.Center);

        PaintQueue(own, new Rect2(x, box.End.Y - 52 - QueueHigh, box.Size.X - 24, QueueHigh - 6));
        float half = (box.Size.X - 24 - Gap) / 2;
        PaintTool(new Rect2(x, box.End.Y - 52, half, 40), Tool.Repair, "repair", "REPAIR", Act.Repair, "Click a building. It costs a quarter of the price for a repair from nothing to whole.");
        PaintTool(new Rect2(x + half + Gap, box.End.Y - 52, half, 40), Tool.Sell, "sell", "SELL", Act.Sell, "Click a building. It pays half the price of what is left of it.");
    }

    private void PaintPages(BaseView own, Vector2 at, float room)
    {
        float wide = (room - Gap * 5) / 6;
        foreach ((Tab tab, string icon, Act act) in Pages)
        {
            var key = new Rect2(at, wide, 46);
            at.X += wide + Gap;
            bool open = tab == Battle.OpenTab, some = own.Offers(tab).Length > 0;
            JobView[] jobs = [.. own.Jobs.Where(j => Battle.Match.World.Types[j.Type].Tab == tab)];
            bool ready = jobs.Any(j => j.State == JobState.Ready);
            Part(this, key, open ? new Color("24506f") : new Color(0.62f, 0.80f, 0.90f, Hovers(key) ? 0.18f : 0.07f), open ? new Color("5aa9d6") : new Color(Line, some ? 0.45f : 0.15f), open ? 1.5f : 1);
            if (ready && Clock % 1 < 0.5) DrawRect(key.Grow(-1), new Color(Good, 0.35f));
            Icon(this, icon, key.GetCenter() - new Vector2(0, 7), 24, new Color(open ? Ink : new Color("c9dae2"), some ? 1 : 0.35f));
            Plain(this, new Vector2(key.GetCenter().X, key.End.Y - 5), Keys.Name(act), 15, new Color(open ? Gold : new Color("c9dae2"), some ? 1 : 0.5f), HorizontalAlignment.Center, Strong);
            // Work on another page stays visible as a thin line.
            if (jobs.Length > 0 && !ready) Bar(this, new Rect2(key.Position.X + 3, key.Position.Y + 2, wide - 6, 3), jobs.Max(j => j.Share), Sea);
            Button(key, _ => Battle.OpenPage(tab), new Tip(Keys.Of(act).Name, some ? ready ? "A building is ready. Press again to find a place for it." : "" : "Comes in a later stage.", act));
            _keys[act] = key;
        }
    }

    private void PaintPicture(Snapshot now, BaseView own, int index, Rect2 box)
    {
        UnitType type = Battle.Match.World.Types[index];
        JobView[] jobs = [.. own.Jobs.Where(j => j.Type == index)];
        int count = jobs.Length + Battle.Waiting(index), ready = jobs.Count(j => j.State == JobState.Ready);
        bool can = own.Lack[index] == Lack.None || count > 0, hot = Hovers(box), placing = Battle.Placing == index, dear = can && count == 0 && own.Money < own.Price[index];
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - 23);
        DrawRect(box, new Color("0b1b25"));
        Photo(this, type, picture, can ? dear ? new Color(0.62f, 0.62f, 0.66f) : Colors.White : new Color(0.30f, 0.34f, 0.38f));

        // The first job of this type that is being worked on, as a clock that uncovers the picture.
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        if (job.Type >= 0 && ready == 0)
        {
            Sweep(picture, job.Share);
            string text = StateOf(job);
            Color colour = job.State is JobState.NoMoney or JobState.ArmyFull or JobState.NoPad ? Gold : Ink;
            Text(this, picture.GetCenter() + new Vector2(0, 14), text, text.Contains(':') ? 25 : 18, colour, HorizontalAlignment.Center, Title);
        }
        else if (job.Type < 0 && ready == 0 && count > 0) Text(this, picture.GetCenter() + new Vector2(0, 14), "ORDERED", 18, Ink, HorizontalAlignment.Center, Title);
        if (ready > 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            DrawRect(picture, new Color(Good, 0.10f + 0.12f * beat));
            var strip = new Rect2(picture.Position.X, picture.End.Y - 26, picture.Size.X, 26);
            DrawRect(strip, Good.Darkened(0.12f));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 7), placing ? "FIND A PLACE" : "READY", 19, Dark, HorizontalAlignment.Center, Title);
        }
        if (!can)
        {
            // What is missing, on a solid strip, and a small lock in the corner.
            string why = own.Why(index);
            var strip = new Rect2(picture.Position.X, picture.End.Y - 22, picture.Size.X, 22);
            DrawRect(strip, new Color("3a2a10"));
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 6), Fit(why, 15, box.Size.X - 6), 15, new Color("ffd9a0"), HorizontalAlignment.Center, Title);
            Icon(this, "lock", new Vector2(box.End.X - 14, box.Position.Y + 14), 18, new Color(Ink, 0.8f));
        }
        // Name and price.
        int letters = 16;
        while (letters > 14 && Wide(type.Name, letters, Strong) > box.Size.X - 6) letters--;
        bool narrow = Wide(type.Name, letters, Strong) > box.Size.X - 6; // a long name takes the narrow letters
        Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 6), type.Name, narrow ? 16 : letters, can ? Ink : Quiet, HorizontalAlignment.Center, narrow ? Title : Strong);
        if (ready == 0)
        {
            string price = $"{own.Price[index]:N0}";
            var tag = new Rect2(box.Position + new Vector2(3, 3), Wide(price, 15, Strong) + 10, 20);
            Part(this, tag, new Color(Dark, 0.85f));
            Plain(this, tag.Position + new Vector2(5, 15), price, 15, !can ? Quiet : dear ? Bad : Gold, font: Strong);
        }
        if (count > 1 || count == 1 && !type.IsBuilding)
        {
            var badge = new Rect2(box.End.X - 27, box.Position.Y + 3, 24, 21);
            Part(this, badge, new Color("4fb4f0"));
            Plain(this, new Vector2(badge.GetCenter().X, badge.Position.Y + 17), $"{count}", 17, Dark, HorizontalAlignment.Center, Strong);
        }
        if (type.Mover != Mover.Fixed && can && Late(type, now.Tick + own.Ticks[index]) is { } sea) { Vector2 at = box.Position + new Vector2(15, 37); DrawCircle(at, 11, new Color(Dark, 0.8f), true, -1, true); Icon(this, sea, at, 16, Sea); }
        DrawRect(box, ready > 0 ? Good : placing ? Gold : hot ? Ink : new Color(Line, can ? 0.6f : 0.3f), false, ready > 0 || hot ? 2 : 1.2f);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding ? 5 : 1);
        }, new Tip(type.Name, type.Job, null, Describe(own, type, now.Tick)));
        _pictures[index] = box;
    }

    /// <summary>What a job is doing, in one or two words, or the time it still takes.</summary>
    public static string StateOf(JobView job) => job.State switch { JobState.NoMoney => "NO MONEY", JobState.ArmyFull => "ARMY FULL", JobState.NoPad => "NO FREE PAD", JobState.WaitsForEbb => "WAITS FOR EBB", JobState.NeedsBuilding => "STOPPED", JobState.Ready => "READY", JobState.Waiting when job.Share == 0 => "WAITS", _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };

    private static string Fit(string text, int size, float room)
    {
        if (Wide(text, size, Title) <= room) return text;
        while (text.Length > 4 && Wide(text + "…", size, Title) > room) text = text[..^1];
        return text.TrimEnd() + "…";
    }

    /// <summary>Everything that is being made, on all pages, with how far it is. It stays in sight whatever page is open.</summary>
    private void PaintQueue(BaseView own, Rect2 box)
    {
        DrawRect(box, new Color(0, 0, 0, 0.35f));
        DrawRect(box, new Color(Line, 0.35f), false, 1);
        const int most = 6;
        var lines = own.Jobs.GroupBy(j => j.Type).Select(g => (Job: g.OrderByDescending(j => j.State == JobState.Ready).ThenByDescending(j => j.Share).First(), Count: g.Count())).OrderByDescending(l => l.Job.State == JobState.Ready).ThenByDescending(l => l.Job.Share).ToArray();
        if (lines.Length == 0) { Plain(this, box.GetCenter() + new Vector2(0, 5), "Nothing is being made", 16, new Color(Quiet, 0.8f), HorizontalAlignment.Center); return; }
        float wide = (box.Size.X - 6 - 4 * (most - 1)) / most;
        for (int n = 0; n < Math.Min(lines.Length, most); n++)
        {
            (JobView job, int count) = lines[n];
            UnitType type = Battle.Match.World.Types[job.Type];
            var tile = new Rect2(box.Position.X + 3 + n * (wide + 4), box.Position.Y + 3, wide, box.Size.Y - 6);
            bool ready = job.State == JobState.Ready, stuck = job.State is JobState.NoMoney or JobState.ArmyFull or JobState.NoPad or JobState.NeedsBuilding;
            Photo(this, type, tile, ready ? Colors.White : new Color(0.80f, 0.84f, 0.88f), 0.42f, 1.3f);
            if (ready) DrawRect(tile, new Color(Good, 0.15f + 0.12f * Mathf.Sin((float)Clock * 6)));
            var strip = new Rect2(tile.Position.X, tile.End.Y - 17, wide, 17);
            DrawRect(strip, new Color(Dark, 0.82f));
            string says = ready ? "READY" : stuck ? "STUCK" : StateOf(job) is var state && state.Contains(':') ? state : "NEXT";
            Plain(this, new Vector2(strip.GetCenter().X, strip.End.Y - 4), says, 14, ready ? Good : stuck ? Gold : Ink, HorizontalAlignment.Center, Title);
            if (!ready) Bar(this, new Rect2(tile.Position.X, strip.Position.Y - 3, wide, 3), job.Share, stuck ? Gold : Sea);
            if (count > 1) { Part(this, new Rect2(tile.End.X - 18, tile.Position.Y + 1, 17, 17), new Color("4fb4f0")); Plain(this, new Vector2(tile.End.X - 9.5f, tile.Position.Y + 15), $"{count}", 14, Dark, HorizontalAlignment.Center, Strong); }
            DrawRect(tile, ready ? Good : Hovers(tile) ? Ink : new Color(Line, 0.6f), false, 1.2f);
            Button(tile, press =>
            {
                if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(job.Type);
                else if (ready) Battle.StartPlacing(job.Type);
                else if (type.Tab != Battle.OpenTab) Battle.OpenPage(type.Tab);
            }, new Tip(type.Name, ready ? "Ready. Click to find a place for it." : (stuck ? StateOf(job)[..1] + StateOf(job)[1..].ToLower() + ". " : "") + "Click opens its page. A right-click cancels one and pays back."));
        }
        if (lines.Length <= most - 2) Plain(this, new Vector2(box.End.X - 10, box.GetCenter().Y + 5), "In the making", 15, new Color(Quiet, 0.8f), HorizontalAlignment.Right);
        if (lines.Length > most) { var more = new Rect2(box.End.X - 30, box.Position.Y + 3, 27, 18); Part(this, more, Dark, Gold); Plain(this, new Vector2(more.GetCenter().X, more.End.Y - 4), $"+{lines.Length - most}", 14, Gold, HorizontalAlignment.Center, Strong); }
    }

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
        Icon(this, icon, box.Position + new Vector2(24, 20), 22, lit ? Dark : Ink);
        Plain(this, box.Position + new Vector2(42, 27), name, 19, lit ? Dark : Ink, font: Title);
        Plain(this, new Vector2(box.End.X - 10, box.Position.Y + 26), Keys.Name(act), 15, lit ? Dark : Gold, HorizontalAlignment.Right, Strong);
        Button(box, _ => Battle.TakeTool(tool), new Tip(Keys.Of(act).Name, text, act));
        _keys[act] = box;
    }

    // ---- In time for the tide? ----

    /// <summary>The sign of a unit that would find the sea against it when it is ready, or nothing.</summary>
    private static string? Late(UnitType type, int ready) => type.Mover switch
    {
        Mover.Land when Tide.Phase(ready) != TidePhase.Ebb => "wave", Mover.Ship when Tide.Phase(ready) != TidePhase.Flood => "anchor", _ => null,
    };

    /// <summary>Whether a unit is ready in time, in one sentence.</summary>
    public static string InTime(UnitType type, int tick, int ready)
    {
        TidePhase phase = Tide.Phase(ready);
        return type.Mover switch
        {
            Mover.Land when phase == TidePhase.Ebb => $"Then the flats stay dry for {Minutes(Tide.TicksUntil(TidePhase.Rising, ready))}.",
            Mover.Land => $"Then the flats are under water, until {Minutes(ready + Tide.TicksUntil(TidePhase.Ebb, ready) - tick)} from now.",
            Mover.Ship when phase == TidePhase.Flood => $"Then the flats carry ships for {Minutes(Tide.TicksUntil(TidePhase.Falling, ready))}.",
            Mover.Ship => $"The flats carry ships from {Minutes(ready + Tide.TicksUntil(TidePhase.Flood, ready) - tick)} on.",
            Mover.Hover => "It goes over land and sea.",
            Mover.Foot when phase is TidePhase.Flood or TidePhase.Rising => "The flats are under water then. Infantry can swim, but slowly and without its weapons.",
            Mover.Foot => "Then it can walk over the flats.",
            Mover.Air => "The sea does not matter to it.",
            _ => "",
        };
    }

    private TipCard Describe(BaseView own, UnitType type, int tick)
    {
        Color soft = new("c9dae2");
        var facts = new List<(string, string, Color)> { ("vent", $"{own.Price[type.Index]:N0}", own.Money < own.Price[type.Index] ? Bad : Gold), ("clock", Minutes(type.BuildTicks), soft) };
        if (type.Supply > 0) facts.Add(("tank", $"{type.Supply}", soft));
        if (type.Power != 0) facts.Add(("ability", type.Power > 0 ? $"+{type.Power}" : $"{type.Power}", type.Power > 0 ? Good : new Color("8fd6ff")));
        if (type.Damage > 0) facts.Add(("attack", $"{Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m", soft));

        var lines = new List<(string, string, Color)>();
        if (type.Damage > 0)
        {
            string[] names = ["infantry", "light vehicles", "tanks", "ships", "aircraft"];
            int most = Enumerable.Range(0, 5).Max(a => type.Prefers[a]);
            string best = string.Join(" and ", Enumerable.Range(0, 5).Where(a => type.Prefers[a] == most).Take(2).Select(a => names[a])), not = string.Join(" and ", Enumerable.Range(0, 5).Where(a => type.Prefers[a] == 0).Select(a => names[a]));
            lines.Add(("Strong", $"against {best}", Good));
            if (not != "") lines.Add(("Cannot hit", not, Quiet));
        }
        if (type.Beware != "") lines.Add(("Weak", type.Beware, Bad));
        if (type.Ability.Name != "") lines.Add(("Ability", $"{type.Ability.Name}: {type.Ability.Text}", Gold));
        if (type.AtFlood != "") lines.Add(("At Flood", type.AtFlood, Sea));
        if (type.Income > 0) lines.Add(("Earns", $"{Battle.Match.IncomeOf(Battle.Player, type.Index):N0} a minute{(type.OnVent ? ", on a vent that you hold" : "")}", Gold));
        if (own.Makes(type) is { Length: > 0 } makes) lines.Add(("Makes", string.Join(", ", makes.Select(t => Battle.Match.World.Types[t].Name)), Good));
        if (type.IsBuilding && !type.OnVent) lines.Add(("Ground", type.OnWater ? "Water that is deep at every tide" : "Dry ground. Where it floods it needs sea legs", Sea));

        string why = own.Why(type.Index);
        (string state, Color colour) = why != "" ? (why, new Color("ffc46b")) : own.Money < own.Price[type.Index] ? ("Not enough brine-fire yet. It is paid bit by bit while it is made", Bad)
            : !type.IsBuilding && own.Ticks[type.Index] >= 0 ? ($"Ready in {Minutes(own.Ticks[type.Index])}. {InTime(type, tick, tick + own.Ticks[type.Index])}", Sea) : ("", soft);
        return new TipCard([.. facts], [.. lines], state, colour, type.IsBuilding ? "Click: build.  Right-click: cancel, pays back" : "Click: one.  Shift-click: five.  Right-click: cancel");
    }
}
