using System.Net;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>
/// Wars for the coast of several persons in one program, with a clock of its own: the table, a match, the table again. A match
/// that is not over after some minutes is decided by its number, the same for all, so that whole wars take minutes. After each
/// round all computers must have the same war. Written like "2:leave=1;3:back=1;4:crash=0": in the match of round 2 and so on.
/// "9:table=1" goes at the table, "9:result=1" and "9:dies=1" go while they look at the result, and "9:apart=1" makes the war of one computer another one.
/// </summary>
internal static class WarVillages
{
    public static int Run(int people, int rounds, int until, int wars, int seed, Weather weather, int speed, string story, bool last = false)
    {
        int failed = 0;
        for (int n = 0; n < wars; n++)
        {
            string told = Play(people, last ? 1 : rounds, until, seed + n, weather, speed, story, last ? AtLast((ulong)(seed + n)) : null);
            Console.WriteLine($"war {seed + n}: {told}");
            if (told.StartsWith("FAIL")) failed++;
        }
        Console.WriteLine(failed == 0 ? $"WAR PASS {wars} of {wars}" : $"WAR FAIL {failed} of {wars}");
        return failed;
    }

    /// <summary>A war that has come to its last battle. The rounds before were won or lost without a match.</summary>
    public static Alliance AtLast(ulong seed)
    {
        for (; ; seed += 1000)
        {
            Alliance war = Alliance.Begin(seed, "egypt", BotLevel.Medium);
            for (int n = 0; n < 60 && !war.War.Over && !war.War.IsLast; n++)
            {
                war.Choose(Coast.Regions.Select(r => r.Number).Where(r => war.War.FightFor(r) != null).MaxBy(r => war.War.Gains(r).Length), [new Friend(9, "Nour", "egypt", 0)]);
                war.Finish(war.War.Mark, n % 4 != 2, []);
            }
            if (!war.War.Over) return war;
        }
    }

    private sealed class Seat(string name, Passport pass, BadCarrier carrier, Participant one)
    {
        public readonly string Name = name;
        public readonly Passport Pass = pass;
        public readonly BadCarrier Carrier = carrier;
        public readonly Participant One = one;
        public bool Finished, Seen;                 // the round is counted here; he has seen the map of this round
        public long OverAt = -1;
    }

