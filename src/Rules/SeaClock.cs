namespace TidebreakWars.Rules;

/// <summary>How fast the sea comes and goes in a match. The player decides before the match, for everybody.</summary>
/// <remarks>Normal: a whole tide in 8 minutes. Slow: 16. VerySlow: 32. LowWater and HighWater: the sea stands still in the whole match, at the Ebb or at the Flood.</remarks>
public enum SeaSpeed : byte { Normal, Slow, VerySlow, LowWater, HighWater }

/// <summary>
/// The tide of one match. The map carries it, so matches with different tides can run side by side. Tide has the numbers of
/// the normal tide; here a tick of the match becomes a tick of that tide, and times to wait become real ticks again.
/// </summary>
public sealed class SeaClock(SeaSpeed speed)
{
    public static readonly SeaClock Normal = new(SeaSpeed.Normal);
    /// <summary>A time that never comes, from TicksUntil, TicksToNextPhase and the waiting times of the map. Do not add to it.</summary>
    public const int Never = int.MaxValue;

    public readonly SeaSpeed Speed = speed;
    /// <summary>The sea does not move in this match.</summary>
    public readonly bool Still = speed >= SeaSpeed.LowWater;
    /// <summary>How many ticks of the match make one of the normal tide.</summary>
    public readonly int Slower = speed switch { SeaSpeed.Slow => 2, SeaSpeed.VerySlow => 4, _ => 1 };
    /// <summary>The whole tide in ticks. For a sea that stands still that of the normal one, for things that go by it.</summary>
    public int Cycle => Tide.Cycle * Slower;

    // Somebody can hold the sea (Match.Boons.cs): then it stands still for a while and goes on from there. All that this clock says
    // about later ticks takes the hold into account, so ways, forecasts and computers know of it by themselves.
    // Before: the ticks of all holds before this one. The screen reads while the rules work, so a new row takes the place of the old one.
    private (int From, int For, int Before)[] _holds = [];

    /// <summary>Whether somebody has held the sea in this match.</summary>
    internal bool WasHeld => _holds.Length > 0;

    /// <summary>How far the tide already is in the first tick of the match, in ticks.</summary>
    public int From { get; private set; }

    /// <summary>Before the first tick: the match begins at this second of the normal tide.</summary>
    internal void Begin(int second) => From = second * Tide.TicksPerSecond * Slower;

    /// <summary>Only in the armoury, where somebody turns the sea himself: it is so many ticks further, or less far, than it was.</summary>
    public void Shift(int ticks) => From = ((From + ticks) % Cycle + Cycle) % Cycle;

    /// <summary>The sea stands still from a tick on. A second hold while one lasts does nothing.</summary>
    internal void Hold(int tick, int length)
    {
        if (!Still && HoldLeft(tick) == 0) _holds = [.. _holds, (tick, length, _holds.Length == 0 ? 0 : _holds[^1].Before + _holds[^1].For)];
    }

    /// <summary>The sea goes on from here, before the hold is over.</summary>
    internal void Release(int tick)
    {
        if (HoldLeft(tick) > 0) _holds = [.. _holds[..^1], _holds[^1] with { For = tick - _holds[^1].From }];
    }

    /// <summary>High or low water is shorter by so many ticks, from here on. The water stands as high as before, so nobody sees a jump. A second of it is always left.</summary>
    internal void Skip(int tick, int length)
    {
        if (Still || Phase(tick) is TidePhase.Rising or TidePhase.Falling) return;
        Release(tick);
        length = Math.Min(length, TicksToNextPhase(tick) - Tide.TicksPerSecond);
        if (length > 0) _holds = [.. _holds, (tick, -length, _holds.Length == 0 ? 0 : _holds[^1].Before + _holds[^1].For)]; // a hold the other way round
    }

    /// <summary>Ticks until the sea goes on, or 0 when nobody holds it.</summary>
    public int HoldLeft(int tick) => _holds is [.., var last] && tick >= last.From ? Math.Max(0, last.From + last.For - tick) : 0;

    /// <summary>All ticks for which the sea has been held up to a tick.</summary>
    public int HeldUntil(int tick)
    {
        (int From, int For, int Before)[] holds = _holds;
        // Nearly every question is about the last one.
        for (int n = holds.Length - 1; n >= 0; n--) if (tick >= holds[n].From) return holds[n].Before + Math.Min(tick - holds[n].From, holds[n].For);
        return 0;
    }

    /// <summary>A tick of the match as a tick of a sea that nobody ever held.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private int Moved(int tick) => From + (_holds.Length == 0 ? tick : tick - HeldUntil(tick));

    /// <summary>The first tick of the match in which the sea is as far as it would be at a tick without any hold.</summary>
    public int TickOf(int moved)
    {
        moved -= From;
        foreach ((int from, int length, _) in _holds) { if (moved <= from) break; moved += length; }
        return moved;
    }

    /// <summary>How many whole tides are over at a tick.</summary>
    public int TidesBefore(int tick) => Moved(tick) / Cycle;

    /// <summary>The moment of the normal tide that a tick shows, from 0 to Tide.Cycle.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public int At(int tick) => Still ? Speed == SeaSpeed.HighWater ? Tide.FloodAt : 0 : Slower == 1 ? Moved(tick) % Tide.Cycle : Moved(tick) / Slower % Tide.Cycle;

    public TidePhase Phase(int tick) => Tide.Phase(At(tick));

    /// <summary>Height of the water in mm at a tick.</summary>
    public int Level(int tick) => Tide.Level(At(tick));

    /// <summary>Ticks since the sea left ground of a height, or int.MaxValue when it never came. While the sea is held mud stays as wet as it is.</summary>
    public int SinceLeft(int ground, int tick) =>
        Still || Tide.SinceLeft(ground, Moved(tick) / Slower) is not (< int.MaxValue and var since) ? int.MaxValue : since * Slower + Moved(tick) % Slower;

    /// <summary>Ticks until a moment of the normal tide comes round again, 0 when it is now. Never when the sea stands still.</summary>
    public int Until(int moment, int tick)
    {
        if (Still) return Never;
        int now = Moved(tick), wait = (moment * Slower - now % Cycle + Cycle) % Cycle;
        return wait == 0 || _holds.Length == 0 ? wait : TickOf(now + wait) - tick;
    }

    /// <summary>Ticks until a phase begins; 0 while it lasts, and Never when it does not come.</summary>
    public int TicksUntil(TidePhase phase, int tick) => Phase(tick) == phase ? 0 : Until(phase switch { TidePhase.Ebb => 0, TidePhase.Rising => Tide.RisingAt, TidePhase.Flood => Tide.FloodAt, _ => Tide.FallingAt }, tick);

    /// <summary>Ticks until the phase that lasts is over, or Never.</summary>
    public int TicksToNextPhase(int tick) => Still ? Never : TicksUntil((TidePhase)(((int)Phase(tick) + 1) % 4), tick);
}
