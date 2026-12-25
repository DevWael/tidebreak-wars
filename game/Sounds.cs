using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Plays the sounds of a match. Battle sounds come from their place on the map; the sea and the engines are loops whose
/// loudness follows what happens near the view. Speech is in Voices, music in Music.
/// </summary>
public partial class Sounds : Node3D
{
    private static readonly string[] Channels = ["Effects", "Voices", "Ambience", "Music"];
    private const float MasterGain = 3;
    private static bool _busesReady;

    private static readonly (string Name, int Count)[] Families =
        [("lance", 5), ("bolt", 5), ("naval", 5), ("hit", 6), ("splash", 5), ("explode", 5), ("far", 4), ("sink", 3), ("drown", 3), ("lock", 2), ("boost", 2),
         ("rifle", 5), ("ping", 3), ("missile", 4), ("rocket", 3), ("blast", 4), ("fall", 3), ("weld", 2), ("capture", 1),
         ("laser", 3), ("zap", 2), ("flak", 4), ("torpedo", 2), ("flame", 3), ("dive", 2), ("sonar", 1), ("passby", 2), ("promote", 1), ("launch", 1), ("gates", 1), ("start_hammer", 1), ("start_gun", 1), ("start_sun", 1), ("start_storm", 1), ("start_bomber", 1), ("start_ash", 1), ("start_swarm", 1), ("hammer", 2), ("thunder", 3), ("rail", 1)];
    private static readonly string[] Singles = ["select", "order", "attack", "deny", "click", "arrive", "taken", "lost", "alert", "siren", "surge", "nuke", "wave"];
    public static readonly string[] LoopNames = ["surf", "wind", "rush", "gulls", "tanks", "hovers", "ships"];

    // Every file has the same measured loudness (tools/sounds/level.py), so this list alone decides what stands out, in dB.
    // Sounds on the map lose a few dB more with distance.
    private static readonly Dictionary<string, float> Level = new()
    {
        ["explode"] = 3, ["sink"] = 3, ["drown"] = 2, ["naval"] = 1, ["lance"] = 1, ["bolt"] = -1, ["hit"] = -2, ["splash"] = -2, ["lock"] = 1, ["boost"] = 1, ["far"] = 0,
        ["rifle"] = -3, ["ping"] = -7, ["missile"] = 0, ["rocket"] = 1, ["blast"] = 2, ["fall"] = -4, ["weld"] = -3, ["capture"] = -2,
        ["laser"] = -3, ["zap"] = -1, ["flak"] = 0, ["torpedo"] = 0, ["flame"] = -2, ["dive"] = -3, ["sonar"] = -9, ["passby"] = -5, ["promote"] = -4,
        ["launch"] = 5, ["gates"] = 4, ["start_hammer"] = 3, ["start_gun"] = 4, ["start_sun"] = 3, ["start_storm"] = 4, ["start_bomber"] = 5, ["start_ash"] = 4, ["start_swarm"] = 3, ["wave"] = 5, ["hammer"] = 4, ["thunder"] = 3, ["rail"] = 4, ["alarm"] = -4, ["nuke"] = 7, ["siren"] = -3, ["surge"] = -4, ["alert"] = -5, ["taken"] = -5, ["lost"] = -5, ["arrive"] = -7, ["select"] = -2, ["order"] = -2, ["attack"] = -2, ["deny"] = -2, ["click"] = -2,
    };

    // What gives way first. What is not named here is a shot or an explosion: near ones matter more than far ones.
    private static readonly Dictionary<string, Weight> Weights = new()
    {
        ["ping"] = Weight.Small, ["splash"] = Weight.Small, ["fall"] = Weight.Small, ["weld"] = Weight.Small, ["zap"] = Weight.Small, ["dive"] = Weight.Small, ["sonar"] = Weight.Small, ["passby"] = Weight.Small, ["click"] = Weight.Small, ["far"] = Weight.Far,
        ["launch"] = Weight.Big, ["gates"] = Weight.Big, ["start_hammer"] = Weight.Big, ["start_gun"] = Weight.Big, ["start_sun"] = Weight.Big, ["start_storm"] = Weight.Big, ["start_bomber"] = Weight.Big, ["start_ash"] = Weight.Big, ["start_swarm"] = Weight.Big,
        ["hammer"] = Weight.Big, ["thunder"] = Weight.Big, ["rail"] = Weight.Big,
        ["lock"] = Weight.Own, ["boost"] = Weight.Own, ["promote"] = Weight.Own, ["select"] = Weight.Own, ["order"] = Weight.Own, ["attack"] = Weight.Own, ["deny"] = Weight.Own, ["arrive"] = Weight.Own,
        ["alert"] = Weight.Warning, ["taken"] = Weight.Warning, ["lost"] = Weight.Warning,
    };
    public static Weight WeightOf(string name) => Weights.GetValueOrDefault(name, Weight.Near);

