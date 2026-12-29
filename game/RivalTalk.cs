using TidebreakWars.Commanders;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the rivals say about the matches before, and which of several speaks. Without a word from them there is still the score.</summary>
public static class RivalTalk
{
    /// <summary>Whether they say anything at all: the player can silence them, or let them forget.</summary>
    private static bool Talks => Settings.CommanderTalk != CommanderTalk.Off && Settings.RivalsRemember;

    /// <summary>The line of a rival before a match, or nothing.</summary>
    /// <param name="brings">What he expects in this match.</param>
    public static string Before(Rivalry rivalry, Recall? brings) =>
        Talks && Remark.Greets(rivalry.Country, brings, WasFooled(rivalry), rivalry.Last is { } last ? !last.Won : null) is { } line ? T(line) : "";

    private static bool WasFooled(Rivalry rivalry) => rivalry.Last?.Note?.Fooled == true;

    /// <summary>Of all enemies of a new match the one who has the most to say, or null when the player has met none of them.</summary>
    public static (int Player, Rivalry Rivalry, string Says)? Speaker(MatchSetup setup)
    {
        if (Settings.CommanderTalk == CommanderTalk.Off || !Recall.IsFor(setup)) return null;
        int side = setup.Players.First(p => p.Computer == null).Side;
        return Enumerable.Range(0, setup.Players.Length).Where(n => setup.Players[n].Side != side && setup.Players[n].Country != null)
            .Select(n => (Player: n, Rivalry: Rivalry.Of(Records.Book.Matches, setup.Players[n].Country!))).Where(e => e.Rivalry.Last != null)
            .OrderByDescending(e => Weight(e.Rivalry, setup.Players[e.Player].Memory)).Select(e => ((int, Rivalry, string)?)(e.Player, e.Rivalry, Before(e.Rivalry, setup.Players[e.Player].Memory))).FirstOrDefault();
    }

    /// <summary>Somebody who was fooled or wants a revenge has more to say than somebody who only knows a habit.</summary>
    private static int Weight(Rivalry rivalry, Recall? brings) => (WasFooled(rivalry) ? 90 : 0) + (rivalry.WantsRevenge ? 60 : 0) + (brings?.Main is { } main ? brings.Of(main) : 0) + Math.Min(rivalry.Met.Count, 20);

    /// <summary>At the end: how it stands now between the player and this enemy, and what he says about it. Null when the match is not in the record.</summary>
    public static (Rivalry Rivalry, string Says)? After(Battle battle, int player)
    {
        PlayedMatch? match = Records.Book.Matches.LastOrDefault(m => m.Id != null && m.Id == battle.Id);
        if (match == null || !Rivalry.Counts(match) || player == Battle.Player || player >= match.Players.Length || match.Players[player].Country is not { } country) return null;
        string? line = Talks && match.Rivals?.FirstOrDefault(r => r.Place == player) is { } note ? Remark.Parts(country, note.Brought, note.Seen, !match.Won) : null;
        return (Rivalry.Of(Records.Book.Matches, country), line == null ? "" : T(line));
    }
}
