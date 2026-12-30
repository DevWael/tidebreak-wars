using System.Reflection;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=shared: survival of several persons in one window. The friends give their orders straight to the match, as the network would bring them.
public partial class SelfTest
{
    private async Task CheckShared()
    {
        SharedBest.Path = "user://together-waves-test.cfg";
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(SharedBest.Path));
        MatchSetup setup = MatchSetup.SurviveTogether(8, "Storm Coast", BotLevel.Medium, null, null, null).With("egypt", "france", "germany", "russia") with { Giants = true, Sea = SeaSpeed.Slow };
        Sides.Persons = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami", [2] = "Lena" };
        Battle battle = main.StartMatch(setup with { Players = [.. setup.Players.Select((p, n) => p with { Colour = n, Start = n < 3 ? n + 3 : null })] });
        Sides.Persons = new Dictionary<int, string> { [0] = "Nour", [1] = "Sami", [2] = "Lena" };
        HideWorld(battle);
        await Until(() => battle.Now.Wave is { Shared: not null, Groups.Length: > 0 }, 200);
        await Frames(6);
        Match match = battle.Match;
        Survival waves = match.Survival!;
        MethodInfo remove = typeof(World).GetMethod("Remove", BindingFlags.Instance | BindingFlags.NonPublic)!;
        async Task Quietly(Action change)
        {
            battle.Paused = true;
            await Frames(3);
            change();
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2 || main.HasScreen, 60);
            await Frames(3);
        }
        Task Friend(byte player, OrderKind kind, int cell = -1, int type = -1) => Quietly(() => match.Give(new Command(player, kind, cell, -1, [], Type: type)));
        void Raze(int player) { for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Player[i] == player && match.World.TypeOf(i).KeepsAlive) remove.Invoke(match.World, [i, EventKind.Destroyed, -1]); }

        // ---- The plan ----

        WavePanel panel = main.Hud!.Part<WavePanel>();
        Minimap map = main.Hud.Part<Minimap>();
        Check("every part of the wave has a flag, and the next two waves are told", panel.SideKeys.Count == battle.Now.Wave!.Groups.Length && panel.Said.Any(s => s.StartsWith("2: ")) && panel.Said.Any(s => s.StartsWith("3: Most come for ")), string.Join(" | ", panel.Said));
        await Click(panel.SideKeys[0].GetCenter(), MouseButton.Left);
        Check("a click on a flag takes a side", await Turned(() => waves.Taken[0] == 1) && battle.TakenBy(0).SequenceEqual([0]));
        await Click(panel.SideKeys[0].GetCenter(), MouseButton.Left);
        Check("and another one gives it back", await Turned(() => waves.Taken[0] == 0));
        Check("each part has its arrow on the small map, and none lies on another", map.Arrows.Count == battle.Now.Wave.Groups.Length && map.Arrows.All(a => map.Arrows.Count(b => a.Middle.DistanceTo(b.Middle) < 14) == 1));
        Vector3 seen = battle.Camera.GlobalPosition;
        await Click(map.Arrows[1].Middle, MouseButton.Left);
        Check("a click on an arrow takes that side and leaves the camera alone", await Turned(() => waves.Taken[map.Arrows[1].Group] == 1) && battle.Camera.GlobalPosition.DistanceTo(seen) < 1);
        await Friend(1, OrderKind.TakeSide, 0, 1);
        Check("what a friend takes is seen", battle.TakenBy(0).SequenceEqual([1]));
        Shoot("shared-plan");
        await Tap(Key.Enter);
        Check("the key says that I am ready, and the wave waits for the others", await Turned(() => waves.Ready == 1) && !battle.Now.Wave.Fights && battle.IsReady(0) && !battle.IsReady(1));
        await Tap(Key.Enter);
        Check("once more takes it back", await Turned(() => waves.Ready == 0));

        // ---- Gifts ----

        FriendsPanel friends = main.Hud.Part<FriendsPanel>();
        Check("a friend has two keys in his row, and I have none", friends.Gives.Count == 4 && friends.Gives.Keys.All(k => k.Player != 0));
        int his = match.Players[1].Money;
        await Click(friends.Gives[(1, "money")].GetCenter(), MouseButton.Left);
        Check("one click gives money", await Turned(() => waves.Gave[0] == 500) && match.Players[1].Money >= his + 500);
        await Quietly(() => match.Give(new Command(2, OrderKind.GiveMoney, 500, -1, [], Type: 0)));
        await Frames(6);
        Check("what a friend gives me flies to my money", friends.Flying.Contains("+500"));
        Shoot("shared-gift");
        int tank = Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.Player[i] == 0 && match.CanBeGiven(i));
        battle.Selected.Clear();
        battle.Selected.Add(tank);
        await Frames(6);
        await Click(friends.Gives[(1, "units")].GetCenter(), MouseButton.Left);
        Check("one click gives the chosen units", await Turned(() => match.World.Player[tank] == 1) && !battle.Selected.Contains(tank));
        battle.Selected.Clear();
        int[] army = [];
        await Quietly(() => army = [.. Enumerable.Range(0, 6).Select(n => match.World.Add(match.World.Type[tank], 0, match.World.Map.Front(match.World.StartOf(0))))]);
        foreach (int unit in army) battle.Selected.Add(unit);
        await Frames(6);
        await Click(friends.Gives[(1, "units")].GetCenter(), MouseButton.Left);
        await Frames(8);
        Check("a whole army is not given with one click", army.All(i => match.World.Player[i] == 0), $"{battle.Gifts.Length} chosen");
        await Click(friends.Gives[(1, "units")].GetCenter(), MouseButton.Left);
        Check("but with the second one", await Turned(() => army.All(i => match.World.Player[i] == 1)));

        // ---- Who loses the base ----

        int[] CoresOf(int player) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == player && match.World.Types[battle.Now.Type[i]].KeepsAlive)];
        Check("whoever sells his last while friends still stand is not asked, for the match goes on", CoresOf(0).Length > 0 && !battle.IsLastSale(CoresOf(0)));
        await Quietly(() => Raze(1));
        Check("a friend without a base is seen, and the match goes on", match.IsDown(1) && match.Winner < 0 && battle.Alerts.Newest.Any(a => a.Text == "Sami has no base"), string.Join(", ", battle.Alerts.Newest.Select(a => a.Text)));
        Shoot("shared-down");
        await Quietly(() => Raze(0));
        Check("I have none either and still play", match.IsDown(0) && !battle.Now.PlayerOut && !battle.Watching && !main.HasScreen);
        await Frames(4);
        BaseView own = battle.Base!;
        int saviour = match.Own(0, Role.BaseVehicle);
        Check("the cards name the base vehicle, for nothing of mine can build", own.LacksCommand && own.Rescue == saviour && own.Wanted(own.Command) == saviour && own.Why(own.Command).Contains(match.World.Types[saviour].Name), own.Why(own.Command));
        int came = -1;
        await Quietly(() => came = match.World.Add(saviour, 0, match.World.Map.Front(match.World.StartOf(2))));
        Check("a base vehicle brings me back", !match.IsDown(0));
        await Frames(4);
        Check("its picture says where it stands, and the key for the base leads there", battle.HomePlace.DistanceTo(battle.Now.Place[came]) < 5 && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.Built && a.Place.DistanceTo(battle.HomePlace) < 30), $"{battle.HomePlace} {battle.Now.Place[came]}");
        foreach (int size in (int[])[4, 0, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(8);
            Check($"the panels do not lie on each other, size {size}", friends.Gives.Values.All(k => k.Position.Y > panel.Bottom));
            Shoot($"shared-size-{size}");
        }
        foreach (byte p in (byte[])[1, 2]) await Friend(p, OrderKind.CallWave, 1);
        await Tap(Key.Enter);
        Check("when all want it the wave comes", await Turned(() => waves.Fights));

        // ---- The end ----

        await Quietly(() => { Raze(0); Raze(1); Raze(2); });
        for (int n = 0; n < 60 && !Find<ResultScreen>(main).Any(); n++) { await Tap(Key.Escape); await Frames(10); }
        await Frames(8);
        ResultScreen? result = Find<ResultScreen>(main).FirstOrDefault();
        Check("the result says what each one did", result != null && Find<GridContainer>(result).SingleOrDefault(g => g.Name == "Shares") is { } shares && Find<Label>(shares).Count(l => l.Text is "NOUR" or "SAMI" or "LENA" or "Nour" or "Sami" or "Lena") == 3 && Fits() && Inside(), $"{main.HasScreen}");
        Shoot("shared-end");

        SharedBest.Keep(match);
        typeof(Survival).GetProperty("Survived")!.SetValue(waves, 7);
        SharedBest.Keep(match);
        typeof(Survival).GetProperty("Survived")!.SetValue(waves, 5);
        SharedBest.Keep(match);
        Check("the best together is kept, for so many persons and this level", SharedBest.Of(match) == 7 && SharedBest.Of("Storm Coast", BotLevel.Medium, 2, false) == 0 && SharedBest.Of("Storm Coast", BotLevel.Hard, 3, false) == 0);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(SharedBest.Path));
        SharedBest.Path = "user://together-waves.cfg";
        Sides.Persons = new Dictionary<int, string>();

        async Task<bool> Turned(Func<bool> done) { await Until(done, 60); await Frames(6); return done(); }
    }
}
