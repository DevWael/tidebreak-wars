using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using CoastWar = TidebreakWars.Conquest.War;

/// <summary>
/// Whole wars for the coast. "warstep" takes the war that the game has written and does to it what the game does after a battle, so that a war which
/// is played by hand comes to its end without every battle. "wholewar" lets a computer play the side of the player from the first round to the last.
/// </summary>
internal static class WholeWar
{
    private const int Minute = 60 * Tide.TicksPerSecond;
    private const int MostRounds = 60, MostMinutes = 45;

    // ---- One battle ----

    /// <summary>The set-up as the game makes it: War.Setup, and near places on a map for eight. See Main.SetupOf and MatchChoice.Near.</summary>
    private static MatchSetup SetupOf(CoastWar war)
    {
        MatchSetup setup = war.Setup();
        if (setup.Players.Length > 2 || setup.Players.All(p => p.Start != null) || MapFile.PlacesOf(setup.Map) == 2) return setup;
        // The dice of MatchChoice.Near.
        ulong dice = (setup.Seed * 0x9E3779B97F4A7C15UL + 2612) * 0xD6E8FEB86659FD93UL;
        int Throw(int sides) { dice ^= dice >> 32; int thrown = (int)(dice % (ulong)sides); dice = dice * 0xD6E8FEB86659FD93UL + 1; return thrown; }
        (int, int)[] pairs = WarTogether.PairsOf(setup.Map);
        (int one, int other) = pairs[Throw(pairs.Length)];
        if (Throw(2) == 1) (one, other) = (other, one);
        return setup with { Players = [setup.Players[0] with { Start = one - 1 }, setup.Players[1] with { Start = other - 1 }] };
    }

