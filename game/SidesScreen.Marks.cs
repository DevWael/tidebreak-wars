using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who stands where on the coast: a ring on the ground in the colour of each, and over it a plate with his face, his flag and how he plays. docs/teams.md, "Your place and your colour".
public abstract partial class SidesScreen
{
    private protected static Color ShadeOf(int? colour) => colour is { } c ? Sides.Shade(c) : Open;

    /// <summary>A place on the map: small for a vent, large and with a sign for a base.</summary>
    internal static void Dot(Control on, Vector2 at, string icon, Color colour, float size)
    {
        float wide = icon == "" ? 7 : 14;
        on.DrawCircle(at, wide * size, Menu.Dark, true, -1, true);
        on.DrawCircle(at, (wide - 2) * size, colour, true, -1, true);
        if (icon != "") Look.Icon(on, icon, at, 17 * size, Menu.Dark);
    }

    private sealed partial class MapMarks(SidesScreen page) : Control
    {
        private readonly List<StartKey> _keys = [];
        private readonly List<Plate> _plates = [];
        private readonly Poles _poles = new();
        private bool _near; // the mouse is on the coast: then it shows more than the places

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(_poles);
            _poles.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            Show();
        }

        public override void _Process(double delta)
        {
            bool near = IsVisibleInTree() && GetGlobalRect().HasPoint(GetGlobalMousePosition());
            if (near == _near) return;
            _near = near;
            QueueRedraw();
        }

        /// <summary>Everybody as he was chosen.</summary>
        public new void Show()
        {
            bool there = page._scene == null && page._relief.Visible && page._relief.Points.X > 0 && CoastWork.IsReady(page.MapNow) && page._relief.Shown == MapFile.Plan(page.MapNow).Id; // before that nobody knows where they lie
            Visible = there;
            foreach (Control old in _keys.Concat<Control>(_plates)) { RemoveChild(old); old.QueueFree(); }
            _keys.Clear();
            _plates.Clear();
            MapPlan plan = MatchChoice.PlanOf(page.MapNow);
            for (int n = 0; n < plan.Starts.Length; n++)
            {
                int start = n;
                Holder? has = page.HolderOf(n);
                // A free place is there only where it can be taken.
                if (has == null && !page.CanPlace) continue;
                var key = new StartKey(has is { } one ? ShadeOf(one.Colour) : null, $"{n + 1}", has is { Mine: true }, has is { Dealt: true }) { Name = $"Start{n + 1}", Place = plan.Starts[n].Land, Disabled = !page.CanPlace || has is { Fixed: true } }; // no text
                key.Pressed += () => { Main.Click(); page.TakePlace(start); };
                _keys.Add(key);
                AddChild(key);
                if (has is not { } who) continue;
                var plate = new Plate(who, page._tight) { Name = $"Plate{n + 1}", Of = key }; // no text
                plate.Pressed += () => { if (who.Band != "" && page.FindChild(who.Band, true, false) is Band { Disabled: false }) { Main.Click(); page.Press(who.Band); } };
                _plates.Add(plate);
            }
            MoveChild(_poles, -1);
            foreach (Plate plate in _plates) AddChild(plate);
            if (page._byKeys && page._window == null) page.Reach((Control?)page._panel ?? page);
            Arrange();
            page.PlaceNotices();
        }

