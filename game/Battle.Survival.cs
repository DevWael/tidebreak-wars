using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The waves as the screen shows them: a copy, because the rules work beside the drawing.</summary>
/// <param name="Left">Units of the waves that are there or on their way.</param>
/// <param name="Ticks">Until the break ends, or the wave at the latest.</param>
/// <param name="Reward">For calling the next wave now: brine-fire, or percent of repairs with unlimited money.</param>
/// <param name="Shared">What several persons plan together, or null for one alone.</param>
public sealed record WaveView(int Wave, bool Fights, int Survived, bool Won, int Left, int Ticks, int Reward, WaveGroup[] Groups, SharedView? Shared)
{
    public bool Great => Match.IsGreat(Wave);

    public static WaveView? Of(Match match) => match.Survival is not { } waves ? null
        : new(waves.Wave, waves.Fights, waves.Survived, waves.Won, waves.Left + waves.Waiting, Math.Max(0, waves.Until - match.World.Tick), match.RewardForCalling, [.. waves.Groups], SharedView.Of(match));

    private static readonly string[] _sides = [N("north"), N("north-east"), N("east"), N("south-east"), N("south"), N("south-west"), N("west"), N("north-west")];
    public static string SideOf(WaveGroup group) => T(_sides[group.Side]);
    public static string WordOf(WaveKind kind) => kind switch { WaveKind.Land => T("Attack", "wave"), WaveKind.Sea => T("Landing"), _ => T("Air raid") };
    public static string IconOf(WaveKind kind) => kind switch { WaveKind.Land => "tank", WaveKind.Sea => "ship", _ => "plane" };
    public static Color ColourOf(WaveKind kind) => kind switch { WaveKind.Land => new("f0d28a"), WaveKind.Sea => new("7fc8ff"), _ => new("e8eef2") };
}

// Survival: what the player hears of the waves, and what he can order. The rules are in Match.Survival.cs.
public partial class Battle
{
    /// <summary>The waves that count are beaten. Main asks whether he goes on.</summary>
    public event Action? GoalReached;
    private bool _goalTold;

    /// <summary>The player does not want to wait for the next wave.</summary>
    public void CallWave()
    {
        if (Now.Wave?.Shared != null) { SayReady(); return; }
        if (Now.Wave is not { Fights: false } || Watching) return;
        if (_orders.Any(o => o.Kind == OrderKind.CallWave)) return;
        _orders.Add(new Command(Player, OrderKind.CallWave, -1, -1, []));
        _sounds.Play("order");
    }

    /// <summary>He has won and stops here.</summary>
    public void EndSurvival()
    {
        _orders.Add(new Command(Player, OrderKind.EndSurvival, 1, -1, []));
        if (Frozen) Freeze(); // a loaded match stands still at first, and an order waits for the next moment
    }

    /// <summary>A card and one sound for each wave: what comes stands in the panel all the time.</summary>
    private void ReactToWave(Event happened)
    {
        int wave = happened.Unit;
        if (happened.Kind == EventKind.WaveOver)
        {
            Alerts.Add(AlertKind.WaveBeaten, HomePlace).Text = happened.Other == 1 ? Base is { Unlimited: false } ? T($"Wave {wave} beaten: +{Match.RewardForWave(wave)} money") : T($"Wave {wave} beaten") : T($"Wave {wave} over. Some enemies left");
            _sounds.Play("taken");
            if (happened.Other == 1) Rejoice(wave);
            return;
        }
        if (Now.Wave is not { Groups: [var first, ..] } now) return;
        string[] sides = [.. now.Groups.Select(WaveView.SideOf).Distinct()];
        string from = sides.Length > 1 ? T($"{sides[0]} and {sides[1]}") : sides[0];
        Alerts.Add(AlertKind.WaveComes, GroundOf(first.From)).Text = sides.Length > 2
            ? now.Great ? T($"Great wave {wave} comes from all sides") : T($"Wave {wave} comes from all sides")
            : now.Great ? T($"Great wave {wave} comes from the {from}") : T($"Wave {wave} comes from the {from}");
        _sounds.Play("alert");
        _sounds.Excite(0.2f);
    }

    private void NoteTheGoal()
    {
        if (_goalTold || _demo || Replay != null || Now.Wave is not { Won: true } || Joy is { Left: > 0 }) return; // first the moment, then the question
        _goalTold = true;
        GoalReached?.Invoke();
    }
}
