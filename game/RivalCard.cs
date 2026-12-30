using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// One rival as large as a poster. Without a match against him there is no score. The face shows how the last match went, the
/// numbers who leads, and a ribbon who wants a revenge most.
/// </summary>
public sealed partial class RivalCard(Rivalry rivalry, Nation nation, Commander who, RivalMatch match, bool angry = false, bool mine = false) : BaseButton
{
    /// <summary>All sizes are for a card of this height.</summary>
    private const float Usual = 414, Cut = 24;
    public static readonly Color Fire = new("ff8a1f");

    public Rivalry Rivalry => rivalry;
    public RivalMatch Match => match;
    /// <summary>The commander of the player's own country: he stands here as himself, and nobody can fight him.</summary>
    public bool Mine => mine;
    /// <summary>What he says when he is asked, or nothing.</summary>
    public string Says { get; private set; } = "";
    public bool Speaks { get; private set; }
    /// <summary>For pictures: as if the mouse were on it.</summary>
    public bool Held { get; set; }
    /// <summary>The score as it is drawn, for the self-test.</summary>
    public string Score => RivalScore.Of(rivalry);

    private readonly Control _all = new() { MouseFilter = MouseFilterEnum.Ignore, LayoutDirection = LayoutDirectionEnum.Ltr }; // every place in it is worked out here
    private Mask _mask = null!;
    private CommanderFace _face = null!;
    private Front _front = null!;
    private RevengeStamp? _stamp;
    private SpeechBubble _bubble = null!;
    private float _near, _voice; // how close he is, and for how long he still speaks

    /// <summary>Everything is drawn for the usual size.</summary>
    private float Part => Size.Y / Usual;

    /// <summary>The match in a few facts, in the words of the set-up: only what is not as usual.</summary>
    public static string FactsOf(RivalMatch match)
    {
        string sea = match.Sea == MatchChoice.UsualSea ? "" : SidesScreen.WordOf(match.Sea), hour = match.Hour == DayChoice.Day ? "" : DaySign.NameOf(match.Hour), weather = match.Weather == WeatherChoice.Often ? T("Weather often") : "";
        string also = match.Also switch { RivalRule.Money => T("Unlimited money"), RivalRule.Harbour => T("King of the harbour"), _ => "" };
        return Menu.Facts(MapName.Full(match.Map), sea, weather, hour, also);
    }

    public override void _Ready()
    {
        (FocusMode, MouseDefaultCursorShape, TextureFilter, CustomMinimumSize) = (FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps, new Vector2(120, 150));
        if (mine) (Disabled, MouseDefaultCursorShape) = (true, CursorShape.Arrow);
        Pressed += Main.Click;
        AddChild(_all);
        _all.AddChild(new Shade(this) { MouseFilter = MouseFilterEnum.Ignore });
        _all.AddChild(_mask = new Mask { MouseFilter = MouseFilterEnum.Ignore, ClipChildren = ClipChildrenMode.Only });
        _mask.AddChild(_face = new CommanderFace(nation));
        _all.AddChild(_front = new Front(this) { MouseFilter = MouseFilterEnum.Ignore });
        if (angry) _all.AddChild(_stamp = new RevengeStamp());
        _all.AddChild(_bubble = new SpeechBubble());
        Resized += Arrange;
        Arrange();
    }

    private void Arrange()
    {
        foreach (Control part in _all.GetChildren().OfType<Control>().Append(_all)) if (part is not (RevengeStamp or SpeechBubble)) (part.Position, part.Size) = (Vector2.Zero, Size);
        (_face.Position, _face.Size) = (Vector2.Zero, Size);
        _all.PivotOffset = Size / 2;
    }

    /// <summary>He says his line, or is silent again. Nothing remembered, nothing said.</summary>
    public void Speak(bool on)
    {
        string says = RivalTalk.Before(rivalry, rivalry.Remembers(0));
        if (on && (!Speaks || says != Says)) { _voice = 0.7f + says.Length * 0.035f; _bubble.Say(says); }
        (Speaks, Says) = (on, says);
    }

    public override void _Process(double delta)
    {
        _near = Mathf.MoveToward(_near, !mine && (IsHovered() || Held) ? 1 : 0, (float)delta * 6);
        _voice = Math.Max(0, _voice - (float)delta);
        float near = Mathf.SmoothStep(0, 1, _near), grown = 1 + 0.055f * near;
        (_all.Scale, _all.ZIndex) = (new Vector2(grown, grown), Speaks || _near > 0 ? 2 : angry ? 1 : 0);
        // The last match is still in his face. While he speaks he looks the player in the eye.
        FaceMood mood = mine || rivalry.Last == null ? FaceMood.Calm : rivalry.Last.Won ? FaceMood.Beaten : FaceMood.Content;
        _face.Look = new FaceLook(mood, mood == FaceMood.Beaten && Speaks ? 0 : 1, Speaks && _voice > 0);
        _bubble.Below(nation, Size, Part, 80 * Part, Speaks && Says != "");
        _stamp?.Place(Size, Part);
    }

