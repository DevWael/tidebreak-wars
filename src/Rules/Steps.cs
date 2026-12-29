namespace TidebreakWars.Rules;

/// <summary>
/// Says which part of a tick begins, to whoever wants to know where the time goes: the rules know no clock, so somebody else has to look at one.
/// It changes nothing in a match. Each thread has its own listener, because other matches may run beside this one.
/// </summary>
public static class Steps
{
    [ThreadStatic] private static Action<string>? _listens;

    /// <summary>For this thread, until it is set to nothing again.</summary>
    public static void Listen(Action<string>? listener) => _listens = listener;

    internal static void To(string part) => _listens?.Invoke(part);
}
