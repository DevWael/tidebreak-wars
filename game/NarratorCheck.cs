using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only, --narrator=FIRST,COUNT[,vents|teams][,few]: whole matches of computers as the player of the first side hears them, much
/// faster than they are played. It prints every line that the narrator speaks; tools/narrator.py counts them.
/// </summary>
public partial class NarratorCheck(Main main, string what) : Node
{
    public override void _Ready()
    {
        Graphics.Set(Quality.Low, 0.1f);
        CallDeferred(MethodName.Run);
    }

    private void Run()
    {
        int failed = 0;
        try { Play(what.Split(',')); }
        catch (Exception problem) { failed = 1; GD.Print("FAIL " + problem); }
        Beside.Quit(GetTree(), failed);
    }

    private void Play(string[] words)
    {
        Settings.SetAnnouncerSaysAll(!words.Contains("few"));
        int first = int.Parse(words[0]);
        for (int n = first; n < first + int.Parse(words[1]); n++)
        {
            // Every country is heard, each against one of the other union.
            Country own = Country.All[n % Country.All.Count];
            Country[] others = [.. Country.All.Where(c => c.Union != own.Union)];
            string enemy = others[n / Country.All.Count % others.Length].Id;
            const BotLevel level = BotLevel.Medium;
            MatchSetup setup = (words.Contains("vents") ? MatchSetup.Duel((ulong)n + 1, level, level) : MatchSetup.Bases((ulong)n + 1, level, level)).With(own.Id, enemy) with { Sea = n % 2 == 0 ? SeaSpeed.Slow : SeaSpeed.Normal };
            // Four, everybody for himself, on the largest map.
            if (words.Contains("teams")) setup = MatchSetup.Teams((ulong)n + 1, Map.PracticeEight, "1v1v1v1", level).With(own.Id, enemy, Country.All[(n + 3) % Country.All.Count].Id, Country.All[(n + 7) % Country.All.Count].Id);
            Battle battle = main.StartMatch(setup);
            battle.ProcessMode = ProcessModeEnum.Disabled; // time goes on only in Rehearse
            int together = 0;
            while (battle.Now.Winner < 0 && battle.Now.Tick < 60 * 60 * Tide.TicksPerSecond)
            {
                battle.Rehearse();
                if (battle.Sounds.Voices.IsSpeaking && battle.Commanders.Speaks != "") together++;
            }
            Voices voices = battle.Sounds.Voices;
            for (int rest = 0; rest < 10 * Tide.TicksPerSecond; rest++) voices.Follow(1.0 / Tide.TicksPerSecond); // the last word
            GD.Print($"MATCH {n} {own.Id} {enemy} {battle.Now.Tick / Tide.TicksPerSecond} {together} {voices.Asked.Count}");
            foreach ((double at, string name, string file) in voices.Said) GD.Print($"SAID {at:F1} {Commanders.Narrator.Of(name).Matter} {name} {file}");
        }
    }
}
