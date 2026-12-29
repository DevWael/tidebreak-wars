namespace TidebreakWars.Game;

public partial class Terrain
{
    private float _dazzle;

    /// <summary>Beside the light of a great blast everything else looks dark, as to an eye that gets smaller.</summary>
    /// <param name="amount">0 to 1.</param>
    public void Dazzle(float amount)
    {
        if (amount == _dazzle) return;
        _dazzle = amount;
        SetTone();
    }

    private readonly PaperWhite _paper = new();
    private float _tint = 1;

    private void SetTone()
    {
        bool photo = _undoPhoto != null; // a photographer sees what the file will have
        Hdr.Calm(photo);
        Hdr.Dress(_air, Land.Air.Exposure * (1 - 0.50f * _dazzle), ref _tint, plain: photo, _paper);
    }
}
