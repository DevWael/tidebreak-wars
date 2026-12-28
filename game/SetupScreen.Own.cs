using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

// The coasts that the player has drawn, among the maps of the set-up. docs/own-coast.md.
public sealed partial class SetupScreen
{
    /// <summary>He wants to draw: a coast of his by its title, or nothing for a new one.</summary>
    public event Action<string?>? Draw_;

    private OwnTile _ownCoast = null!;
    private Container _ownKeys = null!;

    private void AddOwn(Container shores, float high)
    {
        _ownCoast = new OwnTile(PaintOwn) { Name = "OwnCoast", CustomMinimumSize = new Vector2(0, high), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        _ownCoast.Pressed += () =>
        {
            Main.Click();
            if (MatchChoice.OnOwn) { OpenOwn(); return; }
            if (MatchChoice.OwnMap is not { } title) { Draw_?.Invoke(null); return; }
            MatchChoice.SetMap(title);
            ShowMap();
        };
        shores.AddChild(_ownCoast);
        // On the picture, where the hand is anyway.
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _map.AddChild(row);
        _ownKeys = row;
        Menu.Key(row, T("All", "coasts"), OpenOwn, 0, 44, size: 19, icon: "folder").Name = "OwnAll"; // no text
        Menu.Key(row, T("Draw"), () => Draw_?.Invoke(MatchChoice.Map), 0, 44, size: 19, icon: "pen").Name = "OwnDraw"; // no text
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 8);
        row.GrowHorizontal = GrowDirection.Begin;
    }

    private void MarkOwn()
    {
        _ownCoast.Mark(MatchChoice.OnOwn);
        _ownKeys.Visible = MatchChoice.OnOwn;
    }

    internal static void PaintOwn(CanvasItem on, Rect2 box, bool lit)
    {
        var room = new Rect2(6, 6, box.Size.X - 12, box.Size.Y - 37);
        if (MatchChoice.OwnMap is { } title && OwnShelf.WithTitle(title) is { } entry && OwnShelf.Picture(entry.Id) is { } picture) Cover(on, picture, room);
        else
        {
            CoastSign.Chart(on, room, null);
            Look.Icon(on, "plus", room.GetCenter(), Math.Min(room.Size.Y * 0.6f, 34), Colors.White);
        }
        string name = T("Own coast");
        Look.Plain(on, new Vector2(box.Size.X / 2, box.Size.Y - 10), name, Menu.Letters(name, 17, box.Size.X - 8, Look.Strong), lit ? Colors.White : new Color("e2edf3"), HorizontalAlignment.Center, Look.Strong);
    }

    private static void Cover(CanvasItem on, Texture2D picture, Rect2 room)
    {
        Vector2 size = picture.GetSize(), part = room.Size / Math.Max(room.Size.X / size.X, room.Size.Y / size.Y);
        Look.Unmirrored(on, picture, room, Colors.White, new Rect2((size - part) / 2, part));
    }

    // ---- All of them ----

    internal void OpenOwn()
    {
        NoteOpener();
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, T("Your own coasts"), _tight ? 1180 : 1280, () => Close());
        (ScrollContainer scroll, VBoxContainer list) = RecordScreen.Scroll(body, 8);
        scroll.CustomMinimumSize = new Vector2(0, _tight ? 520 : 620);
        var grid = new GridContainer { Columns = 5, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) grid.AddThemeConstantOverride(gap, 10);
        list.AddChild(grid);
        Tile("OwnNew", (on, box, _) => // no text
        {
            CoastSign.Chart(on, box.Grow(-6), null);
            Look.Icon(on, "plus", box.GetCenter(), 60, Colors.White);
        }, () => Draw_?.Invoke(null));
        foreach (OwnShelf.Entry entry in OwnShelf.All)
        {
            OwnTile key = Tile($"Own-{entry.Id}", (on, box, lit) => // no text
            {
                var room = new Rect2(6, 6, box.Size.X - 12, box.Size.Y - 42);
                if (OwnShelf.Picture(entry.Id) is { } picture) Cover(on, picture, room); else CoastSign.Chart(on, room, null);
                string name = MapName.OfDrawing(entry.Drawing);
                Look.Plain(on, new Vector2(12, box.Size.Y - 12), name, Menu.Letters(name, 20, box.Size.X - 56, Look.Strong), lit ? Colors.White : Menu.Ink, font: Look.Strong);
                Look.Plain(on, new Vector2(box.Size.X - 14, box.Size.Y - 12), $"{entry.Drawing.Count}", 20, Menu.Gold, HorizontalAlignment.Right, Look.Strong);
            }, () => { MatchChoice.SetMap(entry.Title); Close(); ShowMap(); });
            key.Mark(entry.Title == MatchChoice.Map);
            var corner = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            key.AddChild(corner);
            Menu.Key(corner, "", () => AskToDelete(entry), 36, 36, size: 18, icon: "cross").Name = $"Delete-{entry.Id}"; // no text
            corner.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 10);
            corner.GrowHorizontal = GrowDirection.Begin;
        }
        Reach(_window);

        OwnTile Tile(string id, Action<CanvasItem, Rect2, bool> paint, Action press)
        {
            var key = new OwnTile(paint) { Name = id, CustomMinimumSize = new Vector2(200, 178), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            key.Pressed += () => { Main.Click(); press(); };
            grid.AddChild(key);
            return key;
        }
    }

    private void AskToDelete(OwnShelf.Entry entry)
    {
        Close();
        NoteOpener();
        _leave = () => { Close(); OpenOwn(); };
        Action back = _leave;
        (_window, VBoxContainer body) = Menu.Question(this, T($"Delete {MapName.OfDrawing(entry.Drawing)}?"), 720, back);
        HBoxContainer row = Menu.Row(body, 14);
        Menu.Key(row, T("Keep"), back, 220, 56, size: 22, icon: "back");
        Menu.Gap(row);
        Menu.Key(row, T("Delete"), () =>
        {
            OwnShelf.Delete(entry.Id);
            MatchChoice.LeaveOwn(entry.Title);
            Close();
            ShowMap();
            OpenOwn();
        }, 220, 56, size: 22, icon: "cross").Name = "DeleteOwn"; // no text
        Reach(_window);
    }
}
