using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The fallen lighthouse that a crane sets up again: see TowerModel.
public partial class Battle
{
    private TowerModel? _tower;
    private double _towerHums; // when the magnet is heard again

    /// <param name="up">How much of the work is done, from 0 to 1.</param>
    private void RaiseTower(float up, float delta)
    {
        if (_terrain.Scenery is not { } scenery || _terrain.Land.Things.Where(t => t.Name == "sunk-light").Cast<Landscape.Thing?>().FirstOrDefault() is not { } lies) return;
        if (_tower == null)
        {
            // It is made while the match begins, and not when it is needed.
            AddChild(_tower = new TowerModel { Visible = false });
            _tower.Transform = new Transform3D(new Basis(Vector3.Up, lies.Turn) * Basis.FromScale(Vector3.One * lies.Size), new Vector3(lies.X, _terrain.Land.HeightAt(lies.X, lies.Z) - lies.Sink, lies.Z));
        }
        if (_tower.Visible != up > 0) { _tower.Visible = up > 0; scenery.Hide(lies, up > 0); }
        if (up <= 0) return;
        _tower.Show(up, _clock, delta);
        if (_tower.Landed is { } place)
        {
            for (int n = 0; n < 16; n++) _effects.Dusty(place + new Vector3(Mathf.Sin(n * 0.4f), 0, Mathf.Cos(n * 0.4f)) * 8, 2.2f, 0.2f);
            _sounds.PlayAt("magnet_off", place);
        }
        if (_tower.Hangs is not { } piece || _clock < _towerHums) return;
        _towerHums = _clock + 1.1;
        _effects.Magnet(piece.Place, piece.Size);
        _sounds.PlayAt("magnet", piece.Place);
        // The crane that does it: the one that the goal has brought here.
        string? crane = Mission!.Goals.FirstOrDefault(g => g.Carry != null)?.Carry, name = Mission.Units.FirstOrDefault(u => u.Tag == crane)?.Name;
        foreach ((int slot, string called) in Now.Called) if (called == name) _effects.Lightning(_units.PlaceOn(slot, new Vector3(0, 7, 1)), piece.Place, 0.8f);
    }
}
