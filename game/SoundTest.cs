using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, --soundtest: nobody has to hear anything. It plays a battle of 300 units with every weapon and two
/// strikes, listens to what comes out of the game, and counts what was asked for, played, joined and cut off.
/// Options: --soundfile=FILE.wav keeps what was heard, --before=FOLDER compares the short sounds with the plain files in it, --music looks at the music of the battle and nothing else. It runs without a picture: godot --headless --path game -- --soundtest
/// </summary>
public partial class SoundTest(Main main) : Node
{
    private const int Army = 150, Seconds = 45;
    private static readonly string[] Nato = ["halberd", "riflemen", "skiff-lancer", "gun-truck", "lamplighter", "missile-team", "furnace", "lightkeeper", "markhor", "panther", "kestrel", "nightjar", "drone-truck", "shrike", "moray"];
    private static readonly string[] Soviet = ["bulwark", "conscripts", "mule", "thunderhead", "pike", "grenadiers", "steppe-raider", "bulwark", "sea-tigers", "carrier-hunter", "comet", "zeppelin", "hornets", "conscripts", "mule"];

    private int _failed;
    private void Check(string what, bool right, string found = "") { if (!right) _failed++; GD.Print($"{(right ? "ok  " : "FAIL")} {what}{(found == "" ? "" : ": " + found)}"); }

    public override async void _Ready()
    {
        Engine.MaxFps = 60;
        GD.Seed(1); // which of the equal files is played
        try { await Run(); }
        catch (Exception problem) { _failed++; GD.Print("FAIL " + problem); }
        GD.Print(_failed == 0 ? "SOUNDTEST PASS" : $"SOUNDTEST FAIL {_failed}");
        Beside.Quit(GetTree(), _failed);
    }

