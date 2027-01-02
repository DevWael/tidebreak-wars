using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Plays the sounds of a match. Battle sounds come from their place on the map; the sea and the engines are loops whose
/// loudness follows what happens near the view. Speech is in Voices, music in Music.
/// </summary>
public partial class Sounds : Node3D
{
    private static readonly string[] Channels = ["Effects", "Voices", "Ambience", "Music", "Commanders", Blows];
    /// <summary>The blow of a big weapon and the fall of what is great. It goes around the compressor of the other effects, and everything else makes room for it.</summary>
    public const string Blows = "Blows";
    private static readonly AudioEffectAmplify _held = new();   // the battle in the breath before a blow
    private const float MasterGain = 3;
    private static bool _busesReady;

    public static readonly string[] LoopNames = ["surf", "wind", "rush", "gulls", "tanks", "hovers", "ships", "rain", "sandstorm", "mountain"];

    /// <summary>The names of all files in game/sounds, without their endings. Also right in the finished game, where the files are packed.</summary>
    private static readonly Lazy<HashSet<string>> _files = new(() => [.. ResourceLoader.ListDirectory("res://sounds").Where(f => f.EndsWith(".wav") || f.EndsWith(".ogg")).Select(f => f[..^4])]);

    private readonly Dictionary<string, (SoundRow Row, AudioStream[] Clips)> _sounds = [];
    private readonly List<(AudioStreamPlayer Player, string Name)> _plain = [];
    private readonly Dictionary<string, AudioStreamPlayer> _loops = [];
    private readonly Dictionary<string, float> _wanted = [];
    private readonly AudioListener3D _ear = new();
    private readonly AudioStreamPlayer _siren = new() { Bus = "Effects" };

    // Three warheads can fall within three seconds, and a wave beside them. Their ends are long.
    private readonly AudioStreamPlayer[] _great = [.. Enumerable.Range(0, 5).Select(_ => new AudioStreamPlayer { Bus = Blows })];
    private readonly Dictionary<string, ulong> _begun = [];
    // Two, so that one can take over from the other.
    private readonly AudioStreamPlayer[] _alarm = [new() { Bus = "Effects" }, new() { Bus = "Effects" }];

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
    public bool AlarmPlaying => _alarm.Any(a => a.Playing && !a.StreamPaused);

    public Sounds() => Mixer = new Mixer(_ear);

