using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who is with whom, on the set-up and at the table: the rows of a side stand below its name, and below all of them the faces of the enemies. docs/design-system.md
public abstract partial class ChoiceScreen
{
    /// <summary>Some rows with one name above them.</summary>
    private protected readonly record struct Group(string Name, bool Own, int[] Teams);

    /// <summary>The own side first. Enemies who fight alone stand together, a team of several has a heading of its own.</summary>
    /// <param name="used">The team of everybody who plays.</param>
    private protected static List<Group> GroupsOf(int[] used, int own)
    {
        int[] others = [.. used.Distinct().Where(t => t != own).Order()], alone = others.Length == 1 ? others : [.. others.Where(t => used.Count(u => u == t) == 1)];
        List<Group> all = [new(T("Your team"), true, [own]), .. others.Except(alone).Select(t => new Group(T($"Team {t + 1}"), false, [t]))];
        if (alone.Length > 0) all.Add(new(T("Enemies"), false, alone));
        return all;
    }

    private protected static void SideHead(Container rows, string name, bool own) => Menu.Tag(rows, name, own ? Kit.Ally : Kit.Enemy);

    /// <summary>The key that takes somebody to another side. Its list: the sides that are there, and one more if the map has room for it.</summary>
    private protected void SideField(HBoxContainer row, string name, string line, bool on, string whose, int team, int own, int[] used, int teams, Func<int, string> who, Action<int> take)
    {
        int[] there = [own, .. used.Distinct().Where(t => t != own).Order()];
        int[] more = there.Length < teams && !(there.Length > 1 && team != own && used.Count(t => t == team) == 1) ? [Enumerable.Range(0, teams).First(t => !there.Contains(t))] : [];
        string Called(int t) => t == own ? T("Your team") : there.Length + more.Length == 2 || there.Length == 2 && there.Contains(t) ? T("Enemies") : T($"Team {t + 1}");
        var key = new SideKey { Name = name, CustomMinimumSize = new Vector2(Team, Kit.Low), Disabled = !on };
        key.Pressed += () =>
        {
            Main.Click();
            OpenList(key, whose, 1, [.. there.Concat(more).Select(t => ($"{line}{t + 1}", Called(t), who(t), true, t == team, (Action<CanvasItem, Rect2>?)((on, room) => on.DrawRect(new Rect2(room.GetCenter() - new Vector2(3, 12), new Vector2(6, 24)), t == own ? Kit.Ally : Kit.Enemy)), (Action)(() => take(t))))]);
        };
        row.AddChild(key);
    }

    private sealed partial class SideKey : SetupScreen.Tile
    {
        protected override void Paint() { if (!Disabled) Look.Icon(this, "sides", Size / 2, Rests ? 20 : 24, IsHovered() ? Colors.White : Rests ? new Color(Kit.Quiet, 0.55f) : Kit.Chosen); }
    }

    // ---- The room of the panel ----

    /// <summary>The rows and the picture share the room below the heading: with few rows the picture is large, with many the rows fill the panel to its foot.</summary>
    private protected static void Share(VBoxContainer rows, Control? picture)
    {
        const float all = 5.6f; // so many rows fill the panel
        Control[] plates = [.. rows.GetChildren().OfType<RowPlate>()];
        foreach (Control plate in plates) plate.SizeFlagsVertical = SizeFlags.ExpandFill;
        rows.SizeFlagsVertical = SizeFlags.ExpandFill;
        if (picture == null || plates.Length > 4) { picture?.QueueFree(); return; }
        (rows.SizeFlagsStretchRatio, picture.SizeFlagsVertical, picture.SizeFlagsStretchRatio) = (plates.Length, SizeFlags.ExpandFill, all - plates.Length);
        rows.GetParent().AddChild(picture);
    }

    /// <summary>The low rows of a full table.</summary>
    private protected float RowHigh(int rows) => !_tight ? Kit.High : rows > 6 ? Kit.Low : Kit.High;

    /// <summary>The commanders of all enemies beside each other, as large as there is room.</summary>
    /// <param name="all">Without a country: chance decides who it is.</param>
    /// <param name="named">A single one has his flag and the name of his country on it: no row says it.</param>
    private protected sealed partial class Rivals((Nation? Nation, Color? Colour)[] all, bool named = false) : Control
    {
        private static readonly Nation[] Some = [.. Nation.All.Where((_, n) => n % 2 == 0)];

        public override void _Ready() => (MouseFilter, TextureFilter, ClipContents) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps, true);
        public override void _Process(double delta) => QueueRedraw(); // they breathe

        public override void _Draw()
        {
            const int gap = 8;
            float wide = (Size.X - gap * (all.Length - 1)) / all.Length;
            if (Size.Y < 60) return;
            Look.Turn(this);
            for (int n = 0; n < all.Length; n++)
            {
                (Nation? nation, Color? colour) = all[n];
                var box = new Rect2(n * (wide + gap), 0, wide, Size.Y);
                if (nation == null) Unknown(box); else CommanderFace.Draw(this, nation, box);
                if (nation != null && named && all.Length == 1) Named(nation, box);
                if (colour is { } shade) DrawRect(new Rect2(box.Position.X, box.End.Y - 6, wide, 6), shade);
            }
            Look.Straight(this);
        }

