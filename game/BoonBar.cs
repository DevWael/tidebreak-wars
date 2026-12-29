using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The powers of the player, beside the build menu. At rest one key with a star and his points, lit when there is something to choose or
/// to use, and small pictures of what is ready or rests. A press opens the column with all of them. Nothing covers the battle and nothing stops it.
/// </summary>
public sealed partial class BoonBar(Hud hud) : HudPart(hud)
{
    private const float Side = 84, High = 82, Gap = 6, Low = 32;

    /// <summary>The pictures as they are drawn now, for the self-test: what can be used, and what can be chosen.</summary>
    public IReadOnlyDictionary<BoonKind, Rect2> Pictures => _pictures;
    public IReadOnlyDictionary<BoonKind, Rect2> Offers => _offers;
    /// <summary>The key with the star.</summary>
    public Rect2 Star { get; private set; }
    private readonly Dictionary<BoonKind, Rect2> _pictures = [], _offers = [];

    protected override void Paint(Snapshot now)
    {
        _pictures.Clear();
        _offers.Clear();
        Star = default;
        if (now.Boons is not { } own || Battle.Watching || Battle.Base == null) return;
        Rect2 beside = Hud.Part<ResourcePanel>().Frame;
        bool held = Keys.Holds(Act.Powers), open = Battle.PowersOpen || held, buys = own.Offers.Length > 0;
        BoonKind[] order = own.InOrder;
        (BoonKind Kind, BoonLack Lack, int Wait) Of(BoonKind kind) => own.Own.First(o => o.Kind == kind);
        // At rest only what is ready, what rests, and what is in the hand.
        BoonKind[] shown = open ? order : [.. order.Where(k => !own.Offers.Contains(k) && Of(k) is var o && (o.Wait > 0 || o.Lack == BoonLack.None))];
        float HighOf(BoonKind kind) => open && (own.Offers.Contains(kind) || Of(kind).Lack == BoonLack.None) ? High + Gap : Low + 2;
        float head = buys ? 72 : 54;
        var box = new Rect2(beside.Position.X - Side - 14, beside.Position.Y, Side + 8, head + shown.Sum(HighOf) + (shown.Length > 0 ? 10 : 6));
        Box(this, box);
        Area(box);
        PaintStar(own, new Rect2(box.Position + new Vector2(4, 4), Side, head - 4), open, buys);
        float y = box.Position.Y + head + 6;
        foreach (BoonKind kind in shown)
        {
            var place = new Rect2(box.Position.X + 4, y, Side, HighOf(kind) - (HighOf(kind) > High ? Gap : 2));
            if (own.Offers.Contains(kind)) PaintOffer(own, kind, place);
            else
            {
                (_, BoonLack lack, int rest) = Of(kind);
                if (open && lack == BoonLack.None) PaintOwn(own, kind, lack, place); else PaintSmall(kind, lack, rest, place);
                _pictures[kind] = place;
            }
            // While the key is held a number chooses.
            if (held && Array.IndexOf(order, kind) is < 9 and var n) Look.Cap(this, place.Position + new Vector2(place.Size.Y > Low ? Side - 28 : 2, 3), $"{n + 1}");
            y += HighOf(kind);
        }
    }

    private void PaintOffer(BoonsView own, BoonKind kind, Rect2 place)
    {
        bool hot = Hovers(place);
        PaintPicture(kind, place, 1, Letters(own));
        DrawRect(place, hot ? Ink : Sea, false, hot ? 3 : 2);
        Button(place, press => { if (press.ButtonIndex == MouseButton.Left) Battle.ChooseBoon(kind); }, new Tip(BoonArt.NameOf(kind), BoonArt.AboutOf(kind), null, CardOf(kind)));
        _offers[kind] = place;
    }

