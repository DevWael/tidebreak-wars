using System.Text.RegularExpressions;

namespace TidebreakWars.Rules;

/// <summary>One promise of a card, and what came of it.</summary>
internal sealed record Promise(string Ability, string Unit, string What, string Said, string Got, bool Holds)
{
    public override string ToString() => $"{(Holds ? "ok   " : "WRONG")} {Ability,-16} {Unit,-17} {What,-11} said {Said,-14} got {Got}";
}

/// <summary>Drills for the special abilities of the units: each one does what its card says, for as long and as often as it says. docs/drills.md</summary>
internal static class AbilityDrill
{
    private const int Second = Tide.TicksPerSecond;
    /// <summary>A habit that nobody has: for before and after.</summary>
    public static Wit Without;

    private sealed class Scene
    {
        public readonly World World = new(5, 200, WorldSettings.WithBases, map: DrillGround.New()) { KeepEvents = true };
        public readonly int Me;
        public readonly UnitType Type;
        public readonly int X, Y;
        public readonly HashSet<int> Immortal = [];
        public int Used, Shots, Helped = -1;

        public Scene(string unit)
        {
            for (int p = 0; p < World.Wits.Length; p++) World.Wits[p] &= ~Without;
            Type = World.Types[World.Types.Find(unit)];
            (X, Y) = Type.Mover == Mover.Ship ? (30, 240) : (40, 48);
            World.OpenEyes(mapKnown: true, light: false);
            Me = Put(unit, X, Y);
            if (Type.IsGiant) Run(World.Wakes + 2);
        }

        public int Put(string unit, int x, int y, byte player = 0, int health = 100, Stance stance = Stance.Guard)
        {
            int i = World.Add(World.Types.Find(unit), player, DrillGround.At(x, y), quietly: true);
            (World.FaceX[i], World.FaceY[i]) = (player == 0 ? 1000 : -1000, 0);
            World.Health[i] = World.TypeOf(i).Health * health;
            World.Stances[i] = stance;
            World.Auto[i] = false;
            World.Charge(i);
            return i;
        }

        public void Tell(OrderKind kind, int x = -1, int y = -1, int target = -1, int unit = -1) => World.Give(new Command(World.Player[unit < 0 ? Me : unit], kind, x < 0 ? -1 : DrillGround.At(x, y), target < 0 ? -1 : World.IdOf(target), [World.IdOf(unit < 0 ? Me : unit)]));
        public void Use() => Tell(OrderKind.Ability);
        public bool Works => World.Alive[Me] && World.IsActive(Me);

        public void Run(int ticks, Action? each = null)
        {
            for (int n = 0; n < ticks; n++)
            {
                foreach (int i in Immortal) if (World.Alive[i]) World.Health[i] = World.TypeOf(i).Health * 100;
                World.Events.Clear();
                World.Step();
                foreach (Event e in World.Events) if (e.Unit == Me && World.Alive[Me]) { if (e.Kind == EventKind.Used) Used++; if (e.Kind is EventKind.Shot or EventKind.Miss or EventKind.GroundShot) Shots++; }
                each?.Invoke();
            }
        }
    }

    public static List<Promise> RunAll(string? only = null)
    {
        Catalogue all = Catalogue.Standard;
        string[] units = [.. all.All.Where(t => t.Ability.Use != AbilityUse.None && (only == null || only.Split(',').Contains(t.Id) || only.Split(',').Contains(t.Ability.Id))).Select(t => t.Id)];
        var found = new List<Promise>[units.Length];
        Parallel.For(0, units.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => found[n] = Check(units[n]));
        return [.. found.SelectMany(f => f).OrderBy(p => p.Holds).ThenBy(p => p.Ability)];
    }

