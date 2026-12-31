using Godot;

namespace TidebreakWars.Game;

// What a camera under water needs of the land and the sea: see DiveView.cs.
public partial class Terrain
{
    private Vector3 _skyTopNow, _skyFarNow;

    /// <summary>A camera is under water or near it. It looks along the ground, for which the pages are not made: see GroundPages.cs.</summary>
    internal bool Dived { get; private set; }

    /// <param name="line">The height of the sea when the lens is near it, else far below.</param>
    /// <param name="under">The eye is under water: the sea is seen from below, and the ground is worked out however deep it lies.</param>
    public void Dive(float line, bool under)
    {
        _water.Tell("lens_level", line);
        _ground.Tell("dived", Dived = line > -900);
        _surface.Visible = !under;
    }

    /// <summary>The way to the sun, its light, and the colours of the sky.</summary>
    public (Vector3 Way, Color Sun, Color Top, Color Far) LightOfDive()
    {
        Color sun = _sunNow.SrgbToLinear() * Math.Min(1.1f, _sun.LightEnergy * 0.5f) * (1 - _overcast);
        return (_sun.GlobalBasis.Z.Normalized(), sun, new Color(_skyTopNow.X, _skyTopNow.Y, _skyTopNow.Z), new Color(_skyFarNow.X, _skyFarNow.Y, _skyFarNow.Z));
    }

    public void TeachTrails(ShaderMaterial paint)
    {
        paint.Tell("trails", Trails.Texture);
        paint.Tell("trails_across", Trails.Across);
        paint.Tell("map_size", new Vector2(Land.MapWide, Land.MapHigh));
    }
}
