using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What has to be right, whatever the battle was like.
public partial class SoundTest
{
    private void Judge(Battle battle, SoundCount tally)
    {
        int Of(int[] counts, params Weight[] weights) => weights.Sum(w => counts[(int)w]);
        Weight[] great = [Weight.Warning, Weight.Own, Weight.Big];
        Check("no sound was cut off by one that matters less", tally.Upside == 0, $"{tally.Upside}");
        Check("no warning, no answer and no big weapon had to give way", Of(tally.Cut, great) == Of(tally.Renewed, great) && Of(tally.Left, great) == 0, $"{Of(tally.Cut, great) - Of(tally.Renewed, great)} cut, {Of(tally.Left, great)} without room");
        Check("not more play at once than there is room for", tally.Most <= Mixer.Room, $"{tally.Most}");
        Check("the sum is not clipped", _out.Peak < Mathf.DbToLinear(-0.4f), $"{Mathf.LinearToDb(_out.Peak):F1} dB");
        Check("the battle is as loud as a battle, and not louder", _out.Loudness() is > -20 and < -13, $"{_out.Loudness():F1} LUFS");
        Check("the alarm sounds exactly as long as a strike is on its way", _alarmWrong <= 3 && _alarmed > 300, $"{_alarmWrong} of {_alarmed} pictures wrong");
        double each = (double)Sounds.Spent / System.Diagnostics.Stopwatch.Frequency * 1000 / Math.Max(1, _pictures);
        Check("the sounds cost less than a tenth of a millisecond in a picture", each < 0.1, $"{each:F3} ms");
    }

    private int _alarmWrong, _alarmed, _pictures;

    /// <summary>Call it in every picture.</summary>
    private void WatchAlarm(Battle battle)
    {
        _pictures++;
        bool due = battle.Now.Strikes.Any(s => s.Done == 0 && battle.Now.Tick < s.Start + s.Power.Warning);
        if (due) _alarmed++;
        if (due && !battle.Sounds.AlarmPlaying) _alarmWrong++;
    }

