using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The two sides at the edges of the screen: for everybody who plays a band with his face, below the name of his side. Everything is measured from left to right and mirrored as a whole.
public abstract partial class SidesScreen
{
    private protected Control _own = null!, _foes = null!;
    private readonly List<(Control Part, float High)> _ownParts = [], _foeParts = []; // without a height: a band, which takes its share of the room

    private protected void AddSides(Control page)
    {
        _ownParts.Clear();
        _foeParts.Clear();
        page.AddChild(_own = new SideGround { MouseFilter = MouseFilterEnum.Ignore });
        page.AddChild(_foes = new SideGround { MouseFilter = MouseFilterEnum.Ignore });
    }

    private protected void ClearSides()
    {
        foreach (Control side in (Control[])[_own, _foes]) foreach (Node old in side.GetChildren()) { side.RemoveChild(old); old.QueueFree(); }
        _ownParts.Clear();
        _foeParts.Clear();
        Even = false;
    }

    private sealed partial class SideGround : Control
    {
        public override void _Draw() => Slab.Paint(this, [new(-8, -8), new(Size.X + 8, -8), new(Size.X + 8, Size.Y + 8), new(-8, Size.Y + 8)]);
    }

    /// <summary>A name above the bands of a side, and at its end room for one key.</summary>
    /// <param name="all">What holds for everybody below it, so that no band says it again.</param>
    private protected HBoxContainer Heading(bool own, string name, bool first, string all = "")
    {
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        head.AddThemeConstantOverride("separation", 12); // no text
        (own ? _own : _foes).AddChild(head);
        Label words = Menu.Tag(head, name, own ? Kit.Ally : Kit.Enemy, first ? Kit.Title : Kit.Text), also = words;
        if (all != "") also = Menu.Words(head, all, Kit.Text, Kit.Quiet, Look.Strong);
        // As its bands: the words of the enemies stand at the edge of the screen.
        if (own) also.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        else
        {
            head.MoveChild(words, -1);
            (head.GetChild<Label>(0).SizeFlagsHorizontal, head.GetChild<Label>(0).HorizontalAlignment) = (SizeFlags.ExpandFill, HorizontalAlignment.Right);
        }
        (own ? _ownParts : _foeParts).Add((head, first ? 56 : _tight ? 34 : 40));
        return head;
    }

    /// <summary>Something else that stands on a side below its bands, as high as it needs.</summary>
    private protected T Under<T>(bool own, T part) where T : Control
    {
        (own ? _own : _foes).AddChild(part);
        (own ? _ownParts : _foeParts).Add((part, -1));
        return part;
    }