    public static string Play(int people, int rounds, int until, int seed, Weather weather, int speed, string story, Alliance? war = null, Action<Alliance>? end = null)
    {
        long now = 0;
        long Clock() => now;
        var settings = new Settings(AtOnce: true);
        var village = new Village();
        var all = new List<Seat>();
        var kept = new Dictionary<string, Alliance>();      // what each computer has in its folder
        var events = new List<string>();
        var bad = new List<string>();
        Passport[] passes = [.. Enumerable.Range(0, people).Select(n => Passport.New($"P{n}", Country.All[n].Id))];
        war ??= Alliance.Begin((ulong)seed, "egypt", BotLevel.Medium);
        int began = war.War.Round, before = war.Rounds.Count, carriers = 0;

        Seat Sit(int who, IPEndPoint? at)
        {
            var carrier = new BadCarrier(village.House(), weather, seed * 31 + carriers++, Clock);
            Session session = at == null ? Session.Host(carrier, passes[who], Table.OfWar(war, new Chair(ChairKind.Open, 0)), settings, Clock) : Session.Join(carrier, at, passes[who], settings, Clock);
            session.Seats = Alliance.Seats;
            session.KeptWar = id => kept.GetValueOrDefault($"P{who}") is { } mine && mine.Id == id ? mine : null;
            var seat = new Seat($"P{who}", passes[who], carrier, new Participant($"P{who}", session, BotLevel.Hard));
            all.Add(seat);
            return seat;
        }

        Sit(0, null);
        IPEndPoint Door() => new(IPAddress.Loopback, all.First(s => s.One.Session.IsHost).One.Session.Port);
        for (int n = 1; n < people; n++) Sit(n, Door());
        (int Round, string What, int Who)[] steps = [.. story.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(':', '=')).Select(p => (int.Parse(p[0]), p[1], int.Parse(p[2])))];
        var done = new HashSet<int>();
        int expected = people, apart = 0;
        long table = 0, stands = 0, settled = 0;
        for (; ; now += 5)
        {
            foreach (Seat seat in all) seat.One.Listen(now);
            Participant[] awake = [.. all.Select(s => s.One).Where(p => p.Works)];
            if (awake.Length > 1) Parallel.ForEach(awake, one => one.Go(now, until)); else foreach (Participant one in awake) one.Go(now, until);
            if (all.FirstOrDefault(s => s.One.Session.Stage == Stage.Refused) is { } refused) return $"FAIL {refused.Name} refused: {refused.One.Session.Refusal} at {now}; {string.Join("; ", events)}; {string.Join(", ", all.Select(s => $"{s.Name} {s.One.Session.Stage} {s.One.Match?.World.Tick}"))}\n{string.Join("\n", all.SelectMany(s => s.One.Session.Log.TakeLast(12).Select(l => s.Name + " " + l)))}";
            Seat? host = all.Find(s => s.One.Session.IsHost);
            if (now - stands > Math.Max(1_800_000, until * 50L + 600_000)) // a whole match takes its time
                return $"FAIL it stands still: {string.Join(", ", all.Select(s => $"{s.Name} {s.One.Session.Stage} {s.One.Match?.World.Tick}"))}\n{string.Join("\n", all.SelectMany(s => s.One.Session.Log.TakeLast(12).Select(l => s.Name + " " + l)))}";
            foreach (Seat seat in all)
            {
                Session session = seat.One.Session;
                if (session.Stage == Stage.Table)
                {
                    if (session.War is not { } seen) continue;
                    kept[seat.Name] = seen;
                    (seat.Finished, seat.Seen, seat.OverAt) = (false, true, -1);
                    // Everybody points somewhere all the time.
                    if (now % 35 == 0) session.Point((int)(now / 1000 + seat.Name[1]) % Coast.Regions.Length, (int)(now / 7 % Coast.Wide), (int)(now / 11 % Coast.High));
                }
                else if (session.Stage == Stage.Playing && !seat.Finished && seat.One.Match is { } match && (match.Winner >= 0 || match.World.Tick >= until))
                {
                    int mark = match.Setup.War;
                    if (match.Setup.Leader >= 0) events.Add($"{seat.Name}: last battle, tick {match.World.Tick}, winner {match.Winner}, still standing beside the leader {Enumerable.Range(match.Setup.Leader + 1, match.Players.Length - match.Setup.Leader - 1).Count(p => Enumerable.Range(0, match.World.Count).Any(i => match.World.Alive[i] && match.World.Player[i] == p && match.World.TypeOf(i).KeepsAlive))}, print {match.Fingerprint():x16}");
                    session.FinishRound(match, match.Winner >= 0 ? match.Winner == 0 : mark % 4 != 0);
                    kept[seat.Name] = session.War!;
                    (seat.Finished, seat.Seen, seat.OverAt) = (true, false, now);
                    session.IsOver();
                }
            }
            // The story: in the match of a round, or at the table before it.
            for (int s = 0; s < steps.Length; s++)
            {
                (int round, string what, int who) = steps[s];
                if (done.Contains(s) || host?.One.Session.War is not { } running) continue;
                bool atTable = what is "table" or "back", atResult = what is "result" or "dies";
                int at = running.War.Round - began + 1;
                if (atResult)
                {
                    // His own war is one round further by now, that of the host perhaps not yet.
                    if (all.FindLast(p => p.Name == $"P{who}") is not { Finished: true } looks || looks.One.Session.War!.War.Round - began < round || looks.One.Session.Stage != Stage.Playing) continue;
                }
                else                 if (atTable ? at < round || host.One.Session.Stage != Stage.Table : at < round || host.One.Session.Stage != Stage.Playing || host.Finished || (host.One.Match?.World.Tick ?? 0) < Math.Min(600, until / 2)) continue;
                done.Add(s);
                events.Add($"round {at} {what} {who} at {now}, tick {host.One.Match?.World.Tick}");
                Seat? one = all.FindLast(p => p.Name == $"P{who}");
                switch (what)
                {
                    case "leave" or "table" or "result": one!.One.Dispose(); all.Remove(one); expected--; break;
                    case "crash" or "dies": one!.Carrier.Cut = true; all.Remove(one); expected--; break;
                    case "returns": all.Remove(one!); one!.Carrier.Cut = true; Sit(who, Door()); break; // his program is another one, in the middle of the match
                    case "back": Sit(who, Door()); expected++; break;
                    case "apart": one!.One.Session.War!.War.Skill += 3; apart++; break;
                    default: throw new ArgumentException(what);
                }
                host = all.Find(p => p.One.Session.IsHost);
                stands = now;
            }
            if (host == null) continue;
            Session leads = host.One.Session;
            // The host has seen the result for two seconds, and goes on.
            if (host.Finished && leads.Stage == Stage.Playing && now - host.OverAt > 2000) { leads.Again(); host.OverAt = now; }
            if (leads.Stage != Stage.Table || leads.War is not { } map) { table = now; continue; }
            if (leads.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) != expected || all.Any(s => s.One.Session.Stage != Stage.Table || s.One.Session.War?.Print() != map.Print()))
            {
                if (now - table > 60_000) return $"FAIL the friends do not agree at the table of round {map.War.Round}: {string.Join(", ", all.Select(s => $"{s.Name} {s.One.Session.Stage} {s.One.Session.War?.Print():x16}"))}\n{string.Join("\n", all.SelectMany(s => s.One.Session.Log.TakeLast(12).Select(l => s.Name + " " + l)))}";
                settled = now;
                continue;
            }
            if (now - Math.Max(table, settled) < 1500) continue; // the marks have time to arrive
            foreach (Seat seat in all) if (seat.One.Session.Marks.Count != expected || seat.One.Session.Marks.All(m => m.Region < 0)) bad.Add($"{seat.Name} sees {seat.One.Session.Marks.Count} marks at round {map.War.Round}");
            if (map.War.Over || map.War.Round - began >= rounds && done.Count == steps.Length || bad.Count > 0) break;
            int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => map.War.FightFor(r) != null)];
            if (!leads.StartRound(open[(map.War.Round * 7 + seed) % open.Length])) return "FAIL the round does not begin";
            table = stands = now;
        }
        if (all.Sum(s => s.One.Session.WarsApart) is var differ && differ != apart) bad.Add($"{differ} wars apart instead of {apart}");
        Alliance last = all[0].One.Session.War!;
        if (last.Rounds.Count == before || last.Rounds.Skip(before).Any(r => r.Deeds.Length == 0)) bad.Add("nobody has done anything");
        string facts = $"{last.War.Round - began} rounds, {last.War.Wins} won and {last.War.Losses} lost, {last.War.Holds(0)} regions, {all.Count} at the table, {now / 1000} s, war {last.Print():x16}, {string.Join(", ", last.Friends.Select((f, n) => $"{f.Name} {last.SumOf(n).Rounds} rounds {last.SumOf(n).Beaten} beaten"))}{(events.Count > 0 ? "; " + string.Join("; ", events) : "")}";
        end?.Invoke(last);
        foreach (Seat seat in all) seat.One.Dispose();
        return bad.Count == 0 ? "ok, " + facts : $"FAIL {string.Join("; ", bad)}, {facts}";
    }
}