    /// <summary>Plays the chosen fight. The player stays a person in the set-up, because an enemy on Easy is milder against one, and a computer leads his army. It gets nothing for its level.</summary>
    /// <returns>Open: nobody had won when the time was over. Then whoever has more left on the map, by its cost and its health, counts as the winner.</returns>
    private static (bool Won, bool Open, double Minutes) Play(CoastWar war, BotLevel player, int minutes)
    {
        var match = new Match(SetupOf(war));
        match.StandIn(CoastWar.Player, player);
        while (match.Winner < 0 && match.World.Tick < minutes * Minute) { match.Step(); match.World.Events.Clear(); }
        World world = match.World;
        double Left(int who) => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == who).Sum(i => (double)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100.0));
        bool open = match.Winner < 0;
        double others = Enumerable.Range(1, match.Players.Length - 1).Where(p => match.Setup.Players[p].Side != 0).Sum(Left);
        return (open ? Enumerable.Range(0, match.Players.Length).Sum(Left) - others >= others : match.Winner == 0, open, world.Tick / (double)Minute);
    }

    // ---- warstep ----

    // warstep WAR.json REGION win|lose|fight|show [level]
    public static int Step(string[] args)
    {
        if (args.Length >= 2 && args[^1] == "prove") return Prove(args[0]);
        if (args is [var only, "show"]) return Show(only);
        if (args.Length < 3) { Console.WriteLine("warstep WAR.json REGION win|lose|fight|show [level]"); return 1; }
        (string file, string name, string what) = (args[0], args[1], args[2].ToLowerInvariant());
        if (what == "show") return Show(file);
        BotLevel level = args.Length > 3 ? Enum.Parse<BotLevel>(args[3], true) : BotLevel.Medium;
        if (what is not ("win" or "lose" or "fight")) return Wrong($"'{what}' is none of win, lose, fight, show");
        if (Read(file) is not { } war) return Wrong($"{file} is no war that the game could read");
        if (war.Over) return Wrong("the war is over");
        if (Coast.Regions.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase) || r.Id == name) is not { } region) return Wrong($"there is no region '{name}'. There are: {string.Join(", ", Coast.Regions.Select(r => r.Name))}");
        if (war.Fight is { } pending)
        {
            // The game lets nobody choose another one: he goes on with it, or gives it up.
            string there = Coast.Regions[pending.Region].Name;
            if (pending.Region != region.Number) return Wrong($"a battle for {there} is pending and has to be decided first. Nothing was changed");
            Console.WriteLine($"The battle for {there} was pending. {(what == "fight" ? "It is played from its beginning, not from its save." : "It is decided now.")}");
        }
        else if (!war.Choose(region.Number)) return Wrong($"{region.Name} cannot be fought for in this round. Nothing was changed");
        bool won = what == "win", defends = !war.Fight!.Attack;
        if (what == "fight")
        {
            (won, bool open, double minutes) = Play(war, level, 90);
            Console.WriteLine($"{(defends ? "Defence" : "Attack")} of {region.Name} with {level}: {(won ? "WON" : "LOST")} after {(int)minutes}:{(int)(minutes * 60) % 60:00}{(open ? ", by what was left after 90 minutes, nobody had won" : "")}");
        }
        else Console.WriteLine($"{(defends ? "Defence" : "Attack")} of {region.Name}: {(won ? "WON" : "LOST")}");
        // As Conquests.End: first the map, then the file, then the saves of this battle.
        int mark = war.Mark;
        war.Finish(won);
        Write(file, war.Write());
        string saves = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file))!, "saves");
        if (Directory.Exists(saves))
        {
            var shelf = new SaveShelf(saves, "", "");
            string[] left = [.. shelf.List().Where(s => !s.Ended && s.Head?.War == mark).Select(s => s.Head!.Match).Distinct()];
            foreach (string match in left) shelf.End(match);
            if (left.Length > 0) Console.WriteLine("The save of this battle is put away, as the game does it.");
        }
        Console.WriteLine($"{(war.Over ? $"THE WAR IS OVER after {war.Round - 1} rounds" : $"Round {war.Round}")}. The player has {war.Holds(CoastWar.Player)} of {Coast.Regions.Length} regions. {file} is written.");
        return 0;
    }

    private static int Wrong(string what) { Console.WriteLine(char.ToUpperInvariant(what[0]) + what[1..] + "."); return 1; }

    private static CoastWar? Read(string file)
    {
        foreach (string path in (string[])[file, file + ".copy"]) if (File.Exists(path) && CoastWar.Read(File.ReadAllText(path)) is { } war)
            {
                if (path != file) Console.WriteLine($"{file} is damaged, so its copy counts, as in the game.");
                return war;
            }
        return null;
    }

    /// <summary>As KeptFile.Write: beside the old one, then in its place, and a second time as a copy.</summary>
    private static void Write(string file, string text)
    {
        foreach (string to in (string[])[file, file + ".copy"])
        {
            string fresh = $"{to}.{Guid.NewGuid():N}.new";
            using (var stream = new FileStream(fresh, FileMode.CreateNew, FileAccess.Write)) { stream.Write(Encoding.UTF8.GetBytes(text)); stream.Flush(true); }
            File.Move(fresh, to, true);
        }
    }

    private static int Show(string file)
    {
        if (Read(file) is not { } war) return Wrong($"{file} is no war that the game could read");
        string Name(int region) => Coast.Regions[region].Name;
        string Who(int power) => power == CoastWar.Player ? $"{war.Powers[power].Country} (the player)" : war.Powers[power].Country;
        Console.WriteLine(war.Over ? $"THE WAR IS OVER: the player has won it after {war.Round - 1} rounds" : $"Round {war.Round}, the war goes on");
        for (int p = 0; p < war.Powers.Length; p++) Console.WriteLine($"  {Who(p)}: {war.Holds(p)} of {Coast.Regions.Length}{(war.Lives(p) ? "" : $", out since round {war.Powers[p].Fell}")}");
        if (war.Over) return 0;
        Console.WriteLine(war.Threat is { } threat ? $"Threat: {Who(war.Posts[threat.From].Owner)} comes from {Name(threat.From)} to {Name(threat.To)}" : "Threat: none");
        if (war.Fight is { } pending) Console.WriteLine($"PENDING: the {(pending.Attack ? "attack on" : "defence of")} {Name(pending.Region)} is chosen and not decided. Only this one can be stepped");
        Console.WriteLine("The player can fight for:");
        foreach (Region region in Coast.Regions)
        {
            if (war.FightFor(region.Number) is not { } fight) continue;
            int[] gets = fight.Attack ? [region.Number, .. war.FallAlong(region.Number)] : war.FallAlong(region.Number);
            Console.WriteLine($"  {(fight.Attack ? "attack" : "DEFEND")} {region.Name}, against {Who(fight.Enemy)}: a win brings {gets.Length}: {string.Join(", ", gets.Select(Name))}");
        }
        return 0;
    }

    /// <summary>warstep WAR.json prove: looks for battles that lead from the first round to exactly this file, with the same steps as above, and compares their set-ups with those in the replays beside it. It writes nothing.</summary>
    private static int Prove(string file)
    {
        if (Read(file) is not { } goal) return Wrong($"{file} is no war that the game could read");
        CoastWar first = CoastWar.Begin(goal.Seed, goal.Powers[0].Country, (BotLevel)(goal.FirstSkill / 100), goal.Powers[0].Colour);
        string wanted = Plain(goal);
        var found = new List<List<(int Region, bool Won, MatchSetup Setup)>>();
        long tried = 0;
        Search(first, []);
        Console.WriteLine($"Round {goal.Round}: {tried} ways tried, {found.Count} lead to exactly this file");
        if (found.Count == 0) return 1;
        string replays = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file))!, "replays");
        int same = 0, other = 0;
        if (Directory.Exists(replays))
            foreach (string path in Directory.GetFiles(replays, "*" + ReplayShelf.Ending))
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (ReplayFile.Front(new MemoryStream(bytes)).Head is not { } head || ReplayFile.Open(bytes, head.Build).Tape?.Setup is not { } played || !goal.HasMark(played.War)) continue;
                if (found.Any(way => way.Any(s => JsonSerializer.Serialize(s.Setup) == JsonSerializer.Serialize(played) && s.Won == (head.Result == ReplayResult.Won)))) same++; else { other++; Console.WriteLine($"  another set-up or result: {Path.GetFileName(path)}, {head.Result}"); }
            }
        Console.WriteLine($"Replays of this war: {same} have the same set-up and result, {other} have not");
        return other == 0 ? 0 : 1;

        // What the player has seen is taken out of the news, and that is all the map changes.
        static string Plain(CoastWar war) { CoastWar copy = CoastWar.Read(war.Write())!; copy.News.Clear(); return copy.Write(); }

        void Search(CoastWar war, List<(int, bool, MatchSetup)> way)
        {
            if (war.Round == goal.Round) { tried++; CoastWar end = CoastWar.Read(war.Write())!; if (goal.Fight is { } f) end.Choose(f.Region); if (Plain(end) == wanted) found.Add([.. way]); return; }
            if (war.Over || war.Wins > goal.Wins || war.Losses > goal.Losses) return;
            string here = war.Write();
            foreach (Region region in Coast.Regions)
                foreach (bool won in (bool[])[true, false])
                {
                    CoastWar next = CoastWar.Read(here)!;
                    if (!next.Choose(region.Number)) break;
                    MatchSetup setup = SetupOf(next);
                    next.Finish(won);
                    // The story only grows: a way that tells another one is wrong already.
                    if (next.Story.Count > goal.Story.Count || !next.Story.SequenceEqual(goal.Story.Take(next.Story.Count))) continue;
                    Search(next, [.. way, (region.Number, won, setup)]);
                }
        }
    }

    // ---- wholewar ----

    private sealed record Round(int Number, int Region, bool Attack, string Enemy, BotLevel Level, int Skill, bool Capital, int OwnGifts, int Gifts, bool Won, bool Open, double Minutes, int[] Holds);

    // wholewar N LEVEL [player=Medium] [seed=1] [rule=best|random|first] [odds=P] [length=20] [last=fight] [quiet]
    /// <summary>
    /// Whole wars. A line for each battle (B), then one for each war (W), as "name=value", so that a script can read them. With odds= nobody plays: the
    /// player wins each battle with this probability, and it lasts "length" minutes.
    /// </summary>
    public static int Whole(string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        if (args.Length < 2 || !int.TryParse(args[0], out int wars) || !Enum.TryParse(args[1], true, out BotLevel start)) { Console.WriteLine("wholewar N LEVEL [player=LEVEL] [seed=K] [rule=best|random|first] [odds=P] [length=MINUTES] [quiet]"); return 1; }
        BotLevel player = Enum.Parse<BotLevel>(Word("player", "Medium"), true);
        ulong seed = ulong.Parse(Word("seed", "1"));
        string rule = Word("rule", "best");
        if (rule is not ("best" or "random" or "first")) return Wrong($"rule={rule} is none of best, random, first");
        double odds = double.Parse(Word("odds", "-1"), CultureInfo.InvariantCulture), length = double.Parse(Word("length", "20"), CultureInfo.InvariantCulture);
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        bool fightLast = Word("last", "") == "fight"; // with odds: only the last battles are played
        for (int n = 0; n < wars; n++)
        {
            ulong number = seed + (ulong)n;
            // Seeds of the game are the clock at which the map was opened: large numbers far apart serve as well as these.
            CoastWar war = CoastWar.Begin(number * 7919, Country.All[(int)(number % (ulong)Country.All.Count)].Id, start);
            var dice = new Random((int)(number % int.MaxValue));
            var rounds = new List<Round>();
            string begins = string.Join('/', Enumerable.Range(0, war.Powers.Length).Select(war.Holds));
            while (!war.Over && rounds.Count < MostRounds)
            {
                Fight fight = war.FightFor(Choice(war, rule, dice))!;
                war.Choose(fight.Region);
                (int round, int skill, BotLevel level, bool capital) = (war.Round, war.Skill, war.LevelOf(fight), fight.Attack && war.IsCapital(fight.Region));
                (int own, int gifts) = (war.AidsOf(CoastWar.Player, fight.Region).Length, war.EnemyAids(fight).Length);
                int bases = war.IsLast ? war.Bases.Length : 0, left = war.IsLast ? war.Standing.Length : 0;
                (bool won, bool open, double minutes) = odds >= 0 && !(fightLast && war.IsLast) ? (dice.NextDouble() < odds, false, length) : Play(war, player, MostMinutes);
                war.Finish(won);
                rounds.Add(new Round(round, fight.Region, fight.Attack, war.Powers[fight.Enemy].Country, level, skill, capital, own, gifts, won, open, minutes, [.. Enumerable.Range(0, war.Powers.Length).Select(war.Holds)]));
                if (!args.Contains("quiet"))
                {
                    Round r = rounds[^1];
                    Console.WriteLine($"B war={number} round={r.Number} region={Coast.Regions[r.Region].Id} what={(r.Attack ? "attack" : "defend")} enemy={r.Enemy} level={r.Level} skill={r.Skill} capital={(r.Capital ? 1 : 0)} gifts={r.OwnGifts}/{r.Gifts} won={(r.Won ? 1 : 0)} open={(r.Open ? 1 : 0)} minutes={r.Minutes:F1} last={left}/{bases} holds={string.Join('/', r.Holds)}");
                }
            }
            int all = Coast.Regions.Length;
            // The round after which somebody, and the player, had so many regions for the first time, or 0.
            int First(int regions, bool his) => rounds.FirstOrDefault(r => (his ? r.Holds[CoastWar.Player] : r.Holds.Max()) >= regions)?.Number ?? 0;
            Console.WriteLine($"W war={number} start={start} player={(odds >= 0 ? $"odds{odds}" : player.ToString())} rule={rule} enemies={war.Powers.Length - 1} begins={begins} end={(war.Over ? "won" : "givenup")} rounds={rounds.Count} minutes={rounds.Sum(r => r.Minutes):F0} won={rounds.Count(r => r.Won)} lost={rounds.Count(r => !r.Won)} open={rounds.Count(r => r.Open)}"
                + $" half={First((all + 1) / 2, false)} third2={First((2 * all + 2) / 3, false)} ownhalf={First((all + 1) / 2, true)} own2={First((2 * all + 2) / 3, true)} holds={string.Join(',', rounds.Select(r => r.Holds[CoastWar.Player]))} largest={string.Join(',', rounds.Select(r => r.Holds.Skip(1).Max()))} regions={string.Join(',', rounds.Select(r => r.Region))} levels={string.Join(',', rounds.Select(r => r.Level))} skills={string.Join(',', rounds.Select(r => r.Skill))} results={string.Concat(rounds.Select(r => r.Won ? 'w' : 'l'))}");
        }
        return 0;
    }

    private static int Choice(CoastWar war, string rule, Random dice)
    {
        int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null)];
        if (rule == "first") return open[0];
        if (rule == "random") return open[dice.Next(open.Length)];
        // Most regions from a win, one less when an own region falls meanwhile, which the map says beforehand. Then the weakest enemy: his level, what he brings, how much he holds.
        return open.OrderByDescending(r => war.FallAlong(r).Length + (war.CanAttack(r) ? 1 : 0) - (war.Undefended(r) is { Holds: false } ? 1 : 0))
            .ThenBy(r => war.LevelOf(war.FightFor(r)!)).ThenBy(r => war.EnemyAids(war.FightFor(r)!).Length).ThenBy(r => war.Holds(war.FightFor(r)!.Enemy)).First();
    }
}
