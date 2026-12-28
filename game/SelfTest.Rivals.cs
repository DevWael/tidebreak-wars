using Godot;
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
        MatchChoice.LoadAgain();
        Check("level and country are kept", MatchChoice.RivalLevel == BotLevel.Hard && MatchChoice.Country == "germany");
        MatchSetup usual = MatchChoice.Setup(5); // after reading: the test itself plays on a map that nobody can choose
        Settings.SetRivalsRemember(false);
        Settings.Reread();
        Check("the switch is kept", !Settings.RivalsRemember);
        Settings.SetRivalsRemember(true);

        // ---- One press ----

        await Click(Card("iran").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        await Done(() => Running() is { Paused: false } && !main.HasScreen);
        MatchSetup setup = Running()!.Match.Setup;
        Check("one press starts the match of this rival", setup is { Map: "Ember Island", Hour: DayChoice.Night, Players: [{ Computer: null, Country: "germany" }, { Computer: BotLevel.Hard, Country: "iran" }] } && RivalMatch.Of("iran")!.Is(setup));
        Check("and she remembers", setup.Players[1].Memory is { Air: > Recall.Least, About: 0 } brings && brings == Rivalry.Of(Records.Book.Matches, "iran").Remembers(0) && setup.Players[0].Memory == null);
        Check("a usual match stays as it was chosen", MatchChoice.Setup(5) is var now && now.Map == usual.Map && now.Hour == usual.Hour && now.Sea == usual.Sea && now.Players[1].Computer == usual.Players[1].Computer);
    }
}
