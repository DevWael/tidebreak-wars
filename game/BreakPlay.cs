using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Now = TidebreakWars.Together.Stage;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, for tools/breaker.py --game: the whole game in a match together, with the same words as src/TogetherTest, and what its person sees every second.
///   --break-play=host:PORT or join:IP:PORT, --name, --people, --computers, --ticks, --speed, --seed, --longest, --out, --do, --again, --key
/// </summary>
internal sealed partial class BreakPlay(Main main, string how) : Node
{
    private Session _session = null!;
    private readonly string[] _parts = how.Split(':');
    private (int Tick, string What)[] _steps = [];
    private readonly List<string> _prints = [];
    private int _step, _round;
    private double _told, _wished, _stopped;
    private bool _paced, _asked, _returns;
    private Battle? _battle;
    private static string Text(string name, string usual) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? usual;
    private static int Number(string name, int usual) => int.Parse(Text(name, $"{usual}"));
    private static void Say(string what) => GD.Print($"{Time.GetTicksMsec()} {what}"); // no text

    public override void _Ready()
    {
        // Computers lead the armies of the persons, or hands that do nonsense.
        Main.Robots = Text("monkey", "") == ""; // no text
        if (!Main.Robots) AddChild(new Monkey(main, Number("monkey", 1) + (_parts[0] == "host" ? 0 : 500))); // no text
        _steps = [.. Text("do", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(':')).Select(s => (int.Parse(s[0]), s[1]))];
        Passport me = Passport.New(Text("name", _parts[0]));
        if (Text("key", "") is { Length: > 0 } key) me = me with { Key = ulong.Parse(key) };
        ulong? rules = OS.GetCmdlineUserArgs().Contains("--stranger") ? 1 : null;
        if (_parts[0] == "host")
        {
            int people = Number("people", 2), computers = Number("computers", 2);
            var frame = new MatchSetup(0, [], Map: "Storm Coast", Mode: MatchMode.Bases, StartMoney: 6000, Sea: SeaSpeed.Slow, Landmarks: true, Boons: true, Giants: true); // no text
            Chair[] chairs = [.. Enumerable.Range(0, Math.Max(4, MapFile.PlacesOf(frame.Map))).Select(n => new Chair(n < people ? ChairKind.Open : n < people + computers ? ChairKind.Computer : ChairKind.Closed, n % 2, Level: BotLevel.Hard))];
            _session = Session.Host(new UdpCarrier(int.Parse(_parts[1])), me, new Table(frame, chairs), version: Main.Version, rules: rules);
        }
        else _session = Session.Join(new UdpCarrier(), new IPEndPoint(IPAddress.Parse(_parts[1]), int.Parse(_parts[2])), me, version: Main.Version, rules: rules);
        (_session.Lands, _session.Keeps) = (CoastWork.PrintOf, []);
    }

    // What stands on the screen: a page, a card over the battle, or the battle alone.
    private string Seen()
    {
        string page = main.ScreenName;
        if (page == "" && main.Hud?.Part<FriendsPanel>().Shown is { } card) page = $"card:{card.Icon}:{card.Player}"; // no text
        return page == "" ? "battle" : page; // no text
    }

    private Now _stage = Now.Knocking;
    private string _seen = "";

