using Godot;

namespace TidebreakWars.Game;

/// <summary>For what is told to a shader in every picture. Out of a text the engine makes a name of its own each time, which has to be cleaned up again; here it makes it once.</summary>
public static class Telling
{
    private static readonly Dictionary<string, StringName> _names = [];

    public static StringName Name(string text) => _names.TryGetValue(text, out StringName? name) ? name : _names[text] = new StringName(text);

    public static void Tell(this ShaderMaterial paint, string what, Variant value) => paint.SetShaderParameter(Name(what), value);
}