    public override void _Ready()
    {
        SetUpChannels();
        Read();
        // Now, and not in the first battle; beside the drawing, because it goes through some MB the first time. Who is asked for before that is heard at once.
        AudioStream[] all = [.. _sounds.Values.SelectMany(c => c.Clips).Distinct()];
        Beside.Run(() => { foreach (AudioStream clip in all) if (!Beside.Ends) Mixer.HeardFor(clip); });
        AddChild(Voices);
        AddChild(_ear);
        AddChild(_siren);
        AddChild(_thunder);
        foreach (AudioStreamPlayer player in _alarm.Concat(_great)) AddChild(player);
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
            if (!_files.Value.Contains(name) || Load(name) is not AudioStreamOggVorbis file) { GD.PushWarning($"There is no loop {name}.ogg in game/sounds"); continue; }
            var clip = (AudioStreamOggVorbis)file.Duplicate();
            clip.Loop = true;
            var player = new AudioStreamPlayer { Stream = clip, Bus = "Ambience", VolumeDb = -60 };
            _loops[name] = player;
            AddChild(player);
            player.Play((float)GD.RandRange(0, clip.GetLength() * 0.9));
        }
    }

    /// <summary>Finds the files of every row, and those that a weapon has for itself.</summary>
    private void Read()
    {
        foreach (SoundRow row in SoundTable.Rows)
            for (SoundRow? from = row; ; from = SoundTable.Find(from.Else))
            {
                if (from == null) { GD.PushWarning($"There is no file for the sound {row.Name} in game/sounds"); break; } // it stays silent
                if (FilesOf(from.Name) is not { Length: > 0 } clips) continue;
                _sounds[row.Name] = (row, clips);
                break;
            }
        foreach (Weapon gun in Catalogue.Standard.Weapons)
        {
            Own($"shot_{gun.Id}", ShotOf(gun));
            Own($"impact_{gun.Id}", ImpactOf(gun, true));
        }
        foreach (Power power in Power.All)
        {
            Own($"launch_{power.Id}", LaunchOf(power));
            Own($"strike_{power.Id}", HitOf(power));
        }

        void Own(string name, string? like)
        {
            if (like != null && SoundTable.Find(like) is { } row && FilesOf(name) is { Length: > 0 } clips) _sounds[name] = (row with { Name = name }, clips);
        }
    }

    /// <summary>For the sound test: the game shall believe that these files are not there.</summary>
    public static void Hide(Func<string, bool> which) => _files.Value.RemoveWhere(f => which(f));

    /// <summary>name, name0, name1 and so on, up to name31.</summary>
    private static AudioStream[] FilesOf(string name) => [.. Enumerable.Range(-1, 33).Select(n => n < 0 ? name : name + n).Where(_files.Value.Contains).Select(Load).Where(clip => clip != null)];

    /// <summary>The sound of its own that a weapon has, or the usual one.</summary>
    private string Named(string own, string usual) => _sounds.ContainsKey(own) ? own : usual;

    /// <summary>What is heard when a weapon fires, where its shot comes down, when a weapon of mass destruction is launched and when it hits.</summary>
    public string ShotOf(Weapon gun) => Named($"shot_{gun.Id}", gun.Id switch
    {
        "lance-guns" => "bolt",
        "flak-guns" => "flak",
        _ => gun.Flight switch { Flight.Instant => "rifle", Flight.Missile => "missile", Flight.Rocket => "rocket", Flight.Bolt => "lance", Flight.Beam or Flight.Lightning => "laser", Flight.Flame => "flame", Flight.Torpedo => "torpedo", _ => "naval" },
    });
    public string ImpactOf(Weapon gun, bool struck) => gun.Blast <= 3000 && gun.Flight != Flight.Instant && !struck ? "splash" : Named($"impact_{gun.Id}", gun.Blast > 3000 ? "blast" : gun.Flight == Flight.Instant ? "ping" : "hit");
    public string LaunchOf(Power power) => Named($"launch_{power.Id}", power.Works == Works.Wave ? "gates" : "launch");
    /// <summary>Nothing for a beam and a storm: they have a sound that moves with them.</summary>
    public string? HitOf(Power power) => power.Works switch
    {
        Works.Beam or Works.Storm => null,
        _ => Named($"strike_{power.Id}", power.Works switch
        {
            Works.Wave => "wave",
            Works.Hits when power.Aim == Aim.Line => "hammer",
            Works.Hits when power.Spread > 0 => "blast",
            Works.Shells => "hammer",
            Works.Bolts => "thunder",
            Works.Swarm => "explode",
            _ => "nuke",
        }),
    };

    /// <summary>Loads a sound by name. Short effects are .wav files, and some of them .ogg; loops, speech and music are .ogg files.</summary>
    public static AudioStream Load(string name)
    {
        if (name.StartsWith("a_") || name.StartsWith("v_")) return Language.LoadVoice(name);
        string path = $"res://sounds/{name}.wav";
        if (ResourceLoader.Exists(path)) return Ahead.Load<AudioStream>(path);
        path = $"res://sounds/{name}.ogg";
        return Mixer.IsWritten(name) || LoopNames.Contains(name) ? Ahead.Load<AudioStream>(path) : GD.Load<AudioStream>(path);
    }

    /// <summary>The short sounds, which every match needs from its beginning: the menu loads them beside the drawing.</summary>
    public static IEnumerable<string> ShortOnes => ResourceLoader.ListDirectory("res://sounds").Where(f => f.EndsWith(".wav") || f.EndsWith(".ogg") && Mixer.IsWritten(f[..^4])).Select(f => $"res://sounds/{f}"); // no text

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
        AudioServer.MoveBus(AudioServer.GetBusIndex("Commanders"), -1);
        AudioServer.MoveBus(AudioServer.GetBusIndex(Blows), -1);
        // Godot's compressor cuts 2.08 x overshoot x (1 - 1 / ratio), about twice what the ratio says. Above 1.92 loud sounds would
        // even come out softer than quiet ones. So 1.45 here means a normal 3:1, and 1.3 a normal 2:1.
        AddCompressor("Master", -20, 1.3f, 250, gain: MasterGain);
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
        AddCompressor("Effects", -16, 1.45f, 160);
        // Everything else makes room when someone speaks: about 4 dB for the battle, 6 for the sea and 8 for the music.
        foreach (string speech in (ReadOnlySpan<string>)["Voices", "Commanders"])
        {
            AddCompressor("Effects", -30, 1.08f, 420, speech);
            AddCompressor("Ambience", -30, 1.13f, 420, speech);
            AddCompressor("Music", -30, 1.18f, 420, speech);
        }
        // For a blow everything makes room, also speech: it is short.
        foreach (string other in (ReadOnlySpan<string>)["Effects", "Ambience", "Music", "Voices", "Commanders"]) AddCompressor(other, -26, 1.3f, 600, Blows); // no text
        AudioServer.AddBusEffect(AudioServer.GetBusIndex("Effects"), _held);
        // The commanders speak over the radio of the enemy: narrow, and a little rough. Their files are dry.
        int radio = AudioServer.GetBusIndex("Commanders");
        AudioServer.AddBusEffect(radio, new AudioEffectHighPassFilter { CutoffHz = 320, Resonance = 0.6f });
        AudioServer.AddBusEffect(radio, new AudioEffectDistortion { Mode = AudioEffectDistortion.ModeEnum.Overdrive, PreGain = 4, Drive = 0.06f, KeepHfHz = 16000, PostGain = 1 });
        AudioServer.AddBusEffect(radio, new AudioEffectLowPassFilter { CutoffHz = 4200, Resonance = 0.6f });
        Settings.Load();
    }

    private static void AddCompressor(string bus, float threshold, float ratio, float release, string? listenTo = null, float gain = 0)
    {
        var squeeze = new AudioEffectCompressor { Threshold = threshold, Ratio = ratio, AttackUs = 2000, ReleaseMs = release, Gain = gain };
        if (listenTo != null) squeeze.Sidechain = listenTo;
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(bus), squeeze);
    }

    public bool Has(string name) => _sounds.ContainsKey(name);
    /// <summary>The gap of a sound, also of one that a weapon has for itself: that is the one of the usual sound.</summary>
    public int GapOf(string name) => _sounds[name].Row.Gap;
    private Weight WeightOf(string name) => _sounds.TryGetValue(name, out (SoundRow Row, AudioStream[]) sound) ? sound.Row.Weight : Weight.Small;

    /// <summary>Whether it began less than so many seconds ago. If not, it begins now.</summary>
    private bool Rests(string name, double seconds)
    {
        ulong now = Time.GetTicksMsec();
        if (_begun.TryGetValue(name, out ulong last) && now - last < seconds * 1000) return true;
        _begun[name] = now;
        return false;
    }

    /// <summary>The last of them, for the self-test.</summary>
    public string LastPlayed { get; private set; } = "";

    /// <summary>
    /// The sound of the computer has died and does not come back before the next start: on Linux the engine gives up when the sound server ends. Nothing plays to its end then,
    /// so what begins all the same would stay in the memory for good.
    /// </summary>
    public static bool IsGone
    {
        get
        {
            // The question waits for the sound thread, so it is asked once a second and not with each sound.
            long now = System.Environment.TickCount64;
            if (now - _asked > 1000) (_asked, _gone) = (now, AudioServer.GetTimeSinceLastMix() > 5);
            return _gone;
        }
    }
    private static long _asked;
    private static bool _gone;

    /// <summary>A sound without a place, such as a button or a siren.</summary>
    /// <param name="rest">For so many seconds after itself it is not played again.</param>
    public void Play(string name, double rest = 0)
    {
        if (IsGone) return;
        if (!_sounds.TryGetValue(name, out (SoundRow Row, AudioStream[] Clips) sound)) return;
        // Many alerts in one moment are one alert.
        if (Rests(name, Math.Max(rest, Math.Max(100, sound.Row.Gap) / 1000.0))) return;
        // The tide and the great blasts have their own players, so that quick clicking can never cut them off.
        AudioStreamPlayer? player = name switch { "siren" => _siren, _ when sound.Row.Weight == Weight.Big => _great.FirstOrDefault(p => !p.Playing) ?? _great.MaxBy(p => p.GetPlaybackPosition()), _ => FreePlain(name, sound.Row.Weight) };
        if (player == null) return;
        AudioStream clip = sound.Clips[GD.RandRange(0, sound.Clips.Length - 1)];
        if (player.Stream != clip) player.Stream = clip;
        player.VolumeDb = sound.Row.Level;
        player.Play();
        LastPlayed = name;
    }

    private const float AlarmFades = 0.5f;
    private readonly float[] _alarmIn = new float[2];   // how far each player is faded in; the sine of it is the loudness
    private float _alarmLoud;
    private int _alarmNow;

    /// <summary>
    /// The alarm sounds as long as a strike is on its way, however long that takes: before its file ends, the second player
    /// takes over in its steady middle. Call it in every picture.
    /// </summary>
    public void Alarm(bool on, bool paused, float delta)
    {
        foreach (AudioStreamPlayer player in _alarm) if (player.StreamPaused != paused) player.StreamPaused = paused;
        bool sounds = _alarm[0].Playing || _alarm[1].Playing;
        if (paused || !on && !sounds || !_sounds.TryGetValue("alarm", out (SoundRow Row, AudioStream[] Clips) alarm)) return;
        double length = alarm.Clips[0].GetLength();
        bool rises = length > 10; // it rises first, and dies away in its last seconds
        float take = rises ? 1 : (float)length / 4;
        if (on && !sounds)
        {
            (_alarmLoud, _alarmNow, _alarmIn[0], _alarmIn[1]) = (1, 0, 1, 0);
            Start(0);
        }
        else if (!on && _alarmLoud <= 0) { foreach (AudioStreamPlayer player in _alarm) player.Stop(); return; } // it was silent for a picture
        else if (_alarm[_alarmNow].GetPlaybackPosition() > length - (rises ? 2.5 : take)) { _alarmNow = 1 - _alarmNow; Start(rises ? 6.5f : 0); }
        _alarmLoud = Mathf.MoveToward(_alarmLoud, on ? 1 : 0, delta / AlarmFades);
        for (int n = 0; n < 2; n++)
        {
            _alarmIn[n] = Mathf.MoveToward(_alarmIn[n], n == _alarmNow ? 1 : 0, delta / take);
            _alarm[n].Follow(alarm.Row.Level + Mathf.LinearToDb(Math.Max(0.0001f, _alarmLoud * Mathf.Sin(_alarmIn[n] * Mathf.Pi / 2))));
        }

        void Start(float from)
        {
            AudioStreamPlayer player = _alarm[_alarmNow];
            if (player.Stream != alarm.Clips[0]) player.Stream = alarm.Clips[0];
            player.VolumeDb = from > 0 ? -80 : alarm.Row.Level;
            player.Play(from);
        }
    }

    private float _hush;

    /// <summary>After a nuclear blast there is no music, no sea and no gulls for a while.</summary>
    /// <param name="amount">0 for everything as usual, 1 for silence.</param>
    /// <param name="held">The breath before a blow, 0 to 1: then the battle and the alarm are quieter too.</param>
    public void Hush(float amount, float held = 0)
    {
        if (_held.VolumeDb != -11 * held) _held.VolumeDb = -11 * held;
        if (Mathf.IsEqualApprox(amount, _hush)) return;
        _hush = amount;
        foreach ((int which, string bus) in (ReadOnlySpan<(int, string)>)[(1, "Music"), (4, "Ambience")])
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(bus), Mathf.LinearToDb(Math.Max(0.001f, Settings.Volume(which) * (1 - 0.97f * amount))));
    }

    public override void _ExitTree() => Hush(0);

    /// <summary>The blows are as loud as the effects are set, whoever sets them: the settings, a film, a photo.</summary>
    public override void _Process(double delta)
    {
        int effects = AudioServer.GetBusIndex("Effects"), blows = AudioServer.GetBusIndex(Blows);
        (float loud, bool mute) = (AudioServer.GetBusVolumeDb(effects), AudioServer.IsBusMute(effects));
        if (AudioServer.GetBusVolumeDb(blows) != loud) AudioServer.SetBusVolumeDb(blows, loud);
        if (AudioServer.IsBusMute(blows) != mute) AudioServer.SetBusMute(blows, mute);
    }

    /// <summary>Whether a sound is a blow, and not only a large thing.</summary>
    internal static bool IsBlow(string name, Weight weight) => weight == Weight.Big && !name.StartsWith("launch_") && name is not ("giant_part" or "giant_begun");

    // A quiet player if there is one, else the one with the least important sound, but never for one that matters less.
    private AudioStreamPlayer? FreePlain(string name, Weight matters)
    {
        int at = _plain.FindIndex(p => !p.Player.Playing), weight = (int)matters;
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

    /// <summary>A sound on the map. Equal sounds at one place within its gap become one.</summary>
    /// <param name="weight">When it matters more than this sound does otherwise.</param>
    /// <param name="softer">In dB.</param>
    /// <param name="again">The same thing asks in every picture.</param>
    public void PlayAt(string name, Vector3 place, Weight? weight = null, float softer = 0, bool again = false, double rest = 0)
    {
        if (!_sounds.TryGetValue(name, out (SoundRow Row, AudioStream[] Clips) sound) || rest > 0 && Rests(name, rest)) return;
        Weight matters = weight ?? sound.Row.Weight;
        // Heard from far above, single shots melt into a distant rumble.
        if (matters < Weight.Big && sound.Row.Afar != Afar.Same && (place - _ear.Position).Length() > Mixer.FarAway)
        {
            if (sound.Row.Afar == Afar.Nothing || !_sounds.TryGetValue("far", out sound)) return;
            (matters, softer) = (Weight.Far, 0);
        }
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        Mixer.Ask(sound.Row.Name, sound.Clips, place, sound.Row.Level - softer, matters, sound.Row.Gap / 1000.0, again);
        Spent += System.Diagnostics.Stopwatch.GetTimestamp() - began;
    }

    /// <summary>The weather at the view, and how strong it is there, 0 to 1.</summary>
    public (WeatherKind Kind, float Strength) Weather { get; set; }
    /// <summary>How dark it is, 0 to 1.</summary>
    public float Dark { get; set; }
    private readonly AudioStreamPlayer _thunder = new() { Bus = "Ambience" };

    /// <summary>Thunder far away. It belongs to the weather and not to the battle, so it is soft and deep and nothing gives way to it.</summary>
    public void Rumble()
    {
        if (!_sounds.TryGetValue("thunder", out (SoundRow Row, AudioStream[] Clips) sound)) return;
        (_thunder.Stream, _thunder.VolumeDb, _thunder.PitchScale) = (sound.Clips[GD.RandRange(0, sound.Clips.Length - 1)], -13, (float)GD.RandRange(0.55, 0.75));
        _thunder.Play();
    }

    /// <summary>A shot or a loss near the view makes the music stronger for a while.</summary>
    public void Excite(float amount) => Heat = Math.Clamp(Heat + amount, 0, 1);

    private float _mountain, _howl;
    /// <summary>A volcano at work: a low roll that one feels more than hears.</summary>
    /// <param name="loud">0 to 1, as near as the view is.</param>
    public void Mountain(float loud, float howl) => (_mountain, _howl) = (loud, howl);

    /// <summary>Called every frame: moves the ear with the view and sets how loud each loop should be.</summary>
    public void Follow(SeaClock sea, Vector3 focus, float yaw, float zoom, Snapshot now, bool over, bool paused, float delta)
    {
        _ear.Transform = new Transform3D(new Basis(Vector3.Up, yaw), focus + Vector3.Up * zoom * 0.3f);
        if (!paused && !over) Heat = Math.Max(0, Heat - delta * 0.05f);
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
        // Fog swallows the gulls and the wind. Snow has no loop of its own yet: it is a strong wind.
        (WeatherKind kind, float strength) = Weather;
        _wanted["rain"] = kind == WeatherKind.Rain ? 0.75f * strength : 0;
        _wanted["mountain"] = 0.85f * _mountain;
        _wanted["sandstorm"] = kind == WeatherKind.Sand ? 0.7f * strength : 0;
        _wanted["wind"] += strength * kind switch { WeatherKind.Snow => 0.9f, WeatherKind.Sand => 0.4f, WeatherKind.Rain => 0.25f, WeatherKind.Fog => -0.15f, _ => 0 };
        _wanted["sandstorm"] = Math.Max(_wanted["sandstorm"], _howl);
        _wanted["gulls"] *= (1 - strength) * (1 - Dark); // they sleep
        _wanted["rush"] = phase switch { TidePhase.Rising => 0.8f, TidePhase.Falling => 0.5f, _ => 0 };
        _wanted["tanks"] = Math.Min(1, engines[0] / 6) * near * 0.8f;
        _wanted["hovers"] = Math.Min(1, engines[1] / 4) * near * 0.65f;
        _wanted["ships"] = Math.Min(1, engines[2] / 4) * near * 0.8f;
        foreach ((string name, AudioStreamPlayer player) in _loops)
        {
            float target = _wanted[name] * (paused ? 0 : over ? 0.3f : 1), current = Mathf.DbToLinear(player.VolumeDb);
            player.Follow(Mathf.LinearToDb(Math.Max(0.001f, Mathf.Lerp(current, target, 1 - Mathf.Exp((paused ? -8 : -1.6f) * delta)))));
        }
    }
}
