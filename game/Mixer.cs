using System.Diagnostics;
using Godot;

namespace TidebreakWars.Game;

/// <summary>What gives way when too much happens at once: a sound never cuts off one that stands higher here.</summary>
public enum Weight : byte { Small, Far, Near, Big, Own, Warning }

/// <summary>What became of the sounds that were asked for, by weight. For the tests.</summary>
public sealed class SoundCount
{
    private static readonly int Kinds = Enum.GetValues<Weight>().Length;
    /// <summary>Joined: became part of an equal sound at the same place. Left: there was no room. Cut: ended by another one while it could still be heard. Tails: ended in the last, quiet part.</summary>
    public readonly int[] Asked = new int[Kinds], Played = new int[Kinds], Joined = new int[Kinds], Left = new int[Kinds], Cut = new int[Kinds], Tails = new int[Kinds];
    /// <summary>Of those that were cut: the ones that made room for a new sound of the same kind at the same place.</summary>
    public readonly int[] Renewed = new int[Kinds];
    /// <summary>Times that a sound was cut by one that matters less. Always 0.</summary>
    public int Upside { get; set; }
    /// <summary>The largest number of sounds of the map at one time.</summary>
    public int Most { get; set; }
}

/// <summary>
/// The sounds that have a place on the map. Not more than 32 play at once. What is asked for in one picture is sorted first:
/// equal sounds at one place become one louder sound, and the most important ones begin. When there is no room, first a
/// sound goes of which only the quiet end is left, then one that matters less. One that matters as much stays, unless the
/// new one is much louder. What goes fades out quickly. docs/sound.md
/// </summary>
public partial class Mixer(Node3D ear) : Node3D
{
    public const int Room = 32;
    private const int Spare = 10;                   // players for sounds that fade out while others begin
    private const int Crowd = 4;                    // equal sounds at one place
    private const int Busy = Room * 3 / 4;          // from here on more equal sounds become one
    private const double WhenBusy = 0.25;           // seconds
    private const float Louder = 18;                // dB: so much louder is one that may cut off another that matters as much
    private const float Quiet = 20;                 // dB under its loudest moment nobody hears the end of a sound in a battle
    private const float Fade = 0.06f;               // seconds
    private const float MostBoost = 6, UnitSize = 60;
    private const double Together = 0.1;            // seconds: later ones do not make a sound louder that has begun
    /// <summary>From here on single shots melt into a distant rumble, in m.</summary>
    public const float FarAway = 240;

    private sealed class Voice
    {
        public required AudioStreamPlayer3D Player;
        public string Name = "";
        public Vector3 Place;
        public Weight Base, Weight;
        public float Level, Loud, Goes = -1;        // dB, dB at the ear now, seconds since it began to fade
        public double Began, Over;                  // seconds: when it began, and how long it can be heard
        public int Count;
        public bool Playing => Player.Playing && Goes < 0;
    }

    private struct Wish { public string Name; public Vector3 Place; public Weight Base, Weight; public float Level, Loud; public int Count; public AudioStream[] Clips; }

    private readonly List<Voice> _voices = [];
    private readonly List<Wish> _wishes = [];
    private readonly Dictionary<string, int> _picked = [];
    private static readonly StringName _blows = Sounds.Blows, _effects = "Effects";
    private double _clock;
    private int _playing;

    public SoundCount Tally { get; } = new();
    /// <summary>What plays now and does not fade, for the tests.</summary>
    public IEnumerable<(string Name, Weight Weight, Vector3 Place)> Playing => _voices.Where(v => v.Playing).Select(v => (v.Name, v.Weight, v.Place));

    public override void _Ready()
    {
        for (int i = 0; i < Room + Spare; i++)
        {
            var player = new AudioStreamPlayer3D { Bus = "Effects", UnitSize = UnitSize, MaxDistance = 620, AttenuationFilterCutoffHz = 7000, AttenuationFilterDb = -18, MaxDb = 3 };
            _voices.Add(new Voice { Player = player });
            AddChild(player);
        }
    }

    /// <summary>How near two equal sounds have to be to count as one place. From far above a wider circle sounds like one.</summary>
    private float Near(Vector3 place) => 12 + 0.12f * (place - ear.Position).Length();
    private static bool Within(Vector3 a, Vector3 b, float reach) => a.DistanceSquaredTo(b) < reach * reach;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<AudioStream, double> _over = [];

    // A packed sound cannot be read, so how long it is heard was written down from the plain file: tools/sounds/smaller.py.
    private static readonly Lazy<Dictionary<string, double>> _written = new(() => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, double>>(Godot.FileAccess.GetFileAsString("res://sounds/heard.json")) ?? []);