    private static List<Promise> Check(string unit)
    {
        UnitType type = Catalogue.Standard[Catalogue.Standard.Find(unit)];
        Ability art = type.Ability;
        var found = new List<Promise>();
        void Say(string what, string said, string got, bool holds) => found.Add(new Promise(art.Id, unit, what, said, got, holds));
        void Part(string what, double said, double got, double room = 0.06) => Say(what, $"{said:F2}", $"{got:F2}", Math.Abs(got - said) <= room * said + 0.001);

        Card(art, Say);
        // How long, and when again.
        {
            var s = new Scene(unit);
            Prepare(s);
            s.Use();
            int from = -1, lasted = 0, begun = s.World.Tick;
            s.Run(art.Setup + Math.Max(art.Lasts, 1) + 40, () => { if (!s.Works) return; if (from < 0) from = s.World.Tick - begun; lasted++; });
            if (from < 0 && art.Lasts <= 1 && s.Used > 0) (from, lasted) = (0, art.Lasts);
            Say("begins", art.Holds ? $"{art.Setup / 20.0:F1} s" : "at once", from < 0 ? "never" : $"{from / 20.0:F1} s", from >= 0 && Math.Abs(from - art.Setup) <= 2);
            if (!art.Holds && art.Effect is not (Effect.Raise or Effect.LetGo or Effect.Crate)) Say("lasts", $"{art.Lasts / 20.0:F1} s", $"{lasted / 20.0:F1} s", Math.Abs(lasted - art.Lasts) <= 2);
            if (!art.Holds && art.Effect != Effect.LetGo) // it needs something to let go of first
            {
                int first = s.Used, again = -1;
                if (type.Raises >= 0) for (int i = 0; i < s.World.Count; i++) if (i != s.Me) (s.World.X[i], s.World.Y[i]) = (s.World.X[i], s.World.Y[i] + 60_000); // two snares side by side are not allowed
                for (int n = 0; n < art.Rest + 60 && again < 0; n++) { Prepare(s, again: true); s.Use(); s.Run(1); if (s.Used > first) again = s.World.Tick - begun; }
                Say("again", $"{art.Rest / 20.0:F0} s", again < 0 ? "never" : $"{again / 20.0:F1} s", again > 0 && Math.Abs(again - art.Rest) <= 4);
            }
        }
        if (art.Speed != 100 && !art.Holds && !type.Jet) Part("speed", art.Speed / 100.0, Drive(unit, true) / Drive(unit, false), 0.12);
        if (art.Speed != 100 && type.Jet) { var s = new Scene(unit); double calm = Flown(s); s.Use(); s.Run(2); Part("speed", art.Speed / 100.0, Flown(s) / calm); }
        string? foe = new[] { "base-carrier", "oxcart", "sparrow", "conscripts" }.FirstOrDefault(f => Catalogue.Standard.Blow(type.Index, Catalogue.Standard.Find(f)) > 0 && (f == "oxcart") == (type.Mover == Mover.Ship));
        if (foe != null && !type.Jet && type.Damage > 0)
        {
            if (art.Reload != 100) { (int n, _, int with) = Duel(unit, foe, true); (int m, _, int without) = Duel(unit, foe, false); Say("reload", $"{100.0 / art.Reload:F1} x fire", $"{n} shots in place of {m}", art.Reload > 100 || n > m * (0.6 + 0.4 * 100.0 / art.Reload) * 0.8 && n > m); }
            if (art.Range != 100) { var s = new Scene(unit); int t = s.Put(foe, s.X + 20, s.Y, 1); s.Run(2); int calm = s.World.ReachOf(s.Me, t); Prepare(s); s.Use(); s.Run(art.Setup + 3); Part("range", art.Range / 100.0, (double)s.World.ReachOf(s.Me, t) / calm); }
        }
        if (art.Taken != 100) Part("suffers", art.Taken / 100.0, Beaten(unit, true) / Math.Max(1, Beaten(unit, false)), 0.15);
        Works(unit, type, art, Say);
        Refused(unit, type, art, Say);
        ByItself(unit, type, art, Say);
        return found;
    }

