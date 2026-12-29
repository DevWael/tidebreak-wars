namespace TidebreakWars.Rules;

/// <summary>
/// How much the commander of a country lets a memory change how they fight, in percent for each habit: one row of data/game/rivals.csv. Somebody who
/// never turns round remembers as well as the others, and does little about it.
/// </summary>
public sealed record Preparation(string Country, int Air, int Sea, int Rush, int Walls)
{
    public static readonly IReadOnlyList<Preparation> All = (Preparation[])[.. Row.Read(Catalogue.BuiltIn("rivals.csv")).Select(row => new Preparation(row.Text("country"), row.Number("air"), row.Number("sea"), row.Number("rush"), row.Number("walls")))];

    private static readonly Preparation _usual = new("", 100, 100, 100, 100);
    public static Preparation Of(string? country) => All.FirstOrDefault(p => p.Country == country) ?? _usual;

    public int For(Habit habit) => habit switch { Habit.Air => Air, Habit.Sea => Sea, Habit.Rush => Rush, _ => Walls };
}
