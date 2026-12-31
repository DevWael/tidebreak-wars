namespace TidebreakWars.Game;

// The finest shape of a man has folds, fingers and a face with an outline of its own, and four times as many triangles as the next. Only the nearest twenty have it.
public partial class UnitModels
{
    private const int MostNearest = 20;
    private float _nearer = 1; // how much larger than usual a man has to be on the screen, because there were too many
    private int _nearest;

    private bool Nearest(float size, float usual)
    {
        if (size < usual * _nearer) return false;
        _nearest++;
        return true;
    }

    /// <summary>After a picture: when too many men had it, one has to be nearer in the next, and when few had it, the distance grows again, slowly, so that nobody changes to and fro.</summary>
    private void CountNearest()
    {
        if (_nearest > MostNearest) _nearer = Math.Min(8, _nearer * (1 + 0.25f * (_nearest - MostNearest) / _nearest));
        else if (_nearest < MostNearest * 3 / 4) _nearer = Math.Max(1, _nearer * 0.985f);
        _nearest = 0;
    }
}