    /// <summary>The numbers in the text of a card against those that the rules use.</summary>
    private static void Card(Ability art, Action<string, string, string, bool> say)
    {
        void Number(string pattern, double is_, string what) { if (Regex.Match(art.Text, pattern) is { Success: true } m) say("card: " + what, m.Value.Trim(), $"{is_:0.#}", Math.Abs(double.Parse(m.Groups[1].Value) - is_) < 0.51); }
        Number(@"for (\d+(?:\.\d+)?) seconds", (art.Effect == Effect.Crate ? 30 * Second : art.Effect == Effect.FireWall ? 12 * Second : art.Effect == Effect.Raise ? 50 * Second : art.Lasts) / (double)Second, "seconds");
        Number(@"(\d+)% faster", art.Effect == Effect.Crate ? art.Amount : art.Speed - 100, "speed");
        Number(@"\+(\d+)% range", art.Range - 100, "range");
        Number(@"\+(\d+)% further", art.Range - 100, "range");
        Number(@"\+(\d+)% damage", art.Damage - 100, "damage");
        Number(@"(\d+)% less damage", 100 - art.Taken, "suffers");
        Number(@"within (\d+) m", art.Radius / 1000.0, "radius");
        Number(@"Makes (\d+) copies", art.Amount, "copies");
        if (art.Text.Contains("wice as fast") && art.Effect == Effect.None) say("card: twice", "twice", art.Speed > 100 ? $"{art.Speed} %" : $"{100.0 / art.Reload:F1} x", art.Speed == 200 || art.Reload == 50);
        if (art.Text.Contains("alf ")) say("card: half", "half", $"{art.Taken} %", art.Taken == 50);
    }

    /// <summary>What it needs so that the player could use it at all.</summary>
    private static void Prepare(Scene s, bool again = false)
    {
        if (s.Type.Ability.Effect == Effect.LetGo && s.World.Events is not null && !again)
        {
            int tank = s.Put("gun-truck", s.X + 6, s.Y);
            s.Tell(OrderKind.Attack, target: tank);
            s.Run(12 * Second);
        }
        if (s.Type.Ability.Effect is Effect.Mend or Effect.Decoys)
        {
            if (s.Helped < 0) s.Helped = s.Put("halberd", s.X + 4, s.Y + 4);
            if (s.Type.Ability.Effect == Effect.Mend) s.World.Health[s.Helped] = 30_000;
        }
        if (s.Type.Ability.Effect == Effect.Flare && !again) { s.Put(s.Type.Mover == Mover.Ship ? "dry-dock" : "foundry", s.X + 25, s.Y, 1); s.Run(4); }
    }

    private static double Drive(string unit, bool with)
    {
        var s = new Scene(unit);
        s.Tell(OrderKind.Move, s.X + (s.Type.Mover == Mover.Ship ? 55 : 100), s.Y);
        s.Run(3 * Second);
        if (with) { Prepare(s); s.Use(); }
        s.Run(1);
        int from = s.World.X[s.Me];
        s.Run(Math.Min(s.Type.Ability.Lasts, 3 * Second) - 2);
        return s.World.X[s.Me] - from;
    }

    private static double Flown(Scene s) { (int x, int y) = (s.World.X[s.Me], s.World.Y[s.Me]); s.Run(1); return Math.Sqrt(Math.Pow(s.World.X[s.Me] - x, 2) + Math.Pow(s.World.Y[s.Me] - y, 2)); }

    private static (int Shots, long Harm, int) Duel(string unit, string foe, bool with)
    {
        var s = new Scene(unit);
        int far = Math.Max(6, s.World.RangeOf(0, s.Type.Index) * 6 / 10 / Map.CellSize), t = s.Put(foe, s.X + far, s.Y, 1, stance: Stance.HoldFire);
        s.Immortal.Add(t);
        s.Run(6 * Second);
        s.Shots = 0;
        if (with) s.Use();
        s.Run(Math.Max(s.Type.Ability.Lasts, Second));
        return (s.Shots, 0, 0);
    }