    private protected VBoxContainer Column(bool own, int gap = 8)
    {
        VBoxContainer all = Under(own, new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        all.AddThemeConstantOverride("separation", gap); // no text
        return all;
    }

    private protected Band AddBand(bool own, Band band)
    {
        band.Pressed += () => { Main.Click(); Press(band.Name); };
        (own ? _own : _foes).AddChild(band);
        (own ? _ownParts : _foeParts).Add((band, -1));
        return band;
    }

    /// <summary>The keys for one more, at the foot of the side of the enemies.</summary>
    private protected void AddMore(params (string Id, string Name, Action Press)[] all)
    {
        VBoxContainer keys = Column(false);
        foreach ((string id, string name, Action press) in all)
        {
            Button key = Menu.Key(keys, name, press, Room - 48, Kit.Low, size: Kit.Text, icon: "plus"); // no text
            (key.Name, key.Alignment) = (id, HorizontalAlignment.Left); // the word stands beside its sign
        }
    }

    /// <summary>In place of enemies: the island that walks.</summary>
    private protected void AddIsle() => AddBand(false, new Band { Name = "Isle", Called = T("The walking island"), Disabled = true, Picture = Handed.Picture("isle") }); // no text

    /// <summary>The levels as keys beside each other, for the short page of a new player, who has no fields.</summary>
    private protected void LevelKeys(Container into, string id, BotLevel? now, Action<BotLevel> take, bool on = true)
    {
        int size = LevelNamesIn((Room - 72) / 4 - 32, _tight ? Kit.Small : Kit.Text), across = size < Kit.Small ? 2 : 4; // long words stand in two rows
        if (across == 2) size = Kit.Text;
        var levels = new GridContainer { Columns = across };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) levels.AddThemeConstantOverride(gap, 8); // no text
        into.AddChild(levels);
        var group = new ButtonGroup();
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            Button key = Menu.Key(levels, T(MatchChoice.NameOf(level)), () => take(level), (Room - 48 - 8 * (across - 1)) / across, across == 2 ? Kit.Low : Kit.High, size: size, option: true);
            (key.Name, key.ButtonGroup, key.Disabled) = ($"{id}{level}", group, !on); // no text
            key.SetPressedNoSignal(level == now);
        }
    }

    /// <summary>One size of letters for all levels, however long one of them is.</summary>
    private static int LevelNamesIn(float room, int size) => MatchChoice.LevelNames.Min(n => Menu.Letters(T(n), size, room, Look.Strong));

    private bool Even { get; set; } // nobody of the own side is larger than the others: a race has no sides
    private protected void AllAlike() => Even = true;

    private protected void ArrangeSides()
    {
        float wide = Room + Slant;
        bool rtl = Game.Language.Rtl;
        (_own.Size, _own.Position) = (new Vector2(wide, Size.Y), new Vector2(rtl ? Size.X - wide : 0, 0));
        (_foes.Size, _foes.Position) = (new Vector2(wide, Size.Y), new Vector2(rtl ? 0 : Size.X - wide, 0));
        Place(_ownParts, false, FootTop);
        Place(_foeParts, true, Size.Y - SlabFoot.High); // the golden key stands higher

        void Place(List<(Control Part, float High)> parts, bool foes, float foot)
        {
            if (parts.Count == 0) return;
            float inner = Room - 16;
            float Of((Control Part, float High) part) => part.High >= 0 ? Math.Max(part.High, part.Part.GetCombinedMinimumSize().Y) : part.Part.GetCombinedMinimumSize().Y + 20;
            Control[] bands = [.. parts.Select(p => p.Part).Where(Shares)];
            float room = foot - parts.Where(p => !Shares(p.Part)).Sum(Of);
            // The own face is the largest of its side, and gives up height for friends.
            bool alike = foes || Even;
            int friends = foes ? 0 : bands.Length - 1;
            float each = alike ? Math.Min(room / Math.Max(1, bands.Length), Even && bands.Length > 1 ? 200 : room) : friends == 0 ? 0 : Math.Clamp(room / (friends + 2.3f), 76, 200);
            // He stays large as long as his friends have room for their two lines.
            if (!alike && friends > 0 && room - each * friends < Band.Tall && (room - Band.Tall) / friends is >= 88 and var lower) each = lower;
            var form = new Form(wide, inner, foes);
            float y = 0;
            foreach ((Control part, float _) in parts)
            {
                float high = Shares(part) ? alike ? each : part is Band { Mine: true } ? room - each * friends : each : Of((part, parts.First(p => p.Part == part).High));
                if (part is Band one) { (one.Size, one.Position) = (new Vector2(wide, high), new Vector2(0, y)); one.Take(form, Slant * (1 - (y + high) / FootTop), Slant / FootTop); }
                else
                {
                    var box = new Rect2(foes ? wide - inner + 8 : 24, y, inner - 32, high);
                    if (rtl) box.Position = new Vector2(wide - box.End.X, y);
                    bool given = parts.First(p => p.Part == part).High >= 0;
                    (part.Size, part.Position) = (new Vector2(box.Size.X, high - (given ? 0 : 20)), box.Position + new Vector2(0, given ? 0 : 10));
                }
                y += high;
            }
        }
    }

    // The bands of a side share its room. Something else that wants all of it does too.
    private static bool Shares(Control part) => part is Band || part.SizeFlagsVertical.HasFlag(SizeFlags.Expand);

    /// <summary>Where the parts of a band stand, so that those of all bands of a side stand below each other although its edge is slanted. Measured from the edge of the screen: the enemies are the mirror of the own side.</summary>
    /// <param name="Room">What is as wide as the side at its foot. All words stand in it.</param>
    internal readonly record struct Form(float Wide, float Room, bool Foes)
    {
        /// <summary>How wide the faces are beside the words. It is the same for one and for seven, so the words never move.</summary>
        public float Face { get; init; } = Room - 300;
        /// <summary>The middle of the flag, and below it that of the disc.</summary>
        public float Sign => Face + 36;
        /// <summary>The name, and below it all the other words.</summary>
        public float Words => Face + 74;
        public const float Margin = 24;
    }

    /// <summary>One who plays, and the key to all that can be chosen for him: his face, his flag and name, below them his disc and how he plays.</summary>
    internal sealed partial class Band : Button
    {
        /// <summary>From this height on the face fills the band and the words stand at its foot.</summary>
        public const float Tall = 340;

        public Nation? Nation { get; init; }
        public string Called { get; init; } = "";
        /// <summary>What stands below the name, one after the other.</summary>
        public (string Words, Color Colour)[] Says { get; init; } = [];
        /// <summary>What he does in a mission, in a line of its own.</summary>
        public string Part { get; init; } = "";
        public bool HasDisc { get; init; }
        public int? Colour { get; init; }
        public int? Start { get; init; }
        /// <summary>Places are chosen in this match.</summary>
        public bool Places { get; init; }
        /// <summary>A person, where computers play too: with a sign before the words.</summary>
        public bool Person { get; init; }
        /// <summary>The player himself: the one bright face.</summary>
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

        private Form _form;
        /// <summary>For the self-test.</summary>
        internal Form Columns => _form;
        private float _lean, _step;
        private bool Large => Size.Y >= Tall;

        public override void _Ready()
        {
            (FocusMode, TextureFilter, ClipContents) = (FocusModeEnum.None, TextureFilterEnum.LinearWithMipmaps, true);
            MouseDefaultCursorShape = Disabled ? CursorShape.Arrow : CursorShape.PointingHand;
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "hover_pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            MouseEntered += () => { if (!Disabled) Main.Point(); };
        }

        // What lies beyond the slanted edge belongs to the coast.
        public override bool _HasPoint(Vector2 at) => at.Y >= 0 && at.Y < Size.Y && at.X >= 0 && at.X <= Size.X && (_form.Foes != Game.Language.Rtl ? Size.X - at.X : at.X) < Edge(at.Y);
        private float Edge(float y) => _form.Room + 16 + _lean + (Size.Y - y) * _step;

        internal void Take(Form form, float lean, float step)
        {
            (_form, _lean, _step) = (form, lean, step);
            QueueRedraw();
        }

        /// <summary>On no side, as wide as its room.</summary>
        public Band Alone() { Resized += () => Take(new Form(Size.X, Size.X - 16, false) { Face = Size.Y * 1.1f }, 0, 0); return this; }

        public override void _Process(double delta) => QueueRedraw(); // he breathes

        // ---- How it is painted ----

        private static readonly Color _ground = new("0c1a23");

        public override void _Draw()
        {
            if (_form.Room <= 0) return;
            Look.Turn(this);
            bool narrow = false, large = Large, hot = !Disabled && (IsHovered() || HasFocus()) || Open, bright = Mine || hot;
            Color ground = Open ? _ground.Lerp(Kit.Lit, 0.8f) : hot ? _ground.Lerp(Kit.Rest, 0.16f) : _ground;
            float lean = (_form.Wide - _form.Room - 16) / 2, middle = Middle(large);
            // Beside the words the face goes a little below them and fades there.
            const float fade = 40;
            Rect2 face = large ? new Rect2(_form.Foes ? 0 : -lean, 0, Size.X + lean, Size.Y) : new Rect2(_form.Foes ? Size.X - _form.Face - fade / 2 : 0, 0, _form.Face + fade / 2, Size.Y);
            DrawRect(new Rect2(Vector2.Zero, Size), ground);
            if (Picture != null) SetupScreen.Cover(this, Picture, new Rect2(_form.Foes ? 0 : -lean, 0, Size.X + lean, Size.Y), Colors.White);
            else if (Awaits)
            {
                DrawRect(face, new Color("142a35"));
                Look.Icon(this, "person", large ? new Vector2(Size.X / 2, middle / 2) : new Vector2(_form.Foes ? Size.X - _form.Face / 2 : _form.Face / 2, Size.Y / 2), Math.Min(face.Size.X, face.Size.Y) * (large ? 0.4f : 0.66f), new Color(hot ? Colors.White : Kit.Quiet, 0.6f + 0.3f * Mathf.Sin(Time.GetTicksMsec() / 500f)));
            }
            else if (Nation == null)
            {
                float seen = Unknown.Draw(this, face, Which, large ? middle - 56 : null, _form.Foes, hot);
                if (large && seen < face.Size.X) (narrow, face) = (true, new Rect2(_form.Foes ? Size.X - seen : 0, 0, seen, Size.Y));
            }
            else
            {
                if (FaceArt.Of(Nation.Id) is { } art)
                {
                    Rect2 view = art.Near(face.Size);
                    if (large)
                    {
                        (float seen, view) = art.Over(face.Size, middle - 56);
                        if (seen < face.Size.X) (narrow, face) = (true, new Rect2(_form.Foes ? Size.X - seen : 0, 0, seen, Size.Y));
                    }
                    art.Draw(this, face, 1, default, view);
                }
                else CommanderFace.Draw(this, Nation, face);
                if (!bright) DrawRect(face, new Color(_ground, 0.22f));
            }
            if (large)
            {
                float from = middle - 130, full = middle - 50;
                DrawPolygon([new(0, from), new(Size.X, from), new(Size.X, full), new(0, full)], [new(ground, 0), new(ground, 0), new(ground, 0.86f), new(ground, 0.86f)]);
                DrawRect(new Rect2(0, full, Size.X, Size.Y - full), new Color(ground, 0.86f));
            }
            if (Picture == null && (narrow || !large))
            {
                float inner = _form.Foes ? face.Position.X : face.End.X, reach = narrow ? 2.5f * fade : fade, outer = inner + (_form.Foes ? reach : -reach);
                DrawPolygon([new(inner, 0), new(outer, 0), new(outer, Size.Y), new(inner, Size.Y)], [ground, new(ground, 0), new(ground, 0), ground]);
            }
            Words(large, middle, hot);
            Slab.Line(this, new Vector2(0, Size.Y - 1), new Vector2(Size.X, Size.Y - 1));
            if (Open || HasFocus())
            {
                // The whole band is the key, so its edge goes around all of it.
                Vector2[] round = [new(2, 2), new(Edge(2) - 8, 2), new(Edge(Size.Y - 2) - 8, Size.Y - 2), new(2, Size.Y - 2), new(2, 2)];
                if (_form.Foes) for (int n = 0; n < round.Length; n++) round[n].X = Size.X - round[n].X;
                DrawPolyline(round, HasFocus() ? Menu.Gold : Kit.Chosen, 4, true);
            }
            Look.Straight(this);
        }

        private bool Second => Says.Length > 0 || HasDisc;
        private float Middle(bool large) => large ? Size.Y - (Part != "" ? 94 : Second ? 66 : 42) : Size.Y / 2 - (Part != "" ? 14 : 0); // of the words

        private void Words(bool large, float middle, bool hot)
        {
            // A picture is nobody who plays, and beside the own flag stands the field for a name.
            float left = Picture != null ? Form.Margin : _form.Words, room = _form.Room - 8 - left, sign = Called == "" && Mine ? Form.Margin + 36 : _form.Sign;
            bool two = Second && Called != "";
            float named = left;
            float y = middle - (two ? large ? 28 : Math.Min(19, Size.Y * 0.22f) : 0), below = middle + (two ? large ? 30 : Math.Min(21, Size.Y * 0.25f) : 0);
            float At(float x) => _form.Foes ? Size.X - x : x;
            HorizontalAlignment side = _form.Foes ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            if (Nation != null)
            {
                Vector2 cloth = Called == "" && Mine ? new Vector2(72, 46) : new Vector2(48, 31);
                SetupScreen.DrawFlag(this, Nation.Flag, new Rect2(new Vector2(At(sign), y) - cloth / 2, cloth));
            }
            if (Called != "")
            {
                // The crest of a person lies on a plate in his colour, as on his pennant.
                int crest = Together.Called.CrestOf(Called);
                string called = (crest < 0 ? Called : Crest.Plain(Called)).Caps();
                float free = room - Arrow * (large ? Kit.Great : Kit.Title); // kept on every band, so that all names have one size
                int usual = large ? Kit.Great : LettersIn(free); // that of all names, whatever stands before this one
                if (crest >= 0)
                {
                    float plate = large ? 50 : 34;
                    Crest.Draw(this, crest, new Rect2(At(left + plate / 2) - plate / 2, y - plate / 2, plate, plate), Colour is { } own ? Sides.CoatOf(own) : Kit.Corner.Darkened(0.35f));
                    (left, free) = (left + plate + 10, free - plate - 10);
                }
                int size = Menu.Letters(called, usual, free, Look.Title, true);
                Look.Plain(this, new Vector2(At(left), y + size * 0.36f), called, size, Mine || hot ? Colors.White : Kit.Rest, side, Look.Title);
                Opens(left + Look.Wide(called, size, Look.Title), y, size);
                left = named;
            }
            if (HasDisc) PaintDisc(this, new Rect2(At(sign) - 24, below - 24, 48, 48), Colour, Start, Mine, 18, Places);
            if (Part != "") Look.Plain(this, new Vector2(At(left), below + (large ? 40 : 32)), Part, Menu.Letters(Part, Kit.Text, room, Look.Strong, true), Kit.Quiet, side, Look.Strong);
            // The words one after the other, from the name on.
            int letters = large ? Kit.Title : Kit.Text;
            (bool cup, int? number) = Won?.Invoke() ?? default;
            float x = left;
            if (Person) { Look.Icon(this, "person", new Vector2(At(x + letters / 2f - 2), below), letters, Kit.Quiet); x += letters + 6; }
            float rest = room - (x - left) - (cup ? number == null ? 34 : 62 : 0), all = Says.Sum(s => Look.Wide(s.Words, letters, Look.Strong) + 14);
            while (all > rest && letters > Kit.Small) { letters--; all = Says.Sum(s => Look.Wide(s.Words, letters, Look.Strong) + 14); }
            float end = x + rest;
            foreach ((string words, Color colour) in Says)
            {
                int fit = Menu.Letters(words, letters, end - x, Look.Strong, true);
                Look.Plain(this, new Vector2(At(x), below + fit * 0.36f), words, fit, colour, side, Look.Strong);
                x += Look.Wide(words, fit, Look.Strong) + 14;
            }
            if (Also != null) x += Also(this, new Vector2(At(x), below)) + 14;
            if (Called == "") Opens(x - 14, below, letters);
            if (!cup) return;
            Color gold = number == 0 ? new Color("5c6b74") : Menu.Gold; // no text
            Cups.Draw(this, new Vector2(At(x + 10), below), large ? 26 : 22, gold);
            if (number is { } cups) Look.Plain(this, new Vector2(At(x + 28), below + Kit.Text * 0.36f), $"{cups}", Kit.Text, number == 0 ? Kit.Quiet : gold, side, Look.Title);
        }

        /// <summary>How much room the arrow takes, for letters of a height of 1.</summary>
        private const float Arrow = 0.85f;

        // The same arrow as behind the name of the coast: a press opens what can be chosen. Who only looks at others sees none.
        private void Opens(float after, float y, int letters)
        {
            if (Disabled) return;
            float half = letters * 0.2f, middle = after + letters * 0.6f;
            var at = new Vector2(_form.Foes ? Size.X - middle : middle, y + 2);
            DrawPolyline([at + new Vector2(-half, -half / 2), at + new Vector2(0, half / 2), at + new Vector2(half, -half / 2)], Kit.Chosen, Math.Max(2, letters * 0.075f), true);
        }

        // One size for all bands: the one with which most countries have room.
        private static int LettersIn(float room)
        {
            int size = Kit.Title;
            while (size > Kit.Small && Nation.All.Count(n => Look.Wide(Shown(n.Name).Caps(), size, Look.Title) > room) > 1) size--;
            return size;
        }
    }
}
