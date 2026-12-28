using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// One rival as large as a poster. Without a match against him he stands in cold blue light. The face shows how the last match went, the
/// numbers who leads, and whoever wants a revenge glows.
/// </summary>
public sealed partial class RivalCard(Rivalry rivalry, Nation nation, Commander who, RivalMatch match) : BaseButton
{
    /// <summary>All sizes are for a card of this height.</summary>
    private const float Usual = 414, Cut = 24;
    public static readonly Color Yours = new("6fc3ff"), Theirs = new("ff6a50"), Fire = new("ff8a1f"), Hot = new("ffd27a");

    public Rivalry Rivalry => rivalry;
    public RivalMatch Match => match;
    /// <summary>What he says when he is asked, or nothing.</summary>
    public string Says { get; private set; } = "";
    public bool Speaks { get; private set; }
    /// <summary>For pictures: as if the mouse were on it.</summary>
    public bool Held { get; set; }
    /// <summary>The score as it is drawn, for the self-test.</summary>
    public string Score => rivalry.Standing == Standing.Unmet ? "" : $"{rivalry.Won} : {rivalry.Lost}"; // no text

    private static Shader? _cold;
    private static Shader Cold => _cold ??= new Shader
    {
        Code = """
            shader_type canvas_item;
            uniform float cold = 1.0;
            void fragment() {
                float light = pow(clamp(dot(COLOR.rgb, vec3(0.30, 0.59, 0.11)) * 1.05, 0.0, 1.0), 1.25);
                vec3 night = mix(vec3(0.010, 0.035, 0.065), vec3(0.30, 0.52, 0.66), light);
                COLOR.rgb = mix(COLOR.rgb, night, cold);
            }
            """, // no text
    };

    private readonly ShaderMaterial _paint = new() { Shader = Cold };
    private readonly Control _all = new() { MouseFilter = MouseFilterEnum.Ignore };
    private Mask _mask = null!;
    private CommanderFace _face = null!;
    private Front _front = null!;
    private Stamp? _stamp;
    private Bubble _bubble = null!;
    private float _near, _voice; // how close he is, and for how long he still speaks
    private double _clock;

    /// <summary>Everything is drawn for the usual size.</summary>
    private float Part => Size.Y / Usual;

    /// <summary>The match in a few facts: only what is not as usual.</summary>
    public static string FactsOf(RivalMatch match)
    {
        string sea = match.Sea switch { SeaSpeed.Normal => T("fast sea"), SeaSpeed.VerySlow => T("very slow sea"), SeaSpeed.LowWater => T("low water", "whole match"), SeaSpeed.HighWater => T("high water", "whole match"), _ => "" };
        string hour = match.Hour switch { DayChoice.Dusk => T("dusk"), DayChoice.Night => T("night"), _ => "" };
        WeatherKind[] comes = WeatherClock.ClimateOf(MatchChoice.Maps.First(m => m.Title == match.Map).Id);
        string weather = match.Weather != WeatherChoice.Often ? "" : comes.Contains(WeatherKind.Snow) ? T("snow") : comes.Contains(WeatherKind.Sand) ? T("sandstorms") : T("rain");
        string also = match.Also switch { RivalRule.Money => T("unlimited money"), RivalRule.Harbour => T("king of the harbour"), _ => "" };
        return Menu.Facts(MapName.Full(match.Map), sea, hour, weather, also);
    }

    public override void _Ready()
    {
        (FocusMode, MouseDefaultCursorShape, TextureFilter, CustomMinimumSize) = (FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps, new Vector2(120, 150));
        Pressed += Main.Click;
        AddChild(_all);
        _all.AddChild(new Glow(this) { MouseFilter = MouseFilterEnum.Ignore });
        _all.AddChild(_mask = new Mask { MouseFilter = MouseFilterEnum.Ignore, ClipChildren = ClipChildrenMode.Only });
        _mask.AddChild(_face = new CommanderFace(nation) { Material = _paint });
        _all.AddChild(_front = new Front(this) { MouseFilter = MouseFilterEnum.Ignore });
        if (rivalry.WantsRevenge) _all.AddChild(_stamp = new Stamp());
        _all.AddChild(_bubble = new Bubble());
        Resized += Arrange;
        Arrange();
    }

    private void Arrange()
    {
        foreach (Control part in _all.GetChildren().OfType<Control>().Append(_all)) if (part is not (Stamp or Bubble)) (part.Position, part.Size) = (Vector2.Zero, Size);
        (_face.Position, _face.Size) = (Vector2.Zero, Size);
        _all.PivotOffset = Size / 2;
    }

