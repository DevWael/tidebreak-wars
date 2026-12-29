using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The start places on the picture of the map: a numbered button for each. docs/teams.md, "Your place and your colour".
public sealed partial class SetupScreen
{
    private static Color ShadeOf(int player) => MatchChoice.ColourOf(player) is { } colour ? Sides.Shade(colour) : Open;

    /// <summary>A place on the map: small for a vent, large and with a sign for a base.</summary>
    internal static void Dot(Control on, Vector2 at, string icon, Color colour, float size)
    {
        float wide = icon == "" ? 7 : 14;
        on.DrawCircle(at, wide * size, Menu.Dark, true, -1, true);
        on.DrawCircle(at, (wide - 2) * size, colour, true, -1, true);
        if (icon != "") Look.Icon(on, icon, at, 17 * size, Menu.Dark);
    }

    /// <summary>The start places in the colours of who has them. Under the mouse also the vents, the names, and a line between two places that are near each other.</summary>
    /// <param name="choose">Called with the place that was pressed.</param>
    private sealed partial class MapMarks(Texture2D picture, Action<int> choose) : Control
    {
        private readonly List<Button> _keys = [];
        private bool _near; // the mouse is on the map: then it shows more than the places
        private float Reach => Menu.Tight ? 16 : 19;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            Resized += Arrange;
            Show();
        }

        public override void _Process(double delta)
        {
            bool near = IsVisibleInTree() && GetGlobalRect().HasPoint(GetGlobalMousePosition());
            if (near == _near) return;
            _near = near;
            QueueRedraw();
        }

        /// <summary>Everything as it was chosen.</summary>
        public new void Show()
        {
            Visible = CoastWork.IsReady(MatchChoice.Map); // before that nobody knows where they lie
            int places = MatchChoice.CanPlace ? MatchChoice.Plan.Starts.Length : 0;
            while (_keys.Count > places) { Button last = _keys[^1]; _keys.RemoveAt(_keys.Count - 1); RemoveChild(last); last.QueueFree(); }
            while (_keys.Count < places)
            {
                int start = _keys.Count;
                var key = new Button { Name = $"Start{start + 1}", Text = $"{start + 1}", MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.None }; // no text
                key.AddThemeFontOverride("font", Look.Strong);
                key.AddThemeFontSizeOverride("font_size", (int)(Reach * 1.15f));
                key.Pressed += () => { Main.Click(); choose(start); };
                _keys.Add(key);
                AddChild(key);
            }
            for (int n = 0; n < places; n++)
            {
                int holder = MatchChoice.HolderOfStart(n);
                Color colour = holder < 0 ? Open : ShadeOf(holder);
                foreach ((string state, float lighter) in (ReadOnlySpan<(string, float)>)[("normal", 0), ("hover", 0.35f), ("pressed", 0.5f)])
                {
                    var round = new StyleBoxFlat { BgColor = colour.Lightened(lighter), BorderColor = holder == 0 ? Colors.White : holder > 0 && MatchChoice.Many ? MatchChoice.Seats[holder - 1].Team == 0 ? Look.Good : Look.Danger : Menu.Dark, AntiAliasingSize = 0.8f };
                    round.SetCornerRadiusAll((int)Reach);
                    round.SetBorderWidthAll(holder == 0 || holder > 0 && MatchChoice.Many ? 4 : 2);
                    _keys[n].AddThemeStyleboxOverride(state, round);
                }
                Color ink = colour.Luminance > 0.42f ? Menu.Dark : Colors.White;
                foreach (string state in (ReadOnlySpan<string>)["font_color", "font_hover_color", "font_pressed_color", "font_focus_color"]) _keys[n].AddThemeColorOverride(state, ink);
            }
            Arrange();
        }

        /// <summary>Where a place of the map file lies on the picture, which keeps its proportions in the middle of its room.</summary>
        private Vector2 On(int[] place)
        {
            Vector2 cells = picture.GetSize();
            float scale = Math.Min(Size.X / cells.X, Size.Y / cells.Y), point = Map.CellSize * (MatchChoice.Plan.Practice ? PlainLand.CardStep : 1); // mm for each point of the picture
            return (Size - cells * scale) / 2 + new Vector2(place[0], place[1]) / point * scale;
        }

        public void Arrange()
        {
            QueueRedraw();
            if (picture.GetSize().X <= 0 || !Visible) return;
            for (int n = 0; n < _keys.Count; n++) (_keys[n].Size, _keys[n].Position) = (Vector2.One * Reach * 2, On(MatchChoice.Plan.Starts[n].Land) - Vector2.One * Reach);
        }

        public override void _Draw()
        {
            MapPlan plan = MatchChoice.Plan;
            if (picture.GetSize().X <= 0) return;
            // In a match for the vents their places are new each time.
            if (MatchChoice.Bases && _near) foreach (int[] place in plan.Vents.SelectMany(v => v.Places).SelectMany(p => p)) Dot(this, On(place), "", Menu.Gold, 0.75f);
            if (!MatchChoice.CanPlace)
            {
                for (int side = 0; side < 2; side++) Dot(this, On(plan.Starts[side].Land), side == 0 ? "home" : "attack", side == 0 ? ShadeOf(0) : Look.TeamColour[1], 1);
                return;
            }
            int[] door = MatchChoice.AtTheDoor();
            for (int one = 0; one < plan.Starts.Length; one++)
                for (int other = one + 1; other < plan.Starts.Length; other++)
                {
                    if (!MatchChoice.AreNear(plan, one, other)) continue;
                    int a = MatchChoice.HolderOfStart(one), b = MatchChoice.HolderOfStart(other);
                    bool danger = a == 0 && door.Contains(b) || b == 0 && door.Contains(a);
                    if (!danger && !_near) continue;
                    Vector2 from = On(plan.Starts[one].Land), to = On(plan.Starts[other].Land), way = (to - from).Normalized() * Reach;
                    DrawLine(from + way, to - way, new Color(Menu.Dark, 0.75f), danger ? 7 : 4.5f, true);
                    DrawDashedLine(from + way, to - way, danger ? Look.Danger : Colors.White, danger ? 3.5f : 1.8f, danger ? 12 : 7, true, true);
                }
            // Who is who tell the colours. The names come with the mouse.
            for (int n = 0; n < plan.Starts.Length && _near; n++)
            {
                if (MatchChoice.HolderOfStart(n) is not (>= 0 and var holder)) continue;
                string name = MatchChoice.NameOf(holder);
                float wide = Look.Wide(name, Kit.Small, Look.Strong) + 12;
                Vector2 at = On(plan.Starts[n].Land) + new Vector2(0, Reach + 13);
                if (at.Y + 12 > Size.Y) at.Y -= 2 * Reach + 26;
                var plate = new Rect2(Math.Clamp(at.X - wide / 2, 0, Math.Max(0, Size.X - wide)), at.Y - 11, wide, 22);
                DrawRect(plate, new Color(Menu.Dark, 0.88f));
                Look.Plain(this, plate.Position + new Vector2(6, 17), name, Kit.Small, Colors.White, font: Look.Strong);
            }
        }
    }
}
