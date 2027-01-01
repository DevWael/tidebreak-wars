using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=daily: a year of days, today's challenge with one click, its result, the calendar and an older day.
public partial class SelfTest
{
    private async Task CheckDaily()
    {
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        async Task Hit(string name)
        {
            await Click(Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(4);
        }

        // ---- The days ----

        Daily[] year = [.. Enumerable.Range(0, 366).Select(n => Daily.Of(Daily.First.AddDays(n)))];
        string[] wrong = [.. year.SelectMany(d => DailyCheck.Wrong(d, built: false).Select(w => $"{d.Date:yyyy-MM-dd} {w}"))];
        Check("in a year of days the special rules go together", wrong.Length == 0, string.Join("; ", wrong.Take(5)));
        Check("every special rule, map, country and level comes up", Enum.GetValues<Twist>().All(t => year.Count(d => d.Twists.Contains(t)) >= 6) && Daily.Maps.All(m => year.Count(d => d.Setup.Map == m) > 60)
            && Country.All.All(c => year.Count(d => d.Setup.Players[0].Country == c.Id) > 30) && Enum.GetValues<BotLevel>().All(l => year.Count(d => d.Level == l) > 30));
        Check("no map, country or special rule comes on two days running", year.Zip(year.Skip(1)).All(p => p.First.Setup.Map != p.Second.Setup.Map && p.First.Setup.Players[0].Country != p.Second.Setup.Players[0].Country && !p.First.Twists.Intersect(p.Second.Twists).Any()));
        // The same day for everybody and for ever: whoever changes how a day is made changes the days that people have played. docs/daily.md
        Daily one = Daily.Of(new DateOnly(2027, 1, 1));
        string[] told = [.. Enumerable.Range(0, KnownDays.Length).Select(n => Daily.Of(one.Date.AddDays(n))).Select(d => $"{d.Setup.Seed} {d.Setup.Map} {string.Join(",", d.Setup.Players.Select(p => $"{p.Country}/{p.Computer}/{p.Start}"))} {string.Join(",", d.Twists)}")];
        Check("the first days of 2027 are what they always were, some on each map", told.SequenceEqual(KnownDays), "\n     " + string.Join("\n     ", told));
        // From February 1, 2027 on a day takes its start places from the lists of today. Before that from MatchChoice.OldStarts.cs.
        Daily[] later = [.. Enumerable.Range(0, 60).Select(n => Daily.Of(new DateOnly(2027, 2, 1).AddDays(n))).Where(d => d.Setup.Players.Length == 2)];
        Check("from February 2027 on the challenge has the new start places", later.Length > 20 && later.All(d => MatchChoice.PairsOf(d.Setup.Map, d.Setup.Mode == MatchMode.Bases).Any(p => d.Setup.Players.Select(s => s.Start ?? -1).Order().SequenceEqual(new[] { p.One - 1, p.Other - 1 }.Order()))));
        MatchChoice.SetMap("Great Delta");
        MatchChoice.SetSurvival(true);
        Check("what the player has chosen changes nothing", Daily.Of(one.Date).Setup is var again && again.Seed == one.Setup.Seed && again.Players.SequenceEqual(one.Setup.Players) && again.Map == one.Setup.Map);
        MatchChoice.SetBases(true);
        Check("every day has dice of its own", year.Select(d => d.Setup.Seed).Distinct().Count() == year.Length);
        Check("a number leads back to its day", year.All(d => Daily.DateOf(d.Setup.Day) == d.Date) && Daily.DateOf(0) == null && Daily.DateOf(20270230) == null);

        // ---- Two clicks ----

        // A Tuesday, one against one, so that the test is quick.
        Daily.Pretended = Enumerable.Range(20, 60).Select(n => Daily.First.AddDays(n)).First(d => d.DayOfWeek == DayOfWeek.Tuesday && Daily.Of(d) is { Setup: { Players.Length: 2, Mode: MatchMode.Bases } });
        DateOnly today = Daily.Today;
        SampleRecord.Use(SampleRecord.SomeDays());
        SampleSaves.Use(9);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowHome();
            await Frames(4);
            Check($"the first screen has room for the day, size {size}", FindButton(main, "Daily challenge") != null && Fits() && Inside());
            Shoot($"daily-home-{size}");
        }
        MatchSetup kept = MatchChoice.Setup(5);
        await Press("Daily challenge");
        await Frames(3);
        await Press("START");
        await Frames(2);
        Shoot("daily-loading");
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        Battle battle = Running()!;
        MatchSetup setup = battle.Match.Setup;
        Check("two clicks play the match of the day", setup.Day == Daily.NumberOf(today) && setup.Seed == Daily.Of(today).Setup.Seed && setup.Players[0] is { Computer: null, Colour: { } own } && own == MatchChoice.Colour, $"{setup.Day}");
        await Tap(Key.Escape);
        await Frames(4);
        string special = DailyFace.TwistsOf(setup);
        Check("the menu of the match has the special rules", special != "" && Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l) == special) && Fits() && Inside(), special);
        Shoot("daily-pause");
        await Tap(Key.Escape);
        await Frames(2);

        // ---- The result ----

        battle.Paused = true;
        await Frames(3);
        typeof(Match).GetProperty("Winner")!.SetValue(battle.Match, 0);
        battle.Paused = false;
        await Until(() => main.HasScreen && battle.Now.Winner >= 0, 600);
        await Frames(4);
        DayResult? result = Days.Of(Records.Book.Matches).GetValueOrDefault(setup.Day);
        Check("the win is in the record, under its day", battle.Now.Winner == 0 && result is { Won: true, Seconds: > 0, Played: 1 }, $"{battle.Now.Winner} {result}");
        Check("a day is neither harder nor changed", FindButton(main, "Change set-up") == null && FindButton(main, "Play on Medium") == null && FindButton(main, "Play again") != null && Fits() && Inside());
        Check("after a won day the golden key is the calendar", FindButton(main, "Calendar") is { } days && FindButton(main, "Play again") is { } anew && days.GetGlobalRect().Position.X > anew.GetGlobalRect().Position.X && days.Size.Y > anew.Size.Y);
        Check("the page shows its tick among the last days", Find<HBoxContainer>(main).Any(b => b.Name == "Days" && b.IsVisibleInTree()));
        Shoot("daily-result");
        await InTongues("daily-end", async () => { main.PreviewResult([], []); await Frames(30); });

        // ---- The calendar ----

        await Press("Calendar");
        await Frames(4);
        DailyScreen Page() => Find<DailyScreen>(main).Last(s => !s.IsQueuedForDeletion());
        int row = Days.Row(Days.Of(Records.Book.Matches), today);
        Check("the calendar opens at the day that was played, and the row has grown", Page().Chosen == today && row == 6 && Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l) == "6 days in a row"), $"{Page().Chosen} {row}");
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            Check($"the calendar fits, size {size}", Fits() && Inside());
            Shoot($"daily-calendar-{size}");
        }
        if (today.Day < DateTime.DaysInMonth(today.Year, today.Month)) Check("tomorrow is closed", Find<Button>(main).Single(b => b.Name == $"Day{today.Day + 1}" && b.IsVisibleInTree()).Disabled);
        while (Page() is var page && Find<Button>(page).Single(b => b.Name == "Before") is { Disabled: false }) await Hit("Before");
        Check("the calendar goes back to the first month and no further", Find<Label>(main).Any(l => l.IsVisibleInTree() && Plain(l) == Records.MonthOf(Daily.First).Caps()));
        await Hit("Day2");
        Check("an older day can be chosen", Page().Chosen == new DateOnly(2026, 12, 2));
        await Press("START");
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        Check("and played", Running()!.Match.Setup.Day == 20261202);
        Check("the player's own choice is untouched", MatchChoice.Setup(5) with { Players = kept.Players } == kept);
        Daily.Pretended = null;
        main.ShowHome();
        await Frames(3);
    }

    private static readonly string[] KnownDays =
    [
        "6733580186417617442 Northern Fjords ukraine//1,egypt/Hard/0 Vents,MapOpen",
        "8489913772628198748 Salt Coast germany//6,ukraine/Hard/7,north-korea/Hard/0,egypt/Hard/1 Allies,Harbour",
        "2801468036464070263 Storm Coast egypt//5,pakistan/Admiral/4 MapOpen,NoShips",
        "4636907676592360618 Northern Fjords north-korea//0,pakistan/Easy/1 Vents,FastSea",
        "704677086817326421 Storm Coast china//4,usa/Easy/5 UnlimitedMoney",
        "6224301725852589139 Great Delta russia//5,france/Medium/6 FastSea,Harbour",
        "253743587165983794 Salt Coast usa//5,iran/Medium/6 MapOpen",
        "3919780835084623923 Northern Fjords france//7,china/Hard/0 NoShips",
    ];
}
