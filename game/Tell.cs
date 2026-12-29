using Godot;

namespace TidebreakWars.Game;

/// <summary>For what is told to a shader in every picture. Out of a text the engine makes a name of its own each time, which has to be cleaned up again; here it makes it once.</summary>
public static class Telling
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, StringName> _names = []; // some are asked for while a match loads, beside the pictures

    public static StringName Name(string text) => _names.TryGetValue(text, out StringName? name) ? name : _names.GetOrAdd(text, new StringName(text));

    /// <summary>How the engine draws. It stays the same as long as the program runs, and the engine makes a new text for each question.</summary>
    public static readonly string Renderer = RenderingServer.GetCurrentRenderingMethod();

    private static readonly HashSet<string> _words = [.. OS.GetCmdlineUserArgs()];
    /// <summary>Whether the program was started with a word, for what is asked in each picture.</summary>
    public static bool Began(string word) => _words.Contains(word);

    public static void Tell(this ShaderMaterial paint, string what, Variant value) => paint.SetShaderParameter(Name(what), value);
}
