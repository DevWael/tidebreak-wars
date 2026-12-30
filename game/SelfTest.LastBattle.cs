using System.Reflection;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=last-battle: a war for the coast that is decided: the map says so, everybody who is left stands in one match, lost it costs a region, won it is the end, and the star stays.
public partial class SelfTest
{
    private async Task CheckLastBattle()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Conquests.Set(null);
        Victories.Clear();
        MatchChoice.SetCountry("egypt");
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        CoastScreen Coastal() => Find<CoastScreen>(main).Last(s => !s.IsQueuedForDeletion());
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        bool Reads(string text) => Find<Label>(main).Any(l => l.Text == text && l.IsVisibleInTree());
        async Task Hit(string name) { await Click(Find<Button>(main).Last(b => b.Name == name && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left); await Frames(5); }
        async Task<Battle> Begun(Battle? before = null)
        {
            await Until(() => Running() is { } b && b != before && !main.HasScreen, 6000);
            HideWorld(Running()!);
            return Running()!;
        }
        async Task End(Battle battle, int loser) // a side
        {
            battle.Paused = true;
            await Frames(3);
            MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
            World world = battle.Match.World;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] < battle.Match.Setup.Players.Length && battle.Match.Setup.Players[world.Player[i]].Side == loser) remove.Invoke(world, [i, EventKind.Destroyed, -1]);
            battle.Paused = false;
            await Until(() => battle.Match.Winner >= 0 && FindButton(main, "To the map") != null, 900);
            await Frames(10);
        }
        void Rest() => GetViewport().Disable3D = true;
        async Task Skip() { for (int n = 0; n < 900 && Coastal().Plays; n++) { if (n % 40 == 0) Coastal().Hurry(); await Frames(1); } await Frames(8); } // what is lost he sees, whatever he presses

        // ---- A war waits on the first screen ----

        Conquests.Set(CoastSample.After(5));
        main.ShowHome();
        await Frames(4);
        Check("a war that goes on waits under the golden key", FindButton(main, "CONTINUE") != null && FindButton(main, "PLAY") != null && Fits() && Inside());
        Shoot("last-home");
        Rest();
        await Press("CONTINUE");
        await Frames(5);
        Check("and it leads to the map", Find<CoastScreen>(main).Any(s => !s.IsQueuedForDeletion()));

        // ---- It has come to it ----

        War war = CoastSample.After(-1);
        Conquests.Set(war);
        Check("the news say that they stand together", war.IsLast && war.News.Any(m => m.Kind == MoveKind.Stand));
        main.ShowCoast();
        await Until(() => Coastal().Plays && Reads(T("The last battle").Caps()) || !Coastal().Plays, 1500);
        Check("the map plays it, with all their faces", Coastal().Plays && Find<CommanderFace>(main).Count(f => f.IsVisibleInTree()) >= war.Standing.Length);
        await Frames(14);
        Shoot("last-herald");
        await Skip();
        int[] left = war.Standing;
        Check("then the card is open, and everybody has his line", Has("Fight") && left.All(p => Find<Label>(main).Any(l => l.Text == T(Words.Of(war.Powers[p].Country, Memory.Last)))) && Fits() && Inside());
        await Tap(Key.Escape);
        await Frames(4);
        Check("Escape leads back at once: there is nothing else to choose", Find<HomeScreen>(main).Any());
        await InTongues("last-card", async () => { main.ShowCoast(); await Frames(12); });

        // ---- Lost ----

        int before = war.Holds(War.Player);
        await Hit("Fight");
        GetViewport().Disable3D = false;
        Battle battle = await Begun();
        MatchSetup setup = battle.Match.Setup;
        Check("one match with all of them", setup.War == war.Mark && setup.Players.Count(p => p.Side == 1) == Math.Max(2, left.Length) && setup.Players.Count(p => p.Side == 0) == 2 && setup.Giants);
        Shoot("last-battle");
        await End(battle, 0);
        Shoot("last-lost");
        Check("lost it costs one region, and they still stand there", war.IsLast && war.Holds(War.Player) == before - 1 && Reads(T("The last battle").Caps()) == false && Fits() && Inside());
        Rest();
        await Press("To the map");
        await Frames(5);
        await Skip();
        Check("it can be fought at once again", Has("Fight") && war.IsLast);

        // ---- Won ----

        left = war.Standing;
        await Hit("Fight");
        GetViewport().Disable3D = false;
        battle = await Begun(battle);
        await End(battle, 1);
        Shoot("last-won");
        Check("the page says that the coast is his", battle.Verdict == T("The coast is yours").Caps() && war.Over && Fits() && Inside(), battle.Verdict ?? "");
        Rest();
        await Press("To the map");
        await Until(() => !Coastal().Plays || Find<Label>(main).Any(l => l.IsVisibleInTree() && left.Any(p => l.Text == T(Words.Of(war.Powers[p].Country, Memory.Fallen)))), 1500);
        Check("each of them says farewell when he falls", Coastal().Plays);
        await Frames(14);
        Shoot("last-farewell");
        for (int n = 0; n < 6 && !Has("New"); n++) { Coastal().Hurry(); await Frames(10); }
        Check("the end has the face of everybody who was beaten, and of whoever stood beside him", Has("New") && war.Powers.Skip(1).Select(p => p.Country).Append(war.StoodBy).All(c => Find<Label>(main).Any(l => l.Text == T(TidebreakWars.Commanders.Commander.Of(c)!.Name))) && Fits() && Inside());
        await InTongues("last-end", async () => { main.ShowCoast(); await Frames(6); for (int n = 0; n < 6 && !Has("New"); n++) { Coastal().Hurry(); await Frames(8); } });
        Check("the war is written down once", Victories.All is [{ Country: "egypt", Level: BotLevel.Medium }]);
        Victories.Forget();
        await Hit("New");
        Check("the flag has a star when the next war begins", Victories.All.Count == 1 && Find<WonStar>(main).Count() == 1 && Has("Begin") && Fits() && Inside());
        Shoot("last-star");
        Victories.Clear();
        main.ShowHome();
        GetViewport().Disable3D = false;
        await Frames(3);
    }
}
