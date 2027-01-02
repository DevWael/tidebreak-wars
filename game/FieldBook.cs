using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The field orders of this player: the three that lie on the table, those that he keeps, and how the last ones went. New ones are made beside the menu,
/// on a thread behind everything else, and each is played by the pilot before it is shown. In a battle that work rests.
/// </summary>
public static class FieldBook
{
    private const string File = "user://orders.cfg", Main = "main", Won = "won", Long = "long"; // no text
    public const int MostKept = 4;

    private static ConfigFile? _file;
    private static ConfigFile Kept { get { if (_file == null) { _file = new ConfigFile(); _file.LoadWhole(File); if (_file.GetValue(Main, "version", FieldOrder.Version).AsInt32() != FieldOrder.Version) Forget(); } return _file; } }

    // The thread reads these and the game writes them, always under the lock.
    private static readonly object _door = new();
    private static readonly int[] _offers = [-1, -1, -1];
    private static readonly Dictionary<int, int> _seconds = [];
    private static List<OrderPast>? _past;
    private static List<int> _keeps = [];
    private static int _asked = -1;
    private static bool _works, _rests = true, _dirty;
    private static int _round;

    /// <summary>What a number that somebody typed turned out to be.</summary>
    public enum Answer { None, Plays, Good, Bad }
    public static Answer Asked { get; private set; }

    private static List<OrderPast> Past { get { if (_past == null) Load(); return _past!; } }

    private static void Load()
    {
        lock (_door)
        {
            _past = [];
            foreach (int line in Kept.GetValue(Main, "past", Array.Empty<int>()).AsInt32Array()) _past.Add(new(line / 4, (line & 1) != 0, (line & 2) != 0));
            int[] offers = Kept.GetValue(Main, "offers", Array.Empty<int>()).AsInt32Array();
            for (int n = 0; n < _offers.Length; n++) _offers[n] = n < offers.Length ? offers[n] : -1;
            _keeps = [.. Kept.GetValue(Main, "kept", Array.Empty<int>()).AsInt32Array()];
            if (Kept.HasSection(Long)) foreach (string number in Kept.GetSectionKeys(Long)) _seconds[int.Parse(number)] = Kept.GetValue(Long, number).AsInt32();
        }
    }

    // Numbers of another version mean other orders. What was won stays.
    private static void Forget()
    {
        foreach (string key in (ReadOnlySpan<string>)["offers", "kept", "past"]) _file!.SetValue(Main, key, Array.Empty<int>()); // no text
        if (_file!.HasSection(Long)) _file.EraseSection(Long);
    }

    private static void Write()
    {
        lock (_door)
        {
            Kept.SetValue(Main, "version", FieldOrder.Version); // no text
            // 8 digits and two bits are less than the largest number of 32 bits.
            Kept.SetValue(Main, "past", Past.Select(p => p.Number * 4 + (p.Won ? 1 : 0) + (p.Easy ? 2 : 0)).ToArray()); // no text
            Kept.SetValue(Main, "offers", _offers.ToArray()); // no text
            Kept.SetValue(Main, "kept", _keeps.ToArray()); // no text
            if (Kept.HasSection(Long)) Kept.EraseSection(Long);
            foreach (int number in _offers.Concat(_keeps).Where(_seconds.ContainsKey)) Kept.SetValue(Long, $"{number}", _seconds[number]); // no text
            _dirty = false;
        }
        Kept.SaveWhole(File, true);
    }

    /// <summary>The order on a place of the table, or null while it is being made.</summary>
    public static MissionPlan? Offer(int slot) { _ = Past; lock (_door) return _offers[slot] < 0 ? null : FieldOrder.Find(_offers[slot]); }

    /// <summary>How many minutes the pilot needed, or 0.</summary>
    public static int MinutesOf(MissionPlan plan) { lock (_door) return _seconds.TryGetValue(plan.Order!.Number, out int seconds) ? Math.Max(3, (seconds + 45) / 60) : 0; }

    public static MissionPlan[] Keeps { get { _ = Past; lock (_door) return [.. _keeps.Select(n => FieldOrder.Find(n)).OfType<MissionPlan>()]; } }
    public static bool IsKept(MissionPlan plan) { lock (_door) return _keeps.Contains(plan.Order!.Number); }

    public static void Turn(MissionPlan plan)
    {
        lock (_door)
        {
            int number = plan.Order!.Number;
            if (!_keeps.Remove(number)) { _keeps.Insert(0, number); while (_keeps.Count > MostKept) _keeps.RemoveAt(_keeps.Count - 1); }
        }
        Write();
    }

