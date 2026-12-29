using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The two sides at the edges of the screen: for everybody who plays a band with his face, below the name of his side. Everything is measured from left to right and mirrored as a whole.
public sealed partial class SetupScreen
{
    private Control _own = null!, _foes = null!;
    private readonly List<(Control Part, float High)> _ownParts = [], _foeParts = []; // without a height: a band, which takes its share of the room

    private void AddSides(Control page)
    {
        page.AddChild(_own = new SideGround { MouseFilter = MouseFilterEnum.Ignore });
        page.AddChild(_foes = new SideGround { MouseFilter = MouseFilterEnum.Ignore });
    }

    private void ClearSides()
    {
        foreach (Control side in (Control[])[_own, _foes]) foreach (Node old in side.GetChildren()) { side.RemoveChild(old); old.QueueFree(); }
        _ownParts.Clear();
        _foeParts.Clear();
    }

    private sealed partial class SideGround : Control
    {
        public override void _Draw() => Slab.Paint(this, [new(-8, -8), new(Size.X + 8, -8), new(Size.X + 8, Size.Y + 8), new(-8, Size.Y + 8)]);
    }

    /// <summary>A name above the bands of a side, and at its end room for one key.</summary>
    /// <param name="all">What holds for everybody below it, so that no band says it again.</param>
    private HBoxContainer Heading(bool own, string name, bool first, string all = "")
    {
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        head.AddThemeConstantOverride("separation", 12); // no text
        (own ? _own : _foes).AddChild(head);
        Label words = Menu.Tag(head, name, own ? Kit.Ally : Kit.Enemy, first ? Kit.Title : Kit.Text);
        if (all != "") words = Menu.Words(head, all, Kit.Text, Kit.Quiet, Look.Strong);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        (own ? _ownParts : _foeParts).Add((head, first ? 56 : _tight ? 34 : 40));
        return head;
    }

    /// <summary>Something else that stands on a side below its bands, as high as it needs.</summary>
    private T Under<T>(bool own, T part) where T : Control
    {
        (own ? _own : _foes).AddChild(part);
        (own ? _ownParts : _foeParts).Add((part, -1));
        return part;
    }

