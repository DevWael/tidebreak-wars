using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=wishes: start places and colours are chosen by mouse and by keys, remembered, and seen in the match.
public partial class SelfTest
{
    private async Task CheckWishes()
    {
        Button Named(string name) => Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree());
        async Task Hit(string name) { await Click(Named(name).GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(3); }
        async Task Choose(string field, string option) { await Hit(field); await Hit(option); }
        bool Says(string words) => Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text.Contains(words));
        static MatchSetup[] Many() => [.. Enumerable.Range(1, 40).Select(seed => MatchChoice.Setup((ulong)seed))];
        static bool Apart(MatchSetup of) => Seating.Deal(of, MatchChoice.Plan)!.Distinct().Count() == of.Players.Length && of.Players.Select(p => p.Colour).Distinct().Count() == of.Players.Length && of.Players.All(p => p.Colour is >= 0 and < Sides.Colours);

        // Nobody has chosen anything: the places come from the list for small matches (docs/maps.md).
        MatchChoice.SetBases(true);
        MatchChoice.SetMap("Salt Coast");
        string before = string.Join(" ", Enumerable.Range(1, 6).Select(seed => string.Join("-", MatchChoice.Setup((ulong)seed).Players.Select(p => p.Start))));
        Check("without a choice the seed gives the start places of the list", before == "6-5 4-3 6-5 6-5 3-4 6-5", before);
        Check("without a choice you are blue, and the computer has any other colour", Many() is var free && free.All(m => m.Players[0].Colour == 0 && Apart(m)) && free.Select(m => m.Players[1].Colour).Distinct().Count() == 7);
        foreach (MapPlan plan in MatchChoice.Open)
        {
            var ways = new Places(new Map(plan.Title), 1);
            var map = new Map(plan.Title);
            var drives = (from a in Enumerable.Range(0, plan.Starts.Length) from b in Enumerable.Range(0, plan.Starts.Length) where a != b select (Near: MatchChoice.AreNear(plan, a, b), Seconds: ways.TimeTo(a, false, map.Home(b, Mover.Land)) / 16 / Tide.TicksPerSecond)).ToArray();
            Check($"{plan.Title}: near means at most 140 seconds for a tank, and not near means more", drives.All(d => d.Near == d.Seconds <= 140), string.Join(" ", drives));
        }

        // On the set-up itself.
        main.ShowStart();
        await Frames(4);
        await Hit("Start3");
        Check("a click on the map takes a start place", MatchChoice.Start == 2);
        Check("a single enemy left to chance still starts near you", Many().All(m => m.Players[0].Start == 2 && m.Players[1].Start is { } at && at != 2 && MatchChoice.AreNear(MatchChoice.Plan, 2, at)));
        await Hit("Start3");
        Check("a second click leaves it to chance again", MatchChoice.Start == null);
        await Choose("Colour0", "Pick2");
        Check("the own field takes a colour", MatchChoice.Colour == 2 && Many().All(m => m.Players[0].Colour == 2 && Apart(m)));

        // By the fields of the rows.
        await Press("All against all");
        await Frames(3);
        await Choose("Colour1", "Pick5");
        await Choose("Colour1", "Spot4");
        Check("a computer gets a colour and a place by its field", MatchChoice.Seats[0] is { Colour: 5, Start: 3 });
        await Hit("Colour2");
        Check("nobody can take a colour that somebody has", Named("Pick5").Disabled && Named("Pick2").Disabled && !Named("Pick1").Disabled && Fits());
        Shoot("wishes-list");
        await Hit("Pick5");
        Check("a click on it does nothing", MatchChoice.Seats[1].Colour == null && MatchChoice.Seats[0].Colour == 5);
        await Tap(Key.Escape);
        await Frames(3);
        Check("Esc closes the list and not the screen", Find<Button>(main).All(b => b.Name != "Pick5" || b.IsQueuedForDeletion()) && Named("Colour3").IsVisibleInTree());
        await Choose("Colour3", "Spot7");
        Check("the field of the place puts a computer on a place", MatchChoice.Seats[2].Start == 6);
        await Hit("Start3");
        Check("an enemy at the door is marked and named", MatchChoice.AtTheDoor() is [1] && Says($"{MatchChoice.NameOf(1)} starts very near to you"));
        await Hit("Start4");
        Check("who takes a place that somebody has changes places with him", MatchChoice.Start == 3 && MatchChoice.Seats[0].Start == 2 && Says($"{MatchChoice.NameOf(1)} goes to place 3"));
        await Choose("Colour0", "Pick1");
        Check("the next press takes the note away", !Says($"{MatchChoice.NameOf(1)} goes to place 3"));
        await Choose("Colour0", "Pick2");
        Check("in every match all places and colours are different, and the chosen ones are right", Many().All(m => Apart(m) && m.Players[0].Start == 3 && m.Players[1] is { Start: 2, Colour: 5 } && m.Players[3].Start == 6));

