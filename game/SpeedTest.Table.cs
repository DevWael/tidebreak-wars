using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What each part of the picture costs, in a table that one can lay beside that of another version: always the same parts in the same
/// order, measured at the same picture (High with 1440 lines) wherever the computer can stand it. The game keeps the table of each
/// version and shows the last one of another version beside it. tools/speed_tables.py does the same with two reports.
/// </summary>
public partial class SpeedTest
{
    private const string Tables = "user://speed-tables.cfg";
    private const int Edition = 1;          // of the table: another number when a part is measured in another way, because then nothing can be compared
    private const double TooHeavy = 70;     // ms for a picture at High with 1440 lines. A slower computer measures with the picture that was found for it

    /// <summary>The parts that every table has, in its order. They are measured first, so none is missing on a slow computer.</summary>
    private static readonly string[] Rows = ["ground", "sea", "units", "plants", "shadows", "ambient shading", "smoke and shots", "glow"]; // no text

    private readonly record struct Row(string Name, double With, double Without, double Apart)
    {
        public double Costs => With - Without;
    }

    /// <summary>The picture for the table: the same in each version, or nobody can compare them.</summary>
    private int SamePicture(int choice) => _still.TryGetValue(Usual, out double rate) && 1000 / rate <= TooHeavy ? Usual : choice;

    private void TellTable(List<Thing> list, Reading start)
    {
        bool card = start.Card > 0; // without a graphics card that tells its time only whole pictures can be compared
        Row[] rows = [.. list.Where(t => t.With.Count > 0).OrderBy(t => Array.IndexOf(Rows, t.Name) is >= 0 and var at ? at : Rows.Length).Select(t =>
        {
            double[] costs = [.. t.With.Zip(t.Without, (a, b) => a - b)];
            return new Row(t.Name, t.With.Average(), t.Without.Average(), costs.Length > 1 ? (costs.Max() - costs.Min()) / 2 : -1);
        })];
        string picture = $"{Named(Video.Preset)}, 3D {Size()}, {_map}, {RenderingServer.GetVideoAdapterName()}{(card ? "" : ", whole pictures")}"; // no text
        (string Version, Dictionary<string, double> Costs)? other = KeepTable(picture, rows);
        Report("");
        Report($"TABLE {Edition} · version {Main.Version} · {picture} · {(card ? "ms of the graphics card" : "ms of a whole picture")}"); // no text
        Report($"  {"part",-24}{"with",8}{"without",9}{"costs",8}{"±",7}{(other is { } o ? $"   in {o.Version}" : "")}"); // no text
        foreach (Row row in rows)
            Report($"  {row.Name,-24}{row.With,8:F2}{row.Without,9:F2}{row.Costs,8:F2}{(row.Apart < 0 ? "?" : $"{row.Apart:F2}"),7}{(other?.Costs.TryGetValue(row.Name, out double then) == true ? $"   {then,6:F2}" : "")}"); // no text
        Report($"  {"the whole picture",-24}{(card ? start.Card : start.Frame),8:F2}{(other?.Costs.TryGetValue("whole", out double all) == true ? $"{"",24}   {all,6:F2}" : "")}"); // no text
        Report("  \"With\" and \"without\" are the same moment of the same battle. What two parts save together is not the sum of both."); // no text

        (string, Dictionary<string, double>)? KeepTable(string picture, Row[] rows)
        {
            using var file = new ConfigFile();
            file.LoadWhole(Tables); // the first time there is none
            string? last = file.GetSections().Where(v => v != Main.Version && file.GetValue(v, "picture", "").AsString() == picture && file.GetValue(v, "edition", 0).AsInt32() == Edition).MaxBy(v => file.GetValue(v, "at", 0.0).AsDouble()); // no text
            var costs = new Dictionary<string, double>();
            if (last != null) foreach (string key in file.GetSectionKeys(last)) if (key is not "picture" and not "at" and not "edition") costs[key.Replace('_', ' ')] = file.GetValue(last, key).AsDouble(); // no text
            if (file.HasSection(Main.Version)) file.EraseSection(Main.Version);
            file.SetValue(Main.Version, "picture", picture); // no text
            file.SetValue(Main.Version, "at", Time.GetUnixTimeFromSystem()); // no text
            file.SetValue(Main.Version, "edition", Edition); // no text
            file.SetValue(Main.Version, "whole", card ? start.Card : start.Frame); // no text
            foreach (Row row in rows) file.SetValue(Main.Version, row.Name.Replace(' ', '_'), row.Costs);
            if (!_quick) file.SaveWhole(Tables);
            return last == null ? null : (last, costs);
        }
    }
}
