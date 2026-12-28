using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// One rival as large as a poster. Without a match against him there is no score. The face shows how the last match went, the
/// numbers who leads, and whoever wants a revenge glows.
/// </summary>
public sealed partial class RivalCard(Rivalry rivalry, Nation nation, Commander who, RivalMatch match) : BaseButton
{
    /// <summary>All sizes are for a card of this height.</summary>
    private const float Usual = 414, Cut = 24;
    public static readonly Color Fire = new("ff8a1f"), Hot = new("ffd27a");

    public Rivalry Rivalry => rivalry;
    public RivalMatch Match => match;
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
    private double _clock;

    /// <summary>Everything is drawn for the usual size.</summary>
    private float Part => Size.Y / Usual;

    /// <summary>The match in a few facts, in the words of the set-up: only what is not as usual.</summary>
    public static string FactsOf(RivalMatch match)
    {
        string sea = match.Sea == MatchChoice.UsualSea ? "" : SetupScreen.WordOf(match.Sea), hour = match.Hour == DayChoice.Day ? "" : DaySign.NameOf(match.Hour), weather = match.Weather == WeatherChoice.Often ? T("Weather often") : "";
        string also = match.Also switch { RivalRule.Money => T("Unlimited money"), RivalRule.Harbour => T("King of the harbour"), _ => "" };
        return Menu.Facts(MapName.Full(match.Map), sea, weather, hour, also);
    }

    public override void _Ready()
    {
        (FocusMode, MouseDefaultCursorShape, TextureFilter, CustomMinimumSize) = (FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps, new Vector2(120, 150));
        Pressed += Main.Click;
        AddChild(_all);
        _all.AddChild(new Glow(this) { MouseFilter = MouseFilterEnum.Ignore });
        _all.AddChild(_mask = new Mask { MouseFilter = MouseFilterEnum.Ignore, ClipChildren = ClipChildrenMode.Only });
        _mask.AddChild(_face = new CommanderFace(nation));
        _all.AddChild(_front = new Front(this) { MouseFilter = MouseFilterEnum.Ignore });
        if (rivalry.WantsRevenge) _all.AddChild(_stamp = new RevengeStamp());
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
        _clock += delta;
        _near = Mathf.MoveToward(_near, IsHovered() || Held ? 1 : 0, (float)delta * 6);
        _voice = Math.Max(0, _voice - (float)delta);
        float near = Mathf.SmoothStep(0, 1, _near), grown = 1 + 0.055f * near;
        (_all.Scale, _all.ZIndex) = (new Vector2(grown, grown), Speaks || _near > 0 ? 2 : rivalry.WantsRevenge ? 1 : 0);
        // The last match is still in his face. While he speaks he looks the player in the eye.
        FaceMood mood = rivalry.Last == null ? FaceMood.Calm : rivalry.Last.Won ? FaceMood.Beaten : FaceMood.Content;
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

    /// <summary>The light around a card, behind it.</summary>
    private sealed partial class Glow(RivalCard card) : Control
    {
        public override void _Process(double delta) => QueueRedraw();
        public override void _Draw()
        {
            float part = card.Part, near = card._near;
            Vector2[] shade = Shape(Size, Cut * part, 5 * part);
            DrawColoredPolygon(shade, new Color(0.004f, 0.016f, 0.026f, 0.9f));
            bool angry = card.Rivalry.WantsRevenge;
            if (!angry && near <= 0) return;
            float beat = angry ? 0.72f + 0.28f * Mathf.Sin((float)card._clock * 4) : near;
            Color light = angry ? Fire : Menu.Sea;
            for (int n = 9; n > 0; n--)
            {
                Vector2[] line = Shape(Size, Cut * part, n * 2.6f * part);
                DrawPolyline([.. line, line[0]], new Color(light, beat * (angry ? 0.36f : 0.24f) * (1 - n / 10f)), 5.5f * part, true);
            }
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
            Look.Turn(this);

            if (rivalry.WantsRevenge) Embers(part); // behind the words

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
            string name = T(card.Who.Name).Caps(), facts = FactsOf(card.Match);
            Look.Plain(this, new Vector2(left, high - 43 * part), name, Fitting(name, Big(31), room, Look.Title), Menu.Ink, font: Look.Title);
            Look.Plain(this, new Vector2(left, high - 17 * part), facts, Fitting(facts, Big(18.5f), room - 8 * part, Look.Strong), new Color("d9e6ec"), font: Look.Strong);

            RivalScore.Draw(this, new Vector2(wide, 0), part, rivalry);
            Look.Straight(this);

            // The edge says who leads, and burns when somebody wants a revenge.
            Color edge = rivalry.WantsRevenge ? Hot : rivalry.Standing switch { Standing.Ahead => new("3f8fd0"), Standing.Behind => new("c4503c"), Standing.Even => new("a08a55"), _ => new("6f93a5") };
            Vector2[] shape = Shape(Size, cut, -1.5f * part);
            DrawPolyline([.. shape, shape[0]], edge.Lerp(Colors.White, card._near * 0.55f), (rivalry.WantsRevenge ? 4 : 3) * part, true);

            static Nation nation(RivalCard card) => card.Nation;
        }

        private static int Fitting(string text, int size, float room, Font font)
        {
            while (size > 9 && Look.Wide(text, size, font) > room) size--;
            return size;
        }

        /// <summary>Sparks that rise from the lower edge.</summary>
        private void Embers(float part)
        {
            for (int n = 0; n < 26; n++)
            {
                float own = Mathf.PosMod(n * 0.618f, 1), life = Mathf.PosMod((float)card._clock * (0.16f + own * 0.14f) + n * 0.37f, 1);
                float x = Mathf.PosMod(n * 0.7548f, 1) * Size.X + Mathf.Sin(life * 7 + n) * 9 * part, y = Size.Y * (0.86f - life * 0.66f);
                float bright = Mathf.Sin(life * Mathf.Pi) * (0.55f + 0.45f * Mathf.Sin((float)card._clock * 9 + n * 2));
                DrawCircle(new Vector2(x, y), (1.2f + own * 1.8f) * part * 2.2f, new Color(Fire, 0.16f * bright));
                DrawCircle(new Vector2(x, y), (1.2f + own * 1.8f) * part, new Color(Hot, 0.95f * bright), true, -1, true);
            }
        }
    }

    internal Nation Nation => nation;
    internal Commander Who => who;
}