    private async Task Examine(Battle battle)
    {
        Sounds sounds = battle.Sounds;
        battle.Paused = true;
        await Frames(2);
        sounds.Voices.ProcessMode = ProcessModeEnum.Disabled;
        await Until(() => !sounds.Mixer.Playing.Any(), 8); // the battle fades away

        // A weapon fires at least this often, with its ability and all. What it sounds like must be able to begin as often.
        var silent = new List<string>();
        foreach (UnitType type in battle.Match.World.Types.All)
            foreach (Weapon gun in type.Guns)
            {
                int faster = type.Ability == Ability.None ? 100 : Math.Min(100, type.Ability.Reload), tick = 1000 / Tide.TicksPerSecond;
                string name = sounds.ShotOf(gun);
                int gap = sounds.GapOf(name);
                if (gap >= gun.Reload * tick * faster / 100) silent.Add($"{type.Id} {gun.Id} fires every {gun.Reload * tick * faster / 100} ms, {name} waits {gap}");
                if (gun.Volley > 1 && gap >= 2 * gun.Spacing * tick) silent.Add($"a volley of {gun.Id}: {name} waits {gap}");
            }
        Check("every weapon is heard each time it fires", silent.Count == 0, string.Join("; ", silent));

        string[] starts = [.. Power.All.Select(sounds.LaunchOf)];
        Check("every weapon of mass destruction is heard when it is launched", starts.All(sounds.Has), string.Join(", ", starts));
        Check("the ten of the countries do not sound like each other", Power.All.Where(p => p.Works != Works.Hits || p.Aim == Aim.Line || p.Health > 0).Select(sounds.LaunchOf).Distinct().Count() == 8);

        // The laser, four times a second for three seconds.
        int before = sounds.Tally.Played.Sum();
        Vector3 here = new(_middle.X, 4, _middle.Y);
        battle.LookFrom(_middle, 205, 0);
        for (int n = 0; n < 12; n++) { sounds.PlayAt("laser", here); await Wait(0.25); }
        Check("a laser is heard with every shot", sounds.Tally.Played.Sum() - before == 12, $"{sounds.Tally.Played.Sum() - before} of 12");

        // From here on only the test asks for sounds.
        sounds.ProcessMode = ProcessModeEnum.Always;
        battle.ProcessMode = ProcessModeEnum.Disabled;
        sounds.Voices.ProcessMode = ProcessModeEnum.Disabled;

        // The alarm goes on after its end.
        for (int n = 0; n < 3; n++) { sounds.Alarm(true, false, 1 / 60f); await Frames(1); }
        AudioStreamPlayer alarm = sounds.GetChildren().OfType<AudioStreamPlayer>().Single(p => p.Playing && p.Stream.ResourcePath.Contains("alarm"));
        double length = alarm.Stream.GetLength(), lowest = 0;
        alarm.Seek((float)length - 3);
        _out.Clear();
        for (int n = 0; n < 210; n++) { sounds.Alarm(true, false, 1 / 60f); await Frames(1); }
        _out.Listen();
        lowest = _out.Moments().Skip(3).Min() - _out.Moments().Skip(3).Max();
        Check("the alarm goes on for as long as it has to, without a hole", sounds.AlarmPlaying && !alarm.Playing | alarm.VolumeDb < -60 && lowest > -8, $"a file of {length:F1} s, quietest and loudest moment {lowest:F1} dB apart");
        for (int n = 0; n < 60; n++) { sounds.Alarm(false, false, 1 / 60f); await Frames(1); }
        Check("and ends with the hit", !sounds.AlarmPlaying);
        sounds.Hush(1); // no sea and no music for the rest

        // Room for 32: soft tones everywhere, then something that matters more, and something that matters less.
        await Until(() => !sounds.Mixer.Playing.Any(), 5);
        AudioStream[] tone = [Tone(196, 6)], silence = [Tone(196, 2)];
        void Ask(string name, AudioStream[] clips, Weight weight, int n) => sounds.Mixer.Ask(name, clips, here + new Vector3(n % 8 * 6 - 24, 0, n / 8 * 6 - 12), clips == silence ? -75 : -24, weight, 0.04, false);
        int[] cut = [], left = [];
        double calm = 0, steal = 0;
        bool whole = false;
        // Nothing but these tones may be in the recording: one other sound that begins bends sharper than all of them.
        Alone(true);
        // When the machine stands still for seconds, the tones end meanwhile, or the recording is full and a piece is missing,
        // which sounds like a click. That says nothing about the game, so it is done again. Of whole recordings two of three count: the
        // engine itself lets out a blip of 64 samples about once in 70 times on a very busy machine when some sound ends (it dies
        // away by 0.94 in each sample, as the engine ends a sound), too quiet for anybody to hear. A sound that this game cuts off without fading clicks every time.
        int clicks = 0, clean = 0;
        for (int turn = 0; turn < 7; turn++)
        {
            await Until(() => !sounds.Mixer.Playing.Any(), 10);
            ulong began = Time.GetTicksMsec();
            for (int n = 0; n < Mixer.Room; n++) Ask($"tone{n}", tone, Weight.Near, n);
            await Wait(1);
            (cut, left) = ([.. sounds.Tally.Cut], [.. sounds.Tally.Left]);
            _out.Clear();
            await Wait(0.8);
            _out.Listen();
            calm = Bend();
            long lost = _out.Lost;
            _out.Clear();
            for (int n = 0; n < 5; n++) { Ask($"great{n}", silence, Weight.Big, n); await Wait(0.15); }
            _out.Listen();
            steal = Bend();
            lost += _out.Lost;
            double took = (Time.GetTicksMsec() - began) / 1000.0;
            if (steal > calm * 2.5)
            {
                // Where it is, so that somebody can listen to it.
                int[] sharp = [.. Enumerable.Range(2, Math.Max(0, _out.Heard.Count - 2)).Where(n => Math.Abs(_out.Heard[n].X - 2 * _out.Heard[n - 1].X + _out.Heard[n - 2].X) > calm * 2.5)];
                GD.Print($"     a click at {string.Join(", ", sharp.Take(20))} of {_out.Heard.Count} samples, {took:F2} s for 2.6: click.wav in the folder of the game");
                _out.Save(OS.GetUserDataDir() + "/click.wav");
            }
            if (whole = lost == 0 && took < 5) // the tones last 5.8 s at least
            {
                if (steal > calm * 2.5) clicks++;
                else clean++;
                if (clicks == 2 || clean == 2 || clean == 1 && clicks == 0) break;
                continue;
            }
            GD.Print($"     the machine stood still: {took:F1} s instead of 2.6, {lost} samples missing. Once more");
        }
        Check("what matters more gets its place at once", sounds.Mixer.Playing.Count(p => p.Weight == Weight.Big) == 5 && sounds.Tally.Cut[(int)Weight.Near] - cut[(int)Weight.Near] == 5);
        Check("a sound that is cut off does not click", whole && calm > 0 && clean > clicks, $"{steal / calm:F2} times the sharpest bend of the tones themselves, {clicks} of {clicks + clean} with a click{(whole ? "" : ", but no recording was whole")}");
        for (int n = 0; n < 5; n++) Ask($"small{n}", silence, Weight.Small, n);
        await Frames(2);
        Check("what matters less waits outside", sounds.Tally.Left[(int)Weight.Small] - left[(int)Weight.Small] == 5 && sounds.Mixer.Playing.Count() == Mixer.Room, $"{sounds.Mixer.Playing.Count()}");

        // The same ear does hear a click: one tone that breaks off in the middle of its file, at the height of a wave.
        _out.Clear();
        Ask("broken", [Tone(196, 1, 58.25f / 196)], Weight.Big, 6);
        // On a busy machine the sound comes later than the picture, so it listens until it has been there.
        double broken = 0;
        for (int n = 0; n < 6 && broken <= calm * 2.5; n++) { await Wait(0.6); _out.Listen(); broken = Bend(); }
        Check("and a click would be heard", broken > calm * 2.5, $"{broken / calm:F0} times");
        Alone(false);

        // Files may be missing. Then the next best is heard, or nothing, and the game goes on.
        Check("there is a file for every sound", SoundTable.Rows.All(r => sounds.Has(r.Name)));
        // What is packed cannot be read, so a list says how long it is heard: tools/sounds/smaller.py.
        string[] unknown = [.. Sounds.ShortOnes.Where(f => !Mixer.Knows(Ahead.Load<AudioStream>(f)))];
        Check("of every short sound it is known how long it is heard", unknown.Length == 0, unknown.Length == 0 ? $"{Sounds.ShortOnes.Count()}" : string.Join(", ", unknown));
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--before=")) is { } plain)
        {
            // The plain files from before, read as the game always did it.
            string[] files = [.. System.IO.Directory.GetFiles(plain[9..], "*.wav").Order()];
            string[] other = [.. files.Where(f => Math.Abs(Mixer.HeardFor(AudioStreamWav.LoadFromFile(f)) - Mixer.HeardFor(Sounds.Load(f.GetFile().GetBaseName()))) > 0.00001).Select(f => f.GetFile())];
            Check("each short sound is heard as long as the plain file from before", files.Length > 0 && other.Length == 0, other.Length == 0 ? $"{files.Length} files" : string.Join(", ", other));
        }
        Sounds.Hide(f => f.StartsWith("rocket") || f.StartsWith("flame") || f.StartsWith("launch_") || f == "surf");
        var poor = new Sounds();
        AddChild(poor);
        await Frames(2);
        foreach (SoundRow row in SoundTable.Rows) { poor.Play(row.Name); poor.PlayAt(row.Name, here); }
        await Frames(2);
        Check("missing files do not stop the game", poor.Has("rocket") && !poor.Has("flame") && poor.LaunchOf(Power.All[1]) == "launch" && poor.Tally.Played.Sum() > 20);
        poor.QueueFree();

        // A strike among ordinary explosions.
        await Until(() => !sounds.Mixer.Playing.Any(), 8);
        sounds.PlayAt("blast", here);
        await Frames(2);
        sounds.PlayAt("blast", here, Weight.Big);
        await Frames(2);
        Check("a great blast that joins a small one still matters most", sounds.Mixer.Playing.Count() == 1 && sounds.Mixer.Playing.Single().Weight == Weight.Big);
        for (int n = 0; n < 10; n++) { await Wait(0.1); sounds.PlayAt("blast", here); }
        Check("not more than four equal ones play at one place, whatever they matter", sounds.Mixer.Playing.Count() <= 4, $"{sounds.Mixer.Playing.Count()}");
        for (int n = 0; n < 3; n++) { sounds.Play("nuke"); await Wait(0.15); }
        foreach (SoundRow row in SoundTable.Rows.Where(r => r.Gap == 0 && r.Weight is Weight.Own or Weight.Warning)) for (int n = 0; n < 3; n++) { sounds.Play(row.Name); await Wait(0.11); }
        int nukes = sounds.GetChildren().OfType<AudioStreamPlayer>().Count(p => p.Playing && p.Stream.ResourcePath.Contains("nuke"));
        Check("no alert and no click cuts off a great blast", nukes == 3, $"{nukes} of 3");
        int alerts = sounds.Tally.Played[(int)Weight.Warning];
        for (int n = 0; n < 8; n++) sounds.Play("taken");
        Check("eight alerts in one moment are one", sounds.Tally.Played[(int)Weight.Warning] - alerts <= 1);

        // Forty equal ones at one place are one sound, only louder.
        int played = sounds.Tally.Played.Sum(), joined = sounds.Tally.Joined.Sum();
        for (int n = 0; n < 40; n++) sounds.Mixer.Ask("many", silence, here + new Vector3(n % 5, 0, n / 5), -75, Weight.Big, 0.04, false);
        await Frames(2);
        Check("forty equal ones at one place become one", sounds.Tally.Played.Sum() - played == 1 && sounds.Tally.Joined.Sum() - joined == 39);
    }

