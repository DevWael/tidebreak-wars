using Godot;

namespace TidebreakWars.Game;

// What is different in the set-up on a coast that the game draws: its number and a button for another one (MapHead), and a sign until it is drawn.
public sealed partial class SetupScreen
{
    private CoastSign _drawing = null!;
    private MapHead _head = null!;

    private void AddMapHead(VBoxContainer into) => into.AddChild(_head = new MapHead(_tight, number => { MatchChoice.SetCoast(number); ShowMap(); }, () => { MatchChoice.DrawCoast(); ShowMap(); }));

    private void ShowCoast()
    {
        // The name of a map made by hand is on its tile, which is lit.
        _head.Visible = !MatchChoice.Open.Any(m => m.Title == MatchChoice.Map);
        _head.Show(Shown(MatchChoice.Map).Caps(), MatchChoice.OnCoast ? MatchChoice.CoastNumber : null);
        // The arrows would jump over them: from the maps up to a flag far at the left.
        foreach (ShoreKey key in _shores) key.FocusNeighborTop = MatchChoice.OnCoast ? key.GetPathTo(_head.Another) : "";
        _head.Below(_shores[0]);
    }

    private protected override bool LeaveField() => _head.LeaveField();

    private string _painted = "";

    /// <summary>Whether the picture of the map can be painted. Until then the sign moves in its place.</summary>
    private bool ReadyToShow()
    {
        bool ready = CoastWork.Want(MatchChoice.Map, CoastWork.Page.Match);
        if (_painted != MatchChoice.Map)
        {
            (_painted, _sea) = (MatchChoice.Map, -1);
            Refresh();
        }
        if (ready != _drawing.Visible) return ready;
        (_drawing.Visible, _sea) = (!ready, -1);
        Refresh();
        return ready;
    }
}
