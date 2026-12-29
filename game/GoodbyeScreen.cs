using Godot;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>The end of an evening with friends: who has won it, the cups of all, and the greatest moment on its coast. docs/evening.md</summary>
public sealed partial class GoodbyeScreen(Evening evening, ulong me, bool canWatch) : Control
{
    public event Action? Closed;
    /// <summary>The greatest moment has become known only now.</summary>
    internal bool IsBehind(Evening now) => now.Id == evening.Id && now.Greatest?.Seed != evening.Greatest?.Seed;
    /// <summary>The greatest moment once more, from the replay of its match.</summary>
    public event Action<Played>? Watched;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ulong[] winners = evening.Winners;
        Control root = Menu.Ground(winners.Length > 0 ? "victory" : "ebb", false, 0.34f); // no text
        AddChild(root);
        var edges = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        edges.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach ((string side, int wide) in (ReadOnlySpan<(string, int)>)[("left", 60), ("right", 60), ("top", 26), ("bottom", 26)]) edges.AddThemeConstantOverride("margin_" + side, wide);
        root.AddChild(edges);
        VBoxContainer all = Menu.Column(edges, 16);

        HBoxContainer two = Menu.Row(all, 18);
        two.SizeFlagsVertical = SizeFlags.ExpandFill;
        two.AddChild(new Podium(evening, me) { Name = "Podium", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill }); // no text
        if (evening.Greatest is { } great)
        {
            VBoxContainer side = Menu.Panel(two, 10, Menu.Tight ? 440 : 520, sides: 18, above: 16);
            Menu.Heading(side, T("Moment of the evening"), 26, Menu.Gold);
            side.AddChild(new Place(great, evening) { Name = "Place", SizeFlagsVertical = SizeFlags.ExpandFill }); // no text
            if (canWatch) Menu.Key(side, T("Watch"), () => Watched?.Invoke(great), 0, 58, Menu.Kind.Plain, 26, "play").Name = "WatchMoment"; // no text
        }
        HBoxContainer foot = Menu.Row(all, 14);
        foot.AddChild(new EveningStrip(evening, me) { CustomMinimumSize = new Vector2(0, Menu.Tight ? 84 : 100), SizeFlagsHorizontal = SizeFlags.ExpandFill });
        Button leave = Menu.Key(foot, T("Goodbye"), () => Closed?.Invoke(), 330, 64, Menu.Kind.Main, 36);
        (leave.Name, leave.SizeFlagsVertical) = ("Goodbye", SizeFlags.ShrinkEnd); // no text
    }

    /// <summary>Everybody beside each other, the best in the middle and the highest, each over his cups.</summary>
    private sealed partial class Podium(Evening evening, ulong me) : Control
    {
        private readonly double _since = Time.GetTicksMsec() / 1000.0;
        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);
        public override void _Process(double delta) => QueueRedraw(); // they breathe

        public override void _Draw()
        {
            Companion[] ranked = [.. evening.Friends.OrderByDescending(f => evening.CupsOf(f.Key)).Take(8)];
            if (ranked.Length == 0) return;
            int most = evening.CupsOf(ranked[0].Key);
            // The best stands in the middle, the others beside him in turn.
            List<Companion> row = [];
            for (int n = 0; n < ranked.Length; n++) if (n % 2 == 1) row.Add(ranked[n]); else row.Insert(0, ranked[n]);
            Look.Turn(this);
            const float gap = 14, foot = 86;
            float wide = Math.Min((Size.X - gap * (row.Count - 1)) / row.Count, Math.Min(330, (Size.Y - foot - 96) * 0.8f)), x = (Size.X - row.Count * wide - gap * (row.Count - 1)) / 2;
            double clock = Time.GetTicksMsec() / 1000.0 - _since;
            foreach (Companion one in row)
            {
                int cups = evening.CupsOf(one.Key), rank = ranked.Count(r => evening.CupsOf(r.Key) > cups);
                bool best = cups == most && most > 0;
                float share = best ? 1 : rank == 1 ? 0.82f : 0.70f, come = Mathf.SmoothStep(0, 1, Mathf.Clamp((float)(clock - (best ? 0.7 : 0.15 + 0.1 * rank)) / 0.5f, 0, 1));
                float face = wide * share, high = face / 0.8f;
                var box = new Rect2(x + (wide - face) / 2, Size.Y - foot - high - (1 - come) * 40, face, high);
                Color colour = one.Colour >= 0 ? Sides.Shade(one.Colour) : Menu.Quiet;
                if (best) for (int ring = 4; ring > 0; ring--) DrawRect(box.Grow(ring * 5), new Color(Menu.Gold, 0.07f), true);
                if (Nation.Find(one.Country) is { } nation) CommanderFace.Draw(this, nation, box, look: new FaceLook(best ? FaceMood.Content : FaceMood.Calm, best ? 1 : 0));
                else DrawRect(box, new Color("0f2733"));
                DrawRect(box, best ? Menu.Gold : new Color(Look.Brass, 0.8f), false, best ? 4 : 2);
                DrawRect(new Rect2(box.Position.X, box.End.Y, box.Size.X, 8), colour);
                var plate = new Rect2(box.Position.X, box.End.Y + 8, box.Size.X, foot - 14);
                DrawRect(plate, new Color(Menu.Dark, 0.82f));
                if (one.Key == me) DrawRect(plate.Grow(-1), new Color(Menu.Sea, 0.8f), false, 2);
                Look.Plain(this, plate.Position + new Vector2(plate.Size.X / 2, 30), one.Name, Menu.Letters(one.Name, 30, plate.Size.X - 12, Look.Title), best ? Menu.Gold : Menu.Ink, HorizontalAlignment.Center, Look.Title);
                Row(cups, plate);
                if (best) Cups.Draw(this, new Vector2(box.GetCenter().X, box.Position.Y - 42 - 6 * Mathf.Sin((float)clock * 1.6f)), 74, Menu.Gold);
                x += wide + gap;
            }
            Look.Straight(this);

            void Row(int cups, Rect2 plate)
            {
                float step = 26, y = plate.Position.Y + 53;
                if (cups * step > plate.Size.X - 20 || cups == 0)
                {
                    Cups.Draw(this, new Vector2(plate.GetCenter().X - 18, y), 26, cups > 0 ? Menu.Gold : new Color("5c6b74"));
                    Look.Plain(this, new Vector2(plate.GetCenter().X + 6, y + 10), $"{cups}", 28, cups > 0 ? Menu.Gold : Menu.Quiet, font: Look.Title);
                    return;
                }
                for (int n = 0; n < cups; n++) Cups.Draw(this, new Vector2(plate.GetCenter().X + (n - (cups - 1) / 2f) * step, y), 26, Menu.Gold);
            }
        }
    }

    /// <summary>The coast of the greatest moment, with its sign where it was.</summary>
    private sealed partial class Place(Played game, Evening evening) : Control
    {
        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw();

        private static string SignOf(int kind) => (TurnKind)kind switch { TurnKind.Strike => "nuclear", TurnKind.GiantFalls => "skull", TurnKind.MainLost => "base", TurnKind.Out => "flag", _ => "attack" }; // no text

        public override void _Draw()
        {
            Peak peak = game.Peak!;
            var box = new Rect2(0, 0, Size.X, Size.Y - 62);
            Look.Turn(this);
            Vector2 at = box.GetCenter();
            if (Cups.Coast(game.Map) is { } picture)
            {
                // A part of the coast around the place, as sharp as the picture allows.
                Vector2 size = picture.GetSize(), middle = new Vector2(peak.X, peak.Y) / Map.CellSize; // the picture has a point for each cell
                float part = Math.Min(size.X, size.Y) * 0.5f;
                Vector2 seen = box.Size.X > box.Size.Y ? new Vector2(part, part * box.Size.Y / box.Size.X) : new Vector2(part * box.Size.X / box.Size.Y, part);
                Vector2 corner = (middle - seen / 2).Clamp(Vector2.Zero, size - seen);
                Look.Unmirrored(this, picture, box, Colors.White, new Rect2(corner, seen));
                at = box.Position + (middle - corner) / seen * box.Size;
            }
            else CoastSign.Chart(this, box, null);
            float time = Time.GetTicksMsec() / 1000f;
            for (int wave = 0; wave < 3; wave++)
            {
                float far = (time * 0.5f + wave / 3f) % 1;
                DrawArc(at, 28 + 74 * far, 0, Mathf.Tau, 64, new Color(Menu.Gold, 1 - far), 4, true);
            }
            DrawCircle(at, 31, Menu.Dark, true, -1, true);
            DrawArc(at, 30, 0, Mathf.Tau, 48, Menu.Gold, 3, true);
            Look.Icon(this, SignOf(peak.Kind), at, 36, Menu.Gold);
            DrawRect(box, new Color(Look.Brass, 0.8f), false, 2);
            // Whose moment it was, and when.
            float y = box.End.Y + 36, x = 4;
            if (evening.Find(peak.By) is { } by)
            {
                var flag = new Rect2(x, y - 16, 48, 32);
                if (Nation.Find(by.Country) is { } nation) Look.Unmirrored(this, nation.Flag, flag, Colors.White);
                DrawRect(flag, by.Colour >= 0 ? Sides.Shade(by.Colour) : Menu.Quiet, false, 3);
                x += 62;
                Look.Plain(this, new Vector2(x, y + 9), by.Name, Menu.Letters(by.Name, 28, Size.X * 0.5f, Look.Title), Menu.Ink, font: Look.Title);
            }
            string when = Menu.Facts(MapName.Full(game.Map), Look.Minutes(peak.Tick));
            Look.Plain(this, new Vector2(Size.X - 4, y + 8), when, Menu.Letters(when, 21, Size.X * 0.45f, Look.Strong), Menu.Quiet, HorizontalAlignment.Right, Look.Strong);
            Look.Straight(this);
        }
    }
}