        public void Arrange()
        {
            QueueRedraw();
            _poles.All = [];
            if (!Visible || page._relief.Points.X <= 0) return;
            float scale = page._tight ? 0.9f : 1;
            foreach (StartKey key in _keys)
            {
                float near = Math.Clamp(page._relief.Near(new Vector2(key.Place[0], key.Place[1]) / (Map.CellSize * page._relief.Points)), 0.82f, 1.2f) * scale;
                var half = new Vector2(44, 21) * near;
                key.At = page.OnStage(key.Place);
                (key.Size, key.Position) = (half * 2, key.At - half);
            }
            // Those in front stand where they want, and those behind them make room.
            var taken = new List<Rect2> { new(page._name.Position, page._name.Size) };
            Rect2[] rings = [.. _keys.Select(k => k.GetRect())];
            var poles = new List<(Vector2, Vector2)>();
            foreach (Plate plate in _plates.OrderByDescending(p => p.Of.At.Y))
            {
                Vector2 size = plate.CustomMinimumSize, at = plate.Of.At;
                float best = float.MaxValue;
                Vector2 stands = default;
                foreach (float up in (ReadOnlySpan<float>)[38, 62, 90, 122])
                    foreach (float share in (ReadOnlySpan<float>)[0.5f, 0.2f, 0.8f, 0.06f, 0.94f])
                    {
                        var box = new Rect2(at.X - size.X * share, at.Y - up * scale - size.Y, size);
                        float cost = up * 3 + Math.Abs(share - 0.5f) * 60 + taken.Sum(t => t.Intersection(box.Grow(3)).Area) * 2 + rings.Sum(r => r.Intersection(box).Area) * 0.5f;
                        Rect2 all = new(8, 8, page.StageSize.X - 16, page.CoastRoom.End.Y - 8);
                        cost += (size.X * size.Y - all.Intersection(box).Area) * 4;
                        if (cost < best) (best, stands) = (cost, box.Position);
                    }
                (plate.Size, plate.Position) = (size, stands.Round());
                taken.Add(plate.GetRect());
                taken.Add(new Rect2(at.X - 3, stands.Y, 6, at.Y - stands.Y));
                poles.Add((at, new Vector2(at.X, stands.Y + size.Y)));
            }
            _poles.All = [.. poles];
            _poles.QueueRedraw();
        }