        // Any of them can come: all are there, and none is to be made out.
        private void Unknown(Rect2 box)
        {
            int count = Math.Clamp((int)(box.Size.X / 110), 1, Some.Length);
            float wide = box.Size.X / count;
            for (int n = 0; n < count; n++) CommanderFace.Draw(this, Some[n], new Rect2(box.Position + new Vector2(n * wide, 0), new Vector2(wide, box.Size.Y)));
            DrawRect(box, new Color(Kit.Ground, 0.72f));
            DrawRect(box.Grow(-0.75f), Kit.Corner, false, 1.5f);
            Look.Icon(this, "chance", box.GetCenter(), Math.Min(96, box.Size.Y * 0.5f), Kit.Rest);
        }

        // The flag and the name of the country, as on the picture of the own one.
        private void Named(Nation nation, Rect2 box)
        {
            Color deep = new(Kit.Ground, 0.92f), clear = new(Kit.Ground, 0);
            float from = box.End.Y - 120;
            DrawPolygon([new(box.Position.X, from), new(box.End.X, from), box.End, new(box.Position.X, box.End.Y)], [clear, clear, deep, deep]);
            SetupScreen.DrawFlag(this, nation.Flag, new Rect2(box.Position.X + 14, box.End.Y - 64, 70, 44));
            string name = Shown(nation.Name).Caps();
            Look.Plain(this, new Vector2(box.Position.X + 96, box.End.Y - 30), name, Menu.Letters(name, Kit.Page, box.Size.X - 110, Look.Title, true), Kit.Rest, font: Look.Title);
        }
    }

    /// <summary>The island that walks, in place of the faces. However flat the room is, its tower and its legs are seen.</summary>
    private protected sealed partial class IslePicture : Control
    {
        private readonly Texture2D _picture = GD.Load<Texture2D>("res://assets/menu/isle.webp");
        public override void _Ready() => (MouseFilter, TextureFilter) = (MouseFilterEnum.Ignore, TextureFilterEnum.LinearWithMipmaps);

        public override void _Draw()
        {
            Vector2 size = _picture.GetSize(), part = Size / Math.Max(Size.X / size.X, Size.Y / size.Y);
            Look.Unmirrored(this, _picture, new Rect2(Vector2.Zero, Size), Colors.White, new Rect2((size - part) * new Vector2(0.5f, 0.2f), part));
            DrawRect(new Rect2(Vector2.Zero, Size).Grow(-0.75f), Kit.Corner, false, 1.5f);
        }
    }

    // ---- The kinds of match, in the head ----

    private protected readonly record struct Kind(string Id, string Name, bool Now, Action Take);

    /// <summary>All kinds in one row with one size of letters. When a language has no room for that, one field with a list.</summary>
    /// <param name="title">The name of the page, which stands in the same line.</param>
    private protected void FillKinds(HBoxContainer row, string title, Kind[] all, bool on = true)
    {
        foreach (Node old in row.GetChildren()) { row.RemoveChild(old); old.QueueFree(); }
        float room = GetViewportRect().Size.X - 2 * 60 - 58 - 4 * 18 - Look.Wide(Shown(title).Caps(), Kit.Letters(_tight ? 38 : 44), Look.Title);
        bool Fits(int letters) => all.Sum(k => Look.Wide(k.Name, letters, Look.Strong) + 32) + 8 * (all.Length - 1) <= room;
        if (!Fits(Kit.Small))
        {
            float wide = Math.Min(room, all.Max(k => Look.Wide(k.Name, Kit.Text, Look.Strong)) + 56);
            WordField(row, Kinds, wide, on, all.First(k => k.Now).Name, under => OpenList(under, T("Match"), 1, [.. all.Select(k => (k.Id, k.Name, "", true, k.Now, (Action<CanvasItem, Rect2>?)null, (Action)(() => { CloseList(); if (!k.Now) k.Take(); })))])).SetMeta(Lists, all.Select(k => k.Name).ToArray());
            return;
        }
        int size = Fits(Kit.Text) ? Kit.Text : Kit.Small;
        var group = new ButtonGroup();
        foreach (Kind kind in all)
        {
            Button key = Menu.Key(row, kind.Name, kind.Take, 0, Kit.Low, size: size, option: true);
            (key.Name, key.ButtonGroup, key.SizeFlagsVertical, key.Disabled) = (kind.Id, group, SizeFlags.ShrinkCenter, !on);
            key.SetPressedNoSignal(kind.Now);
            if (!kind.Now || on) continue;
            key.AddThemeStyleboxOverride("disabled", key.GetThemeStylebox("pressed")); // no text
            key.AddThemeColorOverride("font_disabled_color", Kit.Rest); // no text
        }
    }

    private protected const string Kinds = "Kinds"; // no text
}
