using Godot;
using static TidebreakWars.Game.Look;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The powers of the player: a narrow bar beside the build menu with his points and a picture for each power. When he can choose,
/// the pictures to choose from stand below in gold, and one click takes one. Nothing covers the battle and nothing stops it.
/// </summary>
public sealed partial class BoonBar(Hud hud) : HudPart(hud)
{
    private const float Side = 84, High = 82, Gap = 6, Head = 50;

    /// <summary>The pictures as they are drawn now, for the self-test: what can be used, and what can be chosen.</summary>
    public IReadOnlyDictionary<BoonKind, Rect2> Pictures => _pictures;
    public IReadOnlyDictionary<BoonKind, Rect2> Offers => _offers;
    private readonly Dictionary<BoonKind, Rect2> _pictures = [], _offers = [];

    protected override void Paint(Snapshot now)
    {
        _pictures.Clear();
        _offers.Clear();
        if (now.Boons is not { } own || Battle.Watching || Battle.Base == null) return;
        Rect2 beside = Hud.Part<ResourcePanel>().Frame;
        // Before the first choice there is only the head: how far it is.
        float tall = Head + own.Own.Length * (High + Gap) + (own.Offers.Length > 0 ? 24 + own.Offers.Length * (High + Gap) : 0) + 6;
        var box = new Rect2(beside.Position.X - Side - 14, beside.Position.Y, Side + 8, tall);
        Box(this, box);
        Area(box);
        PaintPoints(own, new Rect2(box.Position + new Vector2(4, 4), Side, Head - 8));
        float y = box.Position.Y + Head;
        foreach ((BoonKind kind, BoonLack lack, int rest) in own.Own)
        {
            var place = new Rect2(box.Position.X + 4, y, Side, High);
            PaintOwn(own, kind, lack, rest, place);
            _pictures[kind] = place;
            y += High + Gap;
        }
        if (own.Offers.Length == 0) return;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)Clock * 5);
        Plain(this, new Vector2(box.GetCenter().X, y + 16), T("CHOOSE"), Shrunk(T("CHOOSE"), Kit.Small, Side - 4, Title), Gold, HorizontalAlignment.Center, Title);
        y += 24;
        foreach (BoonKind kind in own.Offers)
        {
            var place = new Rect2(box.Position.X + 4, y, Side, High);
            bool hot = Hovers(place);
            PaintPicture(kind, place, 1, Letters(own));
            DrawRect(place.Grow(hot ? 1 : 0), new Color(hot ? Colors.White : Gold, hot ? 1 : 0.55f + 0.45f * beat), false, hot ? 3 : 2.5f);
            Button(place, press => { if (press.ButtonIndex == MouseButton.Left) Battle.ChooseBoon(kind); }, new Tip(BoonArt.NameOf(kind), BoonArt.AboutOf(kind), null, CardOf(kind)));
            _offers[kind] = place;
            y += High + Gap;
        }
    }

    /// <summary>The points, and a line that fills up to the next choice.</summary>
    private void PaintPoints(BoonsView own, Rect2 box)
    {
        Icon(this, "best", box.Position + new Vector2(15, 18), 21, Gold);
        string points = $"{own.Points}";
        Plain(this, new Vector2(box.End.X - 6, box.Position.Y + 28), points, Shrunk(points, Kit.Title, box.Size.X - 32, Title), Gold, HorizontalAlignment.Right, Title);
        if (own.NextAt > 0) Bar(this, new Rect2(box.Position.X + 4, box.End.Y - 6, box.Size.X - 8, 4), Math.Clamp(own.Earned / (float)own.NextAt, 0, 1), Gold);
        string about = own.NextAt > own.Earned ? T($"You earn them in battle. Next choice at {own.NextAt}.") : T("You earn them in battle.");
        Button(box, _ => { }, new Tip(T("Points"), about));
    }

    private void PaintOwn(BoonsView own, BoonKind kind, BoonLack lack, int rest, Rect2 box)
    {
        Boon boon = Boon.Of(kind);
        bool can = lack == BoonLack.None, aims = Battle.BoonAim == kind, hot = Hovers(box);
        PaintPicture(kind, box, can ? 1 : 0.35f, Letters(own));
        if (rest <= 0) PaintPrice();
        if (rest > 0)
        {
            // As a time, so that nobody takes it for a stock. The price does not matter until then.
            Text(this, box.GetCenter() + new Vector2(0, 3), Minutes(rest + Tide.TicksPerSecond - 1), Kit.Title, Ink, HorizontalAlignment.Center, Title);
        }
        DrawRect(box, aims ? Sea : can ? hot ? Colors.White : Sea : new Color(Line, 0.25f), false, aims ? 3 : hot && can ? 2.5f : 1.6f);
        Button(box, press => { if (press.ButtonIndex == MouseButton.Left) Battle.TakeBoon(kind); else Battle.DropBoon(); }, new Tip(BoonArt.NameOf(kind), BoonArt.AboutOf(kind), null, CardOf(kind, lack)));

        void PaintPrice()
        {
            string price = $"{boon.Price}";
            var tag = new Rect2(box.Position + new Vector2(3, 3), Wide(price, Kit.Small, Strong) + 25, 22);
            Part(this, tag, new Color(Dark, 0.85f));
            Icon(this, "best", tag.Position + new Vector2(11, 11), 14, Gold);
            Plain(this, tag.Position + new Vector2(20, 17), price, Kit.Small, own.Points >= boon.Price ? Ink : Bad, font: Strong);
        }
    }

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