    private readonly Dictionary<string, AudioStream[]> _clips = [];
    private readonly List<(AudioStreamPlayer Player, string Name)> _plain = [];
    private readonly Dictionary<string, AudioStreamPlayer> _loops = [];
    private readonly Dictionary<string, float> _wanted = [];
    private readonly AudioListener3D _ear = new();
    private readonly AudioStreamPlayer _siren = new() { Bus = "Effects" }, _surge = new() { Bus = "Effects" }, _alarm = new() { Bus = "Effects" }, _wave = new() { Bus = "Effects" };
    // Three warheads can fall within three seconds, and the first blast must not end with the second.
    private readonly AudioStreamPlayer _nuke = new() { Bus = "Effects", MaxPolyphony = 3 };

    /// <summary>The sounds that have a place on the map.</summary>
    public Mixer Mixer { get; }
    /// <summary>For the sound test: what became of all sounds, the players of the map, and the time it all took, in ticks of the Stopwatch.</summary>
    public SoundCount Tally => Mixer.Tally;
    public IEnumerable<AudioStreamPlayer3D> Places => Mixer.GetChildren().OfType<AudioStreamPlayer3D>();
    public static double Spent { get; set; }

    public Voices Voices { get; } = new();
    /// <summary>How fierce the fighting near the view is, 0 to 1. The music follows it.</summary>
    public float Heat { get; private set; }
    public bool SirenPlaying => _siren.Playing;
    public bool AlarmPlaying => _alarm.Playing && !_alarm.StreamPaused;

    public Sounds() => Mixer = new Mixer(_ear);

    public override void _Ready()
    {
        SetUpChannels();
        foreach ((string name, int count) in Families) _clips[name] = [.. Enumerable.Range(0, count).Select(n => Load($"{name}{n}"))];
        foreach (string name in Singles) _clips[name] = [Load(name)];
        foreach (AudioStream clip in _clips.Values.SelectMany(c => c)) Mixer.HeardFor(clip); // now, and not in the first battle
        AddChild(Voices);
        AddChild(_ear);
        AddChild(_siren);
        AddChild(_surge);
        AddChild(_alarm);
        AddChild(_nuke);
        AddChild(_wave);
        AddChild(Mixer);
        _ear.MakeCurrent();
        for (int i = 0; i < 8; i++)
        {
            var player = new AudioStreamPlayer { Bus = "Effects" };
            _plain.Add((player, ""));
            AddChild(player);
        }
        foreach (string name in LoopNames)
        {
            var clip = (AudioStreamOggVorbis)Load(name).Duplicate();
            clip.Loop = true;
            var player = new AudioStreamPlayer { Stream = clip, Bus = "Ambience", VolumeDb = -60 };
            _loops[name] = player;
            AddChild(player);
            player.Play((float)GD.RandRange(0, clip.GetLength() * 0.9));
        }
    }

    /// <summary>Loads a sound by name. Short effects are .wav files; loops, speech and music are .ogg files.</summary>
    public static AudioStream Load(string name)
    {
        string path = $"res://sounds/{name}.wav";
        return GD.Load<AudioStream>(ResourceLoader.Exists(path) ? path : $"res://sounds/{name}.ogg");
    }

    public static void SetUpChannels()
    {
        if (_busesReady) return;
        _busesReady = true;
        for (int i = 0; i < Channels.Length; i++)
        {
            AudioServer.AddBus();
            AudioServer.SetBusName(AudioServer.BusCount - 1, Channels[i]);
        }
        // Last in the list, so that the others hear speech after its own volume and mute are applied.
        AudioServer.MoveBus(AudioServer.GetBusIndex("Voices"), -1);
        // Godot's compressor cuts 2.08 x overshoot x (1 - 1 / ratio), about twice what the ratio says. Above 1.92 loud sounds would
        // even come out softer than quiet ones. So 1.45 here means a normal 3:1, and 1.3 a normal 2:1.
        AddCompressor("Master", -20, 1.3f, 250, gain: MasterGain);
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
        AddCompressor("Effects", -16, 1.45f, 160);
        // Everything else makes room when someone speaks: about 4 dB for the battle, 6 for the sea and 8 for the music.
        AddCompressor("Effects", -30, 1.08f, 420, "Voices");
        AddCompressor("Ambience", -30, 1.13f, 420, "Voices");
        AddCompressor("Music", -30, 1.18f, 420, "Voices");
        Settings.Load();
    }

