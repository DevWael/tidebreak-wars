using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Crews and workers: docs/crews.md. Part of --only=alive.
public partial class SelfTest
{
    private async Task CheckPosts()
    {
        var root = new Node3D();
        AddChild(root);
        CrewKind[] kinds = Enum.GetValues<CrewKind>();
        var posts = new Posts(root, new Aabb(-500, -50, -500, 1000, 100, 1000), kinds);
        await Frames(1);
        string[] missing = [.. kinds.Where(k => !posts.Knows(k)).Select(k => $"{k}")];
        Check("every kind of crew has its shapes", missing.Length == 0, string.Join(" ", missing));
        string[] moves = ["stand", "watch", "rubs", "scrub", "serve", "load", "duck", "walk", "run", "carry", "bears", "weld", "hammers", "points", "stretch", "rim", "rim_glasses", "sits"]; // as in tools/soldiers/posts.py
        SoldierMoves all = SoldierMoves.Of("crew");
        Check("the file of their movements has all that the game asks for", moves.All(all.Knows), string.Join(" ", moves.Where(m => !all.Knows(m))));
        // A foot that stands on the deck is on it, and not above or below: the lowest sole in the middle of each movement.
        string[] hover = [.. moves.Where(m => m is not ("run" or "rim" or "rim_glasses")).Where(m => { float row = all[m].At(0.3f), low = Math.Min((all.Bone(12, row) * new Vector3(0.12f, 0, 0)).Y, (all.Bone(15, row) * new Vector3(-0.12f, 0, 0)).Y); return low is < -0.04f or > 0.05f; })];
        Check("they stand on what is below them", hover.Length == 0, string.Join(" ", hover));
        int Drawn(float far)
        {
            posts.Begin(new Vector3(0, 0, far), 1300, 10);
            for (int n = 0; n < 30; n++) posts.Put(kinds[n % kinds.Length], n, Transform3D.Identity, kinds[n % kinds.Length] is CrewKind.Guard or CrewKind.Conscript ? "idle" : "stand", 0.2f, Colors.White); // no text
            posts.End();
            return posts.Count;
        }
        for (int n = 0; n < Warm.Pictures; n++) Drawn(900); // the first pictures draw one of each, so that the graphics card knows them
        Check("from near all of a crew are drawn, and from far away nobody", Drawn(20) == 30 && Drawn(900) == 0, $"{Drawn(20)}, {Drawn(900)}");
        root.QueueFree();
    }
}
