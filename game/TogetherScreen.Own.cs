using Godot;
using TidebreakWars.NewCoast;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// A coast that the host has drawn, at the table of a match together. Its title is the whole drawing, so every computer makes the land for itself, as it does for a new coast.
public sealed partial class TogetherScreen
{
    private OwnScreen? _draws;

    /// <summary>The page for drawing lies over the table, and the session goes on below it: the friends keep their chairs, and nothing begins without the host.</summary>
    private protected override void DrawOwn(string? title)
    {
        if (_draws != null || !IsHost) return;
        LeaveCoasts();
        _window?.QueueFree();
        // The coast that is chosen stays chosen when he has drawn on it, also when he only goes back.
        bool chosen = title != null && title == MatchChoice.Map;
        var page = new OwnScreen(OwnScreen.EntryOf(title));
        page.Done += done =>
        {
            string? map = done ?? (chosen ? page.First : null);
            Close();
            if (map != null) TakeOwn(map);
        };
        foreach (Control part in GetChildren().OfType<Control>()) part.Visible = false;
        (_leave, _window) = (null, _draws = page);
        AddChild(page);
    }

    // One that he has drawn too small stays on the shelf: nobody is sent away by it.
    private protected override void TakeOwn(string title) { if (OwnHasRoom(title)) { MatchChoice.SetMap(title); ShowMap(); } }
    private protected override void OwnGone() => ShowMap();

    private protected override bool OwnHasRoom(string title)
    {
        int places = Coast.PlacesOf(title), persons = _session!.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) + (_session.Table.Waves != null ? 1 : 0);
        return (places == 2 ? 4 : places) >= persons;
    }

    /// <summary>Back from drawing. The window can have another size by now.</summary>
    private void EndDrawing()
    {
        if (_draws == null) return;
        _draws = null;
        foreach (Control part in GetChildren().OfType<Control>()) part.Visible = true;
        if (_tight != Menu.Tight) Callable.From(Rebuild).CallDeferred();
    }
}
