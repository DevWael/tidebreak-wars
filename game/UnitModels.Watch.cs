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
        double now = clock / 4.0 + who * 0.377;
        int turn = (int)now;
        // Now and then it looks ahead and rests.
        return Luck(who * 31 + turn) < 0.12f ? 0 : (0.35f + 0.65f * Luck(who * 17 + turn)) * ((turn + who) % 2 == 0 ? wide : -wide);
    }

    private readonly (float Turn, float Dip)[] _glances = new (float, float)[Snapshot.Capacity];

    /// <summary>What hovers and has nothing to do turns its nose and its eye over the land, and dips to look down. A small drone does it quickly, a helicopter slowly and less.</summary>
    private Basis Glances(int unit, Model model, bool idle)
    {
        ref (float Turn, float Dip) it = ref _glances[unit];
        float small = Math.Clamp(1.5f - model.Long * 0.08f, 0.35f, 1);
        (float turn, float dip) = idle ? (Watches(unit, _clock * (0.7f + 0.9f * small), 0.62f * small), 0.11f * small * Mathf.Sin((float)(_clock % 1000) * 0.83f + unit * 1.7f)) : (0, 0);
        float part = 1 - Mathf.Exp(-(1.1f + 1.3f * small) * _delta);
        it = (Mathf.Lerp(it.Turn, turn, part), Mathf.Lerp(it.Dip, dip, part));
        return it is { Turn: 0, Dip: 0 } ? Basis.Identity : new Basis(Vector3.Up, it.Turn) * new Basis(Vector3.Right, it.Dip) * new Basis(Vector3.Back, -0.25f * (turn - it.Turn));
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
