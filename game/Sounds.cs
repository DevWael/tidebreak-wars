using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Plays the sounds from res://sounds, which tools/make_sounds.mjs makes. Battle sounds come from their place on the
/// map; the sea, engines and music are loops whose loudness follows what happens near the view.
/// </summary>
public partial class Sounds : Node3D
{
    public static readonly string[] Channels = ["Effects", "Ambience", "Music"];
    private static readonly float[] Loudness = [1, 0.8f, 0.6f];
    private static bool _busesReady;

    private readonly Dictionary<string, AudioStream[]> _clips = [];
    private readonly Dictionary<string, ulong> _last = [];
    private readonly List<AudioStreamPlayer3D> _places = [];
    private readonly List<AudioStreamPlayer> _plain = [];
    private readonly Dictionary<string, AudioStreamPlayer> _loops = [];
    private readonly Dictionary<string, float> _wanted = [];
    private readonly AudioListener3D _ear = new();
    private int _nextPlace, _nextPlain;
    private float _heat;

    public override void _Ready()
    {
        SetUpChannels();
        foreach (string name in (string[])["lance", "bolt", "naval", "hit", "splash"]) _clips[name] = Load(name, 4);
        foreach (string name in (string[])["explode", "sink"]) _clips[name] = Load(name, 3);
        foreach (string name in (string[])["drown", "lock", "boost", "select", "order", "attack", "deny", "arrive", "taken", "lost", "siren", "victory", "defeat"])
            _clips[name] = [GD.Load<AudioStream>($"res://sounds/{name}.wav")];
        AddChild(_ear);
        _ear.MakeCurrent();
        for (int i = 0; i < 28; i++)
        {
            var player = new AudioStreamPlayer3D { Bus = "Effects", UnitSize = 55, MaxDistance = 520, AttenuationFilterCutoffHz = 6000, MaxDb = 0 };
            _places.Add(player);
            AddChild(player);
        }
        for (int i = 0; i < 6; i++)
        {
            var player = new AudioStreamPlayer { Bus = "Effects" };
            _plain.Add(player);
            AddChild(player);
        }
        foreach (string name in (string[])["surf", "wind", "rush", "tanks", "hovers", "ships", "music_calm", "music_drums", "music_fight"])
        {
            var clip = (AudioStreamWav)GD.Load<AudioStreamWav>($"res://sounds/{name}.wav").Duplicate();
            clip.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            clip.LoopEnd = (int)Math.Round(clip.GetLength() * clip.MixRate);
            var player = new AudioStreamPlayer { Stream = clip, Bus = name.StartsWith("music") ? "Music" : "Ambience", VolumeDb = -60 };
            _loops[name] = player;
            AddChild(player);
        }
        // Started together, so the three music layers stay in step.
        foreach (AudioStreamPlayer player in _loops.Values) player.Play();
    }

    private static AudioStream[] Load(string name, int count) => [.. Enumerable.Range(0, count).Select(n => GD.Load<AudioStream>($"res://sounds/{name}{n}.wav"))];

    private static void SetUpChannels()
    {
        if (_busesReady) return;
        _busesReady = true;
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
        for (int i = 0; i < Channels.Length; i++)
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, Channels[i]);
            SetVolume(i, Loudness[i]);
        }
    }

    public static float Volume(int channel) => Loudness[channel];

    public static void SetVolume(int channel, float loudness)
    {
        Loudness[channel] = loudness;
        int bus = AudioServer.GetBusIndex(Channels[channel]);
        if (bus < 0) return;
        AudioServer.SetBusMute(bus, loudness <= 0.01f);
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Math.Max(0.01f, loudness)));
    }

    /// <summary>A sound without a place, such as a button or an announcement.</summary>
    public void Play(string name, float volume = 0)
    {
        AudioStreamPlayer player = _plain[_nextPlain = (_nextPlain + 1) % _plain.Count];
        player.Stream = _clips[name][0];
        player.VolumeDb = volume;
        player.Play();
    }

    /// <summary>A sound on the map. The same sound is not started again within the gap, so a big fight stays clear.</summary>
    public void PlayAt(string name, Vector3 place, float volume = 0, int gap = 40)
    {
        ulong now = Time.GetTicksMsec();
        if (_last.TryGetValue(name, out ulong last) && now - last < (ulong)gap) return;
        _last[name] = now;
        AudioStream[] clips = _clips[name];
        AudioStreamPlayer3D player = _places[_nextPlace = (_nextPlace + 1) % _places.Count];
        player.Stream = clips[GD.RandRange(0, clips.Length - 1)];
        player.Position = place;
        player.VolumeDb = volume;
        player.PitchScale = (float)GD.RandRange(0.94, 1.06);
        player.Play();
    }

    /// <summary>A shot or a loss near the view makes the music stronger for a while.</summary>
    public void Excite(float amount) => _heat = Math.Min(1, _heat + amount);

    /// <summary>Called every frame: moves the ear with the view and sets how loud each loop should be.</summary>
    public void Follow(Vector3 focus, float yaw, float zoom, Snapshot now, bool paused, float delta)
    {
        _ear.Transform = new Transform3D(new Basis(Vector3.Up, yaw), focus + Vector3.Up * zoom * 0.3f);
        if (!paused) _heat = Math.Max(0, _heat - delta * 0.05f);
        Span<float> engines = stackalloc float[3];
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || !now.Moving[i]) continue;
            engines[(int)now.Kind[i]] += Mathf.Clamp(1 - (now.Place[i] - focus).Length() / (zoom * 0.9f + 40), 0, 1);
        }
        TidePhase phase = Tide.Phase(now.Tick);
        float near = Mathf.Clamp(1.3f - zoom / 260, 0.25f, 1), water = Tide.Level(now.Tick) / (float)Tide.FloodLevel;
        _wanted["surf"] = 0.3f + 0.3f * water;
        _wanted["wind"] = 0.34f;
        _wanted["rush"] = phase is TidePhase.Rising or TidePhase.Falling ? 0.5f : 0;
        _wanted["tanks"] = Math.Min(1, engines[0] / 6) * near * 0.55f;
        _wanted["hovers"] = Math.Min(1, engines[1] / 4) * near * 0.5f;
        _wanted["ships"] = Math.Min(1, engines[2] / 4) * near * 0.6f;
        _wanted["music_calm"] = 0.62f;
        _wanted["music_drums"] = Mathf.Clamp((_heat - 0.08f) * 3, 0, 1) * 0.62f;
        _wanted["music_fight"] = Mathf.Clamp((_heat - 0.35f) * 2.5f, 0, 1) * 0.6f;
        foreach ((string name, AudioStreamPlayer player) in _loops)
        {
            float target = _wanted[name] * (paused ? 0.3f : 1), current = Mathf.DbToLinear(player.VolumeDb);
            player.VolumeDb = Mathf.LinearToDb(Math.Max(0.001f, Mathf.Lerp(current, target, 1 - Mathf.Exp(-1.6f * delta))));
        }
    }
}
