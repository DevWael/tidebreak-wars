using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// For sounds that follow something in every picture: the engine is only told what is new. Each time it is told, it makes a new list of volumes
/// for the thread that mixes the sound, and throws the old one away two pictures later, also when that thread still reads it because the
/// computer is very busy. Then the program ends. The fewer lists, the rarer that is. See docs/sound.md.
/// </summary>
public static class Volumes
{
    public static void Follow(this AudioStreamPlayer player, float decibels)
    {
        if (Math.Abs(player.VolumeDb - decibels) > 0.001f) player.VolumeDb = decibels;
    }
}
