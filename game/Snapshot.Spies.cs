using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the player knows of a spy. Guise: an enemy who looks like one of his own soldiers, and nobody tells him.</summary>
public enum SpyLook : byte { None, Guise, Masked, Bare, Under }

/// <summary>A theft that still works.</summary>
/// <param name="Building">The slot of the robbed building when it is in sight, or -1.</param>
/// <param name="Ours">The own side has stolen it. Otherwise it was stolen from him.</param>
/// <param name="Part">What is left of its time, from 1 to 0.</param>
public readonly record struct TheftView(Loot What, int Building, bool Ours, int Left, float Part, int Amount);

/// <summary>What a watched enemy builds.</summary>
public readonly record struct SecretView(int Maker, int Type, float Part);

public sealed partial class Snapshot
{
    public readonly SpyLook[] Spies = new SpyLook[Capacity];
    /// <summary>His mask slips just now.</summary>
    public readonly bool[] Slips = new bool[Capacity];
    /// <summary>A building whose player has no power since a theft: every window is dark, also by day.</summary>
    public readonly bool[] Robbed = new bool[Capacity];
    /// <summary>How near an own spy is to being found out by somebody who looks at him, from 0 to 1.</summary>
    public readonly float[] LookedAt = new float[Capacity];
    /// <summary>He leaves wet footsteps.</summary>
    public readonly bool[] Wet = new bool[Capacity];
    /// <summary>Ticks until a building can be robbed again.</summary>
    public readonly int[] Locks = new int[Capacity];
    /// <summary>How far a spy at a door is, from 0 to 1.</summary>
    public readonly float[] Robbery = new float[Capacity];
    public readonly List<TheftView> Thefts = [];
    public readonly List<SecretView> Secrets = [];
    /// <summary>The own small map stands still.</summary>
    public bool MapFrozen { get; private set; }

    /// <summary>Whether somebody whom the player does not know as an enemy stands there in the open. In a replay everybody sees who it is.</summary>
    private bool LooksLikeAFriend(World world, TeamView view, int i) =>
        world.TypeOf(i).Robs && world.Alive[i] && world.Team[i] != _own && world.IsMasked(i) && !world.IsAboard(i) && !world.IsSunk(i) && view.Vision.Sees(world.X[i], world.Y[i]);

    /// <summary>The player sees a simple soldier of his own. When the mask slips he sees another figure for a moment.</summary>
    private void PutOnMask(Match match, int i)
    {
        (Team[i], Player[i]) = ((byte)_own, (byte)Battle.Player);
        if (!Slips[i] && match.Own(Battle.Player, Role.Rifles) is >= 0 and var simple) Type[i] = simple;
        (Figures[i], Health[i], Rank[i], Young[i]) = (1, 1, 0, true); // like a small jet on its mother: a click finds nobody
        (Order[i], Told[i], Goal[i], Target[i], Plan[i], WaitsForTide[i], Exposed[i], Learned[i]) = (OrderKind.None, OrderKind.None, -1, -1, [], false, false, 0);
    }

    private void ReadSpies(Match match, bool all)
    {
        World world = match.World;
        Thefts.Clear();
        Secrets.Clear();
        MapFrozen = false;
        if (match.Thefts.Count == 0) return;
        foreach (Theft theft in match.Thefts)
        {
            bool ours = world.SideOf(theft.Thief) == _own;
            if (!ours && world.SideOf(theft.Victim) != _own && !all) continue;
            int slot = world.SlotOf(theft.Building), left = theft.Until - Tick;
            if (left <= 0 || !ours && !all && Tick - theft.Since < Battle.NoticedAfter) continue;
            MapFrozen |= !_replay && theft.What == Loot.Map && theft.Victim == Battle.Player;
            Thefts.Add(new TheftView(theft.What, slot >= 0 && (Alive[slot] || Remembered[slot]) ? slot : -1, ours, left, left / (float)Math.Max(1, theft.Until - theft.Since), theft.Amount));
            if (theft.What != Loot.Eyes || !ours) continue;
            var told = new HashSet<int>();
            foreach (Job job in match.Players[theft.Victim].Queue)
                if (world.SlotOf(job.Maker) is >= 0 and var maker && Alive[maker] && told.Add(maker)) Secrets.Add(new SecretView(maker, job.Type, match.Progress(job) / 1000f));
        }
    }
}