    /// <summary>He says his line, or is silent again. With the talk of the commanders off, and when they do not remember, he has none.</summary>
    public void Speak(bool on)
    {
        string says = "";
        if (Settings.CommanderTalk != CommanderTalk.Off)
        {
            Recall? brings = rivalry.Remembers(0);
            string? line = rivalry.Last == null || !Settings.RivalsRemember ? Commander.Lines.FirstOrDefault(l => l.Country == nation.Id && l.On == Occasion.Greeting)?.Text : Remark.Greets(nation.Id, brings, rivalry.Met.FirstOrDefault(m => m.Note != null)?.Note?.Fooled == true, rivalry.Last.Won == false);
            says = line == null ? "" : T(line);
        }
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
        _paint.SetShaderParameter("cold", rivalry.Standing == Standing.Unmet ? 1 - near : 0f); // no text
        // The last match is still in his face. While he speaks he looks the player in the eye.
        FaceMood mood = rivalry.Last == null ? FaceMood.Calm : rivalry.Last.Won ? FaceMood.Beaten : FaceMood.Content;
        _face.Look = new FaceLook(mood, mood == FaceMood.Beaten && Speaks ? 0 : 1, Speaks && _voice > 0);
        _bubble.Place(this, Speaks && Says != "");
        if (_stamp != null)
        {
            _stamp.Scale = Vector2.One * Part * (1 + 0.03f * Mathf.Sin((float)_clock * 4));
            _stamp.Place(Size, Part);
        }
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
            bool met = rivalry.Standing != Standing.Unmet;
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
            Look.Unmirrored(this, nation(card).Flag, new Rect2(flag.GetCenter() - cloth / 2, cloth), new Color(1, 1, 1, met ? 1 : 0.55f + 0.45f * card._near));
            float left = 80 * part, room = wide - left - 14 * part;
            string name = T(card.Who.Name).Caps(), facts = FactsOf(card.Match);
            Look.Plain(this, new Vector2(left, high - 43 * part), name, Fitting(name, Big(31), room, Look.Title), met || card._near > 0.5f ? Menu.Ink : new Color("a9c3d1"), font: Look.Title);
            Look.Plain(this, new Vector2(left, high - 17 * part), facts, Fitting(facts, Big(18.5f), room, Look.Strong), met || card._near > 0.5f ? new Color("d9e6ec") : new Color("93adbb"), font: Look.Strong);

            if (met)
            {
                // The score: yours in blue, his in red. Who leads has the large number.
                float plate = 112 * part, tall = 104 * part;
                bool ahead = rivalry.Standing == Standing.Ahead, behind = rivalry.Standing == Standing.Behind;
                Color low = new(0.008f, 0.028f, 0.045f, 0.90f), back = ahead ? new(0.03f, 0.19f, 0.34f, 0.94f) : behind ? new(0.36f, 0.06f, 0.05f, 0.94f) : low;
                DrawPolygon([new(wide - plate, 0), new(wide, 0), new(wide, tall), new(wide - plate + 18 * part, tall)], [back, back, low, low]);
                float middle = wide - 48 * part, line = 50 * part;
                Look.Plain(this, new Vector2(middle, line - 4 * part), ":", Big(38), Menu.Quiet, HorizontalAlignment.Center, Look.Title); // no text
                Number(rivalry.Won, middle - 9 * part, HorizontalAlignment.Right, Yours, ahead, behind);
                Number(rivalry.Lost, middle + 9 * part, HorizontalAlignment.Left, Theirs, behind, ahead);
                void Number(int count, float x, HorizontalAlignment side, Color colour, bool leads, bool follows) =>
                    Look.Plain(this, new Vector2(x, line), $"{count}", Big(count > 9 ? 36 : leads ? 56 : 42), follows ? new Color(colour, 0.85f) : colour, side, Look.Title);
                // The highest level at which the player has won.
                int best = rivalry.Best is { } level ? (int)level + 1 : 0;
                for (int n = 0; n < 4; n++) Look.Icon(this, "best", new Vector2(wide - (80 - n * 21) * part, 68 * part), 19 * part, n < best ? Menu.Gold : new Color(1, 1, 1, 0.20f)); // no text
                Look.Plain(this, new Vector2(wide - 49 * part, 94 * part), Records.ShortestDay(rivalry.Last!.Match.Ended), Big(16), Menu.Quiet, HorizontalAlignment.Center, Look.Strong);
            }
            Look.Straight(this);

            // The edge says who leads, and burns when somebody wants a revenge.
            Color edge = rivalry.WantsRevenge ? Hot : rivalry.Standing switch { Standing.Ahead => new("3f8fd0"), Standing.Behind => new("c4503c"), Standing.Even => new("a08a55"), _ => new("36525f") };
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

    /// <summary>The one word that has to be seen first.</summary>
    private sealed partial class Stamp : Control
    {
        private readonly string _text = T("Revenge!").Caps();
        private const int Letters = 33;
        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Size = new Vector2(Look.Wide(_text, Letters, Look.Title) + 34, 46);
            PivotOffset = Size / 2;
        }
        public void Place(Vector2 card, float part)
        {
            float middle = -10 * part + Size.X * part / 2;
            Position = new Vector2(Language.Rtl ? card.X - middle : middle, 22 * part) - PivotOffset;
            RotationDegrees = Language.Rtl ? 5 : -5;
        }
        public override void _Draw()
        {
            float w = Size.X, h = Size.Y;
            DrawColoredPolygon([new(4, 6), new(w + 6, 6), new(w - 5, h + 6), new(-7, h + 6)], new Color(0, 0, 0, 0.45f));
            Color top = new("ff9d2e"), low = new("d8290f");
            DrawPolygon([new(9, 0), new(w + 2, 0), new(w - 9, h), new(-2, h)], [top, top, low, low]);
            DrawPolyline([new(9, 0), new(w + 2, 0), new(w - 9, h), new(-2, h), new(9, 0)], new Color("ffe6b0"), 2, true);
            Look.Plain(this, new Vector2(w / 2 + 2, h - 10), _text, Letters, new Color("3a0a02", 0.75f), HorizontalAlignment.Center, Look.Title);
            Look.Plain(this, new Vector2(w / 2, h - 12), _text, Letters, Colors.White, HorizontalAlignment.Center, Look.Title);
        }
    }

