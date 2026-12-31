using Godot;

namespace TidebreakWars.Game;

/// <summary>The ready-made sets. Standard: as the owner wants it, with T for the same type and W for the soldiers. Manual: as the printed manual of Red Alert 3 has it.</summary>
public enum KeySet { Standard, Manual }

// The sets of keys. A set is the standard one with a few other first keys. What the player changes himself stands above it.
public static partial class Keys
{
    private const string SetName = "Set"; // no text. No action has this name

    /// <summary>Red Alert 3 is the name of another game. It stands here only to say which keys these are.</summary>
    public static readonly (string Name, KeySet Set)[] Sets = [(N("Standard"), KeySet.Standard), (N("Red Alert 3 manual"), KeySet.Manual)];

    private static readonly Dictionary<Act, Combo> _manual = new() { [Act.SameType] = Key.W, [Act.Infantry] = Key.T };

    /// <summary>The set that is in use, below the changes of the player.</summary>
    public static KeySet Chosen { get; private set; }

    /// <summary>The key of an action in the set that is in use.</summary>
    public static Combo Usual(Act act, int which) => which == 1 ? _info[act].Second : Chosen == KeySet.Manual && _manual.TryGetValue(act, out Combo key) ? key : _info[act].First;

    /// <summary>All keys of a set. The changes of the player go, so he is asked before.</summary>
    public static void Use(KeySet set)
    {
        Chosen = set;
        Reset();
    }

    /// <summary>The keys of one page as they were. A key that comes free goes back to the action that it was taken from, also on another page.</summary>
    public static void Reset(Act first, Act last)
    {
        Act[] page = [.. _info.Keys.Where(a => a >= first && a <= last)];
        HashSet<Combo> free = [.. page.SelectMany(a => _set[a])];
        foreach (Act act in page)
            for (int n = 0; n < 2; n++)
            {
                Combo usual = Usual(act, n);
                if (usual.Code != Key.None) foreach (Combo[] keys in _set.Values) for (int m = 0; m < 2; m++) if (keys[m] == usual) keys[m] = default;
                _set[act][n] = usual;
            }
        foreach (Act act in _info.Keys)
            for (int n = 0; n < 2; n++)
                if (_set[act][n].Code == Key.None && Usual(act, n) is { Code: not Key.None } own && free.Contains(own) && !_set.Values.Any(keys => keys.Contains(own))) _set[act][n] = own;
        Settings.Save();
    }
}
