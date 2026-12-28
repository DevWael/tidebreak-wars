namespace TidebreakWars.Film;

/// <summary>
/// A piece of battle music that a film can be cut to. Its tempo never changes, so every cut can fall on the beginning of a bar. The film
/// begins it somewhere in the middle, so that its real end comes together with the last blow. Measured with tools/sounds/beats.py.
/// </summary>
/// <param name="Unit">The length of a bar, or of half a bar when it is slow, in seconds. Shots are whole numbers of these.</param>
/// <param name="End">The unit on which its last great chord stands.</param>
/// <param name="Entrances">Units where a new part of it begins, the longest way to the end first.</param>
public sealed record Piece(string File, double Unit, int End, int[] Entrances)
{
    public static readonly IReadOnlyList<Piece> All =
    [
        new("music_fight2", 2.7098 / 2, 92, [36, 56, 72]),
        new("music_fight0", 1.875, 107, [68, 76, 84, 92]),
        new("music_fight1", 240.0 / 172, 147, [97, 113, 129]),
    ];
}

/// <summary>Which music a film has, and how long each of its scenes is.</summary>
/// <param name="Entrance">The unit of the piece at which the music sets in.</param>
/// <param name="Title">How many units the name of the battle stands.</param>
/// <param name="Units">Of each scene after the opening. The last one ends with the last chord.</param>
public sealed record Score(Piece Piece, int Entrance, int Title, int[] Units)
{
    private const double Usual = 10.5, Least = 4.4; // seconds of a scene

    /// <summary>Seconds of music before the last chord.</summary>
    public double Length => (Piece.End - Entrance) * Piece.Unit;

    public static Score For(Script script)
    {
        // The orchestra is for the great battles, guitars are for the quick ones.
        bool great = script.Name is BattleName.Fire or BattleName.Siege or BattleName.Night or BattleName.Alliance or BattleName.Tide or BattleName.LastStand or BattleName.Fleet or BattleName.Giant;
        Piece piece = great ? Piece.All[0] : Piece.All[(int)((uint)(script.Ticks + script.Scenes.Sum(s => s.X / 1000L)) % (uint)Piece.All.Count)];
        int scenes = script.Scenes.Length - 1, title = (int)Math.Ceiling(2.6 / piece.Unit);
        double wanted = scenes * Usual + title * piece.Unit;
        int entrance = piece.Entrances.MinBy(e => Math.Abs((piece.End - e) * piece.Unit - wanted));
        return new Score(piece, entrance, title, Share(script, piece.End - entrance - title, Math.Max(2, (int)Math.Ceiling(Least / piece.Unit))));
    }

    /// <summary>Deals the units out: the great moment gets the most, and the others by their size.</summary>
    private static int[] Share(Script script, int units, int least)
    {
        int count = script.Scenes.Length - 1;
        var weights = new int[count];
        long most = script.Scenes.Max(s => s.Worth) + 1;
        for (int n = 0; n < count; n++)
        {
            Scene scene = script.Scenes[n + 1];
            // A small one gets a short look, or the film stays with one burning car for ten seconds.
            int size = 45 + (int)(55 * Editor.Root(scene.Worth * 10_000 / most) / 100);
            weights[n] = scene.Kind switch { SceneKind.Strike or SceneKind.GiantFalls => 135, SceneKind.End => 110, _ => 100 } * (scene.Kind is SceneKind.End or SceneKind.Strike or SceneKind.GiantFalls ? 100 : size) + (n + 1 == script.Climax ? 4500 : 0);
        }
        var share = new int[count];
        Array.Fill(share, Math.Min(least, units / count));
        for (int left = units - share.Sum(); left > 0; left--)
        {
            // To the one that is furthest behind what it should have.
            int next = 0;
            for (int n = 1; n < count; n++) if ((long)share[n] * weights[next] < (long)share[next] * weights[n]) next = n;
            share[next]++;
        }
        return share;
    }

    /// <summary>Cuts a scene into shots of about four seconds. The last one is never the shortest: it shows the blow and what is left.</summary>
    public int[] Shots(int units)
    {
        int count = Math.Clamp((int)Math.Round(units * Piece.Unit / 4.1), 1, Math.Max(1, units / 2));
        var shots = new int[count];
        for (int n = 0; n < units; n++) shots[count - 1 - n % count]++;
        return shots;
    }
}
