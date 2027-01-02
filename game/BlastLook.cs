using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What all weapons with a nuclear blast share: the blasts, one for each hit, with their light, their shaking and their silence.</summary>
public abstract partial class BlastLook(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private sealed record Burst(NuclearBlast Ball, Vector3 Place, float Size, float Struck);
    private readonly List<Burst> _bursts = [];
    private readonly Queue<NuclearBlast> _made = [];
    private int _seen, _begun;

    /// <summary>How many hits have been drawn so far.</summary>
    protected int Seen => _seen;

    /// <summary>Lights a blast for each new hit and draws those that still burn. Returns false when there is none.</summary>
    protected bool ShowBlasts(StrikeState strike, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        float size = strike.Power.Outer / 64_000f;
        // One with each picture, as long as they are on their way.
        if (_begun < strike.Power.Shots && strike.Places.Length > 0 && strike.Landed.Length == 0 && at.Now - Seconds(strike.Start) > 0.5f)
        {
            NuclearBlast next = NuclearBlast.Ahead(Terrain, Effects, strike.Places[Math.Min(_begun++, strike.Places.Length - 1)], size, strike.Power.Shots > 1, at.Now);
            AddChild(next);
            _made.Enqueue(next);
        }
        for (; _seen < strike.Landed.Length; _seen++)
        {
            Hit hit = strike.Landed[_seen];
            var place = new Vector3(hit.X / 1000f, Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f), hit.Y / 1000f);
            bool wet = at.Level > place.Y + 0.4f;
            // After a jump in a replay there may be none.
            if (_made.TryDequeue(out NuclearBlast? ball)) ball.Strike(place, Seconds(hit.Tick), wet);
            else AddChild(ball = new NuclearBlast(Terrain, Effects, place, size, Seconds(hit.Tick), wet, pale: strike.Power.Shots > 1));
            ball.Sick = strike.Power.Shots == 1 && strike.Power.Health == 0;
            _bursts.Add(new Burst(ball, place, size, Seconds(hit.Tick)));
            if (!wet) { Terrain.Trails.Stain(place, strike.Power.Inner / 1000f * 1.5f, false, 235); BurnFor(strike, place, Seconds(hit.Tick)); }
            if (at.Now - Seconds(hit.Tick) < 1) Stays(place with { Y = Math.Max(place.Y, at.Level) }, size, pale: strike.Power.Shots > 1, black: strike.Power.Health > 0, wet, Seconds(hit.Tick));
            if (strike.Power.Health > 0 && at.Now - Seconds(hit.Tick) < 1) FireRuns(place with { Y = Math.Max(place.Y, at.Level) }, size, at.Level);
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

    /// <summary>What stands over the place when the cloud is gone, for more than a minute. The great bomb leaves black smoke out of five fires, the nuclear missile one tall sick grey column,
    /// and the missiles of the submarine leave no fire at all: white ash on the ground, and each hole lets off white steam.</summary>
    private void Stays(Vector3 place, float size, bool pale, bool black, bool wet, float now)
    {
        if (pale)
        {
            var steam = new Color(0.80f, 0.86f, 0.92f);
            Plumes.Pillar(place + Vector3.Up, 2.9f, 62, 0.62f, 7, 8, steam);
            for (int n = 0; n < 3; n++) Plumes.Pillar(place + new Vector3(Mathf.Sin(n * 2.1f + place.X), 0, Mathf.Cos(n * 2.1f + place.X)) * 9 + Vector3.Up, 1.0f, 50, 0.5f, 9 + n, 4, steam);
            if (!wet) Marks.Burn(StrikeMarks.Kind.Snow, place, 44 * size + 8, now, 130);
            return;
        }
        if (!black)
        {
            Plumes.Pillar(place + Vector3.Up * 2, 7.5f, 85, 0.72f, 9, 11, new Color(0.20f, 0.20f, 0.155f));
            for (int n = 0; n < 3 && !wet; n++) Plumes.Fire(place + new Vector3(Mathf.Sin(n * 2.1f), 0, Mathf.Cos(n * 2.1f)) * 17 * size, 2.6f, 55, 0.9f, 6 + n);
            return;
        }
        Plumes.Pillar(place + Vector3.Up * 2, 7, 95, 0.85f, 8, 11); // one sees the ruins through its edge
        for (int n = 0; n < 5; n++)
        {
            Vector3 at = place + new Vector3(Mathf.Sin(n * 1.257f + 0.4f), 0, Mathf.Cos(n * 1.257f + 0.4f)) * 34 * size;
            at.Y = Math.Max(Terrain.Land.HeightAt(at.X, at.Z), place.Y - 3) + 0.5f;
            // Two great fires and three small ones, not five alike.
            float large = n % 3 == 0 ? 1 : 0.5f;
            Plumes.Pillar(at, 3.4f * large, 80, 0.8f, 7 + 0.6f * n, 6);
            if (!wet) Plumes.Fire(at, 4.4f * large, 70, 0, 6);
        }
    }

    /// <summary>Only the greatest bomb of all: a wall of fire runs outwards over the ground in five rings, and where it stops it burns on for a while.</summary>
    private void FireRuns(Vector3 middle, float size, float level)
    {
        for (int ring = 1; ring <= 5; ring++)
        {
            float far = 15 * ring * size, wait = 0.30f + 0.24f * ring;
            int many = (int)(far * Mathf.Tau / 6);
            for (int n = 0; n < many; n++)
            {
                // Uneven, or it looks like a string of lamps.
                float turn = (n + GD.Randf()) * Mathf.Tau / many, tall = GD.Randf(), strong = 0.5f + 0.3f * Mathf.Sin(turn * 3 + middle.X) + 0.2f * Mathf.Sin(turn * 7 + middle.Z + ring);
                var way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                Vector3 at = middle + way * (far + 15 * GD.Randf() - 9);
                at.Y = Math.Max(Terrain.Land.HeightAt(at.X, at.Z), level) + 1;
                // Dust rolls everywhere, and the fire in it has tongues and gaps.
                if (n % 2 == 0) Plumes.Puff(Plumes.Of.Smoke, at, way * 15 + Vector3.Up * 3, 5, 6, 2.2f, new Color(0.34f, 0.25f, 0.17f, 0.6f), 1, wait + 0.15f, brake: 1.2f);
                if (GD.Randf() > 0.25f + 0.95f * strong) continue;
                Plumes.Puff(Plumes.Of.Fire, at, way * (11 + 9 * GD.Randf()) + Vector3.Up * (4 + 13 * tall), 3.2f + 7.5f * tall * tall * strong, 9, 0.75f + 0.4f * tall, Colors.White, 2, wait + 0.3f * GD.Randf(), brake: 1.4f);
                if (n % 3 == 0) Plumes.Puff(Plumes.Of.Smoke, at, way * 9 + Vector3.Up * 7, 3.5f, 4, 2.4f, Plumes.Soot with { A = 0.6f }, 2, wait + 0.45f, brake: 1.4f);
                if (ring == 5 && n % 9 == 0 && at.Y > level + 1.2f) Plumes.Fire(at, 2.6f, 26, 0.7f, wait);
            }
        }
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
