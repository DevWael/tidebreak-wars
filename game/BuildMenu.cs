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
    private const int Columns = 3, Gap = 6, High = 96, Rows = 3;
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
        var box = new Rect2(map.Position.X, map.End.Y + 6, map.Size.X, 60 + Rows * (High + Gap) + 58);
        Box(this, box);
        Area(box);
        PaintPages(own, new Vector2(box.Position.X + 12, box.Position.Y + 12), box.Size.X - 24);

        int[] offers = own.Offers(Battle.OpenTab);
        float wide = (box.Size.X - 24 - (Columns - 1) * Gap) / Columns, x = box.Position.X + 12, y = box.Position.Y + 60;
        for (int n = 0; n < offers.Length && n < Columns * Rows; n++)
            PaintPicture(now, own, offers[n], new Rect2(x + n % Columns * (wide + Gap), y + n / Columns * (High + Gap), wide, High));
        if (offers.Length == 0) Plain(this, new Vector2(box.GetCenter().X, y + 50), "Comes in a later stage", 18, Quiet, HorizontalAlignment.Center);

        float half = (box.Size.X - 24 - Gap) / 2;
        PaintTool(new Rect2(x, box.End.Y - 52, half, 40), Tool.Repair, "repair", "REPAIR", Act.Repair, "Click a building. It costs a quarter of the price for a repair from nothing to whole.");
        PaintTool(new Rect2(x + half + Gap, box.End.Y - 52, half, 40), Tool.Sell, "sell", "SELL", Act.Sell, "Click a building. It pays half the price of what is left of it.");
    }

    private void PaintPages(BaseView own, Vector2 at, float room)
    {
        float wide = (room - Gap * 5) / 6;
        foreach ((Tab tab, string icon, Act act) in Pages)
        {
            var key = new Rect2(at, wide, 40);
            at.X += wide + Gap;
            bool open = tab == Battle.OpenTab, some = own.Offers(tab).Length > 0;
            JobView[] jobs = [.. own.Jobs.Where(j => Battle.Match.World.Types[j.Type].Tab == tab)];
            bool ready = jobs.Any(j => j.State == JobState.Ready);
            Part(this, key, open ? new Color("24506f") : new Color(0.62f, 0.80f, 0.90f, Hovers(key) ? 0.18f : 0.07f), open ? new Color("5aa9d6") : new Color(Line, some ? 0.45f : 0.15f), open ? 1.5f : 1);
            if (ready && Clock % 1 < 0.5) DrawRect(key.Grow(-1), new Color(Good, 0.35f));
            Icon(this, icon, key.GetCenter() - new Vector2(0, 5), 24, new Color(open ? Ink : new Color("c9dae2"), some ? 1 : 0.35f));
            Plain(this, new Vector2(key.GetCenter().X, key.End.Y - 4), Keys.Name(act), 12, new Color(open ? Gold : Quiet, some ? 1 : 0.5f), HorizontalAlignment.Center, Strong);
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
        bool can = own.Lack[index] == Lack.None || count > 0, hot = Hovers(box), placing = Battle.Placing == index;
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - 22);
        DrawRect(box, new Color("0b1b25"));
        Color tint = can ? Colors.White : new Color(0.42f, 0.46f, 0.50f);
        if (Portrait(type) is { } photo)
        {
            // The middle of the photo, cut to the shape of the button.
            Vector2 size = photo.GetSize();
            float high = size.X * picture.Size.Y / picture.Size.X;
            DrawTextureRectRegion(photo, picture, new Rect2(0, Math.Max(0, (size.Y - high) * 0.45f), size.X, Math.Min(high, size.Y)), tint);
        }
        else Icon(this, Icons.Of(type), picture.GetCenter(), 42, new Color(tint, 0.7f));

        // The first job of this type that is being worked on, as a clock that uncovers the picture.
        JobView job = jobs.FirstOrDefault(j => j.State != JobState.Ready, new JobView(-1, -1, default, 0, 0));
        if (job.Type >= 0 && ready == 0)
        {
            Sweep(picture, job.Share);
            string text = job.State switch { JobState.NoMoney => "NO MONEY", JobState.ArmyFull => "ARMY FULL", JobState.NoPad => "NO FREE PAD", JobState.WaitsForEbb => "WAITS FOR EBB", JobState.NeedsBuilding => "STOPPED", JobState.Waiting when job.Share == 0 => "WAITS", _ => Minutes(job.TicksLeft + Tide.TicksPerSecond - 1) };
            Color colour = job.State is JobState.NoMoney or JobState.ArmyFull or JobState.NoPad ? Gold : Ink;
            Text(this, picture.GetCenter() + new Vector2(0, 8), text, job.State == JobState.Working || text.Contains(':') ? 24 : 17, colour, HorizontalAlignment.Center, Title);
        }
        else if (job.Type < 0 && ready == 0 && count > 0) Text(this, picture.GetCenter() + new Vector2(0, 8), "ORDERED", 17, Ink, HorizontalAlignment.Center, Title);
        if (ready > 0)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 6);
            DrawRect(picture, new Color(Good, 0.12f + 0.16f * beat));
            Text(this, picture.GetCenter() + new Vector2(0, 8), placing ? "FIND A PLACE" : "READY", placing ? 17 : 23, Good, HorizontalAlignment.Center, Title);
        }
        if (!can)
        {
            Icon(this, "lock", picture.GetCenter() - new Vector2(0, 5), 24, new Color(Ink, 0.85f));
            string why = own.Why(index);
            int size = 14;
            while (size > 10 && Wide(why, size, Strong) > box.Size.X - 8) size--;
            Text(this, new Vector2(picture.GetCenter().X, picture.End.Y - 7), why, size, new Color("ffd9a0"), HorizontalAlignment.Center, Strong);
        }
        // Name and price.
        int letters = 15;
        string price = $"{own.Price[index]:N0}";
        while (letters > 11 && Wide(type.Name, letters, Strong) > box.Size.X - 8) letters--;
        Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 6), type.Name, letters, can ? Ink : Quiet, HorizontalAlignment.Center, Strong);
        var tag = new Rect2(box.Position + new Vector2(3, 3), Wide(price, 14, Strong) + 10, 19);
        Part(this, tag, new Color(Dark, 0.78f));
        Plain(this, tag.Position + new Vector2(5, 15), price, 14, can ? own.Money < own.Price[index] ? Bad : Gold : Quiet, font: Strong);
        if (count > 1 || count == 1 && !type.IsBuilding)
        {
            var badge = new Rect2(box.End.X - 27, box.Position.Y + 3, 24, 20);
            Part(this, badge, new Color("4fb4f0"));
            Plain(this, new Vector2(badge.GetCenter().X, badge.Position.Y + 16), $"{count}", 16, Dark, HorizontalAlignment.Center, Strong);
        }
        if (type.Mover != Mover.Fixed && can && Late(type, now.Tick + own.Ticks[index]) is { } sea) Icon(this, sea, box.Position + new Vector2(14, 34), 19, Sea);
        DrawRect(box, ready > 0 ? Good : placing ? Gold : hot ? Ink : new Color(Line, can ? 0.6f : 0.3f), false, ready > 0 || hot ? 2 : 1.2f);
        Button(box, press =>
        {
            if (press.ButtonIndex == MouseButton.Right) Battle.CancelJob(index);
            else Battle.Build(index, press.ShiftPressed && !type.IsBuilding ? 5 : 1);
        }, new Tip(type.Name, Describe(own, type, now.Tick), null));
        _pictures[index] = box;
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

    private string Describe(BaseView own, UnitType type, int tick)
    {
        var lines = new List<string> { $"{own.Price[type.Index]:N0} brine-fire, {Minutes(type.BuildTicks)}" + (type.Supply > 0 ? $", counts {type.Supply} for the army" : "") + (type.Power > 0 ? $", makes {type.Power} power" : type.Power < 0 ? $", uses {-type.Power} power" : "") };
        if (type.Job != "") lines.Add(type.Job);
        if (type.Damage > 0)
        {
            string[] names = ["infantry", "light vehicles", "tanks", "ships", "aircraft"];
            string not = string.Join(" and ", Enumerable.Range(0, 5).Where(a => type.Prefers[a] == 0).Select(a => names[a]));
            lines.Add($"Range {Battle.Match.World.RangeOf(Battle.Player, type.Index) / 1000} m{(not == "" ? "" : $", cannot hit {not}")}.");
        }
        if (type.Beware != "") lines.Add($"Beware: {type.Beware}");
        if (type.Ability.Name != "") lines.Add($"{type.Ability.Name}: {type.Ability.Text}.");
        if (type.AtFlood != "") lines.Add($"Flood: {type.AtFlood}");
        if (type.Income > 0) lines.Add(type.OnVent ? $"Stands on a vent that you hold and earns {Battle.Match.IncomeOf(Battle.Player, type.Index):N0} a minute." : $"Earns {Battle.Match.IncomeOf(Battle.Player, type.Index):N0} a minute.");
        if (own.Makes(type) is { Length: > 0 } makes) lines.Add("Makes " + string.Join(", ", makes.Select(t => Battle.Match.World.Types[t].Name)) + ".");
        if (type.IsBuilding) lines.Add(type.OnWater ? "Floats: it needs water that is deep at every tide." : "On ground that floods it needs sea legs, or the Flood stops it.");
        string why = own.Why(type.Index);
        if (why != "") lines.Add(why + ".");
        else if (!type.IsBuilding && own.Ticks[type.Index] >= 0) lines.Add($"Ready in {Minutes(own.Ticks[type.Index])}. {InTime(type, tick, tick + own.Ticks[type.Index])}");
        lines.Add(type.IsBuilding ? "Click to build. A right-click cancels and pays back." : "Click for one, Shift-click for five. A right-click cancels.");
        return string.Join("\n", lines);
    }
}