    /// <summary>The points, and a line that fills up to the next choice. Blue: there is something to choose or to use.</summary>
    private void PaintStar(BoonsView own, Rect2 box, bool open, bool buys)
    {
        Star = box;
        KeyBox(this, box, Hovers(box), buys || own.Own.Any(o => o.Lack == BoonLack.None));
        Icon(this, "best", box.Position + new Vector2(18, 28), 21, Ink);
        string points = $"{own.Points}";
        Plain(this, new Vector2(box.End.X - 9, box.Position.Y + 38), points, Shrunk(points, Kit.Title, box.Size.X - 40, Title), Ink, HorizontalAlignment.Right, Title);
        if (buys)
        {
            float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 5);
            Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 9), T("CHOOSE"), Menu.Letters(T("CHOOSE"), Kit.Small, Side - 10, Title, true), Ink, HorizontalAlignment.Center, Title);
            if (!open) DrawRect(box, new Color(Sea, beat), false, 3);
        }
        else if (own.NextAt > 0) Bar(this, new Rect2(box.Position.X + 8, box.End.Y - 8, box.Size.X - 16, 3), Math.Clamp(own.Earned / (float)own.NextAt, 0, 1), Sea);
        if (ShowsKeys) KeyName(this, Act.Powers, box, new Vector2(box.End.X - 7, box.Position.Y + 15), box.Size.X - 14, KeyInk(box), HorizontalAlignment.Right, Least);
        string about = own.NextAt > own.Earned ? T($"You earn them in battle. Next choice at {own.NextAt}.") : T("You earn them in battle.");
        Button(box, _ => Battle.OpenPowers(), new Tip(T("Points"), about, Act.Powers));
    }

    private void PaintOwn(BoonsView own, BoonKind kind, BoonLack lack, Rect2 box)
    {
        bool aims = Battle.BoonAim == kind, hot = Hovers(box);
        PaintPicture(kind, box, 1, Letters(own));
        string price = $"{Boon.Of(kind).Price}";
        var tag = new Rect2(box.Position, Wide(price, Kit.Small, Strong) + 28, 24);
        DrawRect(tag, Kit.Steel);
        PaintPrice(tag.Position + new Vector2(12, 12), price);
        DrawRect(box, aims ? Sea : hot ? Ink : new Color(Line, 0.75f), false, aims ? 3 : hot ? 2 : 1.2f);
        Press(kind, lack, box);
    }

    private void PaintSmall(BoonKind kind, BoonLack lack, int rest, Rect2 box)
    {
        if (Hovers(box)) DrawRect(box, new Color(Ink, 0.12f));
        bool ready = lack == BoonLack.None, aims = Battle.BoonAim == kind;
        float light = ready ? 1 : 0.55f;
        Unmirrored(this, BoonArt.Of(kind), new Rect2(box.Position + new Vector2(2, 3), 36, Low - 6), new Color(light, light, light));
        if (rest > 0) Plain(this, new Vector2(box.End.X - 3, box.GetCenter().Y + 7), Minutes(rest + Tide.TicksPerSecond - 1), Kit.Small, Quiet, HorizontalAlignment.Right, Strong);
        else PaintPrice(new Vector2(box.Position.X + 48, box.GetCenter().Y), $"{Boon.Of(kind).Price}");
        if (aims) DrawRect(box, Sea, false, 3);
        Press(kind, lack, box);
    }

    private void PaintPrice(Vector2 at, string price)
    {
        Icon(this, "best", at, 14, Quiet);
        Plain(this, at + new Vector2(10, 6), price, Kit.Small, Quiet, font: Strong);
    }

    private void Press(BoonKind kind, BoonLack lack, Rect2 box) =>
        Button(box, press => { if (press.ButtonIndex == MouseButton.Left) Battle.TakeBoon(kind); else Battle.DropBoon(); }, new Tip(BoonArt.NameOf(kind), BoonArt.AboutOf(kind), null, CardOf(kind, lack)));

    /// <summary>All names have one size: that in which the longest of them fits.</summary>
    private static int Letters(BoonsView own)
    {
        int size = Kit.Small;
        while (size > 10 && own.Own.Select(o => o.Kind).Concat(own.Offers).Any(k => Wide(BoonArt.NameOf(k), size, Title) > Side - 4)) size--;
        return size;
    }

    private void PaintPicture(BoonKind kind, Rect2 box, float light, int size)
    {
        DrawRect(box, Kit.Steel);
        var picture = new Rect2(box.Position, box.Size.X, box.Size.Y - 20);
        Unmirrored(this, BoonArt.Of(kind), picture, new Color(light, light, light));
        string name = BoonArt.NameOf(kind);
        Plain(this, new Vector2(box.GetCenter().X, box.End.Y - 5), name, size, new Color(Ink, light < 1 ? 0.75f : 1), HorizontalAlignment.Center, Title);
    }

    private static TipCard CardOf(BoonKind kind, BoonLack lack = BoonLack.None)
    {
        Boon boon = Boon.Of(kind);
        var facts = new List<(string, string, Color)> { ("best", $"{boon.Price}", Gold) };
        if (boon.Lasts > Tide.TicksPerSecond) facts.Add(("clock", T($"{boon.Lasts / Tide.TicksPerSecond} s"), Ink));
        if (boon.Radius > 10_000) facts.Add(("attack", T($"{boon.Radius / 1000} m"), Ink));
        return new TipCard([.. facts], [(T("Does"), BoonArt.AboutOf(kind), Ink), (T("Against it"), BoonArt.AnswerTo(kind), Quiet)], lack is BoonLack.None or BoonLack.NotChosen ? "" : Battle.WordsFor(lack), Gold, "");
    }
}