    public override void _Process(double delta)
    {
        Battle? battle = main.BattleTogether;
        // He has gone back to his friends: the match has a new session.
        if (main.Friends is { } now && now != _session) { (_session, _paced) = (now, true); _session.Keeps ??= []; Say("is back with the others"); } // no text
        if (_session.Stage is Now.Knocking or Now.Table && main.Friends == null) _session.Look();
        if (_session.Stage != _stage) Say($"stage {_stage = _session.Stage}{(_stage == Now.Refused ? $" {_session.Refusal} {_session.OtherVersion}" : "")}"); // no text
        if (Seen() is var seen && seen != _seen) Say($"sees {_seen = seen}"); // no text
        if (battle != null && battle != _battle) _battle = battle;
        if ((_told += delta) >= 1)
        {
            _told = 0;
            Say($"tick {battle?.Now.Tick ?? -1} {(_session.IsHost ? "host" : "guest")} here {_session.Persons.Count(p => p.Presence is Presence.Here or Presence.Slow)} awaited {_session.Awaited.Count()} paused {_session.PausedBy} speed {_session.Percent} sees {Seen()} led {battle?.IsLed == true}"); // no text
        }
        if (_session.Stage == Now.Refused && main.Friends == null || Time.GetTicksMsec() > (ulong)Number("longest", 300) * 1000) { End(); return; }
        if (_session.Stage == Now.Table)
        {
            if (_asked)
            {
                _asked = _paced = false;
                _round++;
                _step = 0;
                Say($"round {_round}"); // no text
            }
            if (_session.IsHost) { if (_session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) _session.Start((ulong)(Number("seed", 1) + _round)); }
            else if ((_wished += delta) > 0.5 && !_session.Table!.Chairs[_session.Chair].Ready) { _wished = 0; _session.Wish(_session.Table!.Chairs[_session.Chair] with { Ready = true }); }
        }
        if (_session.Stage is Now.Loading or Now.Playing && main.Friends == null && _round == 0 && battle == null && !main.Loads && _session.Stage == Now.Loading) main.RunForPictures(_session);
        if (battle?.Together == null) return;
        if (_returns && main.Hud?.Part<FriendsPanel>().WayBack is { } way) { _returns = false; Say("takes the key back"); Click(main.Hud!.Part<FriendsPanel>().GetGlobalTransformWithCanvas() * way.GetCenter()); } // no text
        if (_session.IsHost && !_paced && _session.Stage == Now.Playing) { _paced = true; _session.SetPace(Number("speed", 1) * 100, false); }
        for (; _step < _steps.Length && battle.Now.Tick >= _steps[_step].Tick; _step++)
        {
            Say($"does {_steps[_step].What} at {battle.Now.Tick}"); // no text
            switch (_steps[_step].What.Split('='))
            {
                case ["pause"]: _session.SetPace(_session.Percent, true); break; // no text
                case ["go"]: _session.SetPace(_session.Percent, false); break; // no text
                case ["go", var after]: GetTree().CreateTimer(after.ToInt() / 1000.0).Timeout += () => _session.SetPace(_session.Percent, false); break; // no text
                case ["speed", var percent]: _session.SetPace(int.Parse(percent), _session.PausedBy >= 0); break; // no text
                case ["reunite"]: _returns = true; break; // no text
                case ["leave"]: End(); return; // no text
                case ["close"]: main.Notification((int)Node.NotificationWMCloseRequest); return; // no text
                case ["close", var after]: GetTree().CreateTimer(after.ToInt() / 1000.0).Timeout += () => { Say("wishes to close"); main.Notification((int)Node.NotificationWMCloseRequest); }; break; // no text
                case ["key", var name]: Press(Enum.Parse<Key>(name)); break; // no text
            }
        }
        // Whoever presses anything stops the match for all now and then, or makes it very slow.
        if (!Main.Robots && _session.IsHost && (_session.PausedBy >= 0 || _session.Percent != Number("speed", 1) * 100) && (_stopped += delta) > 2) { _stopped = 0; _session.SetPace(Number("speed", 1) * 100, false); }
        if (battle.Now.Tick >= Number("ticks", 2400)) End();
    }

    private static void Press(Key key) { foreach (bool down in (bool[])[true, false]) Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }); }

    private void Click(Vector2 at)
    {
        at = GetViewport().GetScreenTransform() * at;
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        foreach (bool down in (bool[])[true, false]) Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = down });
    }

    private bool _ends;
    private async void End()
    {
        if (_ends) return;
        _ends = true;
        SetProcess(false);
        if (_battle is { } battle && IsInstanceValid(battle))
        {
            // The rules may still be at a tick: the prints of the referee are the ones that nobody touches any more.
            foreach ((int tick, ulong print) in _session.Keeps!) _prints.Add($"{_round} {tick} {print:x16}"); // no text
            Say($"{Text("name", "")}: player {_session.Player}, {battle.Now.Tick} ticks, winner {battle.Now.Winner}, print of {_prints.Count} moments, delay of an order {_session.Delay:F0} ms, sees {Seen()}"); // no text
        }
        if (Text("out", "") is { Length: > 0 } file) File.WriteAllLines(file, _prints.Concat(_session.Log.Select(l => "# " + l)));
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        Beside.Quit(GetTree());
    }
}
