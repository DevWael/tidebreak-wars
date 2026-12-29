using Godot;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

// Little signs between the persons on one side: look here, help, attack here, thanks. They go from screen to screen and never into the
// match. The wheel of the four and the drawing are in SignMarks.cs. docs/evening.md
public partial class Battle
{
    /// <summary>So many seconds a sign lies there.</summary>
    internal const double SignStays = 8;
    private const double ThanksFor = 25;    // after so many seconds nobody thanks for a sign any more

    /// <summary>A sign on the ground, and since when. X below 0: it has no place.</summary>
    internal sealed record ShownSign(FriendSign Sign, Vector3 Place, double Since);

    /// <summary>What can be seen now: one of each person at most.</summary>
    internal IReadOnlyList<ShownSign> FriendSigns => _signs;
    private readonly List<ShownSign> _signs = [];
    private ShownSign? _answers;            // the last sign of a friend: my thanks go there

    /// <summary>Another person plays on my side.</summary>
    public bool CanSign => Together is { HasFriend: true } && !Watching && !_led && Now.Winner < 0;

    /// <summary>The key was pressed. The wheel follows it from here on.</summary>
    internal event Action? SignsWanted;
    private void WantSigns() { if (CanSign) SignsWanted?.Invoke(); }

    /// <summary>Shows it to the friends. When it was too early after the last one nothing happens.</summary>
    /// <param name="place">Null when the mouse is on no ground.</param>
    internal void ShowSign(SignKind kind, Vector3? place)
    {
        if (!CanSign) return;
        if (kind == SignKind.Thanks) place = _answers is { } last && _time - last.Since < ThanksFor && last.Sign.X >= 0 ? last.Place : null;
        else if (place == null) return;
        if (Together!.Show(kind, place is { } at ? Math.Max(0, (int)(at.X * 1000)) : -1, place is { } there ? Math.Max(0, (int)(there.Z * 1000)) : -1) is not { } sign) return;
        Lay(sign);
        _sounds.Play("click"); // no text
    }

    /// <summary>In every picture: what the friends have shown.</summary>
    internal void HearSigns()
    {
        _signs.RemoveAll(s => _time - s.Since > SignStays);
        while (Together?.NextSign() is { } sign)
        {
            Lay(sign);
            if (sign.Kind != SignKind.Thanks) _answers = _signs[^1];
            _sounds.Play("select"); // no text
        }
    }

    private void Lay(FriendSign sign)
    {
        _signs.RemoveAll(s => s.Sign.Player == sign.Player);
        // A place beyond the coast comes from nobody honest.
        Vector3 place = sign.X < 0 ? Vector3.Zero : OnLand(Math.Min(sign.X / 1000f, Map.Wide * 2 - 1), Math.Min(sign.Y / 1000f, Map.High * 2 - 1));
        _signs.Add(new ShownSign(sign, place, _time));
    }

    /// <summary>How strong a sign is now: it comes quickly and goes slowly.</summary>
    internal float StrengthOf(ShownSign sign) => (float)Math.Clamp(Math.Min((_time - sign.Since) / 0.15, SignStays - (_time - sign.Since)), 0, 1);
    internal double AgeOf(ShownSign sign) => _time - sign.Since;
}
