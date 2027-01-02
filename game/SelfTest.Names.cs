using System.Net;
using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Phase = TidebreakWars.Together.Stage; // the game has a stage of its own

namespace TidebreakWars.Game;

// --only=names: the own name and crest on the first screen and in the settings, two friends with the same name and the same country at the table and in the battle, and who is who alone and in a replay.
public partial class SelfTest
{
    private async Task CheckNames()
    {
        const string longest = "WWWWWWWWWWWWWWWWWWWW", arabic = "نور الدين", chinese = "小龙";
        Identity.SetName("");
        main.ShowHome();
        await Frames(6);
        string Kept() { using var file = new ConfigFile(); file.Load("user://together.cfg"); return file.GetValue("me", "name", "").AsString(); }
        LineEdit Field() => Find<LineEdit>(main).Last(f => f.Name == "NameField" && f.IsVisibleInTree() && !f.IsQueuedForDeletion());
        async Task Type(string name) { Field().Text = name; Field().EmitSignal(LineEdit.SignalName.TextChanged, name); await Frames(2); }
        string OnKey() => SeenKey("OwnName")?.Text ?? "";

        // ---- The first screen ----

        Check("who has no name yet sees YOUR NAME, and nobody asks", OnKey() == "YOUR NAME" && Find<LineEdit>(main).All(f => !f.IsVisibleInTree()) && Persons.Of(0) == null);
        await HitKey("OwnName");
        Check("one press opens the field and all crests", Find<Button>(main).Count(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("Crest")) == Crest.Count && Crest.Count == 30);
        await HitKey("Crest6");
        await Type(arabic);
        Shoot("names-window");
        await Press("Done");
        await Frames(4);
        Check("name and crest stand on the first screen", OnKey() == arabic && Identity.Crest == 6 && Kept() == arabic && Called.CrestOf(Identity.Passport.Name) == 6 && Called.NameOf(Identity.Passport.Name) == arabic);
        foreach (string name in (string[])[chinese, longest, "Олена", "Join", "\u202Ee\nvil\uE900"])
        {
            await HitKey("OwnName");
            await Type(name);
            await Tap(Key.Escape);
            await Frames(4);
            string plain = name.Contains('\n') ? "evil" : name;
            Check($"the name {plain} stands whole on the first screen", SeenKey("NameWindow") == null && OnKey() == plain.Caps() && GetViewport().GetVisibleRect().Encloses(SeenKey("OwnName")!.GetGlobalRect()) && SeenKey("OwnName")!.GetMinimumSize().X <= SeenKey("OwnName")!.Size.X + 1);
        }
        foreach (int size in (int[])[4, 0, 2])
        {
            Identity.SetName(longest);
            Video.Set(Setting.InterfaceSize, size);
            main.ShowHome();
            await Frames(8);
            Button[] keys = [.. Find<Button>(main).Where(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion() && b.GetGlobalRect().Position.Y < 120)];
            Check($"beside the longest name all keys have room, size {size}", keys.Length >= 4 && keys.All(a => GetViewport().GetVisibleRect().Grow(1).Encloses(a.GetGlobalRect()) && keys.All(b => a == b || !a.GetGlobalRect().Grow(-1).Intersects(b.GetGlobalRect()))));
            await HitKey("OwnName");
            Check($"the window fits, size {size}", Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Name.ToString().StartsWith("Crest")).All(b => GetViewport().GetVisibleRect().Encloses(b.GetGlobalRect())));
            Shoot($"names-longest-{size}");
            await Tap(Key.Escape);
            await Frames(4);
        }
        await HitKey("OwnName");
        await Type("   ");
        await Press("Done");
        await Frames(4);
        Check("without letters there is no name again, and others read Player", OnKey() == "YOUR NAME" && Identity.IsNew && Called.NameOf(Identity.Passport.Name) == "Player");

        // ---- The settings ----

        main.Preview("gameplay");
        await Frames(6);
        await HitKey("OwnName");
        await Type("Nour");
        await HitKey("Crest0");
        await Press("Done");
        await Frames(4);
        Check("the settings change the same name", OnKey() == "NOUR" && Identity.Called == Called.Of("Nour", 0));
        Shoot("names-settings");

        // ---- Two of the same name who lead the same country ----

        MatchChoice.SetCountry("egypt");
        (Session host, Mate friend) = await SitWithFriend(Called.Of("Nour", 7), "egypt");
        Session his = friend.Session;
        his.Wish(his.Mine with { Country = "egypt", Ready = true });
        Check("at the table both keep their crests, and the second gets a number", await SoonIs(() => host.Table!.Chairs[1] is { Country: "egypt", Ready: true }) && host.Table!.Chairs[0].Name == Called.Of("Nour", 0) && host.Table.Chairs[1].Name == Called.Of("Nour 2", 7)
            && Find<SidesScreen.Band>(main).Count(b => !b.IsQueuedForDeletion() && Called.CrestOf(b.Called) >= 0) == 2);
        Shoot("names-table");
        await SoonIs(() => !SeenKey("Go")!.Disabled);
        await HitKey("Go");
        Check("the match begins", await SoonIs(() => main.BattleTogether != null && host.Stage == Phase.Playing && his.Stage == Phase.Playing, 90));
        if (main.BattleTogether is { } battle)
        {
            await SoonIs(() => battle.Now.Tick > 20, 60);
            Check("both have their names in the match", Sides.PersonOf(0) == Called.Of("Nour", 0) && Sides.PersonOf(1) == Called.Of("Nour 2", 7) && Sides.FullName(1 - Sides.Own) == Sides.PersonOf(1 - Battle.Player));
            int main0 = Enumerable.Range(0, battle.Now.Count).FirstOrDefault(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && Flags.FliesOn(battle.Match.World.Types[battle.Now.Type[i]]), -1);
            if (main0 >= 0)
            {
                battle.LookFrom(new Vector2(battle.Now.Place[main0].X, battle.Now.Place[main0].Z), 80, 0);
                Check("under the flag of the own base flies the pennant", await SoonIs(() => battle.Pennants >= 1, 40));
                Shoot("names-pennant");
            }
        }
        main.ShowHome();
        friend.QueueFree();
        await Frames(6);

        // ---- Alone, and in a replay of it ----

        Battle alone = main.StartMatch(MatchSetup.Bases(5, BotLevel.Easy).With("egypt", "egypt"));
        await Frames(6);
        Check("alone I have my name too, and the computer has none of a person", Persons.Of(0) == Identity.Called && Persons.Of(1) == null && Sides.Persons.Count == 0);
        Check("its replay keeps it", Persons.ToKeep(0) is { Count: 1 } kept && kept[0] == Identity.Called);
        Persons.Take(new() { [0] = Called.Of("Lina", 3) });
        Check("a replay shows the name of then", Persons.Of(0) == Called.Of("Lina", 3) && Persons.Of(1) == null && Sides.PlayerName(0) == Called.Of("Lina", 3));
        Persons.Take(null);
        Check("one from before has no names", Persons.Of(0) == null);
        Persons.Kept = null;
        main.ShowHome();
        await Frames(4);
    }
}