    /// <summary>Whether it is known how long a sound is heard, without its end: from its plain samples, or from the list.</summary>
    internal static bool Knows(AudioStream clip) => clip is AudioStreamWav { Format: AudioStreamWav.FormatEnum.Format16Bits } || IsWritten(clip.ResourcePath.GetFile().GetBaseName());
    /// <summary>Whether it is a short sound that is packed.</summary>
    internal static bool IsWritten(string name) => _written.Value.ContainsKey(name);

    /// <summary>Seconds until the rest of a sound is 20 dB quieter than its loudest moment. About half of most files is such an end.</summary>
    public static double HeardFor(AudioStream clip)
    {
        if (_over.TryGetValue(clip, out double known)) return known;
        if (_written.Value.TryGetValue(clip.ResourcePath.GetFile().GetBaseName(), out double written)) return _over[clip] = written;
        double over = clip.GetLength();
        if (clip is AudioStreamWav { Format: AudioStreamWav.FormatEnum.Format16Bits } wav)
        {
            ReadOnlySpan<short> data = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(wav.Data);
            int step = wav.MixRate / 20 * (wav.Stereo ? 2 : 1), parts = data.Length / step;
            var power = new double[parts];
            for (int n = 0; n < parts; n++) foreach (short value in data.Slice(n * step, step)) power[n] += value * (double)value;
            double least = power.DefaultIfEmpty(0).Max() / Math.Pow(10, Quiet / 10);
            over = Math.Min(over, (Array.FindLastIndex(power, p => p > least) + 1) / 20.0);
        }
        return _over[clip] = Math.Max(0.05, over);
    }

    /// <summary>Asks for a sound. It begins in this picture, if there is room for it.</summary>
    /// <param name="gap">Seconds in which an equal sound at the same place does not begin again.</param>
    /// <param name="again">The same thing asks in every picture: that makes it no louder.</param>
    public void Ask(string name, AudioStream[] clips, Vector3 place, float level, Weight weight, double gap, bool again)
    {
        float reach = Near(place);
        for (int n = 0; n < _wishes.Count; n++)
        {
            Wish wish = _wishes[n];
            if (wish.Name != name || !Within(wish.Place, place, reach)) continue;
            if (again) return;
            wish.Count++;
            if (weight > wish.Base) wish.Base = weight;
            _wishes[n] = wish;
            return;
        }
        if (_playing >= Busy && !again && weight < Weight.Big) (gap, reach) = (Math.Max(gap, WhenBusy), reach * 1.5f);
        foreach (Voice voice in _voices)
        {
            if (voice.Name != name || _clock - voice.Began >= gap || !voice.Playing || !Within(voice.Place, place, reach)) continue;
            if (again) return;
            if (weight > voice.Base) voice.Base = voice.Weight = weight; // it matters as much as the greatest that is part of it
            Tally.Asked[(int)voice.Weight]++;
            Tally.Joined[(int)voice.Weight]++;
            if (_clock - voice.Began < Together) { voice.Count++; Tune(voice); }
            return;
        }
        _wishes.Add(new Wish { Name = name, Clips = clips, Place = place, Level = level, Base = weight, Count = 1 });
    }

    public override void _Process(double delta)
    {
        long began = Stopwatch.GetTimestamp();
        _clock += delta;
        foreach (Voice voice in _voices)
        {
            if (voice.Goes < 0) continue;
            // Silent for one picture before it stops: Godot glides from one loudness to the next.
            if (voice.Goes >= Fade) { voice.Player.Stop(); voice.Goes = -1; continue; }
            voice.Goes += (float)delta;
            Tune(voice);
        }
        if (_wishes.Count > 0) Settle();
        Sounds.Spent += Stopwatch.GetTimestamp() - began;
    }

    private void Settle()
    {
        Camera3D? camera = GetViewport().GetCamera3D();
        for (int n = 0; n < _wishes.Count; n++)
        {
            Wish wish = _wishes[n];
            (wish.Weight, wish.Loud) = Judge(wish.Place, wish.Base, wish.Level + Boost(wish.Count), camera);
            _wishes[n] = wish;
            Tally.Asked[(int)wish.Weight] += wish.Count;
            Tally.Joined[(int)wish.Weight] += wish.Count - 1;
        }
        _wishes.Sort((a, b) => a.Weight != b.Weight ? b.Weight.CompareTo(a.Weight) : b.Loud.CompareTo(a.Loud));
        _playing = 0;
        foreach (Voice voice in _voices)
        {
            if (!voice.Playing) continue;
            _playing++;
            (voice.Weight, voice.Loud) = Judge(voice.Place, voice.Base, voice.Level + Boost(voice.Count) - Quiet * (float)((_clock - voice.Began) / voice.Over), camera);
        }
        foreach (Wish wish in _wishes) if (Begin(wish)) _playing++;
        _wishes.Clear();
        Tally.Most = Math.Max(Tally.Most, _playing);
    }

