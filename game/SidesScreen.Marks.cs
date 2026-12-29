using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The start places on the picture of the map: a numbered button for each. docs/teams.md, "Your place and your colour".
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

    /// <summary>The start places in the colours of who has them. Under the mouse also the vents, the names, and a line between two places that are near each other.</summary>
    private sealed partial class MapMarks(Texture2D picture, SidesScreen page) : Control
    {
        private readonly List<Button> _keys = [];
        private bool _near; // the mouse is on the map: then it shows more than the places
        public const float Reach = 24;
        /// <summary>Whether a point of the map lies between the two edges.</summary>
        public Predicate<Vector2>? Seen { get; init; }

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
            Visible = CoastWork.IsReady(page.MapNow); // before that nobody knows where they lie
            int places = page.CanPlace ? MapFile.PlacesOf(page.MapNow) : 0;
            while (_keys.Count > places) { Button last = _keys[^1]; _keys.RemoveAt(_keys.Count - 1); RemoveChild(last); last.QueueFree(); }
            while (_keys.Count < places)
            {
                int start = _keys.Count;
                var key = new Button { Name = $"Start{start + 1}", Text = $"{start + 1}", MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.None }; // no text
                key.AddThemeFontOverride("font", Look.Strong);
                key.Pressed += () => { Main.Click(); page.TakePlace(start); };
                _keys.Add(key);
                AddChild(key);
            }
            // The places that this match uses are bright: those that somebody has, and all others when chance needs every one of them.
            bool all = places - Enumerable.Range(0, places).Count(n => page.HolderOf(n) != null) <= page.Unplaced;
            for (int n = 0; n < places; n++)
            {
                Holder? has = page.HolderOf(n);
                bool mine = has is { Mine: true };
                _keys[n].Disabled = has is { Fixed: true };
                DressPlace(_keys[n], Reach, has is { } one ? ShadeOf(one.Colour) : null, mine ? Colors.White : page.Many && has is { } other ? other.Friend ? Kit.Ally : Look.Danger : Kit.Ground, mine || page.Many ? 4 : 2, all);
            }
            Arrange();
        }

        /// <summary>Where a place of the map file lies on it.</summary>
        public Vector2 On(int[] place) => ShareOf(picture, MatchChoice.PlanOf(page.MapNow), place) * Size;

        public void Arrange()
        {
            QueueRedraw();
            // At the table another coast can lie before its keys are there: Show comes next.
            if (picture.GetSize().X <= 0 || !Visible || _keys.Count > MatchChoice.PlanOf(page.MapNow).Starts.Length) return;
            for (int n = 0; n < _keys.Count; n++) (_keys[n].Size, _keys[n].Position) = (Vector2.One * Reach * 2, On(MatchChoice.PlanOf(page.MapNow).Starts[n].Land) - Vector2.One * Reach);
        }

        public override void _Draw()
        {
            MapPlan plan = MatchChoice.PlanOf(page.MapNow);
            if (picture.GetSize().X <= 0) return;
            // In a match for the vents their places are new each time.
            if (page.Frame.Mode == MatchMode.Bases && _near) foreach (int[] place in plan.Vents.SelectMany(v => v.Places).SelectMany(p => p)) if (Seen?.Invoke(On(place)) != false) Dot(this, On(place), "", Menu.Gold, 0.75f);
            if (!page.CanPlace)
            {
                // The island has a place too: the rock far out on which it sleeps.
                int[] seats = page.Frame.Isle ? MatchSetup.IsleSeats(1) : [0, 1];
                for (int side = 0; side < 2; side++) Dot(this, On(plan.Starts[seats[side]].Land), side == 0 ? "home" : "attack", side == 0 ? ShadeOf(page.OwnColour) : Look.TeamColour[1], 1);
                return;
            }
            int? own = page.OwnStart;
            int[] door = [.. page.AtTheDoor().Select(d => d.Start)];
            for (int one = 0; one < plan.Starts.Length; one++)
                for (int other = one + 1; other < plan.Starts.Length; other++)
                {
                    if (!MatchChoice.AreNear(plan, one, other)) continue;
                    bool danger = one == own && door.Contains(other) || other == own && door.Contains(one);
                    if (!danger && !_near) continue;
                    Vector2 from = On(plan.Starts[one].Land), to = On(plan.Starts[other].Land), way = (to - from).Normalized() * Reach;
                    DrawLine(from + way, to - way, new Color(Menu.Dark, 0.75f), danger ? 7 : 4.5f, true);
                    DrawDashedLine(from + way, to - way, danger ? Look.Danger : Colors.White, danger ? 3.5f : 1.8f, danger ? 12 : 7, true, true);
                }
            // Who is who tell the colours. The names come with the mouse.
            for (int n = 0; n < plan.Starts.Length && _near; n++)
            {
                if (page.HolderOf(n) is not { Name: var name }) continue;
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
