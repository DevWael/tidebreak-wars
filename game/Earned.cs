using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, for tools/breaker_files.py: says in one line what the player has earned, as the game reads it from its files after a start like every other.
///   --earned=tell      only that
///   --earned=fill      earns something of every kind first
///   --earned=more      earns one more of each and tells each one as soon as it is written, until somebody ends the program
///   --earned=one:N:M:R  is one of two games that are open at the same time: it reads its files, waits N s and wins mission M and all rounds up to R
/// It writes to the files of the player, so it is only for a folder of its own (XDG_DATA_HOME).
/// </summary>
internal sealed partial class Earned(Main main, string what) : Node
{
    public override async void _Ready()
    {
        for (int n = 0; n < 5; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            if (what == "fill") Fill();
            if (what.Split(':') is ["one", var wait, var mission, var round]) // no text
            {
                GD.Print("OPEN " + Told); // no text
                await ToSignal(GetTree().CreateTimer(wait.ToFloat()), SceneTreeTimer.SignalName.Timeout);
                Win(MissionPlan.All[mission.ToInt()].Id, 6);
                while (Conquests.Current is { } war && war.Round < round.ToInt()) Round(war);
                Records.Book.Add(SampleRecord.Match(new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc).AddMinutes(mission.ToInt()), 5, "egypt", "russia", "Storm Coast", "Hard", "Bases", true, 600)); // no text
            }
            for (int n = 1; what == "more"; n++)
            {
                Win(MissionPlan.All[n % 20].Id, 1000 - n);
                Best(100 + n);
                Records.Book.Add(SampleRecord.Match(new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc).AddMinutes(n), (ulong)n, "egypt", "russia", "Storm Coast", "Hard", "Bases", true, 600)); // no text
                if (Conquests.Current is { Over: false } mine) Round(mine); else Conquests.Set(War.Begin((ulong)n + 100, "egypt", BotLevel.Medium));
                Settings.SetVolume(0, n % 100 / 100f);
                GD.Print($"MORE waves={100 + n} record={Records.Book.Matches.Count} round={Conquests.Current?.Round}"); // no text
                if (n % 10 == 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            GD.Print("EARNED " + Told);
        }
        catch (Exception problem) { GD.PrintErr($"EARNED FAIL {problem}"); }
        main.Notification((int)Node.NotificationWMCloseRequest); // as a player does it
    }

    private static void Win(string mission, int seconds, int stars = 0) => Campaign.Earn(mission, BotLevel.Hard, seconds, stars);
    private static void Best(int waves) => SharedBest.Keep("Storm Coast", BotLevel.Hard, 2, false, waves); // no text
    private static void Round(War war)
    {
        war.Choose(TidebreakWars.Conquest.Coast.Regions.Select(r => r.Number).First(r => war.FightFor(r) != null));
        Conquests.End(war, true);
    }

    private static void Fill()
    {
        for (int n = 0; n < 4; n++) Win(MissionPlan.All[n].Id, 500 + n);
        Win(MissionPlan.Sharp[0].Id, 90, 7);
        Best(17);
        foreach (var match in SampleRecord.Varied(37)) Records.Book.Add(match);
        War war = War.Begin(7, "egypt", BotLevel.Medium);
        Conquests.Set(war);
        for (int n = 0; n < 4; n++) Round(war);
        Alliance both = Alliance.Begin(9, "egypt", BotLevel.Medium);
        Friend[] friends = [new(1, "Lina", "egypt", 0), new(2, "Omar", "france", 7)]; // no text
        for (int n = 0; n < 3; n++)
        {
            both.Choose(TidebreakWars.Conquest.Coast.Regions.Select(r => r.Number).First(r => both.War.FightFor(r) != null), friends);
            both.Finish(both.War.Mark, true, [new Conquest.Deed(0, 5, 2), new Conquest.Deed(1, 4, 3)]);
        }
        Wars.Keep(both);
        Evenings.Keep(Evening.New(Evenings.Now).With(new Played(Way.Versus, "Storm Coast", 1, 600, [1, 2], [1]), [new Companion(1, "Lina"), new Companion(2, "Omar")], Evenings.Now)); // no text
        Identity.SetName("Lina"); // no text
        OwnShelf.Save("one", OwnSample.Ten, null);
        Settings.SetVolume(0, 0.4f);
        Video.Set(Setting.InterfaceSize, 2);
        MatchChoice.SetCountry("france");
        SaveHead head = new() { Kind = SaveKind.Quick, Match = "one", Map = "Storm Coast", Mode = nameof(MatchMode.Bases), Tick = 500, Players = [new(0, "egypt"), new(1, "russia", "Hard")] }; // no text
        if (Saves.Shelf.Save(head, [], [], []) is { } wrong) GD.PrintErr(wrong);
    }

    private static string Told => $"missions={MissionPlan.All.Count(m => Campaign.Won(m) != null)} stars={Campaign.Stars} waves={SharedBest.Of("Storm Coast", BotLevel.Hard, 2, false)} record={Records.Book.Matches.Count} medals={Records.Book.Medals.Count(m => m.Won != null)} round={Conquests.Current?.Round ?? 0} wars={Wars.All.Sum(w => w.Rounds.Count)} evenings={Evenings.All.Count} key={Identity.Passport.Key:x16} name={Identity.Name} own={OwnShelf.All.Count} saves={Saves.Shelf.List().Count(s => s.Trouble == SaveTrouble.None)} volume={Settings.Volume(0):0.00} size={Video.Get(Setting.InterfaceSize)} country={MatchChoice.Country}"; // no text
}