    /// <summary>What a sound matters where it is: far away or outside of the picture it matters less.</summary>
    private (Weight, float) Judge(Vector3 place, Weight weight, float level, Camera3D? camera)
    {
        float far = (place - ear.Position).Length();
        bool seen = camera == null || camera.IsPositionInFrustum(place);
        level += Math.Min(3, 20 * MathF.Log10(UnitSize / Math.Max(1, far)));
        if (!seen) level -= 12;
        return (weight == Weight.Near && (!seen || far > FarAway) ? Weight.Far : weight, level);
    }

    /// <summary>Starts a sound. Returns whether one more plays than before.</summary>
    private bool Begin(in Wish wish)
    {
        Voice? old = null, ended = null, least = null;
        int here = 0;
        float reach = Near(wish.Place);
        foreach (Voice voice in _voices)
        {
            if (!voice.Playing) continue;
            if (IsOver(voice)) { if (ended == null || voice.Weight < ended.Weight || voice.Weight == ended.Weight && voice.Loud < ended.Loud) ended = voice; }
            else if (least == null || voice.Weight < least.Weight || voice.Weight == least.Weight && voice.Loud < least.Loud) least = voice;
            if (voice.Name != wish.Name || !Within(voice.Place, wish.Place, reach)) continue;
            here++;
            if (voice.Weight <= wish.Weight && (old == null || voice.Began < old.Began)) old = voice;
        }
        Voice? goes = null;
        if (here >= Crowd)
        {
            // Many equal ones: the new one takes the place of the oldest there, and covers its end. When all are new, they are enough.
            if (old == null || _clock - old.Began < 0.4 * old.Over) { Tally.Joined[(int)wish.Weight]++; return false; }
            goes = old;
        }
        else if (_playing >= Room)
        {
            goes = ended ?? least!;
            if (goes == least && (goes.Weight > wish.Weight || goes.Weight == wish.Weight && wish.Loud < goes.Loud + Louder)) { Tally.Left[(int)wish.Weight]++; return false; }
        }
        if (goes != null)
        {
            int weight = (int)goes.Weight;
            if (IsOver(goes)) Tally.Tails[weight]++;
            else
            {
                Tally.Cut[weight]++;
                if (goes == old && here >= Crowd) Tally.Renewed[weight]++;
                if (goes.Weight > wish.Weight) Tally.Upside++;
            }
            goes.Goes = 0;
        }
        Voice free = _voices.Find(v => !v.Player.Playing) ?? _voices.Where(v => v.Goes >= 0).MaxBy(v => v.Goes)!;
        int pick = GD.RandRange(0, wish.Clips.Length - 1);
        if (_picked.TryGetValue(wish.Name, out int last) && pick == last) pick = (pick + 1) % wish.Clips.Length;
        _picked[wish.Name] = pick;
        AudioStreamPlayer3D player = free.Player;
        (free.Name, free.Place, free.Base, free.Weight, free.Loud, free.Count, free.Goes, free.Began) = (wish.Name, wish.Place, wish.Base, wish.Weight, wish.Loud, wish.Count, -1, _clock);
        free.Level = wish.Level + (float)GD.RandRange(-0.5, 0.5);
        player.Stream = wish.Clips[pick];
        StringName bus = Sounds.IsBlow(wish.Name, wish.Base) ? _blows : _effects;
        if (player.Bus != bus) player.Bus = bus;
        player.Position = wish.Place;
        player.PitchScale = (float)GD.RandRange(0.96, 1.04);
        free.Over = HeardFor(wish.Clips[pick]) / player.PitchScale;
        Tune(free);
        if (!Sounds.IsGone) player.Play();
        Tally.Played[(int)wish.Weight]++;
        return goes == null;
    }

    private bool IsOver(Voice voice) => _clock - voice.Began >= voice.Over;

    /// <summary>So many equal sounds are this much louder than one, in dB.</summary>
    private static float Boost(int count) => Math.Min(MostBoost, 10 * MathF.Log10(count));

    private static void Tune(Voice voice)
    {
        float boost = Boost(voice.Count);
        voice.Player.MaxDb = (Sounds.IsBlow(voice.Name, voice.Base) ? 7 : 3) + boost; // a blow near the view may be louder than anything else there
        voice.Player.VolumeDb = voice.Level + boost + (voice.Goes < 0 ? 0 : Mathf.LinearToDb(Math.Max(0.0001f, 1 - voice.Goes / Fade)));
    }
}
