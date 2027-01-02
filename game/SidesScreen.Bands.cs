using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The panel at the edge of the screen: what kind of match it is, a row for everybody who plays below the name of his side, and the rules at its foot. Everything is measured from left to right and mirrored as a whole.
public abstract partial class SidesScreen
{
    private protected Control _side = null!;
    private readonly List<(Control Part, float High)> _parts = []; // without a height: a row, which takes its share of the room, or something as high as it needs
    private Label _title = null!;

    /// <summary>What stands above all of it.</summary>
    private protected abstract string PageName { get; }

    private protected void AddSides(Control page)
    {
        _parts.Clear();
        page.AddChild(_side = new SideGround { MouseFilter = MouseFilterEnum.Ignore, Name = "Side" }); // no text
        _title = Menu.Heading(_side, "", Kit.Great, Kit.Rest);
        _side.AddChild(_fields = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore });
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) _fields.AddThemeConstantOverride(gap, 8); // no text
        _side.AddChild(_ruleGrid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore });
        (_ruleGrid.Name, _levels) = ("Rules", null); // no text
        _ruleGrid.AddThemeConstantOverride("h_separation", 24); // no text
        _ruleGrid.AddThemeConstantOverride("v_separation", 0); // no text
    }

    private protected void ClearSides()
    {
        foreach ((Control old, float _) in _parts) { _side.RemoveChild(old); old.QueueFree(); }
        _parts.Clear();
        _levels = null;
    }

    private sealed partial class SideGround : Control
    {
        public override void _Draw() => Slab.Paint(this, [new(-8, -8), new(Size.X, -8), new(Size.X, Size.Y + 8), new(-8, Size.Y + 8)]);
    }

    /// <summary>A name above the rows of a side with the sign of that side, and at its end room for one key.</summary>
    /// <param name="own">Nothing for what is no side: a mission, a tournament.</param>
    /// <param name="all">What holds for everybody below it, so that no row says it again.</param>
    private protected HBoxContainer Heading(bool? own, string name, string all = "")
    {
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        head.AddThemeConstantOverride("separation", 10); // no text
        _side.AddChild(head);
        if (own is { } friend) head.AddChild(new SideMark(friend) { CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        Label words = Menu.Tag(head, name, own switch { true => Kit.Ally, false => Kit.Enemy, _ => Kit.Rest }, Kit.Text), also = words;
        if (all != "") also = Menu.Words(head, all, Kit.Text, Kit.Quiet, Look.Strong);
        also.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bool level = own == false && _levels != null;
        if (level) { _levels!(head); _levels = null; } // the level of all of them stands at the first side that fights against the player
        _parts.Add((head, level ? Kit.Low + 2 : _tight ? 34 : 42));
        return head;
    }

    /// <summary>The sign of a side, for whoever does not see its colour: a ring for friends, a square on its corner for enemies.</summary>
    internal static void PaintSide(CanvasItem on, Vector2 at, bool friend, float size)
    {
        if (friend) { on.DrawArc(at, size * 0.42f, 0, Mathf.Tau, 28, Kit.Ally, size * 0.14f, true); return; }
        float half = size * 0.52f;
        on.DrawPolyline([at + new Vector2(0, -half), at + new Vector2(half, 0), at + new Vector2(0, half), at + new Vector2(-half, 0), at + new Vector2(0, -half), at + new Vector2(half * 0.2f, -half * 0.8f)], Kit.Enemy, size * 0.14f, true);
    }

    private sealed partial class SideMark(bool friend) : Control
    {
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw() => PaintSide(this, Size / 2, friend, 17);
    }

    /// <summary>Something else that stands below the rows, as high as it needs.</summary>
    private protected T Under<T>(T part) where T : Control
    {
        _side.AddChild(part);
        _parts.Add((part, -1));
        return part;
    }

    private protected VBoxContainer Column(int gap = 8)
    {
        VBoxContainer all = Under(new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        all.AddThemeConstantOverride("separation", gap); // no text
        return all;
    }

    private protected Band AddBand(Band band)
    {
        band.Pressed += () => { Main.Click(); Press(band.Name); };
        _side.AddChild(band);
        _parts.Add((band, -1));
        return band;
    }

    /// <summary>The keys for one more, below the last row.</summary>
    private protected void AddMore(params (string Id, string Name, Action Press)[] all)
    {
        var keys = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        keys.AddThemeConstantOverride("separation", 4); // no text
        Under(keys);
        foreach ((string id, string name, Action press) in all)
        {
            Button key = Menu.Key(keys, name, press, (Room - 2 * Edge - 4 * (all.Length - 1)) / all.Length, Kit.Low, size: Kit.Text, icon: "plus"); // no text
            Slab.Bare(key, 8);
            (key.Name, key.Alignment) = (id, HorizontalAlignment.Left); // the word stands beside its sign
            foreach (string part in (ReadOnlySpan<string>)["font_color", "icon_normal_color"]) key.AddThemeColorOverride(part, Kit.Quiet); // no text
        }
    }

    /// <summary>In place of enemies: the island that walks.</summary>
    private protected void AddIsle() => AddBand(new Band { Name = "Isle", Called = T("The walking island"), Disabled = true, Picture = Handed.Picture("isle") }); // no text

    /// <summary>The levels as keys beside each other, for the short page of a new player, who has no fields.</summary>
    private protected void LevelKeys(Container into, string id, BotLevel? now, Action<BotLevel> take, bool on = true)
    {
        int size = LevelNamesIn((Room - 2 * Edge - 24) / 4 - 32, _tight ? Kit.Small : Kit.Text), across = size < Kit.Small ? 2 : 4; // long words stand in two rows
        if (across == 2) size = Kit.Text;
        var levels = new GridContainer { Columns = across };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) levels.AddThemeConstantOverride(gap, 8); // no text
        into.AddChild(levels);
        var group = new ButtonGroup();
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            Button key = Menu.Key(levels, T(MatchChoice.NameOf(level)), () => take(level), (Room - 2 * Edge - 8 * (across - 1)) / across, across == 2 ? Kit.Low : Kit.High, size: size, option: true);
            (key.Name, key.ButtonGroup, key.Disabled) = ($"{id}{level}", group, !on); // no text
            key.SetPressedNoSignal(level == now);
        }
    }

    /// <summary>One size of letters for all levels, however long one of them is.</summary>
    private static int LevelNamesIn(float room, int size) => MatchChoice.LevelNames.Min(n => Menu.Letters(T(n), size, room, Look.Strong));

    /// <summary>What is written on the panel stays so far away from its edges.</summary>
    private protected const float Edge = 28;

    private protected void ArrangeSides()
    {
        bool rtl = Game.Language.Rtl;
        float wide = Room, inner = wide - 2 * Edge, foot = FootTop, y = _tight ? 4 : 12;
        (_side.Size, _side.Position) = (new Vector2(wide, Size.Y), new Vector2(rtl ? Size.X - wide : 0, 0));
        string name = PageName.Caps();
        int letters = Menu.Letters(name, _tight ? Kit.Page : Kit.Great, inner - 16, Look.Title, true);
        _title.Text = name;
        _title.AddThemeFontSizeOverride("font_size", letters); // no text
        Put(_title, _tight ? 44 : 58);
        if (_fields.GetChildCount() > 0) { Put(_fields, _fields.GetCombinedMinimumSize().Y); y += _tight ? 2 : 8; }
        if (_ruleGrid.GetChildCount() > 0)
        {
            float high = _ruleGrid.GetCombinedMinimumSize().Y;
            foot -= high + (_tight ? 4 : 10);
            (_ruleGrid.Size, _ruleGrid.Position) = (new Vector2(inner, high), new Vector2(Edge, foot));
            foot -= _tight ? 4 : 10;
        }
        if (_parts.Count == 0) return;
        float Of((Control Part, float High) part) => part.High >= 0 ? Math.Max(part.High, part.Part.GetCombinedMinimumSize().Y) : part.Part.GetCombinedMinimumSize().Y + 8;
        // The rows share the room that the rest leaves. A picture among them gets what they do not need.
        Band[] rows = [.. _parts.Select(p => p.Part).OfType<Band>().Where(b => b.Picture == null)];
        Control[] wants = [.. _parts.Select(p => p.Part).Where(p => p is Band { Picture: not null } || p is not Band && p.SizeFlagsVertical.HasFlag(SizeFlags.Expand))];
        float room = foot - y - _parts.Where(p => p.Part is not Band && !wants.Contains(p.Part)).Sum(Of);
        float each = Math.Clamp((room - wants.Length * 120) / Math.Max(1, rows.Length), 40, _tight ? 54 : 62), rest = (room - each * rows.Length) / Math.Max(1, wants.Length);
        foreach ((Control part, float given) in _parts)
        {
            if (part is Band row)
            {
                float high = row.Picture == null ? each : Math.Min(rest, wide * 0.62f);
                (row.Size, row.Position) = (new Vector2(wide, high), new Vector2(0, y));
                y += high;
            }
            else Put(part, wants.Contains(part) ? rest : Of((part, given)), given >= 0 ? 0 : 8);
        }

        void Put(Control part, float high, float less = 0)
        {
            (part.Size, part.Position) = (new Vector2(inner, high - less), new Vector2(Edge, y + less / 2));
            y += high;
        }
    }

    // ---- The face ----

    /// <summary>A face, or the outline of somebody who is not known, in the serious light of these pages: less colour, more shadow. docs/skirmish.md</summary>
    internal sealed partial class FaceView(Nation? nation, int which) : Control
    {
        public Texture2D? Instead { get; init; }

        public override void _Ready() => (MouseFilter, TextureFilter, Material, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, _serious, true);
        public override void _Process(double delta) { if (nation != null) QueueRedraw(); } // he breathes

        public override void _Draw()
        {
            var box = new Rect2(Vector2.Zero, Size);
            if (Size.X < 2) return;
            if (Instead != null) SetupScreen.Cover(this, Instead, box, Colors.White);
            else if (nation == null) Unknown.Draw(this, box, which);
            else if (FaceArt.Of(nation.Id) is { } art) art.Draw(this, box, 1, default, art.Near(box.Size));
            else CommanderFace.Draw(this, nation, box);
        }

        private static readonly ShaderMaterial _serious = new() { Shader = new Shader { Code = """
            shader_type canvas_item;
            #include "res://flat_light.gdshaderinc"
            void fragment() {
                vec3 c = COLOR.rgb;
                if (in_light > 0.5) c = to_screen(c);
                c = mix(vec3(dot(c, vec3(0.3, 0.59, 0.11))), c, 0.42);
                c = pow(clamp(c, 0.0, 1.0), vec3(1.24)) * vec3(0.93, 1.0, 1.06);
                c = clamp((c - 0.5) * 1.12 + 0.5, 0.0, 1.0);
                COLOR = as_shown(vec4(c, COLOR.a));
            }
            """ } }; // no text
    }

    /// <summary>How well a computer plays, as four strokes: seen before the word is read.</summary>
    internal static void PaintLevel(CanvasItem on, Vector2 at, BotLevel level, float high)
    {
        float wide = high * 0.5f, step = high * 0.72f, lean = high * 0.28f;
        for (int n = 0; n < 4; n++)
        {
            float x = at.X + n * step;
            on.DrawColoredPolygon([new(x + lean, at.Y - high / 2), new(x + lean + wide, at.Y - high / 2), new(x + wide, at.Y + high / 2), new(x, at.Y + high / 2)], n <= (int)level ? Kit.Rest : new Color("2b4250"));
        }
    }
    internal static float LevelWide(float high) => high * (3 * 0.72f + 0.78f);

    // ---- A row ----

    /// <summary>One who plays, and the key to all that can be chosen for him: his colour, his face, his flag and name, how he plays, and his disc.</summary>
    internal sealed partial class Band : Button
    {
        public Nation? Nation { get; init; }
        public string Called { get; init; } = "";
        /// <summary>What stands beside the name, one after the other.</summary>
        public (string Words, Color Colour)[] Says { get; init; } = [];
        /// <summary>How well a computer plays.</summary>
        public BotLevel? Level { get; init; }
        /// <summary>What he does in a mission, below his name.</summary>
        public string Part { get; init; } = "";
        public bool HasDisc { get; init; }
        public int? Colour { get; init; }
        /// <summary>The place that was chosen for him.</summary>
        public int? Start { get; init; }
        /// <summary>The place that chance has given him for the next match.</summary>
        public int? Dealt { get; init; }
        /// <summary>Places are chosen in this match.</summary>
        public bool Places { get; init; }
        /// <summary>A person, where computers play too.</summary>
        public bool Person { get; init; }
        /// <summary>The player himself.</summary>
        public bool Mine { get; init; }
        /// <summary>Which outline he has while nobody knows him.</summary>
        public int Which { get; init; }
        /// <summary>The place is kept for a person.</summary>
        public bool Awaits { get; init; }
        /// <summary>For the self-test: everybody waits for him to be ready.</summary>
        public bool Holds { get; init; }
        public Texture2D? Picture { get; init; }
        /// <summary>The cups of tonight, or nothing. Without a number the cup alone: he has won the last evening.</summary>
        public Func<(bool Cup, int? Number)>? Won { get; init; }
        /// <summary>What stands after the words, from a point on. It gives back how wide it is.</summary>
        public Func<CanvasItem, Vector2, float>? Also { get; init; }
        /// <summary>His panel is open.</summary>
        public bool Open { get; set { field = value; QueueRedraw(); } }

        private FaceView? _face;
        private bool _hot;

        private const float Bar = 6;
        private float Face => Bar + Size.X * 0.1f;
        /// <summary>For the self-test: where the flag, the name and what he says begin.</summary>
        internal (float Flag, float Name, float Says) Columns => (Face, Words, Second);
        /// <summary>Where the name begins, and where what he says.</summary>
        private float Words => Face + 74;
        private float Second => Size.X * 0.57f;
        private const float DiscRoom = 68;

        public override void _Ready()
        {
            (FocusMode, TextureFilter, ClipContents) = (FocusModeEnum.None, TextureFilterEnum.LinearWithMipmaps, true);
            MouseDefaultCursorShape = Disabled ? CursorShape.Arrow : CursorShape.PointingHand;
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            MouseEntered += () => { if (!Disabled) Main.Point(); };
            if (Picture == null && !Awaits) AddChild(_face = new FaceView(Nation, Which));
            Resized += Arrange;
            Arrange();
        }

        private void Arrange()
        {
            if (_face == null) return;
            float less = HasFocus() ? 4 : 1, wide = Face - Bar;
            (_face.Size, _face.Position) = (new Vector2(wide - (HasFocus() ? 2 : 0), Size.Y - 2 * less), new Vector2(Game.Language.Rtl ? Size.X - Face + (HasFocus() ? 2 : 0) : Bar, less));
        }

        public override void _Process(double delta)
        {
            bool hot = HasFocus() || Awaits;
            if (hot != _hot) Arrange();
            if (hot || _hot || Won != null || Also != null) QueueRedraw();
            _hot = hot;
        }

        private static readonly Color _ground = new("0c1a23");

        public override void _Draw()
        {
            if (Size.X < 10) return;
            Look.Turn(this);
            bool hot = !Disabled && (IsHovered() || HasFocus());
            float middle = Size.Y / 2;
            DrawRect(new Rect2(Vector2.Zero, Size), Open ? Kit.Lit : hot ? _ground.Lerp(Kit.Rest, 0.16f) : Mine ? new Color("16384a") : _ground);
            if (Picture != null) { Shows(); Look.Straight(this); return; }
            // His colour runs along the edge of the screen, and his face stands beside it.
            DrawRect(new Rect2(0, 0, Bar, Size.Y), Colour is { } own ? Sides.Shade(own) : Kit.Corner);
            if (Awaits) Look.Icon(this, "person", new Vector2((Face + Bar) / 2, middle), Size.Y * 0.56f, new Color(hot ? Colors.White : Kit.Quiet, 0.6f + 0.3f * Mathf.Sin(Time.GetTicksMsec() / 500f))); // no text
            if (Nation != null) SetupScreen.DrawFlag(this, Nation.Flag, new Rect2(new Vector2(Face + 38, middle) - new Vector2(25, 16.5f), new Vector2(50, 33)));
            else if (!Awaits)
            {
                var frame = new Rect2(new Vector2(Face + 38, middle) - new Vector2(25, 16.5f), new Vector2(50, 33));
                DrawRect(frame, new Color(Kit.Corner, 0.9f), false, 1.5f);
                Look.Plain(this, frame.GetCenter() + new Vector2(0, 8), Game.Language.Rtl ? "؟" : "?", Kit.Text, Kit.Quiet, HorizontalAlignment.Center, Look.Strong); // no text
            }
            bool says = Says.Length > 0 || Level != null || Also != null || Won != null;
            float end = Size.X - (HasDisc ? DiscRoom : 20), to = says ? Second - 12 : end - 8;
            NameIn(Words, Part == "" ? middle : middle - 11, to - Words, hot);
            if (Part != "") Look.Plain(this, new Vector2(Words, middle + 20), Part, Menu.Letters(Part, Kit.Small, end - Words, Look.Strong, true), Kit.Quiet, font: Look.Strong);
            if (HasDisc) PaintDisc(this, new Rect2(Size.X - 24 - 36, middle - 24, 36, 48), Colour, Start, Mine, 18, Places, Dealt);
            if (says) Tell(Second, Part == "" ? middle : middle - 11, end);
            Slab.Line(this, new Vector2(0, Size.Y - 1), new Vector2(Size.X, Size.Y - 1));
            if (HasFocus()) DrawRect(new Rect2(2, 2, Size.X - 4, Size.Y - 4), Menu.Gold, false, 4);
            Look.Straight(this);
        }

        private void NameIn(float left, float middle, float room, bool hot)
        {
            if (Called == "") return;
            // The crest of a person lies on a plate in his colour, as on his pennant.
            int crest = Together.Called.CrestOf(Called);
            string called = crest < 0 ? Called : Crest.Plain(Called);
            if (!Disabled) room -= 26; // for the arrow
            int size = LettersIn(room);
            if (crest >= 0)
            {
                const float plate = 30;
                Crest.Draw(this, crest, new Rect2(left, middle - plate / 2, plate, plate), Colour is { } own ? Sides.CoatOf(own) : Kit.Corner.Darkened(0.35f));
                (left, room) = (left + plate + 8, room - plate - 8);
            }
            size = Menu.Letters(called, size, room, Look.Title, true);
            Look.Plain(this, new Vector2(left, middle + size * 0.36f), called, size, Awaits ? Kit.Quiet : Mine || hot || Open ? Colors.White : Kit.Rest, font: Look.Title);
            // A press opens what can be chosen. Who only looks at others sees no arrow.
            if (Disabled) return;
            Vector2 at = new(left + Look.Wide(called, size, Look.Title) + 18, middle + 2);
            DrawPolyline([at + new Vector2(-5, -3), at + new Vector2(0, 3), at + new Vector2(5, -3)], Kit.Chosen, 2.2f, true);
        }

        private void Tell(float from, float middle, float end)
        {
            float x = from;
            (bool cup, int? number) = Won?.Invoke() ?? default;
            float keep = cup ? number == null ? 34 : 60 : 0;
            if (Level is { } level)
            {
                // All words have one size, and the strokes stand below each other.
                const float high = 17;
                float strokes = end - LevelWide(high) - 8;
                string word = T(MatchChoice.NameOf(level));
                int size = LevelNamesIn(strokes - x - 10, Kit.Text);
                Look.Plain(this, new Vector2(x, middle + size * 0.36f), word, size, Kit.Rest, font: Look.Strong);
                PaintLevel(this, new Vector2(strokes, middle), level, high);
                return;
            }
            float room = end - x - keep;
            int letters = Kit.Text;
            float All() => Says.Sum(s => Look.Wide(s.Words, letters, Look.Strong) + 12) - 12;
            while (letters > Kit.Small && All() > room) letters--;
            float last = x + room;
            foreach ((string words, Color colour) in Says)
            {
                int fit = Menu.Letters(words, letters, last - x, Look.Strong, true);
                Look.Plain(this, new Vector2(x, middle + fit * 0.36f), words, fit, Open && colour == Kit.Quiet ? Kit.Rest : colour, font: Look.Strong);
                x += Look.Wide(words, fit, Look.Strong) + 12;
            }
            if (Also != null) x += Also(this, new Vector2(x, middle)) + 12;
            if (!cup) return;
            Color gold = number == 0 ? new Color("5c6b74") : Menu.Gold; // no text
            x = end - keep;
            Cups.Draw(this, new Vector2(x + 12, middle), 22, gold);
            if (number is { } cups) Look.Plain(this, new Vector2(x + 30, middle + Kit.Text * 0.36f), $"{cups}", Kit.Text, number == 0 ? Kit.Quiet : gold, font: Look.Title);
        }

        // A picture is nobody who plays: it fills its row, and its name stands at its foot.
        private void Shows()
        {
            SetupScreen.Cover(this, Picture!, new Rect2(Vector2.Zero, Size), Colors.White);
            if (Called == "") return;
            Color deep = new(_ground, 0.9f), none = new(_ground, 0);
            DrawPolygon([new(0, Size.Y - 90), new(Size.X, Size.Y - 90), new(Size.X, Size.Y), new(0, Size.Y)], [none, none, deep, deep]);
            string name = Called.Caps();
            Look.Plain(this, new Vector2(Edge, Size.Y - 18), name, Menu.Letters(name, Kit.Page, Size.X - 2 * Edge, Look.Title, true), Kit.Rest, font: Look.Title);
        }

        // One size for all rows: the one with which most countries have room.
        private static int LettersIn(float room)
        {
            int size = Kit.Title;
            while (size > Kit.Small && Nation.All.Count(n => Look.Wide(Shown(n.Name), size, Look.Title) > room) > 1) size--;
            return size;
        }
    }
}
