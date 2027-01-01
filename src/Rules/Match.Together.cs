namespace TidebreakWars.Rules;

// Persons who play over a network: a computer plays for whoever is away, and he takes his army back when he returns. Both
// happen in the same tick on every computer of the match. A replay needs to know nothing of it: it has the orders.
// docs/together.md
public sealed partial class Match
{
    /// <summary>For tests of the network: whoever gets the order instead of this match says yes. In the game nobody sets it.</summary>
    internal static Func<Match, Command, bool>? Diverted;

    /// <summary>Whether a computer thinks for this player now.</summary>
    public bool IsLed(int player) => _builders.Any(b => b.Who == player) || _bots.Any(b => b.Who == player) || _pilots.Any(p => p.Who == player);

    /// <summary>A computer leads the army of a person from now on. It gets nothing for its level: the army stays the one of the person.</summary>
    public void StandIn(byte player, BotLevel level)
    {
        if (player >= Players.Length || IsNobodys(player) || IsLed(player) || Players[player].Out || Winner >= 0) return;
        ulong seed = Setup.Seed + (ulong)World.Tick;
        if (Mission != null)
        {
            _pilots.Add(new MissionPilot(this, player: player));
            if (IsBaseless(player)) return;
        }
        if (HasBases)
        {
            _builders.Add(new Builder(this, player, level, seed));
            _minds.Add(new PowerMind(this, player, level, seed));
            if (HasBoons) _boonMinds.Add(new BoonMind(this, player, level, seed));
        }
        else
        {
            Roads ??= new Roads(World.Map);
            _bots.Add(new Bot(this, player, level, seed));
        }
    }

    // The waves, and whoever a mission plays: no person can ever have them.
    private bool IsNobodys(int player) => Setup.Players[player].Computer != null && (Mission != null || IsRaider((byte)player));

    /// <summary>The person is back and leads his army himself. Or somebody who has only watched takes the army of a computer over: docs/evening.md.</summary>
    public void StandAside(byte player)
    {
        if (player >= Players.Length || IsNobodys(player) || Players[player].GaveUp) return;
        _builders.RemoveAll(b => b.Who == player);
        _minds.RemoveAll(m => m.Who == player);
        _boonMinds.RemoveAll(m => m.Who == player);
        _bots.RemoveAll(b => b.Who == player);
        _pilots.RemoveAll(p => p.Who == player);
    }
}

/// <summary>For tests of the network: thinks like a computer in the place of a person, but its orders go wherever Match.Diverted sends them.</summary>
internal sealed class Robot(Match match, byte player, BotLevel level)
{
    private readonly Builder? _builder = match.IsRaider(player) ? null : new(match, player, level, match.Setup.Seed);
    private readonly PowerMind _mind = new(match, player, level, match.Setup.Seed);
    private readonly BoonMind? _boons = match.HasBoons ? new BoonMind(match, player, level, match.Setup.Seed) : null;

    private readonly MissionPilot? _pilot = match.Mission != null ? new MissionPilot(match, player: player) : null;

    public void Think() { _pilot?.Think(); if (_builder == null) return; _builder.Think(); _mind.Think(); _boons?.Think(); }
}
