using System.Net;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// Part of --only=languages: the missions with a friend and the war for the coast together, in every language.
public partial class SelfTest
{
    /// <summary>What the two have to do, in the narrow lines of a match, and every mission on the table.</summary>
    private async Task CheckLanguageOfPairs(Language.Tongue tongue)
    {
        string country = MatchChoice.Country, map = MatchChoice.Plan.Title;
        bool bases = MatchChoice.Bases;
        var wrong = new List<string>();
        float mine = 430 - 74 - Look.Wide("10:00", 26, Look.Title) - 14, his = 430 - 84 - Look.Wide("10:00", 18, Look.Strong) - 10; // as the goals are painted
        foreach (MissionPlan plan in MissionPlan.Two)
        {
            foreach (string goal in plan.Goals.Select(g => T(g.Text)))
            {
                if (Look.Wide(goal, 16, Look.Title) > mine) wrong.Add($"the goal '{goal}' needs {Look.Wide(goal, 16, Look.Title):F0} and has {mine:F0}");
                if (Look.Wide(goal, 14, Look.Strong) > his) wrong.Add($"the goal of a friend '{goal}' needs {Look.Wide(goal, 14, Look.Strong):F0} and has {his:F0}");
            }
            // Three lines are read at a glance.
            wrong.AddRange(plan.Events.SelectMany(e => e.Do).Where(d => d.Say != null && CommanderCard.LinesOf(T(d.Text!)) > 3).Select(d => $"too long to say: '{T(d.Text!)}'"));
        }
        Campaign.Pretend([.. MissionPlan.All.Concat(MissionPlan.Two).Select(m => (m.Id, BotLevel.Medium, 900))]);
        foreach (int size in (int[])[2, 4])
        {
            Video.Set(Setting.InterfaceSize, size);
            foreach (MissionPlan plan in MissionPlan.Two)
            {
                if (size == 2 && plan.Id != "nine4two") continue; // the largest letters are the hard case
                SampleTable table = SampleTable.Set(plan.Id);
                AddChild(table);
                main.ShowForPictures(table.Host);
                await Frames(5);
                Look.Written.Clear();
                await Frames(1);
                string where = $"the table of {plan.Id}, size {size}";
                wrong.AddRange(Outside().Select(w => $"{where}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {where}");
                Shoot($"{tongue.Id}-table-{plan.Id}{(size == 4 ? "-large" : "")}");
                main.ShowHome();
                table.QueueFree();
                await Frames(2);
            }
        }
        Video.Set(Setting.InterfaceSize, 2);
        Campaign.Pretend();
        MatchChoice.SetBases(bases);
        MatchChoice.SetMap(map);
        MatchChoice.SetCountry(country);
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: every text of the missions with a friend fits", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));
    }

    /// <summary>The coast of several friends as a guest sees it: a region, and the end of the war. Then the same as the host.</summary>
    private async Task CheckLanguageOfWarTogether(Language.Tongue tongue)
    {
        var wrong = new List<string>();
        GetViewport().Disable3D = true;
        CoastScreen? Coastal() => Find<CoastScreen>(main).LastOrDefault(s => !s.IsQueuedForDeletion());
        Alliance war = Alliance.Begin(9, "france", BotLevel.Medium);
        for (int n = 0; n < 4; n++) CoastSample.Round(war, n);
        var host = new Mate(TogetherScreen.Ready(Session.Host(new UdpCarrier(onlyHere: true), Passport.New("Sami", "france"), TogetherScreen.WarTable(war), version: Main.Version))); // no text
        AddChild(host);
        Session guest = TogetherScreen.Ready(Session.Join(new UdpCarrier(onlyHere: true), new IPEndPoint(IPAddress.Loopback, host.Session.Port), Passport.New("Nour", "egypt"), version: Main.Version)); // no text
        if (!await Soon(() => { guest.Look(); return guest.Stage == Phase.Table && guest.War != null; })) wrong.Add("no guest at the table of the war");
        main.ShowForPictures(guest);
        await Soon(() => Coastal() is { Plays: true });
        await Tap(Key.Space);
        await Frames(4);
        await Both("war-region", () => Coastal()!.Choose(CoastSample.Best(guest.War!.War)));
        Alliance won = Alliance.Begin(7, "egypt", BotLevel.Medium);
        int rounds = 0;
        while (rounds < 80 && !won.War.Over && !won.War.IsLast) CoastSample.Round(won, rounds++);
        // The page of the last battle, and then the end.
        host.Session.SetWar(Alliance.Read(won.Write())!);
        if (!won.War.IsLast || !await Soon(() => guest.War!.War.IsLast && Coastal() is { Plays: true })) wrong.Add("the last battle did not come");
        await Both("war-last", () => { for (int n = 0; n < 40 && Coastal()!.Plays; n++) Coastal()!.Hurry(); });
        if (Find<Control>(main).All(c => c.Name != "Last" || !c.IsVisibleInTree())) wrong.Add("the last battle has no page");
        while (rounds < 80 && !won.War.Over) CoastSample.Round(won, rounds++);
        host.Session.SetWar(won);
        await Soon(() => guest.War!.War.Over && Coastal() is { Plays: true });
        await Both("war-end", () => { Coastal()!.Hurry(); if (Coastal()!.Plays) Coastal()!.Hurry(); }); // to the end of the film of the war
        if (!Find<VBoxContainer>(main).Any(g => g.Name == "Beaten" && g.IsVisibleInTree())) wrong.Add("the end of the war did not come");
        main.ShowHome();
        await Frames(3);
        host.Session.Dispose();
        host.QueueFree();
        GetViewport().Disable3D = false;
        await Frames(2);
        foreach (string name in (string[])["Sami", "Nour", "Lena"]) { Language.Around.RemoveWhere(text => text.Contains(name, StringComparison.OrdinalIgnoreCase)); Texts.Missing.Remove(name); } // nobody translates a person
        string[] all = [.. wrong.Distinct()];
        Check($"{tongue.English}: the war for the coast together fits its pages", all.Length == 0, "\n     " + string.Join("\n     ", all.Take(60)));

        async Task Both(string page, Action open)
        {
            foreach (int size in (int[])[4, 2])
            {
                Video.Set(Setting.InterfaceSize, size);
                await Frames(6);
                open();
                await Frames(12);
                Look.Written.Clear();
                await Frames(1);
                wrong.AddRange(Outside().Select(w => $"{page}, size {size}: {w}"));
                if (!Fits() || !Inside()) wrong.Add($"does not fit: {page}, size {size}");
                Shoot($"{tongue.Id}-{page}{(size == 4 ? "-large" : "")}");
            }
        }
        async Task<bool> Soon(Func<bool> done)
        {
            for (ulong last = Time.GetTicksMsec() + 20_000; Time.GetTicksMsec() < last;) { if (done()) return true; await Frames(1); }
            return done();
        }
    }
}
