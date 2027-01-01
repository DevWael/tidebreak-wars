using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Those who look out of a hatch, from the belt up: with their hands on the rim, or with field glasses. Posts.cs draws them;
/// the hatch itself is made here. 0 is its rim.
/// </summary>
public sealed partial class Crew : Node3D
{
    private const float Waist = 1.02f, Large = 1.24f; // as high as the rim, in m of a man (RIM in tools/soldiers/posts.py); and larger than life like all soldiers here, but not so much: he has to fit through
    private readonly Posts _men;
    private double _clock;
    private readonly Throng _rims, _lids; // for roofs that have none of their own

    public Crew(Aabb field)
    {
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://life.gdshader") };
        paint.SetShaderParameter("stays", 0f);
        _men = new Posts(this, field, CrewKind.Driver, CrewKind.Tankist);
        _rims = Throng.Under(this, Rim(), paint, field);
        _lids = Throng.Under(this, Cover(), paint, field);
    }

    public void Begin(Vector3 eye, float points, double clock) { _clock = clock; _men.Begin(eye, points, clock); _rims.Begin(); _lids.Begin(); }
    public void End() { _men.End(); _rims.End(); _lids.End(); }

    /// <param name="who">The number of his tank.</param>
    /// <param name="rim">Where the hatch is: up, and ahead.</param>
    /// <param name="up">From 0, inside, to 1.</param>
    /// <param name="looks">How far he has turned, in radians.</param>
    public void Stand(int who, in Transform3D rim, bool soviet, bool glasses, float up, float looks, Color coat)
    {
        (CrewKind kind, string move) = (soviet ? CrewKind.Tankist : CrewKind.Driver, glasses && up > 0.9f ? "rim_glasses" : "rim"); // no text
        Basis turn = rim.Basis.Orthonormalized() * new Basis(Vector3.Up, looks) * Basis.FromScale(Vector3.One * Large);
        _men.Put(kind, who, new Transform3D(turn, rim.Origin + turn.Y * (up * 0.96f - 0.96f - Waist)), move, (float)((_clock + who * 1.7) / Posts.Of(kind, move).Seconds % 1), coat);
    }

    /// <summary>A round hatch on a roof.</summary>
    /// <param name="open">From 0 to 1.</param>
    public void Lid(in Transform3D rim, float open)
    {
        Basis turn = rim.Basis.Orthonormalized();
        _rims.Put(new Transform3D(turn, rim.Origin), new Color(1, 1, 1, 0));
        _lids.Put(new Transform3D(turn * new Basis(Vector3.Right, -1.8f * open), rim.Origin + turn * new Vector3(0, 0.12f, -0.40f)), new Color(1, 1, 1, 0));
    }

    private static ArrayMesh Rim() => new LifeShape(14).Part(LifePart.Still)
        .Paint("34372f").Bar(Vector3.Down * 0.06f, Vector3.Up * 0.12f, 0.42f, 0.38f, 1, 14).Paint("0a0a09").Bar(Vector3.Up * 0.12f, Vector3.Up * 0.124f, 0.32f, 0.32f, 1, 14).Done();

    // Its hinge is 0.
    private static ArrayMesh Cover()
    {
        LifeShape s = new LifeShape(14).Part(LifePart.Still);
        Vector3 middle = new(0, 0.012f, 0.40f);
        s.Paint("4a4e43").Bar(middle, middle + Vector3.Up * 0.045f, 0.36f, 0.33f, 1, 14).Paint("22241f").Box(new Vector3(0, 0.02f, 0.02f), new Vector3(0.26f, 0.06f, 0.10f));
        s.Bar(middle + new Vector3(-0.09f, 0.075f, 0.12f), middle + new Vector3(0.09f, 0.075f, 0.12f), 0.014f, 0.014f, 1, 5);
        return s.Done();
    }
}
