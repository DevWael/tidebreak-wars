using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The powers of the player, beside the build menu. At rest one key with a star and his points, with a green dot when there is something to choose
/// or to use. A press opens the column with all of them. Nothing covers the battle and nothing stops it.
/// </summary>
public sealed partial class BoonBar(Hud hud) : HudPart(hud)
{
    private const float Side = 90, High = 82, Gap = 6, Low = 32;
    /// <summary>The key with the star.</summary>
    public const float KeyWide = 84;
    /// <summary>Whether there are powers in this match: the pages of the build menu leave room for the key then.</summary>
    public bool Shows => Battle.Now.Boons != null && !Battle.Watching && Battle.Base != null;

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
        if (now.Boons is not { } own || !Shows) return;
        Rect2 beside = Hud.Part<ResourcePanel>().Frame;
        bool held = Keys.Holds(Act.Powers), open = Battle.PowersOpen || held, buys = own.Offers.Length > 0;
        BoonKind[] order = own.InOrder;
        (BoonKind Kind, BoonLack Lack, int Wait) Of(BoonKind kind) => own.Own.First(o => o.Kind == kind);
        BoonKind[] shown = open ? order : [];
        float HighOf(BoonKind kind) => own.Offers.Contains(kind) || Of(kind).Lack == BoonLack.None ? High + Gap : Low + 2;
        // At the end of the line with the name of the page: it is no page itself, and it never moves.
        var key = new Rect2(Language.Rtl ? beside.Position.X + 8 : beside.End.X - 8 - KeyWide, beside.End.Y + 53, KeyWide, 32);
        PaintStar(own, key, open, buys);
        if (shown.Length == 0) return;
        var box = new Rect2(Hud.MapFrame.Position.X - Side - 14, key.Position.Y, Side + 8, shown.Sum(HighOf) + 8);
        Box(this, box);
        Area(box);
        float y = box.Position.Y + 5;
        foreach (BoonKind kind in shown)
        {
            var place = new Rect2(box.Position.X + 4, y, Side, HighOf(kind) - (HighOf(kind) > High ? Gap : 2));
            if (own.Offers.Contains(kind)) PaintOffer(own, kind, place);
            else
            {
                (_, BoonLack lack, int rest) = Of(kind);
                if (lack == BoonLack.None) PaintOwn(own, kind, lack, place); else PaintSmall(kind, lack, rest, place);
                _pictures[kind] = place;
            }
            // While the key is held a number chooses.
            if (held && Array.IndexOf(order, kind) is < 9 and var n) Look.Cap(this, place.Position + new Vector2(place.Size.Y > Low ? Side - 28 : 2, 3), $"{n + 1}");
            y += HighOf(kind);
        }
    }

    private void PaintOffer(BoonsView own, BoonKind kind, Rect2 place)
    {
        PaintPicture(kind, place, 1, Letters(own));
        if (Hovers(place)) DrawRect(place, Pointed);
        PaintTag(kind, place);
        DrawRect(place, Sea, false, 2);
        Button(place, press => { if (press.ButtonIndex == MouseButton.Left) Battle.ChooseBoon(kind); }, new Tip(BoonArt.NameOf(kind), BoonArt.AboutOf(kind), null, CardOf(kind)));
        _offers[kind] = place;
    }

    /// <summary>A star and the points, quiet. A green dot: there is something to choose or to use.</summary>
    private void PaintStar(BoonsView own, Rect2 box, bool open, bool buys)
    {
        Star = box;
        Turn(this, box);
        if (Hovers(box)) Part(this, box, new Color(0.62f, 0.80f, 0.90f, 0.18f));
        Color ink = open || Hovers(box) ? Ink : Quiet;
        string points = $"{own.Points}";
        // The letters of the shortcut take the place of the points while they are asked for.
        float wide = Wide(points, Kit.Small, Title);
        if (ShowsKeys) KeyName(this, Act.Powers, box, new Vector2(box.End.X - 5, box.End.Y - 9), box.Size.X - 32, KeyInk(box), HorizontalAlignment.Right, Kit.Small);
        else Plain(this, new Vector2(box.End.X - 5, box.End.Y - 9), points, Kit.Small, ink, HorizontalAlignment.Right, Title);
        float star = ShowsKeys ? box.Position.X + 16 : box.End.X - 5 - wide - 17;
        Icon(this, "best", new Vector2(star, box.GetCenter().Y - 1), 20, ink);
        if (buys || own.Own.Any(o => o.Lack == BoonLack.None)) Disc(this, new Vector2(star - 11, box.Position.Y + 7), 5, Good);
        Straight(this);
        // What there is to do stands before how one earns them.
        string about = (buys ? T("CHOOSE") + ". " : "") + (own.NextAt > own.Earned ? T($"You earn them in battle. Next choice at {own.NextAt}.") : T("You earn them in battle."));
        Button(box, _ => Battle.OpenPowers(), new Tip(T("Points"), about, Act.Powers));
    }

    private void PaintOwn(BoonsView own, BoonKind kind, BoonLack lack, Rect2 box)
    {
        bool aims = Battle.BoonAim == kind;
        PaintPicture(kind, box, 1, Letters(own));
        if (Hovers(box)) DrawRect(box, Pointed);
        PaintTag(kind, box);
        DrawRect(box, aims ? Sea : new Color(Line, 0.75f), false, aims ? 3 : 1.2f);
        Press(kind, lack, box);
    }

    /// <summary>What it costs each time, in its corner: also before one chooses, or he takes one that he cannot use.</summary>
    private void PaintTag(BoonKind kind, Rect2 box)
    {
        string price = $"{Boon.Of(kind).Price}";
        var tag = new Rect2(box.Position, Wide(price, Kit.Small, Strong) + 28, 24);
        DrawRect(tag, Kit.Steel);
        PaintPrice(tag.Position + new Vector2(12, 12), price);
    }

    private void PaintSmall(BoonKind kind, BoonLack lack, int rest, Rect2 box)
    {
        if (Hovers(box)) DrawRect(box, Pointed);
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
        Plain(this, new Vector2(box.GetCenter().X, box.End.Y - (Language.Rtl ? 8 : 5)), name, size, new Color(Ink, light < 1 ? 0.75f : 1), HorizontalAlignment.Center, Title);
    }

    private static TipCard CardOf(BoonKind kind, BoonLack lack = BoonLack.None)
    {
        Boon boon = Boon.Of(kind);
        var facts = new List<(string, string, Color)> { ("best", $"{boon.Price}", Gold) };
        if (boon.Lasts > Tide.TicksPerSecond) facts.Add(("clock", T($"{boon.Lasts / Tide.TicksPerSecond} s"), Ink));
        if (boon.Radius > 10_000) facts.Add(("attack", T($"{boon.Radius / 1000} m"), Ink));
        return new TipCard([.. facts], [(T("Against it"), BoonArt.AnswerTo(kind), Quiet)], lack is BoonLack.None or BoonLack.NotChosen ? "" : Battle.WordsFor(lack), Gold, "");
    }
}