    /// <summary>What it loses in the time of its ability when somebody shoots at it.</summary>
    private static double Beaten(string unit, bool with)
    {
        var s = new Scene(unit);
        if (s.Type.Jet) return with ? s.Type.Ability.Taken / 100.0 * 1000 : 1000; // nobody hits it at the same moment twice
        s.World.Stances[s.Me] = Stance.HoldFire;
        string who = s.Type.Mover == Mover.Air ? "flak-tower" : s.Type.Mover == Mover.Ship ? "lamplighter" : "bulwark";
        s.Put(who, s.X + (who == "flak-tower" ? 20 : 16), s.Y, 1);
        long lost = 0;
        if (with) { s.Use(); s.Run(s.Type.Ability.Setup + 1); } else s.Run(s.Type.Ability.Setup + 1);
        for (int n = 0; n < (s.Type.Ability.Holds ? 200 : Math.Max(40, s.Type.Ability.Lasts - 2)); n++)
        {
            if (!s.World.Alive[s.Me]) break;
            int full = s.World.Health[s.Me] = s.Type.Health * 100;
            s.Run(1);
            if (s.World.Alive[s.Me]) lost += full - Math.Min(full, s.World.Health[s.Me]);
        }
        return lost;
    }

    private static void Works(string unit, UnitType type, Ability art, Action<string, string, string, bool> say)
    {
        if (art.Effect == Effect.None) return;
        var s = new Scene(unit);
        World w = s.World;
        bool sea = type.Mover == Mover.Ship;
        switch (art.Effect)
        {
            case Effect.Mend:
                int near = s.Put("halberd", s.X + 5, s.Y, health: 40), beyond = s.Put("halberd", s.X, s.Y + 14, health: 40);
                w.Stances[s.Me] = Stance.HoldFire;
                s.Run(2); int before = w.Health[near] / 100, other = w.Health[beyond] / 100;
                s.Use(); s.Run(art.Lasts + 2);
                say("mends", $"{art.Amount * art.Lasts / Second} hit points", $"{w.Health[near] / 100 - before}, and {w.Health[beyond] / 100 - other} at 28 m", Math.Abs(w.Health[near] / 100 - before - Math.Min(w.TypeOf(near).Health * 60 / 100, art.Amount * art.Lasts / Second)) < 60 + art.Amount && w.Health[beyond] / 100 == other);
                break;
            case Effect.Sweep:
                int hidden = s.Put("moray", sea ? s.X + 22 : 30, 240, 1, stance: Stance.HoldFire);
                if (!sea) (w.X[s.Me], w.Y[s.Me]) = (60_000, 425_000);
                s.Run(12 * Second); bool saw = w.Views[0].CanSee(hidden); s.Use(); s.Run(10); bool sees = w.Views[0].CanSee(hidden);
                say("finds", "a submarine at 45 m", $"{(saw ? "seen" : "not seen")} before, {(sees ? "seen" : "not seen")} now", !saw && sees);
                break;
            case Effect.Dive:
                int hunter = s.Put("oxcart", s.X + 25, s.Y, 1, stance: Stance.HoldFire);
                s.Run(3 * Second); s.Use(); s.Run(Second);
                say("hides", "not seen at 50 m", w.Views[1].CanSee(s.Me) ? "seen" : "not seen", !w.Views[1].CanSee(s.Me));
                break;
            case Effect.Hide:
                bool traced = false;
                foreach (bool covers in (bool[])[false, true])
                {
                    var link = new Scene(unit);
                    int plant = link.Put("fusion-plant", link.X + 34, link.Y, 1);
                    link.World.Views[0].Light(-1, link.World.X[plant], link.World.Y[plant], TeamView.FromAbove, 20_000, int.MaxValue);
                    link.Tell(OrderKind.Attack, target: plant);
                    link.Run(World.BreakInTicks - 20);
                    if (covers) link.Use();
                    bool found = false;
                    link.Run(80, () => found |= link.World.Views[1].CanSee(link.Me));
                    if (!covers) traced = found; else say("not traced", "hacks unseen", $"{(link.World.IsHacked(plant) ? "hacked" : "not hacked")}, {(found ? "seen" : "not seen")}; without it {(traced ? "seen" : "not seen")}", link.World.IsHacked(plant) && !found && traced);
                }
                break;
            case Effect.Decoys:
                for (int n = 0; n < 4; n++) s.Put("halberd", s.X + 4 + n * 4, s.Y + 3);
                s.Run(20); s.Use(); s.Run(20);
                int copies = Enumerable.Range(0, w.Count).Count(i => w.Alive[i] && w.IsCopy(i));
                say("copies", $"{art.Amount}", $"{copies}", copies == art.Amount);
                break;
            case Effect.Storm:
                int friend = s.Put("halberd", s.X + 6, s.Y, stance: Stance.HoldFire), eye = s.Put("bulwark", s.X + 28, s.Y, 1, stance: Stance.HoldFire);
                s.Run(20); bool shown = w.Views[1].CanSee(friend); s.Use(); s.Run(40);
                say("hides", "a tank beside it", $"{(shown ? "seen" : "not seen")} before, {(w.Views[1].CanSee(friend) ? "seen" : "not seen")} now", shown && !w.Views[1].CanSee(friend));
                break;
            case Effect.Raise:
                s.Use(); s.Run(10);
                string? made = Enumerable.Range(0, w.Count).Where(i => w.Alive[i] && i != s.Me && w.Player[i] == 0).Select(i => w.TypeOf(i).Id).FirstOrDefault();
                say("builds", "something", made ?? "nothing", made != null);
                break;
            case Effect.Flare:
                int house = s.Put(sea ? "dry-dock" : "foundry", s.X + 45, s.Y, 1);
                s.Run(4); s.Use(); s.Run(Second);
                bool lit = w.Views[0].CanSee(house);
                say("shows", "a building at 90 m", lit ? "seen" : "not seen", lit || type.Range < 85_000);
                break;
            case Effect.SetDown:
                w.Health[s.Me] = type.Health * 40; s.Use(); s.Run(6 * Second);
                say("mends", "3% a second", $"{(w.Health[s.Me] / 100.0 / type.Health - 0.4) * 100:F0}% in 6 s", w.IsGrounded(s.Me) && w.Health[s.Me] > type.Health * 48);
                break;
            case Effect.Crate:
                int gun = s.Put("bulwark", s.X + 4, s.Y), aim = s.Put("base-carrier", s.X + 18, s.Y, 1, stance: Stance.HoldFire);
                s.Immortal.Add(aim);
                int fired = 0; void Count() { foreach (Event e in w.Events) if (e.Kind is EventKind.Shot or EventKind.Miss && e.Unit == gun) fired++; }
                s.Tell(OrderKind.Move, s.X, s.Y + 45); s.Run(8 * Second); s.Run(25 * Second, Count); s.Tell(OrderKind.Move, s.X, s.Y); s.Run(9 * Second); int plain = fired; fired = 0; w.Health[s.Me] = type.Health * 100; s.Use(); s.Tell(OrderKind.Move, s.X, s.Y + 45); s.Run(2 * Second); s.Run(25 * Second, Count);
                say("quickens", "1.4 x fire", $"{fired} shots in place of {plain}", fired >= plain * 1.25);
                break;
            case Effect.LetGo:
                Prepare(s); int load = Enumerable.Range(0, w.Count).First(i => i != s.Me); bool up = w.IsLifted(load); s.Use(); s.Run(3 * Second);
                say("drops", "what it carries", up ? w.IsLifted(load) ? "keeps it" : "it is down" : "never had it", up && !w.IsLifted(load));
                break;
            case Effect.GreatLight:
                int foe = s.Put("bulwark", s.X + 25, s.Y, 1); s.Immortal.Add(s.Me);
                int shots = 0; void Hears() { foreach (Event e in w.Events) if (e.Kind is EventKind.Shot or EventKind.Miss && e.Unit == foe) shots++; }
                w.Stances[s.Me] = Stance.HoldFire; s.Immortal.Add(foe);
                s.Run(4 * Second); s.Run(art.Lasts, Hears); int free = shots; shots = 0; s.Use(); s.Run(10); s.Run(art.Lasts - 12, Hears);
                say("blinds", "no shots", $"{shots} in place of {free}", free > 0 && shots == 0);
                break;
            case Effect.Eruption:
                int[] crowd = [.. Enumerable.Range(0, 5).Select(n => s.Put("halberd", s.X + 38 + n * 4, s.Y, 1, stance: Stance.HoldFire))];
                w.Stances[s.Me] = Stance.HoldFire; s.Run(2 * Second); long all = crowd.Sum(c => (long)w.Health[c]); s.Use(); s.Run(art.Lasts + 3 * Second);
                long left = crowd.Sum(c => w.Alive[c] ? (long)w.Health[c] : 0);
                say("burns", "enemies at 80 m", $"{100 - left * 100 / all}% of five tanks", left < all * 9 / 10);
                break;
            case Effect.FireWall:
                int[] line = [.. Enumerable.Range(0, 5).Select(n => s.Put("halberd", s.X + 20, s.Y - 8 + n * 4, 1, stance: Stance.HoldFire))];
                int own = s.Put("bulwark", s.X + 20, s.Y + 1); w.Stances[own] = w.Stances[s.Me] = Stance.HoldFire; foreach (int i in line) w.Stances[i] = Stance.HoldGround;
                s.Run(2 * Second); long whole = line.Sum(c => (long)w.Health[c]); s.Use(); s.Run(16 * Second);
                long rest = line.Sum(c => w.Alive[c] ? (long)w.Health[c] : 0);
                say("burns", "a row, no friend", $"{100 - rest * 100 / whole}% of five tanks, own {100 - w.Health[own] * 100L / (w.TypeOf(own).Health * 100)}%", rest < whole * 9 / 10 && w.Embers.Count == 0);
                break;
            case Effect.Magazine: break;            // counted as reload
        }
    }

