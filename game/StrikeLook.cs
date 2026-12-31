using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the drawing of a strike needs in each picture.</summary>
/// <param name="Now">Seconds of the match. Everything follows them, so it stands still when the match does.</param>
/// <param name="Level">Of the sea, in m.</param>
/// <param name="Focus">What the camera looks at.</param>
/// <param name="Delta">Seconds since the last picture.</param>
public readonly record struct Moment(Snapshot World, float Now, float Level, Camera3D Camera, Vector3 Focus, float Delta);

/// <summary>How one weapon of mass destruction looks at work, from the order until the last trace of it is gone.</summary>
public abstract partial class StrikeLook(Terrain terrain, Effects effects) : Node3D
{
    protected readonly Terrain Terrain = terrain;
    protected readonly Effects Effects = effects;

    /// <summary>The flash on the screen, 0 to 1, how much the camera shakes, and how quiet everything else is.</summary>
    public float Flash { get; protected set; }
    public float Shake { get; protected set; }
    /// <summary>How much everything else looks dark beside its light, 0 to 1.</summary>
    public float Dazzle { get; protected set; }
    public float Hush { get; protected set; }
    /// <summary>Marks of heat on the ground, for all strikes together.</summary>
    public StrikeMarks Marks { get; set; } = null!;
    /// <summary>The black star of a hit, as BurntList knows it.</summary>
    protected void BurnFor(StrikeState strike, Vector3 place, float now) { if (BurntList.Of(strike.Power) is var (size, hot)) Marks.Blast(place, size, now, hot); }
    public Action<Vector3, float> Dig { get; set; } = (_, _) => { };
    /// <summary>Fires that stay, columns of water and mist.</summary>
    public Plumes Plumes { get; set; } = null!;
    /// <summary>The building it came from is at work: its doors are open.</summary>
    public bool Opens { get; protected set; }
    /// <summary>What the building turns to, if a part of it can turn.</summary>
    public Vector3? Target { get; protected set; }

    private AudioStreamPlayer3D? _voice;

    /// <summary>A sound that goes on as long as the weapon works, and moves with it. Call it in every picture.</summary>
    /// <param name="loud">0 for silence, 1 for all of it.</param>
    protected void Hum(string sound, Vector3 place, float loud, float level, in Moment at)
    {
        if (_voice == null)
        {
            var stream = GD.Load<AudioStream>($"res://sounds/{sound}.ogg");
            if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
            AddChild(_voice = new AudioStreamPlayer3D { Stream = stream, Bus = "Effects", UnitSize = 80, MaxDistance = 700, AttenuationFilterCutoffHz = 7000, AttenuationFilterDb = -18, MaxDb = 3 });
        }
        _voice.Position = place;
        _voice.VolumeDb = level + Mathf.LinearToDb(Math.Clamp(loud, 0.001f, 1));
        _voice.StreamPaused = at.Delta <= 0;
        if (loud > 0.01f && !_voice.Playing && at.Delta > 0) _voice.Play();
        else if (loud <= 0.01f && _voice.Playing) _voice.Stop();
    }

    /// <summary>Places where something was shot down since the last picture. The battle makes the sound.</summary>
    public List<Vector3> Bangs { get; } = [];
    private int _stopped;

    /// <summary>What air defence has shot down a moment before its hit bursts in the sky.</summary>
    /// <param name="fall">The way it fell, for one second.</param>
    protected void ShowStopped(StrikeState strike, Vector3 fall, float size, in Moment at)
    {
        for (; _stopped < strike.Stopped.Length; _stopped++)
        {
            Hit hit = strike.Stopped[_stopped];
            if (at.Now - Seconds(hit.Tick) > 0.8f) continue;
            float x = hit.X / 1000f, z = hit.Y / 1000f;
            Vector3 place = new Vector3(x, Math.Max(Terrain.Land.HeightAt(x, z), at.Level), z) - fall * 0.35f;
            Effects.Explode(place, size);
            Effects.Glow(place, 22 * size, new Color(1.5f, 1.2f, 0.8f), 0.4f);
            Bangs.Add(place);
        }
    }

    /// <summary>Whether the shot for a place was stopped.</summary>
    protected static bool WasStopped(StrikeState strike, Vector3 place) => strike.Stopped.Any(h => Math.Abs(h.X / 1000f - place.X) < 0.01f && Math.Abs(h.Y / 1000f - place.Z) < 0.01f);

    /// <param name="strike">The last that is known of it. The rules may have finished with it already.</param>
    /// <param name="over">The rules have.</param>
    /// <returns>False when nothing is left to draw.</returns>
    public abstract bool Draw(StrikeState strike, bool over, in Moment at);

    protected static float Seconds(int ticks) => ticks / (float)Tide.TicksPerSecond;

    /// <summary>Something goes deep into the ground, and the earth comes out of it like a tree: a trunk that shoots up and a crown that falls apart and rains down.</summary>
    /// <param name="tall">1 for one of about 40 m.</param>
    /// <param name="fire">It is white hot below, and burns as high as it goes.</param>
    protected void Fountain(Vector3 place, float reach, float tall = 1, bool fire = false)
    {
        var earth = new Color(0.13f, 0.095f, 0.06f, 0.95f);
        // With fire in it a few dark ones are enough: more would only hide it, and each of them is a layer over the picture.
        for (int n = 0, all = fire ? 4 : 16; n < all; n++)
        {
            float part = n / (all - 1f), turn = n * 2.4f;
            Plumes.Puff(Plumes.Of.Smoke, place, new Vector3(Mathf.Sin(turn) * 5 * part, (20 + 46 * part) * tall, Mathf.Cos(turn) * 5 * part), 1.9f + 1.6f * part, 2.4f, 2.2f + 1.2f * part, earth.Lerp(new Color(0.30f, 0.23f, 0.15f, 0.8f), part), -9, 0.02f * n, brake: 1.5f);
        }
        if (fire)
        {
            Plumes.Puff(Plumes.Of.Blast, place + Vector3.Up * 2, Vector3.Up * 3, 11, 1, 2.2f, Plumes.Soot with { A = 1 }, 1);
            for (int n = 0; n < 5; n++) Plumes.Puff(Plumes.Of.Blast, place + Vector3.Up * (5 + 7 * n) * tall, Vector3.Up * (9 + 5 * n) * tall, 7.6f - 0.8f * n, 0.8f, 1.8f + 0.15f * n, Plumes.Soot with { A = 1 }, 1, 0.05f + 0.05f * n);
            return;
        }
        Plumes.Roll(place, reach * 0.9f, new Color(0.36f, 0.29f, 0.21f, 0.5f), 0.06f, 26);
    }

    /// <summary>1 beside the view, less far away.</summary>
    internal static float Nearness(Vector3 place, Vector3 focus, float reach = 420) => Mathf.Clamp(1.25f - (place - focus).Length() / reach, 0.12f, 1);

    public static StrikeLook For(Power power, Terrain terrain, Effects effects) => power.Works switch
    {
        Works.Hits when power.Aim == Aim.Line => new RodStrike(terrain, effects),
        Works.Hits when power.Health > 0 => new BomberStrike(terrain, effects),
        Works.Hits when power.Spread > 0 => new RocketStrike(terrain, effects),
        Works.Shells => new GunStrike(terrain, effects),
        Works.Beam => new SunStrike(terrain, effects),
        Works.Bolts => new LightningStrike(terrain, effects),
        Works.Storm => new AshStrike(terrain, effects),
        Works.Swarm => new SwarmStrike(terrain, effects),
        Works.Wave => new WaveStrike(terrain, effects),
        _ => new MissileStrike(terrain, effects),
    };
}
