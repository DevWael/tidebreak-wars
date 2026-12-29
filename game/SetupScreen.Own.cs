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
        Menu.Key(row, T("Coasts"), OpenOwn, 0, 44, size: 19, icon: "folder").Name = "OwnAll"; // no text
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
        Texture2D? picture = MatchChoice.OwnMap is { } title && OwnShelf.WithTitle(title) is { } entry ? OwnShelf.Picture(entry.Id) : null;
        ShoreKey.PaintCoast(on, box, picture, "plus", T("Own coast"), lit);
        if (lit) Tile.Tick(on, box.Size.X);
    }

    private static void Cover(CanvasItem on, Texture2D picture, Rect2 room, Color tint)
    {
        Vector2 size = picture.GetSize(), part = room.Size / Math.Max(room.Size.X / size.X, room.Size.Y / size.Y);
        Look.Unmirrored(on, picture, room, tint, new Rect2((size - part) / 2, part));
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
        Add("OwnNew", (on, box, _) => // no text
        {
            CoastSign.Chart(on, box.Grow(-1), null);
            Look.Icon(on, "plus", box.GetCenter(), 60, Colors.White);
        }, () => Draw_?.Invoke(null));
        foreach (OwnShelf.Entry entry in OwnShelf.All)
        {
            OwnTile key = Add($"Own-{entry.Id}", (on, box, lit) => // no text
            {
                string name = MapName.OfDrawing(entry.Drawing);
                ShoreKey.PaintPicture(on, box, OwnShelf.Picture(entry.Id), "pen", [name], Menu.Letters(name, Kit.Small, box.Size.X - 84, Look.Strong, true), lit);
                Look.Plain(on, new Vector2(box.Size.X - 14, box.Size.Y - 10), $"{entry.Drawing.Count}", Kit.Small, Kit.Quiet, HorizontalAlignment.Right, Look.Strong);
            }, () => { MatchChoice.SetMap(entry.Title); Close(); ShowMap(); });
            key.Mark(entry.Title == MatchChoice.Map);
            var corner = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            key.AddChild(corner);
            Menu.Key(corner, "", () => AskToDelete(entry), 36, 36, size: 18, icon: "cross").Name = $"Delete-{entry.Id}"; // no text
            corner.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 10);
            corner.GrowHorizontal = GrowDirection.Begin;
        }
        Reach(_window);

        OwnTile Add(string id, Action<CanvasItem, Rect2, bool> paint, Action press)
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
