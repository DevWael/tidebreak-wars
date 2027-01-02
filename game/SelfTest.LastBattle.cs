using System.Reflection;
using Godot;
using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=last-battle: a war for the coast that is decided: the map says so, everybody who is left stands in one match, lost it costs a region, won it is the end, and the star stays.
public partial class SelfTest
{
    /// <summary>Whoever leads the enemies loses his main building: a large word, slow time, and what still stands.</summary>
    private async Task CheckDownfall(Battle battle)
    {
        World world = battle.Match.World;
        int leader = battle.Match.Setup.Leader, at = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == leader && world.TypeOf(i).Role == Role.Command);
        battle.Paused = true;
        await Frames(3);
        world.Add(battle.Match.Own(leader, Role.Barracks), (byte)leader, world.CellOf(at) + 30); // something that keeps him alive
        typeof(World).GetMethod("Destroy", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(world, [at, EventKind.Destroyed, -1]);
        battle.Paused = false;
        await Until(() => battle.Fell != null, 300);
        DownfallMoment word = main.Hud!.Part<DownfallMoment>();
        await Until(() => battle.Fell is { For: > 0.8 }, 300);
        await Frames(1);
        Shoot("last-downfall");
        Check("the main building of whoever leads them falls: a large word says so, and that something is left", word.Said != "" && battle.Now.LeaderLeft >= 1 && battle.Match.Winner < 0 && GetViewport().GetVisibleRect().Encloses(word.Words), $"{word.Said}, {battle.Now.LeaderLeft} left, won by {battle.Match.Winner}");
        await Until(() => battle.Fell == null, 900);
        Check("the word goes again, and the match goes on", battle.Fell == null && battle.Match.Winner < 0);
    }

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
        bool Reads(string text) => Find<Label>(main).Any(l => Plain(l) == text && l.IsVisibleInTree());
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
        Check("then the card is open, the one who has to be beaten has his line, and the others show their faces", Has("Fight") && Find<Label>(main).Count(l => left.Any(p => Plain(l) == T(Words.Of(war.Powers[p].Country, Memory.Last)))) == 1 && Find<CommanderFace>(main).Count(f => f.IsVisibleInTree()) >= left.Length && Fits() && Inside());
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
        await CheckDownfall(battle);
        await End(battle, 1);
        Shoot("last-won");
        Check("the page says that the coast is his", battle.Verdict == T("The coast is yours").Caps() && war.Over && Fits() && Inside(), battle.Verdict ?? "");
        Rest();
        await Press("To the map");
        await Until(() => !Coastal().Plays || Find<Label>(main).Any(l => l.IsVisibleInTree() && left.Any(p => Plain(l) == T(Words.Of(war.Powers[p].Country, Memory.Fallen)))), 1500);
        Check("each of them says farewell when he falls", Coastal().Plays);
        await Frames(14);
        Shoot("last-farewell");
        for (int n = 0; n < 6 && !Has("New"); n++) { Coastal().Hurry(); await Frames(10); }
        Check("the end has the face of everybody who was beaten, and of whoever stood beside him", Has("New") && war.Powers.Skip(1).Select(p => p.Country).Append(war.StoodBy).All(c => Reads(T(TidebreakWars.Commanders.Commander.Of(c)!.Name).Caps()) && Reads(T(Words.Of(c, Memory.After)))) && Fits() && Inside());
        // The picture of the victory: here none was drawn, so a plain one stands for it.
        using (var plain = Godot.Image.CreateEmpty(WarPicture.Wide, WarPicture.High, false, Godot.Image.Format.Rgb8)) { plain.Fill(Colors.SteelBlue); WarPicture.Keep(war.Seed, plain.SaveWebpToBuffer(true, 0.7f)); }
        await Done(() => WarPicture.Of(war.Seed) != null);
        Check("it belongs to this war and to no other", WarPicture.Of(war.Seed + 1) == null);
        await InTongues("last-end", async () => { main.ShowCoast(); await Frames(6); for (int n = 0; n < 6 && !Has("New"); n++) { Coastal().Hurry(); await Frames(8); } });
        Check("the war is written down once", Victories.All is [{ Country: "egypt", Level: BotLevel.Medium }]);
        Check("the last page has the picture of the victory", Find<WarPhoto>(main).Any(p => p.IsVisibleInTree() && p.Size.Y >= 96) && Inside());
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
