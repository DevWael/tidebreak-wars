using System.Reflection;
using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=survival: chosen by mouse, waves called by button and key, saved and loaded in the middle, won, gone on with, and lost.
public partial class SelfTest
{
    private async Task CheckSurvival()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        async Task Hit(string name)
        {
            await Click(Find<Button>(main).Single(b => b.Name == name && b.IsVisibleInTree()).GetGlobalRect().GetCenter(), MouseButton.Left);
            await Frames(4);
        }
        void Hold(Battle battle) => ((System.Collections.IList)typeof(Survival).GetField("Coming", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(battle.Match.Survival)!).Clear(); // what still waits to start
        void Force(Battle battle, string what, int value) => typeof(Survival).GetProperty(what)!.SetValue(battle.Match.Survival, value);
        async Task Quietly(Battle battle, Action change)
        {
            battle.Paused = true;
            await Frames(3);
            change();
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2 || main.HasScreen, 60);
        }
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        void Clear(Battle battle, Func<int, bool> who) { World world = battle.Match.World; for (int i = 0; i < world.Count; i++) if (world.Alive[i] && who(i)) remove.Invoke(world, [i, EventKind.Destroyed, -1]); }

        // ---- The choice ----

        MatchChoice.SetMap("Storm Coast");
        MatchSetup usual = MatchChoice.Setup(7);
        main.ShowStart();
        await Frames(4);
        await HitKind("Survival");
        MatchSetup alone = MatchChoice.Setup(7);
        Check("survival is one press away", MatchChoice.Survival && alone is { Survival: true, Mode: MatchMode.Bases, Players.Length: 2 } && Fits() && Inside());
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            Check($"the set-up fits, size {size}", Fits() && Inside());
            Shoot($"survival-setup-{size}");
        }
        // A window that gets wider or narrower: the sides follow, and with them their keys. From right to left they would leave the screen.
        Language.Tongue spoken = Language.Now;
        Language.Use(Language.Find("ar")!); // no text
        Video.Set(Setting.InterfaceSize, 3);
        main.ShowStart();
        await Frames(4);
        Video.Set(Setting.InterfaceSize, 4);
        await Frames(6);
        Check("the keys of a side follow when it gets narrower", Fits() && Inside());
        Language.Use(spoken);
        Video.Set(Setting.InterfaceSize, 2);
        main.ShowStart();
        await Frames(4);
        // The short way: the first list has it, and the same list leads out of it.
        await Hit("TeamForm");
        await Hit("Usual1");
        await Frames(4);
        bool left = !MatchChoice.Survival;
        await Hit("TeamForm");
        await Hit("TeamSurvival");
        await Frames(4);
        Check("the first list of the set-up leads into survival and out of it", left && MatchChoice.Survival && Find<Button>(main).Any(b => b.Name == "Friend" && b.IsVisibleInTree()));
        await Hit("Friend");
        await Hit("FriendMedium");
        await Frames(3);
        MatchSetup both = MatchChoice.Setup(7);
        Check("a friend of the own union plays beside you", both.Players.Length == 3 && both.Players[1] is { Side: 0, Computer: BotLevel.Medium } && both.Players[1].Union == both.Players[0].Union && both.Players[1].Country != both.Players[0].Country && Find<Button>(main).Single(b => b.Name == "Friend").GetMeta(ChoiceScreen.Stands).AsString() == "Medium");
        MatchChoice.LoadAgain();
        Check("the choice is remembered", MatchChoice.Survival && MatchChoice.Friend == BotLevel.Medium);
        await Hit("Friend");
        await Hit("FriendAlone");
        await Frames(3);
        await Hit("Rules");
        await Frames(3);
        Check("the rules fit", Fits() && Inside());
        Shoot("survival-rules");
        await Press("Done");
        await Frames(4);
        await HitKind("KindBases");
        Check("the key beside it brings back the match from before", MatchChoice.Setup(7) with { Players = usual.Players } == usual);
        MatchChoice.SetBases(false);
        MatchChoice.SetSurvival(true);
        MatchChoice.SetSurvival(false);
        Check("also when that was a race for vents", !MatchChoice.Bases);
        MatchChoice.SetBases(true);
        main.ShowStart();
        await Frames(4);
        await HitKind("Survival");
        await Hit("LevelOfAll");
        await Hit("AllMedium");
        await Press("START");
        await Frames(2);
        Shoot("survival-loading");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = Running()!;
        HideWorld(battle);
        await Until(() => battle.Now.Wave is { Groups.Length: > 0 }, 120);
        await Frames(4);

        // ---- The waves ----

        WavePanel panel = main.Hud!.Part<WavePanel>();
        Check("the panel says which wave comes, when, what and from where", panel.Said.Count >= 2 && panel.Said[0].StartsWith("WAVE 1 OF 20: ") && panel.Said[1].Contains(" from the "), string.Join(" | ", panel.Said));
        Check("the hints and the news stand below it", main.Hud.LeftBottom >= panel.Bottom && panel.Bottom > 100);
        Shoot("survival-break");
        int money = battle.Base!.Money;
        await Click(panel.CallKey!.Value.GetCenter(), MouseButton.Left);
        await Until(() => battle.Now.Wave!.Fights, 60);
        await Until(() => battle.Alerts.Newest.Any(a => a.Kind == AlertKind.WaveComes), 60);
        Check("a click calls the wave, and it is paid", battle.Now.Wave!.Fights && battle.Base.Money > money + 1000 && panel.CallKey == null, $"{money} {battle.Base.Money}");
        Check("it is one piece of news", battle.Alerts.Newest.Count(a => a.Kind == AlertKind.WaveComes) == 1, string.Join(", ", battle.Alerts.Newest.Select(a => a.Text)));
        await Quietly(battle, () => { Hold(battle); Clear(battle, i => battle.Match.IsRaider(battle.Match.World.Player[i])); });
        await Until(() => battle.Now.Wave is { Survived: 1 }, 200);
        Check("a beaten wave is told and the next one shows", battle.Now.Wave is { Survived: 1, Wave: 2, Fights: false, Groups.Length: > 0 } && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.WaveBeaten && a.Text.Contains("+250")), string.Join(", ", battle.Alerts.Newest.Select(a => a.Text)));
        await Until(() => main.Hud!.Part<WaveMoment>().Said != "", 40);
        await Frames(12);
        Shoot("survival-beaten");
        Check("it has a moment of its own, over the field", main.Hud!.Part<WaveMoment>().Said == "WAVE 1 BEATEN" && battle.Joy is { Wave: 1, Reward: 250, Great: false, Last: false });
        foreach (int wave in (int[])[1, 15])
            await InTongues($"survival-moment-{wave}", async () =>
            {
                typeof(Battle).GetProperty("Joy")!.SetValue(battle, new WaveJoy(wave, 12500, wave == 15, false) { For = 1 });
                await Frames(3);
            }, () => main.Hud!.Part<WaveMoment>() is var moment && moment.Said != "" && moment.Tall >= 36 && !main.Hud.IsUnderPanel(moment.Words) ? "" : $"{moment.Said}: letters of {moment.Tall}, {moment.Words} on {moment.Size}");
        await Tap(Key.Enter);
        await Until(() => battle.Now.Wave!.Fights, 60);
        Check("a key calls it too", battle.Now.Wave!.Fights);
        await Tap(Key.Enter);
        await Frames(4);
        Check("and does nothing while a wave is there", battle.Now.Wave is { Wave: 2, Fights: true });

        // A great wave with many parts, at both sizes.
        await Quietly(battle, () => { Force(battle, "Wave", 15); typeof(Survival).GetProperty("Fights")!.SetValue(battle.Match.Survival, false); battle.Match.Survival!.Groups.Clear(); Hold(battle); Force(battle, "Until", battle.Match.World.Tick + 1200); });
        await Until(() => battle.Now.Wave is { Wave: 15, Groups.Length: > 1 }, 60);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            Shoot($"survival-great-{size}");
            Check($"a great wave has room on the screen, size {size}", panel.Said[0].StartsWith("GREAT WAVE 15") && panel.Said.Count == Math.Min(5, battle.Now.Wave!.Groups.Length) + 1 && panel.Bottom < GetViewport().GetVisibleRect().Size.Y * 0.5f, $"{panel.Bottom}: {string.Join(" | ", panel.Said)}");
        }

        // ---- Saved and loaded in the middle ----

        await Quietly(battle, () => Force(battle, "Until", battle.Match.World.Tick));
        await Until(() => battle.Now.Wave is { Fights: true, Left: > 0 }, 200);
        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() != null, 600);
        SaveCheckOf(battle);
        await Tap(Key.O, ctrl: true);
        await Done(() => Running() is { } b && b != battle && !main.HasScreen);
        battle = Running()!;
        HideWorld(battle);
        await Frames(4);
        Check("a loaded match is in the same wave", battle.Now.Wave is { Wave: 15, Fights: true, Left: > 0 } && Saves.Shelf.QuickSave()!.Head!.Mode == PlayedMatch.Survival);

        // ---- The last few of a wave ----

        bool found = false;
        int spared = 0;
        await Quietly(battle, () =>
        {
            ((System.Collections.IList)typeof(Survival).GetField("Coming", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(battle.Match.Survival)!).Clear(); // nobody waits for his turn any more
            Clear(battle, i => battle.Match.IsRaider(battle.Match.World.Player[i]) && spared++ > 1);
        });
        await Until(() => found |= battle.Now.Wave is { Fights: true, Left: <= 3 } && battle.LastOfWave.Any() && main.Hud!.Part<WavePanel>().Said.Count > 0, 300);
        await Frames(2);
        Shoot("survival-last");
        Check("the last few of a wave can be found", found, $"{battle.Now.Wave?.Left} {battle.LastOfWave.Count()}");

        // ---- The goal ----

        await Quietly(battle, () => { Force(battle, "Wave", 20); Hold(battle); Clear(battle, i => battle.Match.IsRaider(battle.Match.World.Player[i])); });
        await Until(() => battle.Joy is { Last: true }, 300);
        await Frames(12);
        Shoot("survival-twenty");
        await Until(() => main.HasScreen, 600);
        await Seconds(1.5);
        Shoot("survival-goal");
        PlayedMatch? kept = Records.Book.Matches.SingleOrDefault();
        Check("twenty waves are a victory, and the record has it at once", kept is { Won: true, GoesOn: true, Waves: 20, Kind: PlayedMatch.Survival } && Fits() && Inside(), $"{kept?.Line()}");
        await Press("Go on");
        await Until(() => !main.HasScreen && battle.Now.Wave is { Wave: 21 }, 100);
        Check("then it goes on", !main.HasScreen && battle.Now is { Winner: -1, Wave.Won: true });
        await Tap(Key.Escape);
        await Frames(4);
        Shoot("survival-pause");
        Check("the menu says where he stands and lets him stop as the winner", FindButton(main, "Stop as the winner") != null && Fits());
        await Tap(Key.Escape);
        await Quietly(battle, () => { Force(battle, "Survived", 23); Force(battle, "Wave", 24); Clear(battle, i => battle.Match.World.Player[i] == 0 && battle.Match.World.TypeOf(i).IsCore); });
        await Until(() => main.HasScreen, 100);
        await Frames(4);
        Check("who falls later has still won, with all his waves, and it counts once", battle.Now.Winner == 0 && Records.Book.Matches.Count == 1 && Records.Book.Matches[0] is { Won: true, GoesOn: false, Waves: 23 }, Records.Book.Matches[0].Line());
        Check("the result fits", Fits() && Inside() && Find<HBoxContainer>(main).Any(h => h.Name == "Waves"));
        Shoot("survival-won");
        typeof(Battle).GetField("<WentBack>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(battle, 0); // as if nothing had been loaded: then his best stands there
        await InTongues("survival-end", async () => { main.PreviewResult([], []); await Frames(30); });

        // ---- Sold ----

        battle = main.StartMatch(MatchSetup.Survive(Seed, "Storm Coast", BotLevel.Medium));
        await Frames(6);
        HideWorld(battle);
        int[] Cores(int player) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == player && battle.Match.World.Types[battle.Now.Type[i]].KeepsAlive)];
        await Quietly(battle, () => Force(battle, "Wave", 4));
        int[] mine = Cores(0), others = [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == 0 && battle.Now.Kind[i] == Mover.Fixed && !mine.Contains(i))];
        Check("only the last thing that counts asks", battle.IsLastSale(mine) && (mine.Length == 1 || !battle.IsLastSale([mine[0]])) && !battle.IsLastSale(others));
        await Quietly(battle, () => Clear(battle, i => mine.Contains(i) && i != mine.First(m => battle.Now.Kind[m] == Mover.Fixed)));
        mine = Cores(0);
        await Tap(Key.Z);
        battle.LookAt(new Vector2(battle.PlaceOf(mine[0]).X, battle.PlaceOf(mine[0]).Z));
        await Frames(6);
        Vector2 there = battle.Camera.UnprojectPosition(battle.PlaceOf(mine[0]) + Vector3.Up * 1.5f);
        await Click(there, MouseButton.Left);
        await Frames(15);
        Check("a click with the tool on it asks and sells nothing", battle.AsksForLast && battle.Tool == Tool.Sell && battle.Now.Alive[mine[0]] && battle.Now.Winner < 0);
        Shoot("survival-last-sale");
        await Click(there, MouseButton.Left);
        await Until(() => main.HasScreen, 100);
        Check("the next click sells it, and no wave is blamed that never came", battle.Now.Winner == 1 && battle.Now.Wave is { Fights: false } && ResultScreen.Reason(battle) == "Your base is lost", ResultScreen.Reason(battle));
        Shoot("survival-sold");

        // ---- Lost, with a friend ----

        battle = main.StartMatch(MatchSetup.Survive(Seed, "Storm Coast", BotLevel.Medium, friend: BotLevel.Easy).With("france", "usa", "russia"));
        await Frames(6);
        HideWorld(battle);
        await Quietly(battle, () => { Force(battle, "Survived", 12); Force(battle, "Wave", 13); battle.Match.Survival!.Groups.Clear(); });
        await Frames(4);
        Shoot("survival-with-friend");
        await Quietly(battle, () => Clear(battle, i => battle.Match.World.Player[i] == 1 && battle.Match.World.TypeOf(i).IsCore));
        await Frames(20);
        Check("when the friend falls the player hears it and fights on", battle.Now.Winner < 0 && main.Hud!.Part<Messages>().Shown is { Defeat: { Ally: true, Name: "United States" } });
        await Quietly(battle, () => Clear(battle, i => battle.Match.World.Player[i] == 0 && battle.Match.World.TypeOf(i).IsCore));
        await Until(() => main.HasScreen, 100);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            Check($"without his last building it is over, and the result fits, size {size}", battle.Now.Winner == 1 && Records.Book.Matches.Count == 3 && Fits() && Inside());
            Shoot($"survival-lost-{size}");
        }
        await Press("Main menu");
        await Frames(3);
        main.ShowRecord();
        await Frames(4);
        Check("the page of the record has room for the new kind", Fits() && Inside());
        Shoot("survival-record");
        MatchChoice.SetSurvival(true);
        MatchChoice.SetMap("Storm Coast");
        main.ShowStart();
        await Frames(4);
        await HitKey("LevelOfAll");
        Check("the list of the levels shows the first and the best wave of each", MatchChoice.BestWave(BotLevel.Medium) == 0 && Enum.GetValues<BotLevel>().All(l => SeenKey($"All{l}") is ChoiceScreen.ListKey line && line.Who == SetupScreen.WavesAt(l)) && ((ChoiceScreen.ListKey)SeenKey("AllMedium")!).Who.StartsWith("First wave after 4:00") && Fits() && Inside());
        await Tap(Key.Escape);
        MatchChoice.SetSurvival(false);
    }

    private void SaveCheckOf(Battle battle) => Check("a match of survival can be saved, and nothing of it is forgotten", battle.CanSave && battle.Unfilled().Length == 0, string.Join(", ", battle.Unfilled()));
}
