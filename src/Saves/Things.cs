namespace TidebreakWars.Saves;

/// <summary>
/// Saves an object of the screen with all its fields, in the same way as a match: whoever adds a field to the class has
/// nothing else to do. Two places that share an object still share it afterwards.
/// </summary>
public static class Things
{
    /// <summary>Makes ready whatever such a thing can hold, so that the first one is written as quickly as all others.</summary>
    public static void Prepare<T>() => Form<T>.The.Prepare([]);

    public static byte[] Write<T>(T thing) where T : class
    {
        var pen = new Pen(into: new byte[1 << 16]); // most are smaller
        Form<T>.The.Write(pen, ref thing);
        return pen.Written.ToArray();
    }

    /// <exception cref="BrokenSaveException">These bytes are something else.</exception>
    public static T Read<T>(ReadOnlyMemory<byte> bytes) where T : class
    {
        try
        {
            var from = new Reading(bytes);
            T thing = null!;
            Form<T>.The.Read(from, ref thing);
            return thing != null && from.Left == 0 ? thing : throw new BrokenSaveException($"There is no {typeof(T).Name}, or more than that");
        }
        catch (Exception problem) when (problem is not (BrokenSaveException or OutOfMemoryException)) { throw new BrokenSaveException($"{problem.GetType().Name}: {problem.Message}"); }
    }

    /// <summary>The way to the first field that is not the same, or null.</summary>
    public static string? Difference<T>(T one, T other) where T : class => Form<T>.The.Differs(new Twins(), ref one, ref other)?.TrimStart('.');
}
