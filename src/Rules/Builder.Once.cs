namespace TidebreakWars.Rules;

// What a computer asks many times while it thinks once, and what stays the same meanwhile. It is worked out at the first question.
// Nothing here changes what it decides. It is saved like everything else: a computer can come in the middle of a match, and then nothing of it may be left out.
public sealed partial class Builder
{
    private int _base, _baseAt = -1;                                    // see Base, and the tick for which it holds
    private readonly long[] _compared;                                  // see Compare: by the type, below 0 as long as nobody asked
    private readonly sbyte[] _lacks;                                    // see Lacks: 1 yes, -1 no, 0 not asked yet
    private readonly Dictionary<(int Type, int Cell), long> _circled = []; // see WorthAround: only looked up

    /// <summary>Another round begins: units have moved, and buildings have come and gone.</summary>
    private void ForgetWorkedOut()
    {
        _baseAt = -1;
        Array.Fill(_compared, -1);
        Array.Clear(_lacks);
        _circled.Clear();
    }

    /// <summary>Whether a building is missing that a type needs.</summary>
    private bool Lacks(int type)
    {
        if (_lacks[type] == 0) _lacks[type] = (sbyte)(_match.Missing(_player, type) >= 0 ? 1 : -1);
        return _lacks[type] > 0;
    }

    /// <summary>What stands around a place that an aircraft of this type can hurt while it circles there, in brine-fire.</summary>
    private long WorthAround(UnitType type, int cell)
    {
        if (_circled.TryGetValue((type.Index, cell), out long around)) return around;
        foreach ((int other, int where) in Enemies())
            if (Far(cell, where) < 34_000L * 34_000) around += _world.TypeOf(other).Cost * Math.Min(120, _world.Types.Blow(type.Index, _world.Type[other]) / 20) / 100;
        return _circled[(type.Index, cell)] = around;
    }
}
