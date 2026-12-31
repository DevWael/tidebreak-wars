using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What all weapons with a nuclear blast share: the blasts, one for each hit, with their light, their shaking and their silence.</summary>
public abstract partial class BlastLook(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private sealed record Burst(NuclearBlast Ball, Vector3 Place, float Size, float Struck);
    private readonly List<Burst> _bursts = [];
    private int _seen;

    /// <summary>How many hits have been drawn so far.</summary>
    protected int Seen => _seen;

    /// <summary>Lights a blast for each new hit and draws those that still burn. Returns false when there is none.</summary>
    protected bool ShowBlasts(StrikeState strike, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        float size = strike.Power.Outer / 64_000f;
        for (; _seen < strike.Landed.Length; _seen++)
        {
            Hit hit = strike.Landed[_seen];
            var place = new Vector3(hit.X / 1000f, Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f), hit.Y / 1000f);
            bool wet = at.Level > place.Y + 0.4f;
            var ball = new NuclearBlast(Terrain, Effects, place, size, Seconds(hit.Tick), wet, pale: strike.Power.Shots > 1);
            AddChild(ball);
            _bursts.Add(new Burst(ball, place, size, Seconds(hit.Tick)));
            if (!wet) { Terrain.Trails.Stain(place, strike.Power.Inner / 1000f * 1.5f, false, 235); Marks.Blast(place, strike.Power.Outer / 1000f * 1.12f, Seconds(hit.Tick)); }
        }
        for (int n = _bursts.Count - 1; n >= 0; n--)
        {
            Burst burst = _bursts[n];
            if (!burst.Ball.Show(at.Now, at.Level, at.Camera.GlobalPosition, at.Delta)) { burst.Ball.QueueFree(); _bursts.RemoveAt(n); continue; }
            float gone = at.Now - burst.Struck, far = (burst.Place - at.Focus).Length(), near = Nearness(burst.Place, at.Focus) * Math.Min(1, 0.35f + 0.65f * burst.Size);
            Flash = Math.Max(Flash, NuclearBlast.FlashAt(gone) * near);
            Dazzle = Math.Max(Dazzle, NuclearBlast.DazzleAt(gone) * near);
            // The ground shakes when the shock arrives.
            float late = gone - far / 340;
            if (late > 0) Shake = Math.Max(Shake, near * burst.Size * (3.2f * Mathf.Exp(-late / 0.9f) + 0.7f * Mathf.Exp(-late / 4)));
            Hush = Math.Max(Hush, gone < 0 ? 0 : gone < 7 ? 1 : Math.Max(0, 1 - (gone - 7) / 5));
        }
        return _bursts.Count > 0;
    }

    protected internal static MeshInstance3D Model(string name)
    {
        var skin = new StandardMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>($"res://assets/powers/{name}_colour.webp"), Roughness = 0.4f, Metallic = 0.2f,
            NormalEnabled = true, NormalTexture = GD.Load<Texture2D>($"res://assets/powers/{name}_detail.webp"),
        };
        return new MeshInstance3D { Mesh = UnitModels.LoadLevels($"res://assets/powers/{name}.glb")[0], MaterialOverride = skin, Visible = false };
    }
}
