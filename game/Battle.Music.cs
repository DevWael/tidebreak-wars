using TidebreakWars.Film.Music;

namespace TidebreakWars.Game;

// What the music knows of the match: only what this side can know. It reads and changes nothing. docs/battle-music.md
public partial class Battle
{
    private Sense? _sense;
    private (int Side, bool Open) _senses;
    /// <summary>What was found out last, once in a second of the match, and how many times so far.</summary>
    internal (Reading Now, int Count) Heard { get; private set; }

    private void ListenForMusic()
    {
        if (Filmed) return; // a film has its own
        (int, bool) wanted = Replay is not { } show ? (Side, Watching) : show.Eyes < 0 ? (Side, true) : (show.Eyes, false);
        if (_sense == null || wanted != _senses) (_senses, _sense) = (wanted, new Sense(wanted.Item1, wanted.Item2));
        if (_sense.Note(Match) is { } now) Heard = (now, Heard.Count + 1);
    }
}