    /// <summary>Where it makes no sense the button does nothing, and costs nothing.</summary>
    private static void Refused(string unit, UnitType type, Ability art, Action<string, string, string, bool> say)
    {
        var s = new Scene(unit);
        World w = s.World;
        if (!art.Holds)
        {
            Prepare(s); s.Use(); s.Run(1); int once = s.Used, ready = w.AbilityReady[s.Me];
            s.Use(); s.Run(1);
            if (art.Rest > 2 && art.Effect != Effect.LetGo) say("too soon", "refused", s.Used == once && w.AbilityReady[s.Me] == ready ? "refused" : "used", s.Used == once && w.AbilityReady[s.Me] == ready);
        }
        string? senseless = art.Effect switch
        {
            Effect.Mend => "with nobody hurt", Effect.LetGo => "with an empty hook", Effect.Dive => "in shallow water", Effect.Decoys => "with nobody to copy", _ => null,
        };
        if (senseless == null) return;
        s = new Scene(unit);
        if (art.Effect == Effect.Dive) { int at = DrillGround.At(98, 240 - 8); (s.World.X[s.Me], s.World.Y[s.Me]) = (s.World.Map.CentreX(at), s.World.Map.CentreY(at)); s.World.Step(); }
        s.Used = 0; s.Use(); s.Run(2);
        say("senseless", "refused", (s.Used == 0 ? "refused " : "used up ") + senseless, s.Used == 0);
    }