    /// <summary>Only the sounds of the map are heard, or everything again.</summary>
    private static void Alone(bool on)
    {
        foreach (string other in (string[])["Music", "Voices", "Ambience", "Commanders"]) AudioServer.SetBusMute(AudioServer.GetBusIndex(other), on); // no text
    }

    /// <summary>The sharpest bend in what was heard. A tone that stops at once bends about 35 times sharper than it does by itself.</summary>
    private double Bend()
    {
        double most = 0;
        for (int n = 2; n < _out.Heard.Count; n++) most = Math.Max(most, Math.Abs(_out.Heard[n].X - 2 * _out.Heard[n - 1].X + _out.Heard[n - 2].X));
        return most;
    }

    private static AudioStreamWav Tone(float pitch, float seconds, float breaks = 99)
    {
        const int rate = 44100;
        var data = new byte[(int)(rate * seconds) * 2];
        for (int n = 0; n < data.Length / 2; n++)
            BitConverter.TryWriteBytes(data.AsSpan(n * 2), (short)(20000 * Math.Min(1, n / 4000.0) * Math.Min(1, (data.Length / 2 - n) / 4000.0) * (n < breaks * rate ? 1 : 0) * Math.Sin(Math.Tau * pitch * n / rate)));
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = data };
    }

    private async Task Wait(double time) => await ToSignal(GetTree().CreateTimer(time), SceneTreeTimer.SignalName.Timeout);
    private async Task Until(Func<bool> done, double most) { for (int n = 0; n < most * 60 && !done(); n++) await Frames(1); }
}
