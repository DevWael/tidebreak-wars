namespace TidebreakWars.Rules;

/// <summary>A whole sentence that somebody has written for a moment of an order.</summary>
/// <param name="Who">The country of who says it, or "" when anybody can.</param>
internal sealed record OrderLine(string Situation, string Moment, string Who, string Mood, string Text);

/// <summary>
/// The sentences of the field orders: data/orders/words.txt. Never put together from single words, because that breaks in other languages.
/// "[late]" begins the sentences of a situation. Then each line is "moment | who | mood | sentence", and several with the same moment are a choice.
/// </summary>
internal static class OrderWords
{
    public static readonly OrderLine[] All = Read();

    private static OrderLine[] Read()
    {
        List<OrderLine> lines = [];
        string situation = "";
        foreach (string line in Catalogue.BuiltIn("orders/words.txt").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (line[0] == '#') continue;
            if (line[0] == '[') { situation = line.Trim('[', ']'); continue; }
            string[] parts = line.Split('|', 4, StringSplitOptions.TrimEntries);
            if (parts.Length != 4) throw new FormatException($"data/orders/words.txt: '{line}' needs four parts");
            lines.Add(new(situation, parts[0], parts[1], parts[2], parts[3]));
        }
        return [.. lines];
    }

    /// <summary>A sentence for a moment. Who has words of his own for it says those.</summary>
    public static OrderLine Pick(string situation, string moment, string who, ref Random64 dice)
    {
        OrderLine[] fit = [.. All.Where(l => l.Situation == situation && l.Moment == moment && l.Who == who)];
        if (fit.Length == 0) fit = [.. All.Where(l => l.Situation == situation && l.Moment == moment && l.Who == "")];
        return fit.Length > 0 ? fit[dice.Next(fit.Length)] : throw new FormatException($"data/orders/words.txt: nobody has written '{moment}' of '{situation}' for '{who}'");
    }

    public static bool Has(string situation, string moment, string who) => All.Any(l => l.Situation == situation && l.Moment == moment && (l.Who == who || l.Who == ""));
}