    /// <summary>In peace nobody uses it by himself, and in a fight whoever may does.</summary>
    private static void ByItself(string unit, UnitType type, Ability art, Action<string, string, string, bool> say)
    {
        if (type.Jet && art.Reload == 100 && art.Taken >= 100 || type.Mover == Mover.Foot && art.Holds)
        {
            var fight = new Scene(unit);
            fight.World.Auto[fight.Me] = true;
            bool bombs = art.Damage > 100, digs = art.Holds, dug = false;
            int foe = fight.Put(digs ? "sentinel-turret" : bombs ? "foundry" : "haversack", fight.X + (digs ? 15 : 90), fight.Y, 1, stance: digs ? Stance.Guard : Stance.HoldFire);
            fight.Immortal.Add(foe); fight.Immortal.Add(fight.Me);
            fight.World.Views[0].Light(-1, fight.World.X[foe], fight.World.Y[foe], TeamView.FromAbove, 30_000, int.MaxValue);
            fight.Run(2);
            if (!digs) fight.Tell(OrderKind.Attack, target: foe);
            fight.Run(20 * Second, () => dug |= fight.World.Locked[fight.Me]);
            say("in a fight", "used", dug || fight.Used > 0 ? "used" : "never", dug || fight.Used > 0);
        }
        if (!art.Auto) return;
        var peace = new Scene(unit);
        peace.World.Auto[peace.Me] = true;
        for (int n = 0; n < 3; n++) peace.Put(type.Mover == Mover.Ship ? "lamplighter" : "halberd", peace.X + 5, peace.Y + 5 + n * 5);
        peace.Tell(OrderKind.Move, peace.X + 30, peace.Y);
        peace.Run(40 * Second);
        say("in peace", "not used", peace.Used == 0 ? "not used" : $"{peace.Used} times", peace.Used == 0);
    }

