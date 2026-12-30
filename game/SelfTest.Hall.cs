using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The choice of the own country with its army, and that nobody fights himself. docs/ten-countries.md
public partial class SelfTest
{
    private async Task CheckHall()
    {
        SetupScreen setup = Find<SetupScreen>(main).Single();
        (string country, string enemy) = (MatchChoice.Country, MatchChoice.Enemy);
        MatchChoice.SetCountry("egypt");
        MatchChoice.SetEnemy("france");
        main.ShowStart();
        await Frames(3);
        setup = Find<SetupScreen>(main).Single(s => !s.IsQueuedForDeletion());
        await HitKey("OwnCountry");
        CountryHall Hall() => Find<CountryHall>(main).Single(h => h.IsVisibleInTree() && !h.IsQueuedForDeletion());
        OwnThings Own() => Find<OwnThings>(main).Single(h => h.IsVisibleInTree() && !h.IsQueuedForDeletion());
        Check("the panel of the own country begins with its army", Hall().Shows?.Id == "egypt" && Fits());
        Check("the pictures of all ten armies are there", await SoonIs(() => Hall().Ready_) && Nation.All.All(n => ResourceLoader.Exists($"res://assets/menu/army-{n.Id}.webp")));
        var wrong = new List<string>();
        foreach (Nation nation in Nation.All)
        {
            Input.WarpMouse(GetViewport().GetScreenTransform() * setup.KeyOf(nation.Id).GetGlobalRect().GetCenter());
            if (!await SoonIs(() => Hall().Shows == nation, 5)) wrong.Add($"{nation.Id}: {Hall().Shows?.Id}"); // on a busy computer the pointer comes some pictures later
            if (Own().All.Count < 6 || Own().All.Any(t => t.Army != nation.Id || Look.Portrait(t) == null)) wrong.Add($"{nation.Id}: things");
            if (nation.Gifts.Count is 0 or > 2) wrong.Add($"{nation.Id}: {nation.Gift}");
        }
        Check("the mouse on a flag shows that army, and what only it has", wrong.Count == 0, string.Join("; ", wrong));
        Check("nobody is told of an advantage that he cannot feel", Nation.All.All(n => !System.Text.RegularExpressions.Regex.IsMatch(n.Gift, @"\b[1-4]%")));
        Shoot("setup-hall");
        await Click(setup.KeyOf("france").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("who takes the country of a computer gives it the one he leaves", (MatchChoice.Country, MatchChoice.Enemy) == ("france", "egypt"), $"{MatchChoice.Country}, {MatchChoice.Enemy}");
        await Tap(Key.Escape);
        await Frames(2);
        await HitKey("Country1");
        Check("no computer can take the own country", setup.KeyOf("france").Disabled && Nation.All.Count(n => !setup.KeyOf(n.Id).Disabled) == 9);
        await Tap(Key.Escape);
        MatchChoice.SetCountry("usa");
        MatchChoice.SetEnemy("usa"); // as an old file can say it
        Check("nobody meets his own commander", Enumerable.Range(1, 60).All(n => MatchChoice.Setup((ulong)n).Players[1].Country != "usa"));
        MatchChoice.SetCountry(country);
        MatchChoice.SetEnemy(enemy);
        main.ShowStart();
        await Frames(3);
    }
}
