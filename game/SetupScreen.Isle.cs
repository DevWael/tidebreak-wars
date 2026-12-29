using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is different in the set-up when the next match is the one against the walking island: only its level, and a picture that says the rest.
public sealed partial class SetupScreen
{
    private void FillIsle()
    {
        Menu.Heading(_players, T("THE WALKING ISLAND"), 28);
        Button[] levels = Menu.Choice(_players, [.. MatchChoice.LevelNames.Select(n => T(n))], (int)MatchChoice.Level, level => Change(() => { MatchChoice.SetLevel((BotLevel)level); return ""; }), high: _tight ? 46 : 52);
        for (int n = 0; n < levels.Length; n++) levels[n].Name = $"Isle{(BotLevel)n}"; // no text
        PlayedMatch[] won = [.. Records.Book.Matches.Where(m => m.Kind == PlayedMatch.Isle && m.Result == PlayedMatch.Win && m.Level == $"{MatchChoice.Level}")];
        if (won.Length > 0) Menu.Words(_players, T($"Best time: {Records.Time((int)won.Min(m => m.Seconds))}"), 20, Menu.Gold, Look.Strong);
        _players.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://assets/menu/isle.webp"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, ClipContents = true, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
    }
}