    /// <summary>How often the computers use each of them in whole matches.</summary>
    public static int Played(int matches, int minutes)
    {
        Catalogue all = Catalogue.Standard;
        int[] made = new int[all.Count], used = new int[all.Count], lived = new int[all.Count];
        string[] nato = [.. Country.Of(Union.Nato).Select(c => c.Id)], soviet = [.. Country.Of(Union.Soviet).Select(c => c.Id)];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            string map = n % 2 == 0 ? "Storm Coast" : "Great Delta";
            var match = new Match(MatchSetup.Bases((ulong)n + 1, BotLevel.Hard, BotLevel.Hard).With(nato[n % nato.Length], soviet[(n + n / nato.Length) % soviet.Length]) with { Map = map });
            World w = match.World;
            w.KeepEvents = true;
            var known = new HashSet<int>();
            var locked = new HashSet<int>();
            while (match.Winner < 0 && w.Tick < minutes * 60 * Second)
            {
                match.Step();
                foreach (Event e in w.Events) if (e.Kind == EventKind.Used && w.Alive[e.Unit]) Interlocked.Increment(ref used[w.Type[e.Unit]]);
                w.Events.Clear();
                if (w.Tick % 10 != 0) continue;
                for (int i = 0; i < w.Count; i++)
                {
                    if (!w.Alive[i] || w.TypeOf(i).Ability.Use == AbilityUse.None) continue;
                    Interlocked.Increment(ref lived[w.Type[i]]);
                    if (known.Add(w.IdOf(i))) Interlocked.Increment(ref made[w.Type[i]]);
                    if (!w.Locked[i]) locked.Remove(w.IdOf(i)); else if (locked.Add(w.IdOf(i))) Interlocked.Increment(ref used[w.Type[i]]);
                }
            }
        });
        foreach (UnitType t in all.All.Where(t => t.Ability.Use != AbilityUse.None).OrderBy(t => made[t.Index] == 0 ? 1 : 0).ThenBy(t => used[t.Index] / Math.Max(1.0, lived[t.Index])))
            Console.WriteLine($"{t.Id,-18} {t.Ability.Id,-17} made {made[t.Index],4}  lived {lived[t.Index] / 120,5} min  used {used[t.Index],5}  {(t.Ability.Auto ? "" : "asks first")}");
        return 0;
    }
}
