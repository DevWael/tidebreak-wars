using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Who stands on the towers of a gate: he looks out, and when somebody wants through he waves him in and watches the leaves. For the eye only. docs/strongholds.md</summary>
public sealed partial class WallGuards : Node3D
{
    private readonly Posts _men;
    private double _clock;

    public WallGuards(Aabb field) => _men = new Posts(this, field, CrewKind.Gunner, CrewKind.Kanonier);

    public void Begin(Camera3D camera, float delta)
    {
        _clock += delta;
        float lines = Weigh.Lines > 0 ? Weigh.Lines : camera.GetWindow().Size.Y * camera.GetViewport().Scaling3DScale;
        _men.Begin(camera.GlobalPosition, lines / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2)), _clock);
    }

    /// <param name="tower">His tower: its x leads away from the gate.</param>
    public void Put(int key, in Transform3D tower, float deck, Color coat, Union union, bool opens)
    {
        CrewKind kind = union == Union.Nato ? CrewKind.Gunner : CrewKind.Kanonier;
        double now = _clock + key * 3.7 % 40;
        bool first = key % 4 == 1;
        // One of the two waves, the other one is at the lever. When nobody comes both look out, each his own way.
        string move = opens ? first ? "points" : "serve" : (int)(now / 13 + key) % 3 == 0 ? "stand" : "watch"; // no text
        float turn = opens ? first ? -Mathf.Pi / 2 : 0 : 0.9f * Mathf.Sin((float)now * 0.11f) + (first ? 0.4f : Mathf.Pi - 0.4f);
        Vector3 at = tower * new Vector3(opens ? -0.75f : 0.1f, deck, first ? 0.35f : -0.35f);
        _men.Put(kind, key, new Transform3D(new Basis(Vector3.Up, tower.Basis.GetEuler().Y + turn) * Basis.FromScale(Vector3.One * 1.15f), at), move, (float)(now / Posts.Of(kind, move).Seconds % 1), coat);
    }

    public void End() => _men.End();
}
