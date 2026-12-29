using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The story of one match while it is being worked out, on the thread that plays its tape for the film. The table and the page of the story ask it. See docs/story.md.</summary>
/// <param name="onlyOwn">See <see cref="Showing.OnlyOwn"/>.</param>
public sealed class StoryWork(ReplayHead head, Tape tape, bool onlyOwn)
{
    public ReplayHead Head => head;
    public Tape Tape => tape;
    public bool OnlyOwn => onlyOwn;
    public Story Story { get; } = new();
    private readonly Chart _chart = new(onlyOwn ? tape.Setup.Players[head.Me].Side : -1);
    private volatile Saga? _saga;
    private bool _asked;

    /// <summary>All of it, when the tape has been played to its end. Until then null.</summary>
    public Saga? Saga => _saga;

    internal void Note(Match match) { Story.Note(match); _chart.Note(match); (_winner, _map) = (match.Winner, match.World.Map); }
    private int _winner = -1;
    private Map? _map;
    private volatile bool _failed;
    /// <summary>There will be none.</summary>
    public bool Failed => _failed;

    /// <summary>Only for the main thread, as often as one likes: once the tape is played, the last piece of work begins beside the drawing.</summary>
    internal void Finish(bool played)
    {
        if (_asked || !played || _chart.Ticks == 0) return;
        _asked = true;
        Beside.Run(() =>
        {
            try { _saga = TidebreakWars.Film.Saga.Of(_chart, Story, [.. tape.Setup.Players.Select(p => p.Side)], _winner, tape.Setup.Players[head.Me].Side, _map!); }
            catch (Exception problem) { _failed = true; Godot.GD.PushWarning($"There is no story: {problem}"); }
        });
    }
}
