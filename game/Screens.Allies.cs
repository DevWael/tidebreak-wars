using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// An ally who is asked for help, from the click to his flag, and one who asks himself: to judge whether the marks say it without a word.
public partial class Screens
{
    private async Task Allies()
    {
        if (!Wants("allies")) return;
        string[] countries = ["germany", "usa", "france", "russia", "china", "iran"];
        GetViewport().Disable3D = true;
        _battle = main.StartMatch(new MatchSetup(4, [.. countries.Select((c, n) => new PlayerSetup((byte)(n / 3), n == 0 ? null : n < 3 ? BotLevel.Hard : BotLevel.Medium, Country: c, Colour: ((int[])[0, 4, 2, 1, 6, 7])[n]))], Map: "Great Delta", Mode: MatchMode.Bases, MapKnown: true));
        await Settle();
        Match match = _battle.Match;
        Map map = match.World.Map;
        _battle.Paused = true;
        _battle.SkipTo(7 * 1200);
        TeamView view = match.World.Views[0];
        var marks = new List<AllyMark>();
        // First to hold a vent, then to destroy the nearest building of an enemy that the side knows.
        int home = map.Home(match.World.StartOf(1), Mover.Land), prey = -1, cell = map.Vents.Where(v => v.Start < 0 && map.NeverCloses(Mover.Land, v.Cell)).MinBy(v => map.Between(v.Cell, home)).Cell;
        match.Give(new Command(0, OrderKind.AskAllies, cell, -1, [], Type: 1));
        await Moment("coming", MarkKind.Coming, 6);
        await Moment("there", MarkKind.There, 8);
        // The nearest building of an enemy that the side knows, or the vent in the middle.
                for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Team[i] == 1 && match.World.TypeOf(i).IsBuilding && view.HasMet(i) && (prey < 0 || map.Between(match.World.CellOf(i), home) < map.Between(match.World.CellOf(prey), home))) prey = i;
        GD.PrintErr($"asks for {(prey < 0 ? "a place" : match.World.TypeOf(prey).Name)}");
        cell = prey < 0 ? map.Vents[map.Vents.Length / 2].Cell : match.World.CellOf(prey);
        match.Give(new Command(0, OrderKind.AskAllies, cell, prey < 0 ? -1 : match.World.IdOf(prey), []));
        await Moment("attack", MarkKind.Coming, 20);
        // Somebody is asked only now and then, and maybe he was just now: the same order takes the wish back and gives it again, until its ring is seen.
        cell = home;
        await Moment("asks", MarkKind.Asks, 4, new Command(1, OrderKind.AskAllies, home, -1, [], Type: 0));
        _battle.AskAlly(Battle.Everybody);
        await Mouse(960, 520);
        await Save("allies-click");

        async Task Moment(string name, MarkKind kind, int after, Command? wish = null)
        {
            int until = match.World.Tick + 6 * 1200;
            do { if (wish is { } again) match.Give(again); _battle.SkipTo(match.World.Tick + 10); match.ReadMarks(0, marks); } while (!marks.Exists(m => m.Kind == kind) && match.World.Tick < until && match.Winner < 0);
            _battle.SkipTo(match.World.Tick + after * 20);
            match.ReadMarks(0, marks);
            GD.PrintErr($"{name}: {string.Join(", ", marks)} at {match.World.Tick}");
            if (marks.Find(m => m.Kind == kind) is { Cell: > 0 } seen) cell = seen.Cell;
            _battle.Paused = false;
            await Frames(3);
            _battle.Paused = true;
            var place = new Vector2(map.CentreX(cell), map.CentreY(cell)) / 1000;
            _battle.LookFrom(place, 150, 0);
            await Mouse(960, 1060);
            await Save($"allies-{name}");
            _battle.LookFrom(place, 260, 0);
            await Save($"allies-{name}-far");
        }
    }
}
