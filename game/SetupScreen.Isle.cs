using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is the one against the walking island: only its level. In place of enemies there is its picture.
public sealed partial class SetupScreen
{
    private void FillIsle()
    {
        Heading(true, T("Your team"), true);
        AddPlayer();
        HBoxContainer head = Heading(false, T("Enemies"), true);
        PlayedMatch[] won = [.. Records.Book.Matches.Where(m => m.Kind == PlayedMatch.Isle && m.Result == PlayedMatch.Win && m.Level == $"{MatchChoice.Level}")];
        if (won.Length > 0) Menu.Words(head, T($"Best time: {Records.Time((int)won.Min(m => m.Seconds))}"), Kit.Text, Kit.Changed, Look.Strong);
        AddBand(false, new Band(null, T("The walking island"), null, Held, null) { Picture = GD.Load<Texture2D>("res://assets/menu/isle.webp") });
        LevelKeys(Under(false, new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }), "Isle", MatchChoice.Level, level => Change(() => { MatchChoice.SetLevel(level); return ""; })); // no text
    }
}
