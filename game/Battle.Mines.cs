using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Mines as the player lays and sees them: the key, then a drag for a line, with Ctrl for an area, or a click for a few.
public partial class Battle
{
    private MineModels? _mines;
    private Vector3? _mineFrom;
    /// <summary>Where the mines would lie that the player is about to order. One that is not possible has no Fine.</summary>
    public IReadOnlyList<(int Cell, bool Sea, bool Fine)> MinePlan => _minePlan;
    private readonly List<(int Cell, bool Sea, bool Fine)> _minePlan = [];
    /// <summary>Hits of the last seconds, for the words over them.</summary>
    public readonly List<(Vector3 Place, bool Sea, bool Ours, bool Mine, double Since)> MineBlasts = [];
    public const double MineWords = 3;

    private void SetUpMines() { if (Match.HasMines) AddChild(_mines = new MineModels(_terrain.Land)); }

    /// <summary>How many mines the player sees. For the self-test.</summary>
    public int MinesShown => _mines?.Shown ?? 0;

    /// <summary>Whether somebody who is selected can lay mines in this match.</summary>
    public bool CanLayMines => Match.HasMines && Selected.Any(LaysMines);
    private bool LaysMines(int unit) => Now.Player[unit] == Player && World.LaysMines(Match.World.Types[Now.Type[unit]]);

    private void StartMines()
    {
        if (CanLayMines) { Await(OrderKind.LayMines); return; }
        _sounds.Play("deny");
        Say(Match.HasMines ? T("Select engineers or a ship") : T("No mines in this match"));
    }

    /// <summary>While mines wait for a place the mouse belongs to them.</summary>
    private bool ClickMines(InputEventMouseButton button)
    {
        if (Pending != OrderKind.LayMines) { _mineFrom = null; return false; }
        if (button.ButtonIndex == MouseButton.Right) { if (button.Pressed) { EndMode(); _mineFrom = null; _swallow = true; } return true; }
        if (button.Pressed) { _mineFrom = GroundUnder(button.Position); return true; }
        if (_mineFrom is not { } from) return true;
        _mineFrom = null;
        LayMines(from, GroundUnder(button.Position) ?? from, HoldsCtrl(button), button.ShiftPressed || button.AltPressed);
        return true;
    }

    private void LayMines(Vector3 from, Vector3 to, bool area, bool queue)
    {
        PlanMines(CellAt(from), CellAt(to), area);
        int fine = _minePlan.Count(m => m.Fine);
        if (Now.OwnMines >= MineField.Most) { Refuse(P(MineField.Most, $"{MineField.Most} mines at most", $"{MineField.Most} mines at most")); return; }
        if (fine == 0) { Refuse(T("No mine can lie here")); return; }
        int[] crews = [.. Selected.Where(LaysMines).Order()];
        Submit(new Command(Player, OrderKind.LayMines, CellAt(from), area ? 1 : -1, crews, CellEnd: CellAt(to), Queue: queue || Planning));
        foreach ((int cell, _, bool good) in _minePlan) if (good) { Mark(GroundOf(cell), new Color("ffd35c")); break; }
        EndPending(queue);

        void Refuse(string why) { _sounds.Play("deny"); Say(why); }
    }

    private void PlanMines(int from, int to, bool area)
    {
        _minePlan.Clear();
        foreach (bool sea in (ReadOnlySpan<bool>)[false, true])
        {
            if (!Selected.Any(i => LaysMines(i) && World.LaysAtSea(Match.World.Types[Now.Type[i]]) == sea)) continue;
            foreach (int cell in MineField.Places(Map, sea, from, to, area)) _minePlan.Add((cell, sea, !Now.Knows(cell) || MineField.CanLieAt(Map, sea, cell, Now.Tick)));
        }
    }

    /// <summary>What the field under the mouse costs: the price of all mines that can lie there.</summary>
    public (int Mines, int Price) MineBill => (_minePlan.Count(m => m.Fine), _minePlan.Where(m => m.Fine).Sum(m => MineField.PriceOf(m.Sea)));

    private void ShowMines(float level)
    {
        if (_mines == null) return;
        _mines.Show(Now.Mines, level, _clock);
        // A ring that can be read from far above: own ones in the own colour, those of the enemy red and larger.
        foreach (MineView mine in Now.Mines)
            Circle(mine.Place with { Y = mine.Sea ? level : mine.Place.Y }, mine.Friend ? 2.3f : 2.9f, new Color(mine.Friend ? Sides.ColourOf(mine.Player).Lightened(0.2f) : Look.Danger, mine.Friend ? 0.65f : 0.95f));
        // What is still to be laid.
        foreach (int i in Selected)
            foreach ((OrderKind kind, int cell, _) in Now.Plan[i]) if (kind == OrderKind.LayMines) Circle(GroundOf(cell), 1.6f, new Color(new Color("ffd35c"), 0.55f));
        _minePlan.Clear();
        if (Pending != OrderKind.LayMines || PointerOnScreen || Pointer is not { } here) return;
        PlanMines(CellAt(_mineFrom ?? here), CellAt(here), Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Meta));
        foreach ((int cell, _, bool fine) in _minePlan) Circle(GroundOf(cell), 2.6f, fine ? new Color("ffd35c") : new Color(Look.Danger, 0.6f));
    }

    private void Circle(Vector3 place, float radius, Color colour) => Ring(place + Vector3.Up * 0.6f, Vector3.Up, radius, 0.45f, colour);

    private void ReactToMines(Event happened, Vector3 place)
    {
        float bed = Snapshot.GroundAt(Match.World.Map, happened.X, happened.Y);
        bool wet = bed < WaterLevel - 0.3f;
        Vector3 spot = place with { Y = Math.Max(bed, WaterLevel) };
        switch (happened.Kind)
        {
            case EventKind.MineLaid: if (Now.Player[happened.Unit] == Player) _sounds.PlayAt("lock", spot, softer: 6); break;
            case EventKind.MineHit:
                // Larger than any shell: earth or water goes up, and words say what it was.
                _effects.Explode(spot + Vector3.Up * 0.5f, wet ? 1.7f : 1.35f);
                if (wet) { _effects.Splash(spot, 3.4f); _effects.Splash(spot + new Vector3(2, 0, 1), 2.2f); } else { _effects.Dig(spot, true); _effects.Dig(spot, true); _terrain.Trails.Stain(spot, 5, false, 255); }
                _sounds.PlayAt("explode", spot);
                _sounds.Excite(0.15f);
                MineBlasts.Add((spot, Now.Kind[happened.Unit] == Mover.Ship, Now.Team[happened.Unit] == Side, happened.Other == Player, _clock));
                break;
            case EventKind.MineGone:
                switch ((MineEnd)happened.Unit)
                {
                    case MineEnd.Washed: _effects.Splash(spot, 0.8f); break;
                    case MineEnd.Cleared or MineEnd.Shot: _effects.Burst(spot + Vector3.Up); _effects.Dig(spot, false); _sounds.PlayAt("flak", spot, softer: 4); break;
                }
                break;
        }
    }
}
