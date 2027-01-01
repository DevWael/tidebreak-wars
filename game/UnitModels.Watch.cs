using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What ships, aircraft and guns do while nothing happens: docs/air-sea-guns.md. What they wear besides their model is in Dressing.cs.
public partial class UnitModels
{
    private readonly Dressing _dress;
    private int _who;           // the unit that is drawn now
    private float _blows;       // and how fast its blades turn, 0 to 1
    /// <summary>How many points of the picture 1 m is at a distance of 1 m.</summary>
    internal float Points => _points;
    internal int Hands => _dress.Hands;

    /// <summary>A gun without a target looks around: it turns somewhere, waits, and turns somewhere else. In radians from ahead.</summary>
    /// <param name="wide">How far it looks to each side.</param>
    public static float Watches(int who, double clock, float wide)
    {
        static float Luck(int seed) { float s = Mathf.Sin(seed * 78.233f) * 43758.547f; return s - MathF.Floor(s); }
        double now = clock / 5.5 + who * 0.377;
        int turn = (int)now;
        // Now and then it looks ahead and rests.
        return Luck(who * 31 + turn) < 0.25f ? 0 : (Luck(who * 17 + turn) * 2 - 1) * wide;
    }

    /// <summary>Where the gun of a ship points when it has nobody to shoot at. Behind a high bow it can only look ahead, or its barrel would go through the planks.</summary>
    private float LooksFor(int unit, UnitType type, Model model) =>
        Dressing.Shows && type.Mover == Mover.Ship && model.Turns && !type.IsSnare ? Watches(unit, _clock, model.Long > 26 ? 0.35f : model.File is "lamplighter" or "coxswain" ? 0.16f : 0.75f) : 0;

    /// <summary>Crew, blades, lamps and glass of what is put into the picture now.</summary>
    private void Dress(Model model, in Transform3D where, Color colour, Color pose)
    {
        // What the shader is told of springs lies over these numbers: see Told.
        static float Own(float value) => value >= 2 ? value % 2 : value;
        float burnt = Own(pose.A);
        (_dress.Swing, _dress.Bends) = _surfaces.TryGetValue(model.File, out Surfaces? wings) ? (wings.Swing, new Vector2(_steering[_who].Bends, _steering[_who].Beats)) : default;
        _dress.Wear(model.File, _who, where, new Color(Own(colour.R), Own(colour.G), Own(colour.B), colour.A % 32), model.Ring, model.Turns ? _turret[_who] : 0, _blows, burnt > 1 ? 0 : burnt, larger: where.Basis.X.Length() / model.Scale, since: (float)(_clock - _fired[_who]), lit: !_dark[_who], manned: !_shut[_who]);
    }
}
