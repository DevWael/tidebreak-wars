namespace TidebreakWars.Rules;

// What a computer's army does for its powers: BoonMind asks.
public sealed partial class Builder
{
    /// <summary>Soldiers that have jumped behind the enemy go for a building there, and then go on like every other attacker.</summary>
    internal void SendJumpers(int[] units, int building)
    {
        foreach (int i in units) (_generation[i], _role[i], _way[i], _sentAt[i], _busyAt[i], _wing[i]) = (_world.Generation[i], Post.Attacker, -1, _world.Tick, 0, 0);
        if (building >= 0) _match.Give(new Command(_player, OrderKind.Attack, -1, _world.IdOf(building), [.. units.Select(_world.IdOf)]));
    }
}
