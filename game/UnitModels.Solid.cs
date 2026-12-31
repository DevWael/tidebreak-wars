using System.Text.RegularExpressions;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// An enemy who leaves sight dissolves grain by grain: his paint throws points away. An Apple card then cannot sort out what is hidden before it works out the
// colour, neither for him nor for anybody else with this paint, and it has to run the paint for his shadow too. So everybody wears a paint without that line, and
// a model changes to the other one only for the pictures in which one of its kind is really leaving. See docs/speed.md.
public partial class UnitModels
{
    private static readonly Dictionary<Shader, Shader> _solids = [];
    private readonly ShaderMaterial[] _solid = new ShaderMaterial[Models.Length];
    private readonly bool[] _leaves = new bool[Models.Length], _left = new bool[Models.Length];

    /// <summary>How much a place is in sight, 0 to 1. Nothing where all is in sight.</summary>
    public Func<Vector3, float>? Sight { get; set; }

    /// <summary>The same shader without what throws points away.</summary>
    internal static Shader SolidOf(Shader whole)
    {
        if (!_solids.TryGetValue(whole, out Shader? solid)) _solids[whole] = solid = new Shader { Code = WithoutGrain(whole.Code) };
        return solid;
    }

    internal static string WithoutGrain(string code) => Regex.Replace(code, @"^\s*if \(enemy > 0\.5 && sight < [^;]*discard;", "", RegexOptions.Multiline);

    private ShaderMaterial Solid(int m, ShaderMaterial paint)
    {
        var solid = (ShaderMaterial)paint.Duplicate();
        solid.Shader = SolidOf(paint.Shader);
        return _solid[m] = solid;
    }

    /// <summary>To compare: --grain, and the speed test. Everybody wears the paint that dissolves.</summary>
    internal static bool AlwaysGrain { get; set; } = OS.GetCmdlineUserArgs().Contains("--grain"); // no text

    /// <summary>What the shader sees lies between four places of the fog, so all around are asked.</summary>
    private void Leaves(int m, Vector3 at)
    {
        if (_leaves[m] || Sight is not { } sight) return;
        _leaves[m] = sight(at) < 0.99f || sight(at + new Vector3(3, 0, 3)) < 0.99f || sight(at + new Vector3(3, 0, -3)) < 0.99f || sight(at + new Vector3(-3, 0, 3)) < 0.99f || sight(at + new Vector3(-3, 0, -3)) < 0.99f;
    }

    /// <summary>Before the lists go to the graphics card.</summary>
    private void Dress()
    {
        for (int m = 0; m < _leaves.Length; m++)
        {
            _leaves[m] |= AlwaysGrain;
            if (_leaves[m] != _left[m] && _paints[m] != null) Wear(m, _leaves[m]);
            _leaves[m] = false;
        }
    }

    private void Wear(int m, bool leaves)
    {
        _left[m] = leaves;
        Material paint = leaves ? _paints[m] : _solid[m];
        for (int level = 0; level < Levels; level++) _groups[m * Levels + level]!.Wear(paint);
        for (int far = 0; far < 2; far++) _shadows[m * 2 + far]!.Wear(paint);
    }

    /// <summary>For the self-test: whether all lists of this model wear the paint that throws points away.</summary>
    internal bool Dissolves(UnitType type) => _models[type.Model] is var m && Enumerable.Range(0, Levels).All(level => _groups[m * Levels + level]!.Worn == _paints[m]) && _shadows[m * 2]!.Worn == _paints[m];

    /// <summary>For Ahead: all wear the paint that dissolves, so that it is ready before the first enemy leaves.</summary>
    internal UnitModels Dissolving()
    {
        for (int m = 0; m < _paints.Length; m++) if (_paints[m] != null) Wear(m, true);
        return this;
    }
}