        public override void _Draw()
        {
            if (!Visible || page._relief.Points.X <= 0) return;
            MapPlan plan = MatchChoice.PlanOf(page.MapNow);
            // In a match for the vents their places are new each time.
            if (page.Frame.Mode == MatchMode.Bases && _near) foreach (int[] place in plan.Vents.SelectMany(v => v.Places).SelectMany(p => p)) Dot(this, page.OnStage(place), "", Menu.Gold, 0.75f);
            if (!page.CanPlace) return;
            int? own = page.OwnStart;
            int[] door = [.. page.AtTheDoor().Select(d => d.Start)];
            for (int one = 0; one < plan.Starts.Length; one++)
                for (int other = one + 1; other < plan.Starts.Length; other++)
                {
                    if (!MatchChoice.AreNear(plan, one, other)) continue;
                    bool danger = one == own && door.Contains(other) || other == own && door.Contains(one);
                    if (!danger && !_near) continue;
                    Vector2 from = page.OnStage(plan.Starts[one].Land), to = page.OnStage(plan.Starts[other].Land), way = (to - from).Normalized() * 30;
                    DrawLine(from + way, to - way, new Color(Menu.Dark, 0.75f), danger ? 7 : 4.5f, true);
                    DrawDashedLine(from + way, to - way, danger ? Look.Danger : Colors.White, danger ? 3.5f : 1.8f, danger ? 12 : 7, true, true);
                }
        }
    }

    /// <summary>What holds the plates, over the rings and below the plates.</summary>
    private sealed partial class Poles : Control
    {
        public (Vector2 Foot, Vector2 Head)[] All = [];
        public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw()
        {
            foreach ((Vector2 foot, Vector2 head) in All)
            {
                DrawLine(foot, head, new Color(Menu.Dark, 0.6f), 5, true);
                DrawLine(foot, head, Colors.White, 2.5f, true);
                DrawCircle(foot, 4, Colors.White, true, -1, true);
            }
        }
    }

    /// <summary>A start place on the ground: a ring in the colour of who stands there, small and dark with its number while it is free.</summary>
    private sealed partial class StartKey(Color? holder, string number, bool mine, bool dealt) : Button
    {
        public int[] Place { get; init; } = [];
        public Vector2 At { get; set; }

        public override void _Ready()
        {
            (FocusMode, MouseDefaultCursorShape) = (FocusModeEnum.None, Disabled ? CursorShape.Arrow : CursorShape.PointingHand);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            MouseEntered += () => { if (!Disabled) Main.Point(); };
        }

        public override void _Draw()
        {
            bool hot = IsHovered() && !Disabled;
            Vector2 half = Size / 2;
            void Ring(float share, Color colour, float wide = -1)
            {
                Vector2[] round = [.. Enumerable.Range(0, 41).Select(n => half + new Vector2(MathF.Cos(n * Mathf.Tau / 40) * (half.X - 3), MathF.Sin(n * Mathf.Tau / 40) * (half.Y - 3)) * share)];
                if (wide < 0) DrawColoredPolygon(round[..40], colour); else DrawPolyline(round, colour, wide, true);
            }
            if (holder is not { } shade)
            {
                Ring(0.62f, new Color(Kit.Ground, hot ? 0.95f : 0.8f));
                Ring(0.62f, hot ? Colors.White : Kit.Rest, hot ? 3 : 2);
                Look.Plain(this, half + new Vector2(0, 7), number, 20, Colors.White, HorizontalAlignment.Center, Look.Strong);
                return;
            }
            Ring(1, new Color(shade, hot ? 0.62f : dealt ? 0.28f : 0.45f));
            Ring(1, new Color(Menu.Dark, 0.8f), 7);
            Ring(1, hot || mine ? shade.Lightened(0.35f) : shade, 4);
            if (!dealt) Ring(0.8f, new Color(1, 1, 1, 0.75f), 1.5f); // he has chosen it
        }
    }

    /// <summary>Who stands there. A press opens the same as one on his row.</summary>
    private sealed partial class Plate : Button
    {
        private readonly Holder _who;
        private readonly float _high, _letters, _left;
        public StartKey Of { get; init; } = null!;

        public Plate(Holder who, bool tight)
        {
            _who = who;
            _high = tight ? 56 : 64;
            _letters = tight ? 20 : Kit.Text;
            _left = _high + 12;
            string name = Name_;
            float below = 22 + (who.Level is { } level ? Look.Wide(T(MatchChoice.NameOf(level)), Kit.Small, Look.Strong) + 10 + LevelWide(13) : Look.Wide(who.Says, Kit.Small, Look.Strong));
            CustomMinimumSize = new Vector2(_left + Math.Clamp(Math.Max((who.Nation != null ? 44 : 0) + Look.Wide(name, (int)_letters, Look.Title), below), 60, 210) + 14, _high);
            SetMeta(OnlyMouse, true);
        }

        private string Name_ => _who.Called != "" ? _who.Called : Together.Called.CrestOf(_who.Name) < 0 ? _who.Name : Crest.Plain(_who.Name);

        public override void _Ready()
        {
            (FocusMode, MouseDefaultCursorShape, TextureFilter) = (FocusModeEnum.None, CursorShape.PointingHand, TextureFilterEnum.LinearWithMipmaps);
            foreach (string state in (ReadOnlySpan<string>)["normal", "hover", "pressed", "disabled"]) AddThemeStyleboxOverride(state, new StyleBoxEmpty()); // no text
            var face = new FaceView(_who.Nation, 2) { Instead = _who.Picture };
            AddChild(face);
            void Put() => (face.Size, face.Position) = (new Vector2(_high, _high - 4), new Vector2(Game.Language.Rtl ? Size.X - _high : 0, 0));
            Resized += Put; // from right to left it stands where the size of the plate says
            Put();
        }

        public override void _Draw()
        {
            Look.Turn(this);
            bool hot = IsHovered();
            DrawRect(new Rect2(-2, -2, Size.X + 4, Size.Y + 4), new Color(0, 0.02f, 0.04f, 0.45f));
            DrawRect(new Rect2(Vector2.Zero, Size), hot ? new Color("1b3a4b") : new Color("0a1720", 0.96f));
            DrawRect(new Rect2(0, Size.Y - 4, Size.X, 4), ShadeOf(_who.Colour));
            float x = _left, above = _high * 0.31f, below = _high * 0.70f, room = Size.X - _left - 10;
            if (_who.Nation != null) { SetupScreen.DrawFlag(this, _who.Nation.Flag, new Rect2(x, above - 11, 35, 23)); x += 44; room -= 44; }
            int size = Menu.Letters(Name_, (int)_letters, room, Look.Title, true);
            Look.Plain(this, new Vector2(x, above + size * 0.36f), Name_, size, Colors.White, font: Look.Title);
            PaintSide(this, new Vector2(_left + 7, below), _who.Friend, 14);
            string word = _who.Level is { } level ? T(MatchChoice.NameOf(level)) : _who.Says;
            Look.Plain(this, new Vector2(_left + 22, below + 6), word, Menu.Letters(word, Kit.Small, Size.X - _left - 30 - (_who.Level != null ? LevelWide(13) + 10 : 0), Look.Strong, true), Kit.Rest, font: Look.Strong);
            if (_who.Level is { } plays) PaintLevel(this, new Vector2(_left + 32 + Look.Wide(word, Kit.Small, Look.Strong), below), plays, 13);
            Look.Straight(this);
        }
    }
}
