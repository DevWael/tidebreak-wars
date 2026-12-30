using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=rivals: the page RIVALS, one press on a portrait, and what the commanders remember.
public partial class SelfTest
{
    private async Task CheckRivals()
    {
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        RivalCard Card(string country) => Find<RivalCard>(main).Single(c => c.Rivalry.Country == country && !c.IsQueuedForDeletion());

        // ---- The match of each rival ----

        RivalMatch[] matches = [.. RivalMatch.All];
        Check("every rival has a match of its own, on a map that can be chosen", matches.Length == Country.All.Count && matches.All(m => MatchChoice.Open.Any(o => o.Title == m.Map)) && matches.Select(m => m with { Country = "" }).Distinct().Count() == matches.Length);
        Check("the match of a rival is known again", matches.All(m => matches.Count(o => o.Is(MatchChoice.Rival(m, 7))) == 1 && m.Is(MatchChoice.Rival(m, 7))));
        Check("both start near each other", matches.All(m => MatchChoice.Rival(m, 7).Players is [{ Start: { } a, Colour: { } one }, { Start: { } b, Colour: { } other }] && one != other && MatchChoice.PairsOf(m.Map, true).Any(p => (p.One - 1, p.Other - 1) == (Math.Min(a, b), Math.Max(a, b)) || (p.One - 1, p.Other - 1) == (Math.Max(a, b), Math.Min(a, b)))));

        // ---- The page ----

        SampleRecord.Use(SampleRecord.SomeRivals());
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowHome();
            await Frames(4);
            Check($"the first screen has room for the rivals, size {size}", FindButton(main, "Rivals") != null && Fits() && Inside());
            Shoot($"rivals-home-{size}");
            await Press("Rivals");
            await Frames(8);
            Rect2 screen = GetViewport().GetVisibleRect();
            RivalCard[] cards = [.. Find<RivalCard>(main)];
            Check($"all ten are seen at once, size {size}", cards.Length == 10 && cards.All(c => screen.Encloses(c.GetGlobalRect())) && Fits() && Inside());
            Shoot($"rivals-page-{size}");
        }
        Check("the score, who leads and who wants a revenge", Card("egypt") is { Score: "2 : 1", Rivalry: { Standing: Standing.Ahead, WantsRevenge: true } } && Card("russia") is { Score: "1 : 3", Rivalry.Standing: Standing.Behind } && Card("ukraine") is { Score: "", Rivalry.Standing: Standing.Unmet });
        Check("whoever lost last speaks first", Card("egypt") is { Speaks: true, Says: not "" } && Find<RivalCard>(main).Count(c => c.Speaks) == 1);
        await Press("Hard");
        await Click(Find<Button>(main).Single(b => b.Name == "Own-germany").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("the own commander stands there as himself, and is no rival", Find<RivalCard>(main).Where(c => !c.IsQueuedForDeletion()).All(c => c.Mine == (c.Rivalry.Country == "germany") && c.Disabled == c.Mine));
        MatchChoice.LoadAgain();
        Check("level and country are kept", MatchChoice.RivalLevel == BotLevel.Hard && MatchChoice.Country == "germany");
        MatchSetup usual = MatchChoice.Setup(5); // after reading: the test itself plays on a map that nobody can choose
        Settings.SetRivalsRemember(false);
        Settings.Reread();
        Check("the switch is kept", !Settings.RivalsRemember);
        Settings.SetRivalsRemember(true);

        // The same page from right to left: nothing may stand beside its card.
        Settings.SetLanguage(Language.Find("ar")!);
        main.ShowRivals();
        await Frames(8);
        Check("from right to left every portrait stands in its card", Find<RivalCard>(main).Where(c => !c.IsQueuedForDeletion()).All(c => Find<CommanderFace>(c).Single().GetGlobalRect() is var face && face.GetCenter().DistanceTo(c.GetGlobalRect().GetCenter()) < 12) && Fits() && Inside());
        Shoot("rivals-page-ar");
        Settings.SetLanguage(Language.All[0]);
        main.ShowRivals();
        await Frames(4);

        // ---- One press ----

        await Click(Card("iran").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        MatchSetup setup = Running()!.Match.Setup;
        Check("one press starts the match of this rival", setup is { Map: "Ember Island", Hour: DayChoice.Night, Players: [{ Computer: null, Country: "germany" }, { Computer: BotLevel.Hard, Country: "iran" }] } && RivalMatch.Of("iran")!.Is(setup));
        Check("and she remembers", setup.Players[1].Memory is { Air: > Recall.Least, About: 0 } brings && brings == Rivalry.Of(Records.Book.Matches, "iran").Remembers(0) && setup.Players[0].Memory == null);
        Check("a usual match stays as it was chosen", MatchChoice.Setup(5) is var now && now.Map == usual.Map && now.Hour == usual.Hour && now.Sea == usual.Sea && now.Players[1].Computer == usual.Players[1].Computer);

        // ---- At the loading screen and at the end ----

        Battle battle = Running()!;
        HideWorld(battle);
        string file = ProjectSettings.GlobalizePath(SampleRecord.Path);
        int before = Records.Book.Matches.Count;
        await End(0);
        Check("the win counts, and the rival takes notes home", Records.Book.Matches.Count == before + 1 && Rivalry.Of(Records.Book.Matches, "iran") is { Won: 1, Lost: 2, WantsRevenge: true, Best: BotLevel.Hard, Last.Note.Seen.Teaches: true });
        Check("the result has her line and the new score", Find<LastWordCard>(main).Single() is { Rival: { } told } word && word.Says == Remark.Of("iran", "after", "beaten") && RivalScore.Of(told.Rivalry) == "1 : 2" && Fits() && Inside(), Find<LastWordCard>(main).SingleOrDefault()?.Says ?? "");
        Shoot("rivals-result");

        // ---- Again ----

        Check("after a match of a rival the way leads back to the rivals", FindButton(main, "Rivals") != null && FindButton(main, "Change set-up") == null);
        await Press("Play again");
        await Frames(3);
        Check("she speaks on the loading screen, and the score stands there", Find<CommanderPoster>(main).Single(p => p.Name == "Poster") is { Says: not "", Rivalry: { } known } poster && RivalScore.Of(known) == "1 : 2" && poster.Says == RivalTalk.Before(known, known.Remembers(0)) && Fits() && Inside());
        Shoot("rivals-loading");
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        MatchSetup second = Running()!.Match.Setup;
        Check("again is the same match with new dice", RivalMatch.Of("iran")!.Is(second) && second.Players[0].Country == "germany" && second.Players[1].Computer == BotLevel.Hard);
        Check("and with the newest memory", second.Players[1].Memory is { } newest && newest == Rivalry.Of(Records.Book.Matches, "iran").Remembers(0) && newest != setup.Players[1].Memory, $"{second.Players[1].Memory}");
        battle = Running()!;
        HideWorld(battle);
        await End(0);
        await InTongues("rivals-next", async () => { main.PreviewResult([new Best(BestKind.FirstWin)], [.. Medal.All.Take(3)]); await Frames(40); });
        Check("after a win the golden key leads to the next one who is still to be beaten", RivalCup.Next(BotLevel.Hard, "germany", "iran")?.Country == "france" && FindButton(main, "Next: Solène Courvallon") != null && Find<RivalCup>(main).Any(c => c.IsVisibleInTree()));
        await Press("Next: Solène Courvallon");
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        Check("it is his match, on the same level", RivalMatch.Of("france")!.Is(Running()!.Match.Setup) && Running()!.Level == BotLevel.Hard);
        Check("a win on a harder level counts on the easier ones", Rivalry.All(Records.Book.Matches).Count(r => RivalCup.IsBeaten(r, BotLevel.Easy)) >= Rivalry.All(Records.Book.Matches).Count(r => RivalCup.IsBeaten(r, BotLevel.Hard)));
        battle = Running()!;
        MatchChoice.SetRivalLevel(BotLevel.Admiral);
        main.LoadMatch(MatchChoice.Rival(RivalMatch.Of("iran")!, 9));
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        Check("harder is the same rival, one level up", Running()!.Match.Setup is var third && RivalMatch.Of("iran")!.Is(third) && third.Players[1].Computer == BotLevel.Admiral && MatchChoice.RivalLevel == BotLevel.Admiral);
        Check("the usual level stays", MatchChoice.Level == usual.Players[1].Computer);

        // ---- A usual match, and what must not remember ----

        battle = Running()!;
        HideWorld(battle);
        await End(1);
        Check("a defeat counts for the rival", RivalScore.Of(Find<LastWordCard>(main).Single().Rival!.Value.Rivalry) == "2 : 3");
        Check("after a defeat the same match again is the golden key, and one level less a quiet one", FindButton(main, "Play again") is { } same && same.HasMeta(PadMenus.Main) && FindButton(main, "Play on Hard") is { } less && !less.HasMeta(PadMenus.Main));
        await Press("Play on Hard");
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        Check("easier is the same rival, one level down", Running()!.Match.Setup is var fourth && RivalMatch.Of("iran")!.Is(fourth) && fourth.Players[1].Computer == BotLevel.Hard && MatchChoice.RivalLevel == BotLevel.Hard);
        MatchChoice.SetRivalLevel(BotLevel.Admiral); // as it was: the controller goes on from it below
        battle = Running()!;
        HideWorld(battle);
        await End(1);
        // The most that can stand there: five medals and two pieces of news, in the largest letters.
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.PreviewResult([new Best(BestKind.FirstWin), new Best(BestKind.Row, Count: 4)], [.. Medal.All.Take(5)]);
            await Frames(40);
            Rect2 card = Find<LastWordCard>(main).Last(c => !c.IsQueuedForDeletion()).GetGlobalRect();
            string[] over = [.. Find<Control>(main).Where(c => c.IsVisibleInTree() && c.Name.ToString() is "Medals" or "News" && c.GetGlobalRect().Intersects(card)).Select(c => $"{c.Name} {c.GetGlobalRect()}")]; // no text
            Check($"the strip with the score covers no medal, size {size}", over.Length == 0 && Fits() && Inside(), $"{card} {string.Join(", ", over)}");
            Shoot($"rivals-result-full-{size}");
        }

        main.LoadMatch(MatchSetup.Bases(5, red: BotLevel.Easy).With("usa", "egypt") with { Map = Map.WaddenSea });
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        Check("a usual match has the memory too", Running()!.Match.Setup.Players[1].Memory == Rivalry.Of(Records.Book.Matches, "egypt").Remembers(0) && Running()!.Match.Setup.Players[1].Memory != null);
        battle = Running()!;
        Settings.SetRivalsRemember(false);
        main.LoadMatch(battle.Match.Setup);
        await Frames(3);
        Check("switched off nobody speaks of it", Find<CommanderPoster>(main).Single(p => p.Name == "Poster") is { Says: "" });
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        Check("and nobody remembers, also when the same match begins again", Running()!.Match.Setup.Players.All(p => p.Memory == null));
        Settings.SetRivalsRemember(true);

        // Several enemies: one speaks.
        Settings.SetCommanderTalk(CommanderTalk.Off);
        MatchSetup several = new(3, [new(0, null, Country: "usa"), .. new[] { "france", "russia", "egypt" }.Select(c => new PlayerSetup(1, BotLevel.Easy, Country: c))], Map: "Storm Coast", Mode: MatchMode.Bases); // no text
        Check("with the talk of the commanders off nobody speaks", RivalTalk.Speaker(several) == null);
        Settings.SetCommanderTalk(CommanderTalk.Text);
        Check("of several the one who wants a revenge speaks", RivalTalk.Speaker(Rivalry.Bring(several, Records.Book.Matches)) is { Player: 3, Says: not "" });
        Settings.SetCommanderTalk(CommanderTalk.Voice);
        Check("missions, survival and the challenge of the day have nothing of it", new[] { MissionPlan.All[0].Setup(BotLevel.Easy), MatchSetup.Survive(1, "Storm Coast", BotLevel.Easy).With("usa", "egypt"), several with { Day = 20270101 } }.All(s => RivalTalk.Speaker(s) == null && Rivalry.Bring(s, Records.Book.Matches).Players.All(p => p.Memory == null)));

        // ---- With keys and with a controller ----

        main.ShowRivals();
        await Frames(6);
        await PadTap(JoyButton.DpadRight, 6);
        RivalCard? ringed = Find<RivalCard>(main).FirstOrDefault(c => c.IsHovered());
        Check("the controller begins on the one who wants a revenge", Hand.Ring is { } ring && Find<RivalCard>(main).Any(c => c.GetGlobalRect().Grow(2).Encloses(ring)), $"{Hand.Ring}");
        for (int n = 0; n < 12 && Find<RivalCard>(main).FirstOrDefault(c => c.IsHovered()) is not { Rivalry.Country: "egypt" }; n++) await PadTap(n % 4 == 3 ? JoyButton.DpadDown : n < 8 ? JoyButton.DpadLeft : JoyButton.DpadRight, 6);
        for (int n = 0; n < 4 && Card("egypt") is { } goal && !goal.IsHovered(); n++) await PadTap(JoyButton.DpadRight, 6);
        Check("the cross goes to every portrait, and he speaks", Card("egypt") is { Speaks: true } on && on.IsHovered());
        Shoot("rivals-pad");
        await PadTap(JoyButton.RightShoulder, 4);
        Check("the shoulder buttons change the level", MatchChoice.RivalLevel == BotLevel.Easy);
        battle = Running()!;
        for (int n = 0; n < 6 && !Card("egypt").IsHovered(); n++) await PadTap(n % 2 == 0 ? JoyButton.DpadDown : JoyButton.DpadLeft, 6);
        RivalCard? pressed = Find<RivalCard>(main).FirstOrDefault(c => c.IsHovered());
        string chosen = pressed?.Rivalry.Country ?? "";
        await PadTap(JoyButton.A, 4);
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        Check("one press of the controller starts the match", chosen != "" && RivalMatch.Of(chosen)!.Is(Running()!.Match.Setup), chosen);

        // ---- A record that is broken, and one that is deleted ----

        System.IO.File.AppendAllText(file, "{\"ended\":\"2026-12-2\n\n{\"rivals\":[{\"place\":9,\"seen\":null}]}\nnothing\n");
        Records.Reload();
        main.ShowRivals();
        await Frames(6);
        Check("a broken line harms nothing", Card("egypt").Score == "2 : 1" && Card("iran").Score == "2 : 4");
        await Tap(Key.Escape);
        await Frames(4);
        Check("Esc leads back to the first screen", FindButton(main, "Quick match") != null);
        await Press("Your record");
        await Tap(Key.Delete);
        await Frames(3);
        await Press("Delete");
        await Frames(4);
        main.ShowRivals();
        await Frames(6);
        Check("with the record everything is gone", Find<RivalCard>(main).Count() == 10 && Find<RivalCard>(main).All(c => c is { Score: "", Speaks: false, Says: "" }) && Rivalry.Bring(second, Records.Book.Matches).Players.All(p => p.Memory == null));
        Shoot("rivals-deleted");

        // ---- The tenth ----

        SampleRecord.Use(SampleRecord.AllBut("iran"));
        Check("one is left", RivalCup.Next(BotLevel.Easy, "usa")?.Country == "iran" && RivalCup.Next(BotLevel.Medium, "usa")?.Country == "france");
        battle = Running()!;
        main.LoadMatch(MatchChoice.Rival(RivalMatch.Of("iran")!, 11, "usa", BotLevel.Easy));
        await Done(() => Running() is { Paused: false } b && b != battle && !main.HasScreen);
        HideWorld(Running()!);
        await End(0);
        await Seconds(1.5);
        Shoot("rivals-cup");
        Check("who has beaten all ten has the cup, and then the next level calls", Find<RivalCup>(main).Any(c => c.Feast && c.IsVisibleInTree()) && RivalCup.Next(BotLevel.Easy, "usa") == null && FindButton(main, "Play on Medium") != null && Fits() && Inside());
        main.ShowHome();
        await Frames(3);

        // The match is over at once, as if this rival had seen a whole one.
        async Task End(int winner)
        {
            Battle one = Running()!;
            await Frames(3);
            SampleRecord.Remember(one.Match, 1, winner == 0);
            typeof(Match).GetProperty("Winner")!.SetValue(one.Match, winner);
            await Until(() => main.HasScreen && one.Now.Winner >= 0, 900);
            await Until(() => false, 40);
        }
    }
}
