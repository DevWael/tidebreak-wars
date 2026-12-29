using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Who is with whom, on the set-up and at the table: the bands of a side stand below its name. docs/design-system.md
public abstract partial class ChoiceScreen
{
    /// <summary>Some bands with one name above them.</summary>
    private protected readonly record struct Group(string Name, bool Own, int[] Teams);

    /// <summary>The own side first. Enemies who fight alone stand together, a team of several has a heading of its own.</summary>
    /// <param name="used">The team of everybody who plays.</param>
    private protected static List<Group> GroupsOf(int[] used, int own)
    {
        int[] others = [.. used.Distinct().Where(t => t != own).Order()], alone = others.Length == 1 ? others : [.. others.Where(t => used.Count(u => u == t) == 1)];
        List<Group> all = [new(T("Your team"), true, [own]), .. others.Except(alone).Select(t => new Group(T($"Team {t + 1}"), false, [t]))];
        if (alone.Length > 0) all.Add(new(T("Enemies"), false, alone));
        return all;
    }
}