        // With the keys.
        await Tap(Key.Down);
        await Frames(2);
        Check("an arrow finds a button to begin with", GetViewport().GuiGetFocusOwner() is Button);
        Named("Colour2").GrabFocus();
        await Tap(Key.Enter);
        await Frames(3);
        await Tap(Key.Down);
        await Tap(Key.Enter);
        await Frames(4);
        Check("a colour can be chosen with the keys", MatchChoice.Seats[1].Colour is not null and not 5 and not 2, $"{MatchChoice.Seats[1].Colour}, focus on {GetViewport().GuiGetFocusOwner()?.Name}");
        Check("and then the same field has the focus", GetViewport().GuiGetFocusOwner()?.Name == "Colour2", $"{GetViewport().GuiGetFocusOwner()?.Name}");
        await Tap(Key.Right);
        await Frames(2);
        Check("the arrows go from field to field, and from row to row", GetViewport().GuiGetFocusOwner()?.Name == "Level2Closed", $"{GetViewport().GuiGetFocusOwner()?.Name}");
        Named("Country2").GrabFocus();
        await Tap(Key.Enter);
        await Frames(3);
        await Tap(Key.Escape);
        await Frames(4);
        Check("after the window of the countries the row has the focus again", GetViewport().GuiGetFocusOwner()?.Name == "Country2", $"{GetViewport().GuiGetFocusOwner()?.Name}");
        Named("Level7Closed").GrabFocus();
        await Tap(Key.Enter);
        await Frames(4);
        Check("who sends a computer away with the keys is at the key for one more", GetViewport().GuiGetFocusOwner()?.Name == "Add", $"{GetViewport().GuiGetFocusOwner()?.Name}");
        await Tap(Key.Enter);
        await Frames(4);
        Check("and then at the new row", MatchChoice.Seats[6].Level != null && GetViewport().GuiGetFocusOwner()?.Name == "Country7", $"{GetViewport().GuiGetFocusOwner()?.Name}");
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            await Hit("Colour7");
            Shoot($"wishes-size-{size}");
            Check($"the last list fits, size {size}", Fits() && Inside() && Named("Spot8").IsVisibleInTree());
            await Tap(Key.Escape);
            await Frames(3);
        }

        // What is remembered, and on other maps.
        MatchChoice.LoadAgain();
        Check("the choice is remembered", MatchChoice.Start == 3 && MatchChoice.Colour == 2 && MatchChoice.Seats[0] is { Start: 2, Colour: 5 } && MatchChoice.Seats[2].Start == 6);
        MatchChoice.SetMap("Bay of the Mount");
        Check("a place that a smaller map does not have is left to chance", MatchChoice.Start == null && MatchChoice.Seats[2].Start == null);
        MatchChoice.SetMap("Storm Coast");
        Check("every map that can be chosen has it", MatchChoice.Start == 3 && MatchChoice.Seats[2].Start == 6 && Many().All(Apart));
        MatchChoice.SetSeat(1, MatchChoice.Seats[1] with { Level = BotLevel.Hard });
        MatchChoice.SetMap("Salt Coast");
        Check("and the large map has it again, also when something else was changed meanwhile", MatchChoice.Seats[2].Start == 6 && MatchChoice.Seats[1].Level == BotLevel.Hard);
        MatchChoice.SetSurvival(true);
        MatchChoice.SetFriend(BotLevel.Medium);
        Check("survival has your place and colour, a friend beside you, and red waves", Many().All(m => m.Players[0] is { Start: 3, Colour: 2 } && m.Players[2].Colour == 1 && Seating.Deal(m with { Players = m.Players[..2] }, MatchChoice.Plan)![1] is 2 or 4 && m.Players.Select(p => p.Colour).Distinct().Count() == 3));
        MatchChoice.SetColour(0, 1);
        Check("and blue ones when you are red", MatchChoice.Colour == 1 && Many().All(m => m.Players[2].Colour == 0));
        MatchChoice.SetSurvival(false);
        MatchChoice.SetColour(0, 6);
        MatchChoice.Arrange(0, 1, 1);
        Check("two against two around a chosen place: the ally is beside you and all four are in a row", Many().All(m => m.Players[0].Start == 3 && Apart(m)));

        MatchChoice.SetSeat(1, MatchChoice.Seats[1] with { Start = 6, Colour = 4 });
        MatchChoice.SetSeat(2, MatchChoice.Seats[2] with { Level = null });
        MatchChoice.SetSeat(0, MatchChoice.Seats[0] with { Level = null, Start = 1, Colour = 3 });
        MatchChoice.SetEnemy("china");
        Check("the last enemy keeps his place and colour when he gets another country", !MatchChoice.Many && MatchChoice.Seats[0] is { Country: "china", Start: 6, Colour: 4 } && MatchChoice.Setup(5).Players[1] is { Start: 6, Colour: 4 });
        MatchChoice.Arrange(1, 1);
        MatchChoice.SetSeat(0, MatchChoice.Seats[0] with { Level = null });
        MatchChoice.SetSurvival(true);
        MatchChoice.SetEnemy("russia");
        Check("in survival the last enemy gets the chosen country too", MatchChoice.Enemy == "russia" && MatchChoice.Setup(5).Players[^1].Country == "russia", MatchChoice.Enemy);
        MatchChoice.SetSurvival(false);
        MatchChoice.SetEnemy(MatchChoice.Any);
        MatchChoice.SetStart(1, null);
        MatchChoice.SetColour(1, null);
        MatchChoice.Arrange(0, 1, 1);

        // And the match.
        main.ShowStart();
        await Frames(3);
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        await Frames(4);
        World world = battle.Match.World;
        PlayerSetup[] players = battle.Match.Setup.Players;
        Check("you start where you chose", world.StartOf(Battle.Player) == 3 && world.StartOf(1) == 2);
        Check("everybody has the chosen colour on the screen, and your team has yours", Enumerable.Range(0, players.Length).All(p => Sides.ColourOf(p) == Sides.Shade(players[p].Colour!.Value)) && Sides.Colour(battle.Side) == Sides.Shade(6) && Sides.SignOf(battle.Side) == Sign.Circle);
        Check("the paint says who is an enemy", Paint.Of(players[1].Side, 1).A % 2 == 0 && Paint.Of(players[2].Side, 2).A % 2 == 1);
        Shoot("wishes-match");
        Settings.Set(Habit.PlainSides, true);
        await Frames(3);
        Check("with the switch you are blue, allies green and enemies red, in the middle of the match", Sides.ColourOf(0) == Sides.Shade(0) && Sides.ColourOf(1) == Sides.Shade(Sides.Colours) && Sides.ColourOf(2) == Sides.Shade(1) && Sides.ColourOf(3) == Sides.Shade(1) && Sides.SignOf(battle.Side) == Sign.Circle);
        Shoot("wishes-match-plain");
        Settings.Set(Habit.PlainSides, false);
        Check("and back again", Sides.Colour(battle.Side) == Sides.Shade(6));
        MatchChoice.SetStart(0, null);
        MatchChoice.SetColour(0, 0);
        MatchChoice.SetMap(Map.WaddenSea);
        MatchChoice.SetEnemy(MatchChoice.Any);
    }
}