    /// <summary>Somebody has typed a number: the pilot plays it too, and then it is kept.</summary>
    public static void Ask(int number)
    {
        lock (_door)
        {
            if (_keeps.Contains(number)) { Asked = Answer.Good; return; }
            (_asked, Asked) = (number, Answer.Plays);
        }
        Work();
    }

    /// <summary>How many orders were won, in all or of one situation.</summary>
    public static int WonOf(string? situation = null) => !Kept.HasSection(Won) ? 0 : situation != null ? Kept.GetValue(Won, situation, 0).AsInt32() : Kept.GetSectionKeys(Won).Sum(k => Kept.GetValue(Won, k).AsInt32());

    /// <summary>After an order: three new ones, that know of it.</summary>
    public static void Keep(Battle battle)
    {
        if (battle is not { Replay: null, Mission.Order: { } order } || battle.Match.Setup.Players[Battle.Player].Computer != null || battle.Now.Winner < 0) return;
        bool won = battle.Now.Winner == battle.Side;
        World world = battle.Match.World;
        int lost = world.LostInBattle[0] + world.LostToWater[0], left = Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == Battle.Player && world.Kind[i] != Mover.Fixed);
        lock (_door)
        {
            Past.Add(new(order.Number, won, won && lost * 3 < left));
            while (Past.Count > OrderDesk.Remembers) Past.RemoveAt(0);
            _keeps.Remove(order.Number);
            Array.Fill(_offers, -1);
            _round++;
        }
        if (won) Kept.SetValue(Won, order.Situation, WonOf(order.Situation) + 1);
        Write();
        Work();
    }

    // ---- Beside the menu ----

    /// <summary>A battle begins: everything for it.</summary>
    public static void Rest() => _rests = true;

    /// <summary>In the menu: makes what is missing on the table.</summary>
    public static void Work()
    {
        _ = Past;
        _rests = false;
        lock (_door)
        {
            if (_works || _asked < 0 && !_offers.Contains(-1)) return;
            _works = true;
        }
        int begin = OrderDesk.HardOf(Campaign.Level);
        Beside.Slowly("field orders", () => // no text
        {
            try { while (!_rests && Next(begin)) { } }
            finally { lock (_door) _works = false; }
        });
    }

    private static bool Next(int begin)
    {
        int slot, asked, round;
        OrderPast[] past;
        int[] others;
        lock (_door) (slot, asked, round, past, others) = (Array.IndexOf(_offers, -1), _asked, _round, [.. Past], [.. _offers.Where(n => n >= 0), .. _keeps]);
        bool Goes() => !_rests && _round == round && _asked == asked;
        if (asked >= 0)
        {
            MissionPlan plan = FieldOrder.Find(asked)!;
            OrderTrial trial = OrderTrial.Play(plan, each: () => !_rests && _asked == asked);
            lock (_door)
            {
                if (_asked != asked || trial.Seconds == 0) return true;
                bool good = OrderDesk.IsGood(trial);
                (_asked, Asked) = (-1, good ? Answer.Good : Answer.Bad);
                if (!good) return true;
                _seconds[asked] = trial.Seconds;
                _keeps.Insert(0, asked);
                while (_keeps.Count > MostKept) _keeps.RemoveAt(_keeps.Count - 1);
                _dirty = true;
            }
            return true;
        }
        if (slot < 0) return false;
        foreach (int number in OrderDesk.For(slot, past, begin, others, (ulong)Time.GetTicksUsec() + 1))
        {
            OrderTrial trial = OrderTrial.Play(FieldOrder.Find(number)!, each: Goes);
            if (!Goes()) return true;
            if (!OrderDesk.IsGood(trial)) continue;
            lock (_door)
            {
                if (_round != round) return true;
                (_offers[slot], _seconds[number], _dirty) = (number, trial.Seconds, true);
            }
            return true;
        }
        return true;
    }

    /// <summary>In the menu, each frame: what the thread has found is written down here, because files belong to the game.</summary>
    public static void Follow() { if (_dirty) Write(); }

    /// <summary>For tests and pictures: these lie there, and nothing is written or made.</summary>
    internal static void Pretend(int[] offers, int[] kept, int[] seconds, (string Situation, int Times)[] won)
    {
        lock (_door)
        {
            _file = new ConfigFile();
            _past = [];
            offers.CopyTo(_offers, 0);
            _keeps = [.. kept];
            for (int n = 0; n < seconds.Length; n++) _seconds[offers.Concat(kept).ElementAt(n)] = seconds[n];
            foreach ((string situation, int times) in won) _file.SetValue(Won, situation, times);
            (_asked, Asked) = (-1, Answer.None);
        }
    }
}
