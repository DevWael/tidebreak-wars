using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is the one against the walking island: only its level. In place of enemies there is its picture.
public sealed partial class SetupScreen
{
    private void FillIsle()
    {
        HBoxContainer head = Menu.Row(_players, 12);
        Menu.Heading(head, T("Who plays"), Kit.Title).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        PlayedMatch[] won = [.. Records.Book.Matches.Where(m => m.Kind == PlayedMatch.Isle && m.Result == PlayedMatch.Win && m.Level == $"{MatchChoice.Level}")];
        if (won.Length > 0) Menu.Words(head, T($"Best time: {Records.Time((int)won.Min(m => m.Seconds))}"), Kit.Text, Kit.Changed, Look.Strong);
        Button[] levels = Menu.Choice(_players, [.. MatchChoice.LevelNames.Select(n => T(n))], (int)MatchChoice.Level, level => Change(() => { MatchChoice.SetLevel((BotLevel)level); return ""; }), high: Kit.Low, size: Kit.Text);
        for (int n = 0; n < levels.Length; n++) levels[n].Name = $"Isle{(BotLevel)n}"; // no text
        VBoxContainer rows = Menu.Column(_players, _tight ? 4 : 8);
        SideHead(rows, T("Your team"), true);
        AddPlayer(rows, Kit.Tall);
        SideHead(rows, T("Enemies"), false);
        Share(rows, new IslePicture());
    }
}
