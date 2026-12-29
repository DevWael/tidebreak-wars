using System.Globalization;
using System.Text.RegularExpressions;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The record of the player: every finished match, in record.jsonl in the game's user data folder.</summary>
public static partial class Records
{
    private static RecordBook? _book;
    // Tests and development pictures never touch the record of the player.
    private static string _path = "user://record-test.jsonl";

    public static bool IsOwn => _path == Own;
    public static RecordBook Book => _book ??= new RecordBook(ProjectSettings.GlobalizePath(_path));

    /// <summary>Another file from now on. The same one again changes nothing: a match can still wait to be saved.</summary>
    public static void Use(string path) { if (path != _path) (_path, _book) = (path, null); }
    /// <summary>For tests and pictures: reads the file again.</summary>
    public static void Reload() => _book = null;
    public const string Own = "user://record.jsonl";

    /// <summary>Saves a match that is over, or that the player's team has lost while others play on, unless the player has switched that off. It gives back what the result has to say: what is a new best, and which medals this match has brought. A match that the computer played for both sides does not count.</summary>
    public static (Best[] News, Medal[] Medals) Save(Battle battle)
    {
        if (battle.WhatIf) return ([], []); // the match has counted already
        if (battle.Mission != null) return ([], []); // the page of the missions has its own
        if (battle.Replay != null || Settings.Recording == Recording.Off || battle.Match.Winner < 0 && !battle.Match.IsOut(battle.Side) && battle.Match.Survival is not { Won: true } || battle.Match.Setup.Players[Battle.Player].Computer != null) return ([], []);
        PlayedMatch match = PlayedMatch.Of(battle.Match, Battle.Player, [.. Enumerable.Range(0, battle.Match.World.Sides).Select(battle.Course.MostVents)], DateTime.UtcNow, Main.Version, battle.OrdersGiven, battle.Witness.Deeds, battle.Id, battle.WentBack);
        Best[] news = Book.Add(match);
        if (Book.Trouble != "") GD.PushWarning(Book.Trouble);
        return Settings.Recording == Recording.Quiet ? ([], []) : (news, Book.WonBy(match));
    }

    /// <summary>A sentence of the libraries with its numbers and names, in the language of the player. The table has it with {0} and {1}, and with the forms for its first number.</summary>
    public static string Told(FormattableString text)
    {
        if (Language.IsEnglish) return text.ToString();
        var filled = new Filled(text.Format.Length, text.ArgumentCount);
        int from = 0;
        foreach (System.Text.RegularExpressions.Match place in Places().Matches(text.Format))
        {
            filled.AppendLiteral(text.Format[from..place.Index]);
            filled.AppendFormatted(text.GetArgument(int.Parse(place.Groups[1].Value)), place.Groups[2].Success ? place.Groups[2].Value : null);
            from = place.Index + place.Length;
        }
        filled.AppendLiteral(text.Format[from..]);
        return filled.In(text.GetArguments().OfType<int>().Select(n => (int?)n).FirstOrDefault());
    }

    [GeneratedRegex(@"\{(\d)(?::([^}]*))?\}")]
    private static partial Regex Places();

    /// <summary>What went wrong with the file of the record, or nothing.</summary>
    public static string Trouble => string.Join(" ", Book.Troubles.Select(Told));

    // ---- Dates ----

    private static string Month(int month) => month switch
    {
        1 => T("January"), 2 => T("February"), 3 => T("March"), 4 => T("April"), 5 => T("May"), 6 => T("June"),
        7 => T("July"), 8 => T("August"), 9 => T("September"), 10 => T("October"), 11 => T("November"), _ => T("December"),
    };

    // Without a day: января, but Январь 2027.
    private static string MonthAlone(int month) => month switch
    {
        1 => T("January", "alone"), 2 => T("February", "alone"), 3 => T("March", "alone"), 4 => T("April", "alone"), 5 => T("May", "alone"), 6 => T("June", "alone"),
        7 => T("July", "alone"), 8 => T("August", "alone"), 9 => T("September", "alone"), 10 => T("October", "alone"), 11 => T("November", "alone"), _ => T("December", "alone"),
    };

    private static string ShortMonth(int month) => month switch
    {
        1 => T("Jan", "short"), 2 => T("Feb", "short"), 3 => T("Mar", "short"), 4 => T("Apr", "short"), 5 => T("May", "short"), 6 => T("Jun", "short"),
        7 => T("Jul", "short"), 8 => T("Aug", "short"), 9 => T("Sep", "short"), 10 => T("Oct", "short"), 11 => T("Nov", "short"), _ => T("Dec", "short"),
    };

    // Every language puts the day, the month and the year together in its own way.
    private static string Date(DateTime local, bool full, bool year)
    {
        if (Language.IsEnglish) return local.ToString((full ? "d MMMM" : "d MMM") + (year ? " yyyy" : ""), CultureInfo.InvariantCulture); // no text
        string month = full ? Month(local.Month) : ShortMonth(local.Month);
        return Language.Now.Id switch
        {
            "zh" or "ja" => (year ? $"{local.Year}年" : "") + $"{local.Month}月{local.Day}日",
            "es" or "pt" when full => $"{local.Day} de {month}" + (year ? $" de {local.Year}" : ""), // no text
            "ko" => (year ? $"{local.Year}년 " : "") + $"{local.Month}월 {local.Day}일",
            "de" => $"{local.Day}. {month}" + (year ? $" {local.Year}" : ""), // no text
            _ => Language.Begin($"{local.Day} {month}" + (year ? $" {local.Year}" : "")),
        };
    }

    /// <summary>"December 2026".</summary>
    public static string MonthOf(DateOnly day) => Language.Now.Id switch
    {
        "zh" or "ja" => $"{day.Year}年{day.Month}月",
        "ko" => $"{day.Year}년 {day.Month}월",
        "es" or "pt" => $"{MonthAlone(day.Month)} de {day.Year}", // no text
        _ => Language.Begin($"{MonthAlone(day.Month)} {day.Year}"),
    };

    private static string Clock(DateTime local) => local.ToString("HH:mm", CultureInfo.InvariantCulture); // no text

    /// <summary>"27 December 2026".</summary>
    public static string Day(DateTime when) => Date(when.ToLocalTime(), true, true);
    /// <summary>"27 December 2026, 14:05".</summary>
    public static string DayAndTime(DateTime when) => Menu.Facts(Day(when), Clock(when.ToLocalTime()));
    /// <summary>"27 Dec 2026".</summary>
    public static string ShortDay(DateTime when) => Date(when.ToLocalTime(), false, true);
    /// <summary>Without the year when it is this one.</summary>
    public static string ShortestDay(DateTime when) => Date(when.ToLocalTime(), false, when.ToLocalTime().Year != DateTime.Now.Year);
    /// <summary>The day and the hour, or for another year the day and the year.</summary>
    public static string Moment(DateTime when) => when.ToLocalTime() is var local && local.Year == DateTime.Now.Year ? Menu.Facts(ShortestDay(when), Clock(local)) : ShortDay(when);

    /// <summary>Minutes and seconds, or hours and minutes from one hour on.</summary>
    public static string Time(double seconds) => seconds < 3600 ? $"{(int)seconds / 60}:{(int)seconds % 60:00}" : $"{(int)seconds / 3600}:{(int)seconds / 60 % 60:00}:{(int)seconds % 60:00}";
}
