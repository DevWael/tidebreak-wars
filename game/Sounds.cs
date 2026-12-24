using Godot;

namespace TidebreakWars.Game;

/// <summary>Placeholder sounds made from numbers, so the test needs no sound files.</summary>
public partial class Sounds : Node
{
    private const int Rate = 22050;
    private readonly Dictionary<string, AudioStreamWav> _clips = [];
    private readonly List<AudioStreamPlayer> _players = [];
    private readonly Dictionary<string, ulong> _last = [];
    private int _next;
    public static bool Muted { get; set; }

    public override void _Ready()
    {
        var noise = new System.Random(5);
        double smooth = 0, turn = 0;
        double Noise() => noise.NextDouble() * 2 - 1;
        double Rumble() => smooth += (Noise() - smooth) * 0.12;
        Clip("shot", 0.16, t => (Noise() * 0.5 + Math.Sin(t * 900)) * Math.Exp(-t * 34) * 0.5);
        Clip("cannon", 0.35, t => (Rumble() * 2.4 + Math.Sin(t * 420) * 0.5) * Math.Exp(-t * 14) * 0.7);
        Clip("boom", 0.9, t => Rumble() * 3.2 * Math.Exp(-t * 5) * 0.8);
        Clip("click", 0.05, t => Math.Sin(t * 5200) * Math.Exp(-t * 90) * 0.3);
        Clip("vent", 0.7, t => (Math.Sin(t * 2 * Math.PI * 523) + Math.Sin(t * 2 * Math.PI * 784) * (t > 0.15 ? 1 : 0)) * Math.Exp(-t * 5) * 0.25);
        Clip("bad", 0.6, t => Math.Sin(t * 2 * Math.PI * (300 - t * 180)) * Math.Exp(-t * 4) * 0.35);
        Clip("siren", 2.6, t =>
        {
            double pitch = 380 + 150 * Math.Sin(t * 2 * Math.PI / 1.3 - Math.PI / 2);
            turn += pitch / Rate;
            return Math.Sin(turn * 2 * Math.PI) * Math.Min(1, Math.Min(t * 4, (2.6 - t) * 3)) * 0.22;
        });
        for (int i = 0; i < 14; i++)
        {
            var player = new AudioStreamPlayer();
            _players.Add(player);
            AddChild(player);
        }
    }

    public void Play(string name, float volume = 0, float pitch = 1, int gap = 0)
    {
        ulong now = Time.GetTicksMsec();
        if (Muted || gap > 0 && _last.TryGetValue(name, out ulong last) && now - last < (ulong)gap) return;
        _last[name] = now;
        AudioStreamPlayer player = _players[_next = (_next + 1) % _players.Count];
        player.Stream = _clips[name];
        player.VolumeDb = volume;
        player.PitchScale = pitch;
        player.Play();
    }

    private void Clip(string name, double seconds, Func<double, double> wave)
    {
        var data = new byte[(int)(seconds * Rate) * 2];
        for (int i = 0; i < data.Length / 2; i++)
            BitConverter.TryWriteBytes(data.AsSpan(i * 2), (short)(Math.Clamp(wave(i / (double)Rate), -1, 1) * 32000));
        _clips[name] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
    }
}
