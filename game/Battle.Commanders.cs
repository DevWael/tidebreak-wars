using TidebreakWars.Commanders;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The commanders of the enemy. Talk decides when one of them speaks; here it hears how the screen is doing, and what it says is shown and spoken.
public partial class Battle
{
    /// <summary>The words on the card. The times are those of <see cref="Seconds"/>.</summary>
    public sealed record Speech(int Player, Nation? Nation, Commander Commander, Line Line, double From, double Until, FaceMood Mood = FaceMood.Calm)
    {
        /// <summary>In a mission for two: the name of the person to whom this is said, or empty.</summary>
        public string To { get; init; } = "";
    }

    /// <summary>What has been said in this match, in plain fields: it belongs into a saved match, and comes back through the constructor of Talk.</summary>
    public TalkMemory Said => _talk.Memory;
    /// <summary>What a commander is saying now, or nothing.</summary>
    public Speech? Spoken { get; private set; }
    /// <summary>What one of them says when all is over, for the result.</summary>
    public Speech? LastWord { get; private set; }
    public CommanderVoice Commanders { get; } = new();
    public Voices Voices => _sounds.Voices;

    private readonly Talk _talk;
    private readonly Narrator _narrator;
    private double _heard, _narrated = -10;     // when Talk was asked last, and when the narrator was heard last
    private bool _lastWordWaits;
    private const double AfterNarrator = 0.7;   // seconds
    private const int LeastPauseBeforeEnd = 20; // seconds of the match

    /// <summary>After every tick.</summary>
    private void HearCommanders()
    {
        bool off = Settings.CommanderTalk == CommanderTalk.Off;
        var moment = new TalkMoment(_time - _heard, Speed, !off && Spoken == null && !_sounds.Voices.IsAnnouncing && _time - _narrated > AfterNarrator, !IsAlarmed);
        _heard = _time;
        if (Mission != null) { if (Now.Winner >= 0) EndWords(); return; } // there everybody says what stands in the mission
        if (Match.Survival != null || Now.Isle != null) return; // they talk of a base and of vents, and the waves have none. And there is news enough
        if (Now.Winner >= 0)
        {
            int before = Said.At.Count > 0 ? Now.Tick - Said.At[^1] : int.MaxValue;
            if (off || _talk.LastWord(Match) is not { } last) return;
            Spoken = null;
            Commanders.Stop();
            LastWord = SpeechOf(last);
            // Written it stands on the result anyway. Spoken so soon after another line it would be too much.
            _lastWordWaits = before >= LeastPauseBeforeEnd * Tide.TicksPerSecond;
            return;
        }
        if (_talk.Look(Match, Now.Events, moment) is { } said) Speak(said);
    }

    /// <summary>Shows a line and speaks it, when it has a voice.</summary>
    internal void Speak(Said said) => Spoken = SpeechOf(said, Settings.CommanderTalk == CommanderTalk.Voice ? Commanders.Say(said.Line.File) : 0);

    private Speech SpeechOf(Said said, double voice = 0) => new(said.Player, Nation.Find(said.Line.Country)!, Commander.Of(said.Line.Country)!, said.Line, _time, _time + Math.Max(voice + 1.5, 4.5 + Letters(said.Line) * 0.05), FaceArt.MoodOf(said.Line.On));

    /// <summary>Something bad has just begun, or the sea is about to take a unit. Then nobody chats.</summary>
    private bool IsAlarmed => Alerts.Newest.Any(a => a.Kind == AlertKind.TideRisk || !a.Good && a.Kind is not (AlertKind.Lost or AlertKind.NoMoney) && Alerts.Clock - a.Born < 5 * Math.Max(1, Speed));

    /// <summary>Every frame.</summary>
    private void FollowCommanders(float delta)
    {
        bool narrator = _sounds.Voices.IsAnnouncing || _sounds.SirenPlaying;
        if (narrator) _narrated = _time;
        if (Spoken != null && (_time > Spoken.Until || Settings.CommanderTalk == CommanderTalk.Off && Mission == null)) DropSpeech();
        if (Mission != null && !Paused) FollowWords();
        if (Settings.CommanderTalk != CommanderTalk.Voice && Commanders.Speaks != "") Commanders.Stop();
        // Something grave has to be told: he breaks off, and his words stay on the card.
        if (_sounds.Voices.Narrator.NeedsSilence) Commanders.Stop();
        Commanders.Follow(Paused, narrator, delta);
        _sounds.Voices.CommanderSpeaks = Commanders.Speaks != "";
        // After a nuclear blast it stays quiet.
        if (!_lastWordWaits || _time - _narrated < 1.2 || Strikes.Hush > 0.1f) return;
        _lastWordWaits = false;
        if (Settings.CommanderTalk == CommanderTalk.Voice) Commanders.Say(LastWord!.Line.File);
        _sounds.Voices.CommanderSpeaks = Commanders.Speaks != "";
    }

    /// <summary>The player has read it.</summary>
    public void DropSpeech()
    {
        Spoken = null;
        Commanders.Stop();
    }
}