    private static void AddCompressor(string bus, float threshold, float ratio, float release, string? listenTo = null, float gain = 0)
    {
        var squeeze = new AudioEffectCompressor { Threshold = threshold, Ratio = ratio, AttackUs = 2000, ReleaseMs = release, Gain = gain };
        if (listenTo != null) squeeze.Sidechain = listenTo;
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(bus), squeeze);
    }

    public bool Has(string name) => _clips.ContainsKey(name);

    /// <summary>A sound without a place, such as a button or a siren.</summary>
    public void Play(string name)
    {
        // The tide and the great blasts have their own players, so that quick clicking can never cut them off.
        AudioStreamPlayer? player = name switch { "siren" => _siren, "surge" => _surge, "nuke" => _nuke, "wave" => _wave, _ => FreePlain(name) };
        if (player == null) return;
        if (player.Stream != _clips[name][0]) player.Stream = _clips[name][0];
        player.VolumeDb = Level[name];
        player.Play();
    }

    // The alarm rises once, and then goes on from its end to here, in seconds. See tools/sounds/recipes/starts.py.
    private const double AlarmRises = 6.5;
    private const float AlarmFades = 0.5f;
    private float _alarmLoud;

    /// <summary>The alarm sounds as long as a strike is on its way, however long that takes. Call it in every picture.</summary>
    public void Alarm(bool on, bool paused, float delta)
    {
        _alarm.StreamPaused = paused;
        if (paused || !on && !_alarm.Playing) return;
        if (on && !_alarm.Playing)
        {
            if (_alarm.Stream == null)
            {
                var clip = (AudioStreamOggVorbis)Load("alarm").Duplicate();
                (clip.Loop, clip.LoopOffset) = (true, AlarmRises);
                _alarm.Stream = clip;
            }
            _alarm.VolumeDb = Level["alarm"];
            _alarmLoud = 1;
            _alarm.Play();
            return;
        }
        if (on && _alarmLoud >= 1) return;
        if (!on && _alarmLoud <= 0) { _alarm.Stop(); return; } // it was silent for a picture
        _alarmLoud = Mathf.MoveToward(_alarmLoud, on ? 1 : 0, delta / AlarmFades);
        _alarm.VolumeDb = Level["alarm"] + Mathf.LinearToDb(Math.Max(0.0001f, _alarmLoud));
    }

    private float _hush;

    /// <summary>After a nuclear blast there is no music, no sea and no gulls for a while.</summary>
    /// <param name="amount">0 for everything as usual, 1 for silence.</param>
    public void Hush(float amount)
    {
        if (Mathf.IsEqualApprox(amount, _hush)) return;
        _hush = amount;
        foreach ((int which, string bus) in (ReadOnlySpan<(int, string)>)[(1, "Music"), (4, "Ambience")])
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(bus), Mathf.LinearToDb(Math.Max(0.001f, Settings.Volume(which) * (1 - 0.97f * amount))));
    }

    public override void _ExitTree() => Hush(0);

    // A quiet player if there is one, else the one with the least important sound, but never for one that matters less.
    private AudioStreamPlayer? FreePlain(string name)
    {
        int at = _plain.FindIndex(p => !p.Player.Playing), weight = (int)WeightOf(name);
        Mixer.Tally.Asked[weight]++;
        if (at < 0)
        {
            at = Enumerable.Range(0, _plain.Count).MinBy(i => ((int)WeightOf(_plain[i].Name), -_plain[i].Player.GetPlaybackPosition()));
            int other = (int)WeightOf(_plain[at].Name);
            if (other > weight) { Mixer.Tally.Left[weight]++; return null; }
            Mixer.Tally.Cut[other]++;
        }
        Mixer.Tally.Played[weight]++;
        _plain[at] = (_plain[at].Player, name);
        return _plain[at].Player;
    }

    /// <summary>A sound on the map. Equal sounds at one place within the gap become one.</summary>
    /// <param name="gap">In thousandths of a second. It has to be shorter than the time from one shot of a weapon to the next.</param>
    /// <param name="weight">When it matters more than this sound does otherwise.</param>
    /// <param name="softer">In dB.</param>
    /// <param name="again">The same thing asks in every picture.</param>
    public void PlayAt(string name, Vector3 place, int gap = 40, Weight? weight = null, float softer = 0, bool again = false)
    {
        Weight matters = weight ?? WeightOf(name);
        // Heard from far above, single shots melt into a distant rumble.
        if (matters < Weight.Big && (place - _ear.Position).Length() > Mixer.FarAway)
        {
            if (name is "hit" or "splash" or "rifle" or "ping" or "fall" or "weld" or "flame") return;
            if (name is "lance" or "naval" or "explode" or "blast" or "missile" or "rocket") (name, gap, matters, softer) = ("far", 220, Weight.Far, 0);
        }
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        Mixer.Ask(name, _clips[name], place, Level[name] - softer, matters, gap / 1000.0, again);
        Spent += System.Diagnostics.Stopwatch.GetTimestamp() - began;
    }

    /// <summary>What is heard when a weapon fires, and the shortest time from one of these to the next at the same place.</summary>
    public static (string Name, int Gap) ShotOf(Weapon gun) => gun.Id switch
    {
        "lance-guns" => ("bolt", 40),
        "deck-gun" => ("naval", 40),
        "flak-guns" => ("flak", 150), // two rounds in one sound, and a volley has four
        _ => gun.Flight switch
        {
            Flight.Instant => ("rifle", 90), Flight.Missile => ("missile", 40), Flight.Rocket => ("rocket", 40), Flight.Bolt => ("lance", 40), Flight.Beam => ("laser", 80), Flight.Torpedo => ("torpedo", 40), _ => ("naval", 40),
        },
    };

    /// <summary>What is heard where a shot comes down.</summary>
    public static (string Name, int Gap) ImpactOf(Weapon gun, bool struck) => gun.Blast > 3000 ? ("blast", 70) : gun.Flight == Flight.Instant ? ("ping", 110) : (struck ? "hit" : "splash", 70);

    /// <summary>A shot or a loss near the view makes the music stronger for a while.</summary>
    public void Excite(float amount) => Heat = Math.Clamp(Heat + amount, 0, 1);

    /// <summary>Called every frame: moves the ear with the view and sets how loud each loop should be.</summary>
    public void Follow(SeaClock sea, Vector3 focus, float yaw, float zoom, Snapshot now, bool paused, float delta)
    {
        _ear.Transform = new Transform3D(new Basis(Vector3.Up, yaw), focus + Vector3.Up * zoom * 0.3f);
        if (!paused) Heat = Math.Max(0, Heat - delta * 0.05f);
        Span<float> engines = stackalloc float[3];
        for (int i = 0; i < now.Count; i++)
        {
            if (!now.Alive[i] || !now.Moving[i] || now.Kind[i] == Mover.Fixed) continue;
            if ((int)now.Kind[i] > 2) continue; // boots make no noise up here
            engines[(int)now.Kind[i]] += Mathf.Clamp(1 - (now.Place[i] - focus).Length() / (zoom * 0.9f + 40), 0, 1);
        }
        TidePhase phase = sea.Phase(now.Tick);
        float near = Mathf.Clamp(1.3f - zoom / 260, 0.25f, 1), water = sea.Level(now.Tick) / (float)Tide.FloodLevel;
        _wanted["surf"] = 0.4f + 0.4f * water;
        _wanted["wind"] = 0.3f + 0.2f * (1 - near);
        _wanted["gulls"] = 0.35f * (1 - Heat);
        _wanted["rush"] = phase switch { TidePhase.Rising => 0.8f, TidePhase.Falling => 0.5f, _ => 0 };
        _wanted["tanks"] = Math.Min(1, engines[0] / 6) * near * 0.8f;
        _wanted["hovers"] = Math.Min(1, engines[1] / 4) * near * 0.65f;
        _wanted["ships"] = Math.Min(1, engines[2] / 4) * near * 0.8f;
        foreach ((string name, AudioStreamPlayer player) in _loops)
        {
            float target = _wanted[name] * (paused ? 0.3f : 1), current = Mathf.DbToLinear(player.VolumeDb);
            player.VolumeDb = Mathf.LinearToDb(Math.Max(0.001f, Mathf.Lerp(current, target, 1 - Mathf.Exp(-1.6f * delta))));
        }
    }
}