    private void ArrangeSides()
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
            Band[] bands = [.. parts.Select(p => p.Part).OfType<Band>()];
            float room = foot - parts.Where(p => p.Part is not Band).Sum(Of);
            // The own face is the largest of its side, and gives up height for friends.
            int friends = foes ? 0 : bands.Length - 1;
            float each = foes ? room / Math.Max(1, bands.Length) : friends == 0 ? 0 : Math.Clamp(room / (friends + 2.3f), 76, 200);
            // He stays large as long as his friends have room for their two lines.
            if (friends > 0 && room - each * friends < Band.Tall && (room - Band.Tall) / friends is >= 88 and var lower) each = lower;
            float least = foes || friends == 0 ? bands.Length == 0 ? 0 : foes ? each : room : each;
            var form = new Form(wide, inner, Math.Clamp(least * 1.05f, 80, inner - 224 - Level), foes, bands.Length == 1 || foes && each >= Band.Tall);
            float y = 0;
            foreach ((Control part, float _) in parts)
            {
                float high = part is Band band ? foes ? each : band.Mine ? room - each * friends : each : Of((part, parts.First(p => p.Part == part).High));
                if (part is Band one) { (one.Size, one.Position) = (new Vector2(wide, high), new Vector2(0, y)); one.Take(form, Slant * (1 - (y + high) / FootTop), Slant / FootTop); }
                else
                {
                    var box = new Rect2(foes ? wide - inner + 8 : 24, y + (high < 0 ? 0 : 0), inner - 32, high);
                    if (rtl) box.Position = new Vector2(wide - box.End.X, y);
                    bool given = parts.First(p => p.Part == part).High >= 0;
                    (part.Size, part.Position) = (new Vector2(box.Size.X, high - (given ? 0 : 20)), box.Position + new Vector2(0, given ? 0 : 10));
                }
                y += high;
            }
        }
    }

    /// <summary>The columns of a side, so that the names, the levels and the discs of all its bands stand below each other although its edge is slanted.</summary>
    /// <param name="Room">What is as wide as the side at its foot. All words stand in it.</param>
    /// <param name="Face">How wide the faces are beside the words.</param>
    /// <param name="Free">No other band is below it: its words begin at the edge of the screen.</param>
    private readonly record struct Form(float Wide, float Room, float Face, bool Foes, bool Free)
    {
        public const float Flag = 48, Spot = 76;
        public float Disc => Foes ? Wide - Room : Room - Spot;
        public float FlagAt(bool tall) => Foes ? tall ? Disc + Spot + 6 : Wide - Face - 8 - Flag : tall && Free ? 24 : Face + 12;
        public float Words(bool tall) => Foes && !tall ? Disc + Spot + 4 : FlagAt(tall) + (tall && Free ? 72 : Flag) + 12;
        public float End(bool tall) => !Foes ? Disc - 4 : tall ? Wide - 16 : FlagAt(false) - 12;
    }

    /// <summary>One who plays: his face, his flag and name, and what of him can be chosen.</summary>
    /// <param name="held">The field whose list is open, or the key with the focus.</param>
    private sealed partial class Band(Nation? nation, string name, string? second, Func<Control?> held, Action? country) : Control, IRow
    {
        /// <summary>From this height on the face fills the band and the words stand at its foot.</summary>
        public const float Tall = 340;

        /// <summary>The player himself: the one bright face.</summary>
        public bool Mine { get; init; }
        /// <summary>Which outline he has while nobody knows him.</summary>
        public int Which { get; init; }
        /// <summary>His words end at his face, as they begin at it on the own side.</summary>
        public bool Ends => _form.Foes && !Large;
        public Texture2D? Picture { get; init; }
        public bool Hot { get; private set; }

        private Form _form;
        private float _lean, _step;
        private bool Large => Size.Y >= Tall;

        private readonly List<(Control Part, float Wide)> _line = []; // below the name
        private Control? _disc;
        private Button? _key;

        public override void _Ready()
        {
            (MouseFilter, TextureFilter, ClipContents) = (country == null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop, TextureFilterEnum.LinearWithMipmaps, true);
            if (country != null) MouseDefaultCursorShape = CursorShape.PointingHand;
        }

        /// <summary>The key of the country, on the face. The words of the band do the same.</summary>
        public void AddKey(string id)
        {
            _key = new Button { Name = id, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand };
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed"]) _key.AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            _key.Pressed += Press;
            AddChild(_key);
        }

        /// <summary>The children that were added since the last call stand in one line below the name, or are its disc.</summary>
        public void Line(float wide) => _line.Add((GetChild<Control>(-1), wide));
        public void Disc() => _disc = GetChild<Control>(-1);

        private void Press() { Main.Click(); country?.Invoke(); }

        public override void _GuiInput(InputEvent input) { if (country != null && input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); Press(); } }

        // What lies beyond the slanted edge belongs to the coast.
        public override bool _HasPoint(Vector2 at)
        {
            if (Game.Language.Rtl) at.X = Size.X - at.X;
            float edge = _form.Room + 16 + _lean + (Size.Y - at.Y) * _step;
            return at.Y >= 0 && at.Y < Size.Y && at.X >= 0 && at.X <= Size.X && (_form.Foes ? Size.X - at.X : at.X) < edge;
        }

        // ---- Where its parts stand ----

        private float Middle => Large ? Size.Y - (_line.Count > 0 || second != null ? 66 : 42) : Size.Y / 2; // of the words

        public void Take(Form form, float lean, float step)
        {
            (_form, _lean, _step) = (form, lean, step);
            float x = Ends ? form.End(false) + 7 : form.Words(Large) - 12, y = name == "" && !Large ? Middle - Kit.Low / 2 : Middle - 2;
            foreach ((Control part, float wide) in _line)
            {
                if (Ends) x -= wide;
                Put(part, new Rect2(x, y, wide, Kit.Low));
                if (!Ends) x += wide;
            }
            if (_disc != null) { float high = Large ? 68 : 56; Put(_disc, new Rect2(form.Disc, Middle - high / 2, Form.Spot, high)); }
            if (_key != null) Put(_key, Large ? new Rect2(form.Foes ? Size.X - form.Room : 8, 8, form.Room - 8, Middle - 70) : new Rect2(form.Foes ? Size.X - form.Face : 6, 6, form.Face - 6, Size.Y - 12));
            QueueRedraw();
        }

        private void Put(Control part, Rect2 box)
        {
            if (Game.Language.Rtl) box.Position = new Vector2(Size.X - box.End.X, box.Position.Y);
            part.CustomMinimumSize = Vector2.Zero;
            (part.Size, part.Position) = (box.Size, box.Position);
        }

        public override void _Process(double delta)
        {
            Control? on = GetViewport().GuiGetHoveredControl(), kept = held();
            bool hot = Has(on) || Has(kept);
            if (hot != Hot) { Hot = hot; foreach (Node child in GetChildren()) (child as CanvasItem)?.QueueRedraw(); }
            QueueRedraw(); // he breathes
        }

        private bool Has(Control? part) => part != null && IsInstanceValid(part) && (part == this || IsAncestorOf(part));

        // ---- How it is painted ----

        public override void _Draw()
        {
            if (_form.Room <= 0) return;
            Look.Turn(this);
            Color ground = new("0c1a23"), clear = new(ground, 0);
            bool narrow = false, large = Large, bright = Mine || Hot;
            float lean = (_form.Wide - _form.Room - 16) / 2;
            // Beside the words the face goes a little below them and fades there.
            const float fade = 40;
            Rect2 face = large ? new Rect2(_form.Foes ? 0 : -lean, 0, Size.X + lean, Size.Y) : new Rect2(_form.Foes ? Size.X - _form.Face - fade / 2 : 0, 0, _form.Face + fade / 2, Size.Y);
            DrawRect(new Rect2(Vector2.Zero, Size), ground);
            if (Picture != null) Cover(this, Picture, new Rect2(_form.Foes ? 0 : -lean, 0, Size.X + lean, Size.Y), Colors.White);
            else if (nation == null)
            {
                float seen = Unknown.Draw(this, face, Which, large ? Middle - 56 : null, _form.Foes, Hot);
                if (large && seen < face.Size.X) (narrow, face) = (true, new Rect2(_form.Foes ? Size.X - seen : 0, 0, seen, Size.Y));
            }
            else
            {
                if (FaceArt.Of(nation.Id) is { } art)
                {
                    Rect2 view = art.Near(face.Size);
                    if (large)
                    {
                        (float seen, view) = art.Over(face.Size, Middle - 56);
                        if (seen < face.Size.X) (narrow, face) = (true, new Rect2(_form.Foes ? Size.X - seen : 0, 0, seen, Size.Y));
                    }
                    art.Draw(this, face, 1, default, view);
                }
                else CommanderFace.Draw(this, nation, face);
                if (!bright) DrawRect(face, new Color(ground, 0.22f));
            }
            if (large)
            {
                float from = Middle - 130, full = Middle - 46;
                DrawPolygon([new(0, from), new(Size.X, from), new(Size.X, full), new(0, full)], [clear, clear, new(ground, 0.84f), new(ground, 0.84f)]);
                DrawRect(new Rect2(0, full, Size.X, Size.Y - full), new Color(ground, 0.84f));
            }
            if (Picture == null && (narrow || !large))
            {
                float inner = _form.Foes ? face.Position.X : face.End.X, reach = narrow ? 2.5f * fade : fade, outer = inner + (_form.Foes ? reach : -reach);
                DrawPolygon([new(inner, 0), new(outer, 0), new(outer, Size.Y), new(inner, Size.Y)], [ground, clear, clear, ground]);
            }
            if (Hot && country != null) DrawRect(new Rect2(Vector2.Zero, Size), new Color(Kit.Chosen, 0.05f));
            Words(large);
            Slab.Line(this, new Vector2(0, Size.Y - 1), new Vector2(Size.X, Size.Y - 1));
            Look.Straight(this);
        }

        private void Words(bool large)
        {
            bool lines = _line.Count > 0 || second != null;
            float left = _form.Words(large), room = _form.End(large) - left - (country == null ? 0 : 26), y = Middle - (lines ? large ? 30 : 20 : 0);
            int size = large ? Kit.Great : LettersIn(room);
            string called = name.Caps();
            size = Menu.Letters(called, size, room, Look.Title, true);
            if (nation != null)
            {
                Vector2 cloth = large && _form.Free ? new Vector2(72, 46) : new Vector2(Form.Flag, 31);
                DrawFlag(this, nation.Flag, new Rect2(new Vector2(_form.FlagAt(large), y - cloth.Y / 2), cloth));
            }
            float wide = Look.Wide(called, size, Look.Title), end = _form.End(large);
            Look.Plain(this, new Vector2(Ends ? end - 24 - wide : left, y + size * 0.36f), called, size, Mine || Hot ? Colors.White : Kit.Rest, font: Look.Title);
            if (country != null)
            {
                // Without a name it stands below the question mark.
                Vector2 at = name == "" ? new(large ? left + 6 : _form.Foes ? Size.X - _form.Face / 2 : _form.Face / 2, large ? y : Size.Y - 14) : new(Ends ? end - 8 : left + wide + 16, y + 1);
                DrawPolyline([at + new Vector2(-6, -3), at + new Vector2(0, 3.5f), at + new Vector2(6, -3)], Hot ? Colors.White : new Color(Kit.Chosen, 0.75f), 2.4f, true);
            }
            if (second != null) Look.Plain(this, new Vector2(left, Middle + 28), second, Kit.Text, Kit.Chosen, font: Look.Strong);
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