    /// <summary>His words, on his chest, with the tail at his mouth.</summary>
    private sealed partial class Bubble : Control
    {
        private readonly Label _words = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, Name = "Says" }; // no text
        private float _seen, _written, _tail, _part = 1;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = false;
            _words.AddThemeColorOverride("font_color", new Color("0b1e2a")); // no text
            _words.AddThemeFontOverride("font", Look.Strong); // no text
            _words.AddThemeConstantOverride("line_spacing", 0); // no text
            AddChild(_words);
        }

        public void Say(string text) => (_words.Text, _written, _seen) = (text, 0, 0);

        public void Place(RivalCard card, bool on)
        {
            float delta = (float)GetProcessDeltaTime();
            _seen = Mathf.MoveToward(_seen, on ? 1 : 0, delta * 7);
            _written = Math.Min(1, _written + delta * 2.6f);
            Visible = _seen > 0 && _words.Text != "";
            if (!Visible) return;
            float part = _part = card.Part, room = card.Size.X - 18 * part;
            int size = (int)MathF.Round(26 * part);
            // As narrow as it can be without one more line: so no word stands alone in the last one.
            float Tall(float wide) => Look.Strong.GetMultilineStringSize(_words.Text, HorizontalAlignment.Center, wide, size).Y;
            float text = Tall(room), inside = room;
            while (inside > 90 * part && Tall(inside - 6 * part) <= text) inside -= 6 * part;
            inside += 4 * part;
            float wide = Math.Max(inside + 34 * part, card.Size.X * 0.72f), high = text + 22 * part;
            _words.AddThemeFontSizeOverride("font_size", size); // no text
            _words.VisibleRatio = _written;
            Size = new Vector2(wide, high);
            (_words.Position, _words.Size) = (new Vector2((wide - inside) / 2, 9 * part), new Vector2(inside, text + 2));
            Position = new Vector2((card.Size.X - wide) / 2, card.Size.Y - 80 * part - high);
            _tail = (FaceMap.Of(card.Nation.Id)?.Eyes.X ?? 0.5f) * card.Size.X - Position.X;
            PivotOffset = new Vector2(_tail, 0);
            Scale = Vector2.One * (0.7f + 0.3f * Mathf.Sin(_seen * Mathf.Pi / 2));
            Modulate = new Color(1, 1, 1, _seen);
            QueueRedraw();
        }

        public override void _Draw()
        {
            float p = _part, w = Size.X, h = Size.Y, c = 11 * p;
            Vector2[] shape = [new(c, 0), new(_tail - 13 * p, 0), new(_tail + 2 * p, -20 * p), new(_tail + 13 * p, 0), new(w - c, 0), new(w, c), new(w, h - c), new(w - c, h), new(c, h), new(0, h - c), new(0, c)];
            DrawColoredPolygon([.. shape.Select(s => s + new Vector2(3, 5) * p)], new Color(0, 0, 0, 0.40f));
            DrawColoredPolygon(shape, new Color("eef6fa"));
            DrawPolyline([.. shape, shape[0]], new Color("16394b"), 2.5f * p, true);
        }
    }
}
