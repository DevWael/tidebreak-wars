using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// More than two teams: who is still there, what happens when one falls, and watching the others when it was the own one.
public partial class Battle
{
    /// <summary>The team of the player. Friend and enemy are told apart by it; whose orders a unit takes is told by Player.</summary>
    public int Side => Match.World.SideOf(Player);
    public bool IsEnemy(int unit) => Now.Team[unit] != Side;

    /// <summary>The player has lost everything while others go on. Main shows him the choice.</summary>
    public event Action? FellOut;
    /// <summary>The whole team of the player is out: for him the match is decided.</summary>
    public event Action? SideFell;
    /// <summary>He watches the others now: he sees the whole map and gives no orders.</summary>
    public bool Watching { get; private set; }
    /// <summary>He is out and watches alone: he has no base, no money and nothing to build any more. Friends look through the eyes of somebody who has.</summary>
    public bool OnlyWatches => Watching && Together == null && Replay == null;
    private bool _fell, _sideFell;

    /// <summary>Where the nearest enemy who is still there has his base.</summary>
    public int EnemyHome
    {
        get
        {
            World world = Match.World;
            int own = Map.Home(world.StartOf(Player), Mover.Land), best = -1;
            for (int p = 0; p < Match.Players.Length; p++)
            {
                if (world.SideOf(p) == Side || Now.Out[world.SideOf(p)]) continue;
                int home = Map.Home(world.StartOf(p), Mover.Land);
                if (best < 0 || Far(home, own) < Far(best, own)) best = home;
            }
            return best < 0 ? own : best;

            long Far(int a, int b) { long x = Map.CentreX(a) - Map.CentreX(b), y = Map.CentreY(a) - Map.CentreY(b); return x * x + y * y; }
        }
    }

    /// <summary>How many play on each side, the own one first: "1v7".</summary>
    public string Teams => string.Join('v', Match.Setup.Players.GroupBy(p => p.Side).OrderBy(g => g.Key != Side).ThenBy(g => g.Key).Select(g => g.Count()));

    /// <summary>The record has this match already: see Main.</summary>
    public (Record.Best[] News, Record.Medal[] Medals)? Saved { get; set; }

    private readonly int[] _held; // the team that held each vent last

    /// <summary>The enemy who stands at a vent, as far as the player sees one, or -1.</summary>
    private int Visitor(int vent) => Visitor(VentPlace(vent), Match.VentRadius / 1000f + 2);

    private int Visitor(Vector3 place, float reach)
    {
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && IsEnemy(i) && Now.Kind[i] != Mover.Fixed && new Vector2(Now.Place[i].X - place.X, Now.Place[i].Z - place.Z).Length() < reach) return Now.Team[i];
        return -1;
    }

    /// <summary>A whole team has fallen while others fight on.</summary>
    private void TellOut(int side)
    {
        if (side == Side && Replay == null) return; // the player gets a screen of his own
        int[] players = Sides.PlayersOf(side);
        Tell(new(Sides.FullName(side), players is [var only] ? Sides.NationOf(only) : null, side, false, Watching ? "" : EnemiesLeft()), players[0]);
    }

    /// <summary>A player has fallen, and his team fights on.</summary>
    /// <param name="heir">The ally who has his units and his money now.</param>
    private void TellOut(int player, int heir)
    {
        if (player == Player && Replay == null) return; // a screen of his own here too
        int side = Match.World.SideOf(player);
        bool ally = side == Side;
        bool alone = ally && !Sides.PlayersOf(Side).Any(p => p != Player && !Now.Fallen[p]);
        string more = Watching ? "" : !ally ? EnemiesLeft() : heir == Player ? T("You get its units and money") : "";
        Tell(new(Sides.PlayerName(player), Sides.NationOf(player), side, ally, more), player);
    }

    private string EnemiesLeft() => Enumerable.Range(0, Match.Setup.Players.Length).Count(p => Match.World.SideOf(p) != Side && !Now.Fallen[p]) is var left ? P(left, $"One enemy is left", $"{left} enemies are left") : "";

    private void Tell(Defeat defeat, int player)
    {
        Alerts.Add(defeat.Ally ? AlertKind.AllyOut : AlertKind.SideOut, GroundOf(Map.Home(Match.World.StartOf(player), Mover.Land)), side: defeat.Side).Text = defeat.Ally ? T($"Your ally {defeat.Name} is defeated") : T($"{defeat.Name} is defeated");
        Defeated?.Invoke(defeat);
        _sounds.Play(defeat.Ally ? "lost" : "taken");
        _sounds.Excite(0.3f);
    }

    /// <summary>Somebody else is out of the match, and it goes on.</summary>
    /// <param name="More">What it means for the player, or nothing.</param>
    /// <param name="Down">He has only lost his base, and plays on.</param>
    public sealed record Defeat(string Name, Nation? Nation, int Side, bool Ally, string More, bool Down = false);
    public event Action<Defeat>? Defeated;

    /// <summary>Looks whether the player has just lost his last building. An ally can still fight on then.</summary>
    private void NoteTheFallen()
    {
        if (_demo || Replay != null) return;
        if (!_sideFell && Now.Out[Side]) { _sideFell = true; SideFell?.Invoke(); }
        if (_fell || !Now.PlayerOut) return;
        _fell = true;
        _sounds.Voices.Announce("defeat");
        FellOut?.Invoke();
    }

    /// <summary>From now on the player sees everything and can only look on. The keys for the speed still work.</summary>
    public void Watch()
    {
        // In a match with friends nobody sees the whole coast, or he could tell it: docs/evening.md.
        if (Together != null) { LookOn(); if (Eyes is { Length: > 0 } eyes && !eyes.Contains(Player)) LookThrough(eyes[0]); return; }
        Watching = true;
        Now.Open = _before.Open = _spare.Open = true;
        StopPlacing();
        StopAiming();
        Selected.Clear();
        _orders.Clear();
        _planned.Clear();
        (Pending, Planning, Tool) = (null, false, Tool.None);
        foreach (Alert old in Alerts.Newest.ToArray()) Alerts.Drop(old);
        if (Frozen && Together == null) Freeze();
    }

    /// <summary>What still works for somebody who only watches.</summary>
    private static bool WorksForWatchers(Act act) => act is Act.Freeze or Act.Slower or Act.Faster or Act.LastEvent or Act.TurnLeft or Act.TurnRight or Act.ZoomIn or Act.ZoomOut or Act.ResetView or Act.HealthBars or Act.HideScreen or Act.Picture or Act.Photo or Act.TidePreview or (>= Act.View1 and <= Act.View4);
}
