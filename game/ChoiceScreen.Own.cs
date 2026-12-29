using Godot;
using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

// The coasts that the player has drawn, among the maps of the set-up and of the table. docs/own-coast.md.
public abstract partial class ChoiceScreen
{
    private OwnTile? _ownCoast;
    private Container? _ownKeys;

    /// <summary>He wants to draw: a coast of his by its title, or nothing for a new one.</summary>
    private protected abstract void DrawOwn(string? title);
    /// <summary>One of them is the map of the next match.</summary>
    private protected abstract void TakeOwn(string title);
    /// <summary>One of them is gone, perhaps the one that was chosen.</summary>
    private protected abstract void OwnGone();
    /// <summary>Whether everybody has a place on it.</summary>
    private protected virtual bool OwnHasRoom(string title) => true;

    private protected void AddOwn(Container shores, Control map, float high)
    {
        _ownCoast = new OwnTile(PaintOwn) { Name = "OwnCoast", CustomMinimumSize = new Vector2(0, high), SizeFlagsHorizontal = SizeFlags.ExpandFill }; // no text
        _ownCoast.Pressed += () =>
        {
            Main.Click();
            if (MatchChoice.OwnMap is not { } title) DrawOwn(null);
            else if (MatchChoice.OnOwn || !OwnHasRoom(title)) OpenOwn();
            else TakeOwn(title);
        };
        shores.AddChild(_ownCoast);
        // On the picture, where the hand is anyway.
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        map.AddChild(row);
        _ownKeys = row;
        Menu.Key(row, T("Coasts"), OpenOwn, 0, Kit.Low, size: Kit.Small, icon: "folder").Name = "OwnAll"; // no text
        Menu.Key(row, T("Draw"), () => DrawOwn(MatchChoice.Map), 0, Kit.Low, size: Kit.Small, icon: "pen").Name = "OwnDraw"; // no text
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 8);
        row.GrowHorizontal = GrowDirection.Begin;
    }

    private protected void MarkOwn()
    {
        if (_ownCoast == null || !IsInstanceValid(_ownCoast)) return;
        _ownCoast.Mark(MatchChoice.OnOwn);
        _ownKeys!.Visible = MatchChoice.OnOwn;
    }

    private static void PaintOwn(CanvasItem on, Rect2 box, bool lit)
    {
        Texture2D? picture = MatchChoice.OwnMap is { } title && OwnShelf.WithTitle(title) is { } entry ? OwnShelf.Picture(entry.Id) : null;
        SetupScreen.ShoreKey.PaintCoast(on, box, picture, "plus", T("Own coast"), lit);
        if (lit) SetupScreen.Tile.Tick(on, box.Size.X);
    }

    // ---- All of them ----

    internal void OpenOwn()
    {
        NoteOpener();
        _window?.QueueFree(); // that of all coasts
        _leave = null;
        (_window, VBoxContainer body) = Menu.Window(this, T("Your own coasts"), _tight ? 1180 : 1280, Close);
        (ScrollContainer scroll, VBoxContainer list) = RecordScreen.Scroll(body, 8);
        scroll.CustomMinimumSize = new Vector2(0, _tight ? 520 : 620);
        var grid = new GridContainer { Columns = 5, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string gap in (ReadOnlySpan<string>)["h_separation", "v_separation"]) grid.AddThemeConstantOverride(gap, 10);
        list.AddChild(grid);
        Add("OwnNew", (on, box, _) => // no text
        {
            CoastSign.Chart(on, box.Grow(-1), null);
            Look.Icon(on, "plus", box.GetCenter(), 60, Colors.White);
        }, () => DrawOwn(null));
        foreach (OwnShelf.Entry entry in OwnShelf.All)
        {
            OwnTile key = Add($"Own-{entry.Id}", (on, box, lit) => // no text
            {
                string name = MapName.OfDrawing(entry.Drawing);
                SetupScreen.ShoreKey.PaintPicture(on, box, OwnShelf.Picture(entry.Id), "", [name], Menu.Letters(name, Kit.Small, box.Size.X - 84, Look.Strong, true), lit);
                Look.Plain(on, new Vector2(box.Size.X - 14, box.Size.Y - 10), $"{entry.Drawing.Count}", Kit.Small, Kit.Quiet, HorizontalAlignment.Right, Look.Strong);
            }, () => { Close(); TakeOwn(entry.Title); });
            key.Mark(entry.Title == MatchChoice.Map);
            key.Disabled = !OwnHasRoom(entry.Title);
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
            OwnGone();
            OpenOwn();
        }, 220, 56, size: 22, icon: "cross").Name = "DeleteOwn"; // no text
        Reach(_window);
    }
}