    private static Vector2[] Shape(Vector2 size, float cut, float grown = 0)
    {
        float a = -grown, r = size.X + grown, b = size.Y + grown, c = cut + grown * 0.4f;
        return Language.Rtl ? [new(a, a), new(r - c, a), new(r, a + c), new(r, b), new(a + c, b), new(a, b - c)] : [new(a + c, a), new(r, a), new(r, b - c), new(r - c, b), new(a, b), new(a, a + c)];
    }

    /// <summary>What of the portrait is seen: a plate with two cut corners.</summary>
    private sealed partial class Mask : Control
    {
        public override void _Ready() => Resized += QueueRedraw;
        public override void _Draw() => DrawColoredPolygon(Shape(Size, Cut * Size.Y / Usual), Colors.White);
    }

    /// <summary>The dark edge around a card, behind it.</summary>
    private sealed partial class Shade(RivalCard card) : Control
    {
        public override void _Process(double delta) => QueueRedraw();
        public override void _Draw()
        {
            DrawColoredPolygon(Shape(Size, Cut * card.Part, 5 * card.Part), new Color(0.004f, 0.016f, 0.026f, 0.9f));
        }
    }

    /// <summary>What stands on the portrait.</summary>
    private sealed partial class Front(RivalCard card) : Control
    {
        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            Rivalry rivalry = card.Rivalry;
            float part = card.Part, wide = Size.X, high = Size.Y;
            int Big(float size) => Math.Max(1, (int)MathF.Round(size * part));
            // The one that is pointed at gets lighter, as everything does.
            if (card._near > 0) DrawColoredPolygon(Shape(Size, Cut * part), new Color(Look.Pointed, Look.Pointed.A * card._near));
            Look.Turn(this);

            // The name on a dark foot.
            Color deep = new(0.008f, 0.028f, 0.045f, 0.95f), none = new(deep, 0);
            float foot = high - 84 * part, from = foot - 62 * part, cut = Cut * part;
            DrawPolygon([new(0, from), new(wide, from), new(wide, foot), new(0, foot)], [none, none, new Color(deep, 0.80f), new Color(deep, 0.80f)]);
            DrawPolygon([new(0, foot), new(wide, foot), new(wide, high - cut), new(wide - cut, high), new(0, high)], [new Color(deep, 0.80f), new Color(deep, 0.80f), deep, deep, deep]);
            var flag = new Rect2(14 * part, high - 66 * part, 54 * part, 36 * part);
            Vector2 cloth = nation(card).Flag.GetSize();
            cloth *= Math.Min(flag.Size.X / cloth.X, flag.Size.Y / cloth.Y);
            Look.Unmirrored(this, nation(card).Flag, new Rect2(flag.GetCenter() - cloth / 2, cloth), Colors.White);
            float left = 80 * part, room = wide - left - 14 * part;
            string name = T(card.Who.Name).Caps(), facts = card.Mine ? T("You") : FactsOf(card.Match);
            Look.Plain(this, new Vector2(left, high - 43 * part), name, Fitting(name, Big(Kit.Title), room, Look.Title), Kit.Rest, font: Look.Title);
            Look.Plain(this, new Vector2(left, high - 17 * part), facts, Fitting(facts, Big(Kit.Small), room - 8 * part, Look.Strong), card.Mine ? Kit.Chosen : Kit.Quiet, font: Look.Strong);

            if (!card.Mine) RivalScore.Draw(this, new Vector2(wide, 0), part, rivalry, card.Near);
            Look.Straight(this);

            // One edge for all.
            Vector2[] shape = Shape(Size, cut, -1.5f * part);
            DrawPolyline([.. shape, shape[0]], new Color(Kit.Chosen, card.Mine ? 1 : 0.55f), (card.Mine ? 6 : 3) * part, true);

            static Nation nation(RivalCard card) => card.Nation;
        }

        private static int Fitting(string text, int size, float room, Font font)
        {
            while (size > 9 && Look.Wide(text, size, font) > room) size--;
            return size;
        }
    }

    /// <summary>From 0 to 1, how close he has come under the mouse.</summary>
    internal float Near => _near;
    internal Nation Nation => nation;
    internal Commander Who => who;
}
