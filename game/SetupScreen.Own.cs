using Godot;

namespace TidebreakWars.Game;

// The coasts that the player has drawn, on the set-up: ChoiceScreen.Own.cs. He draws on a page of its own and comes back.
public sealed partial class SetupScreen
{
    /// <summary>He wants to draw: a coast of his by its title, or nothing for a new one.</summary>
    public event Action<string?>? Draw_;

    private protected override void DrawOwn(string? title) => Draw_?.Invoke(title);
    private protected override void TakeOwn(string title) { MatchChoice.SetMap(title); ShowMap(); }
    private protected override void OwnGone() => ShowMap();

    internal static void Cover(CanvasItem on, Texture2D picture, Rect2 room, Color tint)
    {
        Vector2 size = picture.GetSize(), part = room.Size / Math.Max(room.Size.X / size.X, room.Size.Y / size.Y);
        Look.Unmirrored(on, picture, room, tint, new Rect2((size - part) / 2, part));
    }
}