    private async Task Frames(int count) { for (int n = 0; n < count; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    private readonly Ear _raw = new(), _out = new();

    private async Task Run()
    {
        Sounds.SetUpChannels();
        for (int bus = 0; bus < 5; bus++) { AudioServer.SetBusVolumeDb(bus, 0); AudioServer.SetBusMute(bus, false); } // as after a new installation
        // One ear before the limiter of the whole game and one behind it.
        AudioServer.AddBusEffect(0, _raw.Capture, 1);
        AudioServer.AddBusEffect(0, _out.Capture);
        bool music = OS.GetCmdlineUserArgs().Contains("--music");
        Battle battle = Stage(music ? 0 : Army);
        if (music) { await ExamineMusic(battle); return; } // a part of its own
        Sounds sounds = battle.Sounds;
        await Frames(3);
        _raw.Clear();
        _out.Clear();
        int start = battle.Now.Tick, frames = 0;
        double playing = 0;
        bool struck = false;
        var watch = Stopwatch.StartNew();
        Sounds.Spent = 0;
        while (battle.Now.Tick < start + Seconds * Tide.TicksPerSecond && battle.Now.Winner < 0 && watch.Elapsed.TotalSeconds < Seconds * 1.5)
        {
            await Frames(1);
            frames++;
            _raw.Listen();
            _out.Listen();
            WatchAlarm(battle);
            playing += sounds.Places.Count(p => p.Playing);
            int age = (battle.Now.Tick - start) / Tide.TicksPerSecond;
            if (age >= 8 && !struck) { struck = true; Strike(battle, 0, "dragon-rain"); Strike(battle, 1, "orbital-hammer"); }
            // From far, then from near, then beside the fight.
            battle.LookFrom(age < 25 ? _middle : age < 35 ? _middle + new Vector2(20, 10) : _middle + new Vector2(150, 60), age < 25 ? 205 : 110, 0);
        }
        Check("the battle was played to its end, with its strikes", battle.Now.Tick >= start + Seconds * Tide.TicksPerSecond && struck);
        SoundCount tally = sounds.Tally;
        GD.Print($"     {watch.Elapsed.TotalSeconds:F0} s, {frames / watch.Elapsed.TotalSeconds:F0} pictures a second, {playing / frames:F1} sounds of the map at a time, at most {tally.Most}");
        GD.Print("     weight     asked  played  joined  no room  cut off (for one of its own kind)  quiet ends cut");
        foreach (Weight w in Enum.GetValues<Weight>().Reverse())
            GD.Print($"     {w,-8} {tally.Asked[(int)w],7} {tally.Played[(int)w],7} {tally.Joined[(int)w],7} {tally.Left[(int)w],8} {tally.Cut[(int)w],8} ({tally.Renewed[(int)w]})  {100.0 * tally.Cut[(int)w] / Math.Max(1, tally.Played[(int)w]):F0}%  {tally.Tails[(int)w]}");
        GD.Print($"     all      {tally.Asked.Sum(),7} {tally.Played.Sum(),7} {tally.Joined.Sum(),7} {tally.Left.Sum(),8} {tally.Cut.Sum(),8} ({tally.Renewed.Sum()})  {100.0 * tally.Cut.Sum() / tally.Played.Sum():F0}%  {tally.Tails.Sum()}, {tally.Upside} by one that matters less");
        GD.Print($"     time: {Sounds.Spent / Stopwatch.Frequency * 1000 / frames:F3} ms in a picture");
        GD.Print($"     before the limiter: {_raw.Said}");
        GD.Print($"     what is heard:      {_out.Said}");
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--soundfile=")) is { } file) _out.Save(file[12..]);
        Judge(battle, tally);
        await Examine(battle);
    }

    private Vector2 _middle;

    /// <summary>Two armies around the vent in the middle, as in the speed test, but with every weapon.</summary>
    /// <param name="army">Units of each side. None for the music: what it is told is made up, and a battle is decided before a busy computer has heard all of it.</param>
    private Battle Stage(int army)
    {
        Battle battle = main.StartMatch(MatchSetup.Bases(3, null, BotLevel.Easy).With("china", "usa") with { PointsToWin = 1_000_000 }, open: true);
        World world = battle.Match.World;
        foreach ((byte player, string id) in ((byte, string)[])[(0, "fusion-plant"), (0, "fusion-plant"), (0, "dragon-rain"), (1, "heat-plant"), (1, "heat-plant"), (1, "orbital-hammer")])
        {
            int kind = world.Types.Find(id), home = world.Map.Home(player, Mover.Land);
            battle.SkipTo(battle.Now.Tick);
            world.Add(kind, player, Enumerable.Range(0, world.Map.Cells).Where(c => world.CanPlace(kind, c)).MinBy(c => world.Map.Between(c, home)));
        }
        // Half high water, as in the speed test: both the sea and the land can be used.
        int tick = Tide.RisingAt + 22 * Tide.TicksPerSecond;
        battle.SkipTo(tick);
        Vector2 centre = new Vector2(world.Map.Wide, world.Map.High) / 2;
        _middle = world.Map.Vents.Select((_, v) => battle.VentPlace(v)).Select(v => new Vector2(v.X, v.Z)).MinBy(v => v.DistanceTo(centre));
        var places = new Dictionary<(Mover, byte), int>();
        for (int n = 0; n < 2 * army; n++)
        {
            byte player = (byte)(n % 2);
            string[] kinds = player == 0 ? Nato : Soviet;
            int type = world.Types.Find(kinds[n / 2 % kinds.Length]);
            Mover mover = world.Types[type].Mover;
            if (!places.TryGetValue((mover, player), out int cell))
            {
                Vector2 wanted = _middle + new Vector2(player == 0 ? -38 : 38, player == 0 ? 26 : -26);
                places[(mover, player)] = cell = Enumerable.Range(0, world.Map.Cells).Where(c => mover == Mover.Air || world.Map.CanPark(mover, c) && !world.Map.IsClosed(mover, c, tick)).MinBy(c => new Vector2(world.Map.CentreX(c) / 1000f, world.Map.CentreY(c) / 1000f).DistanceSquaredTo(wanted));
            }
            world.Add(type, player, cell, quietly: true);
        }
        int there = world.Map.CellAt((int)(_middle.X * 1000), (int)(_middle.Y * 1000));
        for (byte player = 0; player < 2; player++)
            battle.Match.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && !world.TypeOf(i).IsBuilding).Select(world.IdOf)]));
        // Nobody waits five minutes for the two weapons.
        foreach (PlayerState player in battle.Match.Players) typeof(PlayerState).GetProperty(nameof(PlayerState.Charge))!.SetValue(player, Power.FirstCharge);
        battle.SkipTo(tick + 1);
        if (battle.Match.Winner >= 0) throw new InvalidOperationException("The match was over before the battle began");
        battle.LookFrom(_middle, 205, 0);
        return battle;
    }

    private void Strike(Battle battle, byte player, string id)
    {
        World world = battle.Match.World;
        int At(float x, float z) => world.Map.CellAt((int)((_middle.X + x) * 1000), (int)((_middle.Y + z) * 1000));
        battle.Match.Give(new Command(player, OrderKind.Strike, At(-30, 10), -1, [], CellEnd: At(40, -20), Type: world.Types.Find(id)));
    }

    /// <summary>What a place in the chain of sound hears: how loud it is for people, and how high it goes.</summary>
    internal sealed class Ear
    {
        public readonly AudioEffectCapture Capture = new() { BufferLength = 4 };
        public readonly List<Vector2> Heard = [];

        private long _lost;
        public void Clear() { Capture.ClearBuffer(); Heard.Clear(); _lost = Capture.GetDiscardedFrames(); }
        /// <summary>Samples that came while there was no room for them.</summary>
        public long Lost => Capture.GetDiscardedFrames() - _lost;
        public void Listen() { if (Capture.GetFramesAvailable() is > 0 and var ready) Heard.AddRange(Capture.GetBuffer(ready)); }
        public float Peak => Heard.Count == 0 ? 0 : Heard.Max(s => Math.Max(Math.Abs(s.X), Math.Abs(s.Y)));

        /// <summary>Loudness in LUFS (ITU-R BS.1770) of each 0.4 s, four times in that.</summary>
        public List<double> Moments()
        {
            double rate = AudioServer.GetMixRate();
            // The two filters of the standard, worked out for this rate: a shelf for the head, and a high-pass.
            double k = Math.Tan(Math.PI * 1681.974450955533 / rate), q = 0.7071752369554196, vh = Math.Pow(10, 3.999843853973347 / 20), vb = Math.Pow(vh, 0.4996667741545416), a0 = 1 + k / q + k * k;
            double[] shelf = [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0];
            (k, q) = (Math.Tan(Math.PI * 38.13547087602444 / rate), 0.5003270373238773);
            a0 = 1 + k / q + k * k;
            double[] low = [1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0];
            int step = (int)(rate / 10);
            var parts = new List<double>();
            var state = new double[8];
            double sum = 0;
            static double Pass(double[] f, double x, double[] s, int at) { double y = f[0] * x + s[at]; s[at] = f[1] * x - f[3] * y + s[at + 1]; s[at + 1] = f[2] * x - f[4] * y; return y; }
            for (int n = 0; n < Heard.Count; n++)
            {
                double l = Pass(low, Pass(shelf, Heard[n].X, state, 0), state, 2), r = Pass(low, Pass(shelf, Heard[n].Y, state, 4), state, 6);
                sum += l * l + r * r;
                if ((n + 1) % step == 0) { parts.Add(sum / step); sum = 0; }
            }
            return [.. Enumerable.Range(0, Math.Max(0, parts.Count - 3)).Select(n => -0.691 + 10 * Math.Log10(parts.Skip(n).Take(4).Average() + 1e-12))];
        }

        public double Loudness()
        {
            List<double> all = [.. Moments().Where(m => m > -70)];
            if (all.Count == 0) return -99;
            double Mean(IEnumerable<double> of) => 10 * Math.Log10(of.Average(m => Math.Pow(10, m / 10)));
            double gate = Mean(all) - 10;
            return Mean(all.Where(m => m > gate));
        }

        public string Said => $"{Loudness():F1} LUFS, loudest 0.4 s {Moments().DefaultIfEmpty(-99).Max():F1}, peak {Mathf.LinearToDb(Peak):F1} dB, {Heard.Count(s => Math.Max(Math.Abs(s.X), Math.Abs(s.Y)) >= 1)} samples above 0 dB, {Heard.Count / AudioServer.GetMixRate():F0} s, lost {Lost}";

        public void Save(string file)
        {
            var data = new byte[Heard.Count * 4];
            for (int n = 0; n < Heard.Count; n++)
            {
                BitConverter.TryWriteBytes(data.AsSpan(n * 4), (short)(Math.Clamp(Heard[n].X, -1, 1) * 32767));
                BitConverter.TryWriteBytes(data.AsSpan(n * 4 + 2), (short)(Math.Clamp(Heard[n].Y, -1, 1) * 32767));
            }
            new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, Stereo = true, MixRate = (int)AudioServer.GetMixRate(), Data = data }.SaveToWav(file);
        }
    }
}
