namespace TidebreakWars.Game;

// The controller in the photo mode: it needs no pointer there. One stick flies, the other looks, the triggers go down and up.
public sealed partial class PadHand
{
    private void Photograph(PhotoMode photo)
    {
        _wasIn = false; // afterwards everything begins with free hands
        while (_news.TryDequeue(out var news))
        {
            if (!news.Down) continue;
            if (Enum.GetValues<PadKey>().Cast<PadKey?>().FirstOrDefault(k => Pad.Get(k!.Value) == news.Button) is { } key) photo.Press(key);
            if (Lead?.Photo != photo) return;
        }
        photo.Hold(Pointing, Viewing, Math.Clamp(_axis[4], 0, 1), Math.Clamp(_axis[5], 0, 1));
    }
}
