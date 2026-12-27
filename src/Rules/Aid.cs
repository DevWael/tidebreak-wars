namespace TidebreakWars.Rules;

/// <summary>What a region of the coast gives to whoever holds it: he starts his next matches with it. One region gives one thing. See docs/conquest.md.</summary>
public enum Aid : byte { Ship, Money, Walls, Sight, Aircraft, Tanks }
